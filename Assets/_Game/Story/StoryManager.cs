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
        [Header("Core Systems")]
        [SerializeField] private StoryTuning tuning;
        [SerializeField] private SwimController swim;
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

        [Header("Speakers & Portraits")]
        [SerializeField] private Transform ivanTransform;
        [SerializeField] private Transform buSariTransform;
        [SerializeField] private Transform pakDartoTransform;
        [SerializeField] private Transform pakHadiTransform;
        [SerializeField] private Texture2D ivanPortrait;
        [SerializeField] private Texture2D buSariPortrait;
        [SerializeField] private Texture2D pakDartoPortrait;
        [SerializeField] private Texture2D pakHadiPortrait;

        readonly List<DialogueLine> runtimeLines = new List<DialogueLine>();
        bool rainNightDone;
        bool openingRunning;
        bool rainNightRunning;
        bool chapter3Running;
        bool meetingInProgress;
        bool endingRunning;
        bool retryRunning;
        bool turtleFreed;
        int endingChoice; // 0 = none, 1 = Ending A, 2 = Ending B

        public StoryChapter CurrentChapter { get; private set; } = StoryChapter.Prologue;
        public bool RainNightDone => rainNightDone;
        public bool TurtleFreed => turtleFreed;
        public int EndingChoice => endingChoice;
        public bool IsLagoonHealed => lagoonZone && lagoonZone.Value >= 0.999f;
        public bool IsSequenceRunning => openingRunning || rainNightRunning || chapter3Running || meetingInProgress || endingRunning;

        public void TriggerChapter2IfReady()
        {
            if (!rainNightDone && !rainNightRunning && IsLagoonHealed)
                StartCoroutine(RunRainNightSequence());
        }

        public void BeginNewGameOpening(ChapterOneStory ch1)
        {
            if (openingRunning) return;
            StartCoroutine(RunNewGameOpeningRoutine(ch1));
        }

        public void AbortActiveSequencesForMenu()
        {
            StopAllCoroutines();
            openingRunning = false;
            rainNightRunning = false;
            chapter3Running = false;
            meetingInProgress = false;
            endingRunning = false;
            retryRunning = false;

            if (cutsceneCamera) cutsceneCamera.StopImmediate();
            if (endingFlyover) endingFlyover.EndCinematic();
            if (overlays)
            {
                overlays.HideAllModals();
                overlays.ShowRainNight(false);
                overlays.ShowCutsceneLetterbox(false);
                overlays.SetFade(0f);
            }
            if (audioManager) audioManager.PlayRainStorm(0f);
            Townsperson.StopAll();
            if (dialogue) dialogue.ForceClose();
            if (swim) swim.SetLocked(this, false);
            CutsceneState.Exit(this);
        }

        void Awake()
        {
            if (drainSetbackTrashRoot) drainSetbackTrashRoot.SetActive(false);
            if (!cutsceneCamera) cutsceneCamera = FindFirstObjectByType<StoryCutsceneCamera>(FindObjectsInactive.Include);
            if (!heroCamera) heroCamera = FindFirstObjectByType<MainMenuHeroCamera>(FindObjectsInactive.Include);
        }

        void OnEnable()
        {
            GameEvents.ChapterStarted += OnChapterEvent;
            GameEvents.ZoneHealed += OnZoneHealed;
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
            if (trappedIvan && trappedIvan.IsActive && !trappedIvan.IsFreed && swim && !swim.IsLocked)
            {
                trappedIvan.TickAir(Time.deltaTime, swim.IsUnderwater);
                if (hud) hud.SetIvanAir(true, trappedIvan.AirNormalized);
            }
            else if (hud)
            {
                hud.SetIvanAir(false, 1f);
            }
        }

        public static bool CanFundPlan(float beachRatingValue, int coins, float minRating, int cost) =>
            beachRatingValue >= minRating && coins >= cost;

        public static string BuildEvidenceSummary(IReadOnlyCollection<TrashSource> sources, bool freedTurtle)
        {
            var parts = new List<string>();
            if (sources != null)
            {
                if (ContainsSource(sources, TrashSource.SarisShack)) parts.Add("single-use cups from Sari's Shack");
                if (ContainsSource(sources, TrashSource.StormDrain)) parts.Add("town runoff from the storm drain");
                if (ContainsSource(sources, TrashSource.FishingBoats)) parts.Add("lost nets from fishing boats");
                if (ContainsSource(sources, TrashSource.Tourists)) parts.Add("litter left on the beach");
            }
            var summary = parts.Count > 0 ? string.Join(", ", parts) : "plastics and abandoned gear";
            if (freedTurtle) summary += " (including a net that trapped a sea turtle)";
            return summary;
        }

        static bool ContainsSource(IReadOnlyCollection<TrashSource> sources, TrashSource target)
        {
            foreach (var s in sources)
                if (s == target) return true;
            return false;
        }

        public static StoryChapter EvaluateNextChapter(
            StoryChapter current,
            ZoneId healedZone,
            bool allZonesHealed,
            bool ivanFreed)
        {
            if (allZonesHealed && (ivanFreed || healedZone == ZoneId.DropOff) && current < StoryChapter.TownMeetingReady)
                return StoryChapter.TownMeetingReady;
            return healedZone switch
            {
                ZoneId.Lagoon when current < StoryChapter.Chapter2_WhereItComesFrom => StoryChapter.Chapter2_WhereItComesFrom,
                ZoneId.CoralGarden when current < StoryChapter.Chapter3_TheGhostNet => StoryChapter.Chapter3_TheGhostNet,
                _ => current
            };
        }

        void OnChapterEvent(int ch)
        {
            if (ch >= 1 && CurrentChapter < StoryChapter.Chapter1_FirstDive)
                CurrentChapter = StoryChapter.Chapter1_FirstDive;
        }

        void OnTurtleFreed() => turtleFreed = true;

        void OnZoneHealed(ZoneId zone)
        {
            if (zone == ZoneId.Lagoon && !rainNightDone && !rainNightRunning)
                StartCoroutine(RunRainNightSequence());
            else if (zone == ZoneId.CoralGarden && CurrentChapter < StoryChapter.Chapter3_TheGhostNet)
                StartCoroutine(StartChapter3AfterSequence());
        }

        void OnAllZonesHealed()
        {
            if (CurrentChapter >= StoryChapter.TownMeetingReady) return;
            if (trappedIvan && trappedIvan.IsActive && !trappedIvan.IsFreed)
            {
                GameEvents.RaiseObjectiveChanged("Cut the ghost net at the Deep Drop-Off to free Ivan!");
                return;
            }
            UnlockTownMeeting();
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

        IEnumerator RunNewGameOpeningRoutine(ChapterOneStory ch1)
        {
            openingRunning = true;
            CutsceneState.Enter(this);
            if (swim)
            {
                swim.SetLocked(this, true);
                swim.ForceGroundSnap();
                if (ivanTransform)
                {
                    var toIvan = ivanTransform.position - swim.transform.position;
                    toIvan.y = 0f;
                    if (toIvan.sqrMagnitude > 0.25f)
                    {
                        var yaw = Quaternion.LookRotation(toIvan.normalized, Vector3.up).eulerAngles.y;
                        swim.SetPitchAndYaw(yaw, -4f);
                    }
                }
            }

            try
            {
                if (heroCamera) heroCamera.CancelAndDisable();

                var eyeTf = ResolvePlayerEyeTransform();
                if (cutsceneCamera)
                    yield return cutsceneCamera.PlayShotsRoutine(StoryCutsceneCamera.BuildOpeningTourShots(), eyeTf, 0.65f);

                if (swim)
                {
                    swim.ForceGroundSnap();
                    if (ivanTransform)
                    {
                        var toIvan = ivanTransform.position - swim.transform.position;
                        toIvan.y = 0f;
                        if (toIvan.sqrMagnitude > 0.25f)
                        {
                            var yaw = Quaternion.LookRotation(toIvan.normalized, Vector3.up).eulerAngles.y;
                            swim.SetPitchAndYaw(yaw, -4f);
                        }
                    }
                }

                if (ch1) ch1.ShowPrologueBanner();
                else if (hud) hud.ShowChapter("Prologue", "The Last Trainee");
                GameEvents.RaiseChapterStarted(0);
                yield return null;

                var prologueLines = ch1 ? ch1.GetPrologueLines() : System.Array.Empty<DialogueLine>();
                if (dialogue && prologueLines.Length > 0)
                {
                    Townsperson.TalkOnly("Ivan");
                    yield return dialogue.PlayRoutine(prologueLines);
                    Townsperson.StopAll();
                }
            }
            finally
            {
                Townsperson.StopAll();
                if (cutsceneCamera) cutsceneCamera.StopImmediate();
                if (swim)
                {
                    swim.ForceGroundSnap();
                    swim.SetLocked(this, false);
                }
                CutsceneState.Exit(this);
                openingRunning = false;
            }
        }

        IEnumerator RunRainNightSequence()
        {
            rainNightRunning = true;
            rainNightDone = true;
            LifeguardChair.StandUpAny();
            ModalUiCoordinator.CloseAllModals();
            CutsceneState.Enter(this);
            if (swim) swim.SetLocked(this, true);

            try
            {
                if (lagoonHealedSequence)
                {
                    lagoonHealedSequence.EnsureStarted();
                    while (lagoonHealedSequence.IsPlaying) yield return null;
                }

                var healedLines = chapterOne ? chapterOne.GetLagoonHealedLines() : System.Array.Empty<DialogueLine>();
                if (dialogue && healedLines.Length > 0)
                {
                    Townsperson.TalkOnly("Ivan");
                    yield return dialogue.PlayRoutine(healedLines);
                    Townsperson.StopAll();
                }

                if (audioManager) audioManager.PlayRainStorm(1f);
                if (overlays) overlays.ShowRainNight(true);
                yield return new WaitForSeconds(2.4f);

                if (stormDrain) stormDrain.SetFlow(2.8f);
                if (drainSetbackTrashRoot)
                {
                    drainSetbackTrashRoot.SetActive(true);
                    foreach (Transform child in drainSetbackTrashRoot.transform)
                        if (child) child.gameObject.SetActive(true);
                }
                var drop = tuning ? tuning.RainZone1HealthDrop : -0.25f;
                if (lagoonZone) lagoonZone.Add(drop);
                if (beachRating) beachRating.ApplyRainSetback();

                if (swim && towerSpawnPoint)
                {
                    var pos = towerSpawnPoint.position;
                    swim.Teleport(pos, Quaternion.identity);
                    swim.ForceGroundSnap();
                    if (ivanTransform)
                    {
                        var look = ivanTransform.position - pos;
                        look.y = 0f;
                        if (look.sqrMagnitude > 0.1f)
                            swim.SetPitchAndYaw(Quaternion.LookRotation(look.normalized, Vector3.up).eulerAngles.y, -2f);
                    }
                }

                yield return new WaitForSeconds(1.0f);
                if (overlays) overlays.ShowRainNight(false);
                if (audioManager) audioManager.PlayRainStorm(0f);

                if (hud) hud.ShowChapter("Chapter 2 · Coral Garden", "Where It Comes From");

                var ch2Lines = new[]
                {
                    MakeLine("Ivan", ivanPortrait, "We cleaned it. We didn't fix it. Last night's rain flushed town rubbish straight out of the storm drain."),
                    MakeLine("Ivan", ivanPortrait, "Clear the fresh spill in the lagoon, then take the dock speedboat straight out to Zone 2's Coral Garden! Bu Sari and Pak Darto know more than they're letting on.")
                };
                if (dialogue)
                {
                    Townsperson.TalkOnly("Ivan");
                    yield return dialogue.PlayRoutine(ch2Lines);
                    Townsperson.StopAll();
                }

                if (cutsceneCamera)
                    yield return cutsceneCamera.PlayShotsRoutine(StoryCutsceneCamera.BuildZone2PreviewShots(), ResolvePlayerEyeTransform(), 0.55f);
            }
            finally
            {
                if (overlays)
                {
                    overlays.ShowRainNight(false);
                    overlays.ShowCutsceneLetterbox(false);
                    overlays.SetFade(0f);
                }
                if (cutsceneCamera) cutsceneCamera.StopImmediate();
                if (audioManager) audioManager.PlayRainStorm(0f);
                Townsperson.StopAll();

                CurrentChapter = StoryChapter.Chapter2_WhereItComesFrom;
                GameEvents.RaiseChapterStarted(2);
                GameEvents.RaiseObjectiveChanged("Clean the storm drain spill in Zone 1 and heal the Coral Garden");

                if (swim)
                {
                    swim.SetLocked(this, false);
                    swim.ForceGroundSnap();
                }
                CutsceneState.Exit(this);
                rainNightRunning = false;
                if (GameSessionController.Instance) GameSessionController.Instance.SaveCurrent();
            }
        }

        IEnumerator StartChapter3AfterSequence()
        {
            if (chapter3Running) yield break;
            chapter3Running = true;
            CutsceneState.Enter(this);
            if (swim) swim.SetLocked(this, true);

            try
            {
                if (gardenHealedSequence)
                {
                    gardenHealedSequence.EnsureStarted();
                    while (gardenHealedSequence.IsPlaying) yield return null;
                }

                CurrentChapter = StoryChapter.Chapter3_TheGhostNet;
                if (hud) hud.ShowChapter("Chapter 3 · Deep Drop-Off", "The Ghost Net");
                GameEvents.RaiseChapterStarted(3);

                var airSec = tuning ? tuning.IvanAirSeconds : 120f;
                if (trappedIvan) trappedIvan.Activate(airSec);
                if (audioManager) audioManager.PlayOneShot(CreatureSounds.RadioBeep, 0.75f);

                var lines = new[]
                {
                    MakeLine("Ivan (Radio)", ivanPortrait, "Mayday, trainee! I dove down to cut a sea turtle out of a ghost net at the Deep Drop-Off, and the current tangled my rig too!"),
                    MakeLine("Ivan (Radio)", ivanPortrait, "My air won't hold forever. Grab the Torch and Net Cutter from the Gear Shop and swim deep past Zone 2!")
                };
                if (dialogue)
                    yield return dialogue.PlayRoutine(lines);

                GameEvents.RaiseObjectiveChanged("Equip Torch & Net Cutter and rescue Ivan & the Turtle at Zone 3");
                if (GameSessionController.Instance) GameSessionController.Instance.SaveCurrent();
            }
            finally
            {
                if (swim) swim.SetLocked(this, false);
                CutsceneState.Exit(this);
                chapter3Running = false;
            }
        }

        void OnIvanAirDepleted()
        {
            if (trappedIvan == null || trappedIvan.IsFreed || retryRunning) return;
            StartCoroutine(RetryIvanRescueCoroutine());
        }

        IEnumerator RetryIvanRescueCoroutine()
        {
            retryRunning = true;
            CutsceneState.Enter(this);
            if (swim) swim.SetLocked(this, true);
            try
            {
                if (audioManager) audioManager.PlayOneShot(CreatureSounds.RadioBeep, 0.8f);
                if (overlays)
                    overlays.ShowRainNight(true, "IVAN SWITCHES TO BACKUP AIR", "His spare pony bottle gives you one more chance — hurry back to the Deep Drop-Off!");
                yield return new WaitForSeconds(2.4f);
                if (overlays) overlays.ShowRainNight(false);
                if (swim && towerSpawnPoint)
                {
                    swim.Teleport(towerSpawnPoint.position, towerSpawnPoint.rotation);
                    swim.ForceGroundSnap();
                }
                if (trappedIvan) trappedIvan.ResetAir();
            }
            finally
            {
                if (overlays) overlays.ShowRainNight(false);
                if (swim) swim.SetLocked(this, false);
                CutsceneState.Exit(this);
                retryRunning = false;
            }
        }

        void OnIvanFreed()
        {
            if (hud) hud.SetIvanAir(false, 1f);
            StartCoroutine(HandleIvanFreedDialogue());
        }

        IEnumerator HandleIvanFreedDialogue()
        {
            var msg = turtleFreed
                ? "You saved both the sea turtle and me out of that ghost net! Head back up and finish healing the Deep Drop-Off."
                : "Thanks for cutting me loose! The sea turtle is still caught right nearby if you have air — then finish healing Zone 3!";
            var lines = new[]
            {
                MakeLine("Ivan", ivanPortrait, msg),
                MakeLine("Ivan", ivanPortrait, "Once all three zones are at 100%, Pak Hadi is calling the whole bay together at the lifeguard tower.")
            };
            if (dialogue)
            {
                Townsperson.TalkOnly("Ivan");
                yield return dialogue.PlayRoutine(lines);
                Townsperson.StopAll();
            }

            if (reefTracker && reefTracker.AreAllZonesHealed)
                UnlockTownMeeting();
            else
                GameEvents.RaiseObjectiveChanged("Heal the Deep Drop-Off to 100%");
        }

        void UnlockTownMeeting()
        {
            CurrentChapter = StoryChapter.TownMeetingReady;
            GameEvents.RaiseObjectiveChanged("Speak with Pak Hadi or Ivan at the Lifeguard Tower for the Town Meeting");
            if (GameSessionController.Instance) GameSessionController.Instance.SaveCurrent();
        }

        public void StartTownMeeting()
        {
            if (meetingInProgress || endingRunning) return;
            StartCoroutine(TownMeetingRoutine());
        }

        IEnumerator TownMeetingRoutine()
        {
            meetingInProgress = true;
            CutsceneState.Enter(this);
            if (swim) swim.SetLocked(this, true);

            if (dropOffHealedSequence)
            {
                dropOffHealedSequence.EnsureStarted();
                while (dropOffHealedSequence.IsPlaying) yield return null;
            }

            if (swim && towerSpawnPoint)
            {
                swim.Teleport(towerSpawnPoint.position, Quaternion.identity);
                swim.ForceGroundSnap();
                if (pakHadiTransform)
                {
                    var dir = pakHadiTransform.position - towerSpawnPoint.position;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.1f)
                        swim.SetPitchAndYaw(Quaternion.LookRotation(dir.normalized, Vector3.up).eulerAngles.y, -2f);
                }
            }

            var sources = trashLog ? trashLog.GetFoundSources() : (IReadOnlyCollection<TrashSource>)System.Array.Empty<TrashSource>();
            var evidence = BuildEvidenceSummary(sources, turtleFreed);

            var lines = new List<DialogueLine>
            {
                MakeLine("Pak Hadi", pakHadiPortrait, $"Pelangi Bay's reef is glowing again! Your Trash Log showed our council the truth: {evidence}."),
                MakeLine("Bu Sari", buSariPortrait, "Seeing Sari's Shack cups all over the lagoon opened my eyes. If the town backs reusable deposit cups, I'll switch today."),
                MakeLine("Pak Darto", pakDartoPortrait, turtleFreed
                    ? "And I won't forget how you freed that sea turtle at the drop-off. Give us a net drop-off bin on the dock and my crew will use it."
                    : "The reefs are alive again, though storms keep ripping our nets at the drop-off. We need proper disposal on the dock."),
                MakeLine("Ivan", ivanPortrait, $"Trainee, your Beach Rating stands at {Mathf.RoundToInt(beachRating ? beachRating.Value : 0f)}/100. The council will match your funding — what's our call?")
            };

            if (dialogue)
            {
                for (var i = 0; i < lines.Count; i++)
                {
                    Townsperson.TalkOnly(lines[i].speaker);
                    yield return dialogue.PlayRoutine(new[] { lines[i] });
                }
                Townsperson.StopAll();
            }

            if (overlays)
            {
                var minRating = tuning ? tuning.PelangiPlanMinRating : 60f;
                var planCost = tuning ? tuning.PelangiPlanCost : 150;
                var coins = wallet ? wallet.Balance : 0;
                var found = trashLog ? trashLog.FoundCount : 0;
                var total = trashLog && trashLog.Settings ? trashLog.Settings.Types.Count : 15;
                var rating = beachRating ? beachRating.Value : 0f;

                overlays.ShowTownMeetingChoice(
                    rating,
                    coins,
                    found,
                    total,
                    turtleFreed,
                    minRating,
                    planCost,
                    fundPlan => StartCoroutine(RunEndingSequence(fundPlan)),
                    () =>
                    {
                        meetingInProgress = false;
                        CutsceneState.Exit(this);
                        if (swim) swim.SetLocked(this, false);
                    });
            }
            else
            {
                meetingInProgress = false;
                CutsceneState.Exit(this);
                if (swim) swim.SetLocked(this, false);
            }
        }

        IEnumerator RunEndingSequence(bool fundPelangiPlan)
        {
            endingRunning = true;
            meetingInProgress = false;
            CurrentChapter = StoryChapter.EndingComplete;
            endingChoice = fundPelangiPlan ? 1 : 2;

            var planCost = tuning ? tuning.PelangiPlanCost : 150;
            if (fundPelangiPlan && wallet) wallet.Charge(planCost);
            if (touristCrowd && fundPelangiPlan) touristCrowd.ShowAll(true);
            if (audioManager) audioManager.PlayEndingCue(fundPelangiPlan);

            if (endingFlyover)
                yield return endingFlyover.PlayFlyoverRoutine(fundPelangiPlan);

            if (endingFlyover)
                endingFlyover.ShowBadgeCloseUp(ivanTransform);

            var badgeLines = fundPelangiPlan
                ? new[]
                {
                    MakeLine("Ivan", ivanPortrait, "The drain trap is bolted, Sari's Shack runs reusable cups, and Pelangi Bay's beaches are thriving."),
                    MakeLine("Ivan", ivanPortrait, "Here is your Head Lifeguard badge, partner. You didn't just clean the reef. You stopped it getting dirty.")
                }
                : new[]
                {
                    MakeLine("Ivan", ivanPortrait, "The reef is bright today, yet storm runoff and single-use cups are already drifting back into the lagoon."),
                    MakeLine("Ivan", ivanPortrait, "You earned your badge today — quietly. We cleaned it. We didn't fix it.")
                };

            if (dialogue)
            {
                Townsperson.TalkOnly("Ivan");
                yield return dialogue.PlayRoutine(badgeLines);
                Townsperson.StopAll();
            }

            if (endingFlyover) endingFlyover.EndCinematic();

            if (GameSessionController.Instance) GameSessionController.Instance.SaveCurrent();

            // Release StoryManager lock before handing control to StoryOverlaysUi finale modal
            CutsceneState.Exit(this);
            if (swim) swim.SetLocked(this, false);

            if (overlays)
            {
                var found = trashLog ? trashLog.FoundCount : 0;
                var total = trashLog && trashLog.Settings ? trashLog.Settings.Types.Count : 15;
                var rating = beachRating ? beachRating.Value : 0f;
                overlays.ShowSdgFinale(
                    fundPelangiPlan,
                    rating,
                    found,
                    total,
                    turtleFreed,
                    () =>
                    {
                        endingRunning = false;
                        StartTownMeeting();
                    },
                    () =>
                    {
                        endingRunning = false;
                        GameEvents.RaiseObjectiveChanged(fundPelangiPlan
                            ? "Pelangi Bay Reborn! Explore the restored reef."
                            : "Explore Pelangi Bay or talk to Pak Hadi to replay the Town Meeting.");
                    },
                    () =>
                    {
                        endingRunning = false;
                        if (menus) menus.ReturnToMainMenu();
                    });
            }
            else
            {
                endingRunning = false;
            }
        }

        public void RestoreStoryState(int chapterIdx, bool isRainDone, bool isTurtleFreed, bool isIvanFreed, int savedEndingChoice)
        {
            CurrentChapter = (StoryChapter)Mathf.Clamp(chapterIdx, 0, (int)StoryChapter.EndingComplete);
            rainNightDone = isRainDone;
            turtleFreed = isTurtleFreed;
            endingChoice = savedEndingChoice;

            if (pelangiProps)
                pelangiProps.Show(savedEndingChoice == 1);

            if (drainSetbackTrashRoot && isRainDone)
                drainSetbackTrashRoot.SetActive(true);
            if (stormDrain && isRainDone && savedEndingChoice != 1)
                stormDrain.SetFlow(2.8f);

            if (trappedTurtle && isTurtleFreed)
                trappedTurtle.RestoreFreed();

            if (trappedIvan)
            {
                var shouldIvanBeTrapped = CurrentChapter == StoryChapter.Chapter3_TheGhostNet && !isIvanFreed;
                trappedIvan.RestoreState(shouldIvanBeTrapped, isIvanFreed);
            }

            if (((lagoonZone && lagoonZone.Value >= 0.999f) || isRainDone) && lagoonHealedSequence)
                lagoonHealedSequence.RestoreAsHealed();
            if (gardenZone && gardenZone.Value >= 0.999f && gardenHealedSequence)
                gardenHealedSequence.RestoreAsHealed();
            if (dropOffZone && dropOffZone.Value >= 0.999f && dropOffHealedSequence)
                dropOffHealedSequence.RestoreAsHealed();

            if (savedEndingChoice > 0)
            {
                if (touristCrowd) touristCrowd.ShowAll(savedEndingChoice == 1);
                if (endingFlyover) endingFlyover.ApplyEndingWorldState(savedEndingChoice == 1);
            }

            if (CurrentChapter < StoryChapter.TownMeetingReady && reefTracker && reefTracker.AreAllZonesHealed)
            {
                if (!trappedIvan || isIvanFreed || !trappedIvan.IsActive)
                    CurrentChapter = StoryChapter.TownMeetingReady;
            }
            else if (CurrentChapter < StoryChapter.Chapter3_TheGhostNet && gardenZone && gardenZone.Value >= 0.999f)
            {
                CurrentChapter = StoryChapter.Chapter3_TheGhostNet;
                if (trappedIvan && !isIvanFreed)
                    trappedIvan.Activate(tuning ? tuning.IvanAirSeconds : 120f);
            }

            if (CurrentChapter == StoryChapter.TownMeetingReady)
                GameEvents.RaiseObjectiveChanged("Speak with Pak Hadi or Ivan at the Lifeguard Tower for the Town Meeting");
        }

        DialogueLine MakeLine(string speaker, Texture2D portrait, string text)
        {
            var asset = ScriptableObject.CreateInstance<DialogueLine>();
            asset.speaker = speaker;
            asset.portrait = portrait;
            asset.text = text;
            runtimeLines.Add(asset);
            return asset;
        }
    }
}
