using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OddOrder.UI
{
    /// <summary>One-page rules card. Every rule that affects tips or reputation is written here.</summary>
    public class HowToPlayScreen : UIScreen
    {
        private static readonly string[] Steps =
        {
            "<b>Tap an order bubble</b> above a guest to pick up their ticket.",
            "<b>Tap the kitchen stations</b> in the order shown on the ticket. Cookers take a moment.",
            "When the plate is ready, <b>tap the guest</b> to serve it.",
            "Serve before the <b>patience bar</b> runs out. Faster and mistake-free means bigger tips."
        };

        private static readonly string[] Rules =
        {
            "A wrong station or the wrong guest counts as one mistake. It trims the tip - it never throws the dish away.",
            "Two guests with the same dish? Either one will happily take the plate.",
            "Surprise events always show a banner saying what changed and for how long.",
            "Patience only runs while a guest is waiting at the counter - never in menus or while paused."
        };

        protected override void Build()
        {
            var scrim = UIKit.Image("Scrim", transform, null, UITheme.Scrim.WithAlpha(0.86f), true);
            scrim.rectTransform.Fill();

            var card = UIKit.Panel("Card", transform, UITheme.Paper, 1f, true);
            card.rectTransform.Pin(UIKit.Center, UIKit.Center, Vector2.zero, new Vector2(980f, 1680f));

            var title = UIKit.Text("Title", card.transform, "HOW TO PLAY", 76f, UITheme.Ink);
            title.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -34f), new Vector2(900f, 92f));

            float y = -150f;
            for (int i = 0; i < Steps.Length; i++)
            {
                var row = UIKit.Panel("Step " + (i + 1), card.transform, UITheme.PaperDim, 1.3f);
                row.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, y), new Vector2(900f, 150f));

                var dot = UIKit.Image("Number Back", row.transform, UISprites.Circle, i == 2 ? UITheme.Coral : UITheme.Teal);
                dot.rectTransform.Pin(UIKit.Left, UIKit.Left, new Vector2(22f, 0f), new Vector2(100f, 100f));
                var number = UIKit.Text("Number", dot.transform, (i + 1).ToString(), 60f, Color.white);
                number.rectTransform.Fill();

                var text = UIKit.Text("Text", row.transform, Steps[i], 34f, UITheme.Ink, TextAlignmentOptions.Left, false);
                text.rectTransform.Fill(146f, 10f, 24f, 10f);
                text.enableAutoSizing = true;
                text.fontSizeMin = 24f;
                text.fontSizeMax = 34f;
                y -= 166f;
            }

            var fair = UIKit.Text("Fair Title", card.transform, "THE HOUSE RULES", 40f, UITheme.CoralDeep);
            fair.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, y - 14f), new Vector2(900f, 54f));
            y -= 84f;

            for (int i = 0; i < Rules.Length; i++)
            {
                var bullet = UIKit.Image("Bullet " + i, card.transform, UISprites.Check, UITheme.Good);
                bullet.rectTransform.Pin(UIKit.Top, UIKit.TopLeft, new Vector2(-440f, y - 8f), new Vector2(50f, 50f));
                var text = UIKit.Text("Rule " + i, card.transform, Rules[i], 30f, UITheme.InkSoft, TextAlignmentOptions.TopLeft, false);
                text.rectTransform.Pin(UIKit.Top, UIKit.TopLeft, new Vector2(-374f, y), new Vector2(820f, 112f));
                text.enableAutoSizing = true;
                text.fontSizeMin = 22f;
                text.fontSizeMax = 30f;
                y -= 122f;
            }

            var ok = UIKit.Button("Got It", card.transform, "GOT IT", UITheme.Coral, Color.white, 58f, Close);
            ok.GetComponent<RectTransform>().Pin(UIKit.Bottom, UIKit.Bottom, new Vector2(0f, 40f), new Vector2(860f, 156f));
        }

        public void Open() => Show();

        public void Close()
        {
            if (!SaveSystem.Data.seenHowToPlay)
            {
                SaveSystem.Data.seenHowToPlay = true;
                SaveSystem.Save();
            }
            Hide();
        }
    }
}
