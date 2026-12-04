using UnityEngine;

namespace OddOrder
{
    /// <summary>Which procedural placeholder body to build (see CustomerModelFactory).</summary>
    public enum CustomerLook { Alien, Raccoon, Critic, Influencer, Ghost }

    /// <summary>How the customer moves when they react to being served.</summary>
    public enum ReactionStyle { Levitate, Scamper, Nod, Pose, Wobble }

    /// <summary>
    /// A customer personality. Everything that makes a customer feel different - patience,
    /// tipping, quirks and lines - lives here so new characters need no code changes.
    /// </summary>
    [CreateAssetMenu(menuName = "Odd Order/Customer", fileName = "Customer_New")]
    public class CustomerDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [Tooltip("Short role shown next to the name, e.g. 'Alien tourist'.")]
        public string title;
        [Tooltip("Shown on the order ticket so the player always knows this customer's rule.")]
        [TextArea(1, 2)] public string traitNote;

        [Header("Behaviour")]
        [Tooltip("Multiplies the dish patience. Above 1 = more patient.")]
        [Min(0.2f)] public float patienceMultiplier = 1f;
        [Tooltip("Multiplies every tip from this customer.")]
        [Min(0f)] public float tipMultiplier = 1f;
        [Tooltip("Extra tip multiplier when the dish was prepared with zero mistakes.")]
        [Min(0f)] public float perfectTipMultiplier = 1f;
        [Tooltip("Extra tip multiplier when the dish had at least one mistake.")]
        [Min(0f)] public float mistakeTipMultiplier = 1f;
        [Tooltip("If set, this customer always offers the optional garnish bonus.")]
        public bool wantsPhotoPlate;
        [Tooltip("Tip bonus (0.5 = +50%) for adding the optional garnish.")]
        [Min(0f)] public float photoTipBonus = 0.5f;
        public DishDefinition favoriteDish;
        [Tooltip("How much more likely the favourite dish is than the others.")]
        [Min(1f)] public float favoriteWeight = 3f;

        [Header("Look and sound")]
        public CustomerLook look;
        public ReactionStyle reaction;
        public Color primaryColor = Color.white;
        public Color secondaryColor = Color.gray;
        public Color accentColor = Color.yellow;
        [Range(0.5f, 2f)] public float voicePitch = 1f;
        public Sprite portrait;
        [Tooltip("Optional: final character art. Overrides the placeholder. Should contain a CustomerVisual.")]
        public GameObject modelPrefab;

        [Header("Lines (one is picked at random)")]
        public string[] greetLines;
        public string[] waitingLines;
        public string[] perfectLines;
        public string[] happyLines;
        public string[] mehLines;
        public string[] leaveLines;

        public static string Pick(string[] lines)
        {
            if (lines == null || lines.Length == 0) return string.Empty;
            return lines[Random.Range(0, lines.Length)];
        }
    }
}
