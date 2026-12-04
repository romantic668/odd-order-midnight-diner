using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// A surprise critic takes a seat and watches. While they are here, every order served
    /// with zero mistakes earns a bonus tip. There is no penalty - only an upside.
    /// </summary>
    [CreateAssetMenu(menuName = "Odd Order/Events/Critic Visit", fileName = "Event_CriticVisit")]
    public class CriticVisitEvent : DinerEventDefinition
    {
        [Tooltip("Extra tip share for zero-mistake orders. 0.5 = +50%.")]
        [Range(0f, 2f)] public float accurateTipBonus = 0.5f;
        [Tooltip("Character used for the visiting critic. Leave empty to pick the first Critic-look customer.")]
        public CustomerDefinition criticCharacter;

        public override void Begin(EventContext context, EventRuntime run)
        {
            context.score.CriticBonus = accurateTipBonus;
            run.description = bannerText.Replace("{bonus}", Mathf.RoundToInt(accurateTipBonus * 100f).ToString());

            var character = criticCharacter;
            if (character == null && context.database != null)
            {
                foreach (var candidate in context.database.customers)
                    if (candidate != null && candidate.look == CustomerLook.Critic) { character = candidate; break; }
            }

            Transform spot = context.layout != null ? context.layout.criticSpot : null;
            if (character != null && spot != null)
            {
                var holder = new GameObject("Visiting Critic");
                holder.transform.SetPositionAndRotation(spot.position, spot.rotation);

                // A rival critic in different colours, so they are never mistaken for a regular customer.
                var guise = Instantiate(character);
                guise.modelPrefab = null;
                guise.primaryColor = Palette.TealDeep;
                guise.secondaryColor = Palette.Steel;
                guise.accentColor = Palette.Amber;
                var visual = CustomerModelFactory.Build(guise, holder.transform);
                Destroy(guise);
                visual.SetMood(Mood.Neutral);
                run.spawned = holder;
                Fx.PopIn(holder.transform, 0.35f);
                Fx.Puff(spot.position + Vector3.up * 0.8f, Palette.Cream, 5);
            }
            if (context.audio != null) context.audio.Play(Sfx.CriticSting);
        }

        public override void End(EventContext context, EventRuntime run)
        {
            context.score.CriticBonus = 0f;
            if (run.spawned != null)
            {
                Fx.Puff(run.spawned.transform.position + Vector3.up * 0.8f, Palette.Cream, 5);
                Destroy(run.spawned);
            }
        }
    }
}
