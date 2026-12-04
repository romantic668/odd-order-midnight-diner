using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace OddOrder.Tests
{
    /// <summary>The purchase rules: what unlocks content, what never does, and every awkward store answer.</summary>
    public class PurchaseServiceTests
    {
        private string folder;
        private FakeStoreBackend store;
        private PurchaseService service;
        private readonly List<string> notices = new List<string>();
        private readonly List<string> granted = new List<string>();

        private static readonly string[] Ids = { ProductIds.MidnightRush, ProductIds.FullMoonFrenzy };

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "OddOrderStoreTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            SaveSystem.DirectoryOverride = folder;
            SaveSystem.Unload();
            Entitlements.ClearMemory();
            notices.Clear();
            granted.Clear();
            store = FakeStoreBackend.WithBothProducts();
        }

        [TearDown]
        public void TearDown()
        {
            service?.Dispose();
            Entitlements.ClearMemory();
            SaveSystem.DirectoryOverride = null;
            SaveSystem.Unload();
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        private PurchaseService Make()
        {
            service = new PurchaseService(store, Ids, id => id == ProductIds.MidnightRush ? "Midnight Rush" : "Full Moon Frenzy");
            service.NoticePosted += notices.Add;
            service.ProductGranted += granted.Add;
            return service;
        }

        private PurchaseService MakeReady()
        {
            Make().Start();
            Assert.AreEqual(StoreState.Ready, service.State);
            return service;
        }

        // ------------------------------------------------------------------ loading and prices

        [Test]
        public void Start_ConnectsLoadsProducts_AndReportsStoreCurrencyPrices()
        {
            MakeReady();
            Assert.AreEqual(OfferState.Buyable, service.GetOfferState(ProductIds.MidnightRush));
            Assert.AreEqual("EUR 1,99", service.GetProduct(ProductIds.MidnightRush).localizedPrice);
            Assert.AreEqual("EUR 2,49", service.GetProduct(ProductIds.FullMoonFrenzy).localizedPrice);
            Assert.AreEqual("EUR", service.GetProduct(ProductIds.FullMoonFrenzy).currencyCode);
        }

        [Test]
        public void WhileWaitingForTheStore_OffersShowLoading_NotAPrice()
        {
            store.AutoConnect = false;
            Make().Start();
            Assert.AreEqual(StoreState.Connecting, service.State);
            Assert.AreEqual(OfferState.Loading, service.GetOfferState(ProductIds.MidnightRush));
            Assert.IsNull(service.GetProduct(ProductIds.MidnightRush), "No price may be shown before the store gave one");
        }

        [Test]
        public void StoreUnreachable_ShowsNotAvailableYet_AndNeverStartsAPurchase()
        {
            store.FailConnect = true;
            Make().Start();

            Assert.AreEqual(StoreState.Unavailable, service.State);
            Assert.AreEqual("Purchases are not available yet", service.Headline);
            Assert.AreEqual(OfferState.Unavailable, service.GetOfferState(ProductIds.MidnightRush));

            service.Buy(ProductIds.MidnightRush);
            Assert.AreEqual(0, store.PurchaseCalls);
            Assert.IsFalse(Entitlements.IsOwned(ProductIds.MidnightRush));
            StringAssert.Contains("not available yet", notices.Last());
        }

        [Test]
        public void ProductsNotConfiguredInThePlayConsole_IsTreatedAsUnavailable()
        {
            store.Catalog.Clear();
            Make().Start();
            Assert.AreEqual(StoreState.Unavailable, service.State);
            Assert.AreEqual(OfferState.Unavailable, service.GetOfferState(ProductIds.MidnightRush));
        }

        [Test]
        public void OneMissingProduct_OnlyDisablesThatProduct()
        {
            store.Catalog.RemoveAll(p => p.id == ProductIds.FullMoonFrenzy);
            MakeReady();
            Assert.AreEqual(OfferState.Buyable, service.GetOfferState(ProductIds.MidnightRush));
            Assert.AreEqual(OfferState.Unavailable, service.GetOfferState(ProductIds.FullMoonFrenzy));
        }

        [Test]
        public void StoreThatNeverAnswers_TimesOut_AndCanBeRetried()
        {
            store.AutoConnect = false;
            Make().Start();
            service.Tick(10f);
            Assert.AreEqual(StoreState.Connecting, service.State);
            service.Tick(20f);
            Assert.AreEqual(StoreState.Unavailable, service.State);
            Assert.IsTrue(service.CanRetry);

            store.AutoConnect = true;
            service.Retry();
            Assert.AreEqual(StoreState.Ready, service.State);
        }

        [Test]
        public void Retry_AfterAFailedConnection_Recovers()
        {
            store.FailConnect = true;
            Make().Start();
            Assert.AreEqual(StoreState.Unavailable, service.State);

            store.FailConnect = false;
            service.Retry();
            Assert.AreEqual(StoreState.Ready, service.State);
            Assert.AreEqual(OfferState.Buyable, service.GetOfferState(ProductIds.MidnightRush));
        }

        // ------------------------------------------------------------------ buying

        [Test]
        public void TappingBuy_NeverUnlocks_OnlyTheStoreConfirmationDoes()
        {
            MakeReady();
            service.Buy(ProductIds.MidnightRush);

            Assert.AreEqual(1, store.PurchaseCalls);
            Assert.AreEqual(ProductIds.MidnightRush, store.LastPurchased);
            Assert.AreEqual(OfferState.Busy, service.GetOfferState(ProductIds.MidnightRush));
            Assert.IsFalse(Entitlements.IsOwned(ProductIds.MidnightRush), "A tap must not unlock anything");
            Assert.IsEmpty(granted);

            store.RaiseConfirmed(ProductIds.MidnightRush);
            Assert.IsTrue(Entitlements.IsOwned(ProductIds.MidnightRush));
            Assert.AreEqual(OfferState.Owned, service.GetOfferState(ProductIds.MidnightRush));
            CollectionAssert.AreEqual(new[] { ProductIds.MidnightRush }, granted);
            StringAssert.Contains("Midnight Rush unlocked", notices.Last());
        }

        [Test]
        public void ConfirmedPurchase_IsSavedForOfflineStarts()
        {
            MakeReady();
            service.Buy(ProductIds.FullMoonFrenzy);
            store.RaiseConfirmed(ProductIds.FullMoonFrenzy);

            SaveSystem.Unload();
            Entitlements.ClearMemory();
            Entitlements.LoadCache();
            Assert.IsTrue(Entitlements.IsOwned(ProductIds.FullMoonFrenzy));
            Assert.IsFalse(Entitlements.IsOwned(ProductIds.MidnightRush));
        }

        [Test]
        public void TheTwoProducts_AreIndependent()
        {
            MakeReady();
            service.Buy(ProductIds.MidnightRush);
            store.RaiseConfirmed(ProductIds.MidnightRush);

            Assert.IsTrue(Entitlements.IsOwned(ProductIds.MidnightRush));
            Assert.IsFalse(Entitlements.IsOwned(ProductIds.FullMoonFrenzy));
            Assert.AreEqual(OfferState.Buyable, service.GetOfferState(ProductIds.FullMoonFrenzy));
        }

        [Test]
        public void DuplicateConfirmation_IsAnnouncedOnce()
        {
            MakeReady();
            service.Buy(ProductIds.MidnightRush);
            store.RaiseConfirmed(ProductIds.MidnightRush);
            store.RaiseConfirmed(ProductIds.MidnightRush);
            Assert.AreEqual(1, granted.Count);
        }

        [Test]
        public void Cancelling_ChangesNothing_AndSaysNobodyWasCharged()
        {
            MakeReady();
            service.Buy(ProductIds.MidnightRush);
            store.RaiseFailed(ProductIds.MidnightRush, PurchaseFailKind.Cancelled);

            Assert.IsFalse(Entitlements.IsOwned(ProductIds.MidnightRush));
            Assert.IsNull(service.BusyProductId);
            Assert.AreEqual(OfferState.Buyable, service.GetOfferState(ProductIds.MidnightRush));
            StringAssert.Contains("cancelled", notices.Last());
            StringAssert.Contains("not charged", notices.Last());
        }

        [Test]
        public void Failure_DoesNotUnlock_AndPointsToRestore()
        {
            MakeReady();
            service.Buy(ProductIds.MidnightRush);
            store.RaiseFailed(ProductIds.MidnightRush, PurchaseFailKind.Other, "boom");

            Assert.IsFalse(Entitlements.IsOwned(ProductIds.MidnightRush));
            Assert.IsNull(service.BusyProductId);
            StringAssert.Contains("Restore Purchases", notices.Last());
        }

        [Test]
        public void DeclinedPayment_DoesNotUnlock()
        {
            MakeReady();
            service.Buy(ProductIds.MidnightRush);
            store.RaiseFailed(ProductIds.MidnightRush, PurchaseFailKind.Declined);
            Assert.IsFalse(Entitlements.IsOwned(ProductIds.MidnightRush));
            StringAssert.Contains("declined", notices.Last());
        }

        [Test]
        public void PendingPayment_StaysLocked_UntilTheStoreConfirms()
        {
            MakeReady();
            service.Buy(ProductIds.MidnightRush);
            store.RaiseDeferred(ProductIds.MidnightRush);

            Assert.AreEqual(OfferState.Pending, service.GetOfferState(ProductIds.MidnightRush));
            Assert.IsFalse(Entitlements.IsOwned(ProductIds.MidnightRush));
            Assert.IsNull(service.BusyProductId);
            StringAssert.Contains("pending", notices.Last());

            // A second tap while pending must not start another payment.
            service.Buy(ProductIds.MidnightRush);
            Assert.AreEqual(1, store.PurchaseCalls);

            store.RaiseConfirmed(ProductIds.MidnightRush);
            Assert.AreEqual(OfferState.Owned, service.GetOfferState(ProductIds.MidnightRush));
            Assert.IsFalse(service.IsPending(ProductIds.MidnightRush));
        }

        [Test]
        public void AlreadyOwnedAnswer_TriggersARecheck_NotAnUnlock()
        {
            MakeReady();
            int before = store.FetchOwnedCalls;
            service.Buy(ProductIds.MidnightRush);
            store.OwnedOnStore.Add(ProductIds.MidnightRush); // Google really does have it
            store.RaiseFailed(ProductIds.MidnightRush, PurchaseFailKind.AlreadyOwned);

            Assert.Greater(store.FetchOwnedCalls, before);
            Assert.IsTrue(Entitlements.IsOwned(ProductIds.MidnightRush), "The store's list is what unlocks it");
        }

        [Test]
        public void OwnedProduct_CannotBeBoughtAgain()
        {
            MakeReady();
            store.RaiseOwned(ProductIds.MidnightRush);
            Assert.IsTrue(Entitlements.IsOwned(ProductIds.MidnightRush));

            service.Buy(ProductIds.MidnightRush);
            Assert.AreEqual(0, store.PurchaseCalls);
        }

        [Test]
        public void OnlyOnePurchaseAtATime()
        {
            MakeReady();
            service.Buy(ProductIds.MidnightRush);
            service.Buy(ProductIds.FullMoonFrenzy);
            Assert.AreEqual(1, store.PurchaseCalls);
        }

        [Test]
        public void ConfirmationForAnUnknownProduct_IsIgnored()
        {
            MakeReady();
            store.RaiseConfirmed("some_other_product");
            Assert.AreEqual(0, Entitlements.All.Count);
            Assert.IsEmpty(granted);
        }

        // ------------------------------------------------------------------ owned list, restore, reinstall

        [Test]
        public void AfterReinstall_StoreOwnedList_UnlocksWhatWasBought()
        {
            // Fresh install: empty save, but Google Play still knows the account bought the shift.
            store.OwnedOnStore.Add(ProductIds.FullMoonFrenzy);
            MakeReady();
            Assert.IsTrue(Entitlements.IsOwned(ProductIds.FullMoonFrenzy));
            Assert.IsFalse(Entitlements.IsOwned(ProductIds.MidnightRush));
            CollectionAssert.Contains(SaveSystem.Data.ownedProducts, ProductIds.FullMoonFrenzy);
        }

        [Test]
        public void RestorePurchases_UnlocksAndReportsWhatCameBack()
        {
            MakeReady();
            store.OwnedOnStore.Add(ProductIds.MidnightRush);
            service.Restore();

            Assert.AreEqual(1, store.RestoreCalls);
            Assert.IsFalse(service.IsRestoring);
            Assert.IsTrue(Entitlements.IsOwned(ProductIds.MidnightRush));
            StringAssert.Contains("Restored: Midnight Rush", notices.Last());
        }

        [Test]
        public void RestorePurchases_WithNothingToRestore_SaysSo()
        {
            MakeReady();
            service.Restore();
            StringAssert.Contains("No earlier purchases", notices.Last());
            Assert.AreEqual(0, Entitlements.All.Count);
        }

        [Test]
        public void RestorePurchases_WhenTheStoreFails_ExplainsAndUnlocksNothing()
        {
            MakeReady();
            store.RestoreWorks = false;
            store.OwnedOnStore.Add(ProductIds.MidnightRush);
            service.Restore();

            Assert.IsFalse(service.IsRestoring);
            Assert.IsFalse(Entitlements.IsOwned(ProductIds.MidnightRush));
            StringAssert.Contains("Could not reach Google Play", notices.Last());
        }

        [Test]
        public void RestorePurchases_WhenStoreIsUnavailable_SaysNotAvailableYet()
        {
            store.FailConnect = true;
            Make().Start();
            service.Restore();
            Assert.AreEqual(0, store.RestoreCalls);
            StringAssert.Contains("not available yet", notices.Last());
        }

        [Test]
        public void RefundedPurchase_IsLockedAgain_WhenTheStoreStopsListingIt()
        {
            SaveSystem.Data.ownedProducts = new List<string> { ProductIds.MidnightRush };
            Entitlements.LoadCache();
            Assert.IsTrue(Entitlements.IsOwned(ProductIds.MidnightRush), "The offline cache works before the store answers");

            MakeReady(); // the store says: owns nothing
            Assert.IsFalse(Entitlements.IsOwned(ProductIds.MidnightRush));
            Assert.IsEmpty(SaveSystem.Data.ownedProducts);
            StringAssert.Contains("no longer on your Google Play account", notices.Last());
        }

        [Test]
        public void FailedOwnershipCheck_KeepsTheOfflineCache()
        {
            SaveSystem.Data.ownedProducts = new List<string> { ProductIds.MidnightRush };
            Entitlements.LoadCache();
            store.FailOwned = true;
            MakeReady();
            Assert.IsTrue(Entitlements.IsOwned(ProductIds.MidnightRush), "No answer from the store must not take purchases away");
        }

        [Test]
        public void ARefreshThatIsOlderThanAPurchase_DoesNotUndoIt()
        {
            MakeReady();
            service.Buy(ProductIds.MidnightRush);
            store.RaiseConfirmed(ProductIds.MidnightRush);
            store.RaiseOwned(); // a stale answer that does not list it yet
            Assert.IsTrue(Entitlements.IsOwned(ProductIds.MidnightRush));
        }

        [Test]
        public void Refresh_IsThrottled()
        {
            MakeReady();
            int calls = store.FetchOwnedCalls;
            service.Refresh();
            Assert.AreEqual(calls, store.FetchOwnedCalls, "Refresh right after loading should be skipped");
            service.Tick(6f);
            service.Refresh();
            Assert.AreEqual(calls + 1, store.FetchOwnedCalls);
        }

        // ------------------------------------------------------------------ development mock safety

        [Test]
        public void MockStorePurchases_NeverReachTheSaveFile()
        {
            store.IsDevelopmentMock = true;
            MakeReady();
            service.Buy(ProductIds.MidnightRush);
            store.RaiseConfirmed(ProductIds.MidnightRush);

            Assert.IsTrue(Entitlements.IsOwned(ProductIds.MidnightRush), "The mock works inside this session");
            Assert.IsTrue(service.IsMock);

            SaveSystem.Unload();
            Assert.AreEqual(0, SaveSystem.Data.ownedProducts.Count, "Mock purchases must never be saved as real ones");
        }

        [Test]
        public void MockOwnedList_NeverOverwritesTheRealCache()
        {
            SaveSystem.Data.ownedProducts = new List<string> { ProductIds.FullMoonFrenzy };
            store.IsDevelopmentMock = true;
            MakeReady(); // the mock owns nothing
            CollectionAssert.AreEqual(new[] { ProductIds.FullMoonFrenzy }, SaveSystem.Data.ownedProducts);
        }
    }
}
