using System;
using System.Collections;
using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.Story
{
    [RequireComponent(typeof(UIDocument))]
    public class StoryOverlaysUi : MonoBehaviour
    {
        [SerializeField] private SwimController swim;

        VisualElement rainScreen;
        VisualElement meetingScreen;
        VisualElement sdgScreen;
        VisualElement choiceACard;
        VisualElement cutsceneLetterbox;
        VisualElement screenFade;
        VisualElement endingTitle;

        Label rainEyebrow;
        Label rainTitle;
        Label rainSub;
        VisualElement rainEyebrowRow;
        VisualElement rainTitleRow;
        VisualElement rainSubRow;
        readonly List<(VisualElement letter, float start)> spelling = new List<(VisualElement, float)>();
        IVisualElementScheduledItem spellTicker;
        float spellEnd;

        public const float LetterPopSeconds = 0.42f;
        public const float LetterPopPeak = 1.65f;

        Label cutsceneEyebrow;
        Label cutsceneCaption;
        Label cutsceneSkip;

        Label meetingRating;
        Label meetingCoins;
        Label meetingLog;
        Label meetingTurtle;
        Label choiceAReq;
        Button btnFundPlan;
        Label fundPlanLabel;
        Button btnKeepMoney;
        Button btnMeetingLater;

        Label sdgEndingTag;
        Label sdgEndingTitle;
        Label sdgEndingQuote;
        Label sdgStats;
        Button btnReplayMeeting;
        Button btnContinueWorld;
        Button btnSdgMenu;

        Action<bool> meetingChoiceCallback;
        Action meetingLaterCallback;
        Action replayMeetingCallback;
        Action continueWorldCallback;
        Action returnMenuCallback;

        public bool IsModalOpen =>
            (meetingScreen != null && !meetingScreen.ClassListContains("hidden")) ||
            (sdgScreen != null && !sdgScreen.ClassListContains("hidden"));

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            rainScreen = root.Q("rain-screen");
            rainEyebrow = root.Q<Label>("rain-eyebrow");
            rainTitle = root.Q<Label>("rain-title");
            rainSub = root.Q<Label>("rain-sub");
            rainEyebrowRow = SpellRowFor(rainEyebrow);
            rainTitleRow = SpellRowFor(rainTitle);
            rainSubRow = SpellRowFor(rainSub);

            cutsceneLetterbox = root.Q("cutscene-letterbox");
            cutsceneEyebrow = root.Q<Label>("cutscene-eyebrow");
            cutsceneCaption = root.Q<Label>("cutscene-caption");
            cutsceneSkip = root.Q<Label>("cutscene-skip");
            screenFade = root.Q("screen-fade");
            endingTitle = root.Q("ending-title");

            meetingScreen = root.Q("meeting-screen");
            choiceACard = root.Q("choice-a-card");
            meetingRating = root.Q<Label>("meeting-rating");
            meetingCoins = root.Q<Label>("meeting-coins");
            meetingLog = root.Q<Label>("meeting-log");
            meetingTurtle = root.Q<Label>("meeting-turtle");
            choiceAReq = root.Q<Label>("choice-a-req");
            btnFundPlan = root.Q<Button>("btn-fund-plan");
            fundPlanLabel = root.Q<Label>("fund-plan-label");
            btnKeepMoney = root.Q<Button>("btn-keep-money");
            btnMeetingLater = root.Q<Button>("btn-meeting-later");

            sdgScreen = root.Q("sdg-screen");
            sdgEndingTag = root.Q<Label>("sdg-ending-tag");
            sdgEndingTitle = root.Q<Label>("sdg-ending-title");
            sdgEndingQuote = root.Q<Label>("sdg-ending-quote");
            sdgStats = root.Q<Label>("sdg-stats");
            btnReplayMeeting = root.Q<Button>("btn-replay-meeting");
            btnContinueWorld = root.Q<Button>("btn-continue-world");
            btnSdgMenu = root.Q<Button>("btn-sdg-menu");

            if (btnFundPlan != null) btnFundPlan.clicked += () => ChooseMeeting(true);
            if (btnKeepMoney != null) btnKeepMoney.clicked += () => ChooseMeeting(false);
            if (btnMeetingLater != null) btnMeetingLater.clicked += CloseMeetingForLater;

            if (btnReplayMeeting != null) btnReplayMeeting.clicked += () => { HideAllModals(); replayMeetingCallback?.Invoke(); };
            if (btnContinueWorld != null) btnContinueWorld.clicked += () => { HideAllModals(); continueWorldCallback?.Invoke(); };
            if (btnSdgMenu != null) btnSdgMenu.clicked += () => { HideAllModals(); returnMenuCallback?.Invoke(); };
        }

        void OnDisable()
        {
            HideAllModals();
            ShowRainNight(false);
            ShowCutsceneLetterbox(false);
            SetFade(0f);
        }

        public void SetSwim(SwimController playerSwim) => swim = playerSwim;

        public void ShowRainNight(bool visible, string title = null, string sub = null)
        {
            if (rainScreen == null) return;
            if (!string.IsNullOrEmpty(title) && rainTitle != null) rainTitle.text = title;
            if (!string.IsNullOrEmpty(sub) && rainSub != null) rainSub.text = sub;
            if (visible) SpellCard(rainEyebrow?.text, rainTitle?.text, rainSub?.text);
            Reveal(rainScreen, visible);
        }

        public void ShowCard(StoryCard card)
        {
            if (rainScreen == null) return;
            if (rainEyebrow != null) rainEyebrow.text = card.eyebrow ?? string.Empty;
            if (rainTitle != null) rainTitle.text = card.title ?? string.Empty;
            if (rainSub != null) rainSub.text = card.sub ?? string.Empty;
            SpellCard(card.eyebrow, card.title, card.sub);
            Reveal(rainScreen, true);
        }

        public float CardSpellSecondsLeft => Mathf.Max(0f, spellEnd - Time.realtimeSinceStartup);

        public static float LetterPopScale(float u)
        {
            if (u <= 0f) return 0f;
            if (u >= 1f) return 1f;
            const float rise = 0.4f;
            if (u < rise)
            {
                var x = 1f - u / rise;
                return LetterPopPeak * (1f - x * x);
            }
            return Mathf.Lerp(LetterPopPeak, 1f, Mathf.SmoothStep(0f, 1f, (u - rise) / (1f - rise)));
        }

        static VisualElement SpellRowFor(Label source)
        {
            if (source == null || source.parent == null) return null;
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (var cls in source.GetClasses()) row.AddToClassList(cls);
            row.AddToClassList("spell-row");
            source.parent.Insert(source.parent.IndexOf(source) + 1, row);
            source.style.display = DisplayStyle.None;
            return row;
        }

        void SpellCard(string eyebrow, string title, string sub)
        {
            spelling.Clear();
            var at = Time.realtimeSinceStartup + 0.55f;
            at = Spell(rainEyebrowRow, eyebrow, at, 0.03f);
            at = Spell(rainTitleRow, title, at + 0.1f, 0.042f);
            at = Spell(rainSubRow, sub, at + 0.1f, 0.022f);
            spellEnd = at + LetterPopSeconds;
            TickSpelling();
            if (rainScreen == null) return;
            spellTicker ??= rainScreen.schedule.Execute(TickSpelling).Every(16);
            spellTicker.Resume();
        }

        float Spell(VisualElement row, string text, float at, float perLetter)
        {
            if (row == null) return at;
            row.Clear();
            text ??= string.Empty;
            row.EnableInClassList("hidden", text.Length == 0);
            foreach (var word in text.Split(' '))
            {
                if (word.Length == 0) continue;
                var wordBox = new VisualElement { pickingMode = PickingMode.Ignore };
                wordBox.AddToClassList("spell-word");
                foreach (var ch in word)
                {
                    var letter = new Label(ch.ToString()) { pickingMode = PickingMode.Ignore };
                    letter.AddToClassList("spell-letter");
                    wordBox.Add(letter);
                    spelling.Add((letter, at));
                    at += perLetter;
                }
                row.Add(wordBox);
                at += perLetter;
            }
            return at;
        }

        void TickSpelling()
        {
            var now = Time.realtimeSinceStartup;
            foreach (var (letter, start) in spelling)
            {
                var u = (now - start) / LetterPopSeconds;
                var size = LetterPopScale(u);
                letter.style.scale = new Scale(new Vector3(size, size, 1f));
                letter.style.opacity = Mathf.Clamp01(u * 3f);
            }
            if (now > spellEnd) spellTicker?.Pause();
        }

        public void HideCard() => ShowRainNight(false);

        public void ShowCutsceneLetterbox(bool visible, string eyebrow = null, string caption = null, bool showSkip = true)
        {
            if (cutsceneLetterbox == null) return;
            CutsceneState.SetHudHidden(this, visible);
            Reveal(cutsceneLetterbox, visible);
            if (!visible) return;
            if (cutsceneEyebrow != null)
            {
                cutsceneEyebrow.text = eyebrow ?? string.Empty;
                cutsceneEyebrow.EnableInClassList("hidden", string.IsNullOrEmpty(eyebrow));
            }
            if (cutsceneCaption != null)
            {
                cutsceneCaption.text = caption ?? string.Empty;
                cutsceneCaption.EnableInClassList("hidden", string.IsNullOrEmpty(caption));
            }
            if (cutsceneSkip != null)
            {
                cutsceneSkip.text = "Press [Space] or Click to Skip";
                cutsceneSkip.RemoveFromClassList("waiting");
                cutsceneSkip.EnableInClassList("hidden", !showSkip);
            }
        }

        public void SetCutsceneHint(string text, bool waiting)
        {
            if (cutsceneSkip == null) return;
            cutsceneSkip.text = text ?? string.Empty;
            cutsceneSkip.EnableInClassList("hidden", string.IsNullOrEmpty(text));
            cutsceneSkip.EnableInClassList("waiting", waiting);
        }

        public static void Reveal(VisualElement panel, bool visible)
        {
            if (panel == null) return;
            panel.AddToClassList("story-anim");
            if (visible)
            {
                if (!panel.ClassListContains("hidden") && !panel.ClassListContains("story-out")) return;
                panel.AddToClassList("story-out");
                panel.RemoveFromClassList("hidden");
                panel.schedule.Execute(() => panel.RemoveFromClassList("story-out")).StartingIn(30);
                return;
            }
            if (panel.ClassListContains("hidden")) return;
            panel.AddToClassList("story-out");
            panel.schedule.Execute(() =>
            {
                if (panel.ClassListContains("story-out")) panel.AddToClassList("hidden");
            }).StartingIn(RevealOutMs);
        }

        public const long RevealOutMs = 650;

        public void SetFade(float alpha)
        {
            if (screenFade == null) return;
            var a = Mathf.Clamp01(alpha);
            screenFade.style.opacity = a;
            screenFade.EnableInClassList("hidden", a <= 0.001f);
        }

        public IEnumerator EndingTitleRoutine(float showSeconds, float toBlackSeconds, float fromBlackSeconds)
        {
            if (endingTitle != null)
            {
                endingTitle.RemoveFromClassList("hidden");
                yield return null;
                endingTitle.AddToClassList("ending-title-in");
            }
            yield return new WaitForSeconds(showSeconds);
            yield return FadeRoutine(0f, 1f, toBlackSeconds);
            if (endingTitle != null)
            {
                endingTitle.RemoveFromClassList("ending-title-in");
                endingTitle.AddToClassList("hidden");
            }
            yield return new WaitForSeconds(0.5f);
            yield return FadeRoutine(1f, 0f, fromBlackSeconds);
        }

        public IEnumerator FadeRoutine(float fromAlpha, float toAlpha, float seconds)
        {
            SetFade(fromAlpha);
            if (seconds <= 0.001f)
            {
                SetFade(toAlpha);
                yield break;
            }
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                SetFade(Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(elapsed / seconds)));
                yield return null;
            }
            SetFade(toAlpha);
        }

        public void ShowTownMeetingChoice(
            float rating,
            int coins,
            int logFound,
            int logTotal,
            bool turtleFreed,
            float minRating,
            int planCost,
            Action<bool> onChosen,
            Action onLater)
        {
            if (meetingScreen == null) return;
            meetingChoiceCallback = onChosen;
            meetingLaterCallback = onLater;

            var canFund = StoryManager.CanFundPlan(rating, coins, minRating, planCost);
            if (meetingRating != null) meetingRating.text = $"{Mathf.RoundToInt(rating)} / 100";
            if (meetingCoins != null) meetingCoins.text = $"{coins} coins";
            if (meetingLog != null) meetingLog.text = $"{logFound} / {logTotal}";
            if (meetingTurtle != null) meetingTurtle.text = turtleFreed ? "Freed" : "Still Tangled";

            if (choiceAReq != null)
            {
                if (canFund)
                {
                    choiceAReq.text = $"Ready: needs {minRating:0}+ Beach Rating and {planCost} coins";
                }
                else
                {
                    var missRating = rating < minRating ? $"Need {Mathf.CeilToInt(minRating - rating)} more Beach Rating" : string.Empty;
                    var missCoins = coins < planCost ? $"Need {planCost - coins} more coins" : string.Empty;
                    var sep = !string.IsNullOrEmpty(missRating) && !string.IsNullOrEmpty(missCoins) ? " · " : string.Empty;
                    choiceAReq.text = $"Locked: {missRating}{sep}{missCoins}";
                }
                choiceAReq.EnableInClassList("ok", canFund);
            }

            if (choiceACard != null) choiceACard.EnableInClassList("locked", !canFund);
            if (btnFundPlan != null) btnFundPlan.SetEnabled(canFund);
            if (fundPlanLabel != null) fundPlanLabel.text = $"FUND THE PELANGI PLAN ({planCost} COINS)";

            Reveal(meetingScreen, true);
            ModalUiCoordinator.Register(this, CloseMeetingForLater);
            if (swim) swim.SetLocked(this, true);
        }

        public void ShowSdgFinale(
            bool endingA,
            float rating,
            int logFound,
            int logTotal,
            bool turtleFreed,
            Action onReplayMeeting,
            Action onContinueWorld,
            Action onReturnMenu)
        {
            if (sdgScreen == null) return;
            replayMeetingCallback = onReplayMeeting;
            continueWorldCallback = onContinueWorld;
            returnMenuCallback = onReturnMenu;

            if (sdgEndingTag != null)
                sdgEndingTag.text = endingA ? "ENDING A · PELANGI BAY REBORN" : "ENDING B · THE TIDE COMES BACK";
            if (sdgEndingTitle != null)
                sdgEndingTitle.text = endingA ? "Pelangi Bay Reborn" : "The Tide Comes Back";
            if (sdgEndingQuote != null)
                sdgEndingQuote.text = endingA
                    ? "Ivan: \"You didn't just clean the reef. You stopped it getting dirty.\""
                    : "Ivan: \"We cleaned it. We didn't fix it.\"";
            if (sdgStats != null)
                sdgStats.text = $"Beach Rating: {Mathf.RoundToInt(rating)}/100 · Trash Logged: {logFound}/{logTotal} · Sea Turtle: {(turtleFreed ? "Freed" : "Unfreed")}";
            if (btnReplayMeeting != null)
                btnReplayMeeting.EnableInClassList("hidden", endingA);

            Reveal(sdgScreen, true);
            ModalUiCoordinator.Register(this, () => { HideAllModals(); onContinueWorld?.Invoke(); });
            if (swim) swim.SetLocked(this, true);
        }

        public void HideAllModals()
        {
            if (meetingScreen != null) meetingScreen.AddToClassList("hidden");
            if (sdgScreen != null) sdgScreen.AddToClassList("hidden");
            ModalUiCoordinator.Unregister(this);
            if (swim) swim.SetLocked(this, false);
        }

        void ChooseMeeting(bool fundPlan)
        {
            HideAllModals();
            var cb = meetingChoiceCallback;
            meetingChoiceCallback = null;
            cb?.Invoke(fundPlan);
        }

        void CloseMeetingForLater()
        {
            HideAllModals();
            var cb = meetingLaterCallback;
            meetingLaterCallback = null;
            cb?.Invoke();
        }
    }
}
