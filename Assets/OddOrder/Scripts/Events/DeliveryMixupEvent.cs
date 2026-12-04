using System.Collections.Generic;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Two order tickets swap between two waiting customers. Both bubbles are flagged
    /// "SWAPPED" and the banner names who now wants what. Any preparation already done
    /// travels with its ticket, so no work is lost.
    /// </summary>
    [CreateAssetMenu(menuName = "Odd Order/Events/Delivery Mix-up", fileName = "Event_DeliveryMixup")]
    public class DeliveryMixupEvent : DinerEventDefinition
    {
        public override bool CanStart(EventContext context) => PickPair(context, out _, out _);

        private static bool PickPair(EventContext context, out Order a, out Order b)
        {
            a = null;
            b = null;
            if (context.orders == null || context.kitchen == null) return false;

            // Only swap tickets of customers who are standing at the counter, never the one
            // that is cooking right now, and only when the two dishes actually differ.
            var candidates = new List<Order>();
            foreach (var order in context.orders.OpenOrders)
            {
                if (order.Customer == null || !order.Customer.IsWaitingAtCounter) continue;
                if (order == context.kitchen.WorkOrder) continue;
                candidates.Add(order);
            }

            // Prefer tickets nobody has started on.
            candidates.Sort((x, y) => (x.Started ? 1 : 0).CompareTo(y.Started ? 1 : 0));
            for (int i = 0; i < candidates.Count; i++)
            {
                for (int j = i + 1; j < candidates.Count; j++)
                {
                    if (candidates[i].Dish == candidates[j].Dish) continue;
                    a = candidates[i];
                    b = candidates[j];
                    return true;
                }
            }
            return false;
        }

        public override void Begin(EventContext context, EventRuntime run)
        {
            if (!PickPair(context, out var a, out var b))
            {
                run.endRequested = true;
                return;
            }

            context.orders.SwapCustomers(a, b, true);
            run.orderA = a;
            run.orderB = b;
            if (context.audio != null) context.audio.Play(Sfx.Swap);

            string nameA = a.Customer != null ? a.Customer.Definition.displayName : "One customer";
            string nameB = b.Customer != null ? b.Customer.Definition.displayName : "another";
            run.description = bannerText
                .Replace("{a}", nameA).Replace("{dishA}", a.Dish.displayName)
                .Replace("{b}", nameB).Replace("{dishB}", b.Dish.displayName);
        }

        public override void End(EventContext context, EventRuntime run)
        {
            // The tickets stay where they are; only the "SWAPPED" flags are retired.
            if (run.orderA != null) run.orderA.Swapped = false;
            if (run.orderB != null) run.orderB.Swapped = false;
        }
    }
}
