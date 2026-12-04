using System.Collections.Generic;
using UnityEngine;

namespace OddOrder
{
    /// <summary>A dish on the menu: a short, ordered recipe plus its reward values.</summary>
    [CreateAssetMenu(menuName = "Odd Order/Dish", fileName = "Dish_New")]
    public class DishDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea(1, 3)] public string blurb;

        [Tooltip("Stations the player taps, in order. Keep recipes short (3-5 steps).")]
        public List<StationDefinition> steps = new List<StationDefinition>();

        [Header("Rewards")]
        [Tooltip("Seconds of customer patience before shift and personality multipliers.")]
        [Min(5f)] public float patienceSeconds = 50f;
        [Min(1)] public int baseTip = 5;
        [Min(0)] public int basePoints = 100;

        [Header("Art")]
        public Color accent = Color.white;
        public Sprite icon;
        [Tooltip("Key of the procedural placeholder model for the finished dish (see PropFactory).")]
        public string propKey;
        [Tooltip("Optional: final art for the finished plate. Overrides the placeholder.")]
        public GameObject platePrefab;
    }
}
