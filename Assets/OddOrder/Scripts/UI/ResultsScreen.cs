using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OddOrder.UI
{
    /// <summary>End-of-shift summary: stars, where the tips came from, and what to do next.</summary>
    public class ResultsScreen : UIScreen
    {
        private TextMeshProUGUI heading;
        private TextMeshProUGUI shiftName;
        private TextMeshProUGUI verdict;
        private TextMeshProUGUI unlockLine;
        private readonly Image[] stars = new Image[3];
        private readonly TextMeshProUGUI[] statValues = new TextMeshProUGUI[6];
        private TextMeshProUGUI scoreValue;
        private GameObject bestBadge;
        private Button nextButton;
        private RectTransform adRow;
        private TextMeshProUGUI adTitle;
        private TextMeshProUGUI adBody;
        private Button adButton;
        private TextMeshProUGUI adButtonLabel;
        private string adNotice;
        private float adNoticeUntil;
        private AdsService watching;
        private Button replayButton;
        private RectTransform replayRect;

        private float shownFor;
        private int starCount;
        private int starsRevealed;

        private static readonly string[] StatNames = { "Guests served", "Perfect orders", "Walk-outs", "Recipe mistakes", "Tips earned", "Biggest tip" };

        protected override void Build()
        {
            var scrim = UIKit.Image("Scrim", transform, null, UITheme.Scrim, true);
            scrim.rectTransform.Fill();

            var card = UIKit.Panel("Card", transform, UITheme.Paper, 1f, true);
            card.rectTransform.Pin(UIKit.Center, UIKit.Center, Vector2.zero, new Vector2(960f, 1780f));

            heading = UIKit.Text("Heading", card.transform, "SHIFT COMPLETE", 72f, UITheme.Ink);
            heading.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -34f), new Vector2(880f, 86f));
            shiftName = UIKit.Text("Shift", card.transform, "", 36f, UITheme.CoralDeep);
            shiftName.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -122f), new Vector2(880f, 48f));

            for (int i = 0; i < 3; i++)
            {
                var slot = UIKit.Image("Star Slot " + (i + 1), card.transform, UISprites.Star, UITheme.PaperDim.Darker(0.1f));
                float lift = i == 1 ? 24f : 0f;
                slot.rectTransform.Pin(UIKit.Top, UIKit.Center, new Vector2((i - 1) * 210f, -290f + lift), new Vector2(190f, 190f));
                stars[i] = UIKit.Image("Star", slot.transform, UISprites.Star, UITheme.Amber);
                stars[i].rectTransform.Fill();
            }

            verdict = UIKit.Text("Verdict", card.transform, "", 34f, UITheme.Ink, TextAlignmentOptions.Center);
            verdict.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -400f), new Vector2(860f, 96f));
            verdict.enableAutoSizing = true;
            verdict.fontSizeMin = 24f;
            verdict.fontSizeMax = 34f;

            // ---- stats table
            var table = UIKit.Panel("Stats", card.transform, UITheme.PaperDim, 1.2f);
            table.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -516f), new Vector2(860f, 420f));
            for (int i = 0; i < StatNames.Length; i++)
            {
                float y = -18f - i * 64f;
                var name = UIKit.Text("Name " + i, table.transform, StatNames[i], 36f, UITheme.InkSoft, TextAlignmentOptions.Left, false);
                name.rectTransform.Pin(UIKit.TopLeft, UIKit.TopLeft, new Vector2(34f, y), new Vector2(520f, 60f));
                statValues[i] = UIKit.Text("Value " + i, table.transform, "0", 42f, UITheme.Ink, TextAlignmentOptions.Right);
                statValues[i].rectTransform.Pin(UIKit.TopRight, UIKit.TopRight, new Vector2(-34f, y), new Vector2(300f, 60f));
            }

            // ---- score line
            var scoreRow = UIKit.Panel("Score", card.transform, UITheme.Panel, 1.2f);
            scoreRow.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -956f), new Vector2(860f, 124f));
            var scoreName = UIKit.Text("Name", scoreRow.transform, "SCORE", 40f, UITheme.Butter, TextAlignmentOptions.Left);
            scoreName.rectTransform.Pin(UIKit.Left, UIKit.Left, new Vector2(34f, 0f), new Vector2(240f, 70f));
            scoreValue = UIKit.Text("Value", scoreRow.transform, "0", 64f, Color.white, TextAlignmentOptions.Right);
            scoreValue.rectTransform.Pin(UIKit.Right, UIKit.Right, new Vector2(-34f, 0f), new Vector2(360f, 84f));
            var badge = UIKit.Panel("New Best", scoreRow.transform, UITheme.Coral, 2f);
            badge.rectTransform.Pin(UIKit.Center, UIKit.Center, new Vector2(-40f, 0f), new Vector2(210f, 58f));
            var badgeText = UIKit.Text("Label", badge.transform, "NEW BEST!", 30f, Color.white);
            badgeText.rectTransform.Fill();
            bestBadge = badge.gameObject;

            unlockLine = UIKit.Text("Unlock", card.transform, "", 32f, UITheme.TealDeep, TextAlignmentOptions.Center);
            unlockLine.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -1094f), new Vector2(860f, 96f));
            unlockLine.enableAutoSizing = true;
            unlockLine.fontSizeMin = 24f;
            unlockLine.fontSizeMax = 32f;

            // ---- optional rewarded ad (hidden unless an ad could help: fewer than three stars and ads are set up)
            var ad = UIKit.Panel("Optional Ad", card.transform, UITheme.PaperDim, 1.2f);
            ad.rectTransform.Pin(UIKit.Top, UIKit.Top, new Vector2(0f, -1204f), new Vector2(860f, 160f));
            adRow = ad.rectTransform;
            adTitle = UIKit.Text("Title", ad.transform, "OPTIONAL AD: HEAD START", 32f, UITheme.CoralDeep, TextAlignmentOptions.Left);
            adTitle.rectTransform.Pin(UIKit.TopLeft, UIKit.TopLeft, new Vector2(26f, -12f), new Vector2(540f, 44f));
            adTitle.textWrappingMode = TextWrappingModes.NoWrap;
            adBody = UIKit.Text("Body", ad.transform, "", 26f, UITheme.InkSoft, TextAlignmentOptions.TopLeft, false);
            adBody.rectTransform.Pin(UIKit.TopLeft, UIKit.TopLeft, new Vector2(26f, -58f), new Vector2(540f, 92f));
            adBody.enableAutoSizing = true;
            adBody.fontSizeMin = 19f;
            adBody.fontSizeMax = 26f;
            adButton = UIKit.Button("Watch Ad", ad.transform, "WATCH AD", UITheme.Teal, UITheme.Ink, 40f, OnWatchAd);
            adButton.GetComponent<RectTransform>().Pin(UIKit.Right, UIKit.Right, new Vector2(-20f, 0f), new Vector2(264f, 124f));
            adButtonLabel = adButton.GetComponentInChildren<TextMeshProUGUI>();

            // ---- buttons
            nextButton = UIKit.Button("Next", card.transform, "NEXT SHIFT", UITheme.Coral, Color.white, 56f, OnNext);
            nextButton.GetComponent<RectTransform>().Pin(UIKit.Bottom, UIKit.Bottom, new Vector2(0f, 206f), new Vector2(860f, 160f));

            replayButton = UIKit.Button("Replay", card.transform, "PLAY AGAIN", UITheme.Teal, UITheme.Ink, 44f, () => Root.Game.RestartShift());
            replayRect = replayButton.GetComponent<RectTransform>();
            replayRect.Pin(UIKit.Bottom, UIKit.BottomRight, new Vector2(-12f, 44f), new Vector2(418f, 136f));

            var menu = UIKit.Button("Shifts", card.transform, "ALL SHIFTS", UITheme.PanelSoft, Color.white, 44f, OnShifts, Sfx.UiBack);
            menu.GetComponent<RectTransform>().Pin(UIKit.Bottom, UIKit.BottomLeft, new Vector2(12f, 44f), new Vector2(418f, 136f));
        }

        protected override void OnShow()
        {
            var game = Root.Game;
            var result = game.LastResult;
            var shift = game.CurrentShift;

            shiftName.text = result.shiftName;
            starCount = Mathf.Clamp(result.stars, 0, 3);
            starsRevealed = 0;
            shownFor = 0f;
            for (int i = 0; i < 3; i++) stars[i].gameObject.SetActive(false);

            heading.text = starCount > 0 ? "SHIFT COMPLETE" : "SHIFT OVER";
            statValues[0].text = $"{result.served}/{result.customers}";
            statValues[1].text = result.perfect.ToString();
            statValues[2].text = result.walkouts.ToString();
            statValues[3].text = result.mistakes.ToString();
            statValues[4].text = result.tips.ToString();
            statValues[5].text = result.bestTip.ToString();
            scoreValue.text = result.score.ToString();
            bestBadge.SetActive(result.newBestScore && result.score > 0);

            // Always say why the player got this rating and what would raise it.
            string goal;
            if (shift == null) goal = string.Empty;
            else if (starCount >= 3) goal = "Top marks - the whole neighbourhood is talking.";
            else if (starCount == 2) goal = $"Reach reputation {shift.threeStarReputation} for the third star.";
            else if (starCount == 1) goal = $"Reach reputation {shift.twoStarReputation} for a second star.";
            else goal = $"Reach reputation {shift.oneStarReputation} for your first star. Walk-outs cost the most.";
            verdict.text = $"Final reputation <b>{result.reputation}</b> / 100\n<size=85%>{goal}</size>";

            bool hasNext = result.shiftIndex + 1 < game.ShiftCount;
            bool nextOpen = hasNext && game.IsShiftAvailable(result.shiftIndex + 1);
            nextButton.gameObject.SetActive(nextOpen);

            if (!hasNext && starCount > 0)
                unlockLine.text = "That was the toughest shift on the rota. Replay any shift to chase three stars.";
            else if (hasNext && !nextOpen)
                unlockLine.text = $"\"{game.Database.shifts[result.shiftIndex + 1].displayName}\" is the next shift, a one-time purchase. See ALL SHIFTS.";
            else
                unlockLine.text = string.Empty;

            AudioManager.PlaySfx(Sfx.ShiftComplete);

            adNotice = null;
            Attach(AdsManager.Current);
            RefreshAdRow();
        }

        protected override void OnHide() => Attach(null);

        private void Attach(AdsService service)
        {
            if (watching == service) return;
            if (watching != null) watching.Changed -= RefreshAdRow;
            watching = service;
            if (watching != null) watching.Changed += RefreshAdRow;
        }

        /// <summary>
        /// The optional rewarded ad. It only ever appears here, on the results screen, never during a shift.
        /// Nothing is granted unless the ad provider confirms the ad was completed (see AdsService).
        /// </summary>
        private void RefreshAdRow()
        {
            if (adRow == null) return;
            var ads = AdsManager.Current;
            var game = Root != null ? Root.Game : null;
            bool eligible = ads != null && game != null && game.State == GameState.Results && game.LastResult.stars < 3;
            bool unrecoverable = ads != null && ads.State == AdsState.Unavailable && !ads.CanRecover;
            bool show = eligible && !unrecoverable && ads.State != AdsState.Idle;
            adRow.gameObject.SetActive(show);
            if (!show) return;

            int rep = ads.HeadStartReputation;
            string test = ads.IsTest ? " (TEST)" : string.Empty;
            string text;
            string label;
            bool enabled = false;
            switch (ads.State)
            {
                case AdsState.Ready:
                    enabled = true;
                    label = "WATCH AD" + test;
                    text = $"Watch a short ad to replay this shift starting with +{rep} reputation. PLAY AGAIN is always free.";
                    break;
                case AdsState.Showing:
                    label = "PLAYING...";
                    text = "The ad is playing. Nothing is granted until it is completed.";
                    break;
                case AdsState.Unavailable:
                    label = "NO AD YET";
                    text = ads.Detail + " PLAY AGAIN is always free.";
                    break;
                default:
                    label = "LOADING...";
                    text = "Loading an ad. You can play again without it.";
                    break;
            }

            // What happened to the last ad wins for a few seconds, so a skipped ad is never silently ignored.
            if (!string.IsNullOrEmpty(adNotice) && Time.unscaledTime < adNoticeUntil) text = adNotice;

            adTitle.text = "OPTIONAL AD: HEAD START";
            adBody.text = text;
            adButtonLabel.text = label;
            adButton.interactable = enabled;
        }

        private void OnWatchAd()
        {
            var manager = AdsManager.Instance;
            if (manager == null || !manager.ShowRewarded(OnAdFinished))
            {
                SetAdNotice("No ad is ready yet. PLAY AGAIN is free.");
                return;
            }
            RefreshAdRow();
        }

        private void OnAdFinished(AdOutcome outcome, string message)
        {
            var game = Root.Game;
            switch (outcome)
            {
                case AdOutcome.Rewarded:
                    if (game.State == GameState.Results)
                    {
                        // The provider confirmed the ad was completed: this is the only place the reward is applied.
                        game.RestartShiftWithHeadStart(AdsManager.Current != null ? AdsManager.Current.HeadStartReputation : 0);
                    }
                    break;
                case AdOutcome.Skipped:
                    SetAdNotice("The ad was closed before the end, so there is no head start. PLAY AGAIN is free.");
                    break;
                default:
                    SetAdNotice("The ad could not be shown, so nothing was lost. PLAY AGAIN is free.");
                    break;
            }
        }

        private void SetAdNotice(string text)
        {
            adNotice = text;
            adNoticeUntil = Time.unscaledTime + 8f;
            RefreshAdRow();
        }

        private void OnNext()
        {
            int next = Root.Game.LastResult.shiftIndex + 1;
            if (next < Root.Game.ShiftCount && Root.Game.IsShiftAvailable(next)) Root.Game.StartShift(next);
        }

        private void OnShifts()
        {
            Root.Game.QuitToMenu();
            Root.ShowLevelSelect();
        }

        protected override void Update()
        {
            base.Update();
            if (!IsShown) return;
            if (AdsManager.Current != watching)
            {
                Attach(AdsManager.Current);
                RefreshAdRow();
            }
            if (!string.IsNullOrEmpty(adNotice) && Time.unscaledTime >= adNoticeUntil)
            {
                adNotice = null;
                RefreshAdRow();
            }
            shownFor += Time.unscaledDeltaTime;
            bool calm = SaveSystem.ReduceMotion;

            // Stars arrive one at a time.
            while (starsRevealed < starCount && shownFor > 0.5f + starsRevealed * 0.45f)
            {
                stars[starsRevealed].gameObject.SetActive(true);
                stars[starsRevealed].rectTransform.localScale = calm ? Vector3.one : Vector3.zero;
                AudioManager.PlaySfx(Sfx.Star, 1f, 1f + starsRevealed * 0.12f);
                starsRevealed++;
            }

            if (calm) return;
            for (int i = 0; i < starsRevealed; i++)
            {
                float age = shownFor - (0.5f + i * 0.45f);
                float scale = Fx.EaseOutBack(Mathf.Clamp01(age / 0.4f));
                stars[i].rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
