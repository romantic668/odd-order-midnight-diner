using System;

namespace OddOrder
{
    public enum AdsState
    {
        /// <summary>Not started.</summary>
        Idle,
        /// <summary>Consent and SDK start-up in progress.</summary>
        Initializing,
        /// <summary>Waiting for an ad to load.</summary>
        Loading,
        /// <summary>An ad is loaded and can be offered.</summary>
        Ready,
        /// <summary>The ad is on screen.</summary>
        Showing,
        /// <summary>Ads cannot run (switched off, not configured, no SDK, consent refused, or the last load failed).</summary>
        Unavailable
    }

    public enum AdOutcome
    {
        /// <summary>The provider confirmed the ad was completed. Grant the reward.</summary>
        Rewarded,
        /// <summary>The ad was closed before it was completed. No reward.</summary>
        Skipped,
        /// <summary>The ad could not be shown. No reward.</summary>
        Failed
    }

    /// <summary>
    /// The rules around one optional rewarded ad. Pure C# (no Unity objects), so it can be driven by any provider.
    /// <list type="bullet">
    /// <item>A reward is reported only after the provider's own "reward earned" confirmation, and at most once per show.</item>
    /// <item>Skipped, failed, offline and no-fill cases never reward; the player is told what happened.</item>
    /// <item>Duplicate or late callbacks are ignored; a failed load retries with a growing delay and never blocks the game.</item>
    /// <item>It never shows an ad on its own: only <see cref="TryShow"/>, called from a button the player pressed.</item>
    /// </list>
    /// </summary>
    public class AdsService : IDisposable
    {
        /// <summary>After the ad closes, wait this long for a reward confirmation that arrives slightly late.</summary>
        public const double RewardGraceSeconds = 0.75;
        /// <summary>The maximum time an ad can be "showing" before we assume it ended without telling us.</summary>
        public const double ShowWatchdogSeconds = 600;
        /// <summary>Loaded ads expire after an hour on the SDK side; reload before that.</summary>
        public const double AdLifetimeSeconds = 50 * 60;

        private readonly IAdsProvider provider;
        private readonly AdsSettings settings;
        private readonly Func<bool> isOnline;

        private double now;
        private double loadStartedAt;
        private double retryAt = double.MaxValue;
        private double retryDelay;
        private double readyAt;
        private bool disposed;
        private bool sdkReady;

        // The ad that is on screen right now, if any.
        private Action<AdOutcome, string> pending;
        private bool pendingEarned;
        private double showStartedAt;
        private double closedAt = -1;

        public AdsState State { get; private set; } = AdsState.Idle;
        /// <summary>Plain-language explanation for the current state (shown next to the ad button).</summary>
        public string Detail { get; private set; } = string.Empty;
        /// <summary>False when the current state cannot change by waiting (no SDK, ads off, not configured).</summary>
        public bool CanRecover { get; private set; } = true;
        public bool IsTest => provider.IsTest;
        public string ProviderName => provider.Name;
        public bool PrivacyOptionsRequired => provider.PrivacyOptionsRequired;
        public bool IsReady => State == AdsState.Ready;
        public int HeadStartReputation => settings.headStartReputation;

        public event Action Changed;

        public AdsService(IAdsProvider provider, AdsSettings settings, Func<bool> isOnline = null)
        {
            this.provider = provider;
            this.settings = settings;
            this.isOnline = isOnline ?? (() => true);
            retryDelay = settings.retrySeconds;

            provider.Initialized += OnInitialized;
            provider.InitializeFailed += OnInitializeFailed;
            provider.RewardedLoaded += OnLoaded;
            provider.RewardedLoadFailed += OnLoadFailed;
            provider.RewardEarned += OnEarned;
            provider.RewardedClosed += OnClosed;
            provider.RewardedShowFailed += OnShowFailed;
        }

        public void Start()
        {
            if (disposed || State != AdsState.Idle) return;
            SetState(AdsState.Initializing, "Getting ready...");
            provider.Initialize();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            provider.Initialized -= OnInitialized;
            provider.InitializeFailed -= OnInitializeFailed;
            provider.RewardedLoaded -= OnLoaded;
            provider.RewardedLoadFailed -= OnLoadFailed;
            provider.RewardEarned -= OnEarned;
            provider.RewardedClosed -= OnClosed;
            provider.RewardedShowFailed -= OnShowFailed;
            pending = null;
            provider.Dispose();
        }

        // ---------------------------------------------------------------- the player's request

        /// <summary>
        /// Shows the ad if one is ready. <paramref name="done"/> is called exactly once with the outcome. Returns false
        /// (and never calls <paramref name="done"/>) when no ad could be started.
        /// </summary>
        public bool TryShow(Action<AdOutcome, string> done)
        {
            if (disposed || done == null || pending != null || State != AdsState.Ready) return false;

            if (!provider.IsRewardedReady)
            {
                // The SDK dropped the ad (expired). Get a fresh one instead of failing silently.
                RequestLoad();
                return false;
            }

            pending = done;
            pendingEarned = false;
            closedAt = -1;
            showStartedAt = now;
            SetState(AdsState.Showing, "Ad playing...");
            try
            {
                provider.ShowRewarded();
            }
            catch (Exception e)
            {
                Finish(AdOutcome.Failed, "The ad could not be shown. " + e.Message);
            }
            return true;
        }

        // ---------------------------------------------------------------- provider events

        private void OnInitialized()
        {
            if (disposed || State != AdsState.Initializing) return;
            sdkReady = true;
            RequestLoad();
        }

        private void OnInitializeFailed(string message, bool canRetry)
        {
            if (disposed) return;
            CanRecover = canRetry;
            SetState(AdsState.Unavailable, message);
            if (canRetry) retryAt = now + retryDelay;
        }

        private void RequestLoad()
        {
            if (disposed || pending != null) return;
            if (!isOnline())
            {
                CanRecover = true;
                ScheduleRetry();
                SetState(AdsState.Unavailable, "You seem to be offline. Ads need an internet connection.");
                return;
            }
            loadStartedAt = now;
            retryAt = double.MaxValue;
            SetState(AdsState.Loading, "Loading an ad...");
            try
            {
                provider.LoadRewarded();
            }
            catch (Exception e)
            {
                OnLoadFailed(AdFailKind.Other, e.Message);
            }
        }

        private void OnLoaded()
        {
            // A late answer is welcome unless an ad is on screen already.
            if (disposed || pending != null || State == AdsState.Showing) return;
            retryDelay = settings.retrySeconds;
            retryAt = double.MaxValue;
            readyAt = now;
            CanRecover = true;
            SetState(AdsState.Ready, "An ad is ready.");
        }

        private void OnLoadFailed(AdFailKind kind, string message)
        {
            if (disposed || pending != null || State == AdsState.Ready) return;
            CanRecover = true;
            ScheduleRetry();
            string text = kind == AdFailKind.NoFill ? "No ad is available right now."
                : kind == AdFailKind.Network ? "You seem to be offline. Ads need an internet connection."
                : "The ad could not be loaded.";
            SetState(AdsState.Unavailable, text);
        }

        private void ScheduleRetry()
        {
            retryAt = now + retryDelay;
            retryDelay = Math.Min(retryDelay * 2.0, settings.maxRetrySeconds);
        }

        private void OnEarned()
        {
            if (disposed || pending == null) return; // duplicate or stray callback: ignore
            pendingEarned = true;
            // If the ad is already closed we were only waiting for this.
            if (closedAt >= 0) Finish(AdOutcome.Rewarded, string.Empty);
        }

        private void OnClosed()
        {
            if (disposed || pending == null) return;
            if (pendingEarned)
            {
                Finish(AdOutcome.Rewarded, string.Empty);
                return;
            }
            // Give a slightly late "reward earned" a moment to arrive before calling it skipped.
            if (closedAt < 0) closedAt = now;
        }

        private void OnShowFailed(string message)
        {
            if (disposed || pending == null) return;
            Finish(AdOutcome.Failed, "The ad could not be shown.");
        }

        private void Finish(AdOutcome outcome, string message)
        {
            var callback = pending;
            pending = null;
            pendingEarned = false;
            closedAt = -1;
            if (callback == null) return;

            // The used ad is gone. Start getting the next one - after a pause if showing just failed.
            if (outcome == AdOutcome.Failed)
            {
                ScheduleRetry();
                CanRecover = true;
                SetState(AdsState.Unavailable, "The last ad could not be shown. It will try again shortly.");
            }
            else
            {
                RequestLoad();
            }

            try { callback(outcome, message); }
            catch (Exception e) { UnityEngine.Debug.LogException(e); }
        }

        // ------------------------------------------------------------------------- time

        /// <summary>Called every frame with unscaled time in seconds. Handles retries, timeouts and the reward grace period.</summary>
        public void Tick(double time)
        {
            if (disposed) return;
            now = time;

            if (pending != null)
            {
                if (closedAt >= 0 && now - closedAt >= RewardGraceSeconds)
                    Finish(pendingEarned ? AdOutcome.Rewarded : AdOutcome.Skipped, string.Empty);
                else if (now - showStartedAt > ShowWatchdogSeconds)
                    Finish(AdOutcome.Failed, "The ad did not finish."); // never rewards
                return;
            }

            switch (State)
            {
                case AdsState.Loading:
                    if (now - loadStartedAt > settings.loadTimeoutSeconds)
                    {
                        ScheduleRetry();
                        CanRecover = true;
                        SetState(AdsState.Unavailable, "The ad is taking too long to load.");
                    }
                    break;
                case AdsState.Ready:
                    if (now - readyAt > AdLifetimeSeconds) RequestLoad();
                    break;
                case AdsState.Unavailable:
                    if (CanRecover && retryAt != double.MaxValue && now >= retryAt)
                    {
                        // After an init failure there is no SDK yet: start over instead of loading.
                        retryAt = double.MaxValue;
                        if (!sdkReady) { State = AdsState.Idle; Start(); }
                        else RequestLoad();
                    }
                    break;
            }
        }

        /// <summary>The app came back to the foreground: if the last attempt failed, try again soon.</summary>
        public void OnResume(double time)
        {
            if (disposed) return;
            now = time;
            if (pending != null) return;
            if (State == AdsState.Unavailable && CanRecover && retryAt != double.MaxValue && retryAt - now > 3.0)
                retryAt = now + 1.0;
        }

        private void SetState(AdsState state, string detail)
        {
            State = state;
            Detail = detail;
            Changed?.Invoke();
        }
    }
}
