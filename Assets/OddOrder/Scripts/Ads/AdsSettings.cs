using System;
using UnityEngine;

namespace OddOrder
{
    public enum AdsMode
    {
        /// <summary>No ads at all. Nothing is loaded and the game shows no ad buttons.</summary>
        Disabled,
        /// <summary>Google's official sample ad units. Safe to click and tap while developing; earns nothing. This is the default.</summary>
        Test,
        /// <summary>Your own AdMob ad unit IDs from the dashboard (below). Needs both app IDs and ad unit IDs.</summary>
        Live
    }

    /// <summary>"Is this app directed at children?" for ad requests (COPPA / "designed for families"). Unspecified = do not tag.</summary>
    public enum ChildDirectedSetting { Unspecified, ChildDirected, NotChildDirected }

    /// <summary>"Are these users under the age of consent?" for ad requests (GDPR). Unspecified = do not tag.</summary>
    public enum UnderAgeSetting { Unspecified, UnderAge, NotUnderAge }

    public enum AdContentRatingSetting { Unspecified, G, PG, T, MA }

    /// <summary>Google's published sample IDs for AdMob (https://developers.google.com/admob/unity/test-ads). They serve test ads only.</summary>
    public static class AdsTestIds
    {
        public const string AndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string IosAppId = "ca-app-pub-3940256099942544~1458002511";
        public const string AndroidRewarded = "ca-app-pub-3940256099942544/5224354917";
        public const string IosRewarded = "ca-app-pub-3940256099942544/1712485313";
    }

    /// <summary>
    /// Everything about ads that you configure in the Inspector, kept in one asset
    /// (Assets/OddOrder/Resources/OddOrderAdsSettings.asset). Contains no secrets: AdMob app and ad unit IDs are
    /// public identifiers that ship inside every app. Ships in Test mode.
    /// </summary>
    [CreateAssetMenu(menuName = "Odd Order/Ads Settings", fileName = AdsSettings.ResourceName)]
    public class AdsSettings : ScriptableObject
    {
        public const string ResourceName = "OddOrderAdsSettings";

        [Header("Mode")]
        [Tooltip("Test = Google's sample ad units (default). Live = your own ad units below. Disabled = no ads.")]
        public AdsMode mode = AdsMode.Test;

        [Header("Your AdMob rewarded ad units (used only when Mode is Live)")]
        [Tooltip("Format ca-app-pub-XXXXXXXXXXXXXXXX/NNNNNNNNNN. Create it in the AdMob dashboard: Apps > your Android app > Ad units > Rewarded.")]
        public string androidRewardedAdUnitId = string.Empty;
        [Tooltip("Format ca-app-pub-XXXXXXXXXXXXXXXX/NNNNNNNNNN. Create it in the AdMob dashboard: Apps > your iOS app > Ad units > Rewarded.")]
        public string iosRewardedAdUnitId = string.Empty;

        [Header("Privacy and consent")]
        [Tooltip("Ask for consent with Google's User Messaging Platform before loading ads (GDPR / US state laws). Leave on for release.")]
        public bool requestConsent = true;
        [Tooltip("Set to ChildDirected if the game is aimed at children. Ads then follow COPPA rules.")]
        public ChildDirectedSetting childDirected = ChildDirectedSetting.Unspecified;
        [Tooltip("Set to UnderAge to treat users as under the age of consent.")]
        public UnderAgeSetting underAgeOfConsent = UnderAgeSetting.Unspecified;
        [Tooltip("Highest content rating of ads to show. G is the most family friendly.")]
        public AdContentRatingSetting maxAdContentRating = AdContentRatingSetting.Unspecified;
        [Tooltip("Hashed device IDs of your own test phones (AdMob prints them to logcat as 'Use RequestConfiguration.Builder().setTestDeviceIds'). Not secret.")]
        public string[] testDeviceIds = Array.Empty<string>();
        [Tooltip("Development builds and the editor only: pretend to be in this region to test the consent form.")]
        public ConsentRegionTest consentRegionTest = ConsentRegionTest.Off;

        [Header("The reward")]
        [Tooltip("Reputation the player starts a replay with after watching an optional rewarded ad.")]
        [Range(1, 20)] public int headStartReputation = 8;

        [Header("Loading")]
        [Tooltip("Seconds to wait before asking for another ad after a failed load. Doubles after each failure, up to 'Max retry'.")]
        [Min(5f)] public float retrySeconds = 20f;
        [Min(10f)] public float maxRetrySeconds = 120f;
        [Tooltip("Seconds before a load with no answer is given up on (a late answer is still used).")]
        [Min(10f)] public float loadTimeoutSeconds = 30f;

        public enum ConsentRegionTest { Off, Europe, UsState }

        /// <summary>Loads the asset. In the editor and development builds a missing asset means Test mode; in a release build it means no ads.</summary>
        public static AdsSettings Load()
        {
            var loaded = Resources.Load<AdsSettings>(ResourceName);
            if (loaded != null) return loaded;

            var fallback = CreateInstance<AdsSettings>();
            fallback.hideFlags = HideFlags.HideAndDontSave;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            fallback.mode = AdsMode.Test;
#else
            fallback.mode = AdsMode.Disabled;
#endif
            return fallback;
        }

        /// <summary>The rewarded ad unit for this platform and mode, or null when ads cannot run (disabled, or Live without an ID).</summary>
        public string ResolveRewardedUnitId()
        {
            switch (mode)
            {
                case AdsMode.Test:
                    return UsesIos ? AdsTestIds.IosRewarded : AdsTestIds.AndroidRewarded;
                case AdsMode.Live:
                    string id = UsesIos ? iosRewardedAdUnitId : androidRewardedAdUnitId;
                    return IsValidUnitId(id) ? id.Trim() : null;
                default:
                    return null;
            }
        }

        /// <summary>True for the shape AdMob uses for ad units: ca-app-pub-&lt;16 digits&gt;/&lt;digits&gt;.</summary>
        public static bool IsValidUnitId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            return System.Text.RegularExpressions.Regex.IsMatch(id.Trim(), @"^ca-app-pub-\d{16}/\d{6,}$");
        }

        private static bool UsesIos =>
#if UNITY_IOS
            true;
#else
            false;
#endif
    }
}
