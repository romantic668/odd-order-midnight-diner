using System;

namespace OddOrder
{
    public enum AdFailKind { NoFill, Network, Other }

    /// <summary>
    /// The only thing the game knows about an ad network. <see cref="AdsService"/> holds all the rules (when a
    /// reward may be granted, retries, duplicate callbacks) and talks to whichever provider is plugged in:
    /// Google Mobile Ads on a phone, "unavailable" when no SDK or no ad unit is configured, or the development mock.
    /// Providers raise events on the Unity main thread.
    /// </summary>
    public interface IAdsProvider : IDisposable
    {
        string Name { get; }
        /// <summary>True when only test ads can be served (the sample ad units or the development mock).</summary>
        bool IsTest { get; }
        /// <summary>True when the region's rules say the player must be able to reopen their privacy choices.</summary>
        bool PrivacyOptionsRequired { get; }
        /// <summary>True if an ad could be shown right now.</summary>
        bool IsRewardedReady { get; }

        /// <summary>The SDK is ready (consent handled, SDK initialised).</summary>
        event Action Initialized;
        /// <summary>The SDK cannot start. The bool says whether trying again later could help.</summary>
        event Action<string, bool> InitializeFailed;

        event Action RewardedLoaded;
        event Action<AdFailKind, string> RewardedLoadFailed;

        /// <summary>The ad provider confirmed the viewer completed the ad. The ONLY event that may lead to a reward.</summary>
        event Action RewardEarned;
        /// <summary>The ad was dismissed (after completion or early).</summary>
        event Action RewardedClosed;
        event Action<string> RewardedShowFailed;

        void Initialize();
        void LoadRewarded();
        void ShowRewarded();
        void ShowPrivacyOptions();
    }
}
