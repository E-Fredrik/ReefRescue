using System;
using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Creatures;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.Playables;

namespace ReefRescue.Reef
{
    [RequireComponent(typeof(PlayableDirector))]
    public class ZoneHealedSequence : MonoBehaviour
    {
        [SerializeField] private ZoneHealth zone;
        [SerializeField] private Transform cameraRig;
        [SerializeField] private Transform waveOrigin;
        [SerializeField] private float waveMaxRadius = 16f;
        [SerializeField] private float waveEdgeSoftness = 3f;
        [SerializeField, Range(0f, 1f)] private float wave;
        [SerializeField, Range(0f, 1f)] private float healedLook;
        [SerializeField] private LightShafts shafts;
        [SerializeField, Range(0f, 2f)] private float shaftBrightness = 0.35f;
        [SerializeField] private Transform growthRoot;
        [SerializeField] private float growDistance = 3f;
        [SerializeField] private float growSeconds = 4f;
        [SerializeField] private float cutsceneSeconds = 16f;
        [SerializeField] private float cameraGroundClearance = 1.1f;
        [SerializeField] private float cameraWaterCeilingY = -1.6f;
        [SerializeField] private ParticleSystem sparkleRing;
        [SerializeField] private Color groundGlow = new Color(1f, 0.55f, 0.45f, 1f);
        [SerializeField] private float cameraClearance = 2.5f;

        static readonly int HealWaveOriginId = Shader.PropertyToID("_HealWaveOrigin");
        static readonly int HealWaveRadiusId = Shader.PropertyToID("_HealWaveRadius");
        static readonly int HealWaveColorId = Shader.PropertyToID("_HealWaveColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        static readonly Color WiltedFloraColor = new Color(0.56f, 0.54f, 0.46f, 1f);
        static readonly Color[] LushFloraPalette =
        {
            new Color(0.32f, 0.96f, 0.48f, 1f), // vibrant emerald
            new Color(0.86f, 0.92f, 0.30f, 1f), // sunlit golden kelp
            new Color(0.24f, 0.94f, 0.72f, 1f), // jade seafoam
            new Color(0.58f, 1.00f, 0.34f, 1f), // chartreuse lime
            new Color(0.92f, 0.64f, 0.34f, 1f), // warm copper dulse
            new Color(0.20f, 0.80f, 0.52f, 1f), // deep sea-forest
            new Color(0.96f, 0.52f, 0.58f, 1f), // coral fern red-kelp accent
        };

        Transform[] growth = Array.Empty<Transform>();
        Vector3[] growthScales = Array.Empty<Vector3>();
        Vector3[] growthRestPos = Array.Empty<Vector3>();
        Quaternion[] growthRestRot = Array.Empty<Quaternion>();
        bool[] growthIsFlora = Array.Empty<bool>();
        CoralHealth[] growthCorals = Array.Empty<CoralHealth>();
        Renderer[][] growthRenderers = Array.Empty<Renderer[]>();
        float[] growthStart = Array.Empty<float>();

        Transform[] forestStalks = Array.Empty<Transform>();
        Vector3[] forestScales = Array.Empty<Vector3>();
        Renderer[][] forestRenderers = Array.Empty<Renderer[]>();
        float[] forestStart = Array.Empty<float>();

        PlayableDirector director;
        CoralHealth[] corals;
        ZoneAtmosphere atmosphere;
        SwimController swim;
        DiverArms diverArms;
        Camera rigCam;
        MaterialPropertyBlock floraBlock;
        bool played;
        float waveReach;
        SkinnedMeshRenderer[] swayers = Array.Empty<SkinnedMeshRenderer>();
        List<FishSchool> arrivingSchools = new List<FishSchool>();
        readonly List<Shot> shots = new List<Shot>();
        float shotClearance;
        float clock;
        float totalSeconds = 9f;

        struct Shot
        {
            public float start;
            public float end;
            public Vector3 fromPosition;
            public Vector3 toPosition;
            public Vector3 fromLook;
            public Vector3 toLook;
            public float clearance;
            public float ground;
        }
        readonly HashSet<SkinnedMeshRenderer> cleared = new HashSet<SkinnedMeshRenderer>();

        public float WaveRadius => wave * Mathf.Max(waveMaxRadius, waveReach);
        public bool IsPlaying => director && director.state == PlayState.Playing;
        public event Action Finished;

        void Awake() => Init();

        public void Init()
        {
            director = GetComponent<PlayableDirector>();
            corals = zone ? zone.GetComponentsInChildren<CoralHealth>(true) : Array.Empty<CoralHealth>();
            rigCam = cameraRig ? cameraRig.GetComponentInChildren<Camera>(true) : null;
            if (growthRoot && growth.Length == 0)
            {
                growth = new Transform[growthRoot.childCount];
                growthScales = new Vector3[growth.Length];
                growthRestPos = new Vector3[growth.Length];
                growthRestRot = new Quaternion[growth.Length];
                growthIsFlora = new bool[growth.Length];
                growthCorals = new CoralHealth[growth.Length];
                growthRenderers = new Renderer[growth.Length][];
                for (var i = 0; i < growth.Length; i++)
                {
                    var child = growthRoot.GetChild(i);
                    growth[i] = child;
                    growthScales[i] = child.localScale;
                    growthRestPos[i] = child.localPosition;
                    growthRestRot[i] = child.localRotation;
                    growthCorals[i] = child.GetComponentInChildren<CoralHealth>(true);
                    var n = child.name.ToLowerInvariant();
                    growthIsFlora[i] = growthCorals[i] == null && (n.Contains("kelp") || n.Contains("grass") || child.GetComponentInChildren<SwayOffset>(true) != null);
                    growthRenderers[i] = child.GetComponentsInChildren<Renderer>(true);
                }
            }
            if (Application.isPlaying && zone && forestStalks.Length == 0)
            {
                var forestRoot = zone.transform.Find("KelpForests");
                if (forestRoot)
                {
                    forestStalks = new Transform[forestRoot.childCount];
                    forestScales = new Vector3[forestRoot.childCount];
                    forestRenderers = new Renderer[forestRoot.childCount][];
                    for (var i = 0; i < forestStalks.Length; i++)
                    {
                        forestStalks[i] = forestRoot.GetChild(i);
                        forestScales[i] = forestStalks[i].localScale;
                        forestRenderers[i] = forestStalks[i].GetComponentsInChildren<Renderer>(true);
                    }
                }
            }
            growthStart = NotStarted(growth.Length);
            forestStart = NotStarted(forestStalks.Length);
            if (Application.isPlaying)
            {
                foreach (var piece in growth) KeepAnimatingWhileTiny(piece);
                foreach (var stalk in forestStalks) KeepAnimatingWhileTiny(stalk);
            }
            waveReach = ReachToCover(waveOrigin ? waveOrigin.position : transform.position, corals, growth, Mathf.Max(waveEdgeSoftness, growDistance, 7.5f));
            ApplyGrowth();
        }

        static void KeepAnimatingWhileTiny(Transform piece)
        {
            if (!piece) return;
            foreach (var animator in piece.GetComponentsInChildren<Animator>(true))
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var skinned in piece.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                skinned.updateWhenOffscreen = true;
        }

        public static float ReachToCover(Vector3 origin, IReadOnlyList<Component> first, IReadOnlyList<Component> second, float margin)
        {
            var farthest = 0f;
            foreach (var list in new[] { first, second })
            {
                if (list == null) continue;
                for (var i = 0; i < list.Count; i++)
                    if (list[i]) farthest = Mathf.Max(farthest, Vector3.Distance(origin, list[i].transform.position));
            }
            return farthest > 0f ? farthest + margin : 0f;
        }

        static float[] NotStarted(int count)
        {
            var starts = new float[count];
            for (var i = 0; i < count; i++) starts[i] = -1f;
            return starts;
        }

        public static float TimedGrowth(float reached, ref float startTime, float now, float seconds)
        {
            if (reached > 0f && startTime < 0f) startTime = now;
            return startTime < 0f ? 0f : Mathf.Clamp01((now - startTime) / Mathf.Max(0.01f, seconds));
        }

        float Growth(float reached, float[] starts, int i, Vector3 position)
        {
            if (!IsPlaying || i >= starts.Length) return reached;
            if (reached > 0f && starts[i] < 0f && InCameraView(position)) starts[i] = clock;
            if (starts[i] < 0f) return 0f;
            var seconds = Mathf.Min(growSeconds, Mathf.Max(1f, totalSeconds - 0.3f - starts[i]));
            return TimedGrowth(1f, ref starts[i], clock, seconds);
        }

        bool InCameraView(Vector3 position)
        {
            if (!rigCam) return true;
            return IsInView(rigCam.WorldToViewportPoint(position));
        }

        public static bool IsInView(Vector3 viewport) =>
            viewport.z > 0.3f && viewport.x > 0.03f && viewport.x < 0.97f && viewport.y > 0.02f && viewport.y < 0.97f;

        void BuildShots()
        {
            shots.Clear();
            var centre = waveOrigin ? waveOrigin.position : transform.position;
            var halfWidth = 6f;
            var cluster = centre;
            if (growth.Length > 0)
            {
                var minX = float.MaxValue;
                var maxX = float.MinValue;
                var nearest = new List<Vector3>();
                for (var i = 0; i < growth.Length; i++)
                {
                    if (!growth[i]) continue;
                    var rest = growthRoot.TransformPoint(growthRestPos[i]);
                    minX = Mathf.Min(minX, rest.x);
                    maxX = Mathf.Max(maxX, rest.x);
                    nearest.Add(rest);
                }
                if (nearest.Count > 0)
                {
                    halfWidth = Mathf.Clamp((maxX - minX) * 0.4f, 4f, 12f);
                    nearest.Sort((a, b) => (a - centre).sqrMagnitude.CompareTo((b - centre).sqrMagnitude));
                    var sum = Vector3.zero;
                    var take = Mathf.Min(8, nearest.Count);
                    for (var i = 0; i < take; i++) sum += nearest[i];
                    cluster = sum / take;
                }
            }
            void Add(float start, float end, Vector3 fromPos, Vector3 toPos, Vector3 fromLook, Vector3 toLook, float clearance = -1f, float ground = -1f) =>
                shots.Add(new Shot { start = start, end = end, fromPosition = fromPos, toPosition = toPos, fromLook = fromLook, toLook = toLook, clearance = clearance < 0f ? cameraClearance : clearance, ground = ground < 0f ? cameraGroundClearance : ground });
            var subject = cluster + Vector3.up * 0.5f;
            Add(0.00f, 0.18f, centre + new Vector3(-8f, 4f, -13f), centre + new Vector3(-6f, 3.4f, -11f), centre, centre + new Vector3(0f, 0.4f, 1.5f));

            if (NearestFlora(cluster, out var stalk))
            {
                var away = Flat(stalk - cluster);
                var side = Vector3.Cross(Vector3.up, away);
                var from = stalk + away * 1.5f + side * 0.5f + Vector3.up * 1.1f;
                Add(0.18f, 0.40f, from, from - side * 1.0f, subject, subject + side * 0.4f, 0.4f);
            }
            else
            {
                var truck = halfWidth * 0.35f;
                Add(0.18f, 0.40f, centre + new Vector3(-truck, 1.6f, -4f), centre + new Vector3(truck, 1.6f, -3.4f), centre + new Vector3(-truck * 0.5f, 0.4f, 4f), centre + new Vector3(truck * 0.5f, 0.4f, 4.5f));
            }

            var coral = FramingCoral(centre);
            var coralAway = Flat(coral.center - cluster);
            var coralSide = Vector3.Cross(Vector3.up, coralAway);
            var throughFrom = coral.center + coralAway * (Mathf.Max(coral.extents.x, coral.extents.z) + 0.75f) + Vector3.up * coral.extents.y * 0.45f - coralSide * 0.25f;
            Add(0.40f, 0.60f, throughFrom, throughFrom - coralAway * 0.15f + coralSide * 0.5f, subject, subject + coralSide * 0.3f, 0.1f, 0.3f);

            var rock = NearestDecor(FindObjectsByType<MeshRenderer>(), "rock", centre);
            if (rock)
            {
                var b = rock.bounds;
                var away = Flat(b.center - cluster);
                var side = Vector3.Cross(Vector3.up, away);
                var from = new Vector3(b.center.x, b.center.y, b.center.z) + away * (Mathf.Max(b.extents.x, b.extents.z) + 0.9f);
                Add(0.60f, 0.82f, from, from + Vector3.up * 1.5f + side * 0.9f, subject, subject + Vector3.up * 0.3f, 0.6f);
            }
            else
            {
                Add(0.60f, 0.82f, cluster + Quaternion.Euler(0f, -32f, 0f) * new Vector3(0f, 1.6f, -5f), cluster + Quaternion.Euler(0f, 32f, 0f) * new Vector3(0f, 1.6f, -5f), subject, subject);
            }

            Add(0.82f, 1.00f, centre + new Vector3(0f, 2.8f, -6f), centre + new Vector3(0.8f, 3.6f, -10f), centre + new Vector3(0f, 1f, 4f), centre + new Vector3(0f, 0.7f, 3f));
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.back;
        }

        T NearestDecor<T>(T[] renderers, string kind, Vector3 around) where T : Renderer
        {
            T best = null;
            var bestDistance = float.MaxValue;
            foreach (var r in renderers)
            {
                if (!r || !r.enabled || !r.name.ToLowerInvariant().Contains(kind) || (growthRoot && r.transform.IsChildOf(growthRoot))) continue;
                var size = r.bounds.size;
                if (Mathf.Max(size.x, size.z) < 0.9f || Mathf.Max(size.x, size.z) > 4f) continue;
                var distance = Vector3.Distance(r.bounds.center, around);
                if (distance < 3f || distance > 14f || distance >= bestDistance) continue;
                best = r;
                bestDistance = distance;
            }
            return best;
        }

        bool NearestFlora(Vector3 around, out Vector3 stalk)
        {
            stalk = around;
            var bestScore = float.MaxValue;
            for (var i = 0; i < growth.Length; i++)
            {
                if (!growth[i] || !growthIsFlora[i]) continue;
                var rest = growthRoot.TransformPoint(growthRestPos[i]);
                var score = Mathf.Abs(Vector3.Distance(rest, around) - 5f);
                if (score >= bestScore) continue;
                stalk = rest;
                bestScore = score;
            }
            return bestScore < 3f;
        }

        Bounds FramingCoral(Vector3 around)
        {
            var best = new Bounds(around, Vector3.one);
            var bestScore = float.MaxValue;
            foreach (var coral in corals)
            {
                var body = coral ? coral.GetComponentInChildren<Renderer>() : null;
                if (!body || !body.enabled || !body.gameObject.activeInHierarchy || body.bounds.size.y < 0.3f) continue;
                var name = body.name.ToLowerInvariant();
                var open = name.Contains("branch") || name.Contains("fan");
                var score = (body.bounds.center - around).magnitude + (open ? 0f : 20f);
                if (score >= bestScore) continue;
                best = body.bounds;
                bestScore = score;
            }
            return best;
        }

        void PlaceCamera()
        {
            if (!cameraRig) return;
            if (shots.Count == 0)
            {
                if (waveOrigin) cameraRig.LookAt(waveOrigin);
                return;
            }
            var f = Mathf.Clamp01(clock / Mathf.Max(0.01f, totalSeconds));
            var index = shots.Count - 1;
            for (var i = 0; i < shots.Count; i++)
                if (f < shots[i].end) { index = i; break; }
            EvaluateShot(shots[index], f, out var position, out var look);
            shotClearance = shots[index].clearance;
            var groundClearance = shots[index].ground;
            if (Physics.Raycast(position + Vector3.up * 6f, Vector3.down, out var ground, 30f, ~0, QueryTriggerInteraction.Ignore))
                position.y = Mathf.Max(position.y, ground.point.y + groundClearance);
            position.y = Mathf.Min(position.y, cameraWaterCeilingY);
            cameraRig.SetPositionAndRotation(position, CinematicMotion.Frame(position, look, clock, 0.8f));
            if (rigCam) CinematicLens.Focus(rigCam, look);
        }

        static void EvaluateShot(Shot shot, float f, out Vector3 position, out Vector3 look)
        {
            var u = CinematicMotion.Ease(Mathf.InverseLerp(shot.start, shot.end, f));
            position = Vector3.Lerp(shot.fromPosition, shot.toPosition, u);
            look = Vector3.Lerp(shot.fromLook, shot.toLook, u);
        }

        public static Quaternion GrowthSway(float t, int seed)
        {
            var settle = 1f - Mathf.Clamp01(t);
            var phase = seed * 1.7f;
            return Quaternion.Euler(Mathf.Sin(t * Mathf.PI * 3f + phase) * 9f * settle, 0f, Mathf.Cos(t * Mathf.PI * 2.4f + phase) * 7f * settle);
        }

        public static float GrowAmount(float distance, float waveRadius, float growDistance) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((waveRadius - distance) / Mathf.Max(0.01f, growDistance)));

        public static Vector3 EvaluateKelpGrowthScale(Vector3 fullScale, float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0.001f) return Vector3.zero;
            var easeY = Mathf.SmoothStep(0f, 1f, t);
            var easeXZ = Mathf.Lerp(0.2f, 1f, t * t);
            return new Vector3(fullScale.x * easeXZ, fullScale.y * easeY, fullScale.z * easeXZ);
        }

        public static void EvaluateCoralFloorEmergence(
            Vector3 fullScale,
            Vector3 restLocalPos,
            float t,
            float sinkDepth,
            out Vector3 scale,
            out Vector3 localPos)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0.001f)
            {
                scale = Vector3.zero;
                localPos = restLocalPos - Vector3.up * sinkDepth;
                return;
            }
            var rise = Mathf.SmoothStep(0f, 1f, t);
            var overshoot = t + Mathf.Sin(t * Mathf.PI) * 0.06f * (1f - t * 0.5f);
            var xzScale = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(overshoot));
            var yScale = Mathf.Lerp(0.15f, 1f, rise);
            scale = new Vector3(fullScale.x * xzScale, fullScale.y * yScale, fullScale.z * xzScale);
            localPos = new Vector3(restLocalPos.x, restLocalPos.y - sinkDepth * (1f - rise), restLocalPos.z);
        }

        public static Color EvaluateFloraTint(int index, float healedT)
        {
            var palette = LushFloraPalette[Mathf.Abs(index) % LushFloraPalette.Length];
            return Color.Lerp(WiltedFloraColor, palette, Mathf.Clamp01(healedT));
        }

        void ApplyFloraColor(Renderer[] renderers, int index, float healedT)
        {
            if (renderers == null || renderers.Length == 0) return;
            floraBlock ??= new MaterialPropertyBlock();
            var c = EvaluateFloraTint(index, healedT);
            floraBlock.SetColor(BaseColorId, c);
            floraBlock.SetColor(ColorId, c);
            for (var r = 0; r < renderers.Length; r++)
                if (renderers[r]) renderers[r].SetPropertyBlock(floraBlock);
        }

        void ApplyGrowth()
        {
            var origin = waveOrigin ? waveOrigin.position : transform.position;
            var effectiveGrow = Mathf.Max(growDistance, 7.5f);
            var activeRadius = WaveRadius;

            for (var i = 0; i < growth.Length; i++)
            {
                if (!growth[i]) continue;
                var flat = growth[i].position - origin;
                flat.y = 0f;
                var amount = Growth(GrowAmount(flat.magnitude, activeRadius, effectiveGrow), growthStart, i, growth[i].position);

                if (growthIsFlora != null && i < growthIsFlora.Length && growthIsFlora[i])
                {
                    growth[i].localPosition = growthRestPos[i];
                    growth[i].localRotation = growthRestRot[i] * GrowthSway(amount, i);
                    growth[i].localScale = EvaluateKelpGrowthScale(growthScales[i], amount);
                    growth[i].gameObject.SetActive(amount > 0.001f);
                    if (amount > 0.001f && growthRenderers != null && i < growthRenderers.Length)
                        ApplyFloraColor(growthRenderers[i], i, amount);
                }
                else
                {
                    EvaluateCoralFloorEmergence(growthScales[i], growthRestPos[i], amount, 0.55f, out var cScale, out var cPos);
                    growth[i].localPosition = cPos;
                    growth[i].localScale = cScale;
                    growth[i].gameObject.SetActive(amount > 0.001f);
                    if (amount > 0.001f && growthCorals != null && i < growthCorals.Length && growthCorals[i])
                        growthCorals[i].SetHealth(Mathf.Clamp01(amount * 1.25f));
                }
            }

            for (var i = 0; i < forestStalks.Length; i++)
            {
                if (!forestStalks[i]) continue;
                var flat = forestStalks[i].position - origin;
                flat.y = 0f;
                var amount = Growth(wave >= 0.999f && !IsPlaying ? 1f : GrowAmount(flat.magnitude, activeRadius, effectiveGrow), forestStart, i, forestStalks[i].position);
                var heightFactor = Mathf.Lerp(0.18f, 1.0f, Mathf.SmoothStep(0f, 1f, amount));
                var widthFactor = Mathf.Lerp(0.55f, 1.0f, Mathf.SmoothStep(0f, 1f, amount));
                var baseScale = forestScales[i];
                forestStalks[i].localScale = new Vector3(baseScale.x * widthFactor, baseScale.y * heightFactor, baseScale.z * widthFactor);
                if (forestRenderers != null && i < forestRenderers.Length)
                    ApplyFloraColor(forestRenderers[i], i + 3, Mathf.Max(healedLook, amount));
            }
        }

        void ShowGroundWave(bool playing)
        {
            Shader.SetGlobalVector(HealWaveOriginId, waveOrigin ? waveOrigin.position : transform.position);
            Shader.SetGlobalFloat(HealWaveRadiusId, playing ? WaveRadius : -100f);
            Shader.SetGlobalColor(HealWaveColorId, groundGlow);
            if (!sparkleRing) return;
            var shape = sparkleRing.shape;
            shape.radius = Mathf.Max(0.1f, WaveRadius);
            var emission = sparkleRing.emission;
            emission.enabled = playing && wave > 0.01f && wave < 0.99f;
            if (playing && !sparkleRing.isPlaying) sparkleRing.Play();
        }

        void Start()
        {
            if (zone)
            {
                foreach (var candidate in FindObjectsByType<ZoneAtmosphere>(FindObjectsInactive.Include))
                    if (candidate.Zone == zone.Zone) atmosphere = candidate;
            }
            swim = FindFirstObjectByType<SwimController>(FindObjectsInactive.Include);
            diverArms = swim ? swim.GetComponent<DiverArms>() : FindFirstObjectByType<DiverArms>(FindObjectsInactive.Include);
        }

        void OnEnable()
        {
            GameEvents.ZoneHealed += OnZoneHealed;
            if (director) director.stopped += OnFinished;
        }

        void OnDisable()
        {
            GameEvents.ZoneHealed -= OnZoneHealed;
            if (director) director.stopped -= OnFinished;
            ShowGroundWave(false);
            ReleaseLocks();
        }

        public void EnsureStarted()
        {
            if (played) return;
            played = true;
            if (!director) return;
            CutsceneState.Enter(this);
            if (swim) swim.SetLocked(this, true);
            if (diverArms) diverArms.SetArmsVisible(false);
            if (rigCam) ActiveCameraResolver.Push(rigCam);
            CutsceneState.SetHudHidden(this, true);
            swayers = FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include);
            growthStart = NotStarted(growth.Length);
            forestStart = NotStarted(forestStalks.Length);
            clock = 0f;
            totalSeconds = Mathf.Max((float)director.duration, cutsceneSeconds);
            director.Play();
            if (director.playableGraph.IsValid() && director.playableGraph.GetRootPlayableCount() > 0)
                director.playableGraph.GetRootPlayable(0).SetSpeed(director.duration / totalSeconds);
            director.Evaluate();
            BuildShots();
            PlaceCamera();
            StageZoneFishArrival();
        }

        void StageZoneFishArrival()
        {
            if (!zone) return;
            var schools = FindObjectsByType<FishSchool>(FindObjectsInactive.Include);
            var matched = new List<FishSchool>();
            for (var i = 0; i < schools.Length; i++)
            {
                var s = schools[i];
                if (s && s.Zone != null && s.Zone.Zone == zone.Zone)
                    matched.Add(s);
            }
            arrivingSchools = matched;
            StageWaitingSchools();
        }

        void StageWaitingSchools()
        {
            var focus = waveOrigin ? waveOrigin.position : transform.position;
            for (var i = 0; i < arrivingSchools.Count; i++)
            {
                var school = arrivingSchools[i];
                if (!school || !school.gameObject.activeInHierarchy) continue;
                school.BeginSwimInFromOutside(rigCam, focus, i, arrivingSchools.Count, true);
                arrivingSchools[i] = null;
            }
        }

        public void StopNow()
        {
            if (!IsPlaying) return;
            director.stopped -= OnFinished;
            director.Stop();
            if (isActiveAndEnabled) director.stopped += OnFinished;
            wave = 1f;
            healedLook = 1f;
            shaftBrightness = 1f;
            Apply();
            ShowGroundWave(false);
            ReleaseLocks();
        }

        public void RestoreAsHealed()
        {
            played = true;
            wave = 1f;
            healedLook = 1f;
            shaftBrightness = 1f;
            Apply();
        }

        void OnZoneHealed(ZoneId healed)
        {
            if (!zone || healed != zone.Zone || played) return;
            EnsureStarted();
        }

        void OnFinished(PlayableDirector finished)
        {
            wave = 1f;
            healedLook = 1f;
            shaftBrightness = 1f;
            Apply();
            ShowGroundWave(false);
            ReleaseLocks();
            Finished?.Invoke();
        }

        void ReleaseLocks()
        {
            CutsceneState.Exit(this);
            CutsceneState.SetHudHidden(this, false);
            ClearCameraView(false);
            swayers = Array.Empty<SkinnedMeshRenderer>();
            if (swim) swim.SetLocked(this, false);
            if (diverArms) diverArms.SetArmsVisible(true);
            if (rigCam) ActiveCameraResolver.Pop(rigCam);
        }

        void LateUpdate()
        {
            if (!director || director.state != PlayState.Playing) return;
            clock += Time.deltaTime;
            Apply();
            ShowGroundWave(true);
            PlaceCamera();
            ClearCameraView(true);
            StageWaitingSchools();
        }

        public static bool BlocksCamera(Bounds bounds, Vector3 cameraPosition, float clearance) =>
            bounds.SqrDistance(cameraPosition) < clearance * clearance;

        void ClearCameraView(bool active)
        {
            var eye = rigCam ? rigCam.transform.position : Vector3.zero;
            foreach (var swayer in swayers)
            {
                if (!swayer) continue;
                var blocks = active && rigCam && BlocksCamera(swayer.bounds, eye, shotClearance > 0f ? shotClearance : cameraClearance);
                if (blocks && !swayer.forceRenderingOff && cleared.Add(swayer)) swayer.forceRenderingOff = true;
                else if (!blocks && cleared.Remove(swayer)) swayer.forceRenderingOff = false;
            }
        }

        public void Apply()
        {
            if (corals != null && waveOrigin)
                foreach (var coral in corals)
                    if (coral) coral.SetWave(waveOrigin.position, WaveRadius);
            if (atmosphere) atmosphere.SetHealed(healedLook);
            if (shafts) shafts.SetBrightness(shaftBrightness);
            ApplyGrowth();
        }
    }
}
