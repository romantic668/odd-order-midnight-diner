using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Owns the <see cref="PurchaseService"/> for the running game: picks the store (Google Play on an Android
    /// device, "unavailable" everywhere else, the fake store only when a development build or the editor asks for it),
    /// ticks it, and re-checks ownership when the app comes back to the foreground.
    /// </summary>
    public class PurchaseManager : MonoBehaviour
    {
        public static PurchaseManager Instance { get; private set; }

        /// <summary>The live service, or null before the game has started.</summary>
        public static PurchaseService Current => Instance != null ? Instance.Service : null;

        public PurchaseService Service { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        /// <summary>
        /// Starts selling the products named by the paid shifts in <paramref name="database"/>.
        /// <paramref name="backendOverride"/> is for automated tests only.
        /// </summary>
        public void Initialize(GameDatabase database, IStoreBackend backendOverride = null)
        {
            Shutdown();

            var paid = database.shifts.Where(s => s != null && s.IsPaid).ToList();
            var names = paid.ToDictionary(s => s.productId, s => s.displayName);
            var backend = backendOverride ?? CreateBackend();

            // The real store's answer is cached in the save file so owned shifts work offline. The fake store
            // starts empty and its pretend purchases never reach the save file.
            if (backend.IsDevelopmentMock) Entitlements.ClearMemory();
            else Entitlements.LoadCache();

            Service = new PurchaseService(backend, paid.Select(s => s.productId),
                id => names.TryGetValue(id, out string name) ? name : id);
            Service.Start();
        }

        private static IStoreBackend CreateBackend()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (DevPurchaseSettings.MockEnabled)
            {
                Debug.LogWarning("[OddOrder][Store] DEVELOPMENT MOCK STORE is active. Nothing here is a real purchase.");
                return new DevMockBackend();
            }
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            return new GooglePlayBackend();
#elif UNITY_IOS && !UNITY_EDITOR
            return new AppleStoreBackend();
#else
            return new UnavailableBackend();
#endif
        }

        private void Update()
        {
            Service?.Tick(Time.unscaledDeltaTime);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Back from the Play Store, a payment app or the lock screen: catch approved payments and refunds.
            if (hasFocus) Service?.Refresh();
        }

        private void Shutdown()
        {
            if (Service == null) return;
            Service.Dispose();
            Service = null;
        }

        private void OnDestroy()
        {
            Shutdown();
            if (Instance == this) Instance = null;
        }
    }
}
