using UnityEngine;

namespace ReefRescue.Creatures
{
    [CreateAssetMenu(fileName = "SO_FishMovement", menuName = "Reef Rescue/Creatures/Fish Movement Settings")]
    public class FishMovementSettings : ScriptableObject
    {
        [SerializeField] private float minSpeed = 0.4f;
        [SerializeField] private float maxSpeed = 1.1f;
        [SerializeField] private float maxAcceleration = 1.5f;
        [SerializeField] private float neighbourRadius = 2f;
        [SerializeField] private float separationRadius = 0.45f;
        [SerializeField] private float separationWeight = 1.6f;
        [SerializeField] private float alignmentWeight = 0.8f;
        [SerializeField] private float cohesionWeight = 0.5f;
        [SerializeField] private float wanderWeight = 0.7f;
        [SerializeField] private float wanderFrequency = 0.2f;
        [SerializeField] private float boundaryWeight = 3f;
        [SerializeField] private float maxPitchDegrees = 25f;
        [SerializeField] private float turnSmoothing = 4f;
        [SerializeField] private float animationSpeedAtMinSpeed = 0.8f;
        [SerializeField] private float animationSpeedAtMaxSpeed = 1.6f;

        public float MinSpeed => minSpeed;
        public float MaxSpeed => maxSpeed;
        public float MaxAcceleration => maxAcceleration;
        public float WanderWeight => wanderWeight;
        public float WanderFrequency => wanderFrequency;
        public float BoundaryWeight => boundaryWeight;
        public float MaxPitchDegrees => maxPitchDegrees;
        public float TurnSmoothing => turnSmoothing;
        public float AnimationSpeedAtMinSpeed => animationSpeedAtMinSpeed;
        public float AnimationSpeedAtMaxSpeed => animationSpeedAtMaxSpeed;

        public FlockWeights Weights => new FlockWeights(neighbourRadius, separationRadius, separationWeight, alignmentWeight, cohesionWeight);
    }
}
