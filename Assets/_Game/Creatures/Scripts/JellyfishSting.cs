using System;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class JellyfishSting : MonoBehaviour
    {
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private CreatureStats stats;
        [SerializeField] private Vector3 stingCentreOffset = new Vector3(0f, -0.2f, 0f);
        [SerializeField] private PlayerHealth target;

        StingCooldown cooldown;
        PlayerTarget player;
        Renderer[] glowRenderers;
        Color[] baseEmission;
        MaterialPropertyBlock block;
        float zap;

        public event Action<Vector3> Stung;

        public Vector3 StingCentre => transform.TransformPoint(stingCentreOffset);

        void Awake() => Init(stats);

        public void Init(CreatureStats creatureStats)
        {
            stats = creatureStats;
            block = new MaterialPropertyBlock();
            glowRenderers = GetComponentsInChildren<Renderer>();
            baseEmission = new Color[glowRenderers.Length];
            for (int i = 0; i < glowRenderers.Length; i++)
            {
                var material = glowRenderers[i].sharedMaterial;
                baseEmission[i] = material != null && material.HasProperty(EmissionColorId) ? material.GetColor(EmissionColorId) : Color.black;
            }
            cooldown = stats != null ? new StingCooldown(stats.JellyfishStingCooldownSeconds) : null;
            zap = 0f;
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
            Tick(Time.time, Time.deltaTime);
        }

        public void SetTarget(PlayerHealth health)
        {
            target = health;
            player = health != null ? new PlayerTarget(health) : null;
        }

        public void Tick(float now, float deltaTime)
        {
            if (stats == null || cooldown == null)
            {
                return;
            }
            if (player != null && player.IsAvailable && cooldown.IsReady(now))
            {
                var centre = StingCentre;
                var closest = player.ClosestPoint(centre);
                if (StingCooldown.InReach(centre, stats.JellyfishStingRadius, closest) && cooldown.TryStrike(now))
                {
                    player.Hurt(stats.JellyfishStingDamage);
                    zap = 1f;
                    Stung?.Invoke(closest);
                    if (Application.isPlaying)
                    {
                        AudioSource.PlayClipAtPoint(CreatureSounds.JellyZap, centre, GameAudioSettings.ScaleSfx(0.75f));
                        if (target)
                        {
                            var playerSwim = target.GetComponent<SwimController>();
                            var away = (closest - centre).sqrMagnitude > 0.001f ? (closest - centre).normalized : Vector3.up;
                            if (playerSwim) playerSwim.ApplyKnockback(away * 3.8f);
                        }
                    }
                }
            }
            UpdateZapGlow(deltaTime);
        }

        void UpdateZapGlow(float deltaTime)
        {
            if (zap <= 0f)
            {
                return;
            }
            zap = Mathf.MoveTowards(zap, 0f, deltaTime / Mathf.Max(0.01f, stats.JellyfishZapSeconds));
            float boost = 1f + (stats.JellyfishZapGlow - 1f) * zap;
            for (int i = 0; i < glowRenderers.Length; i++)
            {
                glowRenderers[i].GetPropertyBlock(block);
                block.SetColor(EmissionColorId, baseEmission[i] * boost);
                glowRenderers[i].SetPropertyBlock(block);
            }
        }

        void OnDrawGizmosSelected()
        {
            if (stats == null)
            {
                return;
            }
            Gizmos.color = new Color(0.9f, 0.55f, 1f, 0.8f);
            Gizmos.DrawWireSphere(StingCentre, stats.JellyfishStingRadius);
        }
    }
}
