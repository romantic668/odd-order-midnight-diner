using System;
using System.Collections.Generic;

namespace OddOrder
{
    /// <summary>
    /// Used wherever Google Play Billing cannot exist (the Unity Editor, desktop builds). It never connects and
    /// never sells anything, so the shop says "Purchases are not available yet" instead of pretending.
    /// </summary>
    public class UnavailableBackend : IStoreBackend
    {
        public string Name => "none";
        public bool IsDevelopmentMock => false;

#pragma warning disable CS0067 // events required by the interface but never raised here
        public event Action Connected;
        public event Action<IReadOnlyList<StoreProductInfo>> ProductsFetched;
        public event Action<string> ProductsFetchFailed;
        public event Action<IReadOnlyCollection<string>> OwnedFetched;
        public event Action<string> OwnedFetchFailed;
        public event Action<string> PurchaseConfirmed;
        public event Action<string, PurchaseFailKind, string> PurchaseFailed;
        public event Action<string> PurchaseDeferred;
#pragma warning restore CS0067
        public event Action<string, bool> ConnectFailed;

        public void Connect() => ConnectFailed?.Invoke("Purchases only work in Android builds installed through Google Play and iPhone builds installed through the App Store.", false);
        public void FetchProducts(IReadOnlyList<string> productIds) { }
        public void FetchOwned() { }
        public void Purchase(string productId) => PurchaseFailed?.Invoke(productId, PurchaseFailKind.Unavailable, "No store.");
        public void Restore(Action<bool, string> done) => done?.Invoke(false, "No store.");
        public void Dispose() { }
    }
}
