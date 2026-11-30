using ReefRescue.Core;
using ReefRescue.Creatures;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ReefRescue.Player
{
    public class PlayerFeedback : MonoBehaviour
    {
        const int SampleRate = 22050;

        [SerializeField] PlayerStats stats;
        [SerializeField] OxygenTank oxygen;
        [SerializeField] PlayerHealth health;
        [SerializeField] Volume volume;
        [SerializeField] AudioSource heartbeat;
        [SerializeField] Color damageColor = new Color(0.88f, 0.08f, 0.12f);
        [SerializeField] Color drowningColor = new Color(0.55f, 0.02f, 0.05f);
        [SerializeField] Color drownedColor = new Color(0.22f, 0f, 0.02f);
        [SerializeField] float drownDarkenPerSecond = 0.35f;
        [SerializeField] float drownRecoverPerSecond = 1.6f;
        [SerializeField] float lowOxygenVignette = 0.78f;
        [SerializeField] float damageVignette = 0.72f;
        [SerializeField] float lowHealthVignette = 0.65f;
        [SerializeField] float lowHealthPulseSpeed = 4.5f;

        Vignette vignette;
        SwimController swim;
        Armor armor;
        AudioSource sfx;
        float flash;

        public float DrowningPulseAmount { get; private set; }
        public float DamageFlashAmount => flash;

        void Awake()
        {
            if (volume && volume.profile) volume.profile.TryGet(out vignette);
            if (heartbeat)
            {
                heartbeat.clip = HeartbeatClip();
                heartbeat.loop = true;
            }
            swim = GetComponent<SwimController>();
            armor = GetComponent<Armor>();
            sfx = GetComponent<AudioSource>();
        }

        void OnEnable()
        {
            if (health) health.Damaged += OnDamaged;
            if (armor) armor.Blocked += OnArmorBlocked;
        }

        void OnDisable()
        {
            if (health) health.Damaged -= OnDamaged;
            if (armor) armor.Blocked -= OnArmorBlocked;
            if (heartbeat && heartbeat.isPlaying) heartbeat.Stop();
        }

        void OnDamaged(float amount)
        {
            flash = 1f;
            if (swim) swim.AddCameraShake(0.85f);
            if (sfx) sfx.PlayOneShot(PlayerSounds.Hurt, GameAudioSettings.ScaleSfx(0.85f));
        }

        void OnArmorBlocked(float amount)
        {
            if (swim) swim.AddCameraShake(0.35f);
        }

        public static float StepDrowning(float current, float lowAmount, float darkenPerSecond, float recoverPerSecond, float deltaTime)
        {
            var target = lowAmount > 0f ? Mathf.Pow(Mathf.Clamp01(lowAmount), 0.8f) : 0f;
            var rate = target > current ? darkenPerSecond : recoverPerSecond;
            return Mathf.MoveTowards(current, target, rate * Mathf.Max(0f, deltaTime));
        }

        void Update()
        {
            if (!stats || !oxygen || !health) return;
            var low = LowOxygenAmount(oxygen.Normalized, stats.lowOxygenFraction);
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime / Mathf.Max(0.05f, stats.damageFlashSeconds));

            DrowningPulseAmount = StepDrowning(DrowningPulseAmount, low, drownDarkenPerSecond, drownRecoverPerSecond, Time.deltaTime);

            var hurt = Mathf.Sqrt(LowOxygenAmount(health.Normalized, health.LowFraction));
            var hurtPulse = hurt * (0.75f + 0.25f * Mathf.Sin(Time.time * lowHealthPulseSpeed));

            if (vignette)
            {
                vignette.intensity.value = Mathf.Max(
                    DrowningPulseAmount * lowOxygenVignette,
                    flash * damageVignette,
                    hurtPulse * lowHealthVignette);
                var redMix = Mathf.Clamp01(Mathf.Max(flash, hurt, DrowningPulseAmount * 0.95f));
                var drownRed = Color.Lerp(drowningColor, drownedColor, DrowningPulseAmount);
                var targetRed = Color.Lerp(drownRed, damageColor, Mathf.Clamp01(flash * 1.15f));
                vignette.color.value = Color.Lerp(Color.black, targetRed, redMix);
            }

            if (heartbeat)
            {
                if (Time.timeScale <= 0f || CutsceneState.IsActive)
                {
                    if (heartbeat.isPlaying) heartbeat.Stop();
                }
                else
                {
                    if (low > 0f && !heartbeat.isPlaying) heartbeat.Play();
                    if (low <= 0f && heartbeat.isPlaying) heartbeat.Stop();
                    heartbeat.volume = Mathf.Clamp01(0.25f + low * 0.75f) * GameAudioSettings.SfxVolume;
                    heartbeat.pitch = 1f + low * 0.65f;
                }
            }
        }

        public static float LowOxygenAmount(float oxygenNormalized, float lowFraction) =>
            lowFraction <= 0f ? 0f : Mathf.Clamp01(1f - oxygenNormalized / lowFraction);

        static AudioClip HeartbeatClip()
        {
            var samples = new float[SampleRate];
            foreach (var (start, gain) in new[] { (0f, 1f), (0.22f, 0.7f) })
            {
                var offset = (int)(start * SampleRate);
                for (var i = 0; i + offset < samples.Length && i < SampleRate / 4; i++)
                {
                    var t = (float)i / SampleRate;
                    samples[offset + i] += gain * Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-t / 0.05f);
                }
            }
            var clip = AudioClip.Create("Heartbeat", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
