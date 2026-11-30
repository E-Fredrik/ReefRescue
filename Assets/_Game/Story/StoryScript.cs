using System.Collections.Generic;
using ReefRescue.TrashBeach;
using UnityEngine;
using UnityEngine.Serialization;

namespace ReefRescue.Story
{
    [CreateAssetMenu(fileName = "SO_StoryScript", menuName = "Reef Rescue/Story Script")]
    public class StoryScript : ScriptableObject
    {
        [Header("Chapter Banners")]
        [SerializeField] private StoryCard chapter2Banner;
        [SerializeField] private StoryCard chapter3Banner;
        [SerializeField] private StoryCard townMeetingBanner;

        [Header("Cards")]
        [SerializeField] private StoryCard rainCard;
        [SerializeField] private StoryCard morningCard;
        [SerializeField] private StoryCard radioWakeCard;
        [SerializeField] private StoryCard backupAirCard;
        [SerializeField] private StoryCard seasonLaterCard;

        [Header("Objectives")]
        [SerializeField] private string chapter2TalkObjective;
        [SerializeField] private string chapter2HealObjective;
        [SerializeField] private string chapter2StormObjective = "Clear the storm trash from the lagoon ({count} left)";
        [SerializeField] private string chapter3Objective;
        [SerializeField] private string freeIvanObjective;
        [SerializeField, FormerlySerializedAs("zone3Objective")] private string healZoneObjective;
        [SerializeField] private string townMeetingObjective;
        [SerializeField] private string endingAObjective;
        [SerializeField] private string endingBObjective;

        [Header("Chapter 2")]
        [SerializeField] private DialogueLine[] chapter2IvanLines;
        [SerializeField] private DialogueLine[] sariChapter2Lines;
        [SerializeField] private DialogueLine[] dartoChapter2Lines;

        [Header("Chapter 3")]
        [SerializeField] private DialogueLine[] chapter3RadioLines;
        [SerializeField] private DialogueLine[] ivanFreedWithTurtleLines;
        [SerializeField] private DialogueLine[] ivanFreedAloneLines;

        [Header("Town Meeting")]
        [SerializeField] private DialogueLine[] meetingOpeningLines;
        [SerializeField] private DialogueLine evidenceCups;
        [SerializeField] private DialogueLine evidenceDrain;
        [SerializeField] private DialogueLine evidenceNets;
        [SerializeField] private DialogueLine evidenceTurtle;
        [SerializeField] private DialogueLine evidenceTourists;
        [SerializeField] private DialogueLine evidenceNone;
        [SerializeField] private DialogueLine dartoMeetingTurtleLine;
        [SerializeField] private DialogueLine dartoMeetingLine;
        [SerializeField] private DialogueLine ivanMeetingRatingLine;

        [Header("Endings")]
        [SerializeField] private DialogueLine[] endingATownLines;
        [SerializeField] private DialogueLine[] endingABadgeLines;
        [SerializeField] private DialogueLine[] endingBTownLines;
        [SerializeField] private DialogueLine[] endingBBadgeLines;

        [Header("Townsfolk Chat")]
        [SerializeField] private TownsfolkLine[] townsfolkLines;

        public StoryCard Chapter2Banner => chapter2Banner;
        public StoryCard Chapter3Banner => chapter3Banner;
        public StoryCard TownMeetingBanner => townMeetingBanner;
        public StoryCard RainCard => rainCard;
        public StoryCard MorningCard => morningCard;
        public StoryCard RadioWakeCard => radioWakeCard;
        public StoryCard BackupAirCard => backupAirCard;
        public StoryCard SeasonLaterCard => seasonLaterCard;
        public string Chapter2TalkObjective => chapter2TalkObjective;
        public string Chapter2HealObjective => chapter2HealObjective;
        public string Chapter2StormObjective => chapter2StormObjective;
        public string Chapter3Objective => chapter3Objective;
        public string FreeIvanObjective => freeIvanObjective;
        public string HealZoneObjective => healZoneObjective;
        public string TownMeetingObjective => townMeetingObjective;
        public string EndingAObjective => endingAObjective;
        public string EndingBObjective => endingBObjective;
        public DialogueLine[] Chapter2IvanLines => chapter2IvanLines;
        public DialogueLine[] SariChapter2Lines => sariChapter2Lines;
        public DialogueLine[] DartoChapter2Lines => dartoChapter2Lines;
        public DialogueLine[] Chapter3RadioLines => chapter3RadioLines;
        public DialogueLine[] IvanFreedWithTurtleLines => ivanFreedWithTurtleLines;
        public DialogueLine[] IvanFreedAloneLines => ivanFreedAloneLines;
        public DialogueLine[] MeetingOpeningLines => meetingOpeningLines;
        public DialogueLine DartoMeetingTurtleLine => dartoMeetingTurtleLine;
        public DialogueLine DartoMeetingLine => dartoMeetingLine;
        public DialogueLine IvanMeetingRatingLine => ivanMeetingRatingLine;
        public DialogueLine[] EndingATownLines => endingATownLines;
        public DialogueLine[] EndingABadgeLines => endingABadgeLines;
        public DialogueLine[] EndingBTownLines => endingBTownLines;
        public DialogueLine[] EndingBBadgeLines => endingBBadgeLines;
        public IReadOnlyList<TownsfolkLine> TownsfolkLines => townsfolkLines;

        public List<DialogueLine> EvidenceLines(IReadOnlyCollection<TrashSource> sources, bool turtleFreed)
        {
            var lines = new List<DialogueLine>();
            AddIf(lines, Has(sources, TrashSource.SarisShack), evidenceCups);
            AddIf(lines, Has(sources, TrashSource.StormDrain), evidenceDrain);
            AddIf(lines, Has(sources, TrashSource.FishingBoats), evidenceNets);
            AddIf(lines, turtleFreed, evidenceTurtle);
            AddIf(lines, Has(sources, TrashSource.Tourists), evidenceTourists);
            if (lines.Count == 0) AddIf(lines, true, evidenceNone);
            return lines;
        }

        static void AddIf(List<DialogueLine> lines, bool condition, DialogueLine line)
        {
            if (condition && line) lines.Add(line);
        }

        static bool Has(IReadOnlyCollection<TrashSource> sources, TrashSource source)
        {
            if (sources == null) return false;
            foreach (var s in sources)
                if (s == source) return true;
            return false;
        }
    }
}
