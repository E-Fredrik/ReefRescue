using System;
using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Reef;
using ReefRescue.TrashBeach;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ReefRescue.Player
{
    [RequireComponent(typeof(UIDocument))]
    public class WorldMap : MonoBehaviour
    {
        AudioSource sfx;
        [SerializeField] SwimController player;
        [SerializeField] Vector2 worldMin = new Vector2(-80f, -82f);
        [SerializeField] Vector2 worldMax = new Vector2(80f, 270f);
        [SerializeField] int textureSize = 768;
        [SerializeField] float forestSpacing = 9f;
        [SerializeField] float minimapMeters = 80f;
        [SerializeField] float trashRefreshSeconds = 0.25f;
        [SerializeField] string zoneOneLabel = "Zone 1 · Lagoon";
        [SerializeField] string zoneTwoLabel = "Zone 2 · Coral Garden";
        [SerializeField] string zoneThreeLabel = "Zone 3 · Drop-Off";
        [SerializeField] Vector3 zoneOneLabelPosition = new Vector3(0f, 0f, 82f);
        [SerializeField] Vector3 zoneTwoLabelPosition = new Vector3(0f, 0f, 180f);
        [SerializeField] Vector3 zoneThreeLabelPosition = new Vector3(0f, 0f, 258f);
        [SerializeField] string beachLabel = "Pelangi Beach";
        [SerializeField] Vector3 beachLabelPosition = new Vector3(-50f, 0f, -28f);
        [SerializeField] Transform[] buildings = new Transform[0];
        [SerializeField] Transform[] docks = new Transform[0];
        [SerializeField] Transform[] treeGroups = new Transform[0];
        [SerializeField] Place[] places = new Place[0];
        [SerializeField] string cleanFormat = "{0} · {1}% clean";
        [SerializeField] float bigMapMaxSize = 760f;
        [SerializeField] float bigMapMinSize = 240f;
        [SerializeField] float bigMapScreenMargin = 32f;

        [Serializable]
        class Place
        {
            public string name;
            public Transform target;
            public Color color = Color.white;
        }

        static readonly Color Ink = new Color32(18, 50, 63, 255);
        static readonly Color Wood = new Color32(176, 124, 78, 255);
        static readonly Color Leaf = new Color32(43, 128, 96, 255);
        static readonly Color Bleached = new Color32(244, 240, 230, 255);
        static readonly Color[] Roofs =
        {
            new Color32(255, 122, 107, 255), new Color32(255, 179, 71, 255),
            new Color32(31, 122, 153, 255), new Color32(244, 240, 230, 255),
        };
        static readonly Color[] Corals =
        {
            new Color32(255, 122, 107, 255), new Color32(255, 179, 71, 255),
            new Color32(183, 132, 245, 255), new Color32(90, 209, 165, 255),
        };

        readonly List<(Label label, string name, ZoneId zone)> zoneLabels = new List<(Label, string, ZoneId)>();
        ZoneHealth[] zones = Array.Empty<ZoneHealth>();
        Color32[] pixels;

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
        InputAction back;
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
            back = new InputAction("CloseMap", InputActionType.Button);
            back.AddBinding("<Gamepad>/buttonEast");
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
            back.performed += OnBack;
            back.Enable();
            bigScreen?.RegisterCallback<GeometryChangedEvent>(FitBigMap);
            TrashScanner.Changed += ClearDotsIfOff;
            GameEvents.ZoneHealed += OnZoneHealed;
        }

        void OnDisable()
        {
            toggle.performed -= OnToggle;
            toggle.Disable();
            back.performed -= OnBack;
            back.Disable();
            bigScreen?.UnregisterCallback<GeometryChangedEvent>(FitBigMap);
            TrashScanner.Changed -= ClearDotsIfOff;
            GameEvents.ZoneHealed -= OnZoneHealed;
            if (IsOpen) Close();
        }

        void OnDestroy()
        {
            toggle.Dispose();
            back.Dispose();
            if (mapTexture) Destroy(mapTexture);
        }

        void Start()
        {
            if (!player) player = FindFirstObjectByType<SwimController>();
            zones = FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include);
            Paint();
            AddZoneLabel(zoneOneLabel, ZoneId.Lagoon, zoneOneLabelPosition);
            AddZoneLabel(zoneTwoLabel, ZoneId.CoralGarden, zoneTwoLabelPosition);
            AddZoneLabel(zoneThreeLabel, ZoneId.DropOff, zoneThreeLabelPosition);
            MakeLabel(beachLabel, beachLabelPosition);
            AddPlaces();
        }

        void OnZoneHealed(ZoneId zone) => Paint();

        Label MakeLabel(string text, Vector3 where)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("map-zone-label");
            Pin(label, where);
            bigWorld?.Insert(0, label);
            return label;
        }

        void AddZoneLabel(string text, ZoneId zone, Vector3 where) =>
            zoneLabels.Add((MakeLabel(text, where), text, zone));

        void Pin(VisualElement element, Vector3 where)
        {
            var uv = ToMap(where);
            element.style.left = Length.Percent(uv.x * 100f);
            element.style.top = Length.Percent((1f - uv.y) * 100f);
        }

        void AddPlaces()
        {
            var legend = bigScreen?.Q("bigmap-legend");
            foreach (var place in places)
            {
                if (place == null || !place.target) continue;
                foreach (var world in new[] { miniWorld, bigWorld })
                {
                    if (world == null) continue;
                    var pin = Dot("map-pin", place.color);
                    pin.EnableInClassList("big", world == bigWorld);
                    Pin(pin, place.target.position);
                    world.Add(pin);
                }
                if (legend == null || legend.Q(place.name) != null) continue;
                var entry = new VisualElement { name = place.name, pickingMode = PickingMode.Ignore };
                entry.AddToClassList("map-legend-entry");
                entry.Add(Dot("map-legend-dot", place.color));
                var text = new Label(place.name) { pickingMode = PickingMode.Ignore };
                text.AddToClassList("map-legend-text");
                entry.Add(text);
                legend.Add(entry);
            }
        }

        static VisualElement Dot(string className, Color color)
        {
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.AddToClassList(className);
            dot.style.backgroundColor = color;
            return dot;
        }

        void RefreshZoneLabels()
        {
            foreach (var (label, name, zone) in zoneLabels)
                foreach (var health in zones)
                    if (health && health.Zone == zone)
                        label.text = string.Format(cleanFormat, name, Mathf.FloorToInt(health.Value * 100f + 0.001f));
        }

        void Paint()
        {
            var metresPerPixel = Span / textureSize;
            if (pixels == null || pixels.Length != textureSize * textureSize)
                pixels = new Color32[textureSize * textureSize];
            for (var py = 0; py < textureSize; py++)
            {
                var z = Origin.y + (py + 0.5f) * metresPerPixel;
                for (var px = 0; px < textureSize; px++)
                    pixels[py * textureSize + px] = MapArt.Terrain(Origin.x + (px + 0.5f) * metresPerPixel, z);
            }
            PaintLand();
            PaintCorals();
            if (!mapTexture)
                mapTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false) { name = "WorldMap", wrapMode = TextureWrapMode.Clamp };
            mapTexture.SetPixels32(pixels);
            mapTexture.Apply();
            var background = new StyleBackground(mapTexture);
            if (miniWorld != null) miniWorld.style.backgroundImage = background;
            if (bigWorld != null) bigWorld.style.backgroundImage = background;
        }

        void PaintLand()
        {
            PaintForest();
            foreach (var group in treeGroups)
                if (group)
                    foreach (Transform tree in group)
                    {
                        Disc(tree.position + new Vector3(0.7f, 0f, -0.7f), 1.9f, Ink, 0.3f);
                        Disc(tree.position, 1.8f, Leaf, 1f);
                    }
            var roof = 0;
            foreach (var building in buildings)
                if (building) Block(building, Roofs[roof++ % Roofs.Length]);
            foreach (var dock in docks)
                if (dock) Block(dock, Wood);
        }

        void PaintForest()
        {
            var random = new System.Random(11);
            for (var z = Origin.y; z < Origin.y + Span; z += forestSpacing)
                for (var x = Origin.x; x < Origin.x + Span; x += forestSpacing)
                {
                    var spot = new Vector3(x + (float)random.NextDouble() * forestSpacing, 0f, z + (float)random.NextDouble() * forestSpacing);
                    if (Mathf.Abs(spot.x) < MapArt.CoastHalfWidth(spot.z) + 6f || MapArt.IsTown(spot.x, spot.z - 4f) || random.NextDouble() < 0.45) continue;
                    Disc(spot + new Vector3(0.8f, 0f, -0.8f), 2f, Ink, 0.25f);
                    Disc(spot, 1.8f, Leaf, 0.85f);
                }
        }

        void PaintCorals()
        {
            var index = 0;
            foreach (var health in zones)
            {
                if (!health) continue;
                foreach (var coral in health.GetComponentsInChildren<CoralHealth>(true))
                {
                    var color = Color.Lerp(Bleached, Corals[index++ % Corals.Length], health.Value >= 0.999f ? 1f : 0.2f);
                    Disc(coral.transform.position, 1.5f, Ink, 0.35f);
                    Disc(coral.transform.position, 1.05f, color, 1f);
                }
            }
        }

        void Block(Transform root, Color fill)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            Box(bounds.min + new Vector3(0.9f, 0f, -0.9f), bounds.max + new Vector3(0.9f, 0f, -0.9f), Ink, 0.3f);
            Box(bounds.min, bounds.max, Ink, 0.75f);
            var inset = new Vector3(0.6f, 0f, 0.6f);
            Box(bounds.min + inset, bounds.max - inset, fill, 1f);
        }

        void Box(Vector3 min, Vector3 max, Color color, float opacity)
        {
            var from = ToMap(min) * textureSize;
            var to = ToMap(max) * textureSize;
            for (var y = Mathf.Max(0, Mathf.RoundToInt(from.y)); y < Mathf.Min(textureSize, Mathf.RoundToInt(to.y)); y++)
                for (var x = Mathf.Max(0, Mathf.RoundToInt(from.x)); x < Mathf.Min(textureSize, Mathf.RoundToInt(to.x)); x++)
                    Blend(x, y, color, opacity);
        }

        void Disc(Vector3 world, float radius, Color color, float opacity)
        {
            var centre = ToMap(world) * textureSize;
            var r = radius / Span * textureSize;
            for (var y = Mathf.Max(0, Mathf.FloorToInt(centre.y - r)); y <= Mathf.Min(textureSize - 1, Mathf.CeilToInt(centre.y + r)); y++)
                for (var x = Mathf.Max(0, Mathf.FloorToInt(centre.x - r)); x <= Mathf.Min(textureSize - 1, Mathf.CeilToInt(centre.x + r)); x++)
                    Blend(x, y, color, opacity * Mathf.Clamp01(r - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centre) + 0.5f));
        }

        void Blend(int x, int y, Color color, float opacity)
        {
            var i = y * textureSize + x;
            pixels[i] = Color.Lerp(pixels[i], color, opacity);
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

        void FitBigMap(GeometryChangedEvent evt)
        {
            if (bigWorld == null || bigWorld.parent == null) return;
            var screen = bigScreen.layout;
            var card = bigWorld.parent.layout;
            if (float.IsNaN(screen.height) || screen.height <= 0f || float.IsNaN(card.height)) return;
            var chrome = Mathf.Max(0f, card.height - bigWorld.layout.height);
            var size = BigMapSize(screen.width, screen.height, chrome, bigMapScreenMargin, bigMapMinSize, bigMapMaxSize);
            bigWorld.style.width = size;
            bigWorld.style.height = size;
            var legend = bigScreen.Q("bigmap-legend");
            if (legend != null) legend.style.width = size;
        }

        public static float BigMapSize(float screenWidth, float screenHeight, float chrome, float margin, float min, float max) =>
            Mathf.Clamp(Mathf.Min(screenHeight - chrome - margin * 2f, screenWidth - margin * 2f), min, max);

        void OnBack(InputAction.CallbackContext context)
        {
            if (IsOpen) Close();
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
            if (player) player.SetLocked(this, true);
            PlaySfx(UiSounds.MapOpen);
            RefreshZoneLabels();
            bigScreen.RemoveFromClassList("hidden");
            bigScreen.schedule.Execute(() => bigScreen.EnableInClassList("open", IsOpen)).StartingIn(16);
            nextTrashRefresh = 0f;
        }

        void PlaySfx(AudioClip clip)
        {
            if (!sfx) sfx = GetComponentInParent<AudioSource>();
            if (sfx && clip) sfx.PlayOneShot(clip, GameAudioSettings.ScaleSfx(1f));
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            ModalUiCoordinator.Unregister(this);
            if (player) player.SetLocked(this, false);
            PlaySfx(UiSounds.MapClose);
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
