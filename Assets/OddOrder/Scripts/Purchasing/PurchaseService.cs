using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OddOrder
{
    public enum StoreState { Idle, Connecting, LoadingProducts, Ready, Unavailable }

    /// <summary>What a shop button should show for one product.</summary>
    public enum OfferState
    {
        /// <summary>Not a product (a free shift).</summary>
        None,
        /// <summary>Already unlocked.</summary>
        Owned,
        /// <summary>Waiting for Google Play to answer.</summary>
        Loading,
        /// <summary>Google Play is missing, or does not list this product (yet).</summary>
        Unavailable,
        /// <summary>The price is known and the player can buy.</summary>
        Buyable,
        /// <summary>The purchase sheet is open or the store is confirming.</summary>
        Busy,
        /// <summary>Paid for with a slow method; unlocks automatically once the store confirms it.</summary>
        Pending
    }

    /// <summary>
    /// All purchase rules in one place, independent of any store SDK. It connects, loads product details and
    /// prices, starts purchases, restores, and only grants content from the store's own confirmation.
    /// Tapping a button never unlocks anything: only <see cref="IStoreBackend.PurchaseConfirmed"/> or the store's
    /// list of owned products does.
    /// </summary>
    public class PurchaseService : IDisposable
    {
        public const string UnavailableHeadline = "Purchases are not available yet";
        private const string Tag = "[OddOrder][Store] ";
        private const float AnswerTimeout = 25f;
        private const float RefreshGap = 5f;

        private readonly IStoreBackend backend;
        private readonly List<string> productIds;
        private readonly Func<string, string> displayName;
        private readonly Dictionary<string, StoreProductInfo> products = new Dictionary<string, StoreProductInfo>();
        private readonly HashSet<string> pending = new HashSet<string>();
        private readonly HashSet<string> confirmedThisSession = new HashSet<string>();

        private float clock;
        private float stateSince;
        private float lastRefresh = -100f;
        private bool restoring;
        private HashSet<string> ownedBeforeRestore;
        private bool disposed;

        public StoreState State { get; private set; } = StoreState.Idle;

        /// <summary>When the store is unavailable: whether the player can try again.</summary>
        public bool CanRetry { get; private set; }

        /// <summary>Small explanation under the headline, for example "Google Play could not be reached."</summary>
        public string Detail { get; private set; } = string.Empty;

        public bool IsRestoring => restoring;
        public string BusyProductId { get; private set; }
        public string LastNotice { get; private set; } = string.Empty;
        public bool IsMock => backend != null && backend.IsDevelopmentMock;
        public string StoreName => backend != null ? backend.Name : "none";

        /// <summary>Raised after any change the UI should redraw for.</summary>
        public event Action Changed;
        /// <summary>A short, plain message to show the player (success, cancel, failure, restore result).</summary>
        public event Action<string> NoticePosted;
        /// <summary>The store confirmed a purchase and the content is now unlocked. Argument is the product ID.</summary>
        public event Action<string> ProductGranted;

        public PurchaseService(IStoreBackend backend, IEnumerable<string> productIds, Func<string, string> displayName = null)
        {
            this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
            this.productIds = productIds.Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
            this.displayName = displayName ?? (id => id);

            backend.Connected += OnConnected;
            backend.ConnectFailed += OnConnectFailed;
            backend.ProductsFetched += OnProductsFetched;
            backend.ProductsFetchFailed += OnProductsFetchFailed;
            backend.OwnedFetched += OnOwnedFetched;
            backend.OwnedFetchFailed += OnOwnedFetchFailed;
            backend.PurchaseConfirmed += OnPurchaseConfirmed;
            backend.PurchaseFailed += OnPurchaseFailed;
            backend.PurchaseDeferred += OnPurchaseDeferred;
        }

        public IReadOnlyList<string> ProductIds => productIds;

        // ---------------------------------------------------------------- queries

        public StoreProductInfo GetProduct(string productId) =>
            productId != null && products.TryGetValue(productId, out var info) ? info : null;

        public bool IsPending(string productId) => pending.Contains(productId);

        /// <summary>Single call the UI uses to decide what a product button shows.</summary>
        public OfferState GetOfferState(string productId)
        {
            if (string.IsNullOrEmpty(productId)) return OfferState.None;
            if (Entitlements.IsOwned(productId)) return OfferState.Owned;
            if (pending.Contains(productId)) return OfferState.Pending;
            if (BusyProductId == productId) return OfferState.Busy;
            switch (State)
            {
                case StoreState.Idle:
                case StoreState.Connecting:
                case StoreState.LoadingProducts:
                    return OfferState.Loading;
                case StoreState.Unavailable:
                    return OfferState.Unavailable;
                default:
                    return products.ContainsKey(productId) ? OfferState.Buyable : OfferState.Unavailable;
            }
        }

        /// <summary>The line at the top of the shop. Empty when everything is fine.</summary>
        public string Headline
        {
            get
            {
                switch (State)
                {
                    case StoreState.Idle:
                    case StoreState.Connecting:
                    case StoreState.LoadingProducts:
                        return $"Contacting {StoreLabel.Name}...";
                    case StoreState.Unavailable:
                        return UnavailableHeadline;
                    default:
                        return string.Empty;
                }
            }
        }

        // ---------------------------------------------------------------- actions

        /// <summary>Connects to the store and loads prices and what the player already owns.</summary>
        public void Start()
        {
            if (disposed || (State != StoreState.Idle && State != StoreState.Unavailable)) return;
            Detail = string.Empty;
            CanRetry = false;
            SetState(StoreState.Connecting);
            backend.Connect();
        }

        /// <summary>The player asked to try again after the store was unavailable.</summary>
        public void Retry()
        {
            if (State == StoreState.Unavailable && CanRetry) Start();
        }

        public void Buy(string productId)
        {
            if (!CanBuy(productId, out string reason))
            {
                if (!string.IsNullOrEmpty(reason)) Post(reason);
                return;
            }
            BusyProductId = productId;
            Changed?.Invoke();
            backend.Purchase(productId);
        }

        public bool CanBuy(string productId, out string reason)
        {
            reason = string.Empty;
            if (!productIds.Contains(productId)) { reason = "That item is not for sale."; return false; }
            if (Entitlements.IsOwned(productId)) { reason = $"You already own {displayName(productId)}."; return false; }
            if (State != StoreState.Ready) { reason = UnavailableHeadline + "."; return false; }
            if (!products.ContainsKey(productId)) { reason = $"{displayName(productId)} is not available yet."; return false; }
            if (pending.Contains(productId)) { reason = $"{displayName(productId)} is already pending."; return false; }
            if (BusyProductId != null) { reason = "Finish the current purchase first."; return false; }
            if (restoring) { reason = "Checking your purchases. One moment."; return false; }
            return true;
        }

        /// <summary>Asks Google Play what this account owns and unlocks it. Safe to tap any time.</summary>
        public void Restore()
        {
            if (restoring) return;
            if (State != StoreState.Ready)
            {
                Post(State == StoreState.Unavailable ? UnavailableHeadline + "." : $"Still contacting {StoreLabel.Name}. Try again in a moment.");
                return;
            }
            restoring = true;
            ownedBeforeRestore = new HashSet<string>(Entitlements.All);
            Changed?.Invoke();
            Post($"Checking {StoreLabel.Name} for your purchases...");
            backend.Restore((ok, error) =>
            {
                if (disposed) return;
                if (!ok)
                {
                    Debug.LogWarning(Tag + "Restore failed: " + error);
                    restoring = false;
                    Post($"Could not reach {StoreLabel.Name} to check your purchases. Try again in a moment.");
                    Changed?.Invoke();
                    return;
                }
                backend.FetchOwned();
            });
        }

        /// <summary>Quietly re-checks ownership (app resumed, shop opened). Catches approved pending payments and refunds.</summary>
        public void Refresh()
        {
            if (disposed || State != StoreState.Ready || restoring || BusyProductId != null) return;
            if (clock - lastRefresh < RefreshGap) return;
            lastRefresh = clock;
            backend.FetchOwned();
        }

        /// <summary>Called every frame by <see cref="PurchaseManager"/> with unscaled time.</summary>
        public void Tick(float unscaledDeltaTime)
        {
            clock += unscaledDeltaTime;
            if ((State == StoreState.Connecting || State == StoreState.LoadingProducts) && clock - stateSince > AnswerTimeout)
            {
                Debug.LogWarning(Tag + $"{StoreLabel.Cap} did not answer in time.");
                MakeUnavailable($"{StoreLabel.Cap} did not answer in time.", true);
            }
        }

        // ---------------------------------------------------------------- store events

        private void OnConnected()
        {
            if (State != StoreState.Connecting) return;
            SetState(StoreState.LoadingProducts);
            backend.FetchProducts(productIds);
        }

        private void OnConnectFailed(string message, bool canRetry)
        {
            Debug.LogWarning(Tag + "Connect failed: " + message);
            MakeUnavailable(canRetry ? $"{StoreLabel.Cap} could not be reached." : $"{StoreLabel.Cap} billing is not available in this build.", canRetry);
        }

        private void OnProductsFetched(IReadOnlyList<StoreProductInfo> list)
        {
            if (State != StoreState.LoadingProducts) return;
            products.Clear();
            foreach (var info in list)
                if (info != null && productIds.Contains(info.id)) products[info.id] = info;

            if (products.Count == 0)
            {
                Debug.LogWarning(Tag + "The store returned none of the expected products: " + string.Join(", ", productIds));
                MakeUnavailable($"{StoreLabel.Cap} does not list these items yet.", true);
                return;
            }

            foreach (string id in productIds)
                if (!products.ContainsKey(id)) Debug.LogWarning(Tag + "Product not found in the store: " + id);

            SetState(StoreState.Ready);
            lastRefresh = clock;
            backend.FetchOwned();
        }

        private void OnProductsFetchFailed(string message)
        {
            Debug.LogWarning(Tag + "Product fetch failed: " + message);
            MakeUnavailable($"{StoreLabel.Cap} could not load the item details.", true);
        }

        private void OnOwnedFetched(IReadOnlyCollection<string> owned)
        {
            if (disposed) return;
            var known = owned.Where(id => productIds.Contains(id)).ToList();

            // Anything the store no longer lists (a refund, for example) is locked again, except purchases
            // this very session confirmed, which a slightly older answer might not include yet.
            var removed = Entitlements.ReplaceWith(known, confirmedThisSession, persist: !backend.IsDevelopmentMock);
            foreach (string id in known) pending.Remove(id);

            if (removed.Count > 0)
                Post($"{string.Join(" and ", removed.Select(displayName))} is no longer on your {StoreLabel.Account}, so it was locked again.");

            if (restoring)
            {
                restoring = false;
                var gained = Entitlements.All.Where(id => ownedBeforeRestore == null || !ownedBeforeRestore.Contains(id)).ToList();
                if (gained.Count > 0)
                    Post("Restored: " + string.Join(", ", gained.Select(displayName)) + ".");
                else if (productIds.Any(Entitlements.IsOwned))
                    Post("Everything you bought is already unlocked.");
                else
                    Post("No earlier purchases found on this Google account.");
            }
            Changed?.Invoke();
        }

        private void OnOwnedFetchFailed(string message)
        {
            Debug.LogWarning(Tag + "Owned purchases fetch failed: " + message);
            if (restoring)
            {
                restoring = false;
                Post($"Could not read your purchases from {StoreLabel.Name}. Try Restore Purchases again in a moment.");
            }
            Changed?.Invoke();
        }

        private void OnPurchaseConfirmed(string productId)
        {
            if (!productIds.Contains(productId))
            {
                Debug.LogWarning(Tag + "Ignoring a confirmation for an unknown product: " + productId);
                return;
            }

            pending.Remove(productId);
            if (BusyProductId == productId) BusyProductId = null;
            confirmedThisSession.Add(productId);

            bool isNew = Entitlements.Grant(productId, persist: !backend.IsDevelopmentMock);
            if (isNew)
            {
                Post($"{displayName(productId)} unlocked. Thank you! It is yours for good.");
                ProductGranted?.Invoke(productId);
            }
            Changed?.Invoke();
        }

        private void OnPurchaseFailed(string productId, PurchaseFailKind kind, string details)
        {
            Debug.Log(Tag + $"Purchase failed ({kind}) for {productId}: {details}");
            if (productId == null || BusyProductId == productId) BusyProductId = null;
            string name = string.IsNullOrEmpty(productId) ? "that item" : displayName(productId);

            switch (kind)
            {
                case PurchaseFailKind.Cancelled:
                    Post("Purchase cancelled. You were not charged.");
                    break;
                case PurchaseFailKind.AlreadyOwned:
                    Post($"You already own {name}. Checking {StoreLabel.Name} to unlock it.");
                    backend.FetchOwned();
                    break;
                case PurchaseFailKind.Declined:
                    Post($"{StoreLabel.Cap} declined the payment. Nothing was unlocked.");
                    break;
                case PurchaseFailKind.Unavailable:
                    Post($"{name} cannot be bought right now. Nothing was unlocked.");
                    break;
                default:
                    Post("The purchase did not complete and nothing was unlocked. If you were charged, tap Restore Purchases.");
                    break;
            }
            Changed?.Invoke();
        }

        private void OnPurchaseDeferred(string productId)
        {
            if (productId == null || BusyProductId == productId) BusyProductId = null;
            if (!string.IsNullOrEmpty(productId)) pending.Add(productId);
            Post($"Your purchase of {displayName(productId)} is pending. It unlocks by itself once {StoreLabel.Name} confirms the payment.");
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- helpers

        private void SetState(StoreState state)
        {
            State = state;
            stateSince = clock;
            Changed?.Invoke();
        }

        private void MakeUnavailable(string detail, bool canRetry)
        {
            Detail = detail;
            CanRetry = canRetry;
            BusyProductId = null;
            restoring = false;
            SetState(StoreState.Unavailable);
        }

        private void Post(string message)
        {
            LastNotice = message;
            NoticePosted?.Invoke(message);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            backend.Connected -= OnConnected;
            backend.ConnectFailed -= OnConnectFailed;
            backend.ProductsFetched -= OnProductsFetched;
            backend.ProductsFetchFailed -= OnProductsFetchFailed;
            backend.OwnedFetched -= OnOwnedFetched;
            backend.OwnedFetchFailed -= OnOwnedFetchFailed;
            backend.PurchaseConfirmed -= OnPurchaseConfirmed;
            backend.PurchaseFailed -= OnPurchaseFailed;
            backend.PurchaseDeferred -= OnPurchaseDeferred;
            backend.Dispose();
        }
    }
}
