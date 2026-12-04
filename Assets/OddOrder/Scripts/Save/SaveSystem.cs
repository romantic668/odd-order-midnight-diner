using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OddOrder
{
    [Serializable]
    public class GameSettings
    {
        /// <summary>Mute switch for gameplay and UI sounds (the sound volume is kept while muted).</summary>
        public bool soundOn = true;
        /// <summary>Mute switch for the music (the music volume is kept while muted).</summary>
        public bool musicOn = true;
        /// <summary>Volume of gameplay and UI sounds, 0..1. Older saves without this value get 1.</summary>
        [Range(0f, 1f)] public float soundVolume = 1f;
        /// <summary>Volume of the music, 0..1. Older saves without this value get 1.</summary>
        [Range(0f, 1f)] public float musicVolume = 1f;
        /// <summary>Removes flashes, shake, flicker and bouncy motion.</summary>
        public bool reduceMotion;
    }

    [Serializable]
    public class SaveData
    {
        public int version = SaveSystem.CurrentVersion;
        /// <summary>
        /// Offline cache of the product IDs Google Play said the player owns, so purchased shifts are playable
        /// without a connection. The store is the source of truth: this list is replaced whenever Google Play
        /// answers, and it is never written by the development mock store.
        /// </summary>
        public List<string> ownedProducts = new List<string>();
        public int[] bestScores = new int[0];
        public int[] bestStars = new int[0];
        public int lifetimeTips;
        public bool seenHowToPlay;
        public GameSettings settings = new GameSettings();
    }

    /// <summary>
    /// Local-only save file (JSON in Application.persistentDataPath). No accounts, no network.
    /// A missing or damaged file simply resets to defaults instead of breaking the game.
    /// </summary>
    public static class SaveSystem
    {
        public const int CurrentVersion = 1;
        private const string FileName = "oddorder_save.json";

        private static SaveData data;

        /// <summary>Raised after any setting changes so audio and visuals can react.</summary>
        public static event Action SettingsChanged;

        /// <summary>Tests point this at a temp folder so they never touch real progress.</summary>
        public static string DirectoryOverride { get; set; }

        public static string FilePath =>
            Path.Combine(string.IsNullOrEmpty(DirectoryOverride) ? Application.persistentDataPath : DirectoryOverride, FileName);

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static GameSettings Settings => Data.settings;
        public static bool ReduceMotion => Data.settings.reduceMotion;

        public static void Load()
        {
            data = null;
            try
            {
                if (File.Exists(FilePath))
                    data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[OddOrder] Save file could not be read, starting fresh. ({e.Message})");
            }

            if (data == null) data = new SaveData();
            if (data.settings == null) data.settings = new GameSettings();
            data.settings.soundVolume = Mathf.Clamp01(data.settings.soundVolume);
            data.settings.musicVolume = Mathf.Clamp01(data.settings.musicVolume);
            if (data.bestScores == null) data.bestScores = new int[0];
            if (data.bestStars == null) data.bestStars = new int[0];
            if (data.ownedProducts == null) data.ownedProducts = new List<string>();
            data.version = CurrentVersion;
        }

        public static void Save()
        {
            if (data == null) return;
            try
            {
                string path = FilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                // Write to a temp file first so a crash mid-write cannot corrupt the save.
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[OddOrder] Save failed: {e.Message}");
            }
        }

        public static void NotifySettingsChanged(bool save = true)
        {
            if (save) Save();
            SettingsChanged?.Invoke();
        }

        public static int BestScore(int shiftIndex) =>
            shiftIndex >= 0 && shiftIndex < Data.bestScores.Length ? Data.bestScores[shiftIndex] : 0;

        public static int BestStars(int shiftIndex) =>
            shiftIndex >= 0 && shiftIndex < Data.bestStars.Length ? Data.bestStars[shiftIndex] : 0;

        /// <summary>
        /// Stores a finished shift and fills in the "new best" flag. Shifts are unlocked by
        /// <see cref="Entitlements"/>, never by results.
        /// </summary>
        public static ShiftResult RecordResult(ShiftResult result)
        {
            var d = Data;
            int index = Mathf.Max(0, result.shiftIndex);
            if (d.bestScores.Length <= index) Array.Resize(ref d.bestScores, index + 1);
            if (d.bestStars.Length <= index) Array.Resize(ref d.bestStars, index + 1);

            result.newBestScore = result.score > d.bestScores[index];
            if (result.newBestScore) d.bestScores[index] = result.score;
            if (result.stars > d.bestStars[index]) d.bestStars[index] = result.stars;
            d.lifetimeTips += Mathf.Max(0, result.tips);

            Save();
            return result;
        }

        /// <summary>Clears scores and tutorial state but keeps the player's settings and what they bought.</summary>
        public static void ResetProgress()
        {
            var settings = Data.settings;
            var owned = Data.ownedProducts;
            data = new SaveData { settings = settings, ownedProducts = owned };
            Save();
        }

        /// <summary>Forgets the cached data so the next access re-reads the file (used by tests).</summary>
        public static void Unload() => data = null;
    }
}
