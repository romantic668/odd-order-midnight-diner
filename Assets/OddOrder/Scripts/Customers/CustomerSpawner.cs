using System;
using System.Collections.Generic;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Brings customers into the diner one counter spot at a time, gives each an order when
    /// they arrive, and ends the shift once every customer has been served or has left.
    /// </summary>
    public class CustomerSpawner : MonoBehaviour
    {
        [SerializeField] private DinerLayout layout;
        [SerializeField] private OrderManager orders;

        private readonly List<Customer> customers = new List<Customer>();
        private Customer[] slots = new Customer[0];
        private bool[] seatTaken = new bool[0];
        private int[] slotOrder = new int[0];
        private ShiftDefinition shift;
        private float spawnTimer;
        private float finishTimer;
        private DishDefinition lastDish;

        public IReadOnlyList<Customer> Customers => customers;
        public int Spawned { get; private set; }
        /// <summary>Customers whose order has been served or has expired.</summary>
        public int Resolved { get; private set; }
        public int Total => shift != null ? shift.customerCount : 0;
        /// <summary>Customers that have not arrived yet.</summary>
        public int NotYetArrived => Mathf.Max(0, Total - Spawned);

        /// <summary>Events can speed arrivals up (2 = guests come twice as often). 1 = normal.</summary>
        public float ArrivalSpeedMultiplier { get; set; } = 1f;
        /// <summary>Events can make arriving guests more or less patient. 1 = normal.</summary>
        public float PatienceFactor { get; set; } = 1f;

        /// <summary>Brings the next guest in soon (used when a rush starts).</summary>
        public void HurryNextArrival(float seconds) => spawnTimer = Mathf.Min(spawnTimer, Mathf.Max(0f, seconds));

        public event Action<Customer> CustomerSpawned;
        /// <summary>The customer reached the counter and now has an order.</summary>
        public event Action<Customer> OrderPlaced;
        public event Action<Customer> CustomerRemoved;
        public event Action<Customer, string> CustomerSpoke;
        /// <summary>Progress towards the end of the shift changed.</summary>
        public event Action ProgressChanged;

        public void Configure(DinerLayout diner, OrderManager orderManager)
        {
            layout = diner;
            orders = orderManager;
        }

        private void OnEnable()
        {
            if (orders != null) orders.OrderClosed += OnOrderClosed;
        }

        private void OnDisable()
        {
            if (orders != null) orders.OrderClosed -= OnOrderClosed;
        }

        public void BeginShift(ShiftDefinition shiftDefinition)
        {
            shift = shiftDefinition;
            Spawned = 0;
            Resolved = 0;
            finishTimer = 0f;
            lastDish = null;
            ArrivalSpeedMultiplier = 1f;
            PatienceFactor = 1f;
            spawnTimer = shift.firstArrivalDelay;

            int slotCount = layout.counterSlots.Length;
            slots = new Customer[slotCount];
            seatTaken = new bool[layout.seats.Length];

            // Fill from the middle outwards so a quiet shift does not crowd one end of the counter.
            int allowed = Mathf.Clamp(shift.maxAtCounter, 1, slotCount);
            var order = new List<int>();
            if (allowed == 1) order.Add(slotCount / 2);
            else if (allowed == 2 && slotCount >= 3) { order.Add(0); order.Add(slotCount - 1); }
            else for (int i = 0; i < allowed; i++) order.Add(i);
            slotOrder = order.ToArray();
            ProgressChanged?.Invoke();
        }

        /// <summary>Removes every customer immediately (restart or quit). Nothing is scored.</summary>
        public void ResetAll()
        {
            for (int i = customers.Count - 1; i >= 0; i--)
            {
                var customer = customers[i];
                if (customer == null) continue;
                CustomerRemoved?.Invoke(customer);
                Destroy(customer.gameObject);
            }
            customers.Clear();
            for (int i = 0; i < slots.Length; i++) slots[i] = null;
            for (int i = 0; i < seatTaken.Length; i++) seatTaken[i] = false;
            Spawned = 0;
            Resolved = 0;
            finishTimer = 0f;
            ArrivalSpeedMultiplier = 1f;
            PatienceFactor = 1f;
            shift = null;
            ProgressChanged?.Invoke();
        }

        private void Update()
        {
            if (!GameManager.IsPlaying || shift == null) return;

            if (Resolved >= Total)
            {
                // Everyone is done: a short beat for the last reaction, then the results.
                finishTimer += Time.deltaTime;
                if (finishTimer >= 2.4f) GameManager.Instance.CompleteShift();
                return;
            }

            if (Spawned >= Total) return;
            int free = FindFreeSlot();
            if (free < 0) return;

            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f) return;

            Spawn(free);
            // Gaps shrink a little as the shift goes on (see ShiftDefinition.endArrivalGapFactor), and during a rush.
            float ramp = Mathf.Lerp(1f, shift.endArrivalGapFactor, shift.RampAt(Spawned));
            spawnTimer = UnityEngine.Random.Range(shift.arrivalGap.x, shift.arrivalGap.y) * ramp / Mathf.Max(0.25f, ArrivalSpeedMultiplier);
        }

        private int FindFreeSlot()
        {
            foreach (int index in slotOrder)
                if (slots[index] == null) return index;
            return -1;
        }

        private void Spawn(int slotIndex)
        {
            var definition = PickCustomer();
            if (definition == null) return;

            var go = new GameObject("Customer_" + definition.displayName);
            go.transform.SetParent(transform, false);
            go.transform.position = layout.doorPoint.position;
            go.transform.rotation = layout.doorPoint.rotation;

            var visual = CustomerModelFactory.Build(definition, go.transform);
            var collider = go.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.9f, 0f);
            collider.height = 1.9f;
            collider.radius = 0.48f;

            var customer = go.AddComponent<Customer>();
            customer.Init(definition, this, slotIndex, visual);
            customer.SpawnNumber = Spawned;
            customers.Add(customer);
            slots[slotIndex] = customer;
            Spawned++;

            Transform slot = layout.counterSlots[slotIndex];
            float aisleZ = layout.aislePoint.position.z;
            var route = new[]
            {
                layout.aislePoint.position,
                new Vector3(slot.position.x, 0f, aisleZ),
                slot.position
            };
            customer.WalkTo(route, slot.rotation, () => OnArrived(customer));

            AudioManager.PlaySfx(Sfx.DoorBell, 0.7f);
            CustomerSpawned?.Invoke(customer);
            ProgressChanged?.Invoke();
        }

        /// <summary>Named characters never appear twice at once; favourites are weighted in the dish pick.</summary>
        private CustomerDefinition PickCustomer()
        {
            var pool = shift.customers;
            if (pool == null || pool.Count == 0) return null;

            var fresh = new List<CustomerDefinition>();
            var notAtCounter = new List<CustomerDefinition>();
            foreach (var candidate in pool)
            {
                if (candidate == null) continue;
                bool present = false;
                bool atCounter = false;
                foreach (var c in customers)
                {
                    if (c == null || c.Definition != candidate) continue;
                    present = true;
                    if (c.State == CustomerState.Entering || c.State == CustomerState.Waiting || c.State == CustomerState.Celebrating) atCounter = true;
                }
                if (!present) fresh.Add(candidate);
                if (!atCounter) notAtCounter.Add(candidate);
            }

            if (fresh.Count > 0) return fresh[UnityEngine.Random.Range(0, fresh.Count)];
            if (notAtCounter.Count > 0) return notAtCounter[UnityEngine.Random.Range(0, notAtCounter.Count)];
            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        private DishDefinition PickDish(CustomerDefinition customer)
        {
            var menu = shift.dishes;
            if (menu == null || menu.Count == 0) return null;

            float total = 0f;
            var weights = new float[menu.Count];
            for (int i = 0; i < menu.Count; i++)
            {
                float w = menu[i] == null ? 0f : 1f;
                if (menu[i] != null && menu[i] == customer.favoriteDish) w *= customer.favoriteWeight;
                // Keeps the counter varied: the dish that was just ordered is a little less likely.
                if (menu[i] != null && menu[i] == lastDish && menu.Count > 1) w *= 0.4f;
                weights[i] = w;
                total += w;
            }

            float roll = UnityEngine.Random.value * total;
            for (int i = 0; i < menu.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0f && weights[i] > 0f) return menu[i];
            }
            return menu[menu.Count - 1];
        }

        private void OnArrived(Customer customer)
        {
            if (customer == null || shift == null) return;
            customer.BeginWaiting();

            var dish = PickDish(customer.Definition);
            if (dish == null) return;
            lastDish = dish;

            // Later guests are a touch less patient (the difficulty ramp); a rush makes them more patient to stay fair.
            float ramp = Mathf.Lerp(1f, shift.endPatienceFactor, shift.RampAt(customer.SpawnNumber));
            float patience = dish.patienceSeconds * customer.Definition.patienceMultiplier * shift.patienceMultiplier * ramp * PatienceFactor;
            orders.CreateOrder(customer, dish, patience);

            customer.Say(CustomerDefinition.Pick(customer.Definition.greetLines));
            AudioManager.PlaySfx(Sfx.OrderTaken, 0.8f);
            AudioManager.PlaySfx(Sfx.Chirp, 0.7f, customer.Definition.voicePitch);
            OrderPlaced?.Invoke(customer);
        }

        private void OnOrderClosed(Order order)
        {
            if (order.State != OrderState.Served && order.State != OrderState.Expired) return;
            Resolved++;
            if (order.State == OrderState.Expired && order.Customer != null) order.Customer.WalkOut();
            ProgressChanged?.Invoke();
        }

        // ------------------------------------------------------ used by Customer

        internal void RaiseSpoke(Customer customer, string line) => CustomerSpoke?.Invoke(customer, line);

        internal void ReleaseSlot(Customer customer)
        {
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == customer) slots[i] = null;
        }

        internal bool TryClaimSeat(out int seatIndex, out Vector3[] route, out Quaternion facing)
        {
            seatIndex = -1;
            route = null;
            facing = Quaternion.identity;
            for (int i = 0; i < seatTaken.Length; i++)
            {
                if (seatTaken[i] || layout.seats[i] == null) continue;
                seatTaken[i] = true;
                seatIndex = i;
                Transform seat = layout.seats[i];
                float aisleZ = layout.aislePoint.position.z;
                route = new[] { new Vector3(seat.position.x, 0f, aisleZ), seat.position };
                facing = seat.rotation;
                return true;
            }
            return false;
        }

        internal void ReleaseSeat(int seatIndex)
        {
            if (seatIndex >= 0 && seatIndex < seatTaken.Length) seatTaken[seatIndex] = false;
        }

        internal Vector3[] ExitRoute(Vector3 from)
        {
            float aisleZ = layout.aislePoint.position.z;
            return new[]
            {
                new Vector3(from.x, 0f, aisleZ),
                layout.aislePoint.position,
                layout.doorPoint.position
            };
        }

        internal void Remove(Customer customer)
        {
            if (customer == null) return;
            ReleaseSlot(customer);
            ReleaseSeat(customer.SeatIndex);
            customers.Remove(customer);
            CustomerRemoved?.Invoke(customer);
            Destroy(customer.gameObject);
        }
    }
}
