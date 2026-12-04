using System.Linq;
using NUnit.Framework;
using OddOrder.EditorTools;
using UnityEditor;

namespace OddOrder.Tests
{
    /// <summary>Checks the generated content assets are complete and fair. Requires "Odd Order > Build Everything" to have run.</summary>
    public class ContentIntegrityTests
    {
        private GameDatabase db;

        [SetUp]
        public void SetUp()
        {
            db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ArtAssets.DatabasePath);
            if (db == null) Assert.Ignore("No GameDatabase yet. Run Odd Order > Build Everything first.");
        }

        [Test]
        public void FirstPlayable_HasThePromisedAmountOfContent()
        {
            Assert.GreaterOrEqual(db.dishes.Length, 4, "dishes");
            Assert.GreaterOrEqual(db.customers.Length, 5, "customers");
            Assert.GreaterOrEqual(db.events.Length, 5, "events");
            Assert.GreaterOrEqual(db.shifts.Length, 3, "shifts");
            Assert.AreEqual(db.events.Length, db.events.Select(e => e.GetType()).Distinct().Count(), "event types should be distinct");
        }

        [Test]
        public void Dishes_HaveShortValidRecipes()
        {
            foreach (var dish in db.dishes)
            {
                Assert.IsNotNull(dish);
                Assert.IsNotEmpty(dish.displayName);
                Assert.That(dish.steps.Count, Is.InRange(3, 5), dish.displayName + " recipe length");
                Assert.Greater(dish.patienceSeconds, 15f, dish.displayName + " patience");
                Assert.IsNotNull(dish.icon, dish.displayName + " icon");
                foreach (var step in dish.steps)
                {
                    Assert.IsNotNull(step, dish.displayName + " has an empty step");
                    Assert.Contains(step, db.stations, dish.displayName + " uses a station missing from the database");
                    Assert.AreNotEqual(StationKind.Garnish, step.kind, "Garnish is optional and must not be a recipe step");
                    Assert.IsNotEmpty(step.stepInstruction);
                }
                // The same station twice in a row would look like a stuck game.
                for (int i = 1; i < dish.steps.Count; i++)
                    Assert.AreNotEqual(dish.steps[i - 1], dish.steps[i], dish.displayName + " repeats a station back to back");
            }
        }

        [Test]
        public void Stations_AreConsistent()
        {
            Assert.AreEqual(db.stations.Length, db.stations.Select(s => s.id).Distinct().Count(), "station ids must be unique");
            Assert.AreEqual(1, db.stations.Count(s => s.kind == StationKind.Garnish), "exactly one garnish station");
            foreach (var station in db.stations)
            {
                Assert.IsNotEmpty(station.displayName);
                Assert.IsNotNull(station.icon, station.displayName + " icon");
                if (station.kind == StationKind.Cooker) Assert.IsTrue(station.IsTimed, station.displayName + " should take time");
                else Assert.IsFalse(station.IsTimed, station.displayName + " should be instant");
            }
        }

        [Test]
        public void Customers_HaveLinesAndAStatedRule()
        {
            Assert.AreEqual(db.customers.Length, db.customers.Select(c => c.look).Distinct().Count(), "each personality has its own look");
            foreach (var customer in db.customers)
            {
                Assert.IsNotEmpty(customer.displayName);
                Assert.IsNotEmpty(customer.traitNote, customer.displayName + " must state their rule on the ticket");
                foreach (var lines in new[] { customer.greetLines, customer.waitingLines, customer.perfectLines, customer.happyLines, customer.mehLines, customer.leaveLines })
                {
                    Assert.IsNotNull(lines);
                    Assert.Greater(lines.Length, 0, customer.displayName + " is missing lines");
                    foreach (var line in lines) Assert.LessOrEqual(line.Length, 40, $"'{line}' is too long for a speech pill");
                }
            }
        }

        [Test]
        public void Events_ExplainThemselves()
        {
            foreach (var e in db.events)
            {
                Assert.IsNotEmpty(e.title);
                Assert.IsNotEmpty(e.badge);
                Assert.Greater(e.bannerText.Length, 30, e.title + " needs a real explanation");
                Assert.That(e.duration, Is.InRange(5f, 45f), e.title + " duration");
            }
        }

        [Test]
        public void Shifts_AreOrderedByDifficulty_AndCapEvents()
        {
            for (int i = 0; i < db.shifts.Length; i++)
            {
                var shift = db.shifts[i];
                Assert.Greater(shift.dishes.Count, 0);
                Assert.Greater(shift.customers.Count, 0);
                Assert.That(shift.maxEvents, Is.InRange(0, 4));
                Assert.Less(shift.oneStarReputation, shift.twoStarReputation);
                Assert.Less(shift.twoStarReputation, shift.threeStarReputation);
                Assert.GreaterOrEqual(shift.startingReputation, 0);
                foreach (var dish in shift.dishes) Assert.Contains(dish, db.dishes);
                foreach (var customer in shift.customers) Assert.Contains(customer, db.customers);
                foreach (var e in shift.events) Assert.Contains(e, db.events);

                // A flawless shift must always be able to reach three stars.
                int best = shift.startingReputation + shift.customerCount * db.scoring.reputationPerfect;
                Assert.GreaterOrEqual(best, shift.threeStarReputation, shift.displayName + " cannot reach three stars");

                if (i == 0) continue;
                Assert.GreaterOrEqual(shift.customerCount, db.shifts[i - 1].customerCount);
                Assert.LessOrEqual(shift.patienceMultiplier, db.shifts[i - 1].patienceMultiplier);
            }
        }
    }
}
