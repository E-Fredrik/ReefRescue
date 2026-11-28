using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ReefRescue.Core
{
    [Serializable]
    public class SaveSlotData
    {
        public string slotId;
        public string slotName;
        public string lastPlayedUtc;
        public int coins;
        public int tankLevel;
        public int bagLevel;
        public int finsLevel;
        public bool hasTorch;
        public bool hasNetCutter;
        public bool hasArmor;
        public float armorDurability;
        public bool hasDangerGoggles;
        public bool hasTrashScanner;
        public float zone1Health;
        public float zone2Health;
        public float zone3Health;
        public float beachRating;
        public int storyStep;
        public int storyChapter;
        public int pendingStoryTransition;
        public bool rainNightDone;
        public bool turtleFreed;
        public bool ivanFreed;
        public int endingChoice;
        public bool sariChapter2Heard;
        public bool dartoChapter2Heard;
        public int tutorialStep;
        public bool tutorialDone;
        public string tutorialStageName;
        public Vector3 playerPos;
        public float playerYaw;
        public List<string> bagTrashNames = new List<string>();
        public List<string> discoveredTrashNames = new List<string>();
        public List<string> collectedTrashIds = new List<string>();
        public List<int> plantedSpotIndices = new List<int>();
        public List<int> zone2PlantedIndices = new List<int>();
        public List<int> zone3PlantedIndices = new List<int>();
    }

    public static class GameSaveSystem
    {
        public static string DefaultDirectory => Path.Combine(Application.persistentDataPath, "ReefRescueSaves");

        public static SaveSlotData CreateSlot(string displayName, string directory = null)
        {
            var id = $"slot_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N").Substring(0, 4)}";
            var slot = new SaveSlotData
            {
                slotId = id,
                slotName = string.IsNullOrWhiteSpace(displayName) ? "Dive File" : displayName.Trim(),
                lastPlayedUtc = DateTime.UtcNow.ToString("O"),
                coins = 0,
                playerPos = new Vector3(0f, 0.9f, -20f),
                playerYaw = 0f
            };
            Save(slot, directory);
            return slot;
        }

        public static void Save(SaveSlotData data, string directory = null)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.slotId)) return;
            var dir = ResolveDirectory(directory);
            var path = SlotPath(dir, data.slotId);
            if (string.IsNullOrEmpty(path)) return;
            Directory.CreateDirectory(dir);
            data.lastPlayedUtc = DateTime.UtcNow.ToString("O");
            var json = JsonUtility.ToJson(data, true);
            File.WriteAllText(path, json);
        }

        public static SaveSlotData Load(string slotId, string directory = null)
        {
            if (string.IsNullOrWhiteSpace(slotId)) return null;
            var path = SlotPath(ResolveDirectory(directory), slotId);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                var json = File.ReadAllText(path);
                var slot = JsonUtility.FromJson<SaveSlotData>(json);
                if (slot == null || string.IsNullOrWhiteSpace(slot.slotId)) return null;
                return slot;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameSaveSystem] Failed reading {path}: {ex.Message}");
                return null;
            }
        }

        public static List<SaveSlotData> ListSlots(string directory = null)
        {
            var dir = ResolveDirectory(directory);
            var list = new List<SaveSlotData>();
            if (!Directory.Exists(dir)) return list;
            foreach (var file in Directory.GetFiles(dir, "*.json"))
            {
                try
                {
                    var slot = JsonUtility.FromJson<SaveSlotData>(File.ReadAllText(file));
                    if (slot != null && !string.IsNullOrWhiteSpace(slot.slotId))
                        list.Add(slot);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GameSaveSystem] Skipped unreadable save {file}: {ex.Message}");
                }
            }
            list.Sort((a, b) => string.Compare(b.lastPlayedUtc, a.lastPlayedUtc, StringComparison.Ordinal));
            return list;
        }

        public static SaveSlotData GetLatest(string directory = null)
        {
            var list = ListSlots(directory);
            return list.Count > 0 ? list[0] : null;
        }

        public static bool Delete(string slotId, string directory = null)
        {
            if (string.IsNullOrWhiteSpace(slotId)) return false;
            var path = SlotPath(ResolveDirectory(directory), slotId);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
            File.Delete(path);
            return true;
        }

        public static string NextDefaultSlotName(string directory = null)
        {
            return SaveSlotRules.NextSlotName(ListSlots(directory).Select(slot => slot.slotName));
        }

        static string ResolveDirectory(string directory) => string.IsNullOrEmpty(directory) ? DefaultDirectory : directory;

        static string SlotPath(string dir, string slotId)
        {
            var safe = new string((slotId ?? string.Empty).Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-').ToArray());
            if (string.IsNullOrEmpty(safe)) return null;
            return Path.Combine(dir, safe + ".json");
        }
    }
}
