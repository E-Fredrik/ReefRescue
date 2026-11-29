using UnityEngine;

namespace ReefRescue.Creatures
{
    [CreateAssetMenu(fileName = "SO_CreatureStats", menuName = "Reef Rescue/Creatures/Creature Stats")]
    public class CreatureStats : ScriptableObject
    {
        [SerializeField] private float jellyfishStingDamage = 10f;
        [SerializeField] private float jellyfishStingCooldownSeconds = 1.5f;
        [SerializeField] private float jellyfishStingRadius = 0.35f;
        [SerializeField] private float jellyfishZapSeconds = 0.4f;
        [SerializeField] private float jellyfishZapGlow = 4f;
        [SerializeField] private float pufferfishInflateSeconds = 0.3f;
        [SerializeField] private float pufferfishDeflateSeconds = 2.5f;
        [SerializeField] private float pufferfishSwimSpeedWhenInflated = 0.35f;
        [SerializeField] private float pufferfishPuffRadius = 1.6f;
        [SerializeField] private float pufferfishStayPuffedSeconds = 1.5f;
        [SerializeField] private float pufferfishSpikeDamage = 15f;
        [SerializeField] private float pufferfishSpikeRadius = 0.3f;
        [SerializeField] private float pufferfishSpikeCooldownSeconds = 1.5f;
        [SerializeField, Range(0f, 1f)] private float pufferfishSpikeMinInflation = 0.7f;
        [SerializeField] private float pufferfishPatrolRadius = 7.5f;
        [SerializeField] private float pufferfishPatrolSpeed = 1.05f;
        [SerializeField] private float pufferfishWaryRadius = 3f;
        [SerializeField] private float pufferfishBackAwaySpeed = 0.8f;
        [SerializeField] private float pufferfishFleeSpeed = 1.7f;
        [SerializeField] private float pufferfishFleeSeconds = 1.35f;
        [SerializeField] private float pufferfishSteerSmoothing = 3.5f;
        [SerializeField] private float pufferfishTurnSmoothing = 4.2f;
        [SerializeField] private float armorMaxDurability = 60f;
        [SerializeField, Range(0f, 1f)] private float jellyfishThinStartHealth = 0.15f;
        [SerializeField] private float jellyfishThinEndHealth = 1.15f;
        [SerializeField] private float jellyfishFadeSeconds = 1.5f;

        public float JellyfishStingDamage => jellyfishStingDamage;
        public float JellyfishStingCooldownSeconds => jellyfishStingCooldownSeconds;
        public float JellyfishStingRadius => jellyfishStingRadius;
        public float JellyfishZapSeconds => jellyfishZapSeconds;
        public float JellyfishZapGlow => jellyfishZapGlow;
        public float PufferfishInflateSeconds => pufferfishInflateSeconds;
        public float PufferfishDeflateSeconds => pufferfishDeflateSeconds;
        public float PufferfishSwimSpeedWhenInflated => pufferfishSwimSpeedWhenInflated;
        public float PufferfishPuffRadius => pufferfishPuffRadius;
        public float PufferfishStayPuffedSeconds => pufferfishStayPuffedSeconds;
        public float PufferfishSpikeDamage => pufferfishSpikeDamage;
        public float PufferfishSpikeRadius => pufferfishSpikeRadius;
        public float PufferfishSpikeCooldownSeconds => pufferfishSpikeCooldownSeconds;
        public float PufferfishSpikeMinInflation => pufferfishSpikeMinInflation;
        public float PufferfishPatrolRadius => pufferfishPatrolRadius;
        public float PufferfishPatrolSpeed => pufferfishPatrolSpeed;
        public float PufferfishWaryRadius => pufferfishWaryRadius;
        public float PufferfishBackAwaySpeed => pufferfishBackAwaySpeed;
        public float PufferfishFleeSpeed => pufferfishFleeSpeed;
        public float PufferfishFleeSeconds => pufferfishFleeSeconds;
        public float PufferfishSteerSmoothing => pufferfishSteerSmoothing;
        public float PufferfishTurnSmoothing => pufferfishTurnSmoothing;
        public float ArmorMaxDurability => armorMaxDurability;
        public float JellyfishThinStartHealth => jellyfishThinStartHealth;
        public float JellyfishThinEndHealth => jellyfishThinEndHealth;
        public float JellyfishFadeSeconds => jellyfishFadeSeconds;
    }
}
