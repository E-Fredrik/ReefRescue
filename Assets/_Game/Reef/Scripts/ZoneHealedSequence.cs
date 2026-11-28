using System;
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
        [SerializeField, Range(0f, 1f)] private float wave;
        [SerializeField, Range(0f, 1f)] private float healedLook;
        [SerializeField] private LightShafts shafts;
        [SerializeField, Range(0f, 2f)] private float shaftBrightness = 0.35f;

        PlayableDirector director;
        CoralHealth[] corals;
        ZoneAtmosphere atmosphere;
        SwimController swim;
        DiverArms diverArms;
        Camera rigCam;
        bool played;

        public float WaveRadius => wave * waveMaxRadius;
        public bool IsPlaying => director && director.state == PlayState.Playing;
        public event Action Finished;

        void Awake() => Init();

        public void Init()
        {
            director = GetComponent<PlayableDirector>();
            corals = zone ? zone.GetComponentsInChildren<CoralHealth>() : Array.Empty<CoralHealth>();
            rigCam = cameraRig ? cameraRig.GetComponentInChildren<Camera>(true) : null;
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
            director.Play();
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
            ReleaseLocks();
            Finished?.Invoke();
        }

        void ReleaseLocks()
        {
            CutsceneState.Exit(this);
            if (swim) swim.SetLocked(this, false);
            if (diverArms) diverArms.SetArmsVisible(true);
            if (rigCam) ActiveCameraResolver.Pop(rigCam);
        }

        void LateUpdate()
        {
            if (!director || director.state != PlayState.Playing) return;
            Apply();
            if (cameraRig && waveOrigin) cameraRig.LookAt(waveOrigin);
        }

        public void Apply()
        {
            if (corals != null && waveOrigin)
                foreach (var coral in corals)
                    if (coral) coral.SetWave(waveOrigin.position, WaveRadius);
            if (atmosphere) atmosphere.SetHealed(healedLook);
            if (shafts) shafts.SetBrightness(shaftBrightness);
        }
    }
}
