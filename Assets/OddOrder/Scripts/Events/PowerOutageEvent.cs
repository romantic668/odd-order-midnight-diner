using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// The lights dim for a few seconds. Station tags and the HUD stay fully lit, and customers
    /// are understanding: patience drains more slowly while it lasts.
    /// </summary>
    [CreateAssetMenu(menuName = "Odd Order/Events/Power Outage", fileName = "Event_PowerOutage")]
    public class PowerOutageEvent : DinerEventDefinition
    {
        [Tooltip("How bright the kitchen stays (never fully dark).")]
        [Range(0.12f, 0.9f)] public float lightLevel = 0.22f;
        [Tooltip("Patience drain speed while the power is out. 0.5 = half speed.")]
        [Range(0f, 1f)] public float patienceDrain = 0.5f;

        public override bool PlaysOwnEndSound => true;

        public override void Begin(EventContext context, EventRuntime run)
        {
            if (context.layout != null && context.layout.lighting != null)
                context.layout.lighting.SetPower(lightLevel);
            context.orders.PatienceDrainMultiplier = patienceDrain;
            if (context.audio != null)
            {
                context.audio.Play(Sfx.PowerDown);
                context.audio.SetMusicWarp(0.82f);
            }
            run.description = bannerText;
        }

        public override void End(EventContext context, EventRuntime run)
        {
            if (context.layout != null && context.layout.lighting != null)
                context.layout.lighting.SetPower(1f);
            context.orders.PatienceDrainMultiplier = 1f;
            if (context.audio != null)
            {
                context.audio.Play(Sfx.PowerUp, 0.8f);
                context.audio.SetMusicWarp(1f);
            }
        }
    }
}
