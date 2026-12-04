namespace OddOrder
{
    public enum OrderState
    {
        /// <summary>Waiting at the counter; the dish is not finished yet.</summary>
        Waiting,
        /// <summary>Every recipe step is done; the plate can be served.</summary>
        Ready,
        Served,
        /// <summary>The customer ran out of patience and left.</summary>
        Expired,
        /// <summary>The shift was restarted or abandoned.</summary>
        Cancelled
    }

    /// <summary>
    /// One order ticket: a dish, its preparation progress and the customer currently holding it.
    /// Plain C# so the rules can be unit tested without a scene.
    /// </summary>
    public class Order
    {
        public int Id { get; }
        public DishDefinition Dish { get; }
        /// <summary>Who this ticket belongs to. Changes only through OrderManager.SwapCustomers.</summary>
        public Customer Customer { get; internal set; }
        public OrderState State { get; internal set; }
        public int StepIndex { get; internal set; }
        public int Mistakes { get; internal set; }
        public bool Garnished { get; internal set; }
        public float GarnishBonus { get; internal set; }
        public float PatienceMax { get; internal set; }
        public float Patience { get; internal set; }
        /// <summary>True while a delivery mix-up has moved this ticket to another customer.</summary>
        public bool Swapped { get; internal set; }
        /// <summary>True this frame if patience is frozen because a needed station is blocked.</summary>
        public bool PatienceFrozen { get; internal set; }

        public Order(int id, DishDefinition dish, Customer customer, float patienceSeconds)
        {
            Id = id;
            Dish = dish;
            Customer = customer;
            PatienceMax = patienceSeconds;
            Patience = patienceSeconds;
            State = OrderState.Waiting;
        }

        public bool IsOpen => State == OrderState.Waiting || State == OrderState.Ready;
        public int StepCount => Dish != null && Dish.steps != null ? Dish.steps.Count : 0;
        public bool PrepComplete => StepIndex >= StepCount;
        public StationDefinition NextStation => PrepComplete ? null : Dish.steps[StepIndex];
        public float PatienceRatio => PatienceMax <= 0f ? 0f : UnityEngine.Mathf.Clamp01(Patience / PatienceMax);
        public bool Started => StepIndex > 0 || Mistakes > 0;

        /// <summary>True if any step that is still to do uses the given station.</summary>
        public bool StillNeeds(StationDefinition station)
        {
            if (station == null || Dish == null) return false;
            for (int i = StepIndex; i < StepCount; i++)
                if (Dish.steps[i] == station) return true;
            return false;
        }
    }
}
