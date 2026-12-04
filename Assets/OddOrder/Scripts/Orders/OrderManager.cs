using System;
using System.Collections.Generic;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Owns every order ticket of the running shift: creation, patience, which ticket the
    /// player is working on, and the single place an order can be closed.
    /// </summary>
    public class OrderManager : MonoBehaviour
    {
        private readonly List<Order> open = new List<Order>();
        private readonly List<Order> expiredBuffer = new List<Order>();
        private int nextId = 1;

        public IReadOnlyList<Order> OpenOrders => open;
        /// <summary>The ticket the player is currently preparing, or null.</summary>
        public Order Active { get; private set; }

        /// <summary>Global patience drain speed. Events may lower it (1 = normal, 0.5 = half speed).</summary>
        public float PatienceDrainMultiplier { get; set; } = 1f;
        /// <summary>Optional rule: return true to freeze an order's patience (e.g. a station it needs is blocked).</summary>
        public Func<Order, bool> IsStalled { get; set; }

        public event Action<Order> OrderAdded;
        /// <summary>Raised once when an order leaves play, with its final state.</summary>
        public event Action<Order> OrderClosed;
        /// <summary>Progress, mistakes, garnish or owner of a ticket changed.</summary>
        public event Action<Order> OrderChanged;
        public event Action<Order> ActiveChanged;
        /// <summary>Patience reached zero. Raised before the order is closed as Expired.</summary>
        public event Action<Order> OrderExpired;

        public Order CreateOrder(Customer customer, DishDefinition dish, float patienceSeconds)
        {
            var order = new Order(nextId++, dish, customer, Mathf.Max(1f, patienceSeconds));
            open.Add(order);
            if (customer != null) customer.AssignOrder(order);
            OrderAdded?.Invoke(order);
            return order;
        }

        public void SetActive(Order order)
        {
            if (order != null && !order.IsOpen) order = null;
            if (Active == order) return;
            Active = order;
            ActiveChanged?.Invoke(order);
        }

        /// <summary>Records one finished recipe step.</summary>
        public void AdvanceStep(Order order)
        {
            if (order == null || !order.IsOpen || order.PrepComplete) return;
            order.StepIndex++;
            if (order.PrepComplete) order.State = OrderState.Ready;
            OrderChanged?.Invoke(order);
        }

        public void AddMistake(Order order)
        {
            if (order == null || !order.IsOpen) return;
            order.Mistakes++;
            OrderChanged?.Invoke(order);
        }

        public void AddGarnish(Order order, float bonus)
        {
            if (order == null || !order.IsOpen || order.Garnished) return;
            order.Garnished = true;
            order.GarnishBonus = Mathf.Max(0f, bonus);
            OrderChanged?.Invoke(order);
        }

        /// <summary>
        /// The only way an order leaves play. Returns false if it was already closed, which is
        /// what makes double-serving impossible.
        /// </summary>
        public bool TryClose(Order order, OrderState finalState)
        {
            if (order == null || !order.IsOpen) return false;
            if (finalState == OrderState.Waiting || finalState == OrderState.Ready) return false;

            order.State = finalState;
            open.Remove(order);
            if (Active == order)
            {
                Active = null;
                ActiveChanged?.Invoke(null);
            }
            OrderClosed?.Invoke(order);
            return true;
        }

        /// <summary>
        /// Moves two tickets to each other's customers. Patience stays with the person who is
        /// waiting; the dish and its preparation progress travel with the ticket.
        /// </summary>
        public bool SwapCustomers(Order a, Order b, bool markSwapped)
        {
            if (a == null || b == null || a == b || !a.IsOpen || !b.IsOpen) return false;

            (a.Customer, b.Customer) = (b.Customer, a.Customer);
            (a.Patience, b.Patience) = (b.Patience, a.Patience);
            (a.PatienceMax, b.PatienceMax) = (b.PatienceMax, a.PatienceMax);
            if (a.Customer != null) a.Customer.AssignOrder(a);
            if (b.Customer != null) b.Customer.AssignOrder(b);
            if (markSwapped)
            {
                a.Swapped = true;
                b.Swapped = true;
            }
            OrderChanged?.Invoke(a);
            OrderChanged?.Invoke(b);
            return true;
        }

        /// <summary>Cancels everything (restart, quit to menu). No scores are awarded.</summary>
        public void ResetAll()
        {
            for (int i = open.Count - 1; i >= 0; i--)
            {
                var order = open[i];
                order.State = OrderState.Cancelled;
                OrderClosed?.Invoke(order);
            }
            open.Clear();
            PatienceDrainMultiplier = 1f;
            if (Active != null)
            {
                Active = null;
                ActiveChanged?.Invoke(null);
            }
        }

        private void Update()
        {
            if (!GameManager.IsPlaying) return;
            Tick(Time.deltaTime);
        }

        /// <summary>Advances patience. Public so tests can drive time explicitly.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            expiredBuffer.Clear();
            float drain = Mathf.Max(0f, PatienceDrainMultiplier) * deltaTime;

            for (int i = 0; i < open.Count; i++)
            {
                var order = open[i];
                // Patience only runs while the customer is actually standing at the counter.
                if (order.Customer != null && !order.Customer.IsWaitingAtCounter) continue;

                order.PatienceFrozen = IsStalled != null && IsStalled(order);
                if (order.PatienceFrozen) continue;

                order.Patience -= drain;
                if (order.Patience <= 0f)
                {
                    order.Patience = 0f;
                    expiredBuffer.Add(order);
                }
            }

            for (int i = 0; i < expiredBuffer.Count; i++)
            {
                var order = expiredBuffer[i];
                if (!order.IsOpen) continue;
                OrderExpired?.Invoke(order);
                TryClose(order, OrderState.Expired);
            }
        }
    }
}
