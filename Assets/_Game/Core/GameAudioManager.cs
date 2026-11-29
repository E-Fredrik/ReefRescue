using ReefRescue.Player;
using ReefRescue.Reef;
using UnityEngine;

namespace ReefRescue.Core
{
    public class GameAudioManager : MonoBehaviour
    {
        [SerializeField] SwimController swim;
        [SerializeField] float musicVolume = 0.22f;
        [SerializeField] float ambienceVolume = 0.32f;
        [SerializeField] float crossfadeSpeed = 1.6f;

        AudioSource beachMusicSrc;
        AudioSource underMusicSrc;
        AudioSource healedMusicSrc;
        AudioSource surfAmbSrc;
        AudioSource underAmbSrc;
        AudioSource rainAmbSrc;
        AudioSource speedboatSrc;
        AudioSource sfxSrc;

        float underwaterMix;
        float healedMix;
        float targetRainMix;
        float rainMix;
        float speedboatTargetVol;
        float speedboatCurrentVol;
        float stepTimer;
        float strokeTimer;
        float bubbleTimer = 4f;
        float whaleTimer = 14f;
        float seagullTimer = 11f;
        readonly float[] lastZoneHealth = new float[8];
        readonly float[] trackedZoneHealth = new float[3];
        readonly bool[] initializedZones = new bool[8];

        void Awake()
        {
            GameAudioSettings.Initialize();
            beachMusicSrc = CreateLoopSource("BGM_Beach", AmbientAudioSynth.BeachBgm, musicVolume * GameAudioSettings.MusicVolume);
            underMusicSrc = CreateLoopSource("BGM_Underwater", AmbientAudioSynth.UnderwaterBgm, 0f);
            healedMusicSrc = CreateLoopSource("BGM_UnderwaterHealed", AmbientAudioSynth.HealedReefBgm, 0f);
            surfAmbSrc = CreateLoopSource("AMB_Surf", AmbientAudioSynth.SurfAmbience, ambienceVolume * GameAudioSettings.MusicVolume);
            underAmbSrc = CreateLoopSource("AMB_Underwater", AmbientAudioSynth.UnderwaterAmbience, 0f);
            rainAmbSrc = CreateLoopSource("AMB_RainStorm", AmbientAudioSynth.RainStorm, 0f);
            speedboatSrc = CreateLoopSource("SFX_Speedboat", AmbientAudioSynth.SpeedboatEngine, 0f);

            var sfxGo = new GameObject("SFX_OneShot");
            sfxGo.transform.SetParent(transform, false);
            sfxSrc = sfxGo.AddComponent<AudioSource>();
            sfxSrc.playOnAwake = false;
            sfxSrc.spatialBlend = 0f;
        }

        void Start()
        {
            if (!swim) swim = FindAnyObjectByType<SwimController>();
            HookSwim();
            beachMusicSrc.Play();
            underMusicSrc.Play();
            healedMusicSrc.Play();
            surfAmbSrc.Play();
            underAmbSrc.Play();
            rainAmbSrc.Play();
        }

        void OnEnable()
        {
            if (!swim) swim = FindAnyObjectByType<SwimController>();
            HookSwim();
            GameEvents.ZoneHealthChanged += OnZoneHealthChanged;
            GameEvents.ZoneHealed += OnZoneHealed;
        }

        void OnDisable()
        {
            UnhookSwim();
            GameEvents.ZoneHealthChanged -= OnZoneHealthChanged;
            GameEvents.ZoneHealed -= OnZoneHealed;
        }

        void HookSwim()
        {
            if (!swim) return;
            swim.Jumped -= OnJump;
            swim.Landed -= OnLand;
            swim.WaterSplashed -= OnWaterSplash;
            swim.Jumped += OnJump;
            swim.Landed += OnLand;
            swim.WaterSplashed += OnWaterSplash;
        }

        void UnhookSwim()
        {
            if (!swim) return;
            swim.Jumped -= OnJump;
            swim.Landed -= OnLand;
            swim.WaterSplashed -= OnWaterSplash;
        }

        AudioSource CreateLoopSource(string goName, AudioClip clip, float initialVol)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = initialVol;
            return src;
        }

        void PlaySfx(AudioClip clip, float vol)
        {
            if (sfxSrc && clip) sfxSrc.PlayOneShot(clip, GameAudioSettings.ScaleSfx(vol));
        }

        void OnJump()
        {
            if (swim && (swim.IsUnderwater || swim.IsSwimming)) return;
            PlaySfx(PlayerSounds.Jump, 0.55f);
        }

        void OnLand()
        {
            if (swim && (swim.IsSwimming || swim.IsUnderwater || swim.transform.position.y < swim.WaterSurfaceY - 0.12f))
                return;
            PlaySfx(PlayerSounds.Land, 0.6f);
        }

        void OnWaterSplash(bool entered) =>
            PlaySfx(entered ? PlayerSounds.DiveSplash : PlayerSounds.SurfaceBreach, 0.72f);

        void OnZoneHealthChanged(ZoneId zone, float val)
        {
            var idx = (int)zone;
            if (idx >= 0 && idx < trackedZoneHealth.Length)
            {
                trackedZoneHealth[idx] = val;
                healedMix = (trackedZoneHealth[0] + trackedZoneHealth[1] + trackedZoneHealth[2]) / 3f;
            }
            if (idx < 0 || idx >= lastZoneHealth.Length) return;
            if (!initializedZones[idx])
            {
                lastZoneHealth[idx] = val;
                initializedZones[idx] = true;
                return;
            }
            if (val > lastZoneHealth[idx] + 0.04f && swim && swim.IsUnderwater)
                PlaySfx(PlayerSounds.CoralPlant, 0.55f);
            lastZoneHealth[idx] = val;
        }

        void OnZoneHealed(ZoneId zone) => PlaySfx(AmbientAudioSynth.ZoneHealedSting, 0.72f);

        public void PlayRainStorm(float intensity) => targetRainMix = Mathf.Clamp01(intensity);

        public void PlaySpeedboatLoop(bool active, float normalizedSpeed = 1f)
        {
            var speed = Mathf.Clamp01(normalizedSpeed);
            speedboatTargetVol = active ? Mathf.Lerp(0.18f, 0.52f, speed) : 0f;
            if (speedboatSrc)
            {
                speedboatSrc.pitch = Mathf.Lerp(0.88f, 1.24f, speed);
                if (active && !speedboatSrc.isPlaying) speedboatSrc.Play();
            }
        }

        public void PlayEndingCue(bool endingA) =>
            PlaySfx(endingA ? AmbientAudioSynth.EndingAFanfare : AmbientAudioSynth.EndingBCue, 0.8f);

        public void PlayOneShot(AudioClip clip, float volume = 0.75f) => PlaySfx(clip, volume);

        void Update()
        {
            var isUnderwater = swim && swim.IsUnderwater;
            var targetMix = isUnderwater ? 1f : 0f;
            underwaterMix = Mathf.MoveTowards(underwaterMix, targetMix, Time.unscaledDeltaTime * crossfadeSpeed);
            rainMix = Mathf.MoveTowards(rainMix, targetRainMix, Time.unscaledDeltaTime * 1.4f);

            var musicScale = GameAudioSettings.MusicVolume;
            var rainDuck = 1f - rainMix * 0.65f;
            beachMusicSrc.volume = musicVolume * (1f - underwaterMix) * rainDuck * musicScale;
            underMusicSrc.volume = musicVolume * underwaterMix * (1f - healedMix * 0.85f) * rainDuck * musicScale;
            healedMusicSrc.volume = musicVolume * underwaterMix * healedMix * rainDuck * musicScale;
            surfAmbSrc.volume = ambienceVolume * (1f - underwaterMix * 0.88f) * rainDuck * musicScale;
            underAmbSrc.volume = ambienceVolume * underwaterMix * musicScale;
            rainAmbSrc.volume = ambienceVolume * 1.15f * rainMix * musicScale;

            if (speedboatSrc)
            {
                speedboatCurrentVol = Mathf.MoveTowards(speedboatCurrentVol, speedboatTargetVol, Time.unscaledDeltaTime * 3.5f);
                speedboatSrc.volume = GameAudioSettings.ScaleSfx(speedboatCurrentVol);
                if (speedboatTargetVol > 0f && !speedboatSrc.isPlaying) speedboatSrc.Play();
                else if (speedboatTargetVol <= 0f && speedboatCurrentVol <= 0.001f && speedboatSrc.isPlaying) speedboatSrc.Stop();
            }

            if (rainMix < 0.1f)
            {
                if (isUnderwater)
                {
                    whaleTimer -= Time.deltaTime;
                    if (whaleTimer <= 0f)
                    {
                        whaleTimer = Random.Range(18f, 30f);
                        PlaySfx(AmbientAudioSynth.WhaleCall, 0.25f);
                    }
                }
                else
                {
                    seagullTimer -= Time.deltaTime;
                    if (seagullTimer <= 0f)
                    {
                        seagullTimer = Random.Range(14f, 24f);
                        PlaySfx(AmbientAudioSynth.SeagullCall, 0.22f);
                    }
                }
            }

            if (!swim || swim.IsLocked || !swim.enabled) return;

            var moving = swim.MoveInput.sqrMagnitude > 0.05f || (swim.IsSwimming && swim.CurrentVelocity.sqrMagnitude > 0.25f);
            var soundKind = ResolveMovementSoundKind(
                swim.IsSwimming,
                swim.IsUnderwater,
                swim.IsGrounded,
                moving,
                swim.transform.position.y,
                swim.WaterSurfaceY);

            switch (soundKind)
            {
                case MovementSoundKind.UnderwaterSwim:
                    stepTimer = 0.05f;
                    strokeTimer -= Time.deltaTime;
                    if (strokeTimer <= 0f)
                    {
                        strokeTimer = swim.IsSprinting ? 0.58f : 0.88f;
                        PlaySfx(PlayerSounds.SwimStroke, 0.52f);
                    }
                    break;
                case MovementSoundKind.SurfaceSwim:
                    stepTimer = 0.05f;
                    strokeTimer -= Time.deltaTime;
                    if (strokeTimer <= 0f)
                    {
                        strokeTimer = swim.IsSprinting ? 0.44f : 0.68f;
                        PlaySfx(PlayerSounds.SurfaceStroke, 0.46f);
                    }
                    break;
                case MovementSoundKind.WaterWade:
                    stepTimer -= Time.deltaTime;
                    if (stepTimer <= 0f)
                    {
                        stepTimer = swim.IsSprinting ? 0.36f : 0.52f;
                        PlaySfx(PlayerSounds.WaterWade, 0.42f);
                    }
                    break;
                case MovementSoundKind.LandStep:
                    stepTimer -= Time.deltaTime;
                    if (stepTimer <= 0f)
                    {
                        stepTimer = swim.IsSprinting ? 0.30f : 0.46f;
                        var isWood = IsStandingOnDock(swim.transform.position);
                        PlaySfx(isWood ? PlayerSounds.WoodStep : PlayerSounds.SandStep, isWood ? 0.45f : 0.38f);
                    }
                    break;
                default:
                    stepTimer = 0.05f;
                    break;
            }

            if (swim.IsSwimming && swim.IsUnderwater)
            {
                bubbleTimer -= Time.deltaTime;
                if (bubbleTimer <= 0f)
                {
                    bubbleTimer = Random.Range(3.2f, 6.0f);
                    PlaySfx(PlayerSounds.RegulatorBubble, 0.35f);
                }
            }
        }

        public enum MovementSoundKind
        {
            None,
            LandStep,
            WaterWade,
            SurfaceSwim,
            UnderwaterSwim
        }

        public static MovementSoundKind ResolveMovementSoundKind(
            bool isSwimming,
            bool isUnderwater,
            bool isGrounded,
            bool isMoving,
            float feetY,
            float waterSurfaceY)
        {
            if (!isMoving) return MovementSoundKind.None;
            if (isSwimming) return isUnderwater ? MovementSoundKind.UnderwaterSwim : MovementSoundKind.SurfaceSwim;
            if (isUnderwater || feetY < waterSurfaceY - 0.08f)
                return isGrounded ? MovementSoundKind.WaterWade : MovementSoundKind.None;
            return isGrounded ? MovementSoundKind.LandStep : MovementSoundKind.None;
        }

        static bool IsStandingOnDock(Vector3 playerPos)
        {
            if (Physics.Raycast(playerPos + Vector3.up * 0.3f, Vector3.down, out var hit, 1.5f))
            {
                var n = hit.collider.name.ToLowerInvariant();
                if (n.Contains("dock") || n.Contains("plank")) return true;
                var p = hit.collider.transform.parent;
                while (p)
                {
                    if (p.name.Contains("P_Dock") || p.name.Contains("DockSteps")) return true;
                    p = p.parent;
                }
            }
            return false;
        }
    }
}
