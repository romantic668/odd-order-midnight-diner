using System.Collections.Generic;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// A raccoon hops onto one ingredient station. Tap it a few times to shoo it away early, or
    /// wait it out. Orders that still need that ingredient do not lose patience meanwhile.
    /// </summary>
    [CreateAssetMenu(menuName = "Odd Order/Events/Raccoon Raid", fileName = "Event_RaccoonRaid")]
    public class RaccoonRaidEvent : DinerEventDefinition
    {
        [Min(1)] public int tapsToShoo = 3;
        public string critterName = "A raccoon";
        public Color furColor = new Color(0.56f, 0.57f, 0.65f);

        public override bool CanStart(EventContext context)
        {
            return PickStation(context) != null;
        }

        private KitchenStation PickStation(EventContext context)
        {
            if (context.layout == null) return null;
            var candidates = new List<KitchenStation>();
            foreach (var station in context.layout.stations)
            {
                if (station == null || station.definition == null) continue;
                if (station.definition.kind != StationKind.Ingredient) continue;
                if (station.Blocked || station.Working) continue;
                candidates.Add(station);
            }
            return candidates.Count == 0 ? null : candidates[Random.Range(0, candidates.Count)];
        }

        public override void Begin(EventContext context, EventRuntime run)
        {
            var station = PickStation(context);
            run.station = station;
            run.counter = tapsToShoo;
            if (station == null)
            {
                run.endRequested = true;
                return;
            }

            var pest = RaccoonPest.Spawn(station, furColor);
            run.spawned = pest.gameObject;
            station.SetBlocked(critterName, () => Poke(context, run));
            context.kitchen.RefreshHints();
            if (context.audio != null) context.audio.Play(Sfx.Critter);

            run.description = bannerText.Replace("{station}", station.definition.displayName).Replace("{taps}", tapsToShoo.ToString());
        }

        private void Poke(EventContext context, EventRuntime run)
        {
            if (run.endRequested) return;
            run.counter--;
            if (run.spawned != null)
            {
                var pest = run.spawned.GetComponent<RaccoonPest>();
                if (pest != null) pest.Flinch();
            }

            if (run.counter <= 0)
            {
                run.endRequested = true;
                if (context.audio != null) context.audio.Play(Sfx.Shoo);
            }
            else if (context.audio != null)
            {
                context.audio.Play(Sfx.Critter, 0.8f, 1.2f);
            }
        }

        public override void End(EventContext context, EventRuntime run)
        {
            if (run.station != null) run.station.ClearBlocked();
            if (run.spawned != null)
            {
                var pest = run.spawned.GetComponent<RaccoonPest>();
                if (pest != null) pest.RunAway();
                else Destroy(run.spawned);
            }
            context.kitchen.RefreshHints();
        }
    }
}
