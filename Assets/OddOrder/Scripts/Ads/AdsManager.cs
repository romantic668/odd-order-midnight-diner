using System;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Owns the <see cref="AdsService"/> for the running game: reads <see cref="AdsSettings"/>, picks the provider,
    /// ticks the service, and keeps the rules that belong to the scene rather than the ad network:
    /// an ad may only be started from the results screen, never during a shift (orders, cooking, serving and events
    /// are never interrupted), and the game's own sound stays quiet while an ad is on screen.
    /// Ads are rewarded and optional; there are no interstitial or banner ads in this game.
    /// </summary>
    public class AdsManager : MonoBehaviour
    {
        public static AdsManager Instance { get; private set; }

        /// <summary>The live service, or null before the game has started.</summary>
        public static AdsService Current => Instance != null ? Instance.Service : null;

        public AdsService Service { get; private set; }
        public AdsSettings Settings { get; private set; }

        /// <summary>True when the region's rules require a "privacy options" entry in Settings.</summary>
        public static bool PrivacyOptionsRequired => Current != null && Current.PrivacyOptionsRequired;

        public static void ShowPrivacyOptions()
        {
            if (Instance != null && Instance.provider != null) Instance.provider.ShowPrivacyOptions();
        }

        private IAdsProvider provider;
        private bool muted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        /// <summary>Starts ads. <paramref name="providerOverride"/> is for automated tests only.</summary>
        public void Initialize(AdsSettings settings = null, IAdsProvider providerOverride = null)
        {
            Shutdown();
            Settings = settings != null ? settings : AdsSettings.Load();
            provider = providerOverride ?? CreateProvider(Settings);
            Service = new AdsService(provider, Settings, () => Application.internetReachability != NetworkReachability.NotReachable);
            Service.Changed += OnServiceChanged;
            Service.Start();
        }

        private IAdsProvider CreateProvider(AdsSettings settings)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (DevAdsSettings.MockEnabled)
            {
                Debug.LogWarning("[OddOrder][Ads] DEVELOPMENT MOCK ADS are active. No real ad is shown and nothing is earned.");
                return new MockAdsProvider(this);
            }
#endif
            if (settings.mode == AdsMode.Disabled)
                return new UnavailableAdsProvider("Ads are switched off for this build.");

            string unitId = settings.ResolveRewardedUnitId();
            if (string.IsNullOrEmpty(unitId))
                return new UnavailableAdsProvider("Ads are not set up yet: no valid rewarded ad unit ID in the Ads Settings asset.");

#if ODDORDER_ADMOB
            bool phone = Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer;
            if (!phone && !Application.isEditor)
                return new UnavailableAdsProvider("Ads only run on Android and iPhone.");
            if (settings.mode == AdsMode.Test)
                Debug.Log("[OddOrder][Ads] Test mode: only Google's sample test ads are requested.");
            return new AdMobProvider(settings, unitId);
#else
            return new UnavailableAdsProvider("The Google Mobile Ads package (com.google.ads.mobile) is not installed.");
#endif
        }

        /// <summary>True when starting an ad is allowed in the current game state: the results screen only.</summary>
        public static bool IsAllowedNow =>
            GameManager.Instance != null && GameManager.Instance.State == GameState.Results;

        /// <summary>
        /// Shows the optional rewarded ad. Returns false if no ad could be started (not ready, or not on the results
        /// screen). <paramref name="done"/> is called once with the outcome; only <see cref="AdOutcome.Rewarded"/> may grant anything.
        /// </summary>
        public bool ShowRewarded(Action<AdOutcome, string> done)
        {
            if (Service == null || !IsAllowedNow) return false;
            return Service.TryShow(done);
        }

        private void Update()
        {
            // Nothing ad-related (retries, consent forms) is allowed to start while a shift is running.
            var game = GameManager.Instance;
            if (game != null && (game.State == GameState.Playing || game.State == GameState.Paused)) return;
            Service?.Tick(Time.unscaledTimeAsDouble);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) Service?.OnResume(Time.unscaledTimeAsDouble);
        }

        private void OnServiceChanged()
        {
            // The game stays quiet while an ad plays, and picks up again afterwards.
            bool showing = Service != null && Service.State == AdsState.Showing;
            if (showing == muted) return;
            muted = showing;
            AudioListener.pause = showing;
        }

        private void Shutdown()
        {
            if (Service != null)
            {
                Service.Changed -= OnServiceChanged;
                Service.Dispose();
                Service = null;
            }
            provider = null;
            if (muted)
            {
                muted = false;
                AudioListener.pause = false;
            }
        }

        private void OnDestroy()
        {
            Shutdown();
            if (Instance == this) Instance = null;
        }
    }
}
