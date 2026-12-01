using ReefRescue.Core;
using ReefRescue.Creatures;
using ReefRescue.Reef;
using ReefRescue.TrashBeach;
using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.Player
{
    [RequireComponent(typeof(UIDocument))]
    public class GameHud : MonoBehaviour
    {
        [SerializeField] OxygenTank oxygen;
        [SerializeField] PlayerHealth health;
        [SerializeField] TrashLog trashLog;
        [SerializeField] TrashLogPanel trashLogPanel;
        [SerializeField] float lowOxygenPulseSeconds = 0.7f;
        [SerializeField] float countUpSeconds = 0.5f;
        [SerializeField] long objectiveSwapMs = 220;
        [SerializeField] long tutorialFadeMs = 300;
        [SerializeField] long chapterHoldMs = 3800;
        [SerializeField] float tutorialChipGap = 8f;
        [SerializeField] string tutorialEyebrowText = "TUTORIAL";
        [SerializeField] float tourPadding = 10f;
        [SerializeField] float tourCardGap = 26f;
        [SerializeField] string tipPreviewTitle = "Step 1 of 11 · Look Around";
        [SerializeField] string tipPreviewHint = "Your next task shows here. A glowing marker and a distance tag point the way.";
        [SerializeField] string tipPreviewKeys = "[H] Hide tips · [I] Help Book";
        [SerializeField] HudTourStep[] tourSteps =
        {
            new HudTourStep("minimap-card", "Minimap", "Shows where you are in Pelangi Bay and which way you are facing. Press [M] to open the full map."),
            new HudTourStep("vitals", "Oxygen, Health and Stamina", "Oxygen drains while you are underwater, so surface before it runs out. Health drops when sea creatures hurt you. Stamina is spent when you sprint or swim fast."),
            new HudTourStep("clean-sea", "Zone Cleanliness", "How clean the zone you are in is. Pick up trash and plant coral to bring it to 100% and heal the reef."),
            new HudTourStep("objective", "Objective", "Your current goal in the story. When it changes, a new goal appears here."),
            new HudTourStep("stash", "Coins, Dive Bag and Beach Rating", "Coins come from recycling trash. The bag shows how much trash you carry. Beach Rating shows how happy the town is with the beach."),
            new HudTourStep("trash-index-btn", "Trash Log", "Every new kind of trash you find is recorded here with where it came from. Press [Tab] to open it."),
            new HudTourStep("tutorial-card", "Tips", "Step by step tips show up here while you learn. Press [H] to hide or show them."),
            new HudTourStep("help-btn", "Help Book", "Forgot something? Press [I] at any time to open the Help Book with every control and game rule.")
        };

        List<VisualElement> hudColumns;
        VisualElement vitals;
        VisualElement oxygenFill;
        VisualElement healthFill;
        VisualElement healthIcon;
        VisualElement staminaFill;
        VisualElement cleanSeaFill;
        VisualElement ratingFill;
        VisualElement lowOxygen;
        VisualElement drownOverlay;
        VisualElement waterDripOverlay;
        VisualElement crosshair;
        VisualElement prompt;
        VisualElement objective;
        VisualElement bagItem;
        VisualElement gear;
        VisualElement armorFill;
        VisualElement tutorialCard;
        ReefRescue.Story.DialogueBox dialogueBox;
        VisualElement ivanAir;
        VisualElement ivanAirFill;
        VisualElement objectiveChecklist;
        VisualElement checklistTrashRow;
        VisualElement checklistCoralRow;
        Label checklistZone;
        Label checklistTrashBox;
        Label checklistTrashText;
        Label checklistCoralBox;
        Label checklistCoralText;
        Label oxygenValue;
        Label healthValue;
        Label staminaValue;
        Label cleanSeaZone;
        Label cleanSeaValue;
        Label money;
        Label bag;
        Label ratingValue;
        Label objectiveText;
        Label armorStatus;
        Label ivanAirValue;
        Label promptKey;
        Label promptText;
        Label warningTitle;
        Label warningSub;
        VisualElement tutorialIndicator;
        Label tutorialIndicatorArrow;
        Label tutorialIndicatorDistance;
        Label tutorialTitle;
        Label tutorialHint;
        Label tutorialKeys;
        Armor armor;
        SwimController swim;
        PlayerFeedback feedback;
        int shownOxygen = -1;
        int shownHealth = -1;
        int shownStamina = -1;
        int shownMoney = int.MinValue;
        int shownRating = int.MinValue;
        string shownWarningTitle;
        string shownWarningSub;
        int targetMoney;
        float countedMoney;
        int targetRating;
        float countedRating;
        bool bagWasFull;
        float waterDripAlpha;
        string currentObjective = string.Empty;
        (string title, string hint, string keys) tutorialShown;
        (string title, string hint, string keys) tutorialPending;
        bool tutorialHiding;
        VisualElement chapter;
        Label chapterEyebrow;
        Label chapterTitle;
        Button trashIndexBtn;
        Label trashIndexCount;
        IVisualElementScheduledItem chapterHide;
        ZoneHealth lagoonZone;
        ZoneHealth gardenZone;
        ZoneHealth dropOffZone;
        float checklistTimer;
        readonly float[] zoneCleanliness = new float[3];
        readonly List<Rect> hudCardRects = new List<Rect>(2);
        Label tutorialEyebrow;
        VisualElement hudRoot;
        VisualElement tourScreen;
        VisualElement tourRing;
        VisualElement tourCard;
        VisualElement[] tourShades;
        Label tourStep;
        Label tourTitle;
        Label tourBody;
        IVisualElementScheduledItem tourTicker;
        Action tourDone;
        int tourIndex = -1;
        int tourStartFrame;
        bool tourShowingTip;
        AudioSource sfx;
        bool warningSounded;
        bool criticalSounded;

        public bool IsTouring => tourIndex >= 0;

        public static string FormatChecklistText(string label, int current, int total, out bool complete)
        {
            var safeTotal = Mathf.Max(1, total);
            var clamped = Mathf.Clamp(current, 0, safeTotal);
            complete = clamped >= safeTotal;
            var text = $"{label} ({clamped}/{safeTotal})";
            return complete ? $"<s>{text}</s>" : text;
        }

        void OnEnable()
        {
            shownOxygen = -1;
            shownHealth = -1;
            shownStamina = -1;
            shownMoney = int.MinValue;
            shownRating = int.MinValue;
            shownWarningTitle = null;
            shownWarningSub = null;
            var root = GetComponent<UIDocument>().rootVisualElement;
            hudColumns = root.Query(className: "hud-column").ToList();
            hudRoot = root.Q("hud") ?? root;
            tutorialEyebrow = root.Q<Label>("tutorial-eyebrow");
            tourScreen = root.Q("hud-tour");
            tourRing = root.Q("tour-ring");
            tourCard = root.Q("tour-card");
            tourShades = new[] { root.Q("tour-shade-top"), root.Q("tour-shade-bottom"), root.Q("tour-shade-left"), root.Q("tour-shade-right") };
            tourStep = root.Q<Label>("tour-step");
            tourTitle = root.Q<Label>("tour-title");
            tourBody = root.Q<Label>("tour-body");
            vitals = root.Q("vitals");
            oxygenFill = root.Q("oxygen-fill");
            healthFill = root.Q("health-fill");
            healthIcon = root.Q("health-icon");
            staminaFill = root.Q("stamina-fill");
            cleanSeaFill = root.Q("clean-sea-fill");
            cleanSeaZone = root.Q<Label>("clean-sea-zone");
            cleanSeaValue = root.Q<Label>("clean-sea-value");
            ratingFill = root.Q("rating-fill");
            lowOxygen = root.Q("low-oxygen");
            drownOverlay = root.Q("drown-overlay");
            waterDripOverlay = root.Q("water-drip-overlay");
            crosshair = root.Q("crosshair");
            prompt = root.Q("prompt");
            objective = root.Q("objective");
            bagItem = root.Q("bag-item");
            gear = root.Q("gear");
            armorFill = root.Q("armor-fill");
            tutorialCard = root.Q("tutorial-card");
            ivanAir = root.Q("ivan-air");
            ivanAirFill = root.Q("ivan-air-fill");
            objectiveChecklist = root.Q("objective-checklist");
            checklistTrashRow = root.Q("checklist-trash-row");
            checklistCoralRow = root.Q("checklist-coral-row");
            checklistZone = root.Q<Label>("checklist-zone");
            checklistTrashBox = root.Q<Label>("checklist-trash-box");
            checklistTrashText = root.Q<Label>("checklist-trash-text");
            checklistCoralBox = root.Q<Label>("checklist-coral-box");
            checklistCoralText = root.Q<Label>("checklist-coral-text");
            if (checklistTrashText != null) checklistTrashText.enableRichText = true;
            if (checklistCoralText != null) checklistCoralText.enableRichText = true;
            oxygenValue = root.Q<Label>("oxygen-value");
            healthValue = root.Q<Label>("health-value");
            staminaValue = root.Q<Label>("stamina-value");
            money = root.Q<Label>("money");
            bag = root.Q<Label>("bag");
            ratingValue = root.Q<Label>("rating-value");
            objectiveText = root.Q<Label>("objective-text");
            armorStatus = root.Q<Label>("armor-status");
            ivanAirValue = root.Q<Label>("ivan-air-value");
            promptKey = root.Q<Label>("prompt-key");
            promptText = root.Q<Label>("prompt-text");
            warningTitle = root.Q<Label>("warning-title");
            warningSub = root.Q<Label>("warning-sub");
            tutorialIndicator = root.Q("tutorial-indicator");
            tutorialIndicatorArrow = root.Q<Label>("tutorial-indicator-arrow");
            tutorialIndicatorDistance = root.Q<Label>("tutorial-indicator-distance");
            tutorialTitle = root.Q<Label>("tutorial-title");
            tutorialHint = root.Q<Label>("tutorial-hint");
            tutorialKeys = root.Q<Label>("tutorial-keys");
            chapter = root.Q("chapter");
            chapterEyebrow = root.Q<Label>("chapter-eyebrow");
            chapterTitle = root.Q<Label>("chapter-title");
            trashIndexBtn = root.Q<Button>("trash-index-btn");
            trashIndexCount = root.Q<Label>("trash-index-count");
            if (trashIndexBtn != null) trashIndexBtn.clicked += OpenTrashIndex;
            if (!trashLog) trashLog = FindAnyObjectByType<TrashLog>();
            if (!trashLogPanel) trashLogPanel = FindAnyObjectByType<TrashLogPanel>();
            if (!dialogueBox) dialogueBox = FindAnyObjectByType<ReefRescue.Story.DialogueBox>();
            if (trashLog)
            {
                trashLog.Changed += RefreshTrashIndexCount;
                trashLog.Discovered += OnTrashDiscovered;
            }
            RefreshTrashIndexCount();
            SetFill(ratingFill, 0f);
            ShowObjective(currentObjective);

            GameEvents.MoneyChanged += ShowMoney;
            GameEvents.BagChanged += ShowBag;
            GameEvents.PromptChanged += ShowPrompt;
            GameEvents.BeachRatingChanged += ShowBeachRating;
            GameEvents.ObjectiveChanged += ShowObjective;
            GameEvents.ZoneHealthChanged += OnZoneHealthChanged;
            if (health) health.Damaged += ShowDamage;

            if (health)
            {
                armor = health.GetComponent<Armor>();
                swim = health.GetComponent<SwimController>();
                feedback = health.GetComponent<PlayerFeedback>();
            }
            if (swim) swim.WaterSplashed += OnWaterSplashed;
            if (armor)
            {
                armor.Changed += ShowArmor;
                armor.Blocked += ShowArmorBlock;
                ShowArmor();
            }
        }

        void OnDisable()
        {
            GameEvents.MoneyChanged -= ShowMoney;
            GameEvents.BagChanged -= ShowBag;
            GameEvents.PromptChanged -= ShowPrompt;
            GameEvents.BeachRatingChanged -= ShowBeachRating;
            GameEvents.ObjectiveChanged -= ShowObjective;
            GameEvents.ZoneHealthChanged -= OnZoneHealthChanged;
            if (health) health.Damaged -= ShowDamage;
            if (swim) swim.WaterSplashed -= OnWaterSplashed;
            if (armor)
            {
                armor.Changed -= ShowArmor;
                armor.Blocked -= ShowArmorBlock;
            }
            if (trashIndexBtn != null) trashIndexBtn.clicked -= OpenTrashIndex;
            if (trashLog)
            {
                trashLog.Changed -= RefreshTrashIndexCount;
                trashLog.Discovered -= OnTrashDiscovered;
            }
        }

        void OpenTrashIndex()
        {
            if (!trashLogPanel) trashLogPanel = FindAnyObjectByType<TrashLogPanel>();
            trashLogPanel?.Toggle();
        }

        void OnTrashDiscovered(TrashType _, int __) => RefreshTrashIndexCount();

        void RefreshTrashIndexCount()
        {
            if (trashIndexCount == null) return;
            if (!trashLog) trashLog = FindAnyObjectByType<TrashLog>();
            trashIndexCount.text = trashLog ? $"{trashLog.FoundCount}/{trashLog.TotalCount}" : "0/15";
        }

        void OnWaterSplashed(bool enteredWater)
        {
            if (!enteredWater) waterDripAlpha = 0.85f;
        }

        void PlaySfx(AudioClip clip)
        {
            if (!sfx) sfx = GetComponentInParent<AudioSource>();
            if (sfx && clip) sfx.PlayOneShot(clip, GameAudioSettings.ScaleSfx(1f));
        }

        public void ShowChapter(string eyebrow, string title)
        {
            PlaySfx(UiSounds.Chapter);
            if (chapter == null) return;
            if (chapterEyebrow != null) chapterEyebrow.text = eyebrow;
            if (chapterTitle != null) chapterTitle.text = title;
            chapterHide?.Pause();
            chapter.RemoveFromClassList("show");
            chapter.schedule.Execute(() => chapter.AddToClassList("show")).StartingIn(16);
            chapterHide = chapter.schedule.Execute(() => chapter.RemoveFromClassList("show")).StartingIn(chapterHoldMs);
        }

        public void ShowTutorial(string title, string hint, string keys, string eyebrow = null)
        {
            if (tutorialCard == null) return;
            if (tutorialEyebrow != null) tutorialEyebrow.text = string.IsNullOrEmpty(eyebrow) ? tutorialEyebrowText : eyebrow;
            var next = (title, hint, keys);
            if (!IsTouring && !string.IsNullOrEmpty(title) && title != tutorialPending.title) PlaySfx(UiSounds.TutorialStep);
            tutorialHiding = false;
            if (tutorialCard.ClassListContains("hidden"))
            {
                SetTutorialText(next);
                tutorialCard.RemoveFromClassList("hidden");
                tutorialCard.schedule.Execute(() => tutorialCard.EnableInClassList("tutorial-in", !tutorialHiding)).StartingIn(16);
                return;
            }
            tutorialCard.AddToClassList("tutorial-in");
            tutorialPending = next;
            if (next == tutorialShown || tutorialCard.ClassListContains("tutorial-swap")) return;
            tutorialCard.AddToClassList("tutorial-swap");
            tutorialCard.schedule.Execute(() =>
            {
                SetTutorialText(tutorialPending);
                tutorialCard.RemoveFromClassList("tutorial-swap");
            }).StartingIn(tutorialFadeMs);
        }

        void SetTutorialText((string title, string hint, string keys) text)
        {
            tutorialShown = text;
            tutorialPending = text;
            if (tutorialTitle != null) tutorialTitle.text = text.title;
            if (tutorialHint != null) tutorialHint.text = text.hint;
            if (tutorialKeys != null)
            {
                tutorialKeys.text = text.keys;
                tutorialKeys.EnableInClassList("hidden", string.IsNullOrEmpty(text.keys));
            }
        }

        public void ShowTutorialIndicator(Vector2 viewport, bool offscreen, float distance, float opacity)
        {
            if (tutorialIndicator == null) return;
            if (opacity <= 0f)
            {
                HideTutorialIndicator();
                return;
            }

            tutorialIndicator.RemoveFromClassList("hidden");
            tutorialIndicator.style.opacity = opacity;
            if (tutorialIndicatorDistance != null)
                tutorialIndicatorDistance.text = $"{Mathf.RoundToInt(distance)} m";
            var parent = tutorialIndicator.parent.layout;
            if (tutorialIndicatorArrow != null)
            {
                tutorialIndicatorArrow.EnableInClassList("hidden", !offscreen);
                var offset = new Vector2((viewport.x - 0.5f) * parent.width, (viewport.y - 0.5f) * parent.height);
                tutorialIndicatorArrow.style.rotate = new Rotate(Mathf.Atan2(offset.x, offset.y) * Mathf.Rad2Deg);
            }

            var chip = tutorialIndicator.layout;
            var chipSize = new Vector2(
                float.IsNaN(chip.width) || chip.width <= 0f ? 64f : chip.width,
                float.IsNaN(chip.height) || chip.height <= 0f ? 24f : chip.height);
            var centre = new Vector2(viewport.x * parent.width, (1f - viewport.y) * parent.height);
            if (!offscreen) centre.y -= chipSize.y * 0.9f;
            hudCardRects.Clear();
            foreach (var column in hudColumns)
                if (column.resolvedStyle.display != DisplayStyle.None && !column.ClassListContains("cinematic"))
                    hudCardRects.Add(column.layout);
            if (tutorialCard != null && !tutorialCard.ClassListContains("hidden"))
                hudCardRects.Add(tutorialCard.layout);
            centre = KeepChipClear(centre, chipSize, hudCardRects, new Vector2(parent.width, parent.height), tutorialChipGap);
            tutorialIndicator.style.left = centre.x;
            tutorialIndicator.style.top = centre.y;
        }

        public static Vector2 KeepChipClear(Vector2 centre, Vector2 chipSize, IReadOnlyList<Rect> blocked, Vector2 screen, float gap)
        {
            var half = chipSize * 0.5f + Vector2.one * gap;
            for (var i = 0; i < blocked.Count; i++)
            {
                var r = blocked[i];
                if (centre.x <= r.xMin - half.x || centre.x >= r.xMax + half.x || centre.y <= r.yMin - half.y || centre.y >= r.yMax + half.y) continue;
                centre.x = r.center.x < screen.x * 0.5f ? r.xMax + half.x : r.xMin - half.x;
            }
            centre.x = Mathf.Clamp(centre.x, half.x, Mathf.Max(half.x, screen.x - half.x));
            centre.y = Mathf.Clamp(centre.y, half.y, Mathf.Max(half.y, screen.y - half.y));
            return centre;
        }

        public void HideTutorialIndicator() => tutorialIndicator?.AddToClassList("hidden");

        public void HideTutorial()
        {
            if (tutorialCard != null && !tutorialHiding && !tutorialCard.ClassListContains("hidden"))
            {
                tutorialHiding = true;
                tutorialCard.RemoveFromClassList("tutorial-in");
                tutorialCard.schedule.Execute(() =>
                {
                    if (!tutorialHiding) return;
                    tutorialCard.AddToClassList("hidden");
                    tutorialCard.RemoveFromClassList("tutorial-swap");
                }).StartingIn(tutorialFadeMs + 120);
            }
            HideTutorialIndicator();
        }

        public void PlayHudTour(Action done)
        {
            if (tourScreen == null || tourSteps == null || tourSteps.Length == 0)
            {
                done?.Invoke();
                return;
            }
            tourDone = done;
            tourIndex = 0;
            tourStartFrame = Time.frameCount;
            tourScreen.RemoveFromClassList("hidden");
            tourScreen.schedule.Execute(() => tourScreen.EnableInClassList("open", IsTouring)).StartingIn(16);
            ShowTourStep();
            tourTicker ??= tourScreen.schedule.Execute(PlaceTour).Every(16);
            tourTicker.Resume();
        }

        public void AdvanceHudTour()
        {
            if (!IsTouring) return;
            tourIndex++;
            PlaySfx(UiSounds.TourNext);
            if (tourIndex >= tourSteps.Length) EndHudTour();
            else ShowTourStep();
        }

        public void EndHudTour()
        {
            if (!IsTouring) return;
            tourIndex = -1;
            tourTicker?.Pause();
            tourScreen.RemoveFromClassList("open");
            tourScreen.schedule.Execute(() =>
            {
                if (!IsTouring) tourScreen.AddToClassList("hidden");
            }).StartingIn(350);
            if (tourShowingTip) HideTutorial();
            tourShowingTip = false;
            var done = tourDone;
            tourDone = null;
            done?.Invoke();
        }

        void TickTourInput()
        {
            if (!IsTouring || Time.timeScale <= 0f || Time.frameCount <= tourStartFrame + 1) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.backspaceKey.wasPressedThisFrame) EndHudTour();
            else if ((keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) ||
                     (mouse != null && mouse.leftButton.wasPressedThisFrame))
                AdvanceHudTour();
        }

        void ShowTourStep()
        {
            var step = tourSteps[tourIndex];
            if (tourStep != null) tourStep.text = $"{tourIndex + 1} / {tourSteps.Length}";
            if (tourTitle != null) tourTitle.text = step.title;
            if (tourBody != null) tourBody.text = step.body;
            var wantsTip = step.target == "tutorial-card";
            if (wantsTip) ShowTutorial(tipPreviewTitle, tipPreviewHint, tipPreviewKeys);
            else if (tourShowingTip) HideTutorial();
            tourShowingTip = wantsTip;
            if (tourCard == null) return;
            tourCard.RemoveFromClassList("tour-in");
            tourCard.schedule.Execute(() => tourCard.EnableInClassList("tour-in", IsTouring)).StartingIn(30);
            PlaceTour();
        }

        void PlaceTour()
        {
            if (!IsTouring || tourScreen == null) return;
            var screenRect = tourScreen.worldBound;
            var screen = new Vector2(screenRect.width, screenRect.height);
            if (float.IsNaN(screen.x) || screen.x <= 1f) return;
            var step = tourSteps[tourIndex];
            var target = string.IsNullOrEmpty(step.target) ? null : hudRoot.Q(step.target) ?? hudRoot.Q(className: step.target);
            var bound = target?.worldBound ?? Rect.zero;
            var hasHole = target != null && !float.IsNaN(bound.width) && bound.width > 1f && target.resolvedStyle.display != DisplayStyle.None;
            var hole = hasHole
                ? new Rect(bound.x - screenRect.x - tourPadding, bound.y - screenRect.y - tourPadding, bound.width + tourPadding * 2f, bound.height + tourPadding * 2f)
                : new Rect(screen.x * 0.5f, screen.y * 0.5f, 0f, 0f);
            SetBox(tourShades[0], 0f, 0f, screen.x, hole.yMin);
            SetBox(tourShades[1], 0f, hole.yMax, screen.x, screen.y - hole.yMax);
            SetBox(tourShades[2], 0f, hole.yMin, hole.xMin, hole.height);
            SetBox(tourShades[3], hole.xMax, hole.yMin, screen.x - hole.xMax, hole.height);
            if (tourRing != null)
            {
                tourRing.EnableInClassList("hidden", !hasHole);
                SetBox(tourRing, hole.x, hole.y, hole.width, hole.height);
                var pulse = 1f + Mathf.Sin(Time.realtimeSinceStartup * 4f) * 0.015f;
                tourRing.style.scale = new Scale(new Vector3(pulse, pulse, 1f));
            }
            if (tourCard == null) return;
            var cardSize = new Vector2(tourCard.resolvedStyle.width, tourCard.resolvedStyle.height);
            if (float.IsNaN(cardSize.x) || cardSize.x <= 1f) cardSize = new Vector2(460f, 220f);
            var at = TourCardPosition(hasHole ? hole : (Rect?)null, cardSize, screen, tourCardGap);
            tourCard.style.left = at.x;
            tourCard.style.top = at.y;
        }

        static void SetBox(VisualElement box, float x, float y, float width, float height)
        {
            if (box == null) return;
            box.style.left = x;
            box.style.top = y;
            box.style.width = Mathf.Max(0f, width);
            box.style.height = Mathf.Max(0f, height);
        }

        public static Vector2 TourCardPosition(Rect? hole, Vector2 card, Vector2 screen, float gap)
        {
            var maxX = Mathf.Max(gap, screen.x - card.x - gap);
            var maxY = Mathf.Max(gap, screen.y - card.y - gap);
            if (!hole.HasValue) return new Vector2((screen.x - card.x) * 0.5f, (screen.y - card.y) * 0.5f);
            var h = hole.Value;
            var y = Mathf.Clamp(h.yMin, gap, maxY);
            if (h.center.x < screen.x * 0.5f && h.xMax + gap + card.x <= screen.x - gap) return new Vector2(h.xMax + gap, y);
            if (h.center.x >= screen.x * 0.5f && h.xMin - gap - card.x >= gap) return new Vector2(h.xMin - gap - card.x, y);
            var x = Mathf.Clamp(h.center.x - card.x * 0.5f, gap, maxX);
            return h.yMin - gap - card.y >= gap ? new Vector2(x, h.yMin - gap - card.y) : new Vector2(x, Mathf.Clamp(h.yMax + gap, gap, maxY));
        }

        public void SetIvanAir(bool visible, float normalized)
        {
            if (ivanAir == null) return;
            ivanAir.EnableInClassList("hidden", !visible);
            if (!visible) return;
            if (ivanAirFill != null) SetFill(ivanAirFill, normalized);
            if (ivanAirValue != null) ivanAirValue.text = $"{Mathf.RoundToInt(FillPercent(normalized))}%";
        }

        void Update()
        {
            TickTourInput();
            if (oxygen && oxygenFill != null)
            {
                SetFill(oxygenFill, oxygen.Normalized);
                ShowPercent(oxygenValue, oxygen.Normalized, ref shownOxygen);
            }
            if (health && healthFill != null)
            {
                SetFill(healthFill, health.Normalized);
                ShowPercent(healthValue, health.Normalized, ref shownHealth);
            }
            if (swim && staminaFill != null)
            {
                SetFill(staminaFill, swim.StaminaNormalized);
                ShowPercent(staminaValue, swim.StaminaNormalized, ref shownStamina);
                staminaFill.EnableInClassList("exhausted", swim.IsExhausted);
            }

            foreach (var column in hudColumns)
                column.EnableInClassList("cinematic", CutsceneState.IsHudHidden);

            var showWarnings = !CutsceneState.IsActive;
            var low = showWarnings && oxygen ? oxygen.LowAmount : 0f;
            var critical = showWarnings && oxygen && oxygen.Normalized < 0.15f;
            var pulsePeriod = lowOxygenPulseSeconds;
            var beat = Mathf.Repeat(Time.unscaledTime, pulsePeriod) < pulsePeriod * 0.5f;

            var lowHealth = showWarnings && health && health.IsLow;
            var warn = low > 0f || lowHealth;
            if (warn && !warningSounded) PlaySfx(PlayerSounds.LowOxygen);
            if (critical && !criticalSounded) PlaySfx(PlayerSounds.LowOxygen);
            warningSounded = warn;
            criticalSounded = critical;
            tutorialCard?.EnableInClassList("tutorial-muted", warn || (dialogueBox && dialogueBox.IsOpen));
            if (lowOxygen != null)
            {
                lowOxygen.EnableInClassList("show", warn);
                lowOxygen.EnableInClassList("drowning", critical);
            }
            var (title, sub) = WarningText(critical, lowHealth);
            if (warningTitle != null && title != shownWarningTitle)
            {
                shownWarningTitle = title;
                warningTitle.text = title;
            }
            if (warningSub != null && sub != shownWarningSub)
            {
                shownWarningSub = sub;
                warningSub.text = sub;
            }

            if (oxygenFill != null) oxygenFill.EnableInClassList("low", low > 0f);
            if (healthIcon != null && health)
                healthIcon.EnableInClassList("beat", lowHealth && beat);

            if (drownOverlay != null)
            {
                var drown = feedback ? feedback.DrowningPulseAmount : low;
                var hitAlpha = feedback ? feedback.DamageFlashAmount * 0.36f : 0f;
                drownOverlay.style.backgroundColor = DrownOverlayColor(drown);
                drownOverlay.style.opacity = showWarnings ? Mathf.Clamp01(Mathf.Max(drown * 0.62f, hitAlpha)) : 0f;
            }

            if (waterDripOverlay != null)
            {
                waterDripAlpha = Mathf.MoveTowards(waterDripAlpha, 0f, Time.deltaTime * 0.95f);
                waterDripOverlay.style.opacity = waterDripAlpha * 0.28f;
            }

            countedMoney = CountTowards(countedMoney, targetMoney, Time.unscaledDeltaTime, countUpSeconds);
            var displayMoney = Mathf.RoundToInt(countedMoney);
            if (money != null && displayMoney != shownMoney)
            {
                shownMoney = displayMoney;
                money.text = MoneyText(displayMoney);
            }
            countedRating = CountTowards(countedRating, targetRating, Time.unscaledDeltaTime, countUpSeconds);
            var displayRating = Mathf.RoundToInt(countedRating);
            if (ratingValue != null && displayRating != shownRating)
            {
                shownRating = displayRating;
                ratingValue.text = RatingText(displayRating);
            }

            checklistTimer -= Time.unscaledDeltaTime;
            if (checklistTimer <= 0f)
            {
                checklistTimer = 0.25f;
                FindZones();
                RefreshObjectiveChecklist();
                RefreshCleanSea();
            }
        }

        void FindZones()
        {
            if (lagoonZone || gardenZone || dropOffZone) return;
            foreach (var zh in FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include))
            {
                if (zh.Zone == ZoneId.Lagoon) lagoonZone = zh;
                else if (zh.Zone == ZoneId.CoralGarden) gardenZone = zh;
                else if (zh.Zone == ZoneId.DropOff) dropOffZone = zh;
                zoneCleanliness[(int)zh.Zone] = zh.Value;
            }
        }

        void OnZoneHealthChanged(ZoneId zone, float value) => zoneCleanliness[(int)zone] = value;

        void RefreshCleanSea()
        {
            if (cleanSeaFill == null) return;
            var zone = ZoneAt(swim ? swim.transform.position.z : 0f);
            var value = zoneCleanliness[(int)zone];
            if (cleanSeaZone != null) cleanSeaZone.text = ZoneTitle(zone);
            if (cleanSeaValue != null) cleanSeaValue.text = CleanlinessText(value);
            SetFill(cleanSeaFill, value);
        }

        void RefreshObjectiveChecklist()
        {
            if (objectiveChecklist == null) return;
            var activeZone = PickChecklistZone();
            if (!activeZone || activeZone.Value >= 0.999f)
            {
                objectiveChecklist.AddToClassList("hidden");
                return;
            }

            objectiveChecklist.RemoveFromClassList("hidden");
            if (checklistZone != null)
            {
                checklistZone.text = ZoneTitle(activeZone.Zone);
            }

            if (checklistTrashText != null && checklistTrashBox != null && checklistTrashRow != null)
            {
                var txt = FormatChecklistText("Collect trash", activeZone.TrashCollectedCount, activeZone.TrashRequiredToHeal, out var trashDone);
                checklistTrashText.text = txt;
                checklistTrashBox.text = trashDone ? "✓" : "☐";
                checklistTrashRow.EnableInClassList("done", trashDone);
            }

            if (checklistCoralText != null && checklistCoralBox != null && checklistCoralRow != null)
            {
                var txt = FormatChecklistText("Plant coral", activeZone.PlantedCount, activeZone.TotalPlantSpots, out var coralDone);
                checklistCoralText.text = txt;
                checklistCoralBox.text = coralDone ? "✓" : "☐";
                checklistCoralRow.EnableInClassList("done", coralDone);
            }
        }

        ZoneHealth PickChecklistZone()
        {
            var here = ZoneAt(swim ? swim.transform.position.z : 0f);
            if (here == ZoneId.DropOff && dropOffZone && dropOffZone.Value < 0.999f) return dropOffZone;
            if (here == ZoneId.CoralGarden && gardenZone && gardenZone.Value < 0.999f) return gardenZone;
            if (lagoonZone && lagoonZone.Value < 0.999f) return lagoonZone;
            if (gardenZone && gardenZone.Value < 0.999f) return gardenZone;
            if (dropOffZone && dropOffZone.Value < 0.999f) return dropOffZone;
            return null;
        }

        void ShowMoney(int amount)
        {
            targetMoney = amount;
            if (money != null) Bump(money, amount >= Mathf.RoundToInt(countedMoney) ? "gain" : "spend");
        }

        void ShowBag(int count, int capacity)
        {
            if (bag != null) bag.text = BagText(count, capacity);
            var full = IsBagFull(count, capacity);
            if (bagItem != null) bagItem.EnableInClassList("full", full);
            if (full && !bagWasFull && bagItem != null) Shake(bagItem);
            else if (bag != null) Bump(bag, "gain");
            bagWasFull = full;
        }

        void ShowBeachRating(float rating)
        {
            targetRating = Mathf.RoundToInt(rating);
            SetFill(ratingFill, rating / GameEvents.MaxBeachRating);
        }

        void ShowObjective(string text)
        {
            if (objective == null) return;
            var next = text ?? string.Empty;
            var changed = next != currentObjective;
            currentObjective = next;
            if (changed && !string.IsNullOrEmpty(next)) PlaySfx(UiSounds.Objective);
            if (string.IsNullOrEmpty(next))
            {
                objective.RemoveFromClassList("show");
                return;
            }
            if (!changed || !objective.ClassListContains("show"))
            {
                if (objectiveText != null) objectiveText.text = next;
                objective.AddToClassList("show");
                Flash(objective);
                return;
            }
            objective.AddToClassList("swap");
            objective.schedule.Execute(() =>
            {
                if (objectiveText != null) objectiveText.text = currentObjective;
                objective.RemoveFromClassList("swap");
                Flash(objective);
            }).StartingIn(objectiveSwapMs);
        }

        void ShowArmor()
        {
            if (!armor) return;
            if (gear != null)
            {
                gear.EnableInClassList("hidden", !armor.IsOwned);
                gear.EnableInClassList("broken", armor.IsBroken);
            }
            if (armorStatus != null) armorStatus.text = armor.IsBroken ? "Broken" : "Equipped";
            SetFill(armorFill, armor.Normalized);
        }

        void ShowArmorBlock(float damage)
        {
            if (gear != null) Shake(gear);
        }

        void ShowPrompt(string text)
        {
            var (key, label) = SplitPrompt(text);
            var visible = !string.IsNullOrEmpty(label);
            if (visible)
            {
                if (promptKey != null)
                {
                    promptKey.text = key;
                    promptKey.EnableInClassList("hidden", string.IsNullOrEmpty(key));
                }
                if (promptText != null) promptText.text = label;
            }
            if (prompt != null) prompt.EnableInClassList("show", visible);
            if (crosshair != null) crosshair.EnableInClassList("aim", visible);
        }

        void ShowDamage(float amount)
        {
            if (vitals != null)
            {
                vitals.AddToClassList("hurt");
                Shake(vitals);
                vitals.schedule.Execute(() => vitals.RemoveFromClassList("hurt")).StartingIn(400);
            }
            if (healthFill != null)
            {
                healthFill.AddToClassList("flash");
                healthFill.schedule.Execute(() => healthFill.RemoveFromClassList("flash")).StartingIn(160);
            }
        }

        static void Bump(VisualElement element, string tone)
        {
            if (element == null) return;
            element.AddToClassList("bump");
            element.AddToClassList(tone);
            element.schedule.Execute(() => element.RemoveFromClassList("bump")).StartingIn(150);
            element.schedule.Execute(() => element.RemoveFromClassList(tone)).StartingIn(500);
        }

        static void Shake(VisualElement element)
        {
            if (element == null) return;
            element.AddToClassList("shake");
            element.schedule.Execute(() => element.RemoveFromClassList("shake")).StartingIn(90);
            element.schedule.Execute(() => element.AddToClassList("shake-back")).StartingIn(90);
            element.schedule.Execute(() => element.RemoveFromClassList("shake-back")).StartingIn(180);
        }

        static void Flash(VisualElement element)
        {
            if (element == null) return;
            element.AddToClassList("fresh");
            element.schedule.Execute(() => element.RemoveFromClassList("fresh")).StartingIn(700);
        }

        static void ShowPercent(Label label, float normalized, ref int shown)
        {
            if (label == null) return;
            var percent = Mathf.RoundToInt(FillPercent(normalized));
            if (percent == shown) return;
            shown = percent;
            label.text = $"{percent}%";
        }

        static void SetFill(VisualElement fill, float normalized)
        {
            if (fill == null) return;
            fill.style.width = Length.Percent(FillPercent(normalized));
        }

        public static Color DrownOverlayColor(float drown) =>
            Color.Lerp(new Color(0.55f, 0.03f, 0.07f), new Color(0.12f, 0f, 0.02f), Mathf.Clamp01(drown));

        public static (string title, string sub) WarningText(bool drowning, bool lowHealth)
        {
            if (drowning) return ("DROWNING!", "SURFACE NOW, OUT OF AIR");
            if (lowHealth) return ("Low health", "Stay clear of stings and spikes");
            return ("Low oxygen", "Swim to the surface");
        }

        public static ZoneId ZoneAt(float z)
        {
            if (z >= 192f) return ZoneId.DropOff;
            if (z > 108f) return ZoneId.CoralGarden;
            return ZoneId.Lagoon;
        }

        public static string ZoneTitle(ZoneId zone) => zone switch
        {
            ZoneId.Lagoon => "ZONE 1 · LAGOON",
            ZoneId.CoralGarden => "ZONE 2 · CORAL GARDEN",
            _ => "ZONE 3 · DROP-OFF"
        };

        public static string CleanlinessText(float normalized) => $"{Mathf.RoundToInt(FillPercent(normalized))}% clean";

        public static float FillPercent(float normalized) => Mathf.Clamp01(normalized) * 100f;

        public static string MoneyText(int amount) => Mathf.Max(0, amount).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        public static string BagText(int count, int capacity) => $"{count}/{capacity}";

        public static string RatingText(int rating) => $"{Mathf.Clamp(rating, 0, (int)GameEvents.MaxBeachRating)}/{(int)GameEvents.MaxBeachRating}";

        public static bool IsBagFull(int count, int capacity) => capacity > 0 && count >= capacity;

        public static float CountTowards(float shown, int target, float deltaTime, float seconds)
        {
            if (seconds <= 0f) return target;
            var speed = Mathf.Max(Mathf.Abs(target - shown) / seconds, 20f);
            return Mathf.MoveTowards(shown, target, speed * deltaTime);
        }

        public static (string key, string text) SplitPrompt(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt)) return (string.Empty, string.Empty);
            var trimmed = prompt.Trim();
            var close = trimmed.IndexOf(']');
            if (trimmed[0] != '[' || close < 2) return (string.Empty, trimmed);
            return (trimmed.Substring(1, close - 1).Trim(), trimmed.Substring(close + 1).Trim());
        }
    }
}
