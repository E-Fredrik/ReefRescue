using System;

namespace ReefRescue.Story
{
    [Serializable]
    public class StoryBeat
    {
        public ChapterOneStep step;
        public string objective;
        public DialogueLine[] lines;
    }
}
