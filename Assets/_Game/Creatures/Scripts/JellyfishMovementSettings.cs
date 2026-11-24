using UnityEngine;

namespace ReefRescue.Creatures
{
    [CreateAssetMenu(fileName = "SO_JellyfishMovement", menuName = "Reef Rescue/Creatures/Jellyfish Movement Settings")]
    public class JellyfishMovementSettings : ScriptableObject
    {
        [SerializeField] private float driftSpeed = 0.08f;
        [SerializeField] private float currentFrequency = 0.05f;
        [SerializeField] private float pulseLift = 0.22f;
        [SerializeField] private float sinkSpeed = 0.035f;
        [SerializeField] private float boundaryWeight = 0.15f;
        [SerializeField] private float velocitySmoothing = 2f;
        [SerializeField] private float maxTiltDegrees = 10f;
        [SerializeField] private float tiltSmoothing = 1.5f;
        [SerializeField] private float pulsePeriodSeconds = 2f;

        public float DriftSpeed => driftSpeed;
        public float CurrentFrequency => currentFrequency;
        public float PulseLift => pulseLift;
        public float SinkSpeed => sinkSpeed;
        public float BoundaryWeight => boundaryWeight;
        public float VelocitySmoothing => velocitySmoothing;
        public float MaxTiltDegrees => maxTiltDegrees;
        public float TiltSmoothing => tiltSmoothing;
        public float PulsePeriodSeconds => pulsePeriodSeconds;
    }
}
