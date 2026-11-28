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
        public float maxStamina = 100f;
        public float landSprintDrain = 10f;
        public float swimSprintDrain = 8.5f;
        public float staminaRegen = 22f;
        public float staminaRegenDelay = 0.45f;
        [Range(0f, 1f)] public float exhaustedRecoverFraction = 0.2f;
        public float sprintMultiplier = 1.55f;
        public float swimBoostMultiplier = 1.55f;
        public float sprintOxygenDrainMultiplier = 1.6f;
    }
}
