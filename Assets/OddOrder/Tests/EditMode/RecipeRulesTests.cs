using NUnit.Framework;

namespace OddOrder.Tests
{
    public class RecipeRulesTests
    {
        private TestContent content;

        [SetUp] public void SetUp() => content = new TestContent();
        [TearDown] public void TearDown() => content.Dispose();

        [Test]
        public void CorrectStation_Advances_WithoutMistake()
        {
            var order = content.NewOrder();
            var result = RecipeRules.Evaluate(order, content.Broth, default);
            Assert.AreEqual(TapVerdict.Advance, result.Verdict);
            Assert.IsTrue(result.Accepted);
            Assert.IsFalse(result.IsMistake);
        }

        [Test]
        public void WrongStation_IsTheOnlyMistake_AndNamesTheExpectedStep()
        {
            var order = content.NewOrder();
            var result = RecipeRules.Evaluate(order, content.Stove, default);
            Assert.AreEqual(TapVerdict.WrongStep, result.Verdict);
            Assert.IsTrue(result.IsMistake);
            StringAssert.Contains(content.Broth.stepInstruction, result.Message);
            StringAssert.Contains(content.Stove.displayName, result.Message);
        }

        [Test]
        public void NoActiveOrder_IsExplained_NotPunished()
        {
            var result = RecipeRules.Evaluate(null, content.Broth, default);
            Assert.AreEqual(TapVerdict.NoActiveOrder, result.Verdict);
            Assert.IsFalse(result.IsMistake);
            Assert.IsNotEmpty(result.Message);
        }

        [Test]
        public void BusyKitchen_IsExplained_NotPunished()
        {
            var order = content.NewOrder();
            var result = RecipeRules.Evaluate(order, content.Stove, new TapContext { kitchenBusy = true, busyStationName = "Stove" });
            Assert.AreEqual(TapVerdict.KitchenBusy, result.Verdict);
            Assert.IsFalse(result.IsMistake);
            StringAssert.Contains("Stove", result.Message);
        }

        [Test]
        public void BlockedStation_IsExplained_NotPunished_EvenWhenItIsTheWrongStation()
        {
            var order = content.NewOrder();
            var result = RecipeRules.Evaluate(order, content.Cheese, new TapContext { stationBlocked = true, blockerName = "A raccoon" });
            Assert.AreEqual(TapVerdict.StationBlocked, result.Verdict);
            Assert.IsFalse(result.IsMistake);
            StringAssert.Contains("A raccoon", result.Message);
        }

        [Test]
        public void FinishedDish_ExtraTap_IsExplained_NotPunished()
        {
            var order = content.NewOrder();
            order.StepIndex = order.StepCount;
            var result = RecipeRules.Evaluate(order, content.Broth, default);
            Assert.AreEqual(TapVerdict.DishAlreadyComplete, result.Verdict);
            Assert.IsFalse(result.IsMistake);
            Assert.IsNotEmpty(result.Message);
        }

        [Test]
        public void Garnish_NotOffered_IsExplained_NotPunished()
        {
            var order = content.NewOrder();
            order.StepIndex = order.StepCount;
            var result = RecipeRules.Evaluate(order, content.Garnish, new TapContext { garnishOffered = false });
            Assert.AreEqual(TapVerdict.GarnishNotOffered, result.Verdict);
            Assert.IsFalse(result.IsMistake);
        }

        [Test]
        public void Garnish_TooEarly_IsExplained_NotPunished()
        {
            var order = content.NewOrder();
            var result = RecipeRules.Evaluate(order, content.Garnish, new TapContext { garnishOffered = true });
            Assert.AreEqual(TapVerdict.GarnishTooEarly, result.Verdict);
            Assert.IsFalse(result.IsMistake);
            StringAssert.Contains(content.Broth.stepInstruction, result.Message);
        }

        [Test]
        public void Garnish_OnFinishedPlate_IsAccepted_Once()
        {
            var order = content.NewOrder();
            order.StepIndex = order.StepCount;
            var context = new TapContext { garnishOffered = true };

            var first = RecipeRules.Evaluate(order, content.Garnish, context);
            Assert.AreEqual(TapVerdict.Garnish, first.Verdict);
            Assert.IsTrue(first.Accepted);

            order.Garnished = true;
            var second = RecipeRules.Evaluate(order, content.Garnish, context);
            Assert.AreEqual(TapVerdict.GarnishAlreadyAdded, second.Verdict);
            Assert.IsFalse(second.IsMistake);
        }

        [Test]
        public void EveryRejectedTap_HasAMessage()
        {
            var fresh = content.NewOrder();
            var done = content.NewOrder(2);
            done.StepIndex = done.StepCount;

            var results = new[]
            {
                RecipeRules.Evaluate(null, content.Broth, default),
                RecipeRules.Evaluate(fresh, content.Stove, default),
                RecipeRules.Evaluate(fresh, content.Broth, new TapContext { kitchenBusy = true }),
                RecipeRules.Evaluate(fresh, content.Broth, new TapContext { stationBlocked = true }),
                RecipeRules.Evaluate(done, content.Broth, default),
                RecipeRules.Evaluate(done, content.Garnish, default),
                RecipeRules.Evaluate(fresh, content.Garnish, new TapContext { garnishOffered = true })
            };
            foreach (var result in results)
            {
                Assert.IsFalse(result.Accepted);
                Assert.IsFalse(string.IsNullOrWhiteSpace(result.Message), result.Verdict + " has no explanation");
            }
        }
    }
}
