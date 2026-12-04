using System;
using UnityEngine;

namespace OddOrder
{
    /// <summary>Base materials every procedural model is tinted from. Referencing them here keeps the shaders in builds.</summary>
    [Serializable]
    public class ArtLibrary
    {
        public Material toonBase;
        public Material toonTransparent;
        public Material glow;
        public Material glowBlend;
        public Material glowAdditive;
    }

    /// <summary>Optional recorded audio. Any empty slot falls back to the built-in synthesised placeholder.</summary>
    [Serializable]
    public class AudioLibrary
    {
        [Serializable]
        public struct SfxOverride
        {
            public Sfx id;
            public AudioClip clip;
        }

        [Tooltip("Music during shifts. Must loop cleanly. Empty = built-in placeholder.")]
        public AudioClip music;
        [Tooltip("Music in the menus and on the results screen. Must loop cleanly. Empty = built-in placeholder.")]
        public AudioClip menuMusic;
        public SfxOverride[] sfx = Array.Empty<SfxOverride>();
    }

    /// <summary>
    /// The single content root. Core systems only ever read from here, so dishes, customers,
    /// events and shifts can be added or re-balanced in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Odd Order/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        public StationDefinition[] stations = Array.Empty<StationDefinition>();
        public DishDefinition[] dishes = Array.Empty<DishDefinition>();
        public CustomerDefinition[] customers = Array.Empty<CustomerDefinition>();
        public DinerEventDefinition[] events = Array.Empty<DinerEventDefinition>();
        public ShiftDefinition[] shifts = Array.Empty<ShiftDefinition>();

        public ScoreTuning scoring = new ScoreTuning();
        public ArtLibrary art = new ArtLibrary();
        public AudioLibrary audio = new AudioLibrary();

        public StationDefinition FindStation(string id)
        {
            foreach (var s in stations) if (s != null && s.id == id) return s;
            return null;
        }
    }
}
