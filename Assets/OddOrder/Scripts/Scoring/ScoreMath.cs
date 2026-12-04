using System;
using System.Text;
using UnityEngine;

namespace OddOrder
{
    /// <summary>Every number behind tips, score and reputation. Edit on the GameDatabase asset.</summary>
    [Serializable]
    public class ScoreTuning
    {
        [Tooltip("Served with at least this share of patience left = 'speedy' and the full tip.")]
        [Range(0.05f, 1f)] public float speedyPatienceRatio = 0.45f;
        [Tooltip("Share of the tip that is still paid when the customer was almost out of patience.")]
        [Range(0f, 1f)] public float slowestTipFactor = 0.5f;
        [Tooltip("Tip factor by number of mistakes: index 0 = no mistakes. The last value is reused beyond the list.")]
        public float[] accuracyTipFactors = { 1f, 0.75f, 0.5f, 0.3f };

        [Header("Score")]
        [Min(0)] public int pointsPerTipCoin = 10;
        [Min(0)] public int perfectBonusPoints = 50;
        [Min(0)] public int speedyBonusPoints = 25;

        [Header("Reputation (0-100 scale)")]
        public int reputationPerfect = 7;
        public int reputationGood = 4;
        public int reputationSloppy = 2;
        public int reputationWalkout = -12;
    }

    public enum ServeGrade { Perfect, Good, Sloppy }

    /// <summary>Everything the score rules need to know about one served order.</summary>
    public struct ServeInput
    {
        public int baseTip;
        public int basePoints;
        /// <summary>Patience left when served, 0..1.</summary>
        public float patienceRatio;
        public int mistakes;
        public float customerTipMultiplier;
        public float perfectTipMultiplier;
        public float mistakeTipMultiplier;
        /// <summary>Bonus share earned from the optional garnish (0 when not garnished).</summary>
        public float garnishBonus;
        /// <summary>Bonus share for zero-mistake orders while a critic is watching (0 when no critic).</summary>
        public float criticBonus;
        /// <summary>Bonus share paid on every order while a rush is on (0 when there is none).</summary>
        public float rushBonus;
    }

    public struct ServeOutcome
    {
        public int tip;
        public int points;
        public int reputationDelta;
        public ServeGrade grade;
        public bool accurate;
        public bool speedy;
        public int mistakes;
        public bool garnishBonusApplied;
        public bool criticBonusApplied;
        public bool rushBonusApplied;
        /// <summary>The guest was nearly out of patience: the tip was cut for slow service.</summary>
        public bool late;
        /// <summary>Plain-language explanation shown to the player.</summary>
        public string summary;
    }

    /// <summary>Pure scoring rules - no Unity scene state, so they are unit tested.</summary>
    public static class ScoreMath
    {
        /// <summary>Below this share of patience left a serve counts as late (matches the guest's "hurry" warning).</summary>
        public const float LateRatio = 0.22f;

        public static float AccuracyFactor(ScoreTuning tuning, int mistakes)
        {
            var factors = tuning.accuracyTipFactors;
            if (factors == null || factors.Length == 0) return 1f;
            return factors[Mathf.Clamp(mistakes, 0, factors.Length - 1)];
        }

        public static float PatienceFactor(ScoreTuning tuning, float patienceRatio)
        {
            float t = Mathf.Clamp01(patienceRatio / Mathf.Max(0.01f, tuning.speedyPatienceRatio));
            return Mathf.Lerp(tuning.slowestTipFactor, 1f, t);
        }

        public static ServeOutcome Evaluate(ScoreTuning tuning, ServeInput input)
        {
            bool accurate = input.mistakes <= 0;
            bool speedy = input.patienceRatio >= tuning.speedyPatienceRatio;

            float multiplier = Mathf.Max(0f, input.customerTipMultiplier);
            multiplier *= accurate ? input.perfectTipMultiplier : input.mistakeTipMultiplier;

            bool garnish = input.garnishBonus > 0f;
            bool critic = accurate && input.criticBonus > 0f;
            bool rush = input.rushBonus > 0f;
            float bonusShare = 1f + (garnish ? input.garnishBonus : 0f) + (critic ? input.criticBonus : 0f) + (rush ? input.rushBonus : 0f);

            float raw = input.baseTip * PatienceFactor(tuning, input.patienceRatio)
                        * AccuracyFactor(tuning, input.mistakes) * multiplier * bonusShare;
            int tip = Mathf.Max(1, Mathf.RoundToInt(raw));

            ServeGrade grade;
            if (accurate && speedy) grade = ServeGrade.Perfect;
            else if (accurate || (input.mistakes == 1 && speedy)) grade = ServeGrade.Good;
            else grade = ServeGrade.Sloppy;

            int points = input.basePoints + tip * tuning.pointsPerTipCoin;
            if (accurate) points += tuning.perfectBonusPoints;
            if (speedy) points += tuning.speedyBonusPoints;

            int reputation = grade == ServeGrade.Perfect ? tuning.reputationPerfect
                : grade == ServeGrade.Good ? tuning.reputationGood
                : tuning.reputationSloppy;

            var sb = new StringBuilder();
            sb.Append(grade == ServeGrade.Perfect ? "Perfect!" : grade == ServeGrade.Good ? "Nice!" : "Served.");
            if (!accurate) sb.Append(input.mistakes == 1 ? " 1 mistake cut the tip." : $" {input.mistakes} mistakes cut the tip.");
            bool late = input.patienceRatio < LateRatio;
            if (late) sb.Append(" Late service cut the tip.");
            if (!speedy) sb.Append(" A faster serve tips more.");
            if (garnish) sb.Append(" Photo bonus!");
            if (critic) sb.Append(" Critic bonus!");
            if (rush) sb.Append(" Rush bonus!");

            return new ServeOutcome
            {
                tip = tip,
                points = points,
                reputationDelta = reputation,
                grade = grade,
                accurate = accurate,
                speedy = speedy,
                mistakes = Mathf.Max(0, input.mistakes),
                garnishBonusApplied = garnish,
                criticBonusApplied = critic,
                rushBonusApplied = rush,
                late = late,
                summary = sb.ToString()
            };
        }
    }

    /// <summary>End-of-shift totals shown on the results screen.</summary>
    [Serializable]
    public struct ShiftResult
    {
        public int shiftIndex;
        public string shiftName;
        public int customers;
        public int served;
        public int perfect;
        public int walkouts;
        public int mistakes;
        public int tips;
        public int score;
        public int reputation;
        public int stars;
        public int bestTip;
        public bool newBestScore;
    }
}
