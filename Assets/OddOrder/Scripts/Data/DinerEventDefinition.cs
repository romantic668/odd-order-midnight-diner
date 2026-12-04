using UnityEngine;

namespace OddOrder
{
    /// <summary>Scene systems an event may use. Handed to every event callback by the EventDirector.</summary>
    public class EventContext
    {
        public GameDatabase database;
        public DinerLayout layout;
        public OrderManager orders;
        public KitchenController kitchen;
        public CustomerSpawner customers;
        public ScoreKeeper score;
        public AudioManager audio;
        public Transform sceneRoot;
    }

    /// <summary>Per-run state of the event that is currently active. Events keep nothing on the asset itself.</summary>
    public class EventRuntime
    {
        public DinerEventDefinition definition;
        public float duration;
        public float remaining;
        /// <summary>Set to end the event early (e.g. the raccoon was shooed).</summary>
        public bool endRequested;
        /// <summary>Banner text with this run's specifics filled in.</summary>
        public string description;

        // Scratch space for event implementations.
        public KitchenStation station;
        public Order orderA;
        public Order orderB;
        public GameObject spawned;
        public int counter;
    }

    /// <summary>
    /// Base class for a diner event. Each event type is a small ScriptableObject subclass, so
    /// new variants are new assets and new behaviours are new subclasses - the director, HUD
    /// and shift logic never change.
    /// </summary>
    public abstract class DinerEventDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [Tooltip("What changed, in plain words. Shown in the banner together with a countdown.")]
        [TextArea(2, 4)] public string bannerText;
        [Tooltip("Seconds the event (and its banner) lasts.")]
        [Min(1f)] public float duration = 12f;
        public Color accent = Color.white;
        [Tooltip("Short label for the banner badge, e.g. 'POWER'.")]
        public string badge;

        /// <summary>Override and return true when End() already plays its own closing sound.</summary>
        public virtual bool PlaysOwnEndSound => false;

        /// <summary>Return false if the event would be unfair or pointless right now; the director retries later.</summary>
        public virtual bool CanStart(EventContext context) => true;

        /// <summary>Apply the effect. Fill in run.description if the banner needs specifics.</summary>
        public abstract void Begin(EventContext context, EventRuntime run);

        public virtual void Tick(EventContext context, EventRuntime run, float deltaTime) { }

        /// <summary>Undo everything Begin changed. Also called when a shift is restarted mid-event.</summary>
        public abstract void End(EventContext context, EventRuntime run);
    }
}
