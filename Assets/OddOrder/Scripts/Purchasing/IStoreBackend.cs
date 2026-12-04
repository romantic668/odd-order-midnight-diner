using System;
using System.Collections.Generic;

namespace OddOrder
{
    /// <summary>Product details exactly as the store reports them. The price text is never invented.</summary>
    public class StoreProductInfo
    {
        public string id;
        public string title;
        public string description;
        /// <summary>Price formatted by Google Play for the player's country, e.g. "$1.99" or "1,99 EUR".</summary>
        public string localizedPrice;
        /// <summary>ISO 4217 currency code, e.g. "USD".</summary>
        public string currencyCode;
        public decimal price;
    }

    public enum PurchaseFailKind { Cancelled, AlreadyOwned, Declined, Unavailable, Other }

    /// <summary>
    /// One store the game can sell through. The real implementation talks to Google Play; the development
    /// mock exists only in editor and development builds. Everything arrives through events so the
    /// game logic in <see cref="PurchaseService"/> never depends on a particular store SDK.
    /// </summary>
    public interface IStoreBackend : IDisposable
    {
        string Name { get; }

        /// <summary>True only for the fake development store. Its purchases are never saved as real ones.</summary>
        bool IsDevelopmentMock { get; }

        event Action Connected;
        /// <summary>Message for the log, and whether trying again could help.</summary>
        event Action<string, bool> ConnectFailed;
        event Action<IReadOnlyList<StoreProductInfo>> ProductsFetched;
        event Action<string> ProductsFetchFailed;
        /// <summary>Product IDs the store says the player owns right now.</summary>
        event Action<IReadOnlyCollection<string>> OwnedFetched;
        event Action<string> OwnedFetchFailed;
        /// <summary>The store confirmed the payment for this product.</summary>
        event Action<string> PurchaseConfirmed;
        event Action<string, PurchaseFailKind, string> PurchaseFailed;
        /// <summary>The payment is waiting (slow payment method, approval). Nothing is owned yet.</summary>
        event Action<string> PurchaseDeferred;

        void Connect();
        void FetchProducts(IReadOnlyList<string> productIds);
        void FetchOwned();
        void Purchase(string productId);
        /// <summary>Asks the store to re-deliver purchases. The callback reports whether the request worked.</summary>
        void Restore(Action<bool, string> done);
    }
}
