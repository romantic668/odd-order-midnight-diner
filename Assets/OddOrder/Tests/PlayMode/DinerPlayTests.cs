using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OddOrder.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OddOrder.Tests
{
    /// <summary>
    /// Loads the generated scene and plays it with a bot that taps exactly what a player would
    /// (customers and stations through the same handlers the touch input calls). Also writes
    /// screenshots to /Verification so the look of the game can be checked without a device.
    /// Unity fails any test that logs an error, so runtime exceptions are caught here too.
    /// </summary>
    public class DinerPlayTests
    {
        private string saveFolder;
        private string shotFolder;
        private RenderTexture target;
        private GameManager game;
        private UIRoot ui;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            saveFolder = Path.Combine(Path.GetTempPath(), "OddOrderPlay_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(saveFolder);
            SaveSystem.DirectoryOverride = saveFolder;
            SaveSystem.Unload();
            shotFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Verification", "shots"));
            Directory.CreateDirectory(shotFolder);

#if UNITY_EDITOR
            const string scenePath = "Assets/OddOrder/Scenes/MidnightDiner.unity";
            if (!File.Exists(scenePath)) Assert.Ignore("Scene missing. Run Odd Order > Build Everything first.");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("MidnightDiner", LoadSceneMode.Single);
#endif
            yield return null;

            game = GameManager.Instance;
            ui = Object.FindFirstObjectByType<UIRoot>();
            Assert.IsNotNull(game, "No GameManager in the scene");
            Assert.IsNotNull(ui, "No UIRoot in the scene");

            // Known starting point: no store and nothing owned, whatever the developer's editor settings are.
            Entitlements.ClearMemory();
            PurchaseManager.Instance.Initialize(game.Database, new UnavailableBackend());
            // Same for ads: never talk to a real ad network from a test run.
            AdsManager.Instance.Initialize(null, new UnavailableAdsProvider("Ads are off in tests."));

            // Render the camera (and the UI on top of it) into a phone-shaped texture.
            target = new RenderTexture(540, 960, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            var camera = Camera.main;
            camera.targetTexture = target;
            var canvas = ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f;

            Debug.Log("[Test] Scene loaded");
            Time.captureFramerate = 30; // fixed, fast, deterministic time steps
            yield return null;
            yield return null;
            Debug.Log("[Test] Setup done");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            Entitlements.ClearMemory();
            if (Camera.main != null) Camera.main.targetTexture = null;
            if (target != null) target.Release();
            SaveSystem.DirectoryOverride = null;
            SaveSystem.Unload();
            if (Directory.Exists(saveFolder)) Directory.Delete(saveFolder, true);
            yield return null;
        }

        // ------------------------------------------------------------------ helpers

        private IEnumerator Shot(string name)
        {
            // Batch mode has no real end-of-frame callback, so render explicitly after a normal frame.
            yield return null;
            Debug.Log("[Test] Screenshot " + name);
            Canvas.ForceUpdateCanvases();
            Camera.main.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(shotFolder, name + ".png"), texture.EncodeToPNG());
            Object.Destroy(texture);
        }

        private static IEnumerator Wait(float seconds)
        {
            // Unscaled, so it still finishes while the game is paused (timeScale 0).
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
        }

        private static Customer WaitingCustomer()
        {
            foreach (var c in GameManager.Instance.Customers.Customers)
                if (c != null && c.IsWaitingAtCounter && c.Order != null && c.Order.IsOpen) return c;
            return null;
        }

        /// <summary>One bot decision: pick a ticket, tap the next station, or serve.</summary>
        private static void BotStep(GameManager g, bool makeMistakes = false)
        {
            var kitchen = g.Kitchen;
            if (kitchen.Busy) return;

            var active = g.Orders.Active;
            if (active == null || !active.IsOpen || active.Customer == null || !active.Customer.IsWaitingAtCounter)
            {
                var next = WaitingCustomer();
                if (next != null) kitchen.HandleCustomerTap(next);
                return;
            }

            if (active.PrepComplete)
            {
                kitchen.HandleCustomerTap(active.Customer);
                return;
            }

            var expected = active.NextStation;
            var station = g.Layout.FindStation(expected);
            if (makeMistakes && active.Mistakes == 0 && active.StepIndex == 0)
            {
                // Deliberately tap the wrong station once to exercise the explanation path.
                var wrong = g.Layout.stations.First(s => s.definition != expected && s.definition.kind == StationKind.Ingredient);
                kitchen.HandleStationTap(wrong);
                return;
            }
            if (station != null) kitchen.HandleStationTap(station);
        }

        private IEnumerator PlayUntilResults(float timeoutSeconds, bool makeMistakes = false)
        {
            float end = Time.time + timeoutSeconds;
            while (game.State != GameState.Results && Time.time < end)
            {
                if (game.State == GameState.Playing) BotStep(game, makeMistakes);
                yield return null;
            }
        }

        // -------------------------------------------------------------------- tests

        [UnityTest]
        public IEnumerator MenusAreReachable_AndShotsAreCaptured()
        {
            yield return Shot("01_howto_first_launch");
            Assert.IsTrue(ui.HowToPlay.IsShown, "How to play should show on first launch");
            ui.HowToPlay.Close();
            yield return Wait(0.6f);
            Assert.IsTrue(SaveSystem.Data.seenHowToPlay);
            Assert.IsTrue(ui.MainMenu.IsShown);
            yield return Shot("02_main_menu");

            ui.ShowLevelSelect();
            yield return Wait(0.6f);
            Assert.IsTrue(ui.LevelSelect.IsShown);
            yield return Shot("03_level_select_fresh");

            ui.ShowMainMenu();
            ui.Pause.Open(false);
            yield return Wait(0.6f);
            yield return Shot("04_settings");
            ui.Pause.Hide();
        }

        [UnityTest]
        public IEnumerator PaidShifts_CannotBeStarted_WithoutPurchase_ButShiftOneIsFree()
        {
            ui.HowToPlay.Close();
            Assert.IsFalse(game.StartShift(1), "Midnight Rush must need its purchase");
            Assert.IsFalse(game.StartShift(2), "Full Moon Frenzy must need its purchase");
            Assert.AreEqual(GameState.Menu, game.State);
            Assert.IsTrue(game.StartShift(0), "The rest of the game stays playable without buying");
            yield return null;
            Assert.AreEqual(GameState.Playing, game.State);
        }

        // ------------------------------------------------------------------ shop

        /// <summary>Stands in for "the store said the player owns both shifts" in tests that just need to play them.</summary>
        private static void GrantAllShifts()
        {
            Entitlements.Grant(ProductIds.MidnightRush, persist: false);
            Entitlements.Grant(ProductIds.FullMoonFrenzy, persist: false);
        }

        private bool AnyText(string fragment) =>
            ui.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true).Any(t => t.gameObject.activeInHierarchy && t.text.Contains(fragment));

        private UnityEngine.UI.Button FindButton(string name, int nth = 0) =>
            ui.GetComponentsInChildren<UnityEngine.UI.Button>(true).Where(b => b.name == name).ElementAt(nth);

        /// <summary>A store the test controls by hand, standing in for Google Play.</summary>
        private class ScriptedStore : IStoreBackend
        {
            public string Name => "Scripted";
            public bool IsDevelopmentMock => false;
            public int PurchaseCalls;
            public int RestoreCalls;
            public System.Collections.Generic.List<string> Owned = new System.Collections.Generic.List<string>();
            public event System.Action Connected;
            public event System.Action<string, bool> ConnectFailed;
            public event System.Action<System.Collections.Generic.IReadOnlyList<StoreProductInfo>> ProductsFetched;
            public event System.Action<string> ProductsFetchFailed;
            public event System.Action<System.Collections.Generic.IReadOnlyCollection<string>> OwnedFetched;
            public event System.Action<string> OwnedFetchFailed;
            public event System.Action<string> PurchaseConfirmed;
            public event System.Action<string, PurchaseFailKind, string> PurchaseFailed;
            public event System.Action<string> PurchaseDeferred;

            public void Connect() { }
            public void RaiseConnected() => Connected?.Invoke();
            public void FetchProducts(System.Collections.Generic.IReadOnlyList<string> ids) =>
                ProductsFetched?.Invoke(new System.Collections.Generic.List<StoreProductInfo>
                {
                    new StoreProductInfo { id = ProductIds.MidnightRush, localizedPrice = "EUR 1,99", currencyCode = "EUR", price = 1.99m },
                    new StoreProductInfo { id = ProductIds.FullMoonFrenzy, localizedPrice = "EUR 2,49", currencyCode = "EUR", price = 2.49m }
                });
            public void FetchOwned() => OwnedFetched?.Invoke(new System.Collections.Generic.List<string>(Owned));
            public void Purchase(string id) => PurchaseCalls++;
            public void Restore(System.Action<bool, string> done) { RestoreCalls++; done?.Invoke(true, null); }
            public void Confirm(string id) => PurchaseConfirmed?.Invoke(id);
            public void Fail(string id, PurchaseFailKind kind) => PurchaseFailed?.Invoke(id, kind, "test");
            public void Defer(string id) => PurchaseDeferred?.Invoke(id);
            public void Dispose() { }
            // Silence "never used" warnings for events this test store does not raise.
            private void Unused() { ConnectFailed?.Invoke("", false); ProductsFetchFailed?.Invoke(""); OwnedFetchFailed?.Invoke(""); }
        }

        [UnityTest]
        public IEnumerator Shop_WithoutGooglePlay_SaysNotAvailableYet_AndNeverUnlocks()
        {
            ui.HowToPlay.Close();
            PurchaseManager.Instance.Initialize(game.Database, new UnavailableBackend());
            // Same for ads: never talk to a real ad network from a test run.
            AdsManager.Instance.Initialize(null, new UnavailableAdsProvider("Ads are off in tests."));
            ui.ShowLevelSelect();
            yield return Wait(0.6f);

            Assert.IsTrue(AnyText("Purchases are not available yet"));
            Assert.IsTrue(AnyText("NOT AVAILABLE YET"));
            Assert.IsTrue(AnyText("One-time purchase"));
            Assert.IsFalse(AnyText("BUY  "), "No price or buy label may be shown without the store");
            yield return Shot("07_shop_unavailable");

            FindButton("Buy", 1).onClick.Invoke();
            FindButton("Restore Purchases").onClick.Invoke();
            yield return null;
            Assert.IsFalse(game.IsShiftAvailable(1), "A tap with no store must never unlock");
            Assert.IsFalse(game.StartShift(1));
        }

        [UnityTest]
        public IEnumerator Shop_ShowsStorePrices_AndUnlocksOnlyWhenTheStoreConfirms()
        {
            ui.HowToPlay.Close();
            var store = new ScriptedStore();
            PurchaseManager.Instance.Initialize(game.Database, store);
            ui.ShowLevelSelect();
            yield return Wait(0.6f);

            Assert.IsTrue(AnyText("LOADING PRICE"), "Before the store answers, no price is shown");
            Assert.IsTrue(AnyText("Contacting Google Play"));
            yield return Shot("06_shop_loading");

            store.RaiseConnected();
            yield return Wait(0.5f);
            Assert.IsTrue(AnyText("BUY  EUR 1,99"), "Price must come from the store");
            Assert.IsTrue(AnyText("BUY  EUR 2,49"));
            Assert.IsTrue(AnyText("One-time purchase. Unlocks this shift forever."));
            Assert.IsTrue(AnyText("RESTORE PURCHASES"));
            Assert.IsTrue(AnyText("Comet Burger"), "The card must say what is inside");
            yield return Shot("08_shop_prices");

            // Tapping the real button only asks the store. It must not unlock anything.
            FindButton("Buy", 1).onClick.Invoke();
            yield return Wait(0.3f);
            Assert.AreEqual(1, store.PurchaseCalls);
            Assert.IsFalse(game.IsShiftAvailable(1));
            Assert.IsFalse(game.StartShift(1));
            Assert.IsTrue(AnyText("WORKING"));

            store.Fail(ProductIds.MidnightRush, PurchaseFailKind.Cancelled);
            yield return Wait(0.3f);
            Assert.IsFalse(game.IsShiftAvailable(1));
            Assert.IsTrue(AnyText("Purchase cancelled"));
            yield return Shot("09_shop_cancelled");

            FindButton("Buy", 1).onClick.Invoke();
            store.Defer(ProductIds.MidnightRush);
            yield return Wait(0.3f);
            Assert.IsFalse(game.IsShiftAvailable(1));
            Assert.IsTrue(AnyText("PENDING"));
            yield return Shot("10_shop_pending");

            store.Owned.Add(ProductIds.MidnightRush);
            store.Confirm(ProductIds.MidnightRush);
            yield return Wait(0.6f);
            Assert.IsTrue(game.IsShiftAvailable(1));
            Assert.IsFalse(game.IsShiftAvailable(2), "Buying one shift must not unlock the other");
            Assert.IsTrue(AnyText("Midnight Rush unlocked"));
            yield return Shot("11_shop_after_purchase");

            Assert.IsTrue(game.StartShift(1), "The purchased shift must be playable");
            yield return Wait(0.3f);
            game.QuitToMenu();
        }

        [UnityTest]
        public IEnumerator Restore_UnlocksWhatTheAccountAlreadyOwns()
        {
            ui.HowToPlay.Close();
            var store = new ScriptedStore();
            store.Owned.Add(ProductIds.FullMoonFrenzy);
            PurchaseManager.Instance.Initialize(game.Database, store);
            store.RaiseConnected();
            ui.ShowLevelSelect();
            yield return Wait(0.5f);

            // Ownership is read from the store on start, which is also what a reinstall relies on.
            Assert.IsTrue(game.IsShiftAvailable(2));
            Assert.IsFalse(game.IsShiftAvailable(1));

            store.Owned.Add(ProductIds.MidnightRush);
            FindButton("Restore Purchases").onClick.Invoke();
            yield return Wait(0.4f);
            Assert.AreEqual(1, store.RestoreCalls);
            Assert.IsTrue(game.IsShiftAvailable(1));
            Assert.IsTrue(AnyText("Restored: Midnight Rush"));
        }

        [UnityTest]
        public IEnumerator FullShift_IsPlayableToTheResultsScreen()
        {
            ui.HowToPlay.Close();
            Assert.IsTrue(game.StartShift(0));
            yield return Wait(0.5f);
            yield return Shot("10_hud_intro");

            // Play until a customer is at the counter and a ticket is picked.
            float end = Time.time + 30f;
            while (Time.time < end && game.Orders.Active == null)
            {
                BotStep(game);
                yield return null;
            }
            Assert.IsNotNull(game.Orders.Active, "The bot never found a customer to serve");
            yield return Wait(0.8f);
            yield return Shot("11_hud_ticket_selected");

            // Follow the recipe one step at a time and capture a mid-prep shot.
            int steps = 0;
            end = Time.time + 20f;
            while (Time.time < end && game.Orders.Active != null && !game.Orders.Active.PrepComplete)
            {
                BotStep(game);
                if (++steps == 2) yield return Shot("12_hud_cooking");
                yield return null;
            }

            yield return PlayUntilResults(600f);
            Assert.AreEqual(GameState.Results, game.State, "The shift did not finish");

            var result = game.LastResult;
            Assert.AreEqual(result.customers, result.served + result.walkouts, "Every customer must be either served or a walk-out");
            Assert.Greater(result.served, 0);
            Assert.Greater(result.tips, 0);
            Assert.AreEqual(game.Score.Served, result.served);
            Assert.GreaterOrEqual(result.stars, 1, "A competent bot should earn a star on the gentlest shift");
            Assert.IsFalse(game.IsShiftAvailable(1), "Stars no longer unlock shifts; only the purchase does");

            yield return Wait(2.5f);
            yield return Shot("20_results");
        }

        [UnityTest]
        public IEnumerator Mistakes_AreExplained_AndCostTips()
        {
            ui.HowToPlay.Close();
            game.StartShift(0);

            float end = Time.time + 40f;
            while (Time.time < end && game.Orders.Active == null)
            {
                BotStep(game);
                yield return null;
            }
            var order = game.Orders.Active;
            Assert.IsNotNull(order);
            string heard = null;
            game.Kitchen.Feedback += (message, tone) => { if (tone == FeedbackTone.Bad) heard = message; };

            var wrong = game.Layout.stations.First(s => s.definition != order.NextStation && s.definition.kind == StationKind.Ingredient);
            game.Kitchen.HandleStationTap(wrong);
            yield return Wait(0.4f);

            Assert.AreEqual(1, order.Mistakes);
            Assert.IsNotNull(heard, "The mistake was not explained");
            StringAssert.Contains(order.NextStation.stepInstruction, heard);
            Assert.AreEqual(0, order.StepIndex, "A wrong tap must not advance the recipe");
            yield return Shot("13_hud_mistake");
        }

        [UnityTest]
        public IEnumerator Pause_FreezesPatience_AndResumeContinues()
        {
            ui.HowToPlay.Close();
            game.StartShift(0);
            float end = Time.time + 40f;
            while (Time.time < end && game.Orders.Active == null)
            {
                BotStep(game);
                yield return null;
            }
            var order = game.Orders.Active;
            Assert.IsNotNull(order);

            game.Pause();
            Assert.AreEqual(GameState.Paused, game.State);
            Assert.AreEqual(0f, Time.timeScale);
            float patience = order.Patience;
            yield return Wait(0.5f); // unscaled frames still run
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(patience, order.Patience, 0.0001f, "Patience drained while paused");
            yield return Shot("30_pause");

            game.Resume();
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(1f, Time.timeScale);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.Less(order.Patience, patience, "Patience should run again after resuming");
        }

        [UnityTest]
        public IEnumerator Restart_ReturnsToACleanSlate()
        {
            ui.HowToPlay.Close();
            game.StartShift(0);
            float end = Time.time + 60f;
            while (Time.time < end && game.Score.Served < 1)
            {
                BotStep(game);
                yield return null;
            }
            Assert.GreaterOrEqual(game.Score.Served, 1);

            game.Pause();
            game.RestartShift();
            yield return null;

            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(0, game.Score.Served);
            Assert.AreEqual(0, game.Score.Tips);
            Assert.AreEqual(0, game.Score.Walkouts);
            Assert.AreEqual(0, game.Orders.OpenOrders.Count);
            Assert.IsNull(game.Orders.Active);
            Assert.AreEqual(0, game.Customers.Spawned);
            Assert.AreEqual(0, game.Customers.Resolved);
            Assert.IsNull(game.Events.Current);
            Assert.IsFalse(game.Layout.stations.Any(s => s.Blocked || s.Working || s.Hinted));

            // And it plays again normally.
            yield return PlayUntilResults(600f);
            Assert.AreEqual(GameState.Results, game.State);
            Assert.AreEqual(game.LastResult.customers, game.LastResult.served + game.LastResult.walkouts);
        }

        [UnityTest]
        public IEnumerator QuitToMenu_ThenStartAgain_Works()
        {
            ui.HowToPlay.Close();
            game.StartShift(0);
            yield return Wait(6f);
            game.Pause();
            game.QuitToMenu();
            yield return Wait(0.5f);
            Assert.AreEqual(GameState.Menu, game.State);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(0, game.Customers.Customers.Count);
            Assert.IsTrue(game.StartShift(0));
            yield return Wait(0.5f);
            Assert.AreEqual(GameState.Playing, game.State);
        }

        [UnityTest]
        public IEnumerator EveryEvent_StartsExplainsItself_AndEndsCleanly()
        {
            GrantAllShifts();
            ui.HowToPlay.Close();
            Assert.IsTrue(game.StartShift(2)); // all dishes, all customers

            // Let a few customers arrive so events have something to act on.
            float end = Time.time + 60f;
            while (Time.time < end && game.Customers.Customers.Count(c => c.IsWaitingAtCounter) < 2)
            {
                BotStep(game);
                yield return null;
            }
            yield return Wait(1.0f);

            foreach (var definition in game.Database.events)
            {
                game.Events.ResetAll();
                game.Events.BeginShift(game.CurrentShift); // fresh event budget for the test
                bool started = game.Events.StartEvent(definition);
                if (!started)
                {
                    Debug.Log($"[Test] Event '{definition.title}' declined to start (allowed: it was unfair right now).");
                    continue;
                }

                Assert.IsNotNull(game.Events.Current);
                Assert.IsFalse(string.IsNullOrWhiteSpace(game.Events.Current.description), definition.title + " has no description");
                Assert.IsFalse(game.Events.Current.description.Contains("{"), definition.title + " has an unfilled token: " + game.Events.Current.description);
                yield return Wait(1.2f);
                yield return Shot("40_event_" + definition.id);

                // Keep serving while the event runs; nothing may throw.
                for (int i = 0; i < 90; i++) { BotStep(game); yield return null; }

                game.Events.ResetAll();
                yield return Wait(1.5f); // lights ease back on over a moment, never snap
                Assert.IsNull(game.Events.Current);
                Assert.IsFalse(game.Layout.stations.Any(s => s.Blocked), definition.title + " left a station blocked");
                Assert.AreEqual(1f, game.Orders.PatienceDrainMultiplier, 0.0001f, definition.title + " left patience slowed");
                Assert.AreEqual(1f, game.Layout.lighting.Power, 0.01f, definition.title + " left the lights dimmed");
                Assert.AreEqual(0f, game.Score.CriticBonus, definition.title + " left the critic bonus on");
                Assert.AreEqual(0f, game.Kitchen.PhotoEventBonus, definition.title + " left the photo bonus on");
                Assert.IsFalse(game.Orders.OpenOrders.Any(o => o.Swapped), definition.title + " left a SWAPPED flag");
            }
        }

        [UnityTest]
        public IEnumerator Orders_AreNeverPaidTwice_DuringAFullShiftWithMistakes()
        {
            ui.HowToPlay.Close();
            int awards = 0;
            game.StartShift(0);
            game.Kitchen.Served += (order, outcome, customer) => awards++;

            yield return PlayUntilResults(600f, makeMistakes: true);
            Assert.AreEqual(GameState.Results, game.State);
            Assert.AreEqual(game.Score.Served, awards, "Served event count must match paid orders");
            Assert.AreEqual(game.LastResult.served, awards);

            // Tapping around on the results screen must never pay anything.
            int tips = game.Score.Tips;
            foreach (var customer in game.Customers.Customers.ToList())
                if (customer != null) game.Kitchen.HandleCustomerTap(customer);
            Assert.AreEqual(tips, game.Score.Tips);
        }

        [UnityTest]
        public IEnumerator ReduceMotion_SuppressesFlashShakeAndFlicker()
        {
            ui.HowToPlay.Close();
            SaveSystem.Settings.reduceMotion = true;
            SaveSystem.NotifySettingsChanged(false);
            game.StartShift(0);
            yield return Wait(2f);

            game.Layout.lighting.SetPower(0.3f);
            // With reduced motion the dim must be smooth: lights never go above the starting level once dimming.
            float previous = float.MaxValue;
            for (int i = 0; i < 40; i++)
            {
                float key = game.Layout.lighting.keyLight.intensity;
                Assert.LessOrEqual(key, previous + 0.0001f, "Light flickered upwards during an outage");
                previous = key;
                yield return null;
            }
            game.Layout.lighting.SetPower(1f, true);
        }

        [UnityTest]
        public IEnumerator Level2_And_Level3_Screens_Render()
        {
            GrantAllShifts();
            ui.HowToPlay.Close();
            ui.ShowLevelSelect();
            yield return Wait(0.6f);
            yield return Shot("05_level_select_unlocked");

            Assert.IsTrue(game.StartShift(1));
            float end = Time.time + 60f;
            while (Time.time < end && game.Customers.Customers.Count(c => c.IsWaitingAtCounter) < 3)
            {
                yield return null;
            }
            for (int i = 0; i < 6; i++) { BotStep(game); yield return null; }
            yield return Wait(1.2f);
            yield return Shot("14_shift2_counter");
        }
    }
}
