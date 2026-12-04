using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// An influencer wants photogenic plates. While this runs, any finished dish may get the
    /// optional Garnish as a final touch for a bonus tip. Skipping it costs nothing.
    /// </summary>
    [CreateAssetMenu(menuName = "Odd Order/Events/Photo Request", fileName = "Event_PhotoRequest")]
    public class PhotoRequestEvent : DinerEventDefinition
    {
        [Tooltip("Extra tip share for a garnished plate. 0.4 = +40%.")]
        [Range(0f, 2f)] public float garnishTipBonus = 0.4f;

        public override bool CanStart(EventContext context)
        {
            // Only offer the challenge if the kitchen actually has a garnish station.
            if (context.layout == null) return false;
            foreach (var station in context.layout.stations)
                if (station != null && station.definition != null && station.definition.kind == StationKind.Garnish) return true;
            return false;
        }

        public override void Begin(EventContext context, EventRuntime run)
        {
            context.kitchen.PhotoEventBonus = garnishTipBonus;
            context.kitchen.RefreshHints();
            run.description = bannerText.Replace("{bonus}", Mathf.RoundToInt(garnishTipBonus * 100f).ToString());
            if (context.audio != null) context.audio.Play(Sfx.Shutter);
        }

        public override void End(EventContext context, EventRuntime run)
        {
            context.kitchen.PhotoEventBonus = 0f;
            context.kitchen.RefreshHints();
        }
    }
}
