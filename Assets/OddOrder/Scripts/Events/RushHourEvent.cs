using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// A surprise rush: a tour bus parks outside and guests arrive faster for a while. To keep it fair they
    /// are more patient than usual and tip extra on every order, so a rush is a chance as much as a challenge.
    /// The shift still ends after the same number of guests - the rush only brings them in sooner.
    /// </summary>
    [CreateAssetMenu(menuName = "Odd Order/Events/Surprise Rush", fileName = "Event_SurpriseRush")]
    public class RushHourEvent : DinerEventDefinition
    {
        [Tooltip("How much faster guests arrive. 2 = twice as often.")]
        [Range(1f, 3f)] public float arrivalSpeed = 1.9f;
        [Tooltip("Patience of guests arriving during the rush. 1.25 = 25% more patient.")]
        [Range(1f, 2f)] public float patienceFactor = 1.25f;
        [Tooltip("Extra tip share on every order served during the rush. 0.25 = +25%.")]
        [Range(0f, 1f)] public float tipBonus = 0.25f;
        [Tooltip("The rush only starts when at least this many guests have not arrived yet, so it never lands on the last orders.")]
        [Min(1)] public int minGuestsLeft = 3;

        public override bool CanStart(EventContext context) =>
            context.customers != null && context.customers.NotYetArrived >= minGuestsLeft;

        public override void Begin(EventContext context, EventRuntime run)
        {
            context.customers.ArrivalSpeedMultiplier = arrivalSpeed;
            context.customers.PatienceFactor = patienceFactor;
            context.customers.HurryNextArrival(1f);
            context.score.RushBonus = tipBonus;

            run.description = bannerText
                .Replace("{patience}", Mathf.RoundToInt((patienceFactor - 1f) * 100f).ToString())
                .Replace("{bonus}", Mathf.RoundToInt(tipBonus * 100f).ToString());

            if (context.audio != null) context.audio.Play(Sfx.RushBell);
            if (context.layout != null && context.layout.doorPoint != null)
                Fx.Sparkle(context.layout.doorPoint.position + Vector3.up * 1.4f, Palette.Amber, 10, 1.1f);
        }

        public override void End(EventContext context, EventRuntime run)
        {
            if (context.customers != null)
            {
                context.customers.ArrivalSpeedMultiplier = 1f;
                context.customers.PatienceFactor = 1f;
            }
            if (context.score != null) context.score.RushBonus = 0f;
        }
    }
}