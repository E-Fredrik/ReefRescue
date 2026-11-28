using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Townsfolk;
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
        readonly List<DialogueLine> runtimeLines = new List<DialogueLine>();
        int bagCount;
        bool introPlayed;

        public ChapterOneProgress Progress => progress;
        public int CurrentStepIndex => (int)progress.Furthest;

        void Awake()
        {
            if (!storyManager)
                storyManager = GetComponent<StoryManager>() ?? FindFirstObjectByType<StoryManager>(FindObjectsInactive.Include);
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

        void OnDestroy()
        {
            foreach (var line in runtimeLines)
                if (line) Destroy(line);
            runtimeLines.Clear();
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

            if (pending.Count > 0 && dialogue && !dialogue.IsOpen &&
                !CutsceneState.IsActive &&
                (!menus || (!menus.IsMenuOpen && !menus.IsTransitioning)) &&
                (!heroCamera || !heroCamera.IsBlending) &&
                (!storyManager || !storyManager.IsSequenceRunning))
            {
                Townsperson.TalkOnly("Ivan");
                dialogue.Play(pending.Dequeue(), () => Townsperson.StopAll());
            }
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

        public DialogueLine[] GetPrologueLines()
        {
            var beat = script ? script.Beat(ChapterOneStep.Prologue) : null;
            var ivanPortrait = beat != null && beat.lines != null && beat.lines.Length > 0 ? beat.lines[0].portrait : null;
            var lines = new List<DialogueLine>
            {
                MakeStoryLine("Pelangi Bay", ivanPortrait,
                    "Summer tourism keeps Pelangi Bay alive, yet storms and runaway beach litter have left the lagoon bleached and silent."),
                MakeStoryLine("Pelangi Bay", ivanPortrait,
                    "As the station's last trainee lifeguard, your job starts today: dive in, recover the trash, and help the reef bloom again.")
            };
            if (beat != null && beat.lines != null) lines.AddRange(beat.lines);
            return lines.ToArray();
        }

        public DialogueLine[] GetLagoonHealedLines()
        {
            var beat = script ? script.Beat(ChapterOneStep.LagoonHealed) : null;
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

            // Face Ivan briefly on beach when starting new dive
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

        DialogueLine MakeStoryLine(string speakerName, Texture2D portraitTexture, string lineText)
        {
            var asset = ScriptableObject.CreateInstance<DialogueLine>();
            asset.speaker = speakerName;
            asset.portrait = portraitTexture;
            asset.text = lineText;
            runtimeLines.Add(asset);
            return asset;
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
            if (beat == null) return true;
            if (step == progress.Furthest) GameEvents.RaiseObjectiveChanged(beat.objective);
            if (queueLines && beat.lines != null && beat.lines.Length > 0) pending.Enqueue(beat.lines);
            return true;
        }
    }
}
