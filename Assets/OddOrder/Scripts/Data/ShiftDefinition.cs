using System.Collections.Generic;
using UnityEngine;

namespace OddOrder
{
    /// <summary>A difficulty level: which content appears and how forgiving the pacing is.</summary>
    [CreateAssetMenu(menuName = "Odd Order/Shift", fileName = "Shift_New")]
    public class ShiftDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public string tagline;
        [TextArea(1, 3)] public string description;
        public Color accent = Color.white;

        [Header("Store")]
        [Tooltip("Store product ID (the same ID is created in Google Play Console and App Store Connect) of the one-time purchase that unlocks this shift forever. Leave empty for a free shift.")]
        public string productId;

        /// <summary>True when this shift has to be bought once before it can be played.</summary>
        public bool IsPaid => !string.IsNullOrEmpty(productId);

        [Header("Customers")]
        [Tooltip("The shift ends once this many customers have been served or have left.")]
        [Min(1)] public int customerCount = 8;
        [Range(1, 3)] public int maxAtCounter = 2;
        [Min(0f)] public float firstArrivalDelay = 2.5f;
        [Tooltip("Seconds between a counter spot freeing up and the next arrival (min, max).")]
        public Vector2 arrivalGap = new Vector2(2.5f, 5f);
        [Tooltip("Multiplies every order's patience. Above 1 = more forgiving.")]
        [Min(0.2f)] public float patienceMultiplier = 1f;
        [Tooltip("Glow the next station to tap. The recipe ticket is always visible either way.")]
        public bool showStationHints = true;

        [Header("Pacing (difficulty rises during the shift)")]
        [Tooltip("Patience of the last customer compared with the first. 0.9 = 10% less patient by the end. 1 = flat.")]
        [Range(0.5f, 1f)] public float endPatienceFactor = 0.9f;
        [Tooltip("Arrival gaps by the last customer compared with the first. 0.85 = 15% shorter. 1 = flat.")]
        [Range(0.4f, 1f)] public float endArrivalGapFactor = 0.85f;

        /// <summary>0 for the first customer, 1 for the last. Drives the gentle in-shift difficulty ramp.</summary>
        public float RampAt(int customerNumber) => customerCount <= 1 ? 0f : Mathf.Clamp01(customerNumber / (float)(customerCount - 1));

        [Header("Content")]
        public List<DishDefinition> dishes = new List<DishDefinition>();
        public List<CustomerDefinition> customers = new List<CustomerDefinition>();
        public List<DinerEventDefinition> events = new List<DinerEventDefinition>();

        [Header("Events")]
        [Tooltip("Hard cap so a shift never becomes chaotic.")]
        [Range(0, 4)] public int maxEvents = 1;
        [Min(0f)] public float firstEventDelay = 25f;
        [Tooltip("Quiet seconds guaranteed between two events.")]
        [Min(0f)] public float eventGap = 20f;

        [Header("Reputation goals (0-100)")]
        [Range(0, 100)] public int startingReputation = 50;
        [Range(0, 100)] public int oneStarReputation = 40;
        [Range(0, 100)] public int twoStarReputation = 65;
        [Range(0, 100)] public int threeStarReputation = 85;

        public int StarsFor(int reputation)
        {
            if (reputation >= threeStarReputation) return 3;
            if (reputation >= twoStarReputation) return 2;
            if (reputation >= oneStarReputation) return 1;
            return 0;
        }
    }
}
