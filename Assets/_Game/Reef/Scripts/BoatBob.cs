using UnityEngine;

namespace ReefRescue.Reef
{
    public class BoatBob : MonoBehaviour
    {
        [SerializeField] float heaveAmplitude = 0.14f;
        [SerializeField] float heaveSpeed = 1.15f;
        [SerializeField] float rollAmplitudeDeg = 2.6f;
        [SerializeField] float pitchAmplitudeDeg = 1.8f;
        [SerializeField] float phaseOffset;
        [SerializeField] Vector3 patrolAmplitude = Vector3.zero;
        [SerializeField] float patrolSpeed = 0.08f;

        Vector3 basePosition;
        Quaternion baseRotation;
        bool captured;

        void Awake() => CaptureBase();

        void Start() => CaptureBase();

        void CaptureBase()
        {
            if (captured) return;
            captured = true;
            basePosition = transform.position;
            baseRotation = transform.rotation;
            if (Mathf.Approximately(phaseOffset, 0f))
                phaseOffset = (basePosition.x * 0.17f + basePosition.z * 0.13f);
        }

        void Update()
        {
            if (!captured) CaptureBase();
            var t = Time.time + phaseOffset;
            var heave = Mathf.Sin(t * heaveSpeed) * heaveAmplitude;
            var sway = patrolAmplitude.sqrMagnitude > 0.001f
                ? new Vector3(
                    Mathf.Sin(Time.time * patrolSpeed + phaseOffset) * patrolAmplitude.x,
                    0f,
                    Mathf.Cos(Time.time * patrolSpeed * 0.8f + phaseOffset) * patrolAmplitude.z)
                : Vector3.zero;

            transform.position = basePosition + sway + new Vector3(0f, heave, 0f);
            var roll = Mathf.Sin(t * heaveSpeed * 0.85f + 0.7f) * rollAmplitudeDeg;
            var pitch = Mathf.Cos(t * heaveSpeed * 1.1f) * pitchAmplitudeDeg;
            transform.rotation = baseRotation * Quaternion.Euler(pitch, 0f, roll);
        }
    }
}
