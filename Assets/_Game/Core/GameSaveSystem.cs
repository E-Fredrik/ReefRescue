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
        public float playerHealth;
        public float ivanAir;
        public List<string> bagTrashNames = new List<string>();
        public List<string> discoveredTrashNames = new List<string>();
        public List<int> discoveredTrashCounts = new List<int>();
        public List<string> collectedTrashIds = new List<string>();
        public List<SpilledTrashSave> spilledTrash = new List<SpilledTrashSave>();
        public List<int> plantedSpotIndices = new List<int>();
        public List<int> zone2PlantedIndices = new List<int>();
        public List<int> zone3PlantedIndices = new List<int>();
    }

    public static class GameSaveSystem
    {
        const string Extension = ".json";
        const string BackupSuffix = ".bak";
        const string TempSuffix = ".tmp";

        public static string DefaultDirectory => Path.Combine(Application.persistentDataPath, "ReefRescueSaves");

        public static SaveSlotData NewSlot(string displayName) => new SaveSlotData
        {
            slotId = $"slot_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N").Substring(0, 4)}",
            slotName = string.IsNullOrWhiteSpace(displayName) ? "Dive File" : displayName.Trim(),
            lastPlayedUtc = DateTime.UtcNow.ToString("O"),
            coins = 0,
            playerPos = new Vector3(0f, 0.9f, -20f),
            playerYaw = 0f
        };

        public static SaveSlotData CreateSlot(string displayName, string directory = null)
        {
            var slot = NewSlot(displayName);
            Save(slot, directory);
            return slot;
        }

        public static bool Save(SaveSlotData data, string directory = null)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.slotId)) return false;
            var dir = ResolveDirectory(directory);
            var path = SlotPath(dir, data.slotId);
            if (string.IsNullOrEmpty(path)) return false;
            var temp = path + TempSuffix;
            try
            {
                Directory.CreateDirectory(dir);
                data.lastPlayedUtc = DateTime.UtcNow.ToString("O");
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                ReplaceKeepingBackup(temp, path, path + BackupSuffix);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameSaveSystem] Failed writing {path}: {ex.Message}");
                TryDelete(temp);
                return false;
            }
        }

        static void ReplaceKeepingBackup(string temp, string path, string backup)
        {
            if (!File.Exists(path))
            {
                File.Move(temp, path);
                return;
            }
            try
            {
                File.Replace(temp, path, backup, true);
            }
            catch (Exception ex) when (ex is IOException || ex is PlatformNotSupportedException)
            {
                if (File.Exists(path))
                {
                    File.Copy(path, backup, true);
                    File.Delete(path);
                }
                File.Move(temp, path);
            }
        }

        public static SaveSlotData Load(string slotId, string directory = null)
        {
            if (string.IsNullOrWhiteSpace(slotId)) return null;
            var id = SafeId(slotId);
            if (string.IsNullOrEmpty(id)) return null;
            var path = Path.Combine(ResolveDirectory(directory), id + Extension);
            return Read(path, id) ?? Read(path + BackupSuffix, id);
        }

        static SaveSlotData Read(string path, string id)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var slot = JsonUtility.FromJson<SaveSlotData>(File.ReadAllText(path));
                if (slot == null || string.IsNullOrWhiteSpace(slot.slotId)) return null;
                slot.slotId = id;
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
            try
            {
                if (!Directory.Exists(dir)) return list;
                var ids = new HashSet<string>();
                foreach (var file in Directory.GetFiles(dir, "*" + Extension))
                    ids.Add(Path.GetFileNameWithoutExtension(file));
                foreach (var file in Directory.GetFiles(dir, "*" + Extension + BackupSuffix))
                    ids.Add(Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(file)));
                foreach (var id in ids)
                {
                    if (SafeId(id) != id)
                    {
                        Debug.LogWarning($"[GameSaveSystem] Skipped save with an unusable file name: {id}");
                        continue;
                    }
                    var slot = Load(id, dir);
                    if (slot != null) list.Add(slot);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameSaveSystem] Could not list saves in {dir}: {ex.Message}");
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
            if (string.IsNullOrEmpty(path)) return false;
            try
            {
                if (!File.Exists(path) && !File.Exists(path + BackupSuffix)) return false;
                File.Delete(path);
                File.Delete(path + BackupSuffix);
                File.Delete(path + TempSuffix);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameSaveSystem] Failed deleting {path}: {ex.Message}");
                return false;
            }
        }

        public static string NextDefaultSlotName(string directory = null)
        {
            return SaveSlotRules.NextSlotName(ListSlots(directory).Select(slot => slot.slotName));
        }

        static string ResolveDirectory(string directory) => string.IsNullOrEmpty(directory) ? DefaultDirectory : directory;

        static string SafeId(string slotId) =>
            new string((slotId ?? string.Empty).Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == ' ' || c == '(' || c == ')').ToArray()).Trim();

        static string SlotPath(string dir, string slotId)
        {
            var safe = SafeId(slotId);
            return string.IsNullOrEmpty(safe) ? null : Path.Combine(dir, safe + Extension);
        }

        static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameSaveSystem] Could not remove {path}: {ex.Message}");
            }
        }
    }
}
