using System;
using ReefRescue.Core;
using ReefRescue.Creatures;
using ReefRescue.Player;
using ReefRescue.Reef;
using ReefRescue.TrashBeach;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Story
{
    public enum TutorialStage
    {
        HudTour = -1,
        LookAround = 0,
        Walk = 1,
        Jump = 2,
        Sprint = 3,
        OpenMap = 4,
        HeadToWater = 5,
        DiveUnderwater = 6,
        CollectTrash = 7,
        SortAtBins = 8,
        CheckShop = 9,
        PlantCoral = 10,
        Completed = 11
    }

    public class TutorialGuide : MonoBehaviour
    {
        [SerializeField] SwimController swim;
        [SerializeField] GameHud hud;
        [SerializeField] GameMenus menus;
        [SerializeField] DialogueBox dialogue;
        [SerializeField] ShopPanel shopPanel;
        [SerializeField] Transform binsTarget;
        [SerializeField] Transform shopTarget;
        [SerializeField] Transform lagoonEntryTarget;

        [Header("Chapter Guidance")]
        [SerializeField] StoryManager storyManager;
        [SerializeField] ZoneHealth lagoonZone;
        [SerializeField] ZoneHealth gardenZone;
        [SerializeField] ZoneHealth dropOffZone;
        [SerializeField] TrashCollector collector;
        [SerializeField] DiverTools diverTools;
        [SerializeField] TrappedIvan trappedIvan;
        [SerializeField] TrappedSeaTurtle trappedTurtle;
        [SerializeField] Transform stormDrainTarget;
        [SerializeField] Transform pakHadiTarget;
        [SerializeField] StoryTuning tuning;
        [SerializeField] WorldMap worldMap;
        [SerializeField, Min(0f)] float completeMessageSeconds = 7f;

        public TutorialStage Stage { get; private set; } = TutorialStage.HudTour;
        public bool IsHidden { get; private set; }

        [Header("Target Marker")]
        [SerializeField, Min(0f)] float hideWithinMeters = 1.4f;
        [SerializeField, Min(0.01f)] float fadeOverMeters = 2f;
        [SerializeField, Min(0f)] float retargetMarginMeters = 1f;
        [SerializeField, Min(0f)] float ringLift = 0.08f;
        [SerializeField, Range(0f, 0.5f)] float sidePanelColumn = 0.3f;
        [SerializeField, Range(0f, 1f)] float sidePanelCeiling = 0.38f;
        [SerializeField, Min(0f)] float outlineWidth = 0.045f;
        [SerializeField, Range(0f, 1f)] float ringOpacity = 0.85f;
        [SerializeField, Range(0f, 1f)] float outlineOpacity = 0.65f;
        [SerializeField, Range(0.5f, 1f)] float indicatorCeiling = 0.9f;

        TutorialMarker marker;
        TrashItem guidedTrash;
        InputAction toggleHintKey;
        float completeHideTimer;
        int bagCount;
        float warmupLookDegrees;
        float warmupWalkMeters;
        float warmupSprintSeconds;
        bool warmupJumped;
        bool hasWarmupSample;
        float lastYaw;
        float lastPitch;
        Vector3 lastPosition;
        bool guidanceRefsResolved;

        void Awake()
        {
            toggleHintKey = new InputAction("ToggleTutorial", InputActionType.Button);
            toggleHintKey.AddBinding("<Keyboard>/h");
            toggleHintKey.performed += _ => IsHidden = !IsHidden;
            marker = new TutorialMarker(ringLift, outlineWidth, ringOpacity, outlineOpacity);
        }

        void Start() => EnsureGuidanceRefs();

        void OnEnable()
        {
            toggleHintKey.Enable();
            GameEvents.BagChanged += OnBagChanged;
            GameEvents.TrashSorted += OnTrashSorted;
            GameEvents.TrashDumped += OnTrashDumped;
            if (swim) swim.UnderwaterChanged += OnUnderwaterChanged;
            if (swim) swim.Jumped += OnJumped;
            if (shopPanel) shopPanel.Opened += OnShopOpened;
            if (menus) menus.SkipTutorialRequested += Skip;
        }

        void OnDisable()
        {
            if (swim) swim.SetLocked(this, false);
            toggleHintKey.Disable();
            HideMarker();
            GameEvents.BagChanged -= OnBagChanged;
            GameEvents.TrashSorted -= OnTrashSorted;
            GameEvents.TrashDumped -= OnTrashDumped;
            if (swim) swim.UnderwaterChanged -= OnUnderwaterChanged;
            if (swim) swim.Jumped -= OnJumped;
            if (shopPanel) shopPanel.Opened -= OnShopOpened;
            if (menus) menus.SkipTutorialRequested -= Skip;
        }

        void OnDestroy()
        {
            toggleHintKey.Dispose();
            marker?.Dispose();
        }

        public void RestoreStage(string stageName, int legacyStageIndex, bool completed)
        {
            Stage = StageFromSave(stageName, legacyStageIndex, completed);
            ResetWarmup();
            if (Stage == TutorialStage.Completed && hud) hud.HideTutorial();
        }

        public void Skip()
        {
            if (hud && hud.IsTouring) hud.EndHudTour();
            Stage = TutorialStage.Completed;
            completeHideTimer = 0f;
            HideMarker();
            if (hud) hud.HideTutorial();
        }

        public static TutorialStage StageFromSave(string stageName, int legacyStageIndex, bool completed)
        {
            if (completed) return TutorialStage.Completed;
            if (Enum.TryParse(stageName, out TutorialStage named) && Enum.IsDefined(typeof(TutorialStage), named)) return named;
            if (legacyStageIndex <= 0) return TutorialStage.LookAround;
            return (TutorialStage)Mathf.Min((int)TutorialStage.HeadToWater + legacyStageIndex, (int)TutorialStage.Completed);
        }

        public static TutorialStage EvaluateWarmupAdvance(
            TutorialStage current,
            float lookDegrees,
            float walkMeters,
            bool jumped,
            float sprintSeconds,
            float lookGoal,
            float walkGoal,
            float sprintGoal)
        {
            return current switch
            {
                TutorialStage.LookAround => lookDegrees >= lookGoal ? TutorialStage.Walk : current,
                TutorialStage.Walk => walkMeters >= walkGoal ? TutorialStage.Jump : current,
                TutorialStage.Jump => jumped ? TutorialStage.Sprint : current,
                TutorialStage.Sprint => sprintSeconds >= sprintGoal ? TutorialStage.OpenMap : current,
                _ => current
            };
        }

        public static TutorialStage EvaluateStageAdvance(
            TutorialStage current,
            bool isUnderwater,
            int bagCount,
            bool sortedOrDumped,
            bool shopOpened,
            bool anyCoralPlanted)
        {
            if (current < TutorialStage.HeadToWater)
                return isUnderwater ? TutorialStage.CollectTrash : current;
            return current switch
            {
                TutorialStage.HeadToWater => isUnderwater ? TutorialStage.CollectTrash : current,
                TutorialStage.DiveUnderwater => isUnderwater ? TutorialStage.CollectTrash : current,
                TutorialStage.CollectTrash => bagCount >= 1 ? TutorialStage.SortAtBins : current,
                TutorialStage.SortAtBins => sortedOrDumped ? TutorialStage.CheckShop : current,
                TutorialStage.CheckShop => shopOpened ? TutorialStage.PlantCoral : current,
                TutorialStage.PlantCoral => anyCoralPlanted ? TutorialStage.Completed : current,
                _ => current
            };
        }

        void OnUnderwaterChanged(bool underwater)
        {
            if (underwater && Stage <= TutorialStage.DiveUnderwater)
                AdvanceTo(TutorialStage.CollectTrash);
        }

        void OnJumped()
        {
            if (Stage == TutorialStage.Jump) warmupJumped = true;
        }

        void OnBagChanged(int count, int capacity)
        {
            bagCount = count;
            if (Stage == TutorialStage.CollectTrash && bagCount >= 1)
                AdvanceTo(TutorialStage.SortAtBins);
        }

        void OnTrashSorted(BinType bin, bool correct)
        {
            if (Stage <= TutorialStage.SortAtBins) AdvanceTo(TutorialStage.CheckShop);
        }

        void OnTrashDumped(int count)
        {
            if (Stage <= TutorialStage.SortAtBins && count > 0) AdvanceTo(TutorialStage.CheckShop);
        }

        void OnShopOpened()
        {
            if (Stage <= TutorialStage.CheckShop) AdvanceTo(TutorialStage.PlantCoral);
        }

        void AdvanceTo(TutorialStage next)
        {
            if (next <= Stage) return;
            Stage = next;
            ResetWarmup();
            if (Stage == TutorialStage.Completed)
                completeHideTimer = completeMessageSeconds;
        }

        void ResetWarmup()
        {
            warmupLookDegrees = 0f;
            warmupWalkMeters = 0f;
            warmupSprintSeconds = 0f;
            warmupJumped = false;
            hasWarmupSample = false;
        }

        void TrackWarmup()
        {
            if (!swim || Stage > TutorialStage.Sprint) return;
            if (swim.IsLocked)
            {
                hasWarmupSample = false;
                return;
            }

            var yaw = swim.transform.eulerAngles.y;
            var position = swim.transform.position;
            if (hasWarmupSample)
            {
                warmupLookDegrees += Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)) + Mathf.Abs(swim.Pitch - lastPitch);
                if (swim.MoveInput.sqrMagnitude > 0.01f)
                {
                    var step = position - lastPosition;
                    step.y = 0f;
                    warmupWalkMeters += step.magnitude;
                }
            }
            if (swim.IsSprinting) warmupSprintSeconds += Time.deltaTime;
            lastYaw = yaw;
            lastPitch = swim.Pitch;
            lastPosition = position;
            hasWarmupSample = true;

            AdvanceTo(EvaluateWarmupAdvance(
                Stage, warmupLookDegrees, warmupWalkMeters, warmupJumped, warmupSprintSeconds,
                tuning ? tuning.TutorialLookDegrees : 90f,
                tuning ? tuning.TutorialWalkMeters : 4f,
                tuning ? tuning.TutorialSprintSeconds : 1.5f));
        }

        void LateUpdate()
        {
            if (Stage != TutorialStage.Completed && storyManager && storyManager.CurrentChapter >= StoryChapter.Chapter2_WhereItComesFrom)
                Skip();
            if (menus) menus.CanSkipTutorial = Stage != TutorialStage.Completed;
            if (Stage == TutorialStage.OpenMap && worldMap && worldMap.IsOpen)
                AdvanceTo(TutorialStage.HeadToWater);

            if (CutsceneState.IsActive || ModalUiCoordinator.HasOpenModal ||
                (menus && (menus.IsMenuOpen || menus.IsTransitioning)) || (dialogue && dialogue.IsOpen))
            {
                hasWarmupSample = false;
                HideMarker();
                if (hud) hud.HideTutorial();
                return;
            }

            if (Stage == TutorialStage.HudTour)
            {
                RunHudTour();
                return;
            }

            TrackWarmup();
            CheckContextualProgression();

            if (Stage == TutorialStage.Completed)
            {
                if (IsHidden)
                {
                    HideMarker();
                    if (hud) hud.HideTutorial();
                    return;
                }

                if (TryResolveChapterGuidance(out var target, out var chapterTitle, out var chapterHint, out var chapterKeys))
                {
                    ShowGuidance(target, chapterTitle, chapterHint, chapterKeys, "WHAT'S NEXT");
                    return;
                }

                HideMarker();
                if (completeHideTimer > 0f)
                {
                    completeHideTimer -= Time.deltaTime;
                    if (hud) hud.ShowTutorial("Tutorial Complete", "You know the basics. Forgot a control or what a bar on the HUD means? Open the Help Book any time.", "[I] Help Book");
                }
                else if (hud)
                {
                    hud.HideTutorial();
                }
                return;
            }

            if (IsHidden)
            {
                HideMarker();
                if (hud) hud.HideTutorial();
                return;
            }

            var stageTarget = ResolveTarget(out var title, out var hint, out var keys);
            ShowGuidance(stageTarget, title, hint, keys);
        }

        void RunHudTour()
        {
            HideMarker();
            if (storyManager && storyManager.IsSequenceRunning) return;
            if (!hud)
            {
                AdvanceTo(TutorialStage.LookAround);
                return;
            }
            if (hud.IsTouring) return;
            if (swim) swim.SetLocked(this, true);
            hud.PlayHudTour(FinishHudTour);
        }

        void FinishHudTour()
        {
            if (swim) swim.SetLocked(this, false);
            AdvanceTo(TutorialStage.LookAround);
        }

        void ShowGuidance(TutorialTarget target, string title, string hint, string keys, string eyebrow = null)
        {
            if (hud) hud.ShowTutorial(title, hint, keys, eyebrow);

            var camera = ActiveCameraResolver.Current;
            if (!camera || !target.HasPosition)
            {
                HideMarker();
                return;
            }

            var bounds = marker.Focus(target.SceneObject, target.Position);
            var distance = Mathf.Sqrt(bounds.SqrDistance(camera.transform.position));
            var opacity = Mathf.InverseLerp(hideWithinMeters, hideWithinMeters + fadeOverMeters, distance);
            marker.Show(opacity);
            if (hud)
            {
                var viewport = ProjectIndicator(camera.WorldToViewportPoint(bounds.center), out var offscreen);
                if (offscreen && Mathf.Abs(viewport.x - 0.5f) > sidePanelColumn)
                    viewport.y = Mathf.Min(viewport.y, sidePanelCeiling);
                else if (!offscreen)
                {
                    var top = camera.WorldToViewportPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
                    viewport.y = Mathf.Min(top.y, indicatorCeiling);
                }
                hud.ShowTutorialIndicator(viewport, offscreen, distance, opacity);
            }
        }

        void HideMarker()
        {
            marker?.Hide();
            if (hud) hud.HideTutorialIndicator();
        }

        public static Vector2 ProjectIndicator(Vector3 viewport, out bool offscreen)
        {
            var center = new Vector2(0.5f, 0.5f);
            var offset = (Vector2)viewport - center;
            offscreen = viewport.z <= 0f || Mathf.Abs(offset.x) > 0.5f || Mathf.Abs(offset.y) > 0.5f;
            if (!offscreen) return viewport;
            if (viewport.z <= 0f) offset = -offset;
            if (offset.sqrMagnitude < 0.000001f) offset = Vector2.down;
            return center + offset * Mathf.Min(0.44f / Mathf.Abs(offset.x), 0.43f / Mathf.Abs(offset.y));
        }

        void CheckContextualProgression()
        {
            if (!swim) return;
            if (Stage <= TutorialStage.HeadToWater && (swim.IsSwimming || swim.IsUnderwater))
                AdvanceTo(TutorialStage.CollectTrash);
            else if (Stage == TutorialStage.HeadToWater && swim.transform.position.z > 2.5f && swim.transform.position.y < 1.2f)
                AdvanceTo(TutorialStage.DiveUnderwater);
            if (Stage == TutorialStage.DiveUnderwater && swim.IsUnderwater)
                AdvanceTo(TutorialStage.CollectTrash);

            if (Stage == TutorialStage.PlantCoral)
            {
                EnsureGuidanceRefs();
                if (HasAnyPlantedSpot(lagoonZone) || HasAnyPlantedSpot(gardenZone) || HasAnyPlantedSpot(dropOffZone))
                    AdvanceTo(TutorialStage.Completed);
            }
        }

        static bool HasAnyPlantedSpot(ZoneHealth zone)
        {
            if (!zone || zone.Spots == null) return false;
            var spots = zone.Spots;
            for (var i = 0; i < spots.Count; i++)
            {
                if (spots[i] && spots[i].IsPlanted) return true;
            }
            return false;
        }

        TutorialTarget ResolveTarget(out string title, out string hint, out string keys)
        {
            switch (Stage)
            {
                case TutorialStage.LookAround:
                    title = "Step 1 of 11 · Look Around";
                    hint = "Move the mouse to look around the beach";
                    keys = "Mouse Look";
                    return default;

                case TutorialStage.Walk:
                    title = "Step 2 of 11 · Take a Walk";
                    hint = "Walk a few steps along the sand";
                    keys = "WASD Move";
                    return default;

                case TutorialStage.Jump:
                    title = "Step 3 of 11 · Jump";
                    hint = "Hop once to stretch your legs";
                    keys = "Space Jump";
                    return default;

                case TutorialStage.Sprint:
                    title = "Step 4 of 11 · Sprint";
                    hint = "Hold Shift while you walk to run. Running uses the Stamina bar on the left, which refills when you slow down";
                    keys = "Shift + WASD Sprint";
                    return default;

                case TutorialStage.OpenMap:
                    title = "Step 5 of 11 · Check Your Map";
                    hint = "The minimap in the top left shows what is around you. Press M to open the full map of Pelangi Bay, then press M again to close it";
                    keys = "[M] Map";
                    return default;

                case TutorialStage.HeadToWater:
                    title = "Step 6 of 11 · Reach the Lagoon";
                    hint = "Walk down the sandy shore or out along the dock into the sea";
                    keys = "WASD Move · Shift Sprint · Space Jump";
                    return new TutorialTarget(lagoonEntryTarget, new Vector3(0f, 0.8f, 3f));

                case TutorialStage.DiveUnderwater:
                    title = "Step 7 of 11 · Dive Beneath the Surface";
                    hint = "Look down and swim forward or hold Crouch to dive. Your Oxygen bar on the left drains underwater, so come up for air before it runs out";
                    keys = "C / Ctrl Dive · Space Rise · Shift Swim Fast";
                    return new TutorialTarget(null, new Vector3(0f, -2.5f, 14f));

                case TutorialStage.CollectTrash:
                    title = "Step 8 of 11 · Collect Glowing Trash";
                    hint = "Aim at highlighted trash on the slope or seabed and pick it up. The bag counter in the top right shows how much you carry";
                    keys = "Click or [E] Collect · Tab Trash Log · [H] Hide Guide";
                    var bestTrash = FindNearestTrash();
                    return new TutorialTarget(bestTrash ? bestTrash.transform : null, new Vector3(0f, -4f, 18f));

                case TutorialStage.SortAtBins:
                    title = "Step 9 of 11 · Recycle for Coins";
                    hint = "Return to the beach and sort your bag into the 4 coloured bins";
                    keys = "[E] Use Recycling Bins (or Scrap Barge)";
                    return new TutorialTarget(binsTarget, new Vector3(0f, 0.8f, -14f));

                case TutorialStage.CheckShop:
                    title = "Step 10 of 11 · Gear Shop Upgrade";
                    hint = "Visit the Shop Hut to check Tank, Bag, and Fins upgrades";
                    keys = "[E] Open Gear Shop";
                    return new TutorialTarget(shopTarget, new Vector3(-15f, 0.8f, -25f));

                default:
                    title = "Step 11 of 11 · Plant New Coral";
                    hint = "Dive into the lagoon reef and plant a coral fragment on a glowing marker. Watch the Zone Cleanliness bar on the left go up";
                    keys = "[E] Plant Coral · [H] Hide Guide";
                    var spot = FindNearestPlantingSpot();
                    return new TutorialTarget(spot ? spot.transform : null, new Vector3(0f, -7.5f, 47f));
            }
        }

        TrashItem FindNearestTrash(ZoneId? zoneFilter = null)
        {
            if (!swim) return null;
            TrashItem best = null;
            var bestDist = float.MaxValue;
            var heldDist = float.MaxValue;
            foreach (var item in TrashItem.Active)
            {
                if (!item || !item.Type) continue;
                if (zoneFilter.HasValue && item.Zone != zoneFilter.Value) continue;
                var d = Vector3.Distance(swim.transform.position, item.transform.position);
                if (item == guidedTrash) heldDist = d;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = item;
                }
            }
            if (!best || heldDist > bestDist + retargetMarginMeters) guidedTrash = best;
            return guidedTrash;
        }

        PlantingSpot FindNearestPlantingSpot(ZoneHealth zoneFilter = null)
        {
            if (!swim) return null;
            EnsureGuidanceRefs();
            PlantingSpot best = null;
            var bestDist = float.MaxValue;
            if (zoneFilter != null)
            {
                ConsiderZoneSpots(zoneFilter, ref best, ref bestDist);
                return best;
            }
            ConsiderZoneSpots(lagoonZone, ref best, ref bestDist);
            ConsiderZoneSpots(gardenZone, ref best, ref bestDist);
            ConsiderZoneSpots(dropOffZone, ref best, ref bestDist);
            return best;
        }

        void ConsiderZoneSpots(ZoneHealth zone, ref PlantingSpot best, ref float bestDist)
        {
            if (!zone || zone.Spots == null) return;
            var spots = zone.Spots;
            for (var i = 0; i < spots.Count; i++)
            {
                var spot = spots[i];
                if (!spot || !spot.isActiveAndEnabled || spot.IsPlanted) continue;
                var d = Vector3.Distance(swim.transform.position, spot.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = spot;
                }
            }
        }

        void EnsureGuidanceRefs()
        {
            if (guidanceRefsResolved) return;
            guidanceRefsResolved = true;
            if (!storyManager) storyManager = FindFirstObjectByType<StoryManager>(FindObjectsInactive.Include);
            if (!worldMap) worldMap = FindFirstObjectByType<WorldMap>(FindObjectsInactive.Include);
            if (!collector && swim) collector = swim.GetComponent<TrashCollector>();
            if (!diverTools && swim) diverTools = swim.GetComponent<DiverTools>();
            if (!trappedIvan) trappedIvan = FindFirstObjectByType<TrappedIvan>(FindObjectsInactive.Include);
            if (!trappedTurtle) trappedTurtle = FindFirstObjectByType<TrappedSeaTurtle>(FindObjectsInactive.Include);
            if (!lagoonZone || !gardenZone || !dropOffZone)
            {
                foreach (var zh in FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include))
                {
                    if (zh.Zone == ZoneId.Lagoon) lagoonZone = zh;
                    else if (zh.Zone == ZoneId.CoralGarden) gardenZone = zh;
                    else if (zh.Zone == ZoneId.DropOff) dropOffZone = zh;
                }
            }
            if (!stormDrainTarget)
            {
                var sd = FindFirstObjectByType<StormDrain>(FindObjectsInactive.Include);
                if (sd) stormDrainTarget = sd.transform;
            }
            if (!pakHadiTarget)
            {
                var go = GameObject.Find("P_PakHadi");
                if (go) pakHadiTarget = go.transform;
            }
        }

        bool TryResolveChapterGuidance(out TutorialTarget target, out string title, out string hint, out string keys)
        {
            EnsureGuidanceRefs();
            target = default;
            title = string.Empty;
            hint = string.Empty;
            keys = "[H] Hide Guide · [Tab] Trash Log";

            if (collector && collector.Bag != null && collector.Bag.IsFull)
            {
                title = "Bag Full · Sort at Bins";
                hint = "Return to the beach recycling bins to sort your bag and earn coins";
                keys = "[E] Sort Trash at Bins · [H] Hide Guide";
                target = new TutorialTarget(binsTarget, new Vector3(0f, 0.8f, -14f));
                return true;
            }

            var chapter = storyManager ? storyManager.CurrentChapter : StoryChapter.Chapter1_FirstDive;
            if (chapter >= StoryChapter.EndingComplete) return false;

            if (chapter == StoryChapter.TownMeetingReady)
            {
                title = "Finale · Town Meeting";
                hint = "Speak with Pak Hadi or Ivan near the Lifeguard Tower to decide Pelangi Bay's future";
                keys = "[E] Start Town Meeting · [H] Hide Guide";
                target = new TutorialTarget(pakHadiTarget, new Vector3(-5f, 1.2f, -15f));
                return true;
            }

            if (chapter == StoryChapter.Chapter3_TheGhostNet)
            {
                if (trappedIvan && trappedIvan.isActiveAndEnabled && trappedIvan.IsActive && !trappedIvan.IsFreed)
                {
                    title = "Ch. 3 · Rescue Ivan!";
                    hint = "Swim north to the Deep Drop-Off and cut Ivan free. A bigger tank and a torch from the shop help";
                    keys = CutKeys;
                    target = new TutorialTarget(trappedIvan.transform, trappedIvan.transform.position);
                    return true;
                }

                var zoneToHeal = storyManager ? storyManager.ZoneToHeal : null;
                if (zoneToHeal == ZoneId.DropOff && dropOffZone)
                {
                    if (trappedTurtle && trappedTurtle.isActiveAndEnabled && !trappedTurtle.IsFreed)
                    {
                        title = "Ch. 3 · Free the Sea Turtle";
                        hint = "Swim to the trapped Sea Turtle at the Drop-Off and cut the ghost net";
                        keys = CutKeys;
                        target = new TutorialTarget(trappedTurtle.transform, trappedTurtle.transform.position);
                        return true;
                    }
                    return ResolveZoneCleanupTarget(dropOffZone, ZoneId.DropOff, "Ch. 3 · Deep Drop-Off", new Vector3(0f, -19.5f, 232f), out target, out title, out hint, out keys);
                }
                if (zoneToHeal == ZoneId.Lagoon && lagoonZone)
                    return ResolveLagoonSpillTarget("Ch. 3 · Shallow Lagoon", "Trash is back in the lagoon. Collect it to heal Zone 1 for the town meeting", out target, out title, out hint, out keys);
                if (zoneToHeal == ZoneId.CoralGarden && gardenZone)
                    return ResolveZoneCleanupTarget(gardenZone, ZoneId.CoralGarden, "Ch. 3 · Coral Garden", new Vector3(0f, -12f, 143f), out target, out title, out hint, out keys);
                return false;
            }

            if (chapter == StoryChapter.Chapter2_WhereItComesFrom)
            {
                if (storyManager && (!storyManager.SariSceneHeard || !storyManager.DartoSceneHeard))
                {
                    var sari = !storyManager.SariSceneHeard;
                    title = sari ? "Ch. 2 · Talk to Bu Sari" : "Ch. 2 · Talk to Pak Darto";
                    hint = sari ? "Find Bu Sari at her shack and ask about the cups in the spill" : "Find Pak Darto on the beach and ask about his nets";
                    keys = "[E] Talk · [H] Hide Guide";
                    target = new TutorialTarget(sari ? storyManager.SariTransform : storyManager.DartoTransform, new Vector3(-5f, 1.2f, -15f));
                    return true;
                }

                if (storyManager ? storyManager.StormTrashLeft > 0 : lagoonZone && lagoonZone.Value < 0.999f)
                    return ResolveLagoonSpillTarget("Ch. 2 · Clean Drain Spill", "Storm rain flushed trash from the western pipe. Collect it to restore Zone 1", out target, out title, out hint, out keys);

                if (gardenZone && gardenZone.Value < 0.999f)
                {
                    if (swim && swim.transform.position.z < 40f)
                    {
                        title = "Ch. 2 · Dock Speedboat";
                        hint = "Board the speedboat at the end of the dock to ride straight out to Zone 2: Coral Garden";
                        keys = "[E] Ride Speedboat · [H] Hide Guide";
                        Transform boat = null;
                        foreach (var endpoint in SpeedboatEndpoint.Active)
                        {
                            if (endpoint.Zone != ZoneId.Lagoon || !endpoint.VisualRoot) continue;
                            boat = endpoint.VisualRoot.transform;
                            break;
                        }
                        target = new TutorialTarget(boat, new Vector3(16f, 0.8f, 16.5f));
                        return true;
                    }
                    if (swim && swim.transform.position.z < 108f)
                    {
                        title = "Ch. 2 · Swim to Coral Garden";
                        hint = "Swim north past the Lagoon down the slope into Zone 2: Coral Garden";
                        keys = "Shift Swim Fast";
                        target = new TutorialTarget(null, new Vector3(0f, -10.5f, 130f));
                        return true;
                    }
                    return ResolveZoneCleanupTarget(gardenZone, ZoneId.CoralGarden, "Ch. 2 · Coral Garden", new Vector3(0f, -12f, 143f), out target, out title, out hint, out keys);
                }
            }

            if (lagoonZone && lagoonZone.Value < 0.999f)
                return ResolveZoneCleanupTarget(lagoonZone, ZoneId.Lagoon, "Ch. 1 · Shallow Lagoon", new Vector3(0f, -5.5f, 48f), out target, out title, out hint, out keys);

            return false;
        }

        string CutKeys => diverTools && diverTools.Has(ToolKind.Torch) ? "Hold [E] Cut Ghost Net · [F] Toggle Torch" : "Hold [E] Cut Ghost Net · [H] Hide Guide";

        bool ResolveLagoonSpillTarget(string spillTitle, string spillHint, out TutorialTarget target, out string title, out string hint, out string keys)
        {
            var drainTrash = FindNearestTrash(ZoneId.Lagoon);
            title = spillTitle;
            hint = spillHint;
            keys = "Click or [E] Collect Trash";
            target = new TutorialTarget(drainTrash ? drainTrash.transform : stormDrainTarget, new Vector3(-16f, -6.5f, 58f));
            return true;
        }

        bool ResolveZoneCleanupTarget(
            ZoneHealth zone,
            ZoneId zoneId,
            string prefix,
            Vector3 zoneCenter,
            out TutorialTarget target,
            out string title,
            out string hint,
            out string keys)
        {
            if (zone.TrashCollectedCount < zone.TrashRequiredToHeal)
            {
                var item = FindNearestTrash(zoneId);
                title = $"{prefix} · Clean Trash";
                hint = $"Collect highlighted trash ({zone.TrashCollectedCount}/{zone.TrashRequiredToHeal}) and sort at bins";
                keys = "Click or [E] Collect · [Tab] Trash Log · [H] Hide Guide";
                target = new TutorialTarget(item ? item.transform : null, zoneCenter);
                return true;
            }

            var spot = FindNearestPlantingSpot(zone);
            title = $"{prefix} · Plant Coral";
            hint = $"Plant coral on glowing spots ({zone.PlantedCount}/{zone.TotalPlantSpots}) to heal the zone";
            keys = "[E] Plant Coral · [H] Hide Guide";
            target = new TutorialTarget(spot ? spot.transform : null, zoneCenter);
            return true;
        }

        readonly struct TutorialTarget
        {
            public readonly Transform SceneObject;
            public readonly Vector3 Position;
            public readonly bool HasPosition;

            public TutorialTarget(Transform sceneObject, Vector3 fallbackPosition)
            {
                SceneObject = sceneObject && sceneObject.gameObject.activeInHierarchy ? sceneObject : null;
                Position = SceneObject ? SceneObject.position : fallbackPosition;
                HasPosition = true;
            }
        }
    }
}
