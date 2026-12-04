using System;
using UnityEngine;

namespace OddOrder
{
    public enum FeedbackTone { Info, Good, Bad }

    /// <summary>
    /// Turns taps on stations and customers into recipe progress, cooking and serving. Every
    /// outcome produces a plain-language message, and serving goes through two one-way gates
    /// (OrderManager.TryClose and ScoreKeeper.TryAward) so an order can never pay out twice.
    /// </summary>
    public class KitchenController : MonoBehaviour
    {
        [SerializeField] private DinerLayout layout;
        [SerializeField] private OrderManager orders;
        [SerializeField] private ScoreKeeper score;

        private ShiftDefinition shift;
        private KitchenStation workStation;
        private Order workOrder;
        private float workTimer;
        private float workDuration;

        /// <summary>Message for the player plus its tone. The HUD shows these on the ticket panel.</summary>
        public event Action<string, FeedbackTone> Feedback;
        /// <summary>An order was handed over and paid out.</summary>
        public event Action<Order, ServeOutcome, Customer> Served;
        /// <summary>The player tapped the wrong recipe step or the wrong customer.</summary>
        public event Action<Order> MistakeMade;

        /// <summary>Set by the photo-request event: tip bonus for garnishing any order. 0 = event not running.</summary>
        public float PhotoEventBonus { get; set; }

        public bool Busy => workStation != null;
        public KitchenStation WorkStation => workStation;
        public Order WorkOrder => workOrder;
        public DinerLayout Layout => layout;

        public void Configure(DinerLayout diner, OrderManager orderManager, ScoreKeeper keeper)
        {
            layout = diner;
            orders = orderManager;
            score = keeper;
        }

        private void OnEnable()
        {
            if (orders == null) return;
            orders.ActiveChanged += OnActiveChanged;
            orders.OrderClosed += OnOrderClosed;
            orders.OrderChanged += OnOrderChanged;
            orders.IsStalled = IsStalled;
        }

        private void OnDisable()
        {
            if (orders == null) return;
            orders.ActiveChanged -= OnActiveChanged;
            orders.OrderClosed -= OnOrderClosed;
            orders.OrderChanged -= OnOrderChanged;
            orders.IsStalled = null;
        }

        public void BeginShift(ShiftDefinition shiftDefinition)
        {
            shift = shiftDefinition;
            PhotoEventBonus = 0f;
            RefreshHints();
        }

        /// <summary>Cancels cooking, clears the tray and returns every station to idle.</summary>
        public void ResetAll()
        {
            CancelWork();
            PhotoEventBonus = 0f;
            if (layout != null)
            {
                foreach (var station in layout.stations)
                    if (station != null) station.ResetStation();
                if (layout.prepTray != null) layout.prepTray.Clear();
            }
        }

        // -------------------------------------------------------------- rules helpers

        /// <summary>The optional garnish is offered by photo-loving customers and during photo events.</summary>
        public bool GarnishOffered(Order order)
        {
            if (order == null || !order.IsOpen) return false;
            if (PhotoEventBonus > 0f) return true;
            return order.Customer != null && order.Customer.Definition.wantsPhotoPlate;
        }

        private float GarnishBonusFor(Order order)
        {
            float bonus = PhotoEventBonus;
            if (order.Customer != null && order.Customer.Definition.wantsPhotoPlate)
                bonus = Mathf.Max(bonus, order.Customer.Definition.photoTipBonus);
            return bonus;
        }

        /// <summary>Patience is frozen while a station the order still needs is blocked.</summary>
        private bool IsStalled(Order order)
        {
            if (layout == null) return false;
            foreach (var station in layout.stations)
                if (station != null && station.Blocked && order.StillNeeds(station.definition)) return true;
            return false;
        }

        // --------------------------------------------------------------------- taps

        public void HandleStationTap(KitchenStation station)
        {
            if (!GameManager.IsPlaying || station == null) return;

            // A blocked station forwards the tap to whatever is blocking it (shoo the raccoon).
            if (station.Blocked && station.BlockerPoked != null)
            {
                station.BlockerPoked.Invoke();
                station.Nudge(true);
                Say($"Shoo! Keep tapping to clear {station.definition.displayName}.", FeedbackTone.Info);
                return;
            }

            var active = orders.Active;
            var context = new TapContext
            {
                kitchenBusy = Busy,
                busyStationName = Busy ? workStation.definition.displayName : null,
                stationBlocked = station.Blocked,
                blockerName = station.BlockerName,
                garnishOffered = GarnishOffered(active)
            };

            var result = RecipeRules.Evaluate(active, station.definition, context);
            switch (result.Verdict)
            {
                case TapVerdict.Advance:
                    station.Nudge();
                    if (station.definition.IsTimed) StartWork(station, active);
                    else CompleteStep(station, active);
                    break;

                case TapVerdict.Garnish:
                    station.Nudge();
                    orders.AddGarnish(active, GarnishBonusFor(active));
                    if (layout.prepTray != null)
                    {
                        layout.prepTray.Show(active);
                        layout.prepTray.Punch();
                        Fx.Sparkle(layout.prepTray.PlatePosition + Vector3.up * 0.3f, Palette.Butter, 8, 0.7f);
                    }
                    AudioManager.PlaySfx(Sfx.Sparkle);
                    Say(result.Message, FeedbackTone.Good);
                    RefreshHints();
                    break;

                default:
                    station.Nudge(true);
                    if (result.IsMistake)
                    {
                        orders.AddMistake(active);
                        AudioManager.PlaySfx(Sfx.Mistake);
                        MistakeMade?.Invoke(active);
                        Say(result.Message, FeedbackTone.Bad);
                    }
                    else
                    {
                        AudioManager.PlaySfx(Sfx.UiBack, 0.7f);
                        Say(result.Message, FeedbackTone.Info);
                    }
                    break;
            }
        }

        public void HandleCustomerTap(Customer customer)
        {
            if (!GameManager.IsPlaying || customer == null) return;
            var theirs = customer.Order;
            if (theirs == null || !theirs.IsOpen || !customer.IsWaitingAtCounter) return;

            if (Busy)
            {
                Say($"Still busy at the {workStation.definition.displayName} - one moment!", FeedbackTone.Info);
                AudioManager.PlaySfx(Sfx.UiBack, 0.7f);
                return;
            }

            var active = orders.Active;
            bool plateReady = active != null && active.IsOpen && active.PrepComplete;

            if (!plateReady)
            {
                // No finished plate in hand: tapping a customer picks up their ticket.
                if (active != theirs)
                {
                    orders.SetActive(theirs);
                    AudioManager.PlaySfx(Sfx.Select);
                    Say(theirs.PrepComplete
                        ? $"{theirs.Dish.displayName} is ready. Tap {customer.Definition.displayName} to serve."
                        : $"{theirs.Dish.displayName} for {customer.Definition.displayName}. Next: {theirs.NextStation.stepInstruction}.", FeedbackTone.Info);
                }
                return;
            }

            if (theirs == active)
            {
                Serve(active, customer);
                return;
            }

            if (theirs.Dish == active.Dish)
            {
                // Same dish, different customer: any of them is happy to take this plate.
                orders.SwapCustomers(active, theirs, false);
                Serve(active, customer);
                return;
            }

            orders.AddMistake(active);
            AudioManager.PlaySfx(Sfx.Mistake);
            MistakeMade?.Invoke(active);
            string owner = active.Customer != null ? active.Customer.Definition.displayName : "someone else";
            Say($"{customer.Definition.displayName} ordered {theirs.Dish.displayName}. This {active.Dish.displayName} is for {owner}. That mix-up trims the tip.", FeedbackTone.Bad);
        }

        // ------------------------------------------------------------------ cooking

        private void StartWork(KitchenStation station, Order order)
        {
            workStation = station;
            workOrder = order;
            workDuration = Mathf.Max(0.1f, station.definition.workSeconds);
            workTimer = 0f;
            station.SetWorking(true, 0f);

            if (layout.prepTray != null) layout.prepTray.SendTo(station);
            var audio = AudioManager.Instance;
            if (audio != null)
            {
                switch (station.definition.sound)
                {
                    case StationSound.Fry: audio.StartLoop(Sfx.LoopFry); break;
                    case StationSound.Bubble: audio.StartLoop(Sfx.LoopBubble); break;
                    default: audio.StartLoop(Sfx.LoopSizzle); break;
                }
            }
            Say($"{station.definition.stepInstruction}...", FeedbackTone.Info);
            RefreshHints();
        }

        private void Update()
        {
            if (!GameManager.IsPlaying || workStation == null) return;

            workTimer += Time.deltaTime;
            workStation.SetWorking(true, workTimer / workDuration);

            if (workTimer >= workDuration)
            {
                var station = workStation;
                var order = workOrder;
                StopWork();
                AudioManager.PlaySfx(Sfx.CookDone);
                Vector3 at = station.workPoint != null ? station.workPoint.position : station.transform.position;
                Fx.Puff(at + Vector3.up * 0.15f, Palette.Cream, 5);
                if (order != null && order.IsOpen) CompleteStep(station, order);
                else RefreshHints();
            }
        }

        private void StopWork()
        {
            if (workStation != null) workStation.SetWorking(false);
            workStation = null;
            workOrder = null;
            var audio = AudioManager.Instance;
            if (audio != null) audio.StopLoop();
        }

        private void CancelWork()
        {
            if (workStation == null) return;
            StopWork();
        }

        private void CompleteStep(KitchenStation station, Order order)
        {
            orders.AdvanceStep(order);

            var tray = layout.prepTray;
            if (tray != null && orders.Active == order)
            {
                if (!station.definition.IsTimed) tray.FlyItemFrom(station);
                tray.Show(order, order.PrepComplete);
                if (!order.PrepComplete) tray.Punch();
            }

            if (!station.definition.IsTimed)
            {
                switch (station.definition.sound)
                {
                    case StationSound.Pour: AudioManager.PlaySfx(Sfx.AddPour); break;
                    case StationSound.Sparkle: AudioManager.PlaySfx(Sfx.Sparkle); break;
                    default: AudioManager.PlaySfx(Sfx.AddPop, 1f, UnityEngine.Random.Range(0.92f, 1.1f)); break;
                }
            }

            if (order.PrepComplete)
            {
                AudioManager.PlaySfx(Sfx.DishReady);
                if (tray != null) Fx.Sparkle(tray.PlatePosition + Vector3.up * 0.25f, Palette.Butter, 6, 0.6f);
                string who = order.Customer != null ? order.Customer.Definition.displayName : "the customer";
                string extra = GarnishOffered(order) && !order.Garnished ? " Optional: add Garnish first for a photo bonus." : string.Empty;
                Say($"{order.Dish.displayName} is ready! Tap {who} to serve.{extra}", FeedbackTone.Good);
            }
            else
            {
                Say($"Next: {order.NextStation.stepInstruction}.", FeedbackTone.Info);
            }
            RefreshHints();
        }

        // ------------------------------------------------------------------ serving

        private void Serve(Order order, Customer customer)
        {
            // Gate 1: an order can only be closed once.
            if (!orders.TryClose(order, OrderState.Served)) return;
            // Gate 2: an order id can only be paid once.
            if (!score.TryAward(order, out var outcome)) return;

            Transform dish = layout.prepTray != null ? layout.prepTray.TakeDish() : null;
            customer.ReceiveDish(dish, outcome);

            AudioManager.PlaySfx(Sfx.Serve);
            if (outcome.grade == ServeGrade.Perfect) AudioManager.PlaySfx(Sfx.Perfect);
            AudioManager.PlaySfx(Sfx.TipJar, outcome.grade == ServeGrade.Sloppy ? 0.6f : 0.9f);
            Say($"{outcome.summary} +{outcome.tip} tip from {customer.Definition.displayName}.", FeedbackTone.Good);
            Served?.Invoke(order, outcome, customer);
            RefreshHints();
        }

        // -------------------------------------------------------------- order events

        private void OnActiveChanged(Order order)
        {
            if (layout != null && layout.prepTray != null) layout.prepTray.Show(order);
            RefreshHints();
        }

        private void OnOrderChanged(Order order) => RefreshHints();

        private void OnOrderClosed(Order order)
        {
            if (order == workOrder) CancelWork();
            if (order.State == OrderState.Expired)
            {
                string who = order.Customer != null ? order.Customer.Definition.displayName : "A customer";
                Say($"{who} ran out of patience and left. Their {order.Dish.displayName} ticket was cleared.", FeedbackTone.Bad);
            }
            RefreshHints();
        }

        /// <summary>Lights up the next station to tap when the shift has hints switched on.</summary>
        public void RefreshHints()
        {
            if (layout == null) return;
            var active = orders != null ? orders.Active : null;
            bool hints = shift != null && shift.showStationHints && active != null && active.IsOpen && !Busy;

            foreach (var station in layout.stations)
            {
                if (station == null) continue;
                bool hinted = false;
                if (hints)
                {
                    if (!active.PrepComplete) hinted = station.definition == active.NextStation;
                    else hinted = station.definition.kind == StationKind.Garnish && GarnishOffered(active) && !active.Garnished;
                }
                station.Hinted = hinted;
            }
        }

        private void Say(string message, FeedbackTone tone)
        {
            if (!string.IsNullOrEmpty(message)) Feedback?.Invoke(message, tone);
        }
    }
}
