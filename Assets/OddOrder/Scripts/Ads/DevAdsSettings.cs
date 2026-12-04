using UnityEngine;

namespace OddOrder
{
    /// <summary>What the development ad mock does with the next ad.</summary>
    public enum MockAdOutcome { Complete, SkipEarly, ShowFails, NoFill }

    /// <summary>
    /// Development-only switch for the fake ad network. It exists only in the Unity Editor and in builds made with
    /// "Development Build" ticked. In every release build <see cref="Available"/> is a compile-time false and the
    /// mock provider class is not compiled, so it cannot run. The mock never touches the ad SDK or earns anything.
    /// </summary>
    public static class DevAdsSettings
    {
        private const string EnabledKey = "OddOrder.Dev.MockAds";
        private const string OutcomeKey = "OddOrder.Dev.MockAdOutcome";

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public const bool Available = true;

        /// <summary>Whether the fake ad network replaces the real SDK. Off by default; takes effect the next time the game starts.</summary>
        public static bool MockEnabled
        {
            get => (Application.isEditor || Debug.isDebugBuild) && PlayerPrefs.GetInt(EnabledKey, 0) == 1;
            set { PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static MockAdOutcome Outcome
        {
            get => (MockAdOutcome)Mathf.Clamp(PlayerPrefs.GetInt(OutcomeKey, 0), 0, 3);
            set { PlayerPrefs.SetInt(OutcomeKey, (int)value); PlayerPrefs.Save(); }
        }
#else
        public const bool Available = false;
        public static bool MockEnabled => false;
        public static MockAdOutcome Outcome => MockAdOutcome.Complete;
#endif
    }
}