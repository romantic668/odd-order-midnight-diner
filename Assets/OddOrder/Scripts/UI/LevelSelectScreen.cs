using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OddOrder.UI
{
    /// <summary>
    /// Shift picker and shop in one. Shift 1 is free. The other shifts are one-time purchases: their cards say what
    /// is inside, show the price Google Play reports, and have a clear buy button. Nothing is unlocked by tapping;
    /// only the store's confirmation unlocks a shift.
    /// </summary>
    public class LevelSelectScreen : UIScreen
    {
        private const float CardHeight = 388f;
        private const float CardGap = 22f;
        private const float NoticeSeconds = 7f;

        private class Card
        {
            public int index;
            public Button button;
            public Image face;
            public Image stripe;
            public TextMeshProUGUI name;
            public TextMeshProUGUI tagline;
            public TextMeshProUGUI detail;
            public TextMeshProUGUI best;
            public TextMeshProUGUI action;
            public Image actionPill;
            public Image[] stars;
            public GameObject lockIcon;
            public Button buy;
            public Image buyFace;
            public TextMeshProUGUI buyLabel;
        }

        private readonly List<Card> cards = new List<Card>();
        private TextMeshProUGUI subtitle;
        private TextMeshProUGUI status;
        private Button restoreButton;
        private PurchaseService service;
        private string notice = string.Empty;
        private float noticeUntil;

        protected override void Build()
        {
            var scrim = UIKit.Image("Scrim", transform, null, UITheme.Scrim, true);
            scrim.rectTransform.Fill();

            var safe = UIKit.Rect("Safe Area", transform);
            safe.Fill();
            safe.gameObject.AddComponent<SafeArea>();

            var shifts = Root.Game.Database.shifts;
            int count = shifts.Length;
            float listHeight = count * CardHeight + (count - 1) * CardGap;

            var column = UIKit.Rect("Column", safe);
            column.Pin(UIKit.Center, UIKit.Center, new Vector2(0f, 20f), new Vector2(1000f, listHeight + 390f));

            var title = UIKit.Text("Title", column, "CHOOSE A SHIFT", 76f, UITheme.Butter);
            title.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, 0f), new Vector2(1000f, 96f));
            subtitle = UIKit.Text("Subtitle", column, "", 30f, Color.white, TextAlignmentOptions.Center, false);
            subtitle.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -98f), new Vector2(1000f, 46f));
            subtitle.enableAutoSizing = true;
            subtitle.fontSizeMin = 22f;
            subtitle.fontSizeMax = 30f;
            subtitle.textWrappingMode = TextWrappingModes.NoWrap;

            for (int i = 0; i < count; i++)
                cards.Add(BuildCard(column, i, shifts[i], -158f - i * (CardHeight + CardGap)));

            status = UIKit.Text("Store Status", column, "", 28f, Color.white, TextAlignmentOptions.Center, false);
            status.rectTransform.Pin(UIKit.Bottom, UIKit.Bottom, new Vector2(0f, 130f), new Vector2(1000f, 92f));
            status.enableAutoSizing = true;
            status.fontSizeMin = 20f;
            status.fontSizeMax = 28f;

            var back = UIKit.Button("Back", column, "BACK", UITheme.PanelSoft, Color.white, 44f, () => Root.ShowMainMenu(), Sfx.UiBack);
            back.GetComponent<RectTransform>().Pin(UIKit.BottomLeft, UIKit.BottomLeft, new Vector2(0f, 0f), new Vector2(380f, 124f));

            restoreButton = UIKit.Button("Restore Purchases", column, "RESTORE PURCHASES", UITheme.Teal, UITheme.Ink, 38f, OnRestore);
            restoreButton.GetComponent<RectTransform>().Pin(UIKit.BottomRight, UIKit.BottomRight, new Vector2(0f, 0f), new Vector2(590f, 124f));
        }

        private Card BuildCard(RectTransform parent, int index, ShiftDefinition shift, float y)
        {
            var card = new Card { index = index };
            Color accent = shift.accent;

            card.button = UIKit.Button("Shift " + (index + 1), parent, null, UITheme.Paper, UITheme.Ink, 40f, () => OnPicked(index));
            var rt = card.button.GetComponent<RectTransform>();
            rt.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, y), new Vector2(980f, CardHeight));
            var face = rt.Find("Face");
            card.face = face.GetComponent<Image>();

            card.stripe = UIKit.Panel("Stripe", face, accent);
            card.stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
            card.stripe.rectTransform.anchorMax = new Vector2(0f, 1f);
            card.stripe.rectTransform.pivot = new Vector2(0f, 0.5f);
            card.stripe.rectTransform.offsetMin = new Vector2(10f, 10f);
            card.stripe.rectTransform.offsetMax = new Vector2(134f, -10f);

            var number = UIKit.Text("Number", card.stripe.transform, (index + 1).ToString(), 96f, Color.white);
            number.rectTransform.Fill(0f, 40f, 0f, 0f);
            var numberCaption = UIKit.Text("Caption", card.stripe.transform, "SHIFT", 26f, Color.white);
            numberCaption.rectTransform.Pin(UIKit.Bottom, UIKit.Bottom, new Vector2(0f, 26f), new Vector2(124f, 34f));

            var lockImage = UIKit.Image("Lock", card.stripe.transform, UISprites.Lock, Color.white);
            lockImage.rectTransform.Pin(UIKit.Center, UIKit.Center, new Vector2(0f, 16f), new Vector2(84f, 84f));
            card.lockIcon = lockImage.gameObject;

            card.name = UIKit.Text("Name", face, shift.displayName, 50f, UITheme.Ink, TextAlignmentOptions.TopLeft);
            TopBand(card.name.rectTransform, 156f, 250f, 16f, 62f);
            card.name.enableAutoSizing = true;
            card.name.fontSizeMin = 32f;
            card.name.fontSizeMax = 50f;
            card.name.textWrappingMode = TextWrappingModes.NoWrap;

            card.tagline = UIKit.Text("Tagline", face, shift.tagline, 30f, accent.Darker(0.3f), TextAlignmentOptions.TopLeft);
            TopBand(card.tagline.rectTransform, 156f, 24f, 78f, 40f);
            card.tagline.textWrappingMode = TextWrappingModes.NoWrap;

            card.detail = UIKit.Text("Detail", face, "", 28f, UITheme.InkSoft, TextAlignmentOptions.TopLeft, false);
            TopBand(card.detail.rectTransform, 156f, 24f, 120f, 150f);
            card.detail.enableAutoSizing = true;
            card.detail.fontSizeMin = 20f;
            card.detail.fontSizeMax = 28f;

            card.best = UIKit.Text("Best", face, "", 28f, UITheme.Ink, TextAlignmentOptions.BottomLeft);
            card.best.rectTransform.anchorMin = new Vector2(0f, 0f);
            card.best.rectTransform.anchorMax = new Vector2(1f, 0f);
            card.best.rectTransform.pivot = new Vector2(0.5f, 0f);
            card.best.rectTransform.offsetMin = new Vector2(156f, 16f);
            card.best.rectTransform.offsetMax = new Vector2(-340f, 84f);
            card.best.enableAutoSizing = true;
            card.best.fontSizeMin = 20f;
            card.best.fontSizeMax = 28f;

            card.actionPill = UIKit.Panel("Action", face, UITheme.Coral, 1.5f);
            card.actionPill.rectTransform.Pin(UIKit.BottomRight, UIKit.BottomRight, new Vector2(-20f, 20f), new Vector2(260f, 84f));
            card.action = UIKit.Text("Label", card.actionPill.transform, "PLAY", 40f, Color.white);
            card.action.rectTransform.Fill();

            // The one and only way to start a purchase: a real button that says what it does and what it costs.
            card.buy = UIKit.Button("Buy", face, "BUY", UITheme.Coral, Color.white, 40f, () => OnBuy(index));
            card.buy.GetComponent<RectTransform>().Pin(UIKit.BottomRight, UIKit.BottomRight, new Vector2(-14f, 10f), new Vector2(320f, 104f));
            card.buyFace = card.buy.transform.Find("Face").GetComponent<Image>();
            card.buyLabel = card.buy.GetComponentInChildren<TextMeshProUGUI>();
            card.buyLabel.textWrappingMode = TextWrappingModes.NoWrap;

            card.stars = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                card.stars[s] = UIKit.Image("Star " + (s + 1), face, UISprites.Star, UITheme.PaperDim);
                card.stars[s].rectTransform.Pin(UIKit.TopRight, UIKit.TopRight, new Vector2(-22f - (2 - s) * 70f, -16f), new Vector2(66f, 66f));
            }
            return card;
        }

        private static void TopBand(RectTransform rt, float left, float right, float top, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(left, -top - height);
            rt.offsetMax = new Vector2(-right, -top);
        }

        protected override void OnShow()
        {
            Attach(PurchaseManager.Current);
            notice = string.Empty;

            // Quiet re-check: catches payments approved while the app was closed, and refunds.
            if (service != null)
            {
                if (service.State == StoreState.Unavailable && service.CanRetry) service.Retry();
                else service.Refresh();
            }
            Redraw();
        }

        protected override void OnHide() => Attach(null);

        private void OnDestroy() => Attach(null);

        private void Attach(PurchaseService next)
        {
            if (service == next) return;
            if (service != null)
            {
                service.Changed -= Redraw;
                service.NoticePosted -= OnNotice;
            }
            service = next;
            if (service != null)
            {
                service.Changed += Redraw;
                service.NoticePosted += OnNotice;
            }
        }

        private void OnNotice(string message)
        {
            notice = message;
            noticeUntil = Time.unscaledTime + NoticeSeconds;
            Redraw();
        }

        protected override void Update()
        {
            base.Update();
            if (IsShown && notice.Length > 0 && Time.unscaledTime > noticeUntil)
            {
                notice = string.Empty;
                Redraw();
            }
        }

        private void Redraw()
        {
            if (cards.Count == 0 || Root == null || Root.Game == null) return;

            var game = Root.Game;
            var shifts = game.Database.shifts;
            bool anyPaid = shifts.Any(s => s != null && s.IsPaid);
            subtitle.text = anyPaid
                ? "Shift 1 is free. The other shifts are one-time purchases: buy once, play forever."
                : "Pick a shift to start.";

            foreach (var card in cards)
            {
                var shift = shifts[card.index];
                bool open = game.IsShiftAvailable(card.index);
                int stars = SaveSystem.BestStars(card.index);
                int best = SaveSystem.BestScore(card.index);

                // A shift for sale is not "disabled": keep it bright. The lock icon and the buy button say it is not owned yet.
                card.button.interactable = true;
                card.face.color = Color.white;
                card.stripe.color = shift.accent;
                card.lockIcon.SetActive(!open);
                card.stripe.transform.Find("Number").gameObject.SetActive(open);
                card.stripe.transform.Find("Caption").gameObject.SetActive(open);

                string events = shift.maxEvents <= 0 ? "no surprise events"
                    : shift.maxEvents == 1 ? "1 surprise event" : $"up to {shift.maxEvents} surprise events";
                string dishes = string.Join(", ", shift.dishes.Where(d => d != null).Select(d => d.displayName));
                card.detail.text = $"{shift.description}\n<b>{shift.customerCount} guests</b>, {shift.dishes.Count} dishes, {events}.";
                if (!open && dishes.Length > 0) card.detail.text += $"\n<b>Menu:</b> {dishes}.";

                card.actionPill.gameObject.SetActive(open);
                card.buy.gameObject.SetActive(!open);

                if (open)
                {
                    card.best.text = best > 0 ? $"Best score {best}" : "Not played yet";
                    card.action.text = best > 0 ? "REPLAY" : "PLAY";
                    card.actionPill.color = UITheme.Coral;
                }
                else
                {
                    DrawOffer(card, shift);
                }

                for (int s = 0; s < 3; s++)
                    card.stars[s].color = s < stars ? UITheme.Amber : UITheme.PaperDim.Darker(0.12f);
            }

            restoreButton.interactable = service != null && service.State == StoreState.Ready && !service.IsRestoring;
            status.text = StatusText();
        }

        private void DrawOffer(Card card, ShiftDefinition shift)
        {
            var offer = service != null ? service.GetOfferState(shift.productId) : OfferState.Unavailable;
            var info = service != null ? service.GetProduct(shift.productId) : null;

            const string oneTime = "One-time purchase. Unlocks this shift forever.";
            string label;
            Color fill;

            switch (offer)
            {
                case OfferState.Buyable:
                    // The price text comes straight from Google Play, already in the player's currency.
                    label = info != null && !string.IsNullOrEmpty(info.localizedPrice) ? $"BUY  {info.localizedPrice}" : "BUY";
                    fill = UITheme.Coral;
                    card.best.text = oneTime;
                    break;
                case OfferState.Busy:
                    label = "WORKING...";
                    fill = UITheme.InkSoft;
                    card.best.text = $"Waiting for {StoreLabel.Name}. Nothing is unlocked until it confirms.";
                    break;
                case OfferState.Pending:
                    label = "PENDING";
                    fill = UITheme.Warn;
                    card.best.text = $"Payment pending. It unlocks by itself once {StoreLabel.Name} confirms.";
                    break;
                case OfferState.Loading:
                    label = "LOADING PRICE...";
                    fill = UITheme.InkSoft;
                    card.best.text = oneTime;
                    break;
                default:
                    label = "NOT AVAILABLE YET";
                    fill = UITheme.InkSoft;
                    card.best.text = "Purchases are not available yet. " + oneTime;
                    break;
            }

            card.buyLabel.text = label;
            card.buyFace.color = fill;
            // Always tappable: when a purchase cannot start, tapping explains why instead of doing nothing.
            card.buy.interactable = true;
            // Keep the lip in step with the face colour.
            var lip = card.buy.transform.Find("Lip");
            if (lip != null) lip.GetComponent<Image>().color = fill.Darker(0.35f);
        }

        private string StatusText()
        {
            if (notice.Length > 0) return notice;
            if (service == null) return $"<b>{PurchaseService.UnavailableHeadline}.</b>";

            string mock = service.IsMock ? "<color=#FFB400>DEVELOPMENT MOCK STORE - nothing here is real money.</color>\n" : string.Empty;
            switch (service.State)
            {
                case StoreState.Ready:
                    return mock + $"Payments go through {StoreLabel.Name}. No subscriptions, nothing is charged until you confirm.";
                case StoreState.Unavailable:
                    string retry = service.CanRetry ? " Reopen this screen to try again." : string.Empty;
                    return $"<b>{PurchaseService.UnavailableHeadline}.</b> {service.Detail}{retry}\nShift 1 is still free to play.";
                default:
                    return mock + service.Headline;
            }
        }

        private void OnPicked(int index)
        {
            if (!Root.Game.IsShiftAvailable(index))
            {
                // Tapping the card body never buys anything; point at the real button instead.
                var shift = Root.Game.Database.shifts[index];
                if (shift != null && shift.IsPaid)
                    OnNotice($"{shift.displayName} is a one-time purchase. Use the buy button on its card.");
                return;
            }
            Root.Game.StartShift(index);
        }

        private void OnBuy(int index)
        {
            var shift = Root.Game.Database.shifts[index];
            if (shift == null || !shift.IsPaid) return;
            if (service == null) { OnNotice(PurchaseService.UnavailableHeadline + "."); return; }
            service.Buy(shift.productId);
        }

        private void OnRestore()
        {
            if (service == null) { OnNotice(PurchaseService.UnavailableHeadline + "."); return; }
            service.Restore();
        }
    }
}
