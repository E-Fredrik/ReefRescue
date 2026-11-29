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

        string activeSlotId;
        string activeSlotName;
        bool hasEnteredPlay;
        bool pendingZoneSave;
        float lastSurfaceAutosaveTime = float.NegativeInfinity;
        TrashSpill spill;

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
            if (collector) spill = collector.GetComponent<TrashSpill>();
        }

        public static bool CanAutosave(bool enteredPlay, string slotId, bool cutsceneActive, bool storySequenceRunning) =>
            enteredPlay && !string.IsNullOrEmpty(slotId) && !cutsceneActive && !storySequenceRunning;

        bool AutosaveAllowed => CanAutosave(hasEnteredPlay, activeSlotId, CutsceneState.IsActive, storyManager && storyManager.IsSequenceRunning);

        void OnEnable()
        {
            GameEvents.TrashSorted += OnAutoSaveEvent;
            GameEvents.ZoneHealed += OnZoneAutoSave;
            if (shop) shop.Upgraded += OnShopAutoSave;
            if (swim) swim.UnderwaterChanged += OnUnderwaterChanged;
        }

        void OnDisable()
        {
            pendingZoneSave = false;
            GameEvents.TrashSorted -= OnAutoSaveEvent;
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

        void OnAutoSaveEvent(BinType b, bool ok)
        {
            if (AutosaveAllowed) SaveCurrent();
        }

        void OnZoneAutoSave(ZoneId z)
        {
            if (!AutosaveAllowed || pendingZoneSave) return;
            pendingZoneSave = true;
            StartCoroutine(DeferredZoneAutoSave());
        }

        IEnumerator DeferredZoneAutoSave()
        {
            yield return null;
            pendingZoneSave = false;
            if (AutosaveAllowed) SaveCurrent();
        }

        void OnShopAutoSave(UpgradeKind k)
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
            var created = GameSaveSystem.CreateSlot(resolvedName);
            activeSlotId = created.slotId;
            activeSlotName = created.slotName;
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

        public bool SaveCurrent()
        {
            if (string.IsNullOrEmpty(activeSlotId))
            {
                if (!CanStartNewGame) return false;
                var created = GameSaveSystem.CreateSlot(GameSaveSystem.NextDefaultSlotName());
                activeSlotId = created.slotId;
                activeSlotName = created.slotName;
            }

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
                zone1Health = SavedZoneHealth(lagoonZone),
                zone2Health = SavedZoneHealth(gardenZone),
                zone3Health = SavedZoneHealth(dropOffZone),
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
                playerYaw = swim ? swim.transform.eulerAngles.y : 0f
            };

            if (collector && collector.Bag != null)
            {
                foreach (var item in collector.Bag.Items)
                    if (item) data.bagTrashNames.Add(item.name);
            }

            if (trashLog)
            {
                foreach (var t in trashLog.FoundTypes)
                    if (t) data.discoveredTrashNames.Add(t.name);
            }

            foreach (var tr in FindObjectsByType<TrashItem>(FindObjectsInactive.Include))
            {
                if (!tr.gameObject.activeSelf && !tr.IsSpilled && (!tr.transform.parent || tr.transform.parent.gameObject.activeInHierarchy))
                    data.collectedTrashIds.Add(StableTrashId(tr));
            }

            CollectPlantedIndices(lagoonZone, data.plantedSpotIndices);
            CollectPlantedIndices(gardenZone, data.zone2PlantedIndices);
            CollectPlantedIndices(dropOffZone, data.zone3PlantedIndices);

            GameSaveSystem.Save(data);
            return true;
        }

        float SavedZoneHealth(ZoneHealth zone)
        {
            if (!zone) return 0f;
            var heldBack = spill ? spill.ZoneHealthHeldBack(zone.Zone) : 0f;
            return Mathf.Min(1f, zone.Value + heldBack);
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
                foreach (var n in slot.discoveredTrashNames)
                    if (!string.IsNullOrEmpty(n) && typeLookup.TryGetValue(n, out var foundType))
                        trashLog.RestoreFound(foundType);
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

            var lagoonWasHealed = slot.zone1Health >= 0.999f || slot.rainNightDone || slot.storyChapter >= 2;
            var gardenWasHealed = slot.zone2Health >= 0.999f || slot.storyChapter >= 3;
            var dropOffWasHealed = slot.zone3Health >= 0.999f || slot.storyChapter >= 4;

            if (lagoonZone)
            {
                lagoonZone.RestoreState(slot.zone1Health, slot.plantedSpotIndices, lagoonWasHealed);
                if (slot.zone1Health >= 0.999f)
                    lagoonZone.GetComponentInChildren<ZoneHealedSequence>(true)?.RestoreAsHealed();
            }
            if (gardenZone)
            {
                gardenZone.RestoreState(slot.zone2Health, slot.zone2PlantedIndices, gardenWasHealed);
                if (slot.zone2Health >= 0.999f)
                    gardenZone.GetComponentInChildren<ZoneHealedSequence>(true)?.RestoreAsHealed();
            }
            if (dropOffZone)
            {
                dropOffZone.RestoreState(slot.zone3Health, slot.zone3PlantedIndices, dropOffWasHealed);
                if (slot.zone3Health >= 0.999f)
                    dropOffZone.GetComponentInChildren<ZoneHealedSequence>(true)?.RestoreAsHealed();
            }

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
            if (tutorial) tutorial.RestoreStage(slot.tutorialStageName, slot.tutorialStep, slot.tutorialDone);
            if (swim)
            {
                swim.Teleport(slot.playerPos, Quaternion.Euler(0f, slot.playerYaw, 0f));
                swim.ForceGroundSnap();
            }
        }

        public static string StableTrashId(TrashItem item)
        {
            var p = item.transform.position;
            return string.Format(CultureInfo.InvariantCulture, "{0}_{1:F2}_{2:F2}_{3:F2}", item.name, p.x, p.y, p.z);
        }
    }
}
