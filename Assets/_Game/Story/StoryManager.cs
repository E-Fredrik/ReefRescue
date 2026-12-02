using System.Collections;
using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Creatures;
using ReefRescue.Player;
using ReefRescue.Reef;
using ReefRescue.Townsfolk;
using ReefRescue.TrashBeach;
using UnityEngine;

namespace ReefRescue.Story
{
    public class StoryManager : MonoBehaviour
    {
        const string BuSari = "Bu Sari";
        const string PakDarto = "Pak Darto";

        [Header("Core Systems")]
        [SerializeField] private StoryTuning tuning;
        [SerializeField] private StoryScript script;
        [SerializeField] private SwimController swim;
        [SerializeField] private DiverTools diverTools;
        [SerializeField] private Wallet wallet;
        [SerializeField] private TrashLog trashLog;
        [SerializeField] private BeachRating beachRating;
        [SerializeField] private ReefProgressTracker reefTracker;
        [SerializeField] private GameAudioManager audioManager;
        [SerializeField] private GameMenus menus;
        [SerializeField] private GameHud hud;
        [SerializeField] private DialogueBox dialogue;
        [SerializeField] private StoryOverlaysUi overlays;
        [SerializeField] private ChapterOneStory chapterOne;
        [SerializeField] private StoryCutsceneCamera cutsceneCamera;
        [SerializeField] private MainMenuHeroCamera heroCamera;

        [Header("World & Characters")]
        [SerializeField] private ZoneHealth lagoonZone;
        [SerializeField] private ZoneHealth gardenZone;
        [SerializeField] private ZoneHealth dropOffZone;
        [SerializeField] private ZoneHealedSequence lagoonHealedSequence;
        [SerializeField] private ZoneHealedSequence gardenHealedSequence;
        [SerializeField] private ZoneHealedSequence dropOffHealedSequence;
        [SerializeField] private StormDrain stormDrain;
        [SerializeField] private GameObject drainSetbackTrashRoot;
        [SerializeField] private TrappedIvan trappedIvan;
        [SerializeField] private TrappedSeaTurtle trappedTurtle;
        [SerializeField] private PelangiPlanProps pelangiProps;
        [SerializeField] private BeachTouristCrowd touristCrowd;
        [SerializeField] private EndingFlyover endingFlyover;
        [SerializeField] private Transform towerSpawnPoint;

        [Header("Speakers")]
        [SerializeField] private Transform ivanTransform;
        [SerializeField] private Transform buSariTransform;
        [SerializeField] private Transform pakDartoTransform;
        [SerializeField] private Transform pakHadiTransform;
        [SerializeField] private Texture2D ivanPortrait;
        [SerializeField] private Texture2D buSariPortrait;
        [SerializeField] private Texture2D pakDartoPortrait;
        [SerializeField] private Texture2D pakHadiPortrait;

        readonly object openingKey = new object();
        readonly object rainNightKey = new object();
        readonly object chapter3Key = new object();
        readonly object ivanRetryKey = new object();
        readonly object ivanFreedKey = new object();
        readonly object townConversationKey = new object();
        readonly object meetingKey = new object();
        readonly object endingKey = new object();
        readonly HashSet<object> running = new HashSet<object>();
        readonly List<DialogueLine> runtimeLines = new List<DialogueLine>();
        bool turtleFreed;
        bool ivanThanked;
        float restoredIvanAir;
        int endingChoice;

        public StoryChapter CurrentChapter { get; private set; } = StoryChapter.Prologue;
        public StoryStep PendingTransition { get; private set; }
        public StoryStep CurrentStep { get; private set; } = StoryStep.None;
        public event System.Action<StoryStep> StepStarted;
        public StoryScript Script => script;
        public bool RainNightDone => CurrentChapter >= StoryChapter.Chapter2_WhereItComesFrom;
        public bool TurtleFreed => turtleFreed;
        public int EndingChoice => endingChoice;
        public bool SariSceneHeard { get; private set; }
        public bool DartoSceneHeard { get; private set; }
        public bool IsLagoonHealed => IsHealed(lagoonZone);
        public bool IsSequenceRunning => running.Count > 0;
        public bool IvanTrapped => trappedIvan && trappedIvan.IsActive && !trappedIvan.IsFreed;
        public float IvanAirRemaining => IvanTrapped ? trappedIvan.AirRemaining : 0f;
        public ZoneId? ZoneToHeal => NextZoneToHeal(IsHealed(dropOffZone), IsLagoonHealed, IsHealed(gardenZone));
        public string ZoneToHealName => ZoneName(ZoneToHeal ?? ZoneId.DropOff);
        public Transform SariTransform => buSariTransform;
        public Transform DartoTransform => pakDartoTransform;

        bool IvanFreed => !trappedIvan || trappedIvan.IsFreed;
        bool AllZonesHealed => reefTracker ? reefTracker.AreAllZonesHealed : IsHealed(lagoonZone) && IsHealed(gardenZone) && IsHealed(dropOffZone);

        static bool IsHealed(ZoneHealth zone) => zone && zone.Value >= 0.999f;

        public static ZoneId? NextZoneToHeal(bool dropOffHealed, bool lagoonHealed, bool gardenHealed)
        {
            if (!dropOffHealed) return ZoneId.DropOff;
            if (!lagoonHealed) return ZoneId.Lagoon;
            if (!gardenHealed) return ZoneId.CoralGarden;
            return null;
        }

        public static string ZoneName(ZoneId zone) => zone switch
        {
            ZoneId.Lagoon => "Shallow Lagoon",
            ZoneId.CoralGarden => "Coral Garden",
            _ => "Deep Drop-Off"
        };

        public static bool CanFundPlan(float beachRatingValue, int coins, float minRating, int cost) =>
            beachRatingValue >= minRating && coins >= cost;

        public static StoryChapter EvaluateNextChapter(StoryChapter current, bool lagoonHealed, bool gardenHealed, bool allZonesHealed, bool ivanFreed)
        {
            if (current == StoryChapter.Prologue) return current;
            if (current < StoryChapter.Chapter2_WhereItComesFrom)
                return lagoonHealed ? StoryChapter.Chapter2_WhereItComesFrom : current;
            if (current < StoryChapter.Chapter3_TheGhostNet)
                return gardenHealed ? StoryChapter.Chapter3_TheGhostNet : current;
            if (current < StoryChapter.TownMeetingReady)
                return ivanFreed && allZonesHealed ? StoryChapter.TownMeetingReady : current;
            return current;
        }

        public static bool IsZoneOpen(ZoneId zone, StoryChapter chapter, bool sariHeard, bool dartoHeard, int stormTrashLeft = 0) => zone switch
        {
            ZoneId.Lagoon => true,
            ZoneId.CoralGarden => chapter >= StoryChapter.Chapter3_TheGhostNet || (chapter >= StoryChapter.Chapter2_WhereItComesFrom && sariHeard && dartoHeard && stormTrashLeft <= 0),
            _ => chapter >= StoryChapter.Chapter3_TheGhostNet
        };

        public bool IsZoneOpen(ZoneId zone) => IsZoneOpen(zone, CurrentChapter, SariSceneHeard, DartoSceneHeard, StormTrashLeft);

        public bool TownTalksPending => CurrentChapter == StoryChapter.Chapter2_WhereItComesFrom && !(SariSceneHeard && DartoSceneHeard);

        public bool StormCleanupPending => CurrentChapter == StoryChapter.Chapter2_WhereItComesFrom && StormTrashLeft > 0;

        public int StormTrashLeft
        {
            get
            {
                if (!RainNightDone || !drainSetbackTrashRoot || !drainSetbackTrashRoot.activeSelf) return 0;
                stormTrash ??= drainSetbackTrashRoot.GetComponentsInChildren<TrashItem>(true);
                var left = 0;
                foreach (var item in stormTrash)
                    if (item && item.gameObject.activeSelf) left++;
                return left;
            }
        }

        TrashItem[] stormTrash;

        public static StoryChapter RestoredChapter(int savedChapter, bool savedRainNightDone)
        {
            var chapter = (StoryChapter)Mathf.Clamp(savedChapter, 0, (int)StoryChapter.EndingComplete);
            return savedRainNightDone && chapter < StoryChapter.Chapter2_WhereItComesFrom ? StoryChapter.Chapter2_WhereItComesFrom : chapter;
        }

#if UNITY_EDITOR
        void Reset()
        {
            script = UnityEditor.AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/_Game/Story/Data/SO_StoryScript.asset");
        }
#endif

        void Awake()
        {
            if (drainSetbackTrashRoot) drainSetbackTrashRoot.SetActive(false);
            if (!diverTools && swim) diverTools = swim.GetComponent<DiverTools>();
            if (!cutsceneCamera) cutsceneCamera = FindFirstObjectByType<StoryCutsceneCamera>(FindObjectsInactive.Include);
            if (!heroCamera) heroCamera = FindFirstObjectByType<MainMenuHeroCamera>(FindObjectsInactive.Include);
        }

        void OnEnable()
        {
            GameEvents.ChapterStarted += OnChapterEvent;
            GameEvents.ZoneHealed += OnZoneHealed;
            GameEvents.TrashRemoved += OnTrashRemoved;
            GameEvents.AllZonesHealed += OnAllZonesHealed;
            GameEvents.TurtleFreed += OnTurtleFreed;
            if (trappedIvan)
            {
                trappedIvan.Freed += OnIvanFreed;
                trappedIvan.AirDepleted += OnIvanAirDepleted;
            }
        }

        void OnDisable()
        {
            AbortActiveSequencesForMenu();
            GameEvents.ChapterStarted -= OnChapterEvent;
            GameEvents.ZoneHealed -= OnZoneHealed;
            GameEvents.TrashRemoved -= OnTrashRemoved;
            GameEvents.AllZonesHealed -= OnAllZonesHealed;
            GameEvents.TurtleFreed -= OnTurtleFreed;
            if (trappedIvan)
            {
                trappedIvan.Freed -= OnIvanFreed;
                trappedIvan.AirDepleted -= OnIvanAirDepleted;
            }
        }

        void OnDestroy()
        {
            foreach (var line in runtimeLines)
                if (line) Destroy(line);
            runtimeLines.Clear();
        }

        void Start()
        {
            if (hud) hud.SetIvanAir(false, 1f);
        }

        void Update()
        {
            if (!ivanThanked && trappedIvan && trappedIvan.IsFreed && PendingTransition == StoryStep.None)
            {
                PendingTransition = StoryStep.IvanFreedLines;
                RaiseChapterObjective();
            }
            if (trappedIvan && trappedIvan.IsActive && !trappedIvan.IsFreed && swim && !swim.IsLocked && !ModalUiCoordinator.HasOpenModal)
            {
                trappedIvan.TickAir(Time.deltaTime, swim.IsUnderwater);
                if (hud) hud.SetIvanAir(true, trappedIvan.AirNormalized);
            }
            else if (hud)
            {
                hud.SetIvanAir(false, 1f);
            }
        }

        public void TriggerChapter2IfReady()
        {
            if (!RainNightDone) AdvanceStory();
        }

        public void BeginNewGameOpening(ChapterOneStory ch1)
        {
            if (CurrentChapter != StoryChapter.Prologue || running.Contains(openingKey) || !isActiveAndEnabled) return;
            StartCoroutine(OpeningRoutine(ch1));
        }

        public void StartTownMeeting()
        {
            if (IsSequenceRunning || !isActiveAndEnabled ||
                (CurrentChapter != StoryChapter.TownMeetingReady && endingChoice != 2)) return;
            StartCoroutine(TownMeetingRoutine());
        }

        public bool TryPlayChapterScene(string speaker)
        {
            if (!dialogue || !script || CurrentChapter < StoryChapter.Chapter2_WhereItComesFrom || CurrentChapter > StoryChapter.Chapter3_TheGhostNet)
                return false;
            var sari = speaker == BuSari;
            var lines = sari && !SariSceneHeard ? script.SariChapter2Lines :
                speaker == PakDarto && !DartoSceneHeard ? script.DartoChapter2Lines : null;
            if (IsSequenceRunning || lines == null || lines.Length == 0) return false;
            StartCoroutine(ChapterConversationRoutine(lines, sari));
            return true;
        }

        IEnumerator ChapterConversationRoutine(DialogueLine[] lines, bool sari)
        {
            if (!Begin(townConversationKey)) yield break;
            try
            {
                yield return PlayLines(lines, true);
                if (sari) SariSceneHeard = true;
                else DartoSceneHeard = true;
            }
            finally
            {
                EndPresentation();
                End(townConversationKey);
            }
            RaiseChapterObjective();
            FinishSequence();
        }

        public void ResumeStoryAfterLoad()
        {
            if (!isActiveAndEnabled) return;
            switch (PendingTransition)
            {
                case StoryStep.OpeningTour:
                    BeginNewGameOpening(chapterOne);
                    break;
                case StoryStep.MorningCard:
                    StartCoroutine(RainNightRoutine());
                    break;
                case StoryStep.RadioWakeCard:
                    StartCoroutine(Chapter3Routine());
                    break;
                case StoryStep.IvanFreedLines:
                    StartCoroutine(IvanFreedRoutine());
                    break;
                case StoryStep.EndingFlyover:
                    StartCoroutine(EndingRoutine(endingChoice == 1, 0, true));
                    break;
                default:
                    AdvanceStory();
                    break;
            }
        }

        public void AbortActiveSequencesForMenu()
        {
            if (trappedIvan && trappedIvan.IsFreed && !ivanThanked) trappedIvan.AbortAscent();
            StopAllCoroutines();
            EndPresentation();
            if (endingFlyover) endingFlyover.EndCinematic();
            if (lagoonHealedSequence) lagoonHealedSequence.StopNow();
            if (gardenHealedSequence) gardenHealedSequence.StopNow();
            if (dropOffHealedSequence) dropOffHealedSequence.StopNow();
            if (overlays) overlays.HideAllModals();
            if (dialogue) dialogue.ForceClose();
            Townsperson.StopAll();
            foreach (var key in new List<object>(running))
                End(key);
        }

        bool Begin(object key)
        {
            if (!running.Add(key)) return false;
            CutsceneState.Enter(key);
            if (swim) swim.SetLocked(key, true);
            return true;
        }

        void End(object key)
        {
            running.Remove(key);
            CutsceneState.Exit(key);
            if (swim) swim.SetLocked(key, false);
            if (running.Count == 0) CurrentStep = StoryStep.None;
        }

        void EnterStep(StoryStep step)
        {
            CurrentStep = step;
            StepStarted?.Invoke(step);
        }

        void EndPresentation()
        {
            if (cutsceneCamera) cutsceneCamera.StopImmediate();
            if (overlays)
            {
                overlays.HideCard();
                overlays.ShowCutsceneLetterbox(false);
                overlays.SetFade(0f);
            }
            if (audioManager) audioManager.PlayRainStorm(0f);
        }

        void FinishSequence()
        {
            Save();
            AdvanceStory();
        }

        static void Save()
        {
            if (GameSessionController.Instance) GameSessionController.Instance.SaveStoryBeat();
        }

        void AdvanceStory()
        {
            if (IsSequenceRunning || !isActiveAndEnabled) return;
            var next = EvaluateNextChapter(CurrentChapter, IsLagoonHealed, IsHealed(gardenZone), AllZonesHealed, IvanFreed);
            if (next == CurrentChapter) return;
            if (next == StoryChapter.Chapter3_TheGhostNet && script &&
                (!SariSceneHeard && script.SariChapter2Lines is { Length: > 0 } ||
                 !DartoSceneHeard && script.DartoChapter2Lines is { Length: > 0 })) return;
            if (next == StoryChapter.Chapter2_WhereItComesFrom) StartCoroutine(RainNightRoutine());
            else if (next == StoryChapter.Chapter3_TheGhostNet) StartCoroutine(Chapter3Routine());
            else if (next == StoryChapter.TownMeetingReady) UnlockTownMeeting();
        }

        void AdvanceTo(StoryChapter chapter)
        {
            if (chapter <= CurrentChapter) return;
            CurrentChapter = chapter;
            RaiseChapterObjective();
        }

        void RaiseChapterObjective()
        {
            var objective = CurrentObjective();
            if (!string.IsNullOrEmpty(objective)) GameEvents.RaiseObjectiveChanged(objective);
        }

        string CurrentObjective()
        {
            if (!script) return null;
            switch (CurrentChapter)
            {
                case StoryChapter.Chapter2_WhereItComesFrom:
                    if (!(SariSceneHeard && DartoSceneHeard)) return script.Chapter2TalkObjective;
                    var stormLeft = StormTrashLeft;
                    return stormLeft > 0 ? script.Chapter2StormObjective?.Replace("{count}", stormLeft.ToString()) : script.Chapter2HealObjective;
                case StoryChapter.Chapter3_TheGhostNet:
                    if (IvanFreed) return script.HealZoneObjective?.Replace("{zone}", ZoneToHealName);
                    return AllZonesHealed ? script.FreeIvanObjective : script.Chapter3Objective;
                case StoryChapter.TownMeetingReady:
                    return script.TownMeetingObjective;
                case StoryChapter.EndingComplete:
                    return endingChoice == 1 ? script.EndingAObjective : script.EndingBObjective;
                default:
                    return null;
            }
        }

        void OnChapterEvent(int chapter)
        {
            if (chapter != 1 || CurrentChapter != StoryChapter.Prologue || PendingTransition == StoryStep.OpeningTour) return;
            CurrentChapter = StoryChapter.Chapter1_FirstDive;
            AdvanceStory();
        }

        void OnTurtleFreed() => turtleFreed = true;

        void OnTrashRemoved(ZoneId zone)
        {
            if (zone == ZoneId.Lagoon && CurrentChapter == StoryChapter.Chapter2_WhereItComesFrom) RaiseChapterObjective();
        }

        void OnZoneHealed(ZoneId zone)
        {
            if (CurrentChapter == StoryChapter.Chapter3_TheGhostNet) RaiseChapterObjective();
            AdvanceStory();
        }

        void OnAllZonesHealed()
        {
            if (CurrentChapter == StoryChapter.Chapter3_TheGhostNet) RaiseChapterObjective();
            AdvanceStory();
        }

        Transform ResolvePlayerEyeTransform()
        {
            if (swim)
            {
                var cam = swim.GetComponentInChildren<Camera>(true);
                if (cam) return cam.transform;
            }
            return Camera.main ? Camera.main.transform : null;
        }

        void FacePlayerToward(Transform target, float pitch)
        {
            if (!swim || !target) return;
            var look = target.position - swim.transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.1f)
                swim.SetPitchAndYaw(Quaternion.LookRotation(look.normalized, Vector3.up).eulerAngles.y, pitch);
        }

        void PlacePlayerAtTower(Transform faceTarget)
        {
            if (!swim || !towerSpawnPoint) return;
            swim.Teleport(towerSpawnPoint.position, towerSpawnPoint.rotation);
            FacePlayerToward(faceTarget, 0f);
        }

        void PlacePlayerAtNewGameSpawn()
        {
            if (!swim) return;
            if (tuning) swim.Teleport(tuning.NewGameSpawn, Quaternion.identity);
            else swim.ForceGroundSnap();
            FacePlayerToward(ivanTransform, tuning ? tuning.NewGameSpawnPitch : 0f);
        }

        void ShowBanner(StoryCard banner)
        {
            if (hud && !string.IsNullOrEmpty(banner.title)) hud.ShowChapter(banner.eyebrow, banner.title);
        }

        void ShowCard(StoryCard card)
        {
            if (overlays) overlays.ShowCard(card);
        }

        IEnumerator PlayLines(IReadOnlyList<DialogueLine> lines, bool focusSpeakers = false)
        {
            if (!dialogue || lines == null || lines.Count == 0) yield break;
            List<DialogueLine> ratingLines = null;
            for (var index = 0; index < lines.Count; index++)
            {
                var line = lines[index];
                if (!line || string.IsNullOrEmpty(line.text) || !line.text.Contains("{rating}")) continue;
                ratingLines ??= new List<DialogueLine>(lines);
                ratingLines[index] = WithRating(line);
            }
            System.Action<DialogueLine> onLine = focusSpeakers ? FrameSpeaker : null;
            yield return dialogue.PlayRoutine(ratingLines ?? lines, onLine);
        }

        void FrameSpeaker(DialogueLine line)
        {
            if (!cutsceneCamera) return;
            if (line.cutaway)
            {
                cutsceneCamera.ShowCutaway(line.cutawayShot);
                return;
            }
            var target = line.speaker switch
            {
                BuSari => buSariTransform,
                PakDarto => pakDartoTransform,
                "Pak Hadi" => pakHadiTransform,
                "Ivan" => ivanTransform,
                _ => null
            };
            if (target) cutsceneCamera.FocusSpeaker(target);
        }

        static IEnumerator Wait(float seconds)
        {
            if (seconds > 0f) yield return new WaitForSeconds(seconds);
        }

        IEnumerator CardWait(float tunedSeconds) =>
            Wait(Mathf.Max(tunedSeconds, overlays ? overlays.CardSpellSecondsLeft + CardReadSeconds : 0f));

        const float CardReadSeconds = 1.6f;
        const float EndingTitleSeconds = 4.5f;

        static IEnumerator WaitForHealAnimation(ZoneHealedSequence sequence)
        {
            if (!sequence) yield break;
            sequence.EnsureStarted();
            while (sequence.IsPlaying) yield return null;
        }

        IEnumerator PlayShots(CutsceneShot[] shots, float endBlendSeconds)
        {
            if (cutsceneCamera && shots != null && shots.Length > 0)
                yield return cutsceneCamera.PlayShotsRoutine(shots, ResolvePlayerEyeTransform(), endBlendSeconds);
        }

        IEnumerator OpeningRoutine(ChapterOneStory ch1)
        {
            if (!Begin(openingKey)) yield break;
            try
            {
                PendingTransition = StoryStep.OpeningTour;
                PlacePlayerAtNewGameSpawn();
                Save();
                if (heroCamera) heroCamera.CancelAndDisable();
                EnterStep(StoryStep.OpeningTour);
                yield return PlayShots(tuning ? tuning.OpeningTourShots : null, tuning ? tuning.OpeningEndBlendSeconds : 0f);
                if (ch1) ch1.ShowPrologueBanner();
                GameEvents.RaiseChapterStarted(0);
                yield return null;
                EnterStep(StoryStep.PrologueLines);
                yield return PlayLines(ch1 ? ch1.GetPrologueLines() : null, true);
                PendingTransition = StoryStep.None;
            }
            finally
            {
                EndPresentation();
                End(openingKey);
            }
            if (ch1 && ch1.Progress.Has(ChapterOneStep.FirstDive)) AdvanceTo(StoryChapter.Chapter1_FirstDive);
            FinishSequence();
        }

        IEnumerator RainNightRoutine()
        {
            if (!Begin(rainNightKey)) yield break;
            LifeguardChair.StandUpAny();
            ModalUiCoordinator.CloseAllModals();
            try
            {
                if (!RainNightDone)
                {
                    EnterStep(StoryStep.HealAnimation);
                    yield return WaitForHealAnimation(lagoonHealedSequence);
                    EnterStep(StoryStep.HealedRadioLines);
                    yield return PlayLines(chapterOne ? chapterOne.GetLagoonHealedLines() : null);
                    EnterStep(StoryStep.RainCard);
                    if (audioManager) audioManager.PlayRainStorm(1f);
                    if (script) ShowCard(script.RainCard);
                    yield return CardWait(tuning ? tuning.RainCardSeconds : 0f);
                    ApplyRainNightOutcome();
                }
                PlacePlayerAtTower(ivanTransform);
                EnterStep(StoryStep.MorningCard);
                if (audioManager) audioManager.PlayRainStorm(0f);
                if (script) ShowCard(script.MorningCard);
                yield return CardWait(tuning ? tuning.MorningCardSeconds : 0f);
                if (overlays) overlays.HideCard();
                if (script) ShowBanner(script.Chapter2Banner);
                EnterStep(StoryStep.Chapter2Lines);
                yield return PlayLines(script ? script.Chapter2IvanLines : null, true);
                if (cutsceneCamera) cutsceneCamera.StopImmediate();
                EnterStep(StoryStep.Zone2Preview);
                yield return PlayShots(tuning ? tuning.Zone2PreviewShots : null, tuning ? tuning.Zone2PreviewEndBlendSeconds : 0f);
                PendingTransition = StoryStep.None;
            }
            finally
            {
                EndPresentation();
                End(rainNightKey);
            }
            FinishSequence();
        }

        void ApplyRainNightOutcome()
        {
            if (RainNightDone) return;
            if (stormDrain && tuning) stormDrain.SetFlow(tuning.RainDrainFlow);
            if (drainSetbackTrashRoot)
            {
                drainSetbackTrashRoot.SetActive(true);
                foreach (Transform child in drainSetbackTrashRoot.transform)
                    if (child) child.gameObject.SetActive(true);
            }
            if (lagoonZone && tuning) lagoonZone.Add(tuning.RainZone1HealthDrop);
            if (beachRating) beachRating.ApplyRainSetback();
            PendingTransition = StoryStep.MorningCard;
            AdvanceTo(StoryChapter.Chapter2_WhereItComesFrom);
            GameEvents.RaiseChapterStarted((int)StoryChapter.Chapter2_WhereItComesFrom);
        }

        IEnumerator Chapter3Routine()
        {
            if (!Begin(chapter3Key)) yield break;
            LifeguardChair.StandUpAny();
            ModalUiCoordinator.CloseAllModals();
            try
            {
                EnterStep(StoryStep.HealAnimation);
                yield return WaitForHealAnimation(gardenHealedSequence);
                PendingTransition = StoryStep.RadioWakeCard;
                EnterStep(StoryStep.RadioWakeCard);
                if (overlays && tuning) yield return overlays.FadeRoutine(0f, 1f, tuning.FadeSeconds);
                PlacePlayerAtTower(null);
                if (script) ShowCard(script.RadioWakeCard);
                if (overlays) overlays.SetFade(0f);
                if (audioManager) audioManager.PlayOneShot(CreatureSounds.RadioBeep, 0.75f);
                yield return CardWait(tuning ? tuning.RadioWakeCardSeconds : 0f);
                if (overlays) overlays.HideCard();
                ApplyChapter3Outcome();
                if (script) ShowBanner(script.Chapter3Banner);
                EnterStep(StoryStep.Chapter3RadioLines);
                yield return PlayLines(script ? script.Chapter3RadioLines : null);
                PendingTransition = StoryStep.None;
            }
            finally
            {
                EndPresentation();
                End(chapter3Key);
            }
            FinishSequence();
        }

        void ApplyChapter3Outcome()
        {
            if (CurrentChapter >= StoryChapter.Chapter3_TheGhostNet) return;
            if (trappedIvan)
            {
                if (tuning) trappedIvan.Activate(tuning.IvanAirSeconds);
                else trappedIvan.Activate();
            }
            AdvanceTo(StoryChapter.Chapter3_TheGhostNet);
            GiveStoryTools();
            GameEvents.RaiseChapterStarted((int)StoryChapter.Chapter3_TheGhostNet);
        }

        void GiveStoryTools()
        {
            if (diverTools && CurrentChapter >= StoryChapter.Chapter3_TheGhostNet) diverTools.Give(ToolKind.NetCutter);
        }

        void OnIvanAirDepleted()
        {
            if (!trappedIvan || trappedIvan.IsFreed || running.Contains(ivanRetryKey) || !isActiveAndEnabled) return;
            StartCoroutine(IvanRetryRoutine());
        }

        IEnumerator IvanRetryRoutine()
        {
            if (!Begin(ivanRetryKey)) yield break;
            if (trappedIvan) trappedIvan.ResetAir();
            try
            {
                EnterStep(StoryStep.BackupAirCard);
                if (audioManager) audioManager.PlayOneShot(CreatureSounds.RadioBeep, 0.8f);
                if (script) ShowCard(script.BackupAirCard);
                yield return Wait(tuning ? tuning.BackupAirCardSeconds : 0f);
                PlacePlayerAtTower(null);
            }
            finally
            {
                EndPresentation();
                End(ivanRetryKey);
            }
            AdvanceStory();
        }

        void OnIvanFreed()
        {
            if (hud) hud.SetIvanAir(false, 1f);
            if (isActiveAndEnabled) StartCoroutine(IvanFreedRoutine());
        }

        IEnumerator IvanFreedRoutine()
        {
            if (!Begin(ivanFreedKey)) yield break;
            try
            {
                EnterStep(StoryStep.IvanFreedLines);
                yield return PlayLines(script ? (turtleFreed ? script.IvanFreedWithTurtleLines : script.IvanFreedAloneLines) : null);
                ivanThanked = true;
                if (PendingTransition == StoryStep.IvanFreedLines) PendingTransition = StoryStep.None;
            }
            finally
            {
                End(ivanFreedKey);
            }
            RaiseChapterObjective();
            FinishSequence();
        }

        void UnlockTownMeeting()
        {
            AdvanceTo(StoryChapter.TownMeetingReady);
            if (script) ShowBanner(script.TownMeetingBanner);
            if (audioManager) audioManager.PlayOneShot(CreatureSounds.RadioBeep, 0.75f);
            Save();
        }

        IEnumerator TownMeetingRoutine()
        {
            if (!Begin(meetingKey)) yield break;
            var choiceShown = false;
            try
            {
                EnterStep(StoryStep.HealAnimation);
                yield return WaitForHealAnimation(dropOffHealedSequence);
                PlacePlayerAtTower(pakHadiTransform);
                EnterStep(StoryStep.MeetingLines);
                yield return PlayLines(BuildMeetingLines(), true);
                if (cutsceneCamera) cutsceneCamera.StopImmediate();
                EnterStep(StoryStep.MeetingChoice);
                choiceShown = ShowMeetingChoice();
            }
            finally
            {
                if (!choiceShown) End(meetingKey);
            }
        }

        List<DialogueLine> BuildMeetingLines()
        {
            var lines = new List<DialogueLine>();
            if (!script) return lines;
            if (script.MeetingOpeningLines != null) lines.AddRange(script.MeetingOpeningLines);
            lines.AddRange(script.EvidenceLines(trashLog ? trashLog.GetFoundSources() : null, turtleFreed));
            var darto = turtleFreed ? script.DartoMeetingTurtleLine : script.DartoMeetingLine;
            if (darto) lines.Add(darto);
            if (script.IvanMeetingRatingLine) lines.Add(WithRating(script.IvanMeetingRatingLine));
            return lines;
        }

        DialogueLine WithRating(DialogueLine template) => CreateLine(template.speaker,
            template.portrait ? template.portrait : SpeakerPortrait(template.speaker),
            DialogueLine.FillRating(template.text, beachRating ? beachRating.Value : 0f));

        Texture2D SpeakerPortrait(string speaker) => speaker switch
        {
            BuSari => buSariPortrait,
            PakDarto => pakDartoPortrait,
            "Pak Hadi" => pakHadiPortrait,
            "Ivan" or "Ivan (Radio)" => ivanPortrait,
            _ => null
        };

        DialogueLine CreateLine(string speaker, Texture2D portrait, string text)
        {
            var line = ScriptableObject.CreateInstance<DialogueLine>();
            line.speaker = speaker;
            line.portrait = portrait;
            line.text = text;
            runtimeLines.Add(line);
            return line;
        }

        bool ShowMeetingChoice()
        {
            if (!overlays) return false;
            var coins = wallet ? wallet.Balance : 0;
            var planCost = tuning ? tuning.PelangiPlanCostFor(coins) : 0;
            overlays.ShowTownMeetingChoice(
                beachRating ? beachRating.Value : 0f,
                coins,
                trashLog ? trashLog.FoundCount : 0,
                trashLog ? trashLog.TotalCount : 0,
                turtleFreed,
                tuning ? tuning.PelangiPlanMinRating : 0f,
                planCost,
                fundPlan =>
                {
                    End(meetingKey);
                    if (isActiveAndEnabled) StartCoroutine(EndingRoutine(fundPlan, planCost));
                },
                () => End(meetingKey));
            return true;
        }

        IEnumerator EndingRoutine(bool fundPlan, int planCost, bool resume = false)
        {
            if (!Begin(endingKey)) yield break;
            PendingTransition = StoryStep.EndingFlyover;
            if (!resume) ApplyEndingOutcome(fundPlan, planCost);
            else if (audioManager) audioManager.PlayEndingCue(fundPlan);
            try
            {
                if (!fundPlan && script)
                {
                    EnterStep(StoryStep.SeasonLaterCard);
                    ShowCard(script.SeasonLaterCard);
                    yield return CardWait(tuning ? tuning.SeasonLaterCardSeconds : 0f);
                    if (overlays) overlays.HideCard();
                }
                EnterStep(StoryStep.EndingFlyover);
                if (endingFlyover) yield return endingFlyover.PlayFlyoverRoutine(fundPlan);
                if (fundPlan && overlays)
                {
                    if (endingFlyover) endingFlyover.HoldLastShot();
                    yield return overlays.EndingTitleRoutine(EndingTitleSeconds, 1.6f, 1.1f);
                }
                EnterStep(StoryStep.EndingLines);
                yield return PlayLines(script ? (fundPlan ? script.EndingATownLines : script.EndingBTownLines) : null);
                if (endingFlyover) endingFlyover.ShowBadgeCloseUp(ivanTransform);
                yield return PlayLines(script ? (fundPlan ? script.EndingABadgeLines : script.EndingBBadgeLines) : null);
                PendingTransition = StoryStep.None;
            }
            finally
            {
                if (endingFlyover) endingFlyover.EndCinematic();
                EndPresentation();
                End(endingKey);
            }
            Save();
            ShowFinale(fundPlan);
        }

        void ApplyEndingOutcome(bool fundPlan, int planCost)
        {
            endingChoice = fundPlan ? 1 : 2;
            AdvanceTo(StoryChapter.EndingComplete);
            if (fundPlan && wallet) wallet.Charge(planCost);
            if (touristCrowd) touristCrowd.ShowAll(fundPlan);
            if (endingFlyover) endingFlyover.ApplyEndingWorldState(fundPlan, true);
            else if (pelangiProps) pelangiProps.Show(fundPlan);
            if (audioManager) audioManager.PlayEndingCue(fundPlan);
        }

        void ShowFinale(bool fundPlan)
        {
            if (!overlays) return;
            overlays.ShowSdgFinale(
                fundPlan,
                beachRating ? beachRating.Value : 0f,
                trashLog ? trashLog.FoundCount : 0,
                trashLog ? trashLog.TotalCount : 0,
                turtleFreed,
                StartTownMeeting,
                RaiseChapterObjective,
                () =>
                {
                    if (menus) menus.ReturnToMainMenu();
                });
        }

        public void RestoreStoryState(int chapterIdx, bool isRainDone, bool isTurtleFreed, bool isIvanFreed, int savedEndingChoice, bool sariHeard = false, bool dartoHeard = false, StoryStep pendingTransition = StoryStep.None)
        {
            CurrentChapter = RestoredChapter(chapterIdx, isRainDone);
            PendingTransition = pendingTransition;
            turtleFreed = isTurtleFreed;
            endingChoice = savedEndingChoice;
            SariSceneHeard = sariHeard;
            DartoSceneHeard = dartoHeard;

            if (pelangiProps) pelangiProps.Show(savedEndingChoice == 1);
            if (RainNightDone)
            {
                if (drainSetbackTrashRoot) drainSetbackTrashRoot.SetActive(true);
                if (stormDrain && tuning && savedEndingChoice != 1) stormDrain.SetFlow(tuning.RainDrainFlow);
            }

            if (trappedTurtle && isTurtleFreed) trappedTurtle.RestoreFreed();

            ivanThanked = isIvanFreed && pendingTransition != StoryStep.IvanFreedLines;
            if (trappedIvan)
            {
                var stillTrapped = CurrentChapter == StoryChapter.Chapter3_TheGhostNet && !isIvanFreed;
                trappedIvan.RestoreState(stillTrapped, isIvanFreed);
                if (stillTrapped && tuning) trappedIvan.Activate(tuning.IvanAirSeconds);
                if (stillTrapped && restoredIvanAir > 0f) trappedIvan.RestoreAir(restoredIvanAir);
            }
            restoredIvanAir = 0f;
            GiveStoryTools();

            if ((IsLagoonHealed || RainNightDone) && lagoonHealedSequence) lagoonHealedSequence.RestoreAsHealed();
            if (IsHealed(gardenZone) && gardenHealedSequence) gardenHealedSequence.RestoreAsHealed();
            if (IsHealed(dropOffZone) && dropOffHealedSequence) dropOffHealedSequence.RestoreAsHealed();

            if (savedEndingChoice > 0)
            {
                if (touristCrowd) touristCrowd.ShowAll(savedEndingChoice == 1);
                if (endingFlyover) endingFlyover.ApplyEndingWorldState(savedEndingChoice == 1, false);
            }

            RaiseChapterObjective();
        }

        public void RestoreIvanAir(float seconds)
        {
            if (seconds <= 0f) return;
            restoredIvanAir = seconds;
            if (IvanTrapped) trappedIvan.RestoreAir(seconds);
        }
    }
}
