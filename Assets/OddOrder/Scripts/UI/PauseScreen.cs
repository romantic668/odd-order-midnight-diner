using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OddOrder.UI
{
    /// <summary>
    /// Pause menu during a shift, and the settings panel from the main menu. Same toggles in
    /// both places so settings are always one tap away.
    /// </summary>
    public class PauseScreen : UIScreen
    {
        private class Switch
        {
            public Image track;
            public RectTransform knob;
            public TextMeshProUGUI state;
            public float position;
            public bool on;
        }

        private TextMeshProUGUI title;
        private TextMeshProUGUI subtitle;
        private Switch soundSwitch;
        private Switch musicSwitch;
        private Switch motionSwitch;
        private Slider soundSlider;
        private Slider musicSlider;
        private CanvasGroup soundSliderGroup;
        private CanvasGroup musicSliderGroup;
        private GameObject privacyRow;

        private GameObject gameButtons;
        private GameObject menuButtons;
        private TextMeshProUGUI resetLabel;
        private bool resetArmed;
        private bool inGame;

        protected override void Build()
        {
            var scrim = UIKit.Image("Scrim", transform, null, UITheme.Scrim, true);
            scrim.rectTransform.Fill();

            var card = UIKit.Panel("Card", transform, UITheme.Paper, 1f, true);
            card.rectTransform.Pin(UIKit.Center, UIKit.Center, Vector2.zero, new Vector2(940f, 1740f));

            title = UIKit.Text("Title", card.transform, "PAUSED", 80f, UITheme.Ink);
            title.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -36f), new Vector2(860f, 96f));
            subtitle = UIKit.Text("Subtitle", card.transform, "", 30f, UITheme.InkSoft, TextAlignmentOptions.Center, false);
            subtitle.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -134f), new Vector2(860f, 44f));

            float y = -190f;
            (musicSwitch, musicSlider, musicSliderGroup) = BuildRow(card.transform, "Music", "Late-night diner loop", y, ToggleMusic,
                UITheme.Teal, SaveSystem.Settings.musicVolume, OnMusicSlider);
            y -= 252f;
            (soundSwitch, soundSlider, soundSliderGroup) = BuildRow(card.transform, "Sound", "Kitchen, customers, buttons", y, ToggleSound,
                UITheme.Coral, SaveSystem.Settings.soundVolume, OnSoundSlider);
            y -= 252f;
            motionSwitch = BuildRow(card.transform, "Reduce flashing & motion", "No flicker, flashes, shake or bouncing", y, ToggleMotion).Item1;
            y -= 152f;

            // Only shown when the ad consent framework says players in this region must be able to change their choice.
            var privacy = UIKit.Button("Ad Privacy Options", card.transform, "AD PRIVACY OPTIONS", UITheme.PanelSoft, Color.white, 38f, OnPrivacyTapped);
            privacy.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.Top, new Vector2(0f, y), new Vector2(860f, 108f));
            privacyRow = privacy.gameObject;

            // ---- in-shift buttons
            var game = UIKit.Rect("Shift Buttons", card.transform);
            game.Pin(UIKit.Bottom, UIKit.Bottom, new Vector2(0f, 40f), new Vector2(860f, 620f));
            gameButtons = game.gameObject;

            var resume = UIKit.Button("Resume", game, "RESUME", UITheme.Coral, Color.white, 58f, () => Root.Game.Resume());
            resume.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.Top, new Vector2(0f, 0f), new Vector2(860f, 160f));
            var restart = UIKit.Button("Restart", game, "RESTART SHIFT", UITheme.Teal, UITheme.Ink, 44f, () => Root.Game.RestartShift());
            restart.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -184f), new Vector2(860f, 126f));
            var how = UIKit.Button("How To Play", game, "HOW TO PLAY", UITheme.PanelSoft, Color.white, 44f, () => Root.HowToPlay.Open());
            how.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -334f), new Vector2(860f, 126f));
            var quit = UIKit.Button("Quit", game, "QUIT TO MENU", UITheme.PaperDim, UITheme.Ink, 44f, () => Root.Game.QuitToMenu(), Sfx.UiBack);
            quit.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -484f), new Vector2(860f, 126f));

            // ---- main-menu buttons
            var menu = UIKit.Rect("Menu Buttons", card.transform);
            menu.Pin(UIKit.Bottom, UIKit.Bottom, new Vector2(0f, 40f), new Vector2(860f, 730f));
            menuButtons = menu.gameObject;

            var done = UIKit.Button("Done", menu, "DONE", UITheme.Coral, Color.white, 58f, () => Hide(), Sfx.UiBack);
            done.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.Top, new Vector2(0f, 0f), new Vector2(860f, 160f));
            var how2 = UIKit.Button("How To Play", menu, "HOW TO PLAY", UITheme.Teal, UITheme.Ink, 44f, () => Root.HowToPlay.Open());
            how2.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -184f), new Vector2(860f, 126f));
            var reset = UIKit.Button("Reset Progress", menu, "RESET PROGRESS", UITheme.PaperDim, UITheme.Ink, 40f, OnResetTapped);
            reset.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -334f), new Vector2(860f, 126f));
            resetLabel = reset.GetComponentInChildren<TextMeshProUGUI>();

            var note = UIKit.Text("Note", menu, "Progress and settings are saved on this device only.", 26f, UITheme.InkSoft, TextAlignmentOptions.Center, false);
            note.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -484f), new Vector2(860f, 52f));

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            BuildDevStoreRow(menu);
            BuildDevAdsRow(menu);
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // DEVELOPMENT ONLY: controls for the fake store. Compiled out of release builds.
        private TextMeshProUGUI devMockLabel;
        private TextMeshProUGUI devOutcomeLabel;

        private void BuildDevStoreRow(RectTransform menu)
        {
            const float width = 276f;
            var mock = UIKit.Button("Dev Mock Store", menu, "DEV MOCK STORE: OFF", UITheme.Warn, UITheme.Ink, 26f, () =>
            {
                DevPurchaseSettings.MockEnabled = !DevPurchaseSettings.MockEnabled;
                RefreshDevStoreRow();
            });
            mock.GetComponent<RectTransform>().Pin(UIKit.TopLeft, UIKit.TopLeft, new Vector2(0f, -540f), new Vector2(width, 80f));
            devMockLabel = mock.GetComponentInChildren<TextMeshProUGUI>();

            var outcome = UIKit.Button("Dev Mock Outcome", menu, "NEXT BUY: SUCCEED", UITheme.Warn, UITheme.Ink, 26f, () =>
            {
                DevPurchaseSettings.Outcome = (MockOutcome)(((int)DevPurchaseSettings.Outcome + 1) % 4);
                RefreshDevStoreRow();
            });
            outcome.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -540f), new Vector2(width, 80f));
            devOutcomeLabel = outcome.GetComponentInChildren<TextMeshProUGUI>();

            var clear = UIKit.Button("Dev Clear Mock", menu, "CLEAR MOCK BUYS", UITheme.Warn, UITheme.Ink, 26f, () => DevMockBackend.ClearMockPurchases());
            clear.GetComponent<RectTransform>().Pin(UIKit.TopRight, UIKit.TopRight, new Vector2(0f, -540f), new Vector2(width, 80f));
        }

        private TextMeshProUGUI devAdsLabel;
        private TextMeshProUGUI devAdOutcomeLabel;

        // DEVELOPMENT ONLY: controls for the fake ad network. Compiled out of release builds.
        private void BuildDevAdsRow(RectTransform menu)
        {
            const float width = 420f;
            var mock = UIKit.Button("Dev Mock Ads", menu, "DEV MOCK ADS: OFF", UITheme.Warn, UITheme.Ink, 26f, () =>
            {
                DevAdsSettings.MockEnabled = !DevAdsSettings.MockEnabled;
                RefreshDevStoreRow();
            });
            mock.GetComponent<RectTransform>().Pin(UIKit.TopLeft, UIKit.TopLeft, new Vector2(0f, -636f), new Vector2(width, 80f));
            devAdsLabel = mock.GetComponentInChildren<TextMeshProUGUI>();

            var outcome = UIKit.Button("Dev Mock Ad Outcome", menu, "NEXT AD: COMPLETE", UITheme.Warn, UITheme.Ink, 26f, () =>
            {
                DevAdsSettings.Outcome = (MockAdOutcome)(((int)DevAdsSettings.Outcome + 1) % 4);
                RefreshDevStoreRow();
            });
            outcome.GetComponent<RectTransform>().Pin(UIKit.TopRight, UIKit.TopRight, new Vector2(0f, -636f), new Vector2(width, 80f));
            devAdOutcomeLabel = outcome.GetComponentInChildren<TextMeshProUGUI>();
        }

        private void RefreshDevStoreRow()
        {
            if (devMockLabel == null) return;
            devAdsLabel.text = DevAdsSettings.MockEnabled ? "DEV MOCK ADS: ON (restart)" : "DEV MOCK ADS: OFF";
            devAdOutcomeLabel.text = "NEXT AD: " + DevAdsSettings.Outcome.ToString().ToUpperInvariant();
            devMockLabel.text = DevPurchaseSettings.MockEnabled ? "DEV MOCK STORE: ON (restart)" : "DEV MOCK STORE: OFF";
            devOutcomeLabel.text = "NEXT BUY: " + DevPurchaseSettings.Outcome.ToString().ToUpperInvariant();
        }
#endif

        /// <summary>A switch row (mute / on-off). With a slider it is taller: the switch on top, the volume slider under it.</summary>
        private (Switch, Slider, CanvasGroup) BuildRow(Transform parent, string label, string hint, float y, UnityEngine.Events.UnityAction onTap,
            Color sliderColor = default, float sliderValue = 1f, UnityEngine.Events.UnityAction<float> onSlider = null)
        {
            Slider slider = null;
            CanvasGroup sliderGroup = null;
            bool hasSlider = onSlider != null;
            var row = UIKit.Panel("Row " + label, parent, UITheme.PaperDim, 1.4f, true);
            row.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, y), new Vector2(860f, hasSlider ? 236f : 136f));

            // Only the top part of the row toggles; the slider below has its own touch handling.
            var toggleArea = UIKit.Rect("Toggle Area", row.transform);
            toggleArea.Pin(UIKit.Top, UIKit.Top, Vector2.zero, new Vector2(860f, 136f));
            var toggleHit = toggleArea.gameObject.AddComponent<Image>();
            toggleHit.color = Color.clear;
            UIKit.HitArea(toggleArea.gameObject, toggleHit, onTap);

            var name = UIKit.Text("Label", toggleArea, label, 40f, UITheme.Ink, TextAlignmentOptions.Left);
            name.rectTransform.Fill(30f, 56f, 250f, 14f);
            name.enableAutoSizing = true;
            name.fontSizeMin = 28f;
            name.fontSizeMax = 40f;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            var caption = UIKit.Text("Hint", toggleArea, hint, 26f, UITheme.InkSoft, TextAlignmentOptions.Left, false);
            caption.rectTransform.Fill(30f, 14f, 250f, 82f);
            caption.textWrappingMode = TextWrappingModes.NoWrap;

            var sw = new Switch();
            sw.track = UIKit.Panel("Track", toggleArea, UITheme.InkSoft, 3f);
            sw.track.rectTransform.Pin(UIKit.Right, UIKit.Right, new Vector2(-26f, 0f), new Vector2(190f, 92f));
            sw.state = UIKit.Text("State", sw.track.transform, "OFF", 30f, Color.white);
            sw.state.rectTransform.Fill();
            var knob = UIKit.Image("Knob", sw.track.transform, UISprites.Circle, Color.white);
            sw.knob = knob.rectTransform;
            sw.knob.Pin(UIKit.Left, UIKit.Center, new Vector2(46f, 0f), new Vector2(84f, 84f));

            if (hasSlider)
            {
                slider = UIKit.Slider("Volume", row.transform, sliderValue, sliderColor, onSlider, OnSliderReleased);
                slider.GetComponent<RectTransform>().Pin(UIKit.Bottom, UIKit.Bottom, new Vector2(0f, 6f), new Vector2(860f, 100f));
                sliderGroup = slider.gameObject.AddComponent<CanvasGroup>();

                var low = UIKit.Text("Quiet", row.transform, "-", 40f, UITheme.InkSoft);
                low.rectTransform.Pin(UIKit.BottomLeft, UIKit.BottomLeft, new Vector2(8f, 28f), new Vector2(40f, 56f));
                var high = UIKit.Text("Loud", row.transform, "+", 40f, UITheme.InkSoft);
                high.rectTransform.Pin(UIKit.BottomRight, UIKit.BottomRight, new Vector2(-8f, 28f), new Vector2(40f, 56f));
            }
            return (sw, slider, sliderGroup);
        }

        private void OnMusicSlider(float value)
        {
            var s = SaveSystem.Settings;
            s.musicVolume = value;
            if (value > 0.001f && !s.musicOn) s.musicOn = true; // moving the slider up un-mutes
            SaveSystem.NotifySettingsChanged(false);
            Sync(false);
        }

        private void OnSoundSlider(float value)
        {
            var s = SaveSystem.Settings;
            s.soundVolume = value;
            if (value > 0.001f && !s.soundOn) s.soundOn = true;
            SaveSystem.NotifySettingsChanged(false);
            Sync(false);
        }

        private void OnSliderReleased()
        {
            SaveSystem.Save();
            // A sample at the chosen loudness, so the player can judge it.
            AudioManager.PlaySfx(Sfx.Serve);
        }

        private void OnPrivacyTapped() => AdsManager.ShowPrivacyOptions();

        /// <summary>Opens as the pause menu (during a shift) or as plain settings (from the main menu).</summary>
        public void Open(bool duringShift)
        {
            inGame = duringShift;
            title.text = duringShift ? "PAUSED" : "SETTINGS";
            subtitle.text = duringShift ? "The kitchen is frozen. Nobody loses patience while you are here." : "Make the diner comfortable for you.";
            gameButtons.SetActive(duringShift);
            menuButtons.SetActive(!duringShift);
            resetArmed = false;
            resetLabel.text = "RESET PROGRESS";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            RefreshDevStoreRow();
#endif
            Show();
            Sync(true);
        }

        protected override void OnShow() => Sync(true);

        private void ToggleSound()
        {
            SaveSystem.Settings.soundOn = !SaveSystem.Settings.soundOn;
            SaveSystem.NotifySettingsChanged();
            Sync(false);
            AudioManager.PlaySfx(Sfx.Toggle);
        }

        private void ToggleMusic()
        {
            SaveSystem.Settings.musicOn = !SaveSystem.Settings.musicOn;
            SaveSystem.NotifySettingsChanged();
            Sync(false);
            AudioManager.PlaySfx(Sfx.Toggle);
        }

        private void ToggleMotion()
        {
            SaveSystem.Settings.reduceMotion = !SaveSystem.Settings.reduceMotion;
            SaveSystem.NotifySettingsChanged();
            Sync(false);
            AudioManager.PlaySfx(Sfx.Toggle);
        }

        private void OnResetTapped()
        {
            if (!resetArmed)
            {
                resetArmed = true;
                resetLabel.text = "TAP AGAIN TO ERASE STARS & SCORES";
                return;
            }
            resetArmed = false;
            SaveSystem.ResetProgress();
            resetLabel.text = "PROGRESS RESET";
        }

        private void Sync(bool instant)
        {
            if (soundSwitch == null) return;
            var s = SaveSystem.Settings;
            Apply(soundSwitch, s.soundOn, instant);
            Apply(musicSwitch, s.musicOn, instant);
            Apply(motionSwitch, s.reduceMotion, instant);

            // Sliders show the saved volume; they fade when that bus is muted (the volume itself is kept).
            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(s.musicVolume);
                musicSliderGroup.alpha = s.musicOn ? 1f : 0.4f;
            }
            if (soundSlider != null)
            {
                soundSlider.SetValueWithoutNotify(s.soundVolume);
                soundSliderGroup.alpha = s.soundOn ? 1f : 0.4f;
            }
            if (privacyRow != null) privacyRow.SetActive(AdsManager.PrivacyOptionsRequired);
        }

        private static void Apply(Switch sw, bool on, bool instant)
        {
            sw.on = on;
            sw.state.text = on ? "ON" : "OFF";
            sw.state.alignment = on ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
            sw.state.margin = new Vector4(24f, 0f, 24f, 0f);
            sw.track.color = on ? UITheme.Good : UITheme.InkSoft;
            if (instant || SaveSystem.ReduceMotion)
            {
                sw.position = on ? 1f : 0f;
                Place(sw);
            }
        }

        private static void Place(Switch sw) => sw.knob.anchoredPosition = new Vector2(Mathf.Lerp(46f, 144f, sw.position), 0f);

        protected override void Update()
        {
            base.Update();
            if (soundSwitch == null) return;
            Animate(soundSwitch);
            Animate(musicSwitch);
            Animate(motionSwitch);
        }

        private static void Animate(Switch sw)
        {
            float target = sw.on ? 1f : 0f;
            if (Mathf.Approximately(sw.position, target)) return;
            sw.position = Mathf.MoveTowards(sw.position, target, Time.unscaledDeltaTime * 8f);
            Place(sw);
        }
    }
}
