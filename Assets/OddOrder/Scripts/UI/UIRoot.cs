using UnityEngine;

namespace OddOrder.UI
{
    /// <summary>
    /// Builds the whole interface at start-up and decides which screen is visible for each
    /// game state. Lives on the scene's Canvas.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class UIRoot : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera;

        /// <summary>Extra canvas units kept clear under the front row so station name tags are never covered by the ticket.</summary>
        private const float StationTagMargin = 70f;

        public GameManager Game { get; private set; }
        public RectTransform CanvasRect { get; private set; }
        public Camera WorldCamera => worldCamera;

        public MainMenuScreen MainMenu { get; private set; }
        public LevelSelectScreen LevelSelect { get; private set; }
        public HudScreen Hud { get; private set; }
        public PauseScreen Pause { get; private set; }
        public ResultsScreen Results { get; private set; }
        public HowToPlayScreen HowToPlay { get; private set; }

        private bool built;

        public void Configure(Camera cameraToUse) => worldCamera = cameraToUse;

        private void Start()
        {
            Game = GameManager.Instance;
            if (Game == null)
            {
                Debug.LogError("[OddOrder] UIRoot needs a GameManager in the scene. Use the menu Odd Order > Generate Diner Scene.");
                enabled = false;
                return;
            }
            if (worldCamera == null) worldCamera = Camera.main;
            CanvasRect = (RectTransform)transform;

            // Order matters: later screens draw on top of earlier ones.
            Hud = Add<HudScreen>("HUD");
            MainMenu = Add<MainMenuScreen>("Main Menu");
            LevelSelect = Add<LevelSelectScreen>("Level Select");
            Results = Add<ResultsScreen>("Results");
            Pause = Add<PauseScreen>("Pause And Settings");
            HowToPlay = Add<HowToPlayScreen>("How To Play");
            built = true;

            Game.StateChanged += OnStateChanged;
            ShowMainMenu();

            if (!SaveSystem.Data.seenHowToPlay) HowToPlay.Open();
        }

        private void OnDestroy()
        {
            if (Game != null) Game.StateChanged -= OnStateChanged;
        }

        private T Add<T>(string screenName) where T : UIScreen
        {
            var rect = UIKit.Rect(screenName, transform);
            var screen = rect.gameObject.AddComponent<T>();
            screen.Init(this);
            return screen;
        }

        private void OnStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Menu:
                    ShowMainMenu();
                    break;
                case GameState.Playing:
                    MainMenu.Hide();
                    LevelSelect.Hide();
                    Results.Hide();
                    Pause.Hide();
                    Hud.Show();
                    break;
                case GameState.Paused:
                    Pause.Open(true);
                    break;
                case GameState.Results:
                    Pause.Hide();
                    Hud.Hide();
                    Results.Show();
                    break;
            }
        }

        public void ShowMainMenu()
        {
            Hud.Hide();
            LevelSelect.Hide();
            Results.Hide();
            Pause.Hide();
            MainMenu.Show();
        }

        public void ShowLevelSelect()
        {
            Hud.Hide();
            MainMenu.Hide();
            Results.Hide();
            Pause.Hide();
            LevelSelect.Show();
        }

        /// <summary>Android back button / Escape: always does the least surprising thing.</summary>
        public void OnBack()
        {
            if (!built) return;
            AudioManager.PlaySfx(Sfx.UiBack);

            if (HowToPlay.IsShown) { HowToPlay.Close(); return; }

            switch (Game.State)
            {
                case GameState.Playing:
                    Game.Pause();
                    break;
                case GameState.Paused:
                    Game.Resume();
                    break;
                case GameState.Results:
                    Game.QuitToMenu();
                    ShowLevelSelect();
                    break;
                default:
                    if (Pause.IsShown) Pause.Hide();
                    else if (LevelSelect.IsShown) ShowMainMenu();
                    break;
            }
        }

        /// <summary>Converts a world position to an anchored position for an element centred on the canvas.</summary>
        public Vector2 WorldToCanvas(Vector3 world)
        {
            if (worldCamera == null) return Vector2.zero;
            Vector3 viewport = worldCamera.WorldToViewportPoint(world);
            Rect rect = CanvasRect.rect;
            return new Vector2((viewport.x - 0.5f) * rect.width, (viewport.y - 0.5f) * rect.height);
        }

        private void LateUpdate()
        {
            if (!built || Game.CameraRig == null) return;
            // Keep the front of the kitchen just above the order panel on every screen shape.
            float height = CanvasRect.rect.height;
            if (height > 1f) Game.CameraRig.anchorViewportY = Mathf.Clamp((Hud.BottomReserve + StationTagMargin) / height, 0.05f, 0.4f);
        }
    }
}
