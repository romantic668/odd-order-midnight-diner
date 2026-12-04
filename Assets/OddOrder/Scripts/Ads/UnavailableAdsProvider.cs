// Interface events that a given provider never raises are intentionally unused.
#pragma warning disable CS0067
using System;

namespace OddOrder
{
    /// <summary>
    /// Used when ads cannot run: switched off in <see cref="AdsSettings"/>, no ad unit ID configured, the Google Mobile Ads
    /// package is missing, or the platform has no ad SDK (Windows, Mac, WebGL). The game simply has no ad button.
    /// </summary>
    public sealed class UnavailableAdsProvider : IAdsProvider
    {
        private readonly string reason;

        public UnavailableAdsProvider(string reason) => this.reason = reason;

        public string Name => "None";
        public bool IsTest => false;
        public bool PrivacyOptionsRequired => false;
        public bool IsRewardedReady => false;

        public event Action Initialized;
        public event Action<string, bool> InitializeFailed;
        public event Action RewardedLoaded;
        public event Action<AdFailKind, string> RewardedLoadFailed;
        public event Action RewardEarned;
        public event Action RewardedClosed;
        public event Action<string> RewardedShowFailed;

        public void Initialize() => InitializeFailed?.Invoke(reason, false);
        public void LoadRewarded() => RewardedLoadFailed?.Invoke(AdFailKind.Other, reason);
        public void ShowRewarded() => RewardedShowFailed?.Invoke(reason);
        public void ShowPrivacyOptions() { }
        public void Dispose() { }
    }
}