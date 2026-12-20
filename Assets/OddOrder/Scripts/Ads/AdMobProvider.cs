#if ODDORDER_ADMOB
using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Rewarded ads through the Google Mobile Ads Unity plugin (AdMob), with consent handled by Google's User
    /// Messaging Platform. Compiled only when the com.google.ads.mobile package is installed (ODDORDER_ADMOB).
    /// Start-up order follows Google's guidance: update consent info, show the consent form if required,
    /// and only initialise the SDK and request ads once consent allows it.
    /// </summary>
    public sealed class AdMobProvider : IAdsProvider
    {
        private readonly AdsSettings settings;
        private readonly string adUnitId;
        private RewardedAd rewarded;
        private bool disposed;
        private bool sdkStarted;
        private bool loading;
        private float loadStarted;

        public AdMobProvider(AdsSettings settings, string adUnitId)
        {
            this.settings = settings;
            this.adUnitId = adUnitId;
        }

        public string Name => "Google Mobile Ads";
        public bool IsTest => settings.mode == AdsMode.Test;

        public bool PrivacyOptionsRequired
        {
            get
            {
                if (!settings.requestConsent) return false;
                try { return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required; }
                catch (Exception) { return false; }
            }
        }

        public bool IsRewardedReady
        {
            get
            {
                try { return rewarded != null && rewarded.CanShowAd(); }
                catch (Exception) { return false; }
            }
        }

        public event Action Initialized;
        public event Action<string, bool> InitializeFailed;
        public event Action RewardedLoaded;
        public event Action<AdFailKind, string> RewardedLoadFailed;
        public event Action RewardEarned;
        public event Action RewardedClosed;
        public event Action<string> RewardedShowFailed;

        // ------------------------------------------------------------------ start-up

        public void Initialize()
        {
            if (disposed) return;
            try
            {
                // Ad callbacks arrive on the Unity main thread, so game code never needs locks.
                // Marked obsolete in plugin 11.x in favour of manual synchronisation, but it is still the simplest way
                // to get every ad and consent callback on the main thread, which the rest of the game relies on.
#pragma warning disable CS0618
                MobileAds.RaiseAdEventsOnUnityMainThread = true;
#pragma warning restore CS0618
                ApplyRequestConfiguration();

                if (settings.requestConsent) GatherConsent();
                else StartSdk();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[OddOrder][Ads] Ads could not start: " + e.Message);
                InitializeFailed?.Invoke("Ads could not start on this device.", false);
            }
        }

        private void ApplyRequestConfiguration()
        {
            var configuration = new RequestConfiguration();

            // The two older "tag" fields are obsolete; one age-restriction setting replaces both.
            if (settings.childDirected == ChildDirectedSetting.ChildDirected) configuration.AgeRestrictedTreatment = AgeRestrictedTreatment.Child;
            else if (settings.underAgeOfConsent == UnderAgeSetting.UnderAge) configuration.AgeRestrictedTreatment = AgeRestrictedTreatment.Teen;
            else configuration.AgeRestrictedTreatment = AgeRestrictedTreatment.Unspecified;

            switch (settings.maxAdContentRating)
            {
                case AdContentRatingSetting.G: configuration.MaxAdContentRating = MaxAdContentRating.G; break;
                case AdContentRatingSetting.PG: configuration.MaxAdContentRating = MaxAdContentRating.PG; break;
                case AdContentRatingSetting.T: configuration.MaxAdContentRating = MaxAdContentRating.T; break;
                case AdContentRatingSetting.MA: configuration.MaxAdContentRating = MaxAdContentRating.MA; break;
                default: configuration.MaxAdContentRating = MaxAdContentRating.Unspecified; break;
            }

            configuration.TestDeviceIds = new List<string>(settings.testDeviceIds ?? Array.Empty<string>());
            MobileAds.SetRequestConfiguration(configuration);
        }

        private void GatherConsent()
        {
            var parameters = new ConsentRequestParameters
            {
                TagForUnderAgeOfConsent = settings.underAgeOfConsent == UnderAgeSetting.UnderAge
            };

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Lets you see the consent form without travelling: set "Consent Region Test" on the Ads Settings asset.
            if (settings.consentRegionTest != AdsSettings.ConsentRegionTest.Off)
            {
                parameters.ConsentDebugSettings = new ConsentDebugSettings
                {
                    DebugGeography = settings.consentRegionTest == AdsSettings.ConsentRegionTest.Europe
                        ? DebugGeography.EEA
                        : DebugGeography.RegulatedUSState,
                    TestDeviceHashedIds = new List<string>(settings.testDeviceIds ?? Array.Empty<string>())
                };
            }
#endif

            ConsentInformation.Update(parameters, updateError =>
            {
                if (disposed) return;
                if (updateError != null)
                {
                    Debug.LogWarning($"[OddOrder][Ads] Consent update failed: {updateError.Message}");
                    // An earlier session may already have recorded consent; otherwise try again later.
                    if (ConsentInformation.CanRequestAds()) StartSdk();
                    else InitializeFailed?.Invoke("Ads need an internet connection to check your privacy choices.", true);
                    return;
                }

                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (disposed) return;
                    if (formError != null) Debug.LogWarning($"[OddOrder][Ads] Consent form: {formError.Message}");

                    if (ConsentInformation.CanRequestAds()) StartSdk();
                    else InitializeFailed?.Invoke("Ads are off because of your privacy choices. You can change them in Settings.", true);
                });
            });
        }

        private void StartSdk()
        {
            if (disposed || sdkStarted) return;
            sdkStarted = true;
            MobileAds.Initialize(status =>
            {
                if (disposed) return;
                Initialized?.Invoke();
            });
        }

        // ------------------------------------------------------------------- loading

        public void LoadRewarded()
        {
            // A load that never answered must not block loading forever.
            if (disposed || (loading && Time.unscaledTime - loadStarted < 60f)) return;
            loading = true;
            loadStarted = Time.unscaledTime;
            DestroyAd();

            var request = new AdRequest();
#if UNITY_IOS
            // iOS: the App Store privacy label says this app does not track, and it never shows Apple's ATT prompt,
            // so only non-personalised ads are requested.
            request.Extras["npa"] = "1";
#endif

            RewardedAd.Load(adUnitId, request, (ad, error) =>
            {
                loading = false;
                if (disposed)
                {
                    ad?.Destroy();
                    return;
                }
                if (error != null || ad == null)
                {
                    string message = error != null ? error.GetMessage() : "No ad returned";
                    Debug.Log($"[OddOrder][Ads] Rewarded ad failed to load: {message}");
                    RewardedLoadFailed?.Invoke(Classify(error, message), message);
                    return;
                }

                rewarded = ad;
                ad.OnAdFullScreenContentClosed += HandleClosed;
                ad.OnAdFullScreenContentFailed += HandleShowFailed;
                RewardedLoaded?.Invoke();
            });
        }

        private static AdFailKind Classify(LoadAdError error, string message)
        {
            if (Application.internetReachability == NetworkReachability.NotReachable) return AdFailKind.Network;
            string lower = (message ?? string.Empty).ToLowerInvariant();
            if (lower.Contains("no fill") || lower.Contains("no_fill") || lower.Contains("nofill")) return AdFailKind.NoFill;
            if (lower.Contains("network") || lower.Contains("internet") || lower.Contains("offline")) return AdFailKind.Network;
            // AdMob (Android): 2 = network error, 3 = no fill.
            int code = error != null ? error.GetCode() : -1;
            if (code == 3) return AdFailKind.NoFill;
            if (code == 2) return AdFailKind.Network;
            return AdFailKind.Other;
        }

        // ------------------------------------------------------------------- showing

        public void ShowRewarded()
        {
            if (disposed) return;
            if (rewarded == null || !rewarded.CanShowAd())
            {
                RewardedShowFailed?.Invoke("The ad was not ready.");
                return;
            }

            // The reward callback is the provider's confirmation that the ad was completed.
            rewarded.Show(reward => { if (!disposed) RewardEarned?.Invoke(); });
        }

        private void HandleClosed()
        {
            if (disposed) return;
            DestroyAd();
            RewardedClosed?.Invoke();
        }

        private void HandleShowFailed(AdError error)
        {
            if (disposed) return;
            string message = error != null ? error.GetMessage() : "unknown error";
            Debug.LogWarning($"[OddOrder][Ads] Rewarded ad failed to show: {message}");
            DestroyAd();
            RewardedShowFailed?.Invoke(message);
        }

        public void ShowPrivacyOptions()
        {
            if (disposed || !settings.requestConsent) return;
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) Debug.LogWarning($"[OddOrder][Ads] Privacy options: {error.Message}");
            });
        }

        private void DestroyAd()
        {
            if (rewarded == null) return;
            var ad = rewarded;
            rewarded = null;
            try
            {
                ad.OnAdFullScreenContentClosed -= HandleClosed;
                ad.OnAdFullScreenContentFailed -= HandleShowFailed;
                ad.Destroy();
            }
            catch (Exception) { /* already gone */ }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            DestroyAd();
        }
    }
}
#endif
