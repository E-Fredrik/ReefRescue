using UnityEngine;

namespace ReefRescue.Story
{
    [CreateAssetMenu(fileName = "SO_ChapterOne", menuName = "Reef Rescue/Chapter One Script")]
    public class ChapterOneScript : ScriptableObject
    {
        [SerializeField] private string prologueEyebrow = "Prologue";
        [SerializeField] private string prologueTitle = "The Last Trainee";
        [SerializeField] private string chapterEyebrow = "Chapter 1 · Lagoon";
        [SerializeField] private string chapterTitle = "First Dive";
        [SerializeField] private float binsRadius = 6f;
        [SerializeField] private StoryBeat[] beats;

        public string PrologueEyebrow => prologueEyebrow;
        public string PrologueTitle => prologueTitle;
        public string ChapterEyebrow => chapterEyebrow;
        public string ChapterTitle => chapterTitle;
        public float BinsRadius => binsRadius;

        public StoryBeat Beat(ChapterOneStep step)
        {
            if (beats == null) return null;
            foreach (var beat in beats)
                if (beat.step == step) return beat;
            return null;
        }
    }
}
