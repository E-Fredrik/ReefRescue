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
        bool played;

        public float WaveRadius => wave * waveMaxRadius;
        public bool IsPlaying => director && director.state == PlayState.Playing;
        public event Action Finished;

        void Awake() => Init();

        public void Init()
        {
            director = GetComponent<PlayableDirector>();
            corals = zone.GetComponentsInChildren<CoralHealth>();
        }

        void Start()
        {
            foreach (var candidate in FindObjectsByType<ZoneAtmosphere>(FindObjectsInactive.Include))
                if (candidate.Zone == zone.Zone) atmosphere = candidate;
            swim = FindFirstObjectByType<SwimController>();
        }

        void OnEnable()
        {
            GameEvents.ZoneHealed += OnZoneHealed;
            director.stopped += OnFinished;
        }

        void OnDisable()
        {
            CutsceneState.Exit(this);
            GameEvents.ZoneHealed -= OnZoneHealed;
            director.stopped -= OnFinished;
        }

        void OnZoneHealed(ZoneId healed)
        {
            if (healed != zone.Zone || played) return;
            played = true;
            CutsceneState.Enter(this);
            if (swim) swim.SetLocked(this, true);
            director.Play();
        }

        void OnFinished(PlayableDirector finished)
        {
            wave = 1f;
            healedLook = 1f;
            shaftBrightness = 1f;
            Apply();
            CutsceneState.Exit(this);
            if (swim) swim.SetLocked(this, false);
            Finished?.Invoke();
        }

        void LateUpdate()
        {
            if (director.state != PlayState.Playing) return;
            Apply();
            cameraRig.LookAt(waveOrigin);
        }

        public void Apply()
        {
            foreach (var coral in corals) coral.SetWave(waveOrigin.position, WaveRadius);
            if (atmosphere) atmosphere.SetHealed(healedLook);
            if (shafts) shafts.SetBrightness(shaftBrightness);
        }
    }
}
