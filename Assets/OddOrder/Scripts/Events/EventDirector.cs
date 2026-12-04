using System;
using System.Collections.Generic;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Schedules diner events for the running shift. One event at a time, a hard cap per shift,
    /// guaranteed quiet gaps between them, and every event is undone on restart.
    /// </summary>
    public class EventDirector : MonoBehaviour
    {
        [SerializeField] private GameDatabase database;
        [SerializeField] private DinerLayout layout;
        [SerializeField] private OrderManager orders;
        [SerializeField] private KitchenController kitchen;
        [SerializeField] private CustomerSpawner customers;
        [SerializeField] private ScoreKeeper score;
        [SerializeField] private AudioManager audioManager;

        private readonly List<DinerEventDefinition> bag = new List<DinerEventDefinition>();
        private EventContext context;
        private ShiftDefinition shift;
        private float timer;

        /// <summary>The event that is running right now, or null.</summary>
        public EventRuntime Current { get; private set; }
        public int EventsStarted { get; private set; }

        public event Action<EventRuntime> EventStarted;
        public event Action<EventRuntime> EventEnded;

        public void Configure(GameDatabase db, DinerLayout diner, OrderManager orderManager, KitchenController kitchenController,
            CustomerSpawner spawner, ScoreKeeper keeper, AudioManager audio)
        {
            database = db;
            layout = diner;
            orders = orderManager;
            kitchen = kitchenController;
            customers = spawner;
            score = keeper;
            audioManager = audio;
        }

        private EventContext Context => context ??= new EventContext
        {
            database = database,
            layout = layout,
            orders = orders,
            kitchen = kitchen,
            customers = customers,
            score = score,
            audio = audioManager,
            sceneRoot = transform
        };

        public void BeginShift(ShiftDefinition shiftDefinition)
        {
            shift = shiftDefinition;
            EventsStarted = 0;
            timer = shift.firstEventDelay;
            RefillBag();
        }

        /// <summary>Ends the active event (undoing its effect) and stops scheduling.</summary>
        public void ResetAll()
        {
            EndCurrent();
            shift = null;
            bag.Clear();
        }

        private void RefillBag()
        {
            bag.Clear();
            if (shift == null || shift.events == null) return;
            foreach (var e in shift.events)
                if (e != null) bag.Add(e);
            // Shuffle so each run of the shift feels a little different.
            for (int i = bag.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (bag[i], bag[j]) = (bag[j], bag[i]);
            }
        }

        private void Update()
        {
            if (!GameManager.IsPlaying || shift == null) return;
            float dt = Time.deltaTime;

            if (Current != null)
            {
                Current.definition.Tick(Context, Current, dt);
                Current.remaining -= dt;
                if (Current.remaining <= 0f || Current.endRequested) EndCurrent();
                return;
            }

            if (EventsStarted >= shift.maxEvents) return;
            timer -= dt;
            if (timer > 0f) return;

            // Do not start something new when the shift is nearly over.
            if (customers != null && customers.Total - customers.Resolved < 2) return;

            if (!TryStartNext()) timer = 3f;
        }

        private bool TryStartNext()
        {
            if (bag.Count == 0) RefillBag();
            for (int i = 0; i < bag.Count; i++)
            {
                var candidate = bag[i];
                if (!candidate.CanStart(Context)) continue;
                bag.RemoveAt(i);
                StartEvent(candidate);
                return Current != null;
            }
            return false;
        }

        /// <summary>Starts a specific event now. Used by the scheduler, tests and debugging.</summary>
        public bool StartEvent(DinerEventDefinition definition)
        {
            if (definition == null || Current != null) return false;

            var run = new EventRuntime
            {
                definition = definition,
                duration = definition.duration,
                remaining = definition.duration,
                description = definition.bannerText
            };
            definition.Begin(Context, run);
            if (run.endRequested)
            {
                // The event decided it could not run fairly after all: undo and skip it.
                definition.End(Context, run);
                return false;
            }

            Current = run;
            EventsStarted++;
            EventStarted?.Invoke(run);
            return true;
        }

        private void EndCurrent()
        {
            if (Current == null) return;
            var run = Current;
            Current = null;
            run.definition.End(Context, run);
            // A soft "back to normal" cue, unless the event has its own (the power coming back on).
            if (!run.definition.PlaysOwnEndSound && GameManager.IsPlaying && audioManager != null) audioManager.Play(Sfx.EventEnd, 0.7f);
            timer = shift != null ? shift.eventGap : 0f;
            EventEnded?.Invoke(run);
        }
    }
}
