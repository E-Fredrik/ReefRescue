using System;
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
    public class GameSessionController : MonoBehaviour
    {
        public static GameSessionController Instance { get; private set; }
        public static string PendingSlotId { get; private set; }
        public static bool PendingStartNewGame { get; private set; }

        [SerializeField] private SwimController swim;
        [SerializeField] private Wallet wallet;
        [SerializeField] private Shop shop;
        [SerializeField] private TrashLog trashLog;
        [SerializeField] private TrashCollector collector;
        [SerializeField] private ChapterOneStory story;
        [SerializeField] private TutorialGuide tutorial;
        [SerializeField] private ZoneHealth lagoonZone;
        [SerializeField] private GameMenus menus;
        [SerializeField] private MainMenuHeroCamera heroCamera;

        string activeSlotId;
        bool hasEnteredPlay;

        public string ActiveSlotId => activeSlotId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            PendingSlotId = null;
            PendingStartNewGame = false;
            Instance = null;
        }

        void Awake() => Instance = this;

        void OnEnable()
        {
            GameEvents.TrashSorted += OnAutoSaveEvent;
            GameEvents.ZoneHealed += OnZoneAutoSave;
            if (shop) shop.Upgraded += OnShopAutoSave;
        }

        void OnDisable()
        {
            GameEvents.TrashSorted -= OnAutoSaveEvent;
            GameEvents.ZoneHealed -= OnZoneAutoSave;
            if (shop) shop.Upgraded -= OnShopAutoSave;
        }

        void Start()
        {
            if (!string.IsNullOrEmpty(PendingSlotId))
            {
                var slot = GameSaveSystem.Load(PendingSlotId);
                PendingSlotId = null;
                if (slot != null)
                {
                    ApplySlot(slot);
                    hasEnteredPlay = true;
                    if (menus) menus.CloseMainMenuWithoutNewIntro();
                    if (heroCamera) heroCamera.TransitionToPlayer();
                }
                return;
            }

            if (PendingStartNewGame)
            {
                PendingStartNewGame = false;
                var created = GameSaveSystem.CreateSlot(GameSaveSystem.NextDefaultSlotName());
                activeSlotId = created.slotId;
                hasEnteredPlay = true;
                if (menus) menus.StartNewGameFromMainMenu();
                if (heroCamera) heroCamera.TransitionToPlayer();
            }
        }

        void OnAutoSaveEvent(BinType b, bool ok) => SaveCurrent();
        void OnZoneAutoSave(ZoneId z) => SaveCurrent();
        void OnShopAutoSave(UpgradeKind k) => SaveCurrent();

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

        public void StartNewGame(string slotName = null)
        {
            if (hasEnteredPlay)
            {
                PendingSlotId = null;
                PendingStartNewGame = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }

            var created = GameSaveSystem.CreateSlot(string.IsNullOrWhiteSpace(slotName) ? GameSaveSystem.NextDefaultSlotName() : slotName);
            activeSlotId = created.slotId;
            hasEnteredPlay = true;
            if (menus) menus.StartNewGameFromMainMenu();
            if (heroCamera) heroCamera.TransitionToPlayer();
        }

        public void LoadSlot(string slotId)
        {
            var slot = GameSaveSystem.Load(slotId);
            if (slot == null) return;

            if (hasEnteredPlay)
            {
                PendingSlotId = slotId;
                PendingStartNewGame = false;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }

            ApplySlot(slot);
            hasEnteredPlay = true;
            if (menus) menus.CloseMainMenuWithoutNewIntro();
            if (heroCamera) heroCamera.TransitionToPlayer();
        }

        public bool SaveCurrent()
        {
            if (string.IsNullOrEmpty(activeSlotId))
                activeSlotId = GameSaveSystem.CreateSlot(GameSaveSystem.NextDefaultSlotName()).slotId;

            var data = new SaveSlotData
            {
                slotId = activeSlotId,
                slotName = GameSaveSystem.Load(activeSlotId)?.slotName ?? "Dive File",
                coins = wallet ? wallet.Balance : 0,
                tankLevel = shop ? shop.Level(UpgradeKind.Tank) : 0,
                bagLevel = shop ? shop.Level(UpgradeKind.Bag) : 0,
                finsLevel = shop ? shop.Level(UpgradeKind.Fins) : 0,
                zone1Health = lagoonZone ? lagoonZone.Value : 0f,
                storyStep = story ? story.CurrentStepIndex : 0,
                tutorialStep = tutorial ? (int)tutorial.Stage : 0,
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
                if (!tr.gameObject.activeSelf && !tr.IsSpilled)
                    data.collectedTrashIds.Add(StableTrashId(tr));
            }

            if (lagoonZone && lagoonZone.Spots != null)
            {
                for (var i = 0; i < lagoonZone.Spots.Count; i++)
                    if (lagoonZone.Spots[i].IsPlanted)
                        data.plantedSpotIndices.Add(i);
            }

            GameSaveSystem.Save(data);
            return true;
        }

        public void DeleteSlot(string slotId)
        {
            GameSaveSystem.Delete(slotId);
            if (activeSlotId == slotId) activeSlotId = null;
        }

        void ApplySlot(SaveSlotData slot)
        {
            activeSlotId = slot.slotId;
            if (wallet) wallet.SetBalance(slot.coins);
            if (shop)
            {
                shop.RestoreLevel(UpgradeKind.Tank, slot.tankLevel);
                shop.RestoreLevel(UpgradeKind.Bag, slot.bagLevel);
                shop.RestoreLevel(UpgradeKind.Fins, slot.finsLevel);
            }

            var typeLookup = new Dictionary<string, TrashType>();
            if (trashLog && trashLog.Settings)
            {
                foreach (var t in trashLog.Settings.Types)
                    if (t) typeLookup[t.name] = t;
            }

            if (trashLog)
            {
                foreach (var n in slot.discoveredTrashNames)
                    if (typeLookup.TryGetValue(n, out var foundType))
                        trashLog.RestoreFound(foundType);
            }

            if (collector)
            {
                var bagList = new List<TrashType>();
                foreach (var n in slot.bagTrashNames)
                    if (typeLookup.TryGetValue(n, out var bt))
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

            if (lagoonZone) lagoonZone.RestoreState(slot.zone1Health, slot.plantedSpotIndices);
            if (story) story.RestoreStep(slot.storyStep);
            if (tutorial) tutorial.RestoreStage(slot.tutorialStep, slot.tutorialDone);
            if (swim) swim.Teleport(slot.playerPos, Quaternion.Euler(0f, slot.playerYaw, 0f));
        }

        public static string StableTrashId(TrashItem item)
        {
            var p = item.transform.position;
            return string.Format(CultureInfo.InvariantCulture, "{0}_{1:F2}_{2:F2}_{3:F2}", item.name, p.x, p.y, p.z);
        }
    }
}
