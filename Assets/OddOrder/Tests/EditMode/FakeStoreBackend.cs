using System;
using System.Collections.Generic;
using System.Linq;

namespace OddOrder.Tests
{
    /// <summary>
    /// A scriptable stand-in for Google Play, used only by tests. By default it answers instantly and successfully;
    /// flip the flags to hold answers back or to fail, then call the Raise helpers to deliver them by hand.
    /// </summary>
    public class FakeStoreBackend : IStoreBackend
    {
        public bool IsDevelopmentMock { get; set; }
        public string Name => "Fake";

        public bool AutoConnect = true;
        public bool FailConnect;
        public bool AutoProducts = true;
        public bool AutoOwned = true;
        public bool FailOwned;
        public bool RestoreWorks = true;

        public List<StoreProductInfo> Catalog = new List<StoreProductInfo>();
        public List<string> OwnedOnStore = new List<string>();

        public int ConnectCalls;
        public int PurchaseCalls;
        public int FetchOwnedCalls;
        public int RestoreCalls;
        public string LastPurchased;

        public event Action Connected;
        public event Action<string, bool> ConnectFailed;
        public event Action<IReadOnlyList<StoreProductInfo>> ProductsFetched;
        public event Action<string> ProductsFetchFailed;
        public event Action<IReadOnlyCollection<string>> OwnedFetched;
        public event Action<string> OwnedFetchFailed;
        public event Action<string> PurchaseConfirmed;
        public event Action<string, PurchaseFailKind, string> PurchaseFailed;
        public event Action<string> PurchaseDeferred;

        public static StoreProductInfo Product(string id, string price = "EUR 1,99") =>
            new StoreProductInfo { id = id, title = id, description = "d", localizedPrice = price, currencyCode = "EUR", price = 1.99m };

        public static FakeStoreBackend WithBothProducts() => new FakeStoreBackend
        {
            Catalog = { Product(ProductIds.MidnightRush, "EUR 1,99"), Product(ProductIds.FullMoonFrenzy, "EUR 2,49") }
        };

        public void Connect()
        {
            ConnectCalls++;
            if (!AutoConnect) return;
            if (FailConnect) ConnectFailed?.Invoke("fake: no connection", true);
            else Connected?.Invoke();
        }

        public void FetchProducts(IReadOnlyList<string> productIds)
        {
            if (AutoProducts) ProductsFetched?.Invoke(Catalog.Where(p => productIds.Contains(p.id)).ToList());
        }

        public void FetchOwned()
        {
            FetchOwnedCalls++;
            if (!AutoOwned) return;
            if (FailOwned) OwnedFetchFailed?.Invoke("fake: owned failed");
            else OwnedFetched?.Invoke(new List<string>(OwnedOnStore));
        }

        public void Purchase(string productId)
        {
            PurchaseCalls++;
            LastPurchased = productId;
        }

        public void Restore(Action<bool, string> done)
        {
            RestoreCalls++;
            done?.Invoke(RestoreWorks, RestoreWorks ? null : "fake: restore failed");
        }

        // Deliver store answers by hand.
        public void RaiseConnected() => Connected?.Invoke();
        public void RaiseConfirmed(string id) => PurchaseConfirmed?.Invoke(id);
        public void RaiseFailed(string id, PurchaseFailKind kind, string details = "") => PurchaseFailed?.Invoke(id, kind, details);
        public void RaiseDeferred(string id) => PurchaseDeferred?.Invoke(id);
        public void RaiseOwned(params string[] ids) => OwnedFetched?.Invoke(ids);

        public void Dispose() { }
    }
}
