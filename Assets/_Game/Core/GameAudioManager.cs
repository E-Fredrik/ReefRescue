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
        AudioSource surfAmbSrc;
        AudioSource underAmbSrc;
        AudioSource sfxSrc;

        float underwaterMix;
        float stepTimer;
        float strokeTimer;
        float bubbleTimer = 4f;
        readonly float[] lastZoneHealth = new float[8];
        bool initializedZones;

        void Awake()
        {
            beachMusicSrc = CreateLoopSource("BGM_Beach", AmbientAudioSynth.BeachBgm, musicVolume);
            underMusicSrc = CreateLoopSource("BGM_Underwater", AmbientAudioSynth.UnderwaterBgm, 0f);
            surfAmbSrc = CreateLoopSource("AMB_Surf", AmbientAudioSynth.SurfAmbience, ambienceVolume);
            underAmbSrc = CreateLoopSource("AMB_Underwater", AmbientAudioSynth.UnderwaterAmbience, 0f);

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
            surfAmbSrc.Play();
            underAmbSrc.Play();
        }

        void OnEnable()
        {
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

        void OnJump()
        {
            if (sfxSrc) sfxSrc.PlayOneShot(PlayerSounds.Jump, 0.55f);
        }

        void OnLand()
        {
            if (sfxSrc) sfxSrc.PlayOneShot(PlayerSounds.Land, 0.6f);
        }

        void OnWaterSplash(bool entered)
        {
            if (!sfxSrc) return;
            sfxSrc.PlayOneShot(entered ? PlayerSounds.DiveSplash : PlayerSounds.SurfaceBreach, 0.72f);
        }

        void OnZoneHealthChanged(ZoneId zone, float val)
        {
            var idx = (int)zone;
            if (idx < 0 || idx >= lastZoneHealth.Length) return;
            if (!initializedZones)
            {
                lastZoneHealth[idx] = val;
                initializedZones = true;
                return;
            }
            if (val > lastZoneHealth[idx] + 0.04f && swim && swim.IsUnderwater && sfxSrc)
                sfxSrc.PlayOneShot(PlayerSounds.CoralPlant, 0.55f);
            lastZoneHealth[idx] = val;
        }

        void OnZoneHealed(ZoneId zone)
        {
            if (sfxSrc) sfxSrc.PlayOneShot(TrashBeach.TrashSounds.Discovery(Rarity.Legendary), 0.7f);
        }

        void Update()
        {
            var isUnderwater = swim && swim.IsUnderwater;
            var targetMix = isUnderwater ? 1f : 0f;
            underwaterMix = Mathf.MoveTowards(underwaterMix, targetMix, Time.unscaledDeltaTime * crossfadeSpeed);

            beachMusicSrc.volume = musicVolume * (1f - underwaterMix);
            underMusicSrc.volume = musicVolume * underwaterMix;
            surfAmbSrc.volume = ambienceVolume * (1f - underwaterMix * 0.88f);
            underAmbSrc.volume = ambienceVolume * underwaterMix;

            if (!swim || swim.IsLocked || !swim.enabled) return;

            if (swim.IsSwimming)
            {
                if (swim.MoveInput.sqrMagnitude > 0.05f)
                {
                    strokeTimer -= Time.deltaTime;
                    if (strokeTimer <= 0f)
                    {
                        strokeTimer = swim.IsSprinting ? 0.45f : 0.72f;
                        sfxSrc.PlayOneShot(PlayerSounds.SwimStroke, 0.48f);
                    }
                }
                if (swim.IsUnderwater)
                {
                    bubbleTimer -= Time.deltaTime;
                    if (bubbleTimer <= 0f)
                    {
                        bubbleTimer = Random.Range(3.2f, 6.0f);
                        sfxSrc.PlayOneShot(PlayerSounds.RegulatorBubble, 0.35f);
                    }
                }
            }
            else if (swim.IsGrounded && swim.MoveInput.sqrMagnitude > 0.05f)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    stepTimer = swim.IsSprinting ? 0.30f : 0.46f;
                    var isWood = IsStandingOnDock(swim.transform.position);
                    sfxSrc.PlayOneShot(isWood ? PlayerSounds.WoodStep : PlayerSounds.SandStep, isWood ? 0.45f : 0.38f);
                }
            }
            else
            {
                stepTimer = 0.05f;
            }
        }

        static bool IsStandingOnDock(Vector3 playerPos)
        {
            if (Physics.Raycast(playerPos + Vector3.up * 0.3f, Vector3.down, out var hit, 1.5f))
            {
                var n = hit.collider.name.ToLowerInvariant();
                if (n.Contains("dock") || n.Contains("ramp") || n.Contains("plank")) return true;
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
