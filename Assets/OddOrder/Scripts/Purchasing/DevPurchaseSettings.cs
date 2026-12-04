using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Development-only switch for the fake store. It exists only in the Unity Editor and in builds made with
    /// "Development Build" ticked. In every release build <see cref="Available"/> is a compile-time false and the
    /// mock store class is not even compiled, so it cannot be turned on or grant anything.
    /// Never upload a Development Build to Google Play.
    /// </summary>
    public static class DevPurchaseSettings
    {
        private const string EnabledKey = "OddOrder.Dev.MockStore";
        private const string OutcomeKey = "OddOrder.Dev.MockOutcome";

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public const bool Available = true;

        /// <summary>Whether the fake store replaces Google Play. Off by default, takes effect the next time the game starts.</summary>
        public static bool MockEnabled
        {
            get => (Application.isEditor || Debug.isDebugBuild) && PlayerPrefs.GetInt(EnabledKey, 0) == 1;
            set { PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>What the fake store does with the next purchase, so every UI state can be tested.</summary>
        public static MockOutcome Outcome
        {
            get => (MockOutcome)Mathf.Clamp(PlayerPrefs.GetInt(OutcomeKey, 0), 0, 3);
            set { PlayerPrefs.SetInt(OutcomeKey, (int)value); PlayerPrefs.Save(); }
        }
#else
        public const bool Available = false;
        public static bool MockEnabled => false;
        public static MockOutcome Outcome => MockOutcome.Succeed;
#endif
    }

    public enum MockOutcome { Succeed, Cancel, Fail, Pending }
}
