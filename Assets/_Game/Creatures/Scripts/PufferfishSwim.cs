using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class PufferfishSwim : MonoBehaviour
    {
        const float HitAnimSeconds = 0.45f;
        const float PlayerChestHeight = 0.9f;
        const float PlayerUnderwaterBelowY = 0.25f;
        const float NoZoneDepthRange = 1.8f;
        const float NoZoneCeilingY = -1f;

        [SerializeField] private CreatureStats stats;

        Vector3 spawnHome;
        Vector3 velocity;
        Vector3 baseScale = Vector3.one;
        Quaternion headingRotation = Quaternion.identity;
        CreatureZone zone;
        PlayerHealth playerTarget;
        float seed;
        float hitAnimTimer;
        float retreatTimer;
        bool initialized;

        void Awake() => InitState();

        void Start()
        {
            InitState();
            if (!zone) zone = GetComponentInParent<CreatureZone>();
            if (!playerTarget) playerTarget = FindAnyObjectByType<PlayerHealth>();
        }

        void InitState()
        {
            if (initialized || !stats) return;
            initialized = true;
            spawnHome = transform.position;
            baseScale = transform.localScale;
            headingRotation = transform.rotation;
            seed = Mathf.Abs(spawnHome.x * 13.7f + spawnHome.z * 7.3f + (name.GetHashCode() & 0xFF) * 0.11f);
            velocity = (Quaternion.Euler(0f, (seed * 57f) % 360f, 0f) * Vector3.forward) * stats.PufferfishPatrolSpeed;
        }

        public void TriggerHitAnimation()
        {
            hitAnimTimer = HitAnimSeconds;
            retreatTimer = stats ? stats.PufferfishFleeSeconds : 0f;
        }

        void Update()
        {
            if (CutsceneState.IsActive || !stats) return;
            var dt = Time.deltaTime;
            if (dt <= 0f) return;
            InitState();

            if (retreatTimer > 0f) retreatTimer = Mathf.Max(0f, retreatTimer - dt);

            Vector3? playerPos = null;
            if (playerTarget && !playerTarget.IsDown && playerTarget.transform.position.y < PlayerUnderwaterBelowY)
                playerPos = playerTarget.transform.position + Vector3.up * PlayerChestHeight;

            var targetVelocity = ComputeSteering(transform.position, spawnHome, velocity, playerPos, seed, Time.time, retreatTimer > 0f,
                stats.PufferfishPatrolRadius, stats.PufferfishPatrolSpeed, stats.PufferfishWaryRadius, stats.PufferfishBackAwaySpeed, stats.PufferfishFleeSpeed);
            velocity = Vector3.Lerp(velocity, targetVelocity, 1f - Mathf.Exp(-stats.PufferfishSteerSmoothing * dt));
            var nextPos = transform.position + velocity * dt;
            if (zone) nextPos = zone.Bounds.ClampInside(nextPos);
            else nextPos.y = Mathf.Clamp(nextPos.y, spawnHome.y - NoZoneDepthRange, Mathf.Min(NoZoneCeilingY, spawnHome.y + NoZoneDepthRange));

            transform.position = nextPos;
            var flatVel = velocity.sqrMagnitude > 0.01f ? velocity.normalized : transform.forward;
            var lookRot = Quaternion.LookRotation(flatVel, Vector3.up);
            headingRotation = Quaternion.Slerp(headingRotation, lookRot, 1f - Mathf.Exp(-stats.PufferfishTurnSmoothing * dt));

            if (hitAnimTimer > 0f)
            {
                hitAnimTimer = Mathf.Max(0f, hitAnimTimer - dt);
                var p = 1f - hitAnimTimer / HitAnimSeconds;
                var lungePop = 1f + 0.34f * Mathf.Sin(p * Mathf.PI) * (1f - 0.3f * p);
                transform.localScale = baseScale * lungePop;
                transform.rotation = headingRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(p * Mathf.PI * 3f) * 22f * (1f - p));
            }
            else
            {
                transform.rotation = headingRotation;
                transform.localScale = Vector3.Lerp(transform.localScale, baseScale, 1f - Mathf.Exp(-10f * dt));
            }
        }

        public static Vector3 ComputeSteering(
            Vector3 position,
            Vector3 home,
            Vector3 currentVelocity,
            Vector3? playerPos,
            float seed,
            float time,
            bool fleeing,
            float patrolRadius,
            float patrolSpeed,
            float waryRadius,
            float backAwaySpeed,
            float fleeSpeed)
        {
            if (playerPos.HasValue)
            {
                var fromPlayer = position - playerPos.Value;
                var dist = fromPlayer.magnitude;
                if (dist <= waryRadius)
                {
                    var away = dist > 0.05f ? fromPlayer / dist : (currentVelocity.sqrMagnitude > 0.01f ? currentVelocity.normalized : Vector3.forward);
                    return away * (fleeing ? fleeSpeed : backAwaySpeed);
                }
            }

            var orbitAngle = time * 0.42f + seed;
            var driftAngle = time * 0.19f + seed * 1.7f;
            var orbitTarget = home + new Vector3(
                (Mathf.Cos(orbitAngle) * 0.65f + Mathf.Sin(driftAngle) * 0.35f) * patrolRadius,
                Mathf.Sin(time * 0.65f + seed) * 0.85f,
                (Mathf.Sin(orbitAngle * 0.7f + 0.6f) * 0.65f + Mathf.Cos(driftAngle) * 0.35f) * patrolRadius);

            var toOrbit = orbitTarget - position;
            var desiredDir = toOrbit.sqrMagnitude > 0.1f ? toOrbit.normalized : (currentVelocity.sqrMagnitude > 0.01f ? currentVelocity.normalized : Vector3.forward);
            return desiredDir * patrolSpeed;
        }
    }
}
