using System;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Creatures
{
    [RequireComponent(typeof(PufferfishInflate))]
    public class PufferfishSpikes : MonoBehaviour
    {
        [SerializeField] private CreatureStats stats;
        [SerializeField] private Vector3 spikeCentreOffset;
        [SerializeField] private PlayerHealth target;

        readonly PuffTrigger trigger = new PuffTrigger();
        PufferfishInflate inflate;
        PufferfishSwim swimAnim;
        StingCooldown cooldown;
        PlayerTarget player;
        AudioSource audioSource;

        public event Action Puffed;

        public event Action<Vector3> Spiked;

        public Vector3 SpikeCentre => transform.TransformPoint(spikeCentreOffset);

        void Awake() => Init(stats);

        public void Init(CreatureStats creatureStats)
        {
            stats = creatureStats;
            inflate = GetComponent<PufferfishInflate>();
            swimAnim = GetComponent<PufferfishSwim>();
            audioSource = GetComponent<AudioSource>();
            if (!audioSource && Application.isPlaying)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.maxDistance = 18f;
                audioSource.playOnAwake = false;
            }
            cooldown = stats != null ? new StingCooldown(stats.PufferfishSpikeCooldownSeconds) : null;
        }

        void Start()
        {
            if (target == null)
            {
                target = FindFirstObjectByType<PlayerHealth>();
            }
            SetTarget(target);
        }

        void Update()
        {
            if (CutsceneState.IsActive) return;
            Tick(Time.time);
        }

        public void SetTarget(PlayerHealth health)
        {
            target = health;
            player = health != null ? new PlayerTarget(health) : null;
        }

        public void Tick(float now)
        {
            if (stats == null || inflate == null || cooldown == null)
            {
                return;
            }
            bool available = player != null && player.IsAvailable;
            var centre = SpikeCentre;
            bool near = available && player.Within(centre, stats.PufferfishPuffRadius);
            bool puff = trigger.ShouldPuff(near, now, stats.PufferfishStayPuffedSeconds);
            if (puff && !inflate.IsInflated)
            {
                Puffed?.Invoke();
                if (Application.isPlaying && audioSource)
                    audioSource.PlayOneShot(CreatureSounds.PufferPuff, GameAudioSettings.ScaleSfx(0.7f));
            }
            inflate.SetInflated(puff);

            if (!available || inflate.Inflation < stats.PufferfishSpikeMinInflation || !cooldown.IsReady(now))
            {
                return;
            }
            var closest = player.ClosestPoint(centre);
            if (StingCooldown.InReach(centre, stats.PufferfishSpikeRadius, closest) && cooldown.TryStrike(now))
            {
                player.Hurt(stats.PufferfishSpikeDamage);
                Spiked?.Invoke(closest);
                if (Application.isPlaying)
                {
                    if (audioSource) audioSource.PlayOneShot(CreatureSounds.PufferHit, GameAudioSettings.ScaleSfx(0.9f));
                    if (swimAnim) swimAnim.TriggerHitAnimation();
                    if (target)
                    {
                        var playerSwim = target.GetComponent<SwimController>();
                        var away = (closest - centre).sqrMagnitude > 0.001f ? (closest - centre).normalized : Vector3.up;
                        if (playerSwim) playerSwim.ApplyKnockback(away * 5.2f + Vector3.up * 0.8f);
                    }
                }
            }
        }

        void OnDrawGizmosSelected()
        {
            if (stats == null)
            {
                return;
            }
            Gizmos.color = new Color(0.96f, 0.79f, 0.27f, 0.8f);
            Gizmos.DrawWireSphere(SpikeCentre, stats.PufferfishSpikeRadius);
            Gizmos.color = new Color(0.96f, 0.79f, 0.27f, 0.25f);
            Gizmos.DrawWireSphere(SpikeCentre, stats.PufferfishPuffRadius);
        }
    }
}
