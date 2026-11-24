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

        public float JellyfishStingDamage => jellyfishStingDamage;
        public float JellyfishStingCooldownSeconds => jellyfishStingCooldownSeconds;
        public float JellyfishStingRadius => jellyfishStingRadius;
        public float JellyfishZapSeconds => jellyfishZapSeconds;
        public float JellyfishZapGlow => jellyfishZapGlow;
    }
}
