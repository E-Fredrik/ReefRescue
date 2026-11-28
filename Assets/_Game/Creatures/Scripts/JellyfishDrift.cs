using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class JellyfishDrift : MonoBehaviour
    {
        [SerializeField] private JellyfishMovementSettings settings;
        [SerializeField] private CreatureZone zone;

        Animator animator;
        Vector3 velocity;
        float currentSeed;
        float phaseOffset;
        float clock;

        public CreatureZone Zone => zone;

        public Vector3 Velocity => velocity;

        void Awake()
        {
            animator = GetComponent<Animator>();
            if (zone == null)
            {
                zone = GetComponentInParent<CreatureZone>();
            }
            var start = transform.position;
            currentSeed = Mathf.Repeat(start.x * 12.9898f + start.z * 78.233f, 100f);
            phaseOffset = Mathf.Repeat(currentSeed * 0.618f, 1f);
        }

        void Start()
        {
            if (zone == null)
            {
                enabled = false;
                return;
            }
            if (animator != null && animator.runtimeAnimatorController != null && Application.isPlaying)
            {
                animator.Update(0f);
                animator.Play(animator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, phaseOffset);
            }
        }

        void Update()
        {
            if (CutsceneState.IsActive) return;
            Step(Time.deltaTime);
        }

        public void Step(float deltaTime)
        {
            if (zone == null || settings == null || deltaTime <= 0f)
            {
                return;
            }

            clock += deltaTime;
            var bounds = zone.Bounds;
            var current = SchoolSteering.Wander(currentSeed, clock, settings.CurrentFrequency);
            current.y = 0f;
            float lift = JellyfishPulse.Lift(PulsePhase()) * settings.PulseLift - settings.SinkSpeed;
            var target = current * settings.DriftSpeed + Vector3.up * lift + bounds.SteerInside(transform.position) * settings.BoundaryWeight;
            velocity = Vector3.Lerp(velocity, target, 1f - Mathf.Exp(-settings.VelocitySmoothing * deltaTime));
            transform.position = bounds.ClampInside(transform.position + velocity * deltaTime);

            var drift = new Vector3(velocity.x, 0f, velocity.z);
            var tilt = Quaternion.identity;
            if (drift.sqrMagnitude > 1e-8f && settings.DriftSpeed > 0f)
            {
                float angle = Mathf.Clamp01(drift.magnitude / settings.DriftSpeed) * settings.MaxTiltDegrees;
                tilt = Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, drift.normalized));
            }
            transform.rotation = Quaternion.Slerp(transform.rotation, tilt, 1f - Mathf.Exp(-settings.TiltSmoothing * deltaTime));
        }

        float PulsePhase()
        {
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null && Application.isPlaying)
            {
                return Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
            }
            float period = Mathf.Max(0.1f, settings.PulsePeriodSeconds);
            return Mathf.Repeat(clock / period + phaseOffset, 1f);
        }
    }
}
