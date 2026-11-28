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
        LookAround = 0,
        Walk = 1,
        Jump = 2,
        Sprint = 3,
        HeadToWater = 4,
        DiveUnderwater = 5,
        CollectTrash = 6,
        SortAtBins = 7,
        CheckShop = 8,
        PlantCoral = 9,
        Completed = 10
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

        public TutorialStage Stage { get; private set; } = TutorialStage.LookAround;
        public bool IsHidden { get; private set; }

        Transform markerRoot;
        Transform arrowMeshTf;
        Transform ringMeshTf;
        Material markerMat;
        Material ringMat;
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
            Build3DMarker();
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
            toggleHintKey.Disable();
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
            if (markerMat) Destroy(markerMat);
            if (ringMat) Destroy(ringMat);
            if (markerRoot) Destroy(markerRoot.gameObject);
        }

        public void RestoreStage(string stageName, int legacyStageIndex, bool completed)
        {
            Stage = StageFromSave(stageName, legacyStageIndex, completed);
            ResetWarmup();
            if (Stage == TutorialStage.Completed && hud) hud.HideTutorial();
        }

        public void Skip()
        {
            Stage = TutorialStage.Completed;
            completeHideTimer = 0f;
            if (markerRoot) markerRoot.gameObject.SetActive(false);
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
                TutorialStage.Sprint => sprintSeconds >= sprintGoal ? TutorialStage.HeadToWater : current,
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
                completeHideTimer = 3.5f;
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

        void Update()
        {
            if (menus) menus.CanSkipTutorial = Stage != TutorialStage.Completed;

            if (CutsceneState.IsActive || (menus && (menus.IsMenuOpen || menus.IsTransitioning)))
            {
                hasWarmupSample = false;
                if (markerRoot) markerRoot.gameObject.SetActive(false);
                if (hud) hud.HideTutorial();
                return;
            }

            if (dialogue && dialogue.IsOpen)
            {
                hasWarmupSample = false;
                if (markerRoot) markerRoot.gameObject.SetActive(false);
                return;
            }

            TrackWarmup();
            CheckContextualProgression();

            if (Stage == TutorialStage.Completed)
            {
                if (IsHidden)
                {
                    if (markerRoot) markerRoot.gameObject.SetActive(false);
                    if (hud) hud.HideTutorial();
                    return;
                }

                if (TryResolveChapterGuidance(out var chPos, out var chTitle, out var chHint, out var chKeys))
                {
                    Update3DWayfinder(chPos);
                    if (hud && swim)
                    {
                        var chDist = Vector3.Distance(swim.transform.position, chPos);
                        var chDir = chPos - swim.transform.position;
                        chDir.y = 0f;
                        var chAngle = chDir.sqrMagnitude > 0.01f
                            ? Vector3.SignedAngle(swim.transform.forward, chDir.normalized, Vector3.up)
                            : 0f;
                        hud.ShowTutorial(chTitle, chHint, chKeys, chDist, chAngle, true);
                    }
                    return;
                }

                if (markerRoot) markerRoot.gameObject.SetActive(false);
                if (completeHideTimer > 0f)
                {
                    completeHideTimer -= Time.deltaTime;
                    if (hud) hud.ShowTutorial("Tutorial Complete", "All zones restored — explore Pelangi Bay!", "", 0f, 0f, false);
                }
                else if (hud)
                {
                    hud.HideTutorial();
                }
                return;
            }

            if (IsHidden)
            {
                if (markerRoot) markerRoot.gameObject.SetActive(false);
                if (hud) hud.HideTutorial();
                return;
            }

            var targetPos = ResolveTargetPosition(out var title, out var hint, out var keyLabel);
            Update3DMarker(targetPos);

            if (hud && swim)
            {
                var dist = Vector3.Distance(swim.transform.position, targetPos);
                var dir = targetPos - swim.transform.position;
                dir.y = 0f;
                var angle = dir.sqrMagnitude > 0.01f
                    ? Vector3.SignedAngle(swim.transform.forward, dir.normalized, Vector3.up)
                    : 0f;
                hud.ShowTutorial(title, hint, keyLabel, dist, angle, true);
            }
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

        Vector3 ResolveTargetPosition(out string title, out string hint, out string keys)
        {
            var lagoonEntry = lagoonEntryTarget ? lagoonEntryTarget.position : new Vector3(0f, 0.8f, 3f);
            switch (Stage)
            {
                case TutorialStage.LookAround:
                    title = "Step 1 · Look Around";
                    hint = "Move the mouse to look around the beach";
                    keys = "Mouse Look";
                    return lagoonEntry;

                case TutorialStage.Walk:
                    title = "Step 2 · Take a Walk";
                    hint = "Walk a few steps along the sand";
                    keys = "WASD Move";
                    return lagoonEntry;

                case TutorialStage.Jump:
                    title = "Step 3 · Jump";
                    hint = "Hop once to stretch your legs";
                    keys = "Space Jump";
                    return lagoonEntry;

                case TutorialStage.Sprint:
                    title = "Step 4 · Sprint";
                    hint = "Hold Shift while you walk to run";
                    keys = "Shift + WASD Sprint";
                    return lagoonEntry;

                case TutorialStage.HeadToWater:
                    title = "Step 5 · Reach the Lagoon";
                    hint = "Walk down the sandy shore or out along the dock into the sea";
                    keys = "WASD Move · Shift Sprint · Space Jump";
                    return lagoonEntry;

                case TutorialStage.DiveUnderwater:
                    title = "Step 6 · Dive Beneath the Surface";
                    hint = "Look down and swim forward or hold Crouch to dive down";
                    keys = "C / Ctrl Dive · Space Rise · Shift Swim Fast";
                    return new Vector3(0f, -2.5f, 14f);

                case TutorialStage.CollectTrash:
                    title = "Step 7 · Collect Glowing Trash";
                    hint = "Aim at highlighted trash on the slope or seabed and pick it up";
                    keys = "[E] Collect · Tab Trash Log · [H] Hide Guide";
                    var bestTrash = FindNearestTrash();
                    return bestTrash ? bestTrash.transform.position + Vector3.up * 0.85f : new Vector3(0f, -4f, 18f);

                case TutorialStage.SortAtBins:
                    title = "Step 8 · Recycle for Coins";
                    hint = "Return to the beach and sort your bag into the 4 colored bins";
                    keys = "[E] Use Recycling Bins (or Scrap Barge)";
                    return (binsTarget ? binsTarget.position : new Vector3(0f, 0.8f, -14f)) + Vector3.up * 2.2f;

                case TutorialStage.CheckShop:
                    title = "Step 9 · Gear Shop Upgrade";
                    hint = "Visit the Shop Hut to check Tank, Bag, and Fins upgrades";
                    keys = "[E] Open Gear Shop";
                    return (shopTarget ? shopTarget.position : new Vector3(-15f, 0.8f, -25f)) + Vector3.up * 2.4f;

                default:
                    title = "Step 10 · Plant New Coral";
                    hint = "Dive into the lagoon reef and plant a coral fragment on a glowing marker";
                    keys = "[E] Plant Coral · [H] Hide Guide";
                    var spot = FindNearestPlantingSpot();
                    return (spot ? spot.transform.position : new Vector3(0f, -7.5f, 47f)) + Vector3.up * 1.4f;
            }
        }

        TrashItem FindNearestTrash(ZoneId? zoneFilter = null)
        {
            if (!swim) return null;
            TrashItem best = null;
            var bestDist = float.MaxValue;
            foreach (var item in TrashItem.Active)
            {
                if (!item || !item.Type) continue;
                if (zoneFilter.HasValue && item.Zone != zoneFilter.Value) continue;
                var d = Vector3.Distance(swim.transform.position, item.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = item;
                }
            }
            return best;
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
                if (!spot || spot.IsPlanted) continue;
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

        bool TryResolveChapterGuidance(out Vector3 targetPos, out string title, out string hint, out string keys)
        {
            EnsureGuidanceRefs();
            targetPos = Vector3.zero;
            title = string.Empty;
            hint = string.Empty;
            keys = "[H] Hide Guide · [Tab] Trash Log";

            if (collector && collector.Bag != null && collector.Bag.IsFull)
            {
                title = "Bag Full · Sort at Bins";
                hint = "Return to the beach recycling bins to sort your bag and earn coins";
                keys = "[E] Sort Trash at Bins · [H] Hide Guide";
                targetPos = (binsTarget ? binsTarget.position : new Vector3(0f, 0.8f, -14f)) + Vector3.up * 2.2f;
                return true;
            }

            var chapter = storyManager ? storyManager.CurrentChapter : StoryChapter.Chapter1_FirstDive;
            if (chapter >= StoryChapter.EndingComplete) return false;

            if (chapter == StoryChapter.TownMeetingReady)
            {
                title = "Finale · Town Meeting";
                hint = "Speak with Pak Hadi or Ivan near the Lifeguard Tower to decide Pelangi Bay's future";
                keys = "[E] Start Town Meeting · [H] Hide Guide";
                targetPos = (pakHadiTarget ? pakHadiTarget.position : new Vector3(-5f, 1.2f, -15f)) + Vector3.up * 2.0f;
                return true;
            }

            if (chapter == StoryChapter.Chapter3_TheGhostNet)
            {
                if (trappedIvan && trappedIvan.IsActive && !trappedIvan.IsFreed)
                {
                    if (diverTools && (!diverTools.Has(ToolKind.NetCutter) || !diverTools.Has(ToolKind.Torch)))
                    {
                        title = "Ch. 3 · Gear Up for Drop-Off";
                        hint = "Buy Torch (90) & Net Cutter (110) at the Shop Hut before rescuing Ivan";
                        keys = "[E] Open Shop Hut · [H] Hide Guide";
                        targetPos = (shopTarget ? shopTarget.position : new Vector3(-15f, 0.8f, -25f)) + Vector3.up * 2.4f;
                        return true;
                    }
                    title = "Ch. 3 · Rescue Ivan!";
                    hint = "Follow the arrow north into Zone 3 Deep Drop-Off and cut Ivan out of the ghost net";
                    keys = "Hold [E] Cut Ghost Net · [F] Toggle Torch";
                    targetPos = trappedIvan.transform.position + Vector3.up * 1.4f;
                    return true;
                }

                if (dropOffZone && dropOffZone.Value < 0.999f)
                {
                    if (trappedTurtle && !trappedTurtle.IsFreed)
                    {
                        title = "Ch. 3 · Free the Sea Turtle";
                        hint = "Swim to the trapped Sea Turtle at the Drop-Off and cut the ghost net";
                        keys = "Hold [E] Cut Ghost Net · [F] Toggle Torch";
                        targetPos = trappedTurtle.transform.position + Vector3.up * 1.4f;
                        return true;
                    }
                    return ResolveZoneCleanupTarget(dropOffZone, ZoneId.DropOff, "Ch. 3 · Deep Drop-Off", new Vector3(0f, -19.5f, 232f), out targetPos, out title, out hint, out keys);
                }
                return false;
            }

            if (chapter == StoryChapter.Chapter2_WhereItComesFrom)
            {
                if (lagoonZone && lagoonZone.Value < 0.999f)
                {
                    var drainTrash = FindNearestTrash(ZoneId.Lagoon);
                    title = "Ch. 2 · Clean Drain Spill";
                    hint = "Storm rain flushed trash from the western pipe — collect it to restore Zone 1";
                    keys = "[E] Collect Trash · Follow Arrow";
                    targetPos = (drainTrash ? drainTrash.transform.position : (stormDrainTarget ? stormDrainTarget.position : new Vector3(-16f, -6.5f, 58f))) + Vector3.up * 1.2f;
                    return true;
                }

                if (gardenZone && gardenZone.Value < 0.999f)
                {
                    if (swim && swim.transform.position.z < 40f)
                    {
                        title = "Ch. 2 · Dock Speedboat";
                        hint = "Board the speedboat at the end of the dock to ride straight out to Zone 2: Coral Garden";
                        keys = "[E] Ride Speedboat · [H] Hide Guide";
                        targetPos = new Vector3(16f, 1.2f, 16.5f);
                        return true;
                    }
                    if (swim && swim.transform.position.z < 108f)
                    {
                        title = "Ch. 2 · Swim to Coral Garden";
                        hint = "Follow the arrow north past the Lagoon down the slope into Zone 2: Coral Garden";
                        keys = "Follow Golden Arrow · Shift Swim Fast";
                        targetPos = new Vector3(0f, -10.5f, 130f);
                        return true;
                    }
                    return ResolveZoneCleanupTarget(gardenZone, ZoneId.CoralGarden, "Ch. 2 · Coral Garden", new Vector3(0f, -12f, 143f), out targetPos, out title, out hint, out keys);
                }
            }

            if (lagoonZone && lagoonZone.Value < 0.999f)
                return ResolveZoneCleanupTarget(lagoonZone, ZoneId.Lagoon, "Ch. 1 · Shallow Lagoon", new Vector3(0f, -5.5f, 48f), out targetPos, out title, out hint, out keys);

            return false;
        }

        bool ResolveZoneCleanupTarget(
            ZoneHealth zone,
            ZoneId zoneId,
            string prefix,
            Vector3 zoneCenter,
            out Vector3 targetPos,
            out string title,
            out string hint,
            out string keys)
        {
            if (zone.TrashCollectedCount < zone.TrashRequiredToHeal)
            {
                var item = FindNearestTrash(zoneId);
                title = $"{prefix} · Clean Trash";
                hint = $"Collect highlighted trash ({zone.TrashCollectedCount}/{zone.TrashRequiredToHeal}) and sort at bins";
                keys = "[E] Collect · [Tab] Trash Log · [H] Hide Guide";
                targetPos = (item ? item.transform.position : zoneCenter) + Vector3.up * 0.9f;
                return true;
            }

            var spot = FindNearestPlantingSpot(zone);
            title = $"{prefix} · Plant Coral";
            hint = $"Plant coral on glowing spots ({zone.PlantedCount}/{zone.TotalPlantSpots}) to heal the zone";
            keys = "[E] Plant Coral · [H] Hide Guide";
            targetPos = (spot ? spot.transform.position : zoneCenter) + Vector3.up * 1.3f;
            return true;
        }

        void Update3DWayfinder(Vector3 targetPos)
        {
            if (!markerRoot) return;
            if (!swim) { Update3DMarker(targetPos); return; }

            var delta = targetPos - (swim.transform.position + Vector3.up * 0.9f);
            var dist = delta.magnitude;
            if (dist <= 20f)
            {
                Update3DMarker(targetPos);
                return;
            }

            markerRoot.gameObject.SetActive(true);
            var dir = delta / Mathf.Max(0.01f, dist);
            var bob = Mathf.Sin(Time.time * 3.4f) * 0.18f;
            markerRoot.position = swim.transform.position + Vector3.up * 0.9f + dir * 10.5f + Vector3.up * bob;
            if (arrowMeshTf)
                arrowMeshTf.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
            if (ringMeshTf)
            {
                var pulse = 1.0f + 0.18f * Mathf.Sin(Time.time * 4f);
                ringMeshTf.localScale = new Vector3(pulse, 0.04f, pulse);
            }
        }

        void Update3DMarker(Vector3 targetPos)
        {
            if (!markerRoot) return;
            markerRoot.gameObject.SetActive(true);
            var bob = Mathf.Sin(Time.time * 3.2f) * 0.22f;
            markerRoot.position = targetPos + Vector3.up * (0.4f + bob);

            if (arrowMeshTf)
                arrowMeshTf.localRotation = Quaternion.Euler(180f, Time.time * 95f, 0f);
            if (ringMeshTf)
            {
                var pulse = 1f + 0.18f * Mathf.Sin(Time.time * 4f);
                ringMeshTf.localScale = new Vector3(pulse, 0.04f, pulse);
            }
        }

        void Build3DMarker()
        {
            var rootGo = new GameObject("TutorialBeaconArrow");
            markerRoot = rootGo.transform;

            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            markerMat = new Material(shader);
            var gold = new Color(1f, 0.78f, 0.22f, 0.95f);
            if (markerMat.HasProperty("_BaseColor")) markerMat.SetColor("_BaseColor", gold);
            if (markerMat.HasProperty("_Color")) markerMat.SetColor("_Color", gold);

            ringMat = new Material(shader);
            var cyan = new Color(0.31f, 0.92f, 0.90f, 0.85f);
            if (ringMat.HasProperty("_BaseColor")) ringMat.SetColor("_BaseColor", cyan);
            if (ringMat.HasProperty("_Color")) ringMat.SetColor("_Color", cyan);

            var arrowGo = new GameObject("Arrow");
            arrowGo.transform.SetParent(markerRoot, false);
            arrowMeshTf = arrowGo.transform;

            var tip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tip.name = "Tip";
            tip.transform.SetParent(arrowMeshTf, false);
            tip.transform.localScale = new Vector3(0.45f, 0.35f, 0.45f);
            Destroy(tip.GetComponent<Collider>());
            var mfTip = tip.GetComponent<MeshFilter>();
            mfTip.sharedMesh = BuildConeMesh();
            tip.GetComponent<Renderer>().sharedMaterial = markerMat;

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "BeaconRing";
            ring.transform.SetParent(markerRoot, false);
            ring.transform.localPosition = new Vector3(0f, -0.55f, 0f);
            ring.transform.localScale = new Vector3(1.1f, 0.04f, 1.1f);
            Destroy(ring.GetComponent<Collider>());
            ring.GetComponent<Renderer>().sharedMaterial = ringMat;
            ringMeshTf = ring.transform;

            rootGo.SetActive(false);
        }

        static Mesh BuildConeMesh()
        {
            const int segs = 12;
            var verts = new Vector3[segs + 2];
            verts[0] = new Vector3(0f, 0.7f, 0f);
            verts[segs + 1] = new Vector3(0f, -0.4f, 0f);
            for (var i = 0; i < segs; i++)
            {
                var a = i * Mathf.PI * 2f / segs;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * 0.55f, -0.4f, Mathf.Sin(a) * 0.55f);
            }
            var tris = new int[segs * 6];
            for (var i = 0; i < segs; i++)
            {
                var next = (i + 1) % segs;
                tris[i * 3 + 0] = 0;
                tris[i * 3 + 1] = 1 + next;
                tris[i * 3 + 2] = 1 + i;

                tris[segs * 3 + i * 3 + 0] = segs + 1;
                tris[segs * 3 + i * 3 + 1] = 1 + i;
                tris[segs * 3 + i * 3 + 2] = 1 + next;
            }
            var m = new Mesh { name = "TutorialArrowCone", vertices = verts, triangles = tris };
            m.RecalculateNormals();
            return m;
        }
    }
}
