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
        [SerializeField] Color damageColor = new Color(1f, 0.353f, 0.431f);
        [SerializeField] float lowOxygenVignette = 0.55f;
        [SerializeField] float damageVignette = 0.45f;
        [SerializeField] float lowHealthFraction = 0.3f;
        [SerializeField] float lowHealthVignette = 0.6f;
        [SerializeField] float lowHealthPulseSpeed = 4f;

        Vignette vignette;
        float flash;

        void Awake()
        {
            volume.profile.TryGet(out vignette);
            heartbeat.clip = HeartbeatClip();
            heartbeat.loop = true;
        }

        void OnEnable() => health.Damaged += OnDamaged;

        void OnDisable() => health.Damaged -= OnDamaged;

        void OnDamaged(float amount) => flash = 1f;

        void Update()
        {
            var low = LowOxygenAmount(oxygen.Normalized, stats.lowOxygenFraction);
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime / stats.damageFlashSeconds);
            var hurt = Mathf.Sqrt(LowOxygenAmount(health.Normalized, lowHealthFraction));
            var hurtPulse = hurt * (0.75f + 0.25f * Mathf.Sin(Time.time * lowHealthPulseSpeed));
            vignette.intensity.value = Mathf.Max(low * lowOxygenVignette, flash * damageVignette, hurtPulse * lowHealthVignette);
            vignette.color.value = Color.Lerp(Color.black, damageColor, Mathf.Max(flash, hurt));

            if (low > 0f && !heartbeat.isPlaying) heartbeat.Play();
            if (low <= 0f && heartbeat.isPlaying) heartbeat.Stop();
            heartbeat.volume = low;
            heartbeat.pitch = 1f + low * 0.6f;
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
