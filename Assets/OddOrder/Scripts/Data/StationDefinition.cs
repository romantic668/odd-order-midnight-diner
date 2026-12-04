using UnityEngine;

namespace OddOrder
{
    public enum StationKind
    {
        /// <summary>Tapping adds an ingredient instantly.</summary>
        Ingredient,
        /// <summary>Tapping starts a short cooking action that must finish before the next step.</summary>
        Cooker,
        /// <summary>Optional finishing touch, only offered for photo requests.</summary>
        Garnish
    }

    public enum StationSound { Pop, Pour, Sizzle, Fry, Bubble, Sparkle }

    /// <summary>
    /// One tappable kitchen station. Recipes are simply ordered lists of these, so a new
    /// ingredient or appliance is a new asset plus a station object in the scene.
    /// </summary>
    [CreateAssetMenu(menuName = "Odd Order/Station", fileName = "Station_New")]
    public class StationDefinition : ScriptableObject
    {
        [Tooltip("Stable id used by save data, tests and the scene generator.")]
        public string id;
        [Tooltip("Short name shown on the station tag, e.g. 'Star Broth' or 'Stove'.")]
        public string displayName;
        [Tooltip("Instruction shown as a recipe step, e.g. 'Add Star Broth' or 'Simmer on the Stove'.")]
        public string stepInstruction;
        public StationKind kind = StationKind.Ingredient;
        [Tooltip("Seconds the action takes. 0 = instant. Only cookers should use a duration.")]
        [Min(0f)] public float workSeconds;
        public Color accent = Color.white;
        public StationSound sound = StationSound.Pop;

        [Header("Art")]
        [Tooltip("Icon used in order tickets, bubbles and station tags.")]
        public Sprite icon;
        [Tooltip("Key of the procedural placeholder model (see PropFactory).")]
        public string propKey;
        [Tooltip("Optional: final art for the item that lands on the plate. Overrides the placeholder.")]
        public GameObject itemPrefab;

        public bool IsTimed => workSeconds > 0.01f;
    }
}
