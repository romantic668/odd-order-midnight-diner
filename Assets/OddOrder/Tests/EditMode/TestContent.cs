using System.Collections.Generic;
using UnityEngine;

namespace OddOrder.Tests
{
    /// <summary>Small in-memory menu so rule tests do not depend on the generated assets.</summary>
    public class TestContent
    {
        public readonly StationDefinition Broth = Station("broth", "Star Broth", "Ladle in Star Broth", StationKind.Ingredient, 0f);
        public readonly StationDefinition Cheese = Station("cheese", "Moon Cheese", "Add Moon Cheese", StationKind.Ingredient, 0f);
        public readonly StationDefinition Stove = Station("stove", "Stove", "Simmer on the Stove", StationKind.Cooker, 1.5f);
        public readonly StationDefinition Garnish = Station("garnish", "Garnish", "Add a Garnish", StationKind.Garnish, 0f);
        public readonly DishDefinition Soup;

        private readonly List<Object> created = new List<Object>();

        public TestContent()
        {
            Soup = ScriptableObject.CreateInstance<DishDefinition>();
            Soup.id = "soup";
            Soup.displayName = "Zero-Gravity Soup";
            Soup.steps = new List<StationDefinition> { Broth, Cheese, Stove };
            Soup.patienceSeconds = 30f;
            Soup.baseTip = 10;
            Soup.basePoints = 100;
            created.AddRange(new Object[] { Broth, Cheese, Stove, Garnish, Soup });
        }

        public Order NewOrder(int id = 1, float patience = 30f) => new Order(id, Soup, null, patience);

        public void Dispose()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private static StationDefinition Station(string id, string name, string instruction, StationKind kind, float seconds)
        {
            var s = ScriptableObject.CreateInstance<StationDefinition>();
            s.id = id;
            s.displayName = name;
            s.stepInstruction = instruction;
            s.kind = kind;
            s.workSeconds = seconds;
            return s;
        }
    }
}
