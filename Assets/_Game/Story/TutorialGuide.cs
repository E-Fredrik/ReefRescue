using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Reef;
using ReefRescue.TrashBeach;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Story
{
    public enum TutorialStage
    {
        HeadToWater = 0,
        DiveUnderwater = 1,
        CollectTrash = 2,
        SortAtBins = 3,
        CheckShop = 4,
        PlantCoral = 5,
        Completed = 6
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

        public TutorialStage Stage { get; private set; } = TutorialStage.HeadToWater;
        public bool IsHidden { get; private set; }

        Transform markerRoot;
        Transform arrowMeshTf;
        Transform ringMeshTf;
        Material markerMat;
        Material ringMat;
        InputAction toggleHintKey;
        float completeHideTimer;
        int bagCount;

        void Awake()
        {
            toggleHintKey = new InputAction("ToggleTutorial", InputActionType.Button);
            toggleHintKey.AddBinding("<Keyboard>/h");
            toggleHintKey.performed += _ => IsHidden = !IsHidden;
            Build3DMarker();
        }

        void OnEnable()
        {
            toggleHintKey.Enable();
            GameEvents.BagChanged += OnBagChanged;
            GameEvents.TrashSorted += OnTrashSorted;
            GameEvents.TrashDumped += OnTrashDumped;
            if (swim) swim.UnderwaterChanged += OnUnderwaterChanged;
            if (shopPanel) shopPanel.Opened += OnShopOpened;
        }

        void OnDisable()
        {
            toggleHintKey.Disable();
            GameEvents.BagChanged -= OnBagChanged;
            GameEvents.TrashSorted -= OnTrashSorted;
            GameEvents.TrashDumped -= OnTrashDumped;
            if (swim) swim.UnderwaterChanged -= OnUnderwaterChanged;
            if (shopPanel) shopPanel.Opened -= OnShopOpened;
        }

        void OnDestroy()
        {
            toggleHintKey.Dispose();
            if (markerMat) Destroy(markerMat);
            if (ringMat) Destroy(ringMat);
            if (markerRoot) Destroy(markerRoot.gameObject);
        }

        public void RestoreStage(int stageIndex, bool completed)
        {
            Stage = completed ? TutorialStage.Completed : (TutorialStage)Mathf.Clamp(stageIndex, 0, (int)TutorialStage.Completed);
            if (Stage == TutorialStage.Completed && hud) hud.HideTutorial();
        }

        public static TutorialStage EvaluateStageAdvance(
            TutorialStage current,
            bool isUnderwater,
            int bagCount,
            bool sortedOrDumped,
            bool shopOpened,
            bool anyCoralPlanted)
        {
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
            if (underwater && (Stage == TutorialStage.HeadToWater || Stage == TutorialStage.DiveUnderwater))
                AdvanceTo(TutorialStage.CollectTrash);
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
            if (Stage == TutorialStage.Completed)
                completeHideTimer = 3.5f;
        }

        void Update()
        {
            if (menus && (menus.IsMenuOpen || menus.IsTransitioning))
            {
                if (markerRoot) markerRoot.gameObject.SetActive(false);
                if (hud) hud.HideTutorial();
                return;
            }

            if (dialogue && dialogue.IsOpen)
            {
                if (markerRoot) markerRoot.gameObject.SetActive(false);
                return;
            }

            CheckContextualProgression();

            if (Stage == TutorialStage.Completed)
            {
                if (markerRoot) markerRoot.gameObject.SetActive(false);
                if (completeHideTimer > 0f)
                {
                    completeHideTimer -= Time.deltaTime;
                    if (hud) hud.ShowTutorial("Tutorial Complete", "Heal all reef zones and watch the corals bloom!", "", 0f, 0f, false);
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
            if (Stage == TutorialStage.HeadToWater)
            {
                if (swim.IsSwimming || swim.IsUnderwater)
                    AdvanceTo(TutorialStage.CollectTrash);
                else if (swim.transform.position.z > 2.5f && swim.transform.position.y < 1.2f)
                    AdvanceTo(TutorialStage.DiveUnderwater);
            }
            if (Stage == TutorialStage.DiveUnderwater && swim.IsUnderwater)
                AdvanceTo(TutorialStage.CollectTrash);

            if (Stage == TutorialStage.PlantCoral)
            {
                foreach (var spot in FindObjectsByType<PlantingSpot>(FindObjectsInactive.Exclude))
                {
                    if (spot.IsPlanted)
                    {
                        AdvanceTo(TutorialStage.Completed);
                        break;
                    }
                }
            }
        }

        Vector3 ResolveTargetPosition(out string title, out string hint, out string keys)
        {
            switch (Stage)
            {
                case TutorialStage.HeadToWater:
                    title = "Step 1 · Reach the Lagoon";
                    hint = "Walk down the sandy shore or out along the dock into the sea";
                    keys = "WASD Move · Shift Sprint · Space Jump";
                    return lagoonEntryTarget ? lagoonEntryTarget.position : new Vector3(0f, 0.8f, 3f);

                case TutorialStage.DiveUnderwater:
                    title = "Step 2 · Dive Beneath the Surface";
                    hint = "Look down and swim forward or hold Crouch to dive down";
                    keys = "C / Ctrl Dive · Space Rise · Shift Swim Fast";
                    return new Vector3(0f, -2.5f, 14f);

                case TutorialStage.CollectTrash:
                    title = "Step 3 · Collect Glowing Trash";
                    hint = "Aim at highlighted trash on the slope or seabed and pick it up";
                    keys = "[E] Collect · Tab Trash Log · [H] Hide Guide";
                    var bestTrash = FindNearestTrash();
                    return bestTrash ? bestTrash.transform.position + Vector3.up * 0.85f : new Vector3(0f, -4f, 18f);

                case TutorialStage.SortAtBins:
                    title = "Step 4 · Recycle for Coins";
                    hint = "Return to the beach and sort your bag into the 4 colored bins";
                    keys = "[E] Use Recycling Bins (or Scrap Barge)";
                    return (binsTarget ? binsTarget.position : new Vector3(0f, 0.8f, -14f)) + Vector3.up * 2.2f;

                case TutorialStage.CheckShop:
                    title = "Step 5 · Gear Shop Upgrade";
                    hint = "Visit the Shop Hut to check Tank, Bag, and Fins upgrades";
                    keys = "[E] Open Gear Shop";
                    return (shopTarget ? shopTarget.position : new Vector3(-15f, 0.8f, -25f)) + Vector3.up * 2.4f;

                default:
                    title = "Step 6 · Plant New Coral";
                    hint = "Dive into the lagoon reef and plant a coral fragment on a glowing marker";
                    keys = "[E] Plant Coral · [H] Hide Guide";
                    var spot = FindNearestPlantingSpot();
                    return (spot ? spot.transform.position : new Vector3(0f, -7.5f, 47f)) + Vector3.up * 1.4f;
            }
        }

        TrashItem FindNearestTrash()
        {
            if (!swim) return null;
            TrashItem best = null;
            var bestDist = float.MaxValue;
            foreach (var item in TrashItem.Active)
            {
                if (!item || !item.Type) continue;
                var d = Vector3.Distance(swim.transform.position, item.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = item;
                }
            }
            return best;
        }

        PlantingSpot FindNearestPlantingSpot()
        {
            if (!swim) return null;
            PlantingSpot best = null;
            var bestDist = float.MaxValue;
            foreach (var spot in FindObjectsByType<PlantingSpot>(FindObjectsInactive.Exclude))
            {
                if (spot.IsPlanted) continue;
                var d = Vector3.Distance(swim.transform.position, spot.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = spot;
                }
            }
            return best;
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

            // Stylized downward chevron arrow (pyramid tip + shaft)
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
