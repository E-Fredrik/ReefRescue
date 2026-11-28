using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class PufferfishSwim : MonoBehaviour
    {
        [SerializeField] float patrolRadius = 7.5f;
        [SerializeField] float patrolSpeed = 1.05f;
        [SerializeField] float aggroRadius = 5.5f;
        [SerializeField] float aggroSpeed = 1.7f;
        [SerializeField] float turnSmoothing = 4.2f;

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
            if (initialized) return;
            initialized = true;
            spawnHome = transform.position;
            baseScale = transform.localScale;
            headingRotation = transform.rotation;
            seed = Mathf.Abs(spawnHome.x * 13.7f + spawnHome.z * 7.3f + (name.GetHashCode() & 0xFF) * 0.11f);
            velocity = (Quaternion.Euler(0f, (seed * 57f) % 360f, 0f) * Vector3.forward) * patrolSpeed;
        }

        public void TriggerHitAnimation()
        {
            hitAnimTimer = 0.45f;
            retreatTimer = 1.35f;
        }

        void Update()
        {
            if (CutsceneState.IsActive) return;
            var dt = Time.deltaTime;
            if (dt <= 0f) return;
            InitState();

            if (retreatTimer > 0f) retreatTimer = Mathf.Max(0f, retreatTimer - dt);

            Vector3? playerPos = null;
            if (playerTarget && !playerTarget.IsDown && playerTarget.transform.position.y < 0.25f)
                playerPos = playerTarget.transform.position + Vector3.up * 0.9f;

            var steer = ComputeSteering(transform.position, spawnHome, velocity, playerPos, aggroRadius, patrolRadius, seed, Time.time, retreatTimer > 0f, patrolSpeed, aggroSpeed);
            velocity = Vector3.Lerp(velocity, steer.targetVelocity, 1f - Mathf.Exp(-3.5f * dt));
            var nextPos = transform.position + velocity * dt;
            if (zone) nextPos = zone.Bounds.ClampInside(nextPos);
            else nextPos.y = Mathf.Clamp(nextPos.y, spawnHome.y - 1.8f, Mathf.Min(-1.0f, spawnHome.y + 1.8f));

            transform.position = nextPos;
            var flatVel = velocity.sqrMagnitude > 0.01f ? velocity.normalized : transform.forward;
            var lookRot = Quaternion.LookRotation(flatVel, Vector3.up);
            headingRotation = Quaternion.Slerp(headingRotation, lookRot, 1f - Mathf.Exp(-turnSmoothing * dt));

            if (hitAnimTimer > 0f)
            {
                hitAnimTimer = Mathf.Max(0f, hitAnimTimer - dt);
                var p = 1f - hitAnimTimer / 0.45f;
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

        public static (Vector3 targetVelocity, bool aggro) ComputeSteering(
            Vector3 position,
            Vector3 home,
            Vector3 currentVelocity,
            Vector3? playerPos,
            float aggroRadius,
            float patrolRadius,
            float seed,
            float time,
            bool retreating = false,
            float patrolSpeed = 1.05f,
            float aggroSpeed = 1.7f)
        {
            if (retreating && playerPos.HasValue)
            {
                var toPlayer = playerPos.Value - position;
                var dist = toPlayer.magnitude;
                if (dist <= aggroRadius && dist > 0.05f)
                    return (-(toPlayer / dist) * Mathf.Max(1.1f, patrolSpeed * 1.15f), false);
            }

            // Free non-aggro roaming across reef within patrolRadius so pufferfish can cross paths with players naturally
            var orbitAngle = time * 0.42f + seed;
            var driftAngle = time * 0.19f + seed * 1.7f;
            var orbitTarget = home + new Vector3(
                (Mathf.Cos(orbitAngle) * 0.65f + Mathf.Sin(driftAngle) * 0.35f) * patrolRadius,
                Mathf.Sin(time * 0.65f + seed) * 0.85f,
                (Mathf.Sin(orbitAngle * 0.7f + 0.6f) * 0.65f + Mathf.Cos(driftAngle) * 0.35f) * patrolRadius);

            var toOrbit = orbitTarget - position;
            var desiredDir = toOrbit.sqrMagnitude > 0.1f ? toOrbit.normalized : (currentVelocity.sqrMagnitude > 0.01f ? currentVelocity.normalized : Vector3.forward);
            return (desiredDir * patrolSpeed, false);
        }
    }
}
