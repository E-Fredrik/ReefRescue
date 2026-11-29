using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Story
{
    public class ChapterOneStory : MonoBehaviour
    {
        [SerializeField] private ChapterOneScript script;
        [SerializeField] private DialogueBox dialogue;
        [SerializeField] private GameHud hud;
        [SerializeField] private GameMenus menus;
        [SerializeField] private SwimController swim;
        [SerializeField] private Transform bins;
        [SerializeField] private Transform ivan;
        [SerializeField] private StoryManager storyManager;
        [SerializeField] private MainMenuHeroCamera heroCamera;

        readonly ChapterOneProgress progress = new ChapterOneProgress();
        readonly Queue<DialogueLine[]> pending = new Queue<DialogueLine[]>();
        int bagCount;
        bool introPlayed;

        public ChapterOneProgress Progress => progress;
        public int CurrentStepIndex => (int)progress.Furthest;

        bool PastChapterOne => storyManager && storyManager.CurrentChapter >= StoryChapter.Chapter2_WhereItComesFrom;

        void Awake()
        {
            if (!storyManager) storyManager = GetComponent<StoryManager>();
            if (!storyManager) storyManager = FindAnyObjectByType<StoryManager>(FindObjectsInactive.Include);
            if (!heroCamera)
                heroCamera = FindFirstObjectByType<MainMenuHeroCamera>(FindObjectsInactive.Include);
        }

        void OnEnable()
        {
            GameEvents.BagChanged += OnBagChanged;
            GameEvents.TrashSorted += OnTrashSorted;
            GameEvents.ZoneHealed += OnZoneHealed;
            if (swim) swim.UnderwaterChanged += OnUnderwaterChanged;
            if (menus) menus.Started += Begin;
        }

        void OnDisable()
        {
            GameEvents.BagChanged -= OnBagChanged;
            GameEvents.TrashSorted -= OnTrashSorted;
            GameEvents.ZoneHealed -= OnZoneHealed;
            if (swim) swim.UnderwaterChanged -= OnUnderwaterChanged;
            if (menus) menus.Started -= Begin;
        }

        void Start()
        {
            if (GameSessionController.HasPendingSession) return;
            if (!menus || menus.HasStarted) Begin();
        }

        void Update()
        {
            if (!progress.Has(ChapterOneStep.AtBins) && bins && swim &&
                ChapterOneProgress.IsAtBins(bagCount, swim.IsUnderwater, Vector3.Distance(swim.transform.position, bins.position), script.BinsRadius))
                Reach(ChapterOneStep.AtBins);

            if (PastChapterOne) pending.Clear();
            if (pending.Count > 0 && dialogue && !dialogue.IsOpen &&
                !CutsceneState.IsActive &&
                !ModalUiCoordinator.HasOpenModal &&
                (!menus || (!menus.IsMenuOpen && !menus.IsTransitioning)) &&
                (!heroCamera || !heroCamera.IsBlending) &&
                (!storyManager || !storyManager.IsSequenceRunning))
                dialogue.Play(pending.Dequeue());
        }

        public void RestoreStep(int stepIndex)
        {
            introPlayed = true;
            for (var s = 0; s <= stepIndex && s <= (int)ChapterOneStep.LagoonHealed; s++)
            {
                var step = (ChapterOneStep)s;
                progress.Reach(step);
                if (s == stepIndex)
                {
                    var beat = script ? script.Beat(step) : null;
                    if (beat != null) GameEvents.RaiseObjectiveChanged(beat.objective);
                }
            }
            pending.Clear();
        }

        public void ShowPrologueBanner()
        {
            if (hud && script) hud.ShowChapter(script.PrologueEyebrow, script.PrologueTitle);
        }

        public DialogueLine[] GetPrologueLines() => BeatLines(ChapterOneStep.Prologue);

        public DialogueLine[] GetLagoonHealedLines() => BeatLines(ChapterOneStep.LagoonHealed);

        DialogueLine[] BeatLines(ChapterOneStep step)
        {
            var beat = script ? script.Beat(step) : null;
            return beat != null && beat.lines != null ? beat.lines : System.Array.Empty<DialogueLine>();
        }

        void Begin()
        {
            if (introPlayed) return;
            introPlayed = true;
            if (!Reach(ChapterOneStep.Prologue, queueLines: false)) return;

            if (storyManager != null)
            {
                storyManager.BeginNewGameOpening(this);
                return;
            }

            if (swim && ivan)
            {
                var toIvan = ivan.position - swim.transform.position;
                toIvan.y = 0f;
                if (toIvan.sqrMagnitude > 0.25f)
                {
                    var yaw = Quaternion.LookRotation(toIvan.normalized, Vector3.up).eulerAngles.y;
                    swim.SetPitchAndYaw(yaw, -4f);
                }
            }

            ShowPrologueBanner();
            GameEvents.RaiseChapterStarted(0);
            pending.Enqueue(GetPrologueLines());
        }

        void OnUnderwaterChanged(bool underwater)
        {
            if (!underwater || !Reach(ChapterOneStep.FirstDive)) return;
            if (hud && script) hud.ShowChapter(script.ChapterEyebrow, script.ChapterTitle);
            GameEvents.RaiseChapterStarted(1);
        }

        void OnBagChanged(int count, int capacity)
        {
            bagCount = count;
            if (GameHud.IsBagFull(count, capacity)) Reach(ChapterOneStep.BagFull);
        }

        void OnTrashSorted(BinType bin, bool correct) => Reach(ChapterOneStep.FirstSort);

        void OnZoneHealed(ZoneId zone)
        {
            if (zone == ZoneId.Lagoon) Reach(ChapterOneStep.LagoonHealed, queueLines: storyManager == null);
        }

        bool Reach(ChapterOneStep step, bool queueLines = true)
        {
            if (!progress.Reach(step)) return false;
            var beat = script ? script.Beat(step) : null;
            if (beat == null || PastChapterOne) return true;
            if (step == progress.Furthest) GameEvents.RaiseObjectiveChanged(beat.objective);
            if (queueLines && beat.lines != null && beat.lines.Length > 0) pending.Enqueue(beat.lines);
            return true;
        }
    }
}
