using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using ReefRescue.Player;
using ReefRescue.Reef;
using ReefRescue.Story;
using ReefRescue.TrashBeach;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ReefRescue.Core
{
    [DefaultExecutionOrder(-100)]
    public class GameSessionController : MonoBehaviour
    {
        public static GameSessionController Instance { get; private set; }
        public static string PendingSlotId { get; private set; }
        public static bool PendingStartNewGame { get; private set; }
        public static bool HasPendingSession => !string.IsNullOrEmpty(PendingSlotId) || PendingStartNewGame;
        static string PendingSlotName;

        [SerializeField] private SwimController swim;
        [SerializeField] private Wallet wallet;
        [SerializeField] private Shop shop;
        [SerializeField] private TrashLog trashLog;
        [SerializeField] private TrashCollector collector;
        [SerializeField] private ChapterOneStory story;
        [SerializeField] private TutorialGuide tutorial;
        [SerializeField] private ZoneHealth lagoonZone;
        [SerializeField] private ZoneHealth gardenZone;
        [SerializeField] private ZoneHealth dropOffZone;
        [SerializeField] private BeachRating beachRating;
        [SerializeField] private StoryManager storyManager;
        [SerializeField] private ReefProgressTracker reefTracker;
        [SerializeField] private ReefRescue.Creatures.TrappedSeaTurtle trappedTurtle;
        [SerializeField] private TrappedIvan trappedIvan;
        [SerializeField] private GameMenus menus;
        [SerializeField] private MainMenuHeroCamera heroCamera;
        [SerializeField] private float surfaceAutosaveCooldownSeconds = 30f;
        [SerializeField] private int targetFrameRate = 60;
        [SerializeField] private string saveFailedTitle = "Could not save";
        [SerializeField] private string saveFailedDetail = "Your dive goes on. Free some disk space, then save again.";
        [SerializeField] private float saveFailedSeconds = 4f;

        string activeSlotId;
        string activeSlotName;
        bool hasEnteredPlay;
        bool pendingAutosave;
        float lastSurfaceAutosaveTime = float.NegativeInfinity;
        TrashSpill spill;
        PlayerHealth health;

        public string ActiveSlotId => activeSlotId;
        public static bool CanStartNewGame => SaveSlotRules.CanCreateSlot(GameSaveSystem.ListSlots().Count);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            PendingSlotId = null;
            PendingStartNewGame = false;
            PendingSlotName = null;
            Instance = null;
        }

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = targetFrameRate;
            if (collector) spill = collector.GetComponent<TrashSpill>();
            if (swim) health = swim.GetComponent<PlayerHealth>();
        }

        public static bool CanAutosave(bool enteredPlay, string slotId, bool cutsceneActive, bool storySequenceRunning) =>
            enteredPlay && !string.IsNullOrEmpty(slotId) && !cutsceneActive && !storySequenceRunning;

        bool AutosaveAllowed => CanAutosave(hasEnteredPlay, activeSlotId, CutsceneState.IsActive, StorySequenceRunning);

        bool StorySequenceRunning => storyManager && storyManager.IsSequenceRunning;

        public bool CanSaveNow => hasEnteredPlay && !CutsceneState.IsActive && !StorySequenceRunning;

        void OnEnable()
        {
            GameEvents.TrashSorted += OnSortAutoSave;
            GameEvents.ZoneHealed += OnZoneAutoSave;
            if (shop) shop.Upgraded += OnShopAutoSave;
            if (swim) swim.UnderwaterChanged += OnUnderwaterChanged;
        }

        void OnDisable()
        {
            pendingAutosave = false;
            GameEvents.TrashSorted -= OnSortAutoSave;
            GameEvents.ZoneHealed -= OnZoneAutoSave;
            if (shop) shop.Upgraded -= OnShopAutoSave;
            if (swim) swim.UnderwaterChanged -= OnUnderwaterChanged;
        }

        void Start()
        {
            if (!string.IsNullOrEmpty(PendingSlotId))
            {
                var slot = GameSaveSystem.Load(PendingSlotId);
                PendingSlotId = null;
                if (slot != null)
                    BeginLoadedSession(slot);
                return;
            }

            if (PendingStartNewGame)
            {
                PendingStartNewGame = false;
                var requestedName = PendingSlotName;
                PendingSlotName = null;
                BeginNewSession(requestedName);
            }
        }

        void OnSortAutoSave(BinType b, bool ok) => RequestAutosave();

        void OnZoneAutoSave(ZoneId z) => RequestAutosave();

        void OnShopAutoSave(UpgradeKind k) => RequestAutosave();

        void RequestAutosave()
        {
            if (!AutosaveAllowed || pendingAutosave || !isActiveAndEnabled) return;
            pendingAutosave = true;
            StartCoroutine(DeferredAutosave());
        }

        IEnumerator DeferredAutosave()
        {
            yield return null;
            pendingAutosave = false;
            if (AutosaveAllowed) SaveCurrent();
        }

        void OnApplicationQuit()
        {
            if (AutosaveAllowed) SaveCurrent();
        }

        void OnUnderwaterChanged(bool underwater)
        {
            if (underwater || !AutosaveAllowed || (swim && swim.IsLocked)) return;
            if (!SaveSlotRules.ShouldAutosaveOnSurface(Time.unscaledTime, lastSurfaceAutosaveTime, surfaceAutosaveCooldownSeconds)) return;
            lastSurfaceAutosaveTime = Time.unscaledTime;
            SaveCurrent();
        }

        public void ContinueLatest()
        {
            var latest = GameSaveSystem.GetLatest();
            if (latest == null)
            {
                StartNewGame(null);
                return;
            }
            LoadSlot(latest.slotId);
        }

        public bool StartNewGame(string slotName = null)
        {
            if (!CanStartNewGame) return false;

            if (hasEnteredPlay)
            {
                PendingSlotId = null;
                PendingStartNewGame = true;
                PendingSlotName = slotName;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return true;
            }

            BeginNewSession(slotName);
            return true;
        }

        void BeginNewSession(string slotName)
        {
            var resolvedName = string.IsNullOrWhiteSpace(slotName) ? GameSaveSystem.NextDefaultSlotName() : slotName;
            var created = GameSaveSystem.NewSlot(resolvedName);
            activeSlotId = created.slotId;
            activeSlotName = created.slotName;
            if (!GameSaveSystem.Save(created)) ShowSaveFailed();
            hasEnteredPlay = true;
            TrashScanner.SetOwned(false);
            if (swim) swim.ForceGroundSnap();
            if (menus) menus.StartNewGameFromMainMenu();
            if (storyManager) storyManager.BeginNewGameOpening(story);
            else if (heroCamera) heroCamera.TransitionToPlayer();
        }

        public void LoadSlot(string slotId)
        {
            var slot = GameSaveSystem.Load(slotId);
            if (slot == null) return;

            if (hasEnteredPlay)
            {
                PendingSlotId = slotId;
                PendingStartNewGame = false;
                PendingSlotName = null;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }

            BeginLoadedSession(slot);
        }

        void BeginLoadedSession(SaveSlotData slot)
        {
            ApplySlot(slot);
            hasEnteredPlay = true;
            if (menus) menus.CloseMainMenuWithoutNewIntro();
            if (heroCamera) heroCamera.TransitionToPlayer();
            if (storyManager) storyManager.ResumeStoryAfterLoad();
        }

        public bool SaveCurrent() => CanSaveNow && SaveStoryBeat();

        public bool SaveStoryBeat()
        {
            try
            {
                if (string.IsNullOrEmpty(activeSlotId))
                {
                    if (!CanStartNewGame) return false;
                    var created = GameSaveSystem.NewSlot(GameSaveSystem.NextDefaultSlotName());
                    activeSlotId = created.slotId;
                    activeSlotName = created.slotName;
                }
                if (GameSaveSystem.Save(BuildSaveData())) return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameSessionController] Save failed: {ex.Message}");
            }
            ShowSaveFailed();
            return false;
        }

        void ShowSaveFailed() => SpillToast.ShowActive(saveFailedTitle, saveFailedDetail, saveFailedSeconds, true);

        SaveSlotData BuildSaveData()
        {
            var tools = swim ? swim.GetComponent<DiverTools>() : null;
            var armor = swim ? swim.GetComponent<ReefRescue.Creatures.Armor>() : null;
            var goggles = swim ? swim.GetComponent<ReefRescue.Creatures.DangerGoggles>() : null;

            var data = new SaveSlotData
            {
                slotId = activeSlotId,
                slotName = !string.IsNullOrWhiteSpace(activeSlotName) ? activeSlotName : "Dive File",
                coins = wallet ? wallet.Balance : 0,
                tankLevel = shop ? shop.Level(UpgradeKind.Tank) : 0,
                bagLevel = shop ? shop.Level(UpgradeKind.Bag) : 0,
                finsLevel = shop ? shop.Level(UpgradeKind.Fins) : 0,
                hasTorch = tools && tools.Has(ToolKind.Torch),
                hasNetCutter = tools && tools.Has(ToolKind.NetCutter),
                hasArmor = armor && armor.IsOwned,
                armorDurability = armor ? armor.Durability : 0f,
                hasDangerGoggles = goggles && goggles.IsEquipped,
                hasTrashScanner = shop && shop.Level(UpgradeKind.TrashScanner) > 0,
                zone1Health = lagoonZone ? lagoonZone.Value : 0f,
                zone2Health = gardenZone ? gardenZone.Value : 0f,
                zone3Health = dropOffZone ? dropOffZone.Value : 0f,
                beachRating = beachRating ? beachRating.Value : 0f,
                storyStep = story ? story.CurrentStepIndex : 0,
                storyChapter = storyManager ? (int)storyManager.CurrentChapter : 0,
                pendingStoryTransition = storyManager ? (int)storyManager.PendingTransition : 0,
                rainNightDone = storyManager && storyManager.RainNightDone,
                turtleFreed = trappedTurtle && trappedTurtle.IsFreed,
                ivanFreed = trappedIvan && trappedIvan.IsFreed,
                endingChoice = storyManager ? storyManager.EndingChoice : 0,
                sariChapter2Heard = storyManager && storyManager.SariSceneHeard,
                dartoChapter2Heard = storyManager && storyManager.DartoSceneHeard,
                tutorialStep = tutorial ? (int)tutorial.Stage : 0,
                tutorialStageName = tutorial ? tutorial.Stage.ToString() : string.Empty,
                tutorialDone = tutorial && tutorial.Stage == TutorialStage.Completed,
                playerPos = swim ? swim.transform.position : new Vector3(0f, 1.5f, -20f),
                playerYaw = swim ? swim.transform.eulerAngles.y : 0f,
                playerHealth = health ? health.Current : 0f,
                ivanAir = storyManager ? storyManager.IvanAirRemaining : 0f,
                spilledTrash = spill ? spill.Snapshot() : new List<SpilledTrashSave>()
            };

            if (collector && collector.Bag != null)
            {
                foreach (var item in collector.Bag.Items)
                    if (item) data.bagTrashNames.Add(item.name);
            }

            if (trashLog)
            {
                foreach (var t in trashLog.FoundTypes)
                {
                    if (!t) continue;
                    data.discoveredTrashNames.Add(t.name);
                    data.discoveredTrashCounts.Add(trashLog.GetCollectedCount(t));
                }
            }

            foreach (var tr in FindObjectsByType<TrashItem>(FindObjectsInactive.Include))
            {
                if (!tr.gameObject.activeSelf && !tr.IsSpilled && (!tr.transform.parent || tr.transform.parent.gameObject.activeInHierarchy))
                    data.collectedTrashIds.Add(StableTrashId(tr));
            }

            CollectPlantedIndices(lagoonZone, data.plantedSpotIndices);
            CollectPlantedIndices(gardenZone, data.zone2PlantedIndices);
            CollectPlantedIndices(dropOffZone, data.zone3PlantedIndices);
            return data;
        }

        static void CollectPlantedIndices(ZoneHealth zh, List<int> list)
        {
            if (!zh || zh.Spots == null) return;
            for (var i = 0; i < zh.Spots.Count; i++)
                if (zh.Spots[i].IsPlanted)
                    list.Add(i);
        }

        public void DeleteSlot(string slotId)
        {
            GameSaveSystem.Delete(slotId);
            if (activeSlotId == slotId)
            {
                activeSlotId = null;
                activeSlotName = null;
            }
        }

        void ApplySlot(SaveSlotData slot)
        {
            activeSlotId = slot.slotId;
            activeSlotName = string.IsNullOrWhiteSpace(slot.slotName) ? "Dive File" : slot.slotName;
            if (wallet) wallet.SetBalance(slot.coins);
            if (shop)
            {
                shop.RestoreLevel(UpgradeKind.Tank, slot.tankLevel);
                shop.RestoreLevel(UpgradeKind.Bag, slot.bagLevel);
                shop.RestoreLevel(UpgradeKind.Fins, slot.finsLevel);
                shop.RestoreLevel(UpgradeKind.Torch, slot.hasTorch ? 1 : 0);
                shop.RestoreLevel(UpgradeKind.NetCutter, slot.hasNetCutter ? 1 : 0);
                shop.RestoreLevel(UpgradeKind.DangerGoggles, slot.hasDangerGoggles ? 1 : 0);
                shop.RestoreLevel(UpgradeKind.TrashScanner, slot.hasTrashScanner ? 1 : 0);
                shop.RestoreArmorDurability(slot.hasArmor, slot.armorDurability);
            }

            var typeLookup = new Dictionary<string, TrashType>();
            if (trashLog && trashLog.Settings)
            {
                foreach (var t in trashLog.Settings.Types)
                    if (t) typeLookup[t.name] = t;
            }

            if (trashLog && slot.discoveredTrashNames != null)
            {
                for (var i = 0; i < slot.discoveredTrashNames.Count; i++)
                {
                    var n = slot.discoveredTrashNames[i];
                    var count = slot.discoveredTrashCounts != null && i < slot.discoveredTrashCounts.Count ? slot.discoveredTrashCounts[i] : 1;
                    if (!string.IsNullOrEmpty(n) && typeLookup.TryGetValue(n, out var foundType))
                        trashLog.RestoreFound(foundType, count);
                }
            }

            if (collector && slot.bagTrashNames != null)
            {
                var bagList = new List<TrashType>();
                foreach (var n in slot.bagTrashNames)
                    if (!string.IsNullOrEmpty(n) && typeLookup.TryGetValue(n, out var bt))
                        bagList.Add(bt);
                collector.RestoreBagItems(bagList);
            }

            if (slot.collectedTrashIds != null && slot.collectedTrashIds.Count > 0)
            {
                var removed = new HashSet<string>(slot.collectedTrashIds);
                foreach (var tr in FindObjectsByType<TrashItem>(FindObjectsInactive.Include))
                    if (removed.Contains(StableTrashId(tr)))
                        tr.gameObject.SetActive(false);
            }

            if (spill) spill.Restore(slot.spilledTrash, typeLookup);

            var lagoonFull = SaveSlotRules.EffectiveZoneHealth(slot.zone1Health, ZoneId.Lagoon, slot.spilledTrash) >= 0.999f;
            var gardenFull = SaveSlotRules.EffectiveZoneHealth(slot.zone2Health, ZoneId.CoralGarden, slot.spilledTrash) >= 0.999f;
            var dropOffFull = SaveSlotRules.EffectiveZoneHealth(slot.zone3Health, ZoneId.DropOff, slot.spilledTrash) >= 0.999f;
            var lagoonWasHealed = lagoonFull || slot.rainNightDone || slot.storyChapter >= 2;
            var gardenWasHealed = gardenFull || slot.storyChapter >= 3;
            var dropOffWasHealed = dropOffFull || slot.storyChapter >= 4;

            RestoreZone(lagoonZone, slot.zone1Health, slot.plantedSpotIndices, lagoonWasHealed, lagoonFull);
            RestoreZone(gardenZone, slot.zone2Health, slot.zone2PlantedIndices, gardenWasHealed, gardenFull);
            RestoreZone(dropOffZone, slot.zone3Health, slot.zone3PlantedIndices, dropOffWasHealed, dropOffFull);

            var tracker = reefTracker ? reefTracker : FindAnyObjectByType<ReefProgressTracker>();
            if (tracker) tracker.RestoreRewardedZones(lagoonWasHealed, gardenWasHealed, dropOffWasHealed);

            if (beachRating)
            {
                beachRating.Restore(slot.beachRating);
                var rewarded = new List<ZoneId>(3);
                if (lagoonWasHealed) rewarded.Add(ZoneId.Lagoon);
                if (gardenWasHealed) rewarded.Add(ZoneId.CoralGarden);
                if (dropOffWasHealed) rewarded.Add(ZoneId.DropOff);
                beachRating.RestoreRewardedZones(rewarded, slot.turtleFreed);
            }
            if (story) story.RestoreStep(slot.storyStep);
            if (storyManager) storyManager.RestoreStoryState(slot.storyChapter, slot.rainNightDone, slot.turtleFreed, slot.ivanFreed, slot.endingChoice, slot.sariChapter2Heard, slot.dartoChapter2Heard, (StoryStep)slot.pendingStoryTransition);
            if (storyManager && slot.ivanAir > 0f) storyManager.RestoreIvanAir(slot.ivanAir);
            if (tutorial) tutorial.RestoreStage(slot.tutorialStageName, slot.tutorialStep, slot.tutorialDone);
            if (health) health.RestoreSaved(slot.playerHealth);
            if (swim)
            {
                swim.Teleport(slot.playerPos, Quaternion.Euler(0f, slot.playerYaw, 0f));
                swim.ForceGroundSnap();
            }
        }

        static void RestoreZone(ZoneHealth zone, float savedHealth, List<int> planted, bool wasHealed, bool full)
        {
            if (!zone) return;
            zone.RestoreState(savedHealth, planted, wasHealed);
            if (full) zone.GetComponentInChildren<ZoneHealedSequence>(true)?.RestoreAsHealed();
        }

        public static string StableTrashId(TrashItem item)
        {
            var p = item.transform.position;
            return string.Format(CultureInfo.InvariantCulture, "{0}_{1:F2}_{2:F2}_{3:F2}", item.name, p.x, p.y, p.z);
        }
    }
}
