#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// DEVELOPMENT ONLY. A pretend store for trying the shop screens without Google Play. It is compiled only into
    /// the editor and Development Builds, only runs when <see cref="DevPurchaseSettings.MockEnabled"/> is on, charges
    /// nothing, shows an obvious "MOCK" price, and keeps its own pretend purchases in a separate PlayerPrefs key.
    /// <see cref="PurchaseService"/> never copies them into the saved game, so they can never become real entitlements.
    /// </summary>
    public class DevMockBackend : IStoreBackend
    {
        private const string OwnedKey = "OddOrder.Dev.MockOwned";

        private readonly HashSet<string> owned = new HashSet<string>();
        private readonly HashSet<string> waiting = new HashSet<string>();
        private IReadOnlyList<string> ids = new List<string>();

        public string Name => "DevMock";
        public bool IsDevelopmentMock => true;

        public event Action Connected;
#pragma warning disable CS0067 // part of the interface; the mock never fails to connect
        public event Action<string, bool> ConnectFailed;
        public event Action<string> ProductsFetchFailed;
        public event Action<string> OwnedFetchFailed;
#pragma warning restore CS0067
        public event Action<IReadOnlyList<StoreProductInfo>> ProductsFetched;
        public event Action<IReadOnlyCollection<string>> OwnedFetched;
        public event Action<string> PurchaseConfirmed;
        public event Action<string, PurchaseFailKind, string> PurchaseFailed;
        public event Action<string> PurchaseDeferred;

        public DevMockBackend()
        {
            foreach (string id in PlayerPrefs.GetString(OwnedKey, string.Empty).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                owned.Add(id);
        }

        public void Connect() => Connected?.Invoke();

        public void FetchProducts(IReadOnlyList<string> productIds)
        {
            ids = productIds;
            ProductsFetched?.Invoke(productIds.Select(id => new StoreProductInfo
            {
                id = id,
                title = id,
                description = "Development mock product",
                localizedPrice = "MOCK - free",   // obviously not a real price
                currencyCode = "XXX",             // ISO 4217 code for "no currency"
                price = 0m
            }).ToList());
        }

        public void FetchOwned()
        {
            // A pending mock purchase is "approved" the next time ownership is checked.
            foreach (string id in waiting.ToList())
            {
                waiting.Remove(id);
                owned.Add(id);
                Save();
                PurchaseConfirmed?.Invoke(id);
            }
            OwnedFetched?.Invoke(new List<string>(owned));
        }

        public void Purchase(string productId)
        {
            switch (DevPurchaseSettings.Outcome)
            {
                case MockOutcome.Cancel:
                    PurchaseFailed?.Invoke(productId, PurchaseFailKind.Cancelled, "Mock: cancelled");
                    break;
                case MockOutcome.Fail:
                    PurchaseFailed?.Invoke(productId, PurchaseFailKind.Other, "Mock: failed");
                    break;
                case MockOutcome.Pending:
                    waiting.Add(productId);
                    PurchaseDeferred?.Invoke(productId);
                    break;
                default:
                    owned.Add(productId);
                    Save();
                    PurchaseConfirmed?.Invoke(productId);
                    break;
            }
        }

        public void Restore(Action<bool, string> done) => done?.Invoke(true, null);

        private void Save()
        {
            PlayerPrefs.SetString(OwnedKey, string.Join(",", owned));
            PlayerPrefs.Save();
        }

        /// <summary>Forgets every pretend purchase (used by the dev settings button).</summary>
        public static void ClearMockPurchases()
        {
            PlayerPrefs.DeleteKey(OwnedKey);
            PlayerPrefs.Save();
        }

        public void Dispose() { }
    }
}
#endif
