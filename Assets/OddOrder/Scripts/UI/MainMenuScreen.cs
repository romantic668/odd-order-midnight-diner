using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OddOrder.UI
{
    /// <summary>Title screen, drawn over the live diner so the scene is the backdrop.</summary>
    public class MainMenuScreen : UIScreen
    {
        private RectTransform logo;
        private TextMeshProUGUI progressLabel;
        private TextMeshProUGUI playLabel;

        protected override void Build()
        {
            // Soft shades at the top and bottom keep text readable but leave the diner visible.
            var topShade = UIKit.Image("Top Shade", transform, null, UITheme.Scrim.WithAlpha(0.55f));
            topShade.rectTransform.anchorMin = new Vector2(0f, 0.68f);
            topShade.rectTransform.anchorMax = Vector2.one;
            topShade.rectTransform.offsetMin = topShade.rectTransform.offsetMax = Vector2.zero;
            var bottomShade = UIKit.Image("Bottom Shade", transform, null, UITheme.Scrim.WithAlpha(0.7f));
            bottomShade.rectTransform.anchorMin = Vector2.zero;
            bottomShade.rectTransform.anchorMax = new Vector2(1f, 0.36f);
            bottomShade.rectTransform.offsetMin = bottomShade.rectTransform.offsetMax = Vector2.zero;

            var safe = UIKit.Rect("Safe Area", transform);
            safe.Fill();
            safe.gameObject.AddComponent<SafeArea>();

            // ---- logo
            logo = UIKit.Rect("Logo", safe);
            logo.Pin(new Vector2(0.5f, 0.84f), UIKit.Center, Vector2.zero, new Vector2(980f, 420f));

            var sign = UIKit.Panel("Sign", logo, UITheme.Panel.WithAlpha(0.92f));
            sign.rectTransform.Fill(40f, 30f, 40f, 30f);
            var glow = UIKit.Image("Sign Outline", logo, UISprites.RoundedOutline, UITheme.Coral);
            glow.rectTransform.Fill(34f, 24f, 34f, 24f);

            var title = UIKit.Text("Title", logo, "ODD ORDER", 150f, UITheme.Butter);
            title.rectTransform.Fill(60f, 150f, 60f, 44f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 80f;
            title.fontSizeMax = 150f;
            title.characterSpacing = 4f;

            var subtitle = UIKit.Text("Subtitle", logo, "MIDNIGHT DINER", 62f, UITheme.Teal);
            subtitle.rectTransform.Fill(60f, 86f, 60f, 232f);
            subtitle.characterSpacing = 14f;

            var tagline = UIKit.Text("Tagline", logo, "Strange guests. Stranger orders. Open all night.", 30f, Color.white, TextAlignmentOptions.Center, false);
            tagline.rectTransform.Fill(60f, 40f, 60f, 316f);

            // ---- buttons
            var column = UIKit.Rect("Buttons", safe);
            column.Pin(new Vector2(0.5f, 0f), UIKit.Bottom, new Vector2(0f, 70f), new Vector2(820f, 560f));

            var play = UIKit.Button("Play", column, "START A SHIFT", UITheme.Coral, Color.white, 60f, () => Root.ShowLevelSelect());
            play.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.Top, new Vector2(0f, 0f), new Vector2(820f, 170f));
            playLabel = play.GetComponentInChildren<TextMeshProUGUI>();

            var how = UIKit.Button("How To Play", column, "HOW TO PLAY", UITheme.Teal, UITheme.Ink, 44f, () => Root.HowToPlay.Open());
            how.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.TopRight, new Vector2(-10f, -196f), new Vector2(400f, 130f));

            var settings = UIKit.Button("Settings", column, "SETTINGS", UITheme.PanelSoft, Color.white, 44f, () => Root.Pause.Open(false));
            settings.GetComponent<RectTransform>().Pin(UIKit.Top, UIKit.TopLeft, new Vector2(10f, -196f), new Vector2(400f, 130f));

            progressLabel = UIKit.Text("Progress", column, "", 30f, UITheme.Butter);
            progressLabel.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -356f), new Vector2(820f, 44f));

            var promise = UIKit.Text("Promise", column, "No subscriptions. No accounts. No ads unless you ask for one. Two extra shifts are optional one-time purchases.", 26f, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.Center, false);
            promise.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -410f), new Vector2(820f, 80f));
        }

        protected override void OnShow()
        {
            var data = SaveSystem.Data;
            int stars = 0;
            foreach (int s in data.bestStars) stars += s;
            int total = Root.Game.ShiftCount * 3;
            progressLabel.text = stars > 0 || data.lifetimeTips > 0
                ? $"Stars {stars}/{total}   -   Lifetime tips {data.lifetimeTips}"
                : "Your first shift is a gentle one.";
            if (playLabel != null) playLabel.text = stars > 0 || data.lifetimeTips > 0 ? "CHOOSE A SHIFT" : "START A SHIFT";
        }

        protected override void Update()
        {
            base.Update();
            if (logo == null || SaveSystem.ReduceMotion) return;
            float t = Time.unscaledTime;
            logo.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.9f) * 1.2f);
            float scale = 1f + Mathf.Sin(t * 1.7f) * 0.012f;
            logo.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
