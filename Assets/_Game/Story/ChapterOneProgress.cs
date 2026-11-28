using System.Collections.Generic;

namespace ReefRescue.Story
{
    public class ChapterOneProgress
    {
        readonly HashSet<ChapterOneStep> reached = new HashSet<ChapterOneStep>();

        public ChapterOneStep Furthest { get; private set; }

        public bool HasStarted => reached.Contains(ChapterOneStep.Prologue);

        public bool Has(ChapterOneStep step) => reached.Contains(step);

        public bool Reach(ChapterOneStep step)
        {
            if (step != ChapterOneStep.Prologue && !HasStarted) return false;
            if (!reached.Add(step)) return false;
            if (step > Furthest) Furthest = step;
            return true;
        }

        public static bool IsAtBins(int bagCount, bool underwater, float distance, float radius) =>
            bagCount > 0 && !underwater && distance <= radius;
    }
}
