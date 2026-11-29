using System;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] PlayerStats stats;

        public event Action<float> Damaged;

        public float Max { get; private set; }
        public float Current { get; private set; }
        public float Normalized => Max > 0f ? Current / Max : 0f;
        public bool IsDown => Current <= 0f;
        public float LowFraction => stats ? stats.lowHealthFraction : 0f;
        public bool IsLow => !IsDown && Normalized <= LowFraction;

        void Awake() => Init(stats);

        void OnEnable() => GameEvents.PlayerRescued += RestoreFull;

        void OnDisable() => GameEvents.PlayerRescued -= RestoreFull;

        public void Init(PlayerStats playerStats)
        {
            stats = playerStats;
            Max = stats.maxHealth;
            Current = Max;
        }

        public void TakeDamage(float amount)
        {
            if (CutsceneState.IsActive || amount <= 0f || IsDown) return;
            Current = Mathf.Max(0f, Current - amount);
            Damaged?.Invoke(amount);
            if (IsDown) GameEvents.RaisePlayerBlackedOut(transform.position, BlackoutCause.Health);
        }

        public void Heal(float amount)
        {
            if (amount <= 0f || IsDown) return;
            Current = Mathf.Min(Max, Current + amount);
        }

        public void RestoreFull() => Current = Max;

        public void RestoreSaved(float saved) => Current = saved > 0f ? Mathf.Min(Max, saved) : Max;
    }
}
