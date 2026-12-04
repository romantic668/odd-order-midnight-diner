using UnityEngine.Purchasing;

namespace OddOrder
{
    /// <summary>
    /// The real store on iPhone: the Apple App Store through Unity IAP 5 (StoreKit). It behaves exactly like the Google
    /// Play backend (same flow, same events); only the expected store differs. On Apple, "ConfirmPurchase" finishes the
    /// StoreKit transaction, and the content is granted only after the confirmed order comes back. Both products are
    /// non-consumable, so after a reinstall or on a new device they return through Restore Purchases, which Apple
    /// requires the app to offer (the shop screen has the button).
    /// It is only created on an iOS device build (see <see cref="PurchaseManager"/>).
    /// </summary>
    public sealed class AppleStoreBackend : GooglePlayBackend
    {
        protected override string ExpectedStore => AppleAppStore.Name;
        protected override string DisplayName => "App Store";
    }
}