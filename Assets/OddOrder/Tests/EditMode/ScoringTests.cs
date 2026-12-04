using NUnit.Framework;
using UnityEngine;

namespace OddOrder.Tests
{
    public class ScoringTests
    {
        private static ServeInput Input(float patience = 1f, int mistakes = 0) => new ServeInput
        {
            baseTip = 10,
            basePoints = 100,
            patienceRatio = patience,
            mistakes = mistakes,
            customerTipMultiplier = 1f,
            perfectTipMultiplier = 1f,
            mistakeTipMultiplier = 1f
        };

        [Test]
        public void FastAndAccurate_IsPerfect_WithFullTip()
        {
            var tuning = new ScoreTuning();
            var outcome = ScoreMath.Evaluate(tuning, Input());
            Assert.AreEqual(ServeGrade.Perfect, outcome.grade);
            Assert.AreEqual(10, outcome.tip);
            Assert.AreEqual(tuning.reputationPerfect, outcome.reputationDelta);
            Assert.IsNotEmpty(outcome.summary);
        }

        [Test]
        public void Mistakes_ReduceTheTip_ButNeverBelowOne()
        {
            var tuning = new ScoreTuning();
            int clean = ScoreMath.Evaluate(tuning, Input()).tip;
            int one = ScoreMath.Evaluate(tuning, Input(1f, 1)).tip;
            int many = ScoreMath.Evaluate(tuning, Input(0.01f, 12)).tip;
            Assert.Less(one, clean);
            Assert.LessOrEqual(many, one);
            Assert.GreaterOrEqual(many, 1);
        }

        [Test]
        public void SlowService_ReducesTheTip_AndSaysSo()
        {
            var tuning = new ScoreTuning();
            var fast = ScoreMath.Evaluate(tuning, Input(0.9f));
            var slow = ScoreMath.Evaluate(tuning, Input(0.05f));
            Assert.Less(slow.tip, fast.tip);
            Assert.IsFalse(slow.speedy);
            StringAssert.Contains("faster", slow.summary.ToLowerInvariant());
        }

        [Test]
        public void MistakeSummary_ExplainsTheTipCut()
        {
            var outcome = ScoreMath.Evaluate(new ScoreTuning(), Input(1f, 2));
            StringAssert.Contains("mistake", outcome.summary.ToLowerInvariant());
        }

        [Test]
        public void CriticBonus_OnlyAppliesToMistakeFreeOrders()
        {
            var tuning = new ScoreTuning();
            var clean = Input();
            clean.criticBonus = 0.5f;
            var sloppy = Input(1f, 1);
            sloppy.criticBonus = 0.5f;

            Assert.IsTrue(ScoreMath.Evaluate(tuning, clean).criticBonusApplied);
            Assert.AreEqual(15, ScoreMath.Evaluate(tuning, clean).tip);
            Assert.IsFalse(ScoreMath.Evaluate(tuning, sloppy).criticBonusApplied);
        }

        [Test]
        public void GarnishBonus_IsAPureUpside()
        {
            var tuning = new ScoreTuning();
            var plain = Input();
            var garnished = Input();
            garnished.garnishBonus = 0.5f;
            Assert.Greater(ScoreMath.Evaluate(tuning, garnished).tip, ScoreMath.Evaluate(tuning, plain).tip);
            Assert.AreEqual(ScoreMath.Evaluate(tuning, plain).reputationDelta, ScoreMath.Evaluate(tuning, garnished).reputationDelta);
        }

        [Test]
        public void CriticPersonality_DoublesPerfect_HalvesMistakes()
        {
            var tuning = new ScoreTuning();
            var perfect = Input();
            perfect.perfectTipMultiplier = 2f;
            perfect.mistakeTipMultiplier = 0.5f;
            var flawed = Input(1f, 1);
            flawed.perfectTipMultiplier = 2f;
            flawed.mistakeTipMultiplier = 0.5f;

            Assert.AreEqual(20, ScoreMath.Evaluate(tuning, perfect).tip);
            Assert.Less(ScoreMath.Evaluate(tuning, flawed).tip, 10);
        }

        [Test]
        public void ScoreKeeper_PaysEachOrderExactlyOnce()
        {
            var content = new TestContent();
            var go = new GameObject("ScoreKeeper Test");
            try
            {
                var keeper = go.AddComponent<ScoreKeeper>();
                keeper.ResetFor(null);
                var order = content.NewOrder(7);

                Assert.IsTrue(keeper.TryAward(order, out var first));
                int tips = keeper.Tips;
                int reputation = keeper.Reputation;
                Assert.Greater(first.tip, 0);

                Assert.IsFalse(keeper.TryAward(order, out _), "The same order was paid twice");
                Assert.IsFalse(keeper.RegisterWalkout(order), "A served order was also counted as a walk-out");
                Assert.AreEqual(tips, keeper.Tips);
                Assert.AreEqual(reputation, keeper.Reputation);
                Assert.AreEqual(1, keeper.Served);
                Assert.AreEqual(0, keeper.Walkouts);
            }
            finally
            {
                Object.DestroyImmediate(go);
                content.Dispose();
            }
        }

        [Test]
        public void ScoreKeeper_Walkout_CostsReputationOnce_AndResetClearsEverything()
        {
            var content = new TestContent();
            var go = new GameObject("ScoreKeeper Test");
            try
            {
                var keeper = go.AddComponent<ScoreKeeper>();
                keeper.ResetFor(null);
                int start = keeper.Reputation;
                var order = content.NewOrder(3);

                Assert.IsTrue(keeper.RegisterWalkout(order));
                Assert.IsFalse(keeper.RegisterWalkout(order));
                Assert.AreEqual(start + keeper.Tuning.reputationWalkout, keeper.Reputation);
                Assert.AreEqual(1, keeper.Walkouts);

                keeper.ResetFor(null);
                Assert.AreEqual(0, keeper.Walkouts);
                Assert.AreEqual(0, keeper.Tips);
                Assert.AreEqual(start, keeper.Reputation);
                // After a reset the same id belongs to a brand-new order and may be paid again.
                Assert.IsTrue(keeper.TryAward(content.NewOrder(3), out _));
            }
            finally
            {
                Object.DestroyImmediate(go);
                content.Dispose();
            }
        }
    }
}
