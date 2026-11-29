using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Core
{
    public static class SaveSlotRules
    {
        public const int MaxSlots = 3;
        public const string SlotsFullMessage = "All 3 files are full. Delete one to start fresh.";

        public static bool CanCreateSlot(int slotCount) => slotCount < MaxSlots;

        public static string NextSlotName(IEnumerable<string> existingNames)
        {
            var taken = new HashSet<string>(existingNames ?? new string[0]);
            var number = 1;
            while (taken.Contains($"Dive {number}")) number++;
            return $"Dive {number}";
        }

        public static string ChapterName(int chapter) => chapter switch
        {
            <= 0 => "Prologue",
            1 => "Chapter 1",
            2 => "Chapter 2",
            3 => "Chapter 3",
            4 => "Town meeting",
            _ => "Ending"
        };

        public static int ReefPercent(SaveSlotData slot) =>
            slot == null ? 0 : Mathf.Clamp(Mathf.RoundToInt((slot.zone1Health + slot.zone2Health + slot.zone3Health) / 3f * 100f), 0, 100);

        public static string Summary(SaveSlotData slot) =>
            slot == null
                ? "Empty dive"
                : $"{ChapterName(slot.storyChapter)} · {Mathf.Max(0, slot.coins)} coins · {ReefPercent(slot)}% reef · {Mathf.Clamp(Mathf.RoundToInt(slot.beachRating), 0, 100)} rating";

        public static string ContinueSummary(SaveSlotData slot) =>
            slot == null ? "Empty dive" : $"{slot.slotName} · {ChapterName(slot.storyChapter)} · {ReefPercent(slot)}% reef";

        public static float EffectiveZoneHealth(float savedHealth, ZoneId zone, IEnumerable<SpilledTrashSave> spilled)
        {
            var total = savedHealth;
            if (spilled != null)
                foreach (var item in spilled)
                    if (item != null && item.zone == zone) total += Mathf.Max(0f, item.zoneHealthTaken);
            return Mathf.Min(1f, total);
        }

        public static bool ShouldAutosaveOnSurface(float now, float lastAutosaveTime, float cooldownSeconds) =>
            now - lastAutosaveTime >= cooldownSeconds;
    }
}
