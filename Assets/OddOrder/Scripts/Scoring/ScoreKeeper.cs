using System;
using System.Collections.Generic;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Tracks tips, score and reputation for the running shift. Each order id can be paid
    /// out exactly once, whatever the caller does.
    /// </summary>
    public class ScoreKeeper : MonoBehaviour
    {
        [SerializeField] private GameDatabase database;

        private readonly HashSet<int> settledOrders = new HashSet<int>();

        public int Tips { get; private set; }
        public int Score { get; private set; }
        public int Reputation { get; private set; }
        public int Served { get; private set; }
        public int Perfect { get; private set; }
        public int Walkouts { get; private set; }
        public int Mistakes { get; private set; }
        public int BestTip { get; private set; }

        /// <summary>Set by the critic event: extra tip share for zero-mistake orders. 0 when no critic is watching.</summary>
        public float CriticBonus { get; set; }
        /// <summary>Set by the rush event: extra tip share on every order while the rush lasts. 0 otherwise.</summary>
        public float RushBonus { get; set; }

        public event Action Changed;

        public ScoreTuning Tuning => database != null ? database.scoring : fallbackTuning;
        private readonly ScoreTuning fallbackTuning = new ScoreTuning();

        public void Configure(GameDatabase db) => database = db;

        /// <param name="headStartReputation">Extra starting reputation from the optional rewarded ad (0 normally).</param>
        public void ResetFor(ShiftDefinition shift, int headStartReputation = 0)
        {
            settledOrders.Clear();
            Tips = Score = Served = Perfect = Walkouts = Mistakes = BestTip = 0;
            Reputation = Mathf.Clamp((shift != null ? shift.startingReputation : 50) + Mathf.Max(0, headStartReputation), 0, 100);
            CriticBonus = 0f;
            RushBonus = 0f;
            Changed?.Invoke();
        }

        /// <summary>Pays out a served order. Returns false (and pays nothing) if it was already settled.</summary>
        public bool TryAward(Order order, out ServeOutcome outcome)
        {
            outcome = default;
            if (order == null || !settledOrders.Add(order.Id)) return false;

            var customer = order.Customer != null ? order.Customer.Definition : null;
            var input = new ServeInput
            {
                baseTip = order.Dish.baseTip,
                basePoints = order.Dish.basePoints,
                patienceRatio = order.PatienceRatio,
                mistakes = order.Mistakes,
                customerTipMultiplier = customer != null ? customer.tipMultiplier : 1f,
                perfectTipMultiplier = customer != null ? customer.perfectTipMultiplier : 1f,
                mistakeTipMultiplier = customer != null ? customer.mistakeTipMultiplier : 1f,
                garnishBonus = order.Garnished ? order.GarnishBonus : 0f,
                criticBonus = CriticBonus,
                rushBonus = RushBonus
            };

            outcome = ScoreMath.Evaluate(Tuning, input);
            Tips += outcome.tip;
            Score += outcome.points;
            Served++;
            if (outcome.grade == ServeGrade.Perfect) Perfect++;
            Mistakes += outcome.mistakes;
            BestTip = Mathf.Max(BestTip, outcome.tip);
            Reputation = Mathf.Clamp(Reputation + outcome.reputationDelta, 0, 100);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Applies the reputation cost of a customer leaving unserved. Safe to call twice.</summary>
        public bool RegisterWalkout(Order order)
        {
            if (order == null || !settledOrders.Add(order.Id)) return false;
            Walkouts++;
            Mistakes += order.Mistakes;
            Reputation = Mathf.Clamp(Reputation + Tuning.reputationWalkout, 0, 100);
            Changed?.Invoke();
            return true;
        }

        public ShiftResult BuildResult(ShiftDefinition shift, int shiftIndex)
        {
            return new ShiftResult
            {
                shiftIndex = shiftIndex,
                shiftName = shift != null ? shift.displayName : "Shift",
                customers = shift != null ? shift.customerCount : Served + Walkouts,
                served = Served,
                perfect = Perfect,
                walkouts = Walkouts,
                mistakes = Mistakes,
                tips = Tips,
                score = Score,
                reputation = Reputation,
                stars = shift != null ? shift.StarsFor(Reputation) : 0,
                bestTip = BestTip
            };
        }
    }
}
