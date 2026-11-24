using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public static class SchoolSteering
    {
        public static Vector3 Flock(int self, IReadOnlyList<Vector3> positions, IReadOnlyList<Vector3> velocities, FlockWeights weights)
        {
            var position = positions[self];
            var separation = Vector3.zero;
            var velocitySum = Vector3.zero;
            var positionSum = Vector3.zero;
            int neighbours = 0;
            float neighbourRadiusSquared = weights.NeighbourRadius * weights.NeighbourRadius;
            float separationRadiusSquared = weights.SeparationRadius * weights.SeparationRadius;

            for (int i = 0; i < positions.Count; i++)
            {
                if (i == self)
                {
                    continue;
                }
                var away = position - positions[i];
                float distanceSquared = away.sqrMagnitude;
                if (distanceSquared > neighbourRadiusSquared)
                {
                    continue;
                }
                neighbours++;
                velocitySum += velocities[i];
                positionSum += positions[i];
                if (distanceSquared < separationRadiusSquared && distanceSquared > 1e-8f)
                {
                    separation += away / distanceSquared * weights.SeparationRadius;
                }
            }

            if (neighbours == 0)
            {
                return Vector3.zero;
            }

            var alignment = velocitySum / neighbours - velocities[self];
            var cohesion = positionSum / neighbours - position;
            return separation * weights.Separation + alignment * weights.Alignment + cohesion * weights.Cohesion;
        }

        public static Vector3 Wander(float seed, float time, float frequency)
        {
            float t = time * frequency;
            float x = Mathf.PerlinNoise(seed, t) * 2f - 1f;
            float y = (Mathf.PerlinNoise(seed + 31.7f, t) * 2f - 1f) * 0.35f;
            float z = Mathf.PerlinNoise(seed + 63.1f, t) * 2f - 1f;
            return new Vector3(x, y, z);
        }

        public static Vector3 ClampSpeed(Vector3 velocity, float minSpeed, float maxSpeed, Vector3 fallbackDirection)
        {
            float speed = velocity.magnitude;
            if (speed < 1e-5f)
            {
                var direction = fallbackDirection.sqrMagnitude > 1e-10f ? fallbackDirection.normalized : Vector3.forward;
                return direction * minSpeed;
            }
            return velocity / speed * Mathf.Clamp(speed, minSpeed, maxSpeed);
        }

        public static Vector3 LimitPitch(Vector3 velocity, float maxPitchDegrees)
        {
            float speed = velocity.magnitude;
            if (speed < 1e-5f)
            {
                return velocity;
            }
            var flat = new Vector3(velocity.x, 0f, velocity.z);
            float flatLength = flat.magnitude;
            var heading = flatLength > 1e-5f ? flat / flatLength : Vector3.forward;
            float pitch = Mathf.Atan2(velocity.y, flatLength) * Mathf.Rad2Deg;
            float limited = Mathf.Clamp(pitch, -maxPitchDegrees, maxPitchDegrees) * Mathf.Deg2Rad;
            return (heading * Mathf.Cos(limited) + Vector3.up * Mathf.Sin(limited)) * speed;
        }
    }
}
