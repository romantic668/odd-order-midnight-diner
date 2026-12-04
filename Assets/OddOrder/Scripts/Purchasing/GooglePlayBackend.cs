using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;
using IapOrder = UnityEngine.Purchasing.Order;
using IapOrders = UnityEngine.Purchasing.Orders;

namespace OddOrder
{
    /// <summary>
    /// The real store: Google Play Billing through Unity IAP 5 (<see cref="PurchasingController"/>).
    /// It is only created on an Android device build (see <see cref="PurchaseManager"/>). Both products are
    /// non-consumable, so Google Play remembers them for the account: after a reinstall they come back
    /// through <see cref="FetchOwned"/> / <see cref="Restore"/>.
    ///
    /// Flow: the player taps Buy, Google Play shows its own payment sheet, and once the payment succeeds Unity IAP
    /// raises OnPurchasePending. We acknowledge it with ConfirmPurchase (Google refunds unacknowledged purchases after
    /// three days). Only when Unity IAP then raises OnPurchaseConfirmed with a ConfirmedOrder do we tell the game the
    /// purchase is confirmed.
    /// </summary>
    public class GooglePlayBackend : IStoreBackend
    {
        /// <summary>The Unity IAP store this backend must be talking to. The Apple backend overrides these three.</summary>
        protected virtual string ExpectedStore => GooglePlay.Name;
        protected virtual string DisplayName => "Google Play";
        private string Tag => $"[OddOrder][{DisplayName}] ";

        private PurchasingController controller;
        private string storeName;
        private List<ProductDefinition> requested = new List<ProductDefinition>();
        private bool refetchPurchasesAfterProducts;
        private bool disposed;

        public string Name => ExpectedStore;
        public bool IsDevelopmentMock => false;

        public event Action Connected;
        public event Action<string, bool> ConnectFailed;
        public event Action<IReadOnlyList<StoreProductInfo>> ProductsFetched;
        public event Action<string> ProductsFetchFailed;
        public event Action<IReadOnlyCollection<string>> OwnedFetched;
        public event Action<string> OwnedFetchFailed;
        public event Action<string> PurchaseConfirmed;
        public event Action<string, PurchaseFailKind, string> PurchaseFailed;
        public event Action<string> PurchaseDeferred;

        public async void Connect()
        {
            try
            {
                if (controller == null)
                {
                    storeName = UnityIAPServices.GetDefaultStore();
                    if (storeName != ExpectedStore)
                    {
                        // Only the expected store is supported. Never fall back to a fake store that pretends to charge.
                        ConnectFailed?.Invoke($"The default store is '{storeName}', not {DisplayName}.", false);
                        return;
                    }

                    controller = new PurchasingController(storeName);

                    // Subscribe to everything BEFORE connecting: pending purchases can arrive right away.
                    controller.OnStoreConnected += OnStoreConnected;
                    controller.OnStoreDisconnected += OnStoreDisconnected;
                    controller.OnProductsFetched += OnProductsFetched;
                    controller.OnProductsFetchFailed += OnProductsFetchFailed;
                    controller.OnPurchasesFetched += OnPurchasesFetched;
                    controller.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
                    controller.OnPurchasePending += OnPurchasePending;
                    controller.OnPurchaseConfirmed += OnPurchaseConfirmedByStore;
                    controller.OnPurchaseFailed += OnPurchaseFailedByStore;
                    controller.OnPurchaseDeferred += OnPurchaseDeferredByStore;
                    controller.OnAuthAccountChanged += OnAuthAccountChanged;
                }

                await controller.Connect(storeName);
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + "Connect threw: " + e);
                if (!disposed) ConnectFailed?.Invoke(e.Message, true);
            }
        }

        public void FetchProducts(IReadOnlyList<string> productIds)
        {
            if (controller == null) { ProductsFetchFailed?.Invoke("Not connected."); return; }
            requested = productIds.Select(id => new ProductDefinition(id, ProductType.NonConsumable)).ToList();
            controller.FetchProducts(requested, storeName);
        }

        public void FetchOwned()
        {
            if (controller == null) { OwnedFetchFailed?.Invoke("Not connected."); return; }
            controller.FetchPurchases(storeName);
        }

        public void Purchase(string productId)
        {
            var product = controller?.GetProductById(productId, storeName);
            if (product == null)
            {
                PurchaseFailed?.Invoke(productId, PurchaseFailKind.Unavailable, "Product details were not loaded.");
                return;
            }
            controller.PurchaseProduct(product);
        }

        public void Restore(Action<bool, string> done)
        {
            if (controller == null) { done?.Invoke(false, "Not connected."); return; }
            controller.RestoreTransactions((store, success, error) => done?.Invoke(success, error), storeName);
        }

        // ------------------------------------------------------------ Unity IAP events

        private void OnStoreConnected(string store) => Connected?.Invoke();

        private void OnStoreDisconnected(string store, StoreConnectionFailureDescription failure) =>
            ConnectFailed?.Invoke(failure.Message, failure.IsRetryable);

        private void OnProductsFetched(string store, List<Product> fetched)
        {
            var list = fetched.Select(p => new StoreProductInfo
            {
                id = p.definition.id,
                title = p.metadata.localizedTitle,
                description = p.metadata.localizedDescription,
                localizedPrice = p.metadata.localizedPriceString,
                currencyCode = p.metadata.isoCurrencyCode,
                price = p.metadata.localizedPrice
            }).ToList();
            ProductsFetched?.Invoke(list);

            if (refetchPurchasesAfterProducts)
            {
                refetchPurchasesAfterProducts = false;
                controller.FetchPurchases(storeName);
            }
        }

        private void OnProductsFetchFailed(string store, ProductFetchFailed failure)
        {
            Debug.LogWarning(Tag + "Products failed: " + failure.FailureReason);
            // A partial failure (one product missing) is followed by OnProductsFetched with the rest.
            // Only report a total failure.
            if (failure.FailedFetchProducts != null && requested.Count > 0 && failure.FailedFetchProducts.Count < requested.Count)
                return;
            ProductsFetchFailed?.Invoke(failure.FailureReason);
        }

        private void OnPurchasesFetched(string store, IapOrders orders)
        {
            var owned = new HashSet<string>();
            foreach (var confirmed in orders.ConfirmedOrders)
                foreach (string id in ProductIdsOf(confirmed)) owned.Add(id);

            // Payments still waiting for the store (slow payment methods) show as pending in the shop.
            foreach (var deferred in orders.DeferredOrders)
                foreach (string id in ProductIdsOf(deferred)) PurchaseDeferred?.Invoke(id);

            // Paid-but-unacknowledged orders (orders.PendingOrders) are re-delivered by Unity IAP through
            // OnPurchasePending on their own; we acknowledge them there.
            OwnedFetched?.Invoke(owned);
        }

        private void OnPurchasesFetchFailed(string store, PurchasesFetchFailureDescription failure) =>
            OwnedFetchFailed?.Invoke(failure.Message);

        private void OnPurchasePending(string store, PendingOrder order)
        {
            // The payment succeeded. Acknowledge it so Google does not refund it; the content is granted
            // only when the confirmed order comes back below.
            controller.ConfirmPurchase(order);
        }

        private void OnPurchaseConfirmedByStore(string store, IapOrder order)
        {
            switch (order)
            {
                case ConfirmedOrder confirmed:
                    foreach (string id in ProductIdsOf(confirmed)) PurchaseConfirmed?.Invoke(id);
                    break;
                case FailedOrder failed:
                    // The payment went through but acknowledging it failed. Google keeps it, and Unity IAP
                    // re-delivers it as pending the next time purchases are fetched (launch or Restore Purchases).
                    Debug.LogWarning(Tag + $"Confirmation failed: {failed.FailureReason} {failed.Details}");
                    PurchaseFailed?.Invoke(ProductIdsOf(failed).FirstOrDefault(), PurchaseFailKind.Other, failed.Details);
                    break;
            }
        }

        private void OnPurchaseFailedByStore(string store, FailedOrder failed)
        {
            string id = ProductIdsOf(failed).FirstOrDefault();
            switch (failed.FailureReason)
            {
                case PurchaseFailureReason.UserCancelled:
                    PurchaseFailed?.Invoke(id, PurchaseFailKind.Cancelled, failed.Details);
                    break;
                case PurchaseFailureReason.DuplicateTransaction:
                    PurchaseFailed?.Invoke(id, PurchaseFailKind.AlreadyOwned, failed.Details);
                    break;
                case PurchaseFailureReason.ExistingPurchasePending:
                    PurchaseDeferred?.Invoke(id);
                    break;
                case PurchaseFailureReason.PaymentDeclined:
                    PurchaseFailed?.Invoke(id, PurchaseFailKind.Declined, failed.Details);
                    break;
                case PurchaseFailureReason.ProductUnavailable:
                case PurchaseFailureReason.PurchasingUnavailable:
                case PurchaseFailureReason.StoreNotConnected:
                case PurchaseFailureReason.NotSupported:
                case PurchaseFailureReason.ProductTypeNotSupported:
                case PurchaseFailureReason.PurchaseLimitReached:
                    PurchaseFailed?.Invoke(id, PurchaseFailKind.Unavailable, failed.Details);
                    break;
                default:
                    PurchaseFailed?.Invoke(id, PurchaseFailKind.Other, $"{failed.FailureReason}: {failed.Details}");
                    break;
            }
        }

        private void OnPurchaseDeferredByStore(string store, DeferredOrder deferred) =>
            PurchaseDeferred?.Invoke(ProductIdsOf(deferred).FirstOrDefault());

        /// <summary>The player switched Google account: the old account's caches are gone, so load everything again.</summary>
        private void OnAuthAccountChanged(string store)
        {
            if (requested.Count == 0) return;
            refetchPurchasesAfterProducts = true;
            controller.FetchProducts(requested, storeName);
        }

        private static IEnumerable<string> ProductIdsOf(IapOrder order)
        {
            if (order?.CartOrdered == null) yield break;
            foreach (var item in order.CartOrdered.Items())
                if (item?.Product?.definition != null) yield return item.Product.definition.id;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (controller == null) return;
            controller.OnStoreConnected -= OnStoreConnected;
            controller.OnStoreDisconnected -= OnStoreDisconnected;
            controller.OnProductsFetched -= OnProductsFetched;
            controller.OnProductsFetchFailed -= OnProductsFetchFailed;
            controller.OnPurchasesFetched -= OnPurchasesFetched;
            controller.OnPurchasesFetchFailed -= OnPurchasesFetchFailed;
            controller.OnPurchasePending -= OnPurchasePending;
            controller.OnPurchaseConfirmed -= OnPurchaseConfirmedByStore;
            controller.OnPurchaseFailed -= OnPurchaseFailedByStore;
            controller.OnPurchaseDeferred -= OnPurchaseDeferredByStore;
            controller.OnAuthAccountChanged -= OnAuthAccountChanged;
            controller = null;
        }
    }
}
