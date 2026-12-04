using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OddOrder.UI
{
    /// <summary>
    /// The in-shift interface: score bar, event banner, order bubbles over customers, name
    /// tags on stations, speech lines, floating tips and the recipe ticket at the bottom.
    /// It only reads game state and forwards taps; it owns no rules.
    /// </summary>
    public class HudScreen : UIScreen
    {
        private const float TicketHeight = 368f;
        private const float TicketMargin = 14f;
        private const float TopBarHeight = 128f;

        // ----- top bar
        private TextMeshProUGUI guestsLabel;
        private TextMeshProUGUI tipsLabel;
        private TextMeshProUGUI reputationLabel;
        private Image reputationFill;
        private RectTransform reputationTrack;
        private readonly Image[] reputationStars = new Image[3];
        private RectTransform tipsChip;
        private float tipsPunch;

        // ----- event banner
        private RectTransform banner;
        private CanvasGroup bannerGroup;
        private Image bannerBadge;
        private Image bannerFill;
        private TextMeshProUGUI bannerBadgeLabel;
        private TextMeshProUGUI bannerTime;
        private TextMeshProUGUI bannerTitle;
        private TextMeshProUGUI bannerBody;
        private float bannerVisible;

        // ----- intro card
        private CanvasGroup introGroup;
        private TextMeshProUGUI introTitle;
        private TextMeshProUGUI introBody;
        private float introTimer;

        // ----- ticket
        private RectTransform ticket;
        private Image ticketFrame;
        private GameObject ticketContent;
        private GameObject ticketEmpty;
        private Image dishIcon;
        private TextMeshProUGUI dishName;
        private TextMeshProUGUI dishFor;
        private TextMeshProUGUI dishTrait;
        private Image mistakeChip;
        private TextMeshProUGUI mistakeLabel;
        private Image messagePill;
        private TextMeshProUGUI messageLabel;
        private RectTransform stepsRow;
        private readonly List<StepChip> chips = new List<StepChip>();
        private float ticketShake;
        private float messageAge;
        private FeedbackTone messageTone;

        // ----- world-tracked widgets
        private RectTransform trackLayer;
        private RectTransform floatLayer;
        private readonly Dictionary<Order, OrderBubble> bubbles = new Dictionary<Order, OrderBubble>();
        private readonly List<Order> bubbleRemovals = new List<Order>();
        private readonly List<StationTag> tags = new List<StationTag>();
        private readonly List<Speech> speeches = new List<Speech>();
        private readonly List<FloatText> floats = new List<FloatText>();

        private Image flash;
        private float flashAlpha;
        private RectTransform safe;

        private GameManager game;

        /// <summary>Canvas units at the bottom of the screen covered by the ticket panel (plus safe area).</summary>
        public float BottomReserve
        {
            get
            {
                float canvasHeight = Root != null && Root.CanvasRect != null ? Root.CanvasRect.rect.height : 1920f;
                float inset = Screen.height > 0 ? Screen.safeArea.yMin / Screen.height * canvasHeight : 0f;
                return TicketHeight + TicketMargin + inset + 14f;
            }
        }

        // =============================================================== construction

        protected override void Build()
        {
            game = Root.Game;

            trackLayer = UIKit.Rect("World Tags", transform);
            trackLayer.Fill();

            safe = UIKit.Rect("Safe Area", transform);
            safe.Fill();
            safe.gameObject.AddComponent<SafeArea>();

            BuildTicket();
            BuildTopBar();
            BuildBanner();
            BuildIntro();

            floatLayer = UIKit.Rect("Floating Text", transform);
            floatLayer.Fill();

            flash = UIKit.Image("Flash", transform, null, new Color(1f, 1f, 1f, 0f));
            flash.rectTransform.Fill();

            BuildStationTags();

            game.ShiftStarted += OnShiftStarted;
            game.Orders.OrderAdded += OnOrderAdded;
            game.Orders.OrderClosed += OnOrderClosed;
            game.Orders.OrderChanged += _ => RefreshTicket();
            game.Orders.ActiveChanged += _ => RefreshTicket();
            game.Kitchen.Feedback += ShowMessage;
            game.Kitchen.Served += OnServed;
            game.Kitchen.MistakeMade += _ => OnMistake();
            game.Customers.CustomerSpoke += OnSpoke;
            game.Customers.CustomerRemoved += OnCustomerRemoved;
            game.Customers.ProgressChanged += RefreshStats;
            game.Events.EventStarted += OnEventStarted;
            game.Events.EventEnded += _ => RefreshTicket();
            game.Score.Changed += RefreshStats;
        }

        private void BuildTopBar()
        {
            var bar = UIKit.Panel("Top Bar", safe, UITheme.Panel.WithAlpha(0.94f));
            bar.raycastTarget = true;
            bar.rectTransform.Strip(1f, 12f, TopBarHeight, 14f, 14f);

            var pause = UIKit.Button("Pause", bar.transform, null, UITheme.Coral, Color.white, 40f, () => game.Pause());
            pause.GetComponent<RectTransform>().Pin(UIKit.Left, UIKit.Left, new Vector2(12f, 0f), new Vector2(112f, 108f));
            var pauseIcon = UIKit.Image("Icon", pause.transform.Find("Face"), UISprites.Pause, Color.white);
            pauseIcon.rectTransform.Pin(UIKit.Center, UIKit.Center, Vector2.zero, new Vector2(64f, 64f));

            // Guests served.
            var guests = StatChip(bar.transform, "Guests", UISprites.Person, UITheme.Teal, 140f, 200f, out guestsLabel);
            guestsLabel.text = "0/0";

            // Tips.
            tipsChip = StatChip(bar.transform, "Tips", UISprites.Coin, UITheme.Amber, 350f, 190f, out tipsLabel);
            tipsLabel.text = "0";

            // Reputation meter with the three star goals marked on it.
            var rep = UIKit.Rect("Reputation", bar.transform);
            rep.anchorMin = new Vector2(0f, 0f);
            rep.anchorMax = new Vector2(1f, 1f);
            rep.offsetMin = new Vector2(552f, 10f);
            rep.offsetMax = new Vector2(-16f, -10f);

            var caption = UIKit.Text("Caption", rep, "REPUTATION", 24f, UITheme.Butter, TextAlignmentOptions.Left);
            caption.rectTransform.Pin(UIKit.TopLeft, UIKit.TopLeft, new Vector2(0f, -2f), new Vector2(240f, 32f));
            reputationLabel = UIKit.Text("Value", rep, "50", 40f, Color.white, TextAlignmentOptions.Right);
            reputationLabel.rectTransform.Pin(UIKit.TopRight, UIKit.TopRight, new Vector2(0f, 4f), new Vector2(120f, 46f));

            var track = UIKit.Bar("Track", rep, new Color(0f, 0f, 0f, 0.45f), UITheme.Teal, out reputationFill);
            reputationTrack = track.rectTransform;
            reputationTrack.anchorMin = new Vector2(0f, 0f);
            reputationTrack.anchorMax = new Vector2(1f, 0f);
            reputationTrack.pivot = new Vector2(0.5f, 0f);
            reputationTrack.offsetMin = new Vector2(0f, 8f);
            reputationTrack.offsetMax = new Vector2(0f, 38f);

            for (int i = 0; i < 3; i++)
            {
                reputationStars[i] = UIKit.Image("Goal Star " + (i + 1), reputationTrack, UISprites.Star, UITheme.PanelSoft);
                reputationStars[i].rectTransform.Pin(new Vector2(0.5f, 0.5f), UIKit.Center, Vector2.zero, new Vector2(40f, 40f));
            }
        }

        private RectTransform StatChip(Transform parent, string name, Sprite icon, Color iconColor, float x, float width, out TextMeshProUGUI value)
        {
            var chip = UIKit.Rect(name, parent);
            chip.Pin(UIKit.Left, UIKit.Left, new Vector2(x, 0f), new Vector2(width, 100f));

            var image = UIKit.Image("Icon", chip, icon, iconColor);
            image.rectTransform.Pin(UIKit.Left, UIKit.Left, new Vector2(0f, 6f), new Vector2(60f, 60f));

            value = UIKit.Text("Value", chip, "0", 46f, Color.white, TextAlignmentOptions.Left);
            value.rectTransform.anchorMin = new Vector2(0f, 0f);
            value.rectTransform.anchorMax = new Vector2(1f, 1f);
            value.rectTransform.offsetMin = new Vector2(70f, 22f);
            value.rectTransform.offsetMax = new Vector2(0f, 0f);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            value.overflowMode = TextOverflowModes.Overflow;

            var caption = UIKit.Text("Caption", chip, name.ToUpperInvariant(), 22f, UITheme.Butter, TextAlignmentOptions.Left);
            caption.rectTransform.Pin(UIKit.BottomLeft, UIKit.BottomLeft, new Vector2(70f, 0f), new Vector2(width - 70f, 28f));
            return chip;
        }

        private void BuildBanner()
        {
            banner = UIKit.Rect("Event Banner", safe);
            banner.Strip(1f, TopBarHeight + 22f, 164f, 14f, 14f);
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;
            bannerGroup.blocksRaycasts = false;

            var body = UIKit.Panel("Body", banner, UITheme.Paper);
            body.rectTransform.Fill();

            bannerBadge = UIKit.Panel("Badge", banner, UITheme.Coral);
            bannerBadge.rectTransform.anchorMin = new Vector2(0f, 0f);
            bannerBadge.rectTransform.anchorMax = new Vector2(0f, 1f);
            bannerBadge.rectTransform.pivot = new Vector2(0f, 0.5f);
            bannerBadge.rectTransform.offsetMin = new Vector2(8f, 8f);
            bannerBadge.rectTransform.offsetMax = new Vector2(176f, -8f);

            bannerBadgeLabel = UIKit.Text("Badge Label", bannerBadge.transform, "EVENT", 26f, Color.white);
            bannerBadgeLabel.rectTransform.Fill(6f, 76f, 6f, 8f);
            bannerBadgeLabel.enableAutoSizing = true;
            bannerBadgeLabel.fontSizeMin = 16f;
            bannerBadgeLabel.fontSizeMax = 28f;

            bannerTime = UIKit.Text("Countdown", bannerBadge.transform, "12s", 56f, Color.white);
            bannerTime.rectTransform.Fill(4f, 6f, 4f, 62f);

            bannerTitle = UIKit.Text("Title", banner, "Title", 36f, UITheme.Ink, TextAlignmentOptions.TopLeft);
            bannerTitle.rectTransform.Fill(192f, 104f, 16f, 10f);
            bannerTitle.textWrappingMode = TextWrappingModes.NoWrap;

            bannerBody = UIKit.Text("Body Text", banner, "", 28f, UITheme.InkSoft, TextAlignmentOptions.TopLeft, false);
            bannerBody.rectTransform.Fill(192f, 24f, 16f, 56f);
            bannerBody.enableAutoSizing = true;
            bannerBody.fontSizeMin = 20f;
            bannerBody.fontSizeMax = 28f;

            var track = UIKit.Bar("Time Left", banner, new Color(0f, 0f, 0f, 0.14f), UITheme.Coral, out bannerFill);
            track.rectTransform.anchorMin = new Vector2(0f, 0f);
            track.rectTransform.anchorMax = new Vector2(1f, 0f);
            track.rectTransform.pivot = new Vector2(0.5f, 0f);
            track.rectTransform.offsetMin = new Vector2(192f, 8f);
            track.rectTransform.offsetMax = new Vector2(-16f, 22f);
        }

        private void BuildIntro()
        {
            var card = UIKit.Panel("Shift Intro", safe, UITheme.Panel.WithAlpha(0.95f));
            card.rectTransform.Pin(new Vector2(0.5f, 0.62f), UIKit.Center, Vector2.zero, new Vector2(900f, 250f));
            introGroup = card.gameObject.AddComponent<CanvasGroup>();
            introGroup.alpha = 0f;
            introGroup.blocksRaycasts = false;

            introTitle = UIKit.Text("Title", card.transform, "", 54f, UITheme.Butter);
            introTitle.rectTransform.Fill(24f, 130f, 24f, 18f);
            introTitle.enableAutoSizing = true;
            introTitle.fontSizeMin = 34f;
            introTitle.fontSizeMax = 54f;
            introBody = UIKit.Text("Body", card.transform, "", 34f, Color.white, TextAlignmentOptions.Center, false);
            introBody.rectTransform.Fill(28f, 18f, 28f, 122f);
            introBody.enableAutoSizing = true;
            introBody.fontSizeMin = 24f;
            introBody.fontSizeMax = 34f;
        }

        private void BuildTicket()
        {
            ticket = UIKit.Rect("Order Ticket", safe);
            ticket.Strip(0f, TicketMargin, TicketHeight, TicketMargin, TicketMargin);

            var shadow = UIKit.Panel("Shadow", ticket, new Color(0f, 0f, 0f, 0.35f));
            shadow.rectTransform.Fill(-4f, -8f, -4f, 4f);
            var paper = UIKit.Panel("Paper", ticket, UITheme.Paper);
            paper.raycastTarget = true;
            paper.rectTransform.Fill();
            ticketFrame = UIKit.Image("Frame", ticket, UISprites.RoundedOutline, UITheme.Teal);
            ticketFrame.rectTransform.Fill();
            ticketFrame.enabled = false;

            // ---- empty state
            ticketEmpty = UIKit.Rect("Empty", ticket).gameObject;
            ((RectTransform)ticketEmpty.transform).Fill(24f, 84f, 24f, 20f);
            var emptyTitle = UIKit.Text("Title", ticketEmpty.transform, "Tap an order bubble to start cooking", 44f, UITheme.Ink);
            ((RectTransform)emptyTitle.transform).Fill(0f, 96f, 0f, 0f);
            emptyTitle.enableAutoSizing = true;
            emptyTitle.fontSizeMin = 30f;
            emptyTitle.fontSizeMax = 44f;
            var emptyBody = UIKit.Text("Body", ticketEmpty.transform, "The recipe appears here. Tap the stations in the order shown, then tap the customer to serve.", 30f, UITheme.InkSoft, TextAlignmentOptions.Center, false);
            ((RectTransform)emptyBody.transform).Fill(20f, 0f, 20f, 150f);

            // ---- active order
            ticketContent = UIKit.Rect("Content", ticket).gameObject;
            var content = (RectTransform)ticketContent.transform;
            content.Fill(20f, 84f, 20f, 14f);

            var iconBack = UIKit.Image("Dish Back", content, UISprites.Circle, UITheme.PaperDim);
            iconBack.rectTransform.Pin(UIKit.TopLeft, UIKit.TopLeft, new Vector2(0f, 0f), new Vector2(118f, 118f));
            dishIcon = UIKit.Image("Dish Icon", iconBack.transform, null, Color.white);
            dishIcon.rectTransform.Fill(6f, 6f, 6f, 6f);
            dishIcon.preserveAspect = true;

            dishName = UIKit.Text("Dish Name", content, "", 46f, UITheme.Ink, TextAlignmentOptions.TopLeft);
            dishName.rectTransform.anchorMin = new Vector2(0f, 1f);
            dishName.rectTransform.anchorMax = new Vector2(1f, 1f);
            dishName.rectTransform.pivot = new Vector2(0f, 1f);
            dishName.rectTransform.offsetMin = new Vector2(132f, -54f);
            dishName.rectTransform.offsetMax = new Vector2(-236f, 2f);
            dishName.enableAutoSizing = true;
            dishName.fontSizeMin = 30f;
            dishName.fontSizeMax = 46f;
            dishName.textWrappingMode = TextWrappingModes.NoWrap;

            dishFor = UIKit.Text("For", content, "", 28f, UITheme.InkSoft, TextAlignmentOptions.TopLeft, false);
            dishFor.rectTransform.anchorMin = new Vector2(0f, 1f);
            dishFor.rectTransform.anchorMax = new Vector2(1f, 1f);
            dishFor.rectTransform.pivot = new Vector2(0f, 1f);
            dishFor.rectTransform.offsetMin = new Vector2(132f, -88f);
            dishFor.rectTransform.offsetMax = new Vector2(-236f, -54f);
            dishFor.textWrappingMode = TextWrappingModes.NoWrap;

            dishTrait = UIKit.Text("Trait", content, "", 24f, UITheme.CoralDeep, TextAlignmentOptions.TopLeft);
            dishTrait.rectTransform.anchorMin = new Vector2(0f, 1f);
            dishTrait.rectTransform.anchorMax = new Vector2(1f, 1f);
            dishTrait.rectTransform.pivot = new Vector2(0f, 1f);
            dishTrait.rectTransform.offsetMin = new Vector2(132f, -120f);
            dishTrait.rectTransform.offsetMax = new Vector2(0f, -90f);
            dishTrait.enableAutoSizing = true;
            dishTrait.fontSizeMin = 18f;
            dishTrait.fontSizeMax = 24f;
            dishTrait.textWrappingMode = TextWrappingModes.NoWrap;

            mistakeChip = UIKit.Panel("Accuracy", content, UITheme.Good, 2f);
            mistakeChip.rectTransform.Pin(UIKit.TopRight, UIKit.TopRight, new Vector2(0f, -2f), new Vector2(224f, 52f));
            mistakeLabel = UIKit.Text("Label", mistakeChip.transform, "No mistakes", 26f, Color.white);
            mistakeLabel.rectTransform.Fill(8f, 2f, 8f, 2f);

            stepsRow = UIKit.Rect("Steps", content);
            stepsRow.anchorMin = new Vector2(0f, 0f);
            stepsRow.anchorMax = new Vector2(1f, 0f);
            stepsRow.pivot = new Vector2(0.5f, 0f);
            stepsRow.offsetMin = new Vector2(0f, 0f);
            stepsRow.offsetMax = new Vector2(0f, 142f);

            // ---- message line (always visible)
            messagePill = UIKit.Panel("Message", ticket, UITheme.PaperDim, 1.6f);
            messagePill.rectTransform.anchorMin = new Vector2(0f, 0f);
            messagePill.rectTransform.anchorMax = new Vector2(1f, 0f);
            messagePill.rectTransform.pivot = new Vector2(0.5f, 0f);
            messagePill.rectTransform.offsetMin = new Vector2(14f, 12f);
            messagePill.rectTransform.offsetMax = new Vector2(-14f, 78f);
            messageLabel = UIKit.Text("Text", messagePill.transform, "", 30f, UITheme.Ink, TextAlignmentOptions.Center);
            messageLabel.rectTransform.Fill(18f, 2f, 18f, 2f);
            messageLabel.enableAutoSizing = true;
            messageLabel.fontSizeMin = 20f;
            messageLabel.fontSizeMax = 30f;
        }

        private void BuildStationTags()
        {
            var layout = game.Layout;
            if (layout == null) return;
            foreach (var station in layout.stations)
            {
                if (station == null || station.definition == null) continue;
                tags.Add(new StationTag(this, station));
            }
        }

        // ================================================================= game events

        private void OnShiftStarted(ShiftDefinition shift)
        {
            ClearTracked();
            RefreshStats();
            RefreshTicket();
            bannerVisible = 0f;
            bannerGroup.alpha = 0f;
            messageTone = FeedbackTone.Info;
            SetMessage("Guests are on their way...", FeedbackTone.Info);

            introTitle.text = shift.displayName;
            introBody.text = $"Serve {shift.customerCount} guests. Finish with reputation {shift.oneStarReputation}+ to earn a star.\n"
                             + (shift.maxEvents > 0 ? $"Up to {shift.maxEvents} surprise event{(shift.maxEvents == 1 ? "" : "s")} - each one is explained." : "No surprise events this shift.")
                             + (game.HeadStart > 0 ? $"\nAd reward: you start with +{game.HeadStart} reputation." : string.Empty);
            introTimer = 4.2f;
            PlaceGoalStars(shift);
        }

        private void PlaceGoalStars(ShiftDefinition shift)
        {
            int[] goals = { shift.oneStarReputation, shift.twoStarReputation, shift.threeStarReputation };
            for (int i = 0; i < 3; i++)
            {
                var rt = reputationStars[i].rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(Mathf.Clamp01(goals[i] / 100f), 0.5f);
                rt.anchoredPosition = Vector2.zero;
            }
        }

        private void OnOrderAdded(Order order)
        {
            if (bubbles.ContainsKey(order)) return;
            bubbles[order] = new OrderBubble(this, order);
        }

        private void OnOrderClosed(Order order)
        {
            if (bubbles.TryGetValue(order, out var bubble))
            {
                bubble.Destroy();
                bubbles.Remove(order);
            }
            RefreshTicket();
        }

        private void OnServed(Order order, ServeOutcome outcome, Customer customer)
        {
            Vector3 at = customer != null ? customer.BubbleAnchor.position : Vector3.zero;
            Color color = outcome.grade == ServeGrade.Perfect ? UITheme.Butter : outcome.grade == ServeGrade.Good ? Color.white : UITheme.PaperDim;
            string headline = outcome.grade == ServeGrade.Perfect ? "PERFECT!" : outcome.grade == ServeGrade.Good ? "Nice!" : outcome.late ? "Late" : "Served";
            floats.Add(new FloatText(this, at, $"{headline}  +{outcome.tip}", color, 56f));
            tipsPunch = 1f;

            // A single soft camera flash for photo plates - skipped entirely when flashing is reduced.
            if (outcome.garnishBonusApplied)
            {
                AudioManager.PlaySfx(Sfx.Shutter);
                if (!SaveSystem.ReduceMotion) flashAlpha = 0.5f;
            }
        }

        private void OnMistake()
        {
            if (!SaveSystem.ReduceMotion) ticketShake = 1f;
            if (game.CameraRig != null) game.CameraRig.Shake(0.05f);
        }

        private void OnSpoke(Customer customer, string line)
        {
            for (int i = speeches.Count - 1; i >= 0; i--)
            {
                if (speeches[i].customer != customer) continue;
                speeches[i].Destroy();
                speeches.RemoveAt(i);
            }
            speeches.Add(new Speech(this, customer, line));
        }

        private void OnCustomerRemoved(Customer customer)
        {
            for (int i = speeches.Count - 1; i >= 0; i--)
            {
                if (speeches[i].customer != customer) continue;
                speeches[i].Destroy();
                speeches.RemoveAt(i);
            }
        }

        private void OnEventStarted(EventRuntime run)
        {
            var def = run.definition;
            bannerBadge.color = def.accent;
            bannerFill.color = def.accent;
            bannerBadgeLabel.text = string.IsNullOrEmpty(def.badge) ? "EVENT" : def.badge;
            bannerTitle.text = def.title;
            bannerBody.text = run.description;
            RefreshTicket();
        }

        private void ClearTracked()
        {
            foreach (var pair in bubbles) pair.Value.Destroy();
            bubbles.Clear();
            foreach (var s in speeches) s.Destroy();
            speeches.Clear();
            foreach (var f in floats) f.Destroy();
            floats.Clear();
            flashAlpha = 0f;
            ticketShake = 0f;
        }

        protected override void OnShow()
        {
            RefreshStats();
            RefreshTicket();
        }

        protected override void OnHide()
        {
            introTimer = 0f;
        }

        // ==================================================================== refresh

        private void RefreshStats()
        {
            if (game == null || guestsLabel == null) return;
            var spawner = game.Customers;
            guestsLabel.text = $"{spawner.Resolved}/{spawner.Total}";

            string tips = game.Score.Tips.ToString();
            if (tipsLabel.text != tips)
            {
                tipsLabel.text = tips;
                tipsPunch = 1f;
            }

            int reputation = game.Score.Reputation;
            reputationLabel.text = reputation.ToString();
            UIKit.SetBar(reputationFill, reputation / 100f);

            var shift = game.CurrentShift;
            if (shift != null)
            {
                int stars = shift.StarsFor(reputation);
                reputationFill.color = stars >= 3 ? UITheme.Butter : stars >= 1 ? UITheme.Teal : UITheme.Coral;
                int[] goals = { shift.oneStarReputation, shift.twoStarReputation, shift.threeStarReputation };
                for (int i = 0; i < 3; i++)
                    reputationStars[i].color = reputation >= goals[i] ? UITheme.Amber : UITheme.PanelSoft.Lighter(0.25f);
            }
        }

        private void RefreshTicket()
        {
            if (game == null || ticketContent == null) return;
            var order = game.Orders.Active;
            bool has = order != null && order.IsOpen;
            ticketContent.SetActive(has);
            ticketEmpty.SetActive(!has);
            ticketFrame.enabled = has;
            if (!has) return;

            var customer = order.Customer != null ? order.Customer.Definition : null;
            dishIcon.sprite = order.Dish.icon;
            dishIcon.enabled = order.Dish.icon != null;
            dishName.text = order.Dish.displayName;
            dishFor.text = customer != null ? $"for <b>{customer.displayName}</b> - {customer.title}" : string.Empty;

            string trait = customer != null ? customer.traitNote : string.Empty;
            if (game.Score.CriticBonus > 0f) trait = "Critic watching: zero mistakes earns a bonus tip." + (string.IsNullOrEmpty(trait) ? "" : "  " + trait);
            dishTrait.text = trait;

            bool clean = order.Mistakes == 0;
            mistakeChip.color = clean ? UITheme.Good : UITheme.Bad;
            mistakeLabel.text = clean ? "No mistakes" : order.Mistakes == 1 ? "1 mistake" : order.Mistakes + " mistakes";
            ticketFrame.color = order.PrepComplete ? UITheme.Coral : UITheme.Teal;

            RebuildChips(order);
        }

        private void RebuildChips(Order order)
        {
            foreach (var chip in chips) chip.Destroy();
            chips.Clear();

            bool garnish = game.Kitchen.GarnishOffered(order);
            int count = order.StepCount + (garnish ? 1 : 0);
            const float chipWidth = 158f;
            const float arrow = 34f;
            float total = count * chipWidth + (count - 1) * arrow;
            float x = -total * 0.5f + chipWidth * 0.5f;

            for (int i = 0; i < count; i++)
            {
                bool isGarnish = i >= order.StepCount;
                StationDefinition station = isGarnish ? FindGarnish() : order.Dish.steps[i];
                StepState state;
                if (isGarnish) state = order.Garnished ? StepState.Done : order.PrepComplete ? StepState.Optional : StepState.Later;
                else state = i < order.StepIndex ? StepState.Done : i == order.StepIndex ? StepState.Next : StepState.Later;

                bool working = !isGarnish && i == order.StepIndex && game.Kitchen.WorkOrder == order;
                chips.Add(new StepChip(stepsRow, station, state, isGarnish, x, i < count - 1, chipWidth, arrow, working));
                x += chipWidth + arrow;
            }
        }

        private StationDefinition FindGarnish()
        {
            foreach (var station in game.Database.stations)
                if (station != null && station.kind == StationKind.Garnish) return station;
            return null;
        }

        private void ShowMessage(string message, FeedbackTone tone) => SetMessage(message, tone);

        private void SetMessage(string message, FeedbackTone tone)
        {
            messageLabel.text = message;
            messageTone = tone;
            messageAge = 0f;
            ApplyMessageColors(1f);
        }

        private void ApplyMessageColors(float strength)
        {
            Color toneColor = messageTone == FeedbackTone.Good ? UITheme.Good : messageTone == FeedbackTone.Bad ? UITheme.Bad : UITheme.PaperDim;
            messagePill.color = Color.Lerp(UITheme.PaperDim, toneColor, strength);
            messageLabel.color = messageTone == FeedbackTone.Info ? UITheme.Ink : Color.Lerp(UITheme.Ink, Color.white, strength);
        }

        // ===================================================================== update

        protected override void Update()
        {
            base.Update();
            if (game == null) return;
            float dt = Time.unscaledDeltaTime;
            bool calm = SaveSystem.ReduceMotion;

            // Order bubbles follow their customers.
            bubbleRemovals.Clear();
            foreach (var pair in bubbles)
            {
                if (!pair.Key.IsOpen) bubbleRemovals.Add(pair.Key);
                else pair.Value.Update(dt, calm);
            }
            foreach (var order in bubbleRemovals)
            {
                bubbles[order].Destroy();
                bubbles.Remove(order);
            }

            foreach (var tag in tags) tag.Update(calm);

            for (int i = speeches.Count - 1; i >= 0; i--)
            {
                if (speeches[i].Update(dt)) continue;
                speeches[i].Destroy();
                speeches.RemoveAt(i);
            }

            for (int i = floats.Count - 1; i >= 0; i--)
            {
                if (floats[i].Update(dt, calm)) continue;
                floats[i].Destroy();
                floats.RemoveAt(i);
            }

            UpdateBanner(dt, calm);
            UpdateIntro(dt);
            UpdateTicket(dt, calm);

            if (flashAlpha > 0f || flash.color.a > 0f)
            {
                flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, dt * 1.6f);
                flash.color = new Color(1f, 1f, 1f, flashAlpha);
            }

            if (tipsPunch > 0f)
            {
                tipsPunch = Mathf.MoveTowards(tipsPunch, 0f, dt * 3.5f);
                float scale = calm ? 1f : 1f + Mathf.Sin(tipsPunch * Mathf.PI) * 0.18f;
                tipsChip.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void UpdateBanner(float dt, bool calm)
        {
            var run = game.Events.Current;
            bool show = run != null && game.State != GameState.Menu;
            bannerVisible = Mathf.MoveTowards(bannerVisible, show ? 1f : 0f, dt * (calm ? 100f : 5f));
            bannerGroup.alpha = bannerVisible;
            if (!calm) banner.anchoredPosition = new Vector2(banner.anchoredPosition.x, -(TopBarHeight + 22f) + (1f - Fx.EaseOutCubic(bannerVisible)) * 60f);

            if (run == null) return;
            bannerTime.text = Mathf.CeilToInt(Mathf.Max(0f, run.remaining)) + "s";
            UIKit.SetBar(bannerFill, run.duration > 0f ? run.remaining / run.duration : 0f);
        }

        private void UpdateIntro(float dt)
        {
            if (introTimer > 0f && game.State == GameState.Playing) introTimer -= dt;
            float target = introTimer > 0f ? 1f : 0f;
            introGroup.alpha = Mathf.MoveTowards(introGroup.alpha, target, dt * 4f);
        }

        private void UpdateTicket(float dt, bool calm)
        {
            // Good/bad messages settle back to the neutral paper colour after a moment.
            messageAge += dt;
            if (messageTone != FeedbackTone.Info)
                ApplyMessageColors(Mathf.Clamp01(1f - (messageAge - 2.2f) / 0.6f));

            float x = 0f;
            if (ticketShake > 0f)
            {
                ticketShake = Mathf.MoveTowards(ticketShake, 0f, dt * 3f);
                x = Mathf.Sin(ticketShake * Mathf.PI * 6f) * 14f * ticketShake;
            }
            ticket.anchoredPosition = new Vector2(x, ticket.anchoredPosition.y);

            foreach (var chip in chips) chip.Update(calm);
        }

        // =============================================================== widget types

        private enum StepState { Done, Next, Later, Optional }

        /// <summary>One recipe step on the ticket.</summary>
        private class StepChip
        {
            private readonly RectTransform root;
            private readonly Image ring;
            private readonly StepState state;
            private readonly bool working;

            public StepChip(RectTransform parent, StationDefinition station, StepState state, bool optional, float x, bool arrowAfter,
                float width, float arrowWidth, bool working)
            {
                this.state = state;
                this.working = working;
                root = UIKit.Rect("Step", parent);
                root.Pin(UIKit.Center, UIKit.Center, new Vector2(x, 0f), new Vector2(width, 140f));

                Color accent = station != null ? station.accent : UITheme.Teal;
                bool done = state == StepState.Done;
                bool current = state == StepState.Next || state == StepState.Optional;

                var back = UIKit.Image("Back", root, UISprites.Circle, done ? UITheme.Good.Lighter(0.55f) : current ? Color.white : UITheme.PaperDim);
                back.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, 0f), new Vector2(98f, 98f));

                ring = UIKit.Image("Ring", back.transform, UISprites.Ring, state == StepState.Optional ? UITheme.Amber : UITheme.Teal);
                ring.rectTransform.Fill(-12f, -12f, -12f, -12f);
                ring.enabled = current;

                if (station != null && station.icon != null)
                {
                    var icon = UIKit.Image("Icon", back.transform, station.icon, done || current ? Color.white : new Color(1f, 1f, 1f, 0.55f));
                    icon.rectTransform.Fill(7f, 7f, 7f, 7f);
                    icon.preserveAspect = true;
                }
                else
                {
                    var dot = UIKit.Image("Dot", back.transform, UISprites.Circle, accent);
                    dot.rectTransform.Fill(26f, 26f, 26f, 26f);
                }

                if (done)
                {
                    var badge = UIKit.Image("Done", back.transform, UISprites.Circle, UITheme.Good);
                    badge.rectTransform.Pin(UIKit.BottomRight, UIKit.Center, new Vector2(-12f, 12f), new Vector2(44f, 44f));
                    var check = UIKit.Image("Check", badge.transform, UISprites.Check, Color.white);
                    check.rectTransform.Fill(7f, 7f, 7f, 7f);
                }

                string name = station != null ? station.displayName : "?";
                if (optional) name += "\n<size=75%>optional</size>";
                var label = UIKit.Text("Label", root, name, 25f, current ? UITheme.Ink : UITheme.InkSoft, TextAlignmentOptions.Top);
                label.rectTransform.anchorMin = new Vector2(0f, 0f);
                label.rectTransform.anchorMax = new Vector2(1f, 0f);
                label.rectTransform.pivot = new Vector2(0.5f, 0f);
                label.rectTransform.offsetMin = new Vector2(-14f, -18f);
                label.rectTransform.offsetMax = new Vector2(14f, 40f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 17f;
                label.fontSizeMax = 25f;
                label.lineSpacing = -22f;

                if (arrowAfter)
                {
                    var arrow = UIKit.Image("Arrow", root, UISprites.Triangle, UITheme.InkSoft.WithAlpha(0.6f));
                    arrow.rectTransform.Pin(UIKit.Right, UIKit.Center, new Vector2(arrowWidth * 0.5f, 22f), new Vector2(26f, 26f));
                    arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
                }
            }

            public void Update(bool calm)
            {
                if (ring == null || !ring.enabled) return;
                float t = Time.unscaledTime;
                if (working)
                {
                    ring.rectTransform.localEulerAngles = new Vector3(0f, 0f, calm ? 0f : -t * 180f);
                    ring.color = UITheme.Amber;
                }
                float pulse = calm ? 1f : 1f + Mathf.Sin(t * 5f) * 0.05f;
                ring.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
            }

            public void Destroy()
            {
                if (root != null) Object.Destroy(root.gameObject);
            }
        }

        /// <summary>Order bubble floating over a waiting customer. Tap it to pick the order or serve.</summary>
        private class OrderBubble
        {
            private readonly HudScreen hud;
            private readonly Order order;
            private readonly RectTransform root;
            private readonly RectTransform scaler;
            private readonly Image body;
            private readonly Image outline;
            private readonly Image icon;
            private readonly Image patienceFill;
            private readonly TextMeshProUGUI nameLabel;
            private readonly Image statusPill;
            private readonly TextMeshProUGUI statusLabel;
            private readonly GameObject cameraBadge;
            private readonly GameObject swappedRibbon;
            private float age;
            private DishDefinition shownDish;

            public OrderBubble(HudScreen hud, Order order)
            {
                this.hud = hud;
                this.order = order;

                root = UIKit.Rect("Order Bubble", hud.trackLayer);
                root.Pin(UIKit.Center, UIKit.Bottom, Vector2.zero, new Vector2(250f, 224f));
                scaler = UIKit.Rect("Scaler", root);
                scaler.Fill();
                scaler.pivot = new Vector2(0.5f, 0f);

                var tail = UIKit.Image("Tail", scaler, UISprites.Triangle, Color.white);
                tail.rectTransform.Pin(UIKit.Bottom, UIKit.Bottom, new Vector2(0f, 0f), new Vector2(44f, 36f));

                body = UIKit.Panel("Body", scaler, Color.white);
                body.rectTransform.Fill(0f, 26f, 0f, 0f);
                UIKit.HitArea(body.gameObject, body, OnTapped);

                outline = UIKit.Image("Outline", body.transform, UISprites.RoundedOutline, UITheme.Teal);
                outline.rectTransform.Fill(-5f, -5f, -5f, -5f);
                outline.enabled = false;

                icon = UIKit.Image("Dish", body.transform, null, Color.white);
                icon.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -2f), new Vector2(106f, 106f));
                icon.preserveAspect = true;

                nameLabel = UIKit.Text("Name", body.transform, "", 30f, UITheme.Ink, TextAlignmentOptions.Center);
                nameLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
                nameLabel.rectTransform.anchorMax = new Vector2(1f, 0f);
                nameLabel.rectTransform.pivot = new Vector2(0.5f, 0f);
                nameLabel.rectTransform.offsetMin = new Vector2(10f, 36f);
                nameLabel.rectTransform.offsetMax = new Vector2(-10f, 94f);
                nameLabel.enableAutoSizing = true;
                nameLabel.fontSizeMin = 20f;
                nameLabel.fontSizeMax = 30f;
                nameLabel.lineSpacing = -18f;

                var track = UIKit.Bar("Patience", body.transform, new Color(0f, 0f, 0f, 0.16f), UITheme.Good, out patienceFill);
                track.rectTransform.anchorMin = new Vector2(0f, 0f);
                track.rectTransform.anchorMax = new Vector2(1f, 0f);
                track.rectTransform.pivot = new Vector2(0.5f, 0f);
                track.rectTransform.offsetMin = new Vector2(14f, 12f);
                track.rectTransform.offsetMax = new Vector2(-14f, 34f);

                statusPill = UIKit.Panel("Status", scaler, UITheme.Teal, 2.2f);
                statusPill.rectTransform.Pin(UIKit.TopLeft, UIKit.TopLeft, new Vector2(-8f, 14f), new Vector2(136f, 44f));
                statusLabel = UIKit.Text("Label", statusPill.transform, "", 24f, Color.white);
                statusLabel.rectTransform.Fill(4f, 0f, 4f, 0f);
                statusPill.gameObject.SetActive(false);

                var badge = UIKit.Image("Photo Badge", scaler, UISprites.Circle, UITheme.Amber);
                badge.rectTransform.Pin(UIKit.TopRight, UIKit.Center, new Vector2(-10f, -12f), new Vector2(62f, 62f));
                var cam = UIKit.Image("Camera", badge.transform, UISprites.Camera, UITheme.Ink);
                cam.rectTransform.Fill(11f, 11f, 11f, 11f);
                cameraBadge = badge.gameObject;
                cameraBadge.SetActive(false);

                var ribbon = UIKit.Panel("Swapped", scaler, UITheme.Coral, 2.2f);
                ribbon.rectTransform.Pin(UIKit.Top, UIKit.Bottom, new Vector2(0f, 6f), new Vector2(200f, 46f));
                var ribbonText = UIKit.Text("Label", ribbon.transform, "SWAPPED!", 28f, Color.white);
                ribbonText.rectTransform.Fill();
                swappedRibbon = ribbon.gameObject;
                swappedRibbon.SetActive(false);

                scaler.localScale = SaveSystem.ReduceMotion ? Vector3.one : Vector3.zero;
                Update(0f, SaveSystem.ReduceMotion);
            }

            private void OnTapped()
            {
                if (order.Customer != null) hud.game.Kitchen.HandleCustomerTap(order.Customer);
            }

            public void Update(float dt, bool calm)
            {
                var customer = order.Customer;
                bool visible = customer != null && customer.IsWaitingAtCounter;
                if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
                if (!visible) return;

                age += dt;
                if (shownDish != order.Dish)
                {
                    shownDish = order.Dish;
                    icon.sprite = order.Dish.icon;
                    icon.enabled = order.Dish.icon != null;
                    nameLabel.text = order.Dish.displayName;
                }

                // Follow the customer, but never slide off the sides of the screen.
                Vector2 position = hud.Root.WorldToCanvas(customer.BubbleAnchor.position);
                float halfWidth = hud.Root.CanvasRect.rect.width * 0.5f - 140f;
                position.x = Mathf.Clamp(position.x, -halfWidth, halfWidth);
                root.anchoredPosition = position;

                float ratio = order.PatienceRatio;
                UIKit.SetBar(patienceFill, ratio);
                patienceFill.color = order.PatienceFrozen ? Palette.TealPale : UITheme.Patience(ratio);

                var active = hud.game.Orders.Active;
                bool selected = active == order;
                bool ready = selected && order.PrepComplete;
                bool plateWaiting = active != null && active.PrepComplete;
                outline.enabled = selected;
                outline.color = ready ? UITheme.Coral : UITheme.Teal;
                body.color = selected ? Color.white : new Color(1f, 1f, 1f, 0.94f);

                bool showStatus = selected;
                if (statusPill.gameObject.activeSelf != showStatus) statusPill.gameObject.SetActive(showStatus);
                if (showStatus)
                {
                    statusPill.color = ready ? UITheme.Coral : UITheme.Teal;
                    statusLabel.text = ready ? "SERVE!" : "COOKING";
                }

                bool photo = hud.game.Kitchen.GarnishOffered(order) && !order.Garnished;
                if (cameraBadge.activeSelf != photo) cameraBadge.SetActive(photo);
                if (swappedRibbon.activeSelf != order.Swapped) swappedRibbon.SetActive(order.Swapped);

                // Pop in, then: bounce when ready to serve, tremble when patience is nearly gone.
                float scale = calm ? 1f : Fx.EaseOutBack(Mathf.Clamp01(age / 0.35f));
                float wobble = 0f;
                if (!calm)
                {
                    if (ready) scale *= 1f + Mathf.Sin(Time.unscaledTime * 7f) * 0.04f;
                    else if (ratio < 0.25f && !order.PatienceFrozen && hud.game.State == GameState.Playing) wobble = Mathf.Sin(Time.unscaledTime * 22f) * 2.5f;
                    else if (plateWaiting && !selected) scale *= 0.96f;
                }
                scaler.localScale = new Vector3(scale, scale, 1f);
                scaler.localEulerAngles = new Vector3(0f, 0f, wobble);
            }

            public void Destroy()
            {
                if (root != null) Object.Destroy(root.gameObject);
            }
        }

        /// <summary>Always-lit name tag on a station. Doubles as a large tap target.</summary>
        private class StationTag
        {
            private readonly HudScreen hud;
            private readonly KitchenStation station;
            private readonly RectTransform root;
            private readonly Image body;
            private readonly Image outline;
            private readonly Image progress;
            private readonly Image progressTrack;
            private readonly TextMeshProUGUI label;
            private readonly RectTransform pointer;
            private string shownText;
            private const float TagWidth = 152f;
            private const float TagHeight = 84f;

            public StationTag(HudScreen hud, KitchenStation station)
            {
                this.hud = hud;
                this.station = station;
                var def = station.definition;

                root = UIKit.Rect("Tag " + def.displayName, hud.trackLayer);
                // Name only: the 3D prop right above the tag is the picture. Sized so six fit across a 16:9 phone.
                root.Pin(UIKit.Center, UIKit.Center, Vector2.zero, new Vector2(TagWidth, TagHeight));

                body = UIKit.Panel("Body", root, UITheme.Panel.WithAlpha(0.93f), 1.8f);
                body.rectTransform.Fill();
                UIKit.HitArea(body.gameObject, body, () => hud.game.Kitchen.HandleStationTap(station));

                outline = UIKit.Image("Outline", root, UISprites.RoundedOutline, UITheme.Teal);
                outline.pixelsPerUnitMultiplier = 1.8f;
                outline.rectTransform.Fill(-5f, -5f, -5f, -5f);
                outline.enabled = false;

                var stripe = UIKit.Panel("Colour", root, def.accent, 3f);
                stripe.rectTransform.Strip(1f, 7f, 8f, 16f, 16f);

                label = UIKit.Text("Label", root, def.displayName, 29f, Color.white, TextAlignmentOptions.Center);
                label.rectTransform.Fill(8f, 12f, 8f, 16f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 17f;
                label.fontSizeMax = 29f;
                label.lineSpacing = -24f;
                shownText = def.displayName;

                progressTrack = UIKit.Bar("Progress", root, new Color(1f, 1f, 1f, 0.18f), UITheme.Amber, out progress);
                progressTrack.rectTransform.anchorMin = new Vector2(0f, 0f);
                progressTrack.rectTransform.anchorMax = new Vector2(1f, 0f);
                progressTrack.rectTransform.pivot = new Vector2(0.5f, 0f);
                progressTrack.rectTransform.offsetMin = new Vector2(10f, 6f);
                progressTrack.rectTransform.offsetMax = new Vector2(-10f, 20f);
                progressTrack.gameObject.SetActive(false);

                var arrow = UIKit.Image("Pointer", root, UISprites.Triangle, UITheme.Teal);
                pointer = arrow.rectTransform;
                pointer.Pin(UIKit.Top, UIKit.Bottom, new Vector2(0f, 6f), new Vector2(46f, 40f));
                pointer.gameObject.SetActive(false);
            }

            public void Update(bool calm)
            {
                Transform anchor = station.tagAnchor != null ? station.tagAnchor : station.transform;
                root.anchoredPosition = hud.Root.WorldToCanvas(anchor.position);

                bool blocked = station.Blocked;
                bool hinted = station.Hinted && !blocked;
                bool working = station.Working;

                string text = blocked ? "Shoo it!\n<size=70%>tap tap tap</size>" : station.definition.displayName;
                if (text != shownText)
                {
                    shownText = text;
                    label.text = text;
                }

                body.color = blocked ? UITheme.CoralDeep.WithAlpha(0.96f) : hinted ? UITheme.TealDeep.WithAlpha(0.97f) : UITheme.Panel.WithAlpha(0.93f);
                outline.enabled = hinted || blocked;
                outline.color = blocked ? UITheme.Butter : Color.white;

                if (progressTrack.gameObject.activeSelf != working) progressTrack.gameObject.SetActive(working);
                if (working) UIKit.SetBar(progress, station.WorkProgress);

                if (pointer.gameObject.activeSelf != hinted) pointer.gameObject.SetActive(hinted);
                if (hinted)
                {
                    float bounce = calm ? 0f : Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4.5f)) * 14f;
                    pointer.anchoredPosition = new Vector2(0f, 6f + bounce);
                }
            }
        }

        /// <summary>Short spoken line under a customer.</summary>
        private class Speech
        {
            public readonly Customer customer;
            private readonly HudScreen hud;
            private readonly RectTransform root;
            private readonly CanvasGroup group;
            private float life;
            private const float Duration = 3f;

            public Speech(HudScreen hud, Customer customer, string line)
            {
                this.hud = hud;
                this.customer = customer;
                root = UIKit.Rect("Speech", hud.trackLayer);
                root.Pin(UIKit.Center, UIKit.Top, Vector2.zero, new Vector2(312f, 92f));
                group = root.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.alpha = 0f;

                var body = UIKit.Panel("Body", root, UITheme.Ink.WithAlpha(0.9f), 1.6f);
                body.rectTransform.Fill();
                var text = UIKit.Text("Text", root, "\u201C" + line + "\u201D", 27f, Color.white, TextAlignmentOptions.Center, false);
                text.rectTransform.Fill(12f, 4f, 12f, 4f);
                text.enableAutoSizing = true;
                text.fontSizeMin = 18f;
                text.fontSizeMax = 27f;
                text.fontStyle = FontStyles.Italic;
            }

            /// <summary>Returns false when the line has finished.</summary>
            public bool Update(float dt)
            {
                if (customer == null) return false;
                life += dt;
                Vector2 position = hud.Root.WorldToCanvas(customer.SpeechAnchor.position);
                float halfWidth = hud.Root.CanvasRect.rect.width * 0.5f - 164f;
                position.x = Mathf.Clamp(position.x, -halfWidth, halfWidth);
                root.anchoredPosition = position;
                group.alpha = Mathf.Clamp01(Mathf.Min(life / 0.15f, (Duration - life) / 0.4f));
                return life < Duration;
            }

            public void Destroy()
            {
                if (root != null) Object.Destroy(root.gameObject);
            }
        }

        /// <summary>"+5" style text that rises from a world position and fades.</summary>
        private class FloatText
        {
            private readonly RectTransform root;
            private readonly CanvasGroup group;
            private readonly Vector2 origin;
            private float life;
            private const float Duration = 1.5f;

            public FloatText(HudScreen hud, Vector3 world, string text, Color color, float size)
            {
                origin = hud.Root.WorldToCanvas(world) + new Vector2(0f, 40f);
                root = UIKit.Rect("Float", hud.floatLayer);
                root.Pin(UIKit.Center, UIKit.Center, origin, new Vector2(420f, 84f));
                group = root.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;

                var back = UIKit.Panel("Back", root, UITheme.Ink.WithAlpha(0.88f), 1.4f);
                back.rectTransform.Fill(30f, 4f, 30f, 4f);
                var coin = UIKit.Image("Coin", root, UISprites.Coin, UITheme.Amber);
                coin.rectTransform.Pin(UIKit.Right, UIKit.Center, new Vector2(-66f, 0f), new Vector2(50f, 50f));
                var label = UIKit.Text("Text", root, text, size, color);
                label.rectTransform.Fill(44f, 4f, 96f, 4f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 28f;
                label.fontSizeMax = size;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }

            public bool Update(float dt, bool calm)
            {
                life += dt;
                float k = Mathf.Clamp01(life / Duration);
                root.anchoredPosition = origin + new Vector2(0f, (calm ? 30f : 130f) * Fx.EaseOutCubic(k));
                group.alpha = Mathf.Clamp01((1f - k) / 0.3f);
                float scale = calm ? 1f : Fx.EaseOutBack(Mathf.Clamp01(life / 0.25f));
                root.localScale = new Vector3(scale, scale, 1f);
                return life < Duration;
            }

            public void Destroy()
            {
                if (root != null) Object.Destroy(root.gameObject);
            }
        }
    }
}
