using UnityEngine;

namespace ReefRescue.Player
{
    [CreateAssetMenu(fileName = "SO_PlayerStats", menuName = "Reef Rescue/Player Stats")]
    public class PlayerStats : ScriptableObject
    {
        public float oxygenCapacity = 60f;
        public float oxygenDrainPerSecond = 1f;
        public float oxygenRefillPerSecond = 15f;
        [Range(0f, 1f)] public float lowOxygenFraction = 0.25f;
        public float maxHealth = 100f;
        [Range(0f, 1f)] public float lowHealthFraction = 0.3f;
        public float damageFlashSeconds = 0.35f;
    }
}
