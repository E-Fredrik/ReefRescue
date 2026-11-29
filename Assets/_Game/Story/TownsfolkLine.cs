using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Story
{
    [Serializable]
    public class TownsfolkLine
    {
        public string speaker;
        public StoryChapter minChapter = StoryChapter.Prologue;
        public StoryChapter maxChapter = StoryChapter.EndingComplete;
        public float minRating;
        public int ending;
        public bool needsTurtleFreed;
        public bool needsIvanTrapped;
        [TextArea(2, 4)] public string text;

        public bool Matches(string who, StoryChapter chapter, float rating, int endingChoice, bool turtleFreed, bool ivanTrapped = false) =>
            string.Equals(speaker, who, StringComparison.OrdinalIgnoreCase)
            && chapter >= minChapter && chapter <= maxChapter
            && rating >= minRating
            && (ending == 0 || ending == endingChoice)
            && (!needsTurtleFreed || turtleFreed)
            && (!needsIvanTrapped || ivanTrapped);

        public static string Pick(IReadOnlyList<TownsfolkLine> table, string who, StoryChapter chapter, float rating, int endingChoice, bool turtleFreed, bool ivanTrapped = false)
        {
            if (table == null) return null;
            foreach (var line in table)
                if (line != null && line.Matches(who, chapter, rating, endingChoice, turtleFreed, ivanTrapped))
                    return DialogueLine.FillRating(line.text, rating);
            return null;
        }
    }
}
