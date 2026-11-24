using UnityEngine;

namespace ReefRescue.Creatures
{
    public class StingCooldown
    {
        readonly float cooldownSeconds;
        float readyAt = float.NegativeInfinity;

        public StingCooldown(float cooldownSeconds)
        {
            this.cooldownSeconds = Mathf.Max(0f, cooldownSeconds);
        }

        public bool IsReady(float now) => now >= readyAt;

        public float RemainingAt(float now) => Mathf.Max(0f, readyAt - now);

        public bool TryStrike(float now)
        {
            if (!IsReady(now))
            {
                return false;
            }
            readyAt = now + cooldownSeconds;
            return true;
        }

        public static bool InReach(Vector3 stingCentre, float stingRadius, Vector3 closestPointOnPlayer)
        {
            return (closestPointOnPlayer - stingCentre).sqrMagnitude <= stingRadius * stingRadius;
        }

        public static Vector3 ClosestPointOnCapsule(Vector3 point, Vector3 bottomSphereCentre, Vector3 topSphereCentre, float radius)
        {
            var axis = topSphereCentre - bottomSphereCentre;
            float lengthSquared = axis.sqrMagnitude;
            float t = lengthSquared > 1e-10f ? Mathf.Clamp01(Vector3.Dot(point - bottomSphereCentre, axis) / lengthSquared) : 0f;
            var onAxis = bottomSphereCentre + axis * t;
            var outward = point - onAxis;
            float distance = outward.magnitude;
            if (distance <= radius)
            {
                return point;
            }
            return onAxis + outward / distance * radius;
        }

        public static Vector3 ClosestPointOn(CharacterController body, Vector3 point)
        {
            var transform = body.transform;
            var scale = transform.lossyScale;
            float radius = body.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float halfHeight = Mathf.Max(body.height * Mathf.Abs(scale.y) * 0.5f, radius);
            var centre = transform.TransformPoint(body.center);
            var up = transform.up * (halfHeight - radius);
            return ClosestPointOnCapsule(point, centre - up, centre + up, radius);
        }
    }
}
