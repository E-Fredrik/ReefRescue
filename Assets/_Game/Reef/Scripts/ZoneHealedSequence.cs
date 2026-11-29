using System;
using System.Collections.Generic;
using ReefRescue.Core;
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
        [SerializeField] private ParticleSystem sparkleRing;
        [SerializeField] private Color groundGlow = new Color(1f, 0.55f, 0.45f, 1f);
        [SerializeField] private float cameraClearance = 2.5f;

        static readonly int HealWaveOriginId = Shader.PropertyToID("_HealWaveOrigin");
        static readonly int HealWaveRadiusId = Shader.PropertyToID("_HealWaveRadius");
        static readonly int HealWaveColorId = Shader.PropertyToID("_HealWaveColor");

        Transform[] growth = Array.Empty<Transform>();
        Vector3[] growthScales = Array.Empty<Vector3>();

        PlayableDirector director;
        CoralHealth[] corals;
        ZoneAtmosphere atmosphere;
        SwimController swim;
        DiverArms diverArms;
        Camera rigCam;
        bool played;
        float waveReach;
        SkinnedMeshRenderer[] swayers = Array.Empty<SkinnedMeshRenderer>();
        readonly HashSet<SkinnedMeshRenderer> cleared = new HashSet<SkinnedMeshRenderer>();

        public float WaveRadius => wave * Mathf.Max(waveMaxRadius, waveReach);
        public bool IsPlaying => director && director.state == PlayState.Playing;
        public event Action Finished;

        void Awake() => Init();

        public void Init()
        {
            director = GetComponent<PlayableDirector>();
            corals = zone ? zone.GetComponentsInChildren<CoralHealth>() : Array.Empty<CoralHealth>();
            rigCam = cameraRig ? cameraRig.GetComponentInChildren<Camera>(true) : null;
            if (growthRoot && growth.Length == 0)
            {
                growth = new Transform[growthRoot.childCount];
                growthScales = new Vector3[growth.Length];
                for (var i = 0; i < growth.Length; i++)
                {
                    growth[i] = growthRoot.GetChild(i);
                    growthScales[i] = growth[i].localScale;
                }
            }
            waveReach = ReachToCover(waveOrigin ? waveOrigin.position : transform.position, corals, growth, Mathf.Max(waveEdgeSoftness, growDistance));
            ApplyGrowth();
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

        public static float GrowAmount(float distance, float waveRadius, float growDistance) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((waveRadius - distance) / Mathf.Max(0.01f, growDistance)));

        void ApplyGrowth()
        {
            var origin = waveOrigin ? waveOrigin.position : transform.position;
            for (var i = 0; i < growth.Length; i++)
            {
                if (!growth[i]) continue;
                var flat = growth[i].position - origin;
                flat.y = 0f;
                var amount = GrowAmount(flat.magnitude, WaveRadius, growDistance);
                growth[i].localScale = growthScales[i] * amount;
                growth[i].gameObject.SetActive(amount > 0.001f);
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
            director.Play();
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
            Apply();
            ShowGroundWave(true);
            if (cameraRig && waveOrigin) cameraRig.LookAt(waveOrigin);
            ClearCameraView(true);
        }

        public static bool BlocksCamera(Bounds bounds, Vector3 cameraPosition, float clearance) =>
            bounds.SqrDistance(cameraPosition) < clearance * clearance;

        void ClearCameraView(bool active)
        {
            var eye = rigCam ? rigCam.transform.position : Vector3.zero;
            foreach (var swayer in swayers)
            {
                if (!swayer) continue;
                var blocks = active && rigCam && BlocksCamera(swayer.bounds, eye, cameraClearance);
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
