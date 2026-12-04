// Interface events that a given provider never raises are intentionally unused.
#pragma warning disable CS0067
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// DEVELOPMENT ONLY. A pretend ad network so every ad outcome (watched, skipped, failed, no fill) can be tested
    /// without a phone or an SDK. It plays no ad and earns nothing. Compiled out of release builds.
    /// </summary>
    public sealed class MockAdsProvider : IAdsProvider
    {
        private readonly MonoBehaviour host;
        private bool loaded;
        private bool disposed;

        public MockAdsProvider(MonoBehaviour host) => this.host = host;

        public string Name => "Development mock";
        public bool IsTest => true;
        public bool PrivacyOptionsRequired => false;
        public bool IsRewardedReady => loaded;

        public event Action Initialized;
        public event Action<string, bool> InitializeFailed;
        public event Action RewardedLoaded;
        public event Action<AdFailKind, string> RewardedLoadFailed;
        public event Action RewardEarned;
        public event Action RewardedClosed;
        public event Action<string> RewardedShowFailed;

        public void Initialize() => host.StartCoroutine(Later(0.3f, () => Initialized?.Invoke()));

        public void LoadRewarded()
        {
            loaded = false;
            host.StartCoroutine(Later(0.8f, () =>
            {
                if (DevAdsSettings.Outcome == MockAdOutcome.NoFill)
                {
                    RewardedLoadFailed?.Invoke(AdFailKind.NoFill, "Mock: no fill");
                    return;
                }
                loaded = true;
                RewardedLoaded?.Invoke();
            }));
        }

        public void ShowRewarded()
        {
            loaded = false;
            switch (DevAdsSettings.Outcome)
            {
                case MockAdOutcome.ShowFails:
                    host.StartCoroutine(Later(0.2f, () => RewardedShowFailed?.Invoke("Mock: show failed")));
                    break;
                case MockAdOutcome.SkipEarly:
                    host.StartCoroutine(Later(1.2f, () => RewardedClosed?.Invoke()));
                    break;
                default:
                    host.StartCoroutine(Later(1.5f, () =>
                    {
                        RewardEarned?.Invoke();
                        RewardedClosed?.Invoke();
                    }));
                    break;
            }
        }

        public void ShowPrivacyOptions() { }
        public void Dispose() => disposed = true;

        private IEnumerator Later(float seconds, Action action)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
            if (!disposed) action();
        }
    }
}
#endif