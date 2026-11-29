using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Player
{
    [RequireComponent(typeof(SwimController))]
    public class OxygenTank : MonoBehaviour
    {
        [SerializeField] PlayerStats stats;

        public float Capacity { get; private set; }
        public float Current { get; private set; }
        public float Normalized => Capacity > 0f ? Current / Capacity : 0f;
        public bool IsEmpty => Current <= 0f;
        public float LowAmount => PlayerFeedback.LowOxygenAmount(Normalized, stats.lowOxygenFraction);

        SwimController swim;

        void Awake()
        {
            swim = GetComponent<SwimController>();
            Init(stats);
        }

        void OnEnable() => GameEvents.PlayerRescued += Refill;

        void OnDisable() => GameEvents.PlayerRescued -= Refill;

        void Update()
        {
            if (!swim || !ShouldTick(CutsceneState.IsActive, swim.IsLocked, swim.IsUnderwater)) return;
            if (Tick(Time.deltaTime, swim.IsUnderwater, swim.IsSprinting))
                GameEvents.RaisePlayerBlackedOut(transform.position, BlackoutCause.Oxygen);
        }

        public void Init(PlayerStats playerStats)
        {
            stats = playerStats;
            Capacity = stats.oxygenCapacity;
            Current = Capacity;
        }

        public static bool ShouldTick(bool cutsceneActive, bool playerLocked, bool underwater) =>
            !cutsceneActive && !(playerLocked && underwater);

        public bool Tick(float deltaTime, bool underwater, bool sprinting = false)
        {
            if (IsEmpty && underwater) return false;
            var before = Current;
            var drain = stats.oxygenDrainPerSecond * (sprinting ? stats.sprintOxygenDrainMultiplier : 1f);
            var rate = underwater ? -drain : stats.oxygenRefillPerSecond;
            Current = Mathf.Clamp(Current + rate * deltaTime, 0f, Capacity);
            return before > 0f && Current <= 0f;
        }

        public void SetCapacity(float capacity)
        {
            var added = Mathf.Max(0f, capacity - Capacity);
            Capacity = Mathf.Max(1f, capacity);
            Current = Mathf.Clamp(Current + added, 0f, Capacity);
        }

        public void Refill() => Current = Capacity;

        public bool Spend(float amount)
        {
            if (amount <= 0f || IsEmpty) return false;
            Current = Mathf.Max(0f, Current - amount);
            if (!IsEmpty) return false;
            GameEvents.RaisePlayerBlackedOut(transform.position, BlackoutCause.Oxygen);
            return true;
        }
    }
}
