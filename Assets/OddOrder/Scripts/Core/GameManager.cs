using System;
using UnityEngine;

namespace OddOrder
{
    public enum GameState { Menu, Playing, Paused, Results }

    /// <summary>
    /// The game's single state machine. Starts, pauses, restarts and finishes shifts, and makes
    /// sure every system is reset in a known order so a restart always begins from a clean slate.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static bool IsPlaying => Instance != null && Instance.State == GameState.Playing;

        [SerializeField] private GameDatabase database;
        [SerializeField] private DinerLayout layout;
        [SerializeField] private OrderManager orders;
        [SerializeField] private KitchenController kitchen;
        [SerializeField] private CustomerSpawner customers;
        [SerializeField] private EventDirector events;
        [SerializeField] private ScoreKeeper score;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private CameraRig cameraRig;

        public GameDatabase Database => database;
        public DinerLayout Layout => layout;
        public OrderManager Orders => orders;
        public KitchenController Kitchen => kitchen;
        public CustomerSpawner Customers => customers;
        public EventDirector Events => events;
        public ScoreKeeper Score => score;
        public AudioManager Audio => audioManager;
        public CameraRig CameraRig => cameraRig;

        public GameState State { get; private set; } = GameState.Menu;
        public ShiftDefinition CurrentShift { get; private set; }
        public int CurrentShiftIndex { get; private set; }
        public ShiftResult LastResult { get; private set; }

        public event Action<GameState> StateChanged;
        /// <summary>Raised after every system has been reset and the new shift is live.</summary>
        public event Action<ShiftDefinition> ShiftStarted;

        /// <summary>Used by the scene generator to wire the scene without the Inspector.</summary>
        public void Configure(GameDatabase db, DinerLayout diner, OrderManager orderManager, KitchenController kitchenController,
            CustomerSpawner spawner, EventDirector director, ScoreKeeper keeper, AudioManager audio, CameraRig rig)
        {
            database = db;
            layout = diner;
            orders = orderManager;
            kitchen = kitchenController;
            customers = spawner;
            events = director;
            score = keeper;
            audioManager = audio;
            cameraRig = rig;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;
            if (database != null) ArtKit.Library = database.art;
            SaveSystem.Load();

            // Connects to Google Play (Android builds only) and loads what the player owns.
            var purchaseManager = GetComponent<PurchaseManager>();
            if (purchaseManager == null) purchaseManager = gameObject.AddComponent<PurchaseManager>();
            if (database != null) purchaseManager.Initialize(database);

            // Warm colour grade (URP post-processing) for the whole diner.
            if (GetComponent<DinerGrade>() == null) gameObject.AddComponent<DinerGrade>();

            // Optional rewarded ads (Google Mobile Ads). Never shows anything by itself; see AdsManager.
            var adsManager = GetComponent<AdsManager>();
            if (adsManager == null) adsManager = gameObject.AddComponent<AdsManager>();
            adsManager.Initialize();
        }

        private void OnEnable()
        {
            if (orders != null) orders.OrderClosed += OnOrderClosed;
        }

        private void OnDisable()
        {
            if (orders != null) orders.OrderClosed -= OnOrderClosed;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
        }

        private void OnOrderClosed(Order order)
        {
            // Serving is scored by the kitchen at the moment of the hand-over; walk-outs are scored here.
            if (order.State == OrderState.Expired) score.RegisterWalkout(order);
        }

        public int ShiftCount => database != null ? database.shifts.Length : 0;

        /// <summary>Free shifts are always open. A paid shift opens only when the store says the player owns it.</summary>
        public bool IsShiftAvailable(int index)
        {
            if (database == null || index < 0 || index >= database.shifts.Length) return false;
            var shift = database.shifts[index];
            return shift != null && (!shift.IsPaid || Entitlements.IsOwned(shift.productId));
        }

        /// <summary>Extra starting reputation the current shift got from the optional rewarded ad (0 normally).</summary>
        public int HeadStart { get; private set; }

        /// <param name="headStartReputation">Only the rewarded-ad retry passes a value here, after the ad provider confirmed the reward.</param>
        public bool StartShift(int index, int headStartReputation = 0)
        {
            if (database == null || index < 0 || index >= database.shifts.Length) return false;
            if (!IsShiftAvailable(index)) return false;

            ResetRun();
            CurrentShiftIndex = index;
            CurrentShift = database.shifts[index];

            HeadStart = Mathf.Max(0, headStartReputation);
            score.ResetFor(CurrentShift, HeadStart);
            kitchen.BeginShift(CurrentShift);
            customers.BeginShift(CurrentShift);
            events.BeginShift(CurrentShift);

            SetState(GameState.Playing);
            ShiftStarted?.Invoke(CurrentShift);
            return true;
        }

        public void RestartShift() => StartShift(CurrentShiftIndex);

        /// <summary>Replays the current shift with a reputation head start (the rewarded-ad bonus).</summary>
        public bool RestartShiftWithHeadStart(int reputation) => StartShift(CurrentShiftIndex, reputation);

        public void Pause()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            if (audioManager != null) audioManager.SetGameplayPaused(true);
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            if (audioManager != null) audioManager.SetGameplayPaused(false);
            SetState(GameState.Playing);
        }

        public void QuitToMenu()
        {
            ResetRun();
            SetState(GameState.Menu);
        }

        /// <summary>Called by the customer spawner once every customer of the shift has been resolved.</summary>
        public void CompleteShift()
        {
            if (State != GameState.Playing) return;

            var result = score.BuildResult(CurrentShift, CurrentShiftIndex);
            LastResult = SaveSystem.RecordResult(result);

            // Stop anything that could still change the outcome, but let customers finish walking out.
            events.ResetAll();
            kitchen.ResetAll();
            if (audioManager != null) audioManager.ResetMix();
            SetState(GameState.Results);
        }

        /// <summary>
        /// Returns every system to its idle state. Order matters: events first (they restore
        /// lights and unblock stations), then the kitchen, customers and finally the tickets.
        /// </summary>
        private void ResetRun()
        {
            Time.timeScale = 1f;
            events.ResetAll();
            kitchen.ResetAll();
            customers.ResetAll();
            orders.ResetAll();
            Fx.ClearAll();
            if (audioManager != null)
            {
                audioManager.SetGameplayPaused(false);
                audioManager.ResetMix();
            }
        }

        private void SetState(GameState next)
        {
            if (State == next) return;
            State = next;
            // The music follows the state: shift bed while cooking (and while paused), calm bed everywhere else.
            if (audioManager != null)
                audioManager.SetMusicScene(next == GameState.Playing || next == GameState.Paused ? MusicScene.Shift : MusicScene.Menu);
            StateChanged?.Invoke(next);
        }

        private void OnApplicationPause(bool paused)
        {
            // Phone call, app switch, screen lock: never let patience drain while the player is away.
            if (paused) Pause();
        }
    }
}
