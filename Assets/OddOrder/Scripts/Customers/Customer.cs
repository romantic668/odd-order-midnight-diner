using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OddOrder
{
    public enum CustomerState { Entering, Waiting, Celebrating, ToSeat, Eating, Leaving }

    /// <summary>
    /// One customer in the diner: walks in, waits at the counter with an order, reacts to
    /// being served (or to waiting too long), then eats at a table or leaves.
    /// </summary>
    public class Customer : MonoBehaviour, IPointerClickHandler
    {
        public CustomerDefinition Definition { get; private set; }
        public CustomerVisual Visual { get; private set; }
        public Order Order { get; private set; }
        public CustomerState State { get; private set; }
        public int SlotIndex { get; private set; } = -1;
        public int SeatIndex { get; private set; } = -1;
        /// <summary>0 for the first guest of the shift, 1 for the second, and so on.</summary>
        public int SpawnNumber { get; internal set; }

        /// <summary>True only while standing at the counter with an open order. Patience runs only then.</summary>
        public bool IsWaitingAtCounter => State == CustomerState.Waiting;
        public Transform BubbleAnchor => Visual != null && Visual.bubbleAnchor != null ? Visual.bubbleAnchor : transform;
        public Transform SpeechAnchor => Visual != null && Visual.speechAnchor != null ? Visual.speechAnchor : transform;

        private const float WalkSpeed = 2.7f;

        private CustomerSpawner owner;
        private readonly Queue<Vector3> path = new Queue<Vector3>();
        private Quaternion restFacing = Quaternion.identity;
        private Transform carried;
        private bool saidWaitingLine;
        private bool warnedHurry;
        private System.Action onPathDone;

        public void Init(CustomerDefinition definition, CustomerSpawner spawner, int slotIndex, CustomerVisual visual)
        {
            Definition = definition;
            owner = spawner;
            SlotIndex = slotIndex;
            Visual = visual;
            State = CustomerState.Entering;
        }

        /// <summary>Called by OrderManager when a ticket is created for, or moved to, this customer.</summary>
        public void AssignOrder(Order order) => Order = order;

        public void OnPointerClick(PointerEventData eventData)
        {
            var game = GameManager.Instance;
            if (game != null && game.Kitchen != null) game.Kitchen.HandleCustomerTap(this);
        }

        // ------------------------------------------------------------------ movement

        public void WalkTo(IEnumerable<Vector3> points, Quaternion facingAtEnd, System.Action onDone)
        {
            path.Clear();
            foreach (var p in points) path.Enqueue(p);
            restFacing = facingAtEnd;
            onPathDone = onDone;
            if (Visual != null) Visual.Walking = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (path.Count > 0)
            {
                Vector3 target = path.Peek();
                Vector3 to = target - transform.position;
                to.y = 0f;
                float step = WalkSpeed * dt;
                if (to.magnitude <= step)
                {
                    transform.position = new Vector3(target.x, transform.position.y, target.z);
                    path.Dequeue();
                    if (path.Count == 0)
                    {
                        if (Visual != null) Visual.Walking = false;
                        var done = onPathDone;
                        onPathDone = null;
                        done?.Invoke();
                    }
                }
                else
                {
                    transform.position += to.normalized * step;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized, Vector3.up), dt * 12f);
                }
            }
            else
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, restFacing, dt * 8f);
            }

            if (State == CustomerState.Waiting && Order != null && Order.IsOpen && GameManager.IsPlaying)
                UpdateWaitingMood();
        }

        private void UpdateWaitingMood()
        {
            float ratio = Order.PatienceRatio;
            if (Visual != null)
                Visual.SetMood(ratio > 0.5f ? Mood.Neutral : ratio > 0.22f ? Mood.Impatient : Mood.Angry);

            // Late-service warning: a tick and a puff of steam once, when patience is nearly gone.
            if (!warnedHurry && ratio < 0.22f && !Order.PatienceFrozen)
            {
                warnedHurry = true;
                AudioManager.PlaySfx(Sfx.Hurry, 0.7f);
                if (!SaveSystem.ReduceMotion) Fx.Puff(transform.position + Vector3.up * 1.9f, Palette.Coral, 3, 0.16f);
            }

            if (!saidWaitingLine && ratio < 0.4f && !Order.PatienceFrozen)
            {
                saidWaitingLine = true;
                Say(CustomerDefinition.Pick(Definition.waitingLines));
                AudioManager.PlaySfx(Sfx.Chirp, 0.6f, Definition.voicePitch * 0.9f);
            }
        }

        public void Say(string line)
        {
            if (!string.IsNullOrEmpty(line) && owner != null) owner.RaiseSpoke(this, line);
        }

        // -------------------------------------------------------------- state changes

        /// <summary>Reached the counter: start waiting. The spawner creates the order right after.</summary>
        public void BeginWaiting()
        {
            State = CustomerState.Waiting;
            if (Visual != null) Visual.SetMood(Mood.Neutral);
        }

        /// <summary>Takes the plate, celebrates according to how the order went, then heads off.</summary>
        public void ReceiveDish(Transform dish, ServeOutcome outcome)
        {
            if (State != CustomerState.Waiting) 
            {
                if (dish != null) Destroy(dish.gameObject);
                return;
            }
            State = CustomerState.Celebrating;
            carried = dish;

            bool delighted = outcome.grade == ServeGrade.Perfect;
            bool pleased = outcome.grade != ServeGrade.Sloppy;
            if (Visual != null)
            {
                Visual.SetMood(delighted ? Mood.Delighted : pleased ? Mood.Happy : Mood.Neutral);
                Visual.Carrying = true;
            }

            if (dish != null && Visual != null && Visual.carryAnchor != null)
            {
                var anchor = Visual.carryAnchor;
                Fx.ArcTo(dish, anchor, 0.8f, 0.32f, () =>
                {
                    if (dish == null || anchor == null) return;
                    dish.SetParent(anchor, true);
                    dish.localPosition = Vector3.zero;
                    dish.localRotation = Quaternion.identity;
                });
            }

            string line = delighted ? CustomerDefinition.Pick(Definition.perfectLines)
                : pleased ? CustomerDefinition.Pick(Definition.happyLines)
                : CustomerDefinition.Pick(Definition.mehLines);
            Say(line);
            AudioManager.PlaySfx(pleased ? Sfx.CustomerHappy : Sfx.CustomerUpset, 0.8f, Definition.voicePitch);
            StartCoroutine(AfterServed(pleased, delighted, outcome.tip));
        }

        private IEnumerator AfterServed(bool pleased, bool delighted, int tip)
        {
            yield return new WaitForSeconds(0.3f);
            if (Visual != null) Visual.PlayReaction(pleased);
            Vector3 burst = transform.position + Vector3.up * 1.3f;
            if (delighted) Fx.Sparkle(burst, Palette.Butter, 12);
            else if (pleased) Fx.Sparkle(burst, Palette.TealPale, 6, 0.6f);
            if (tip > 0) Fx.Coins(burst, Mathf.Clamp(1 + tip / 6, 2, 7));
            yield return new WaitForSeconds(SaveSystem.ReduceMotion ? 0.7f : 1.1f);

            if (owner == null) yield break;
            owner.ReleaseSlot(this);
            if (owner.TryClaimSeat(out int seat, out Vector3[] route, out Quaternion facing))
            {
                SeatIndex = seat;
                State = CustomerState.ToSeat;
                WalkTo(route, facing, () => StartCoroutine(Eat()));
            }
            else
            {
                Leave();
            }
        }

        private IEnumerator Eat()
        {
            State = CustomerState.Eating;
            float duration = Random.Range(5f, 7f);
            float t = 0f;
            Vector3 full = carried != null ? carried.localScale : Vector3.one;
            while (t < duration)
            {
                t += Time.deltaTime;
                // The meal shrinks as it is eaten.
                if (carried != null) carried.localScale = full * Mathf.Lerp(1f, 0.25f, t / duration);
                yield return null;
            }
            if (carried != null) Destroy(carried.gameObject);
            carried = null;
            if (Visual != null) Visual.Carrying = false;
            if (owner != null) owner.ReleaseSeat(SeatIndex);
            SeatIndex = -1;
            Leave();
        }

        /// <summary>Out of patience: grumble, then leave without the food.</summary>
        public void WalkOut()
        {
            if (State != CustomerState.Waiting) return;
            State = CustomerState.Leaving;
            if (Visual != null)
            {
                Visual.SetMood(Mood.Angry);
                Visual.PlayReaction(false);
            }
            Say(CustomerDefinition.Pick(Definition.leaveLines));
            AudioManager.PlaySfx(Sfx.Walkout, 0.8f, Definition.voicePitch);
            StartCoroutine(WalkOutAfterGrumble());
        }

        private IEnumerator WalkOutAfterGrumble()
        {
            yield return new WaitForSeconds(0.8f);
            if (owner != null) owner.ReleaseSlot(this);
            Leave();
        }

        private void Leave()
        {
            State = CustomerState.Leaving;
            if (owner == null)
            {
                Destroy(gameObject);
                return;
            }
            WalkTo(owner.ExitRoute(transform.position), transform.rotation, () => owner.Remove(this));
        }
    }
}
