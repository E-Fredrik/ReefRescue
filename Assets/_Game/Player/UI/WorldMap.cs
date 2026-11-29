using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Reef;
using ReefRescue.TrashBeach;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace ReefRescue.Player
{
    [RequireComponent(typeof(UIDocument))]
    public class WorldMap : MonoBehaviour
    {
        [SerializeField] SwimController player;
        [SerializeField] Vector2 worldMin = new Vector2(-60f, -60f);
        [SerializeField] Vector2 worldMax = new Vector2(60f, 220f);
        [SerializeField] int textureSize = 1024;
        [SerializeField] float minimapMeters = 80f;
        [SerializeField] float captureHeight = 260f;
        [SerializeField] Color backgroundColor = new Color(0.122f, 0.478f, 0.6f);
        [SerializeField] float trashRefreshSeconds = 0.25f;
        [SerializeField] string zoneOneLabel = "Zone 1 · Lagoon";
        [SerializeField] string zoneTwoLabel = "Zone 2 · Coral Garden";
        [SerializeField] string zoneThreeLabel = "Zone 3 · Drop-Off";
        [SerializeField] string beachLabel = "Pelangi Beach";
        [SerializeField] Vector3 beachLabelPosition = new Vector3(0f, 0f, -20f);
        [SerializeField] GameObject[] hideWhileCapturing = new GameObject[0];
        [SerializeField] Material seabedMapMaterial;
        [SerializeField] string seabedMeshPrefix = "SM_SeabedLagoon";

        readonly List<VisualElement> miniDots = new List<VisualElement>();
        readonly List<VisualElement> bigDots = new List<VisualElement>();
        Texture2D mapTexture;
        VisualElement minimap;
        VisualElement miniWorld;
        VisualElement miniPlayer;
        VisualElement bigScreen;
        VisualElement bigWorld;
        VisualElement bigPlayer;
        InputAction toggle;
        float nextTrashRefresh;

        public bool IsOpen { get; private set; }

        float Span => Mathf.Max(worldMax.x - worldMin.x, worldMax.y - worldMin.y);

        Vector2 Origin => (worldMin + worldMax) * 0.5f - Vector2.one * Span * 0.5f;

        public Vector2 ToMap(Vector3 world) => MapUv(world, Origin, Span);

        public static Vector2 MapUv(Vector3 world, Vector2 origin, float span) =>
            new Vector2((world.x - origin.x) / span, (world.z - origin.y) / span);

        void Awake()
        {
            toggle = new InputAction("ToggleMap", InputActionType.Button);
            toggle.AddBinding("<Keyboard>/m");
            toggle.AddBinding("<Gamepad>/select");
        }

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            minimap = root.Q("minimap");
            miniWorld = root.Q("minimap-world");
            bigScreen = root.Q("bigmap-screen");
            bigWorld = root.Q("bigmap-world");
            miniPlayer = MakeArrow("map-player");
            bigPlayer = MakeArrow("map-player big");
            minimap?.Add(miniPlayer);
            bigWorld?.Add(bigPlayer);
            toggle.performed += OnToggle;
            toggle.Enable();
            TrashScanner.Changed += ClearDotsIfOff;
        }

        void OnDisable()
        {
            toggle.performed -= OnToggle;
            toggle.Disable();
            TrashScanner.Changed -= ClearDotsIfOff;
            if (IsOpen) Close();
        }

        void OnDestroy()
        {
            toggle.Dispose();
            if (mapTexture) Destroy(mapTexture);
        }

        void Start()
        {
            if (!player) player = FindFirstObjectByType<SwimController>();
            Capture();
            AddLabel(zoneOneLabel, ZoneCentre(ZoneId.Lagoon));
            AddLabel(zoneTwoLabel, ZoneCentre(ZoneId.CoralGarden));
            AddLabel(zoneThreeLabel, ZoneCentre(ZoneId.DropOff));
            AddLabel(beachLabel, beachLabelPosition);
        }

        Vector3? ZoneCentre(ZoneId zone)
        {
            foreach (var health in FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (health.Zone != zone) continue;
                var renderers = health.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) return health.transform.position;
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                return bounds.center;
            }
            return null;
        }

        void AddLabel(string text, Vector3? where)
        {
            if (bigWorld == null || where == null) return;
            var uv = ToMap(where.Value);
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("map-zone-label");
            label.style.left = Length.Percent(uv.x * 100f);
            label.style.top = Length.Percent((1f - uv.y) * 100f);
            bigWorld.Insert(0, label);
        }

        void Capture()
        {
            var target = RenderTexture.GetTemporary(textureSize, textureSize, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var go = new GameObject("MapCaptureCamera");
            var cam = go.AddComponent<Camera>();
            var centre = Origin + Vector2.one * Span * 0.5f;
            go.transform.SetPositionAndRotation(new Vector3(centre.x, captureHeight, centre.y), Quaternion.Euler(90f, 0f, 0f));
            cam.orthographic = true;
            cam.orthographicSize = Span * 0.5f;
            cam.aspect = 1f;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = captureHeight + 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = backgroundColor;
            cam.targetTexture = target;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            var fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var hidden = new List<GameObject>();
            foreach (var h in hideWhileCapturing)
                if (h && h.activeSelf)
                {
                    h.SetActive(false);
                    hidden.Add(h);
                }
            var swapped = new List<(Renderer renderer, Material[] materials)>();
            if (seabedMapMaterial)
                foreach (var filter in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                {
                    if (!filter.sharedMesh || !filter.sharedMesh.name.StartsWith(seabedMeshPrefix)) continue;
                    var r = filter.GetComponent<Renderer>();
                    if (!r) continue;
                    swapped.Add((r, r.sharedMaterials));
                    r.sharedMaterials = new[] { seabedMapMaterial };
                }
            cam.Render();
            foreach (var (r, materials) in swapped) r.sharedMaterials = materials;
            foreach (var h in hidden) h.SetActive(true);
            RenderSettings.fog = fog;
            cam.targetTexture = null;
            Destroy(go);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            mapTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGB24, false) { name = "WorldMap", wrapMode = TextureWrapMode.Clamp };
            mapTexture.ReadPixels(new Rect(0, 0, textureSize, textureSize), 0, 0);
            mapTexture.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            var background = new StyleBackground(mapTexture);
            if (miniWorld != null) miniWorld.style.backgroundImage = background;
            if (bigWorld != null) bigWorld.style.backgroundImage = background;
        }

        static VisualElement MakeArrow(string classes)
        {
            var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (var c in classes.Split(' ')) arrow.AddToClassList(c);
            arrow.generateVisualContent += ctx =>
            {
                var r = ctx.visualElement.contentRect;
                var p = ctx.painter2D;
                p.fillColor = Color.white;
                p.strokeColor = new Color(0.07f, 0.2f, 0.25f);
                p.lineWidth = 2f;
                p.BeginPath();
                p.MoveTo(new Vector2(r.width * 0.5f, 0f));
                p.LineTo(new Vector2(r.width, r.height));
                p.LineTo(new Vector2(r.width * 0.5f, r.height * 0.72f));
                p.LineTo(new Vector2(0f, r.height));
                p.ClosePath();
                p.Fill();
                p.Stroke();
            };
            return arrow;
        }

        void OnToggle(InputAction.CallbackContext context)
        {
            if (IsOpen)
            {
                Close();
                return;
            }
            if (CutsceneState.IsActive || ModalUiCoordinator.HasOpenModal || Time.timeScale <= 0f) return;
            Open();
        }

        public void Open()
        {
            if (IsOpen || bigScreen == null) return;
            IsOpen = true;
            ModalUiCoordinator.Register(this, Close);
            bigScreen.RemoveFromClassList("hidden");
            bigScreen.schedule.Execute(() => bigScreen.EnableInClassList("open", IsOpen)).StartingIn(16);
            nextTrashRefresh = 0f;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            ModalUiCoordinator.Unregister(this);
            bigScreen.RemoveFromClassList("open");
            bigScreen.schedule.Execute(() =>
            {
                if (!IsOpen) bigScreen.AddToClassList("hidden");
            }).StartingIn(250);
        }

        void LateUpdate()
        {
            if (IsOpen && CutsceneState.IsActive) Close();
            if (!player || miniWorld == null) return;
            var uv = ToMap(player.transform.position);
            var yaw = player.transform.eulerAngles.y;
            var box = minimap.contentRect;
            if (float.IsNaN(box.width) || box.width <= 0f) return;
            var size = Span / Mathf.Max(1f, minimapMeters) * box.width;
            miniWorld.style.width = size;
            miniWorld.style.height = size;
            miniWorld.style.left = box.width * 0.5f - uv.x * size;
            miniWorld.style.top = box.height * 0.5f - (1f - uv.y) * size;
            miniPlayer.style.rotate = new Rotate(yaw);
            if (IsOpen)
            {
                bigPlayer.style.left = Length.Percent(uv.x * 100f);
                bigPlayer.style.top = Length.Percent((1f - uv.y) * 100f);
                bigPlayer.style.rotate = new Rotate(yaw);
            }
            if (!TrashScanner.Owned || Time.unscaledTime < nextTrashRefresh) return;
            nextTrashRefresh = Time.unscaledTime + trashRefreshSeconds;
            ShowTrash(miniWorld, miniDots, "map-trash");
            if (IsOpen) ShowTrash(bigWorld, bigDots, "map-trash big");
        }

        void ShowTrash(VisualElement world, List<VisualElement> pool, string classes)
        {
            var items = TrashItem.Active;
            var shown = 0;
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (!item || !item.isActiveAndEnabled) continue;
                if (shown == pool.Count)
                {
                    var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                    foreach (var c in classes.Split(' ')) dot.AddToClassList(c);
                    world.Add(dot);
                    pool.Add(dot);
                }
                var uv = ToMap(item.transform.position);
                var d = pool[shown++];
                d.style.display = DisplayStyle.Flex;
                d.style.left = Length.Percent(uv.x * 100f);
                d.style.top = Length.Percent((1f - uv.y) * 100f);
                d.style.backgroundColor = TrashHighlight.ColorFor(item.Type ? item.Type.Rarity : Rarity.Common);
            }
            for (var i = shown; i < pool.Count; i++) pool[i].style.display = DisplayStyle.None;
            if (world == bigWorld) bigPlayer.BringToFront();
        }

        void ClearDotsIfOff()
        {
            if (TrashScanner.Owned) return;
            foreach (var d in miniDots) d.style.display = DisplayStyle.None;
            foreach (var d in bigDots) d.style.display = DisplayStyle.None;
        }
    }
}
