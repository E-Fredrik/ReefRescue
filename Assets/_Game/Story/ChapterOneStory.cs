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

        readonly ChapterOneProgress progress = new ChapterOneProgress();
        readonly Queue<DialogueLine[]> pending = new Queue<DialogueLine[]>();
        int bagCount;

        public ChapterOneProgress Progress => progress;

        void OnEnable()
        {
            GameEvents.BagChanged += OnBagChanged;
            GameEvents.TrashSorted += OnTrashSorted;
            GameEvents.ZoneHealed += OnZoneHealed;
            swim.UnderwaterChanged += OnUnderwaterChanged;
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
            if (!menus || menus.HasStarted) Begin();
        }

        void Update()
        {
            if (!progress.Has(ChapterOneStep.AtBins) && bins &&
                ChapterOneProgress.IsAtBins(bagCount, swim.IsUnderwater, Vector3.Distance(swim.transform.position, bins.position), script.BinsRadius))
                Reach(ChapterOneStep.AtBins);

            if (pending.Count > 0 && !dialogue.IsOpen && (!menus || !menus.IsMenuOpen))
                dialogue.Play(pending.Dequeue());
        }

        void Begin()
        {
            if (!Reach(ChapterOneStep.Prologue)) return;
            hud.ShowChapter(script.PrologueEyebrow, script.PrologueTitle);
            GameEvents.RaiseChapterStarted(0);
        }

        void OnUnderwaterChanged(bool underwater)
        {
            if (!underwater || !Reach(ChapterOneStep.FirstDive)) return;
            hud.ShowChapter(script.ChapterEyebrow, script.ChapterTitle);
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
            if (zone == ZoneId.Lagoon) Reach(ChapterOneStep.LagoonHealed);
        }

        bool Reach(ChapterOneStep step)
        {
            if (!progress.Reach(step)) return false;
            var beat = script.Beat(step);
            if (beat == null) return true;
            if (step == progress.Furthest) GameEvents.RaiseObjectiveChanged(beat.objective);
            if (beat.lines != null && beat.lines.Length > 0) pending.Enqueue(beat.lines);
            return true;
        }
    }
}
