using UnityEngine;

namespace ReefRescue.Core
{
    public static class CinematicMotion
    {
        public const float WaterLine = 0f;

        public static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        public static Quaternion Handheld(float time, float strength)
        {
            var pitch = (Mathf.PerlinNoise(time * 0.23f, 3.1f) - 0.5f) * 0.9f;
            var yaw = (Mathf.PerlinNoise(7.7f, time * 0.19f) - 0.5f) * 1.2f;
            var roll = (Mathf.PerlinNoise(time * 0.13f, 11.3f) - 0.5f) * 0.5f;
            return Quaternion.Euler(pitch * strength, yaw * strength, roll * strength);
        }

        public static Quaternion Frame(Vector3 position, Vector3 look, float time, float handheld)
        {
            var direction = look - position;
            var aim = direction.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(direction.normalized, Vector3.up) : Quaternion.identity;
            return aim * Handheld(time, handheld);
        }

        public static bool NeedsDissolve(Vector3 from, Vector3 to, float maxGlide) =>
            (to - from).sqrMagnitude > maxGlide * maxGlide || from.y < WaterLine != to.y < WaterLine;

        public static Vector3 SpeakerFraming(Vector3 head, Vector3 listener, float sideSign, float angleDegrees, float distance, out Vector3 look)
        {
            var axis = listener - head;
            axis.y = 0f;
            if (axis.sqrMagnitude < 1e-4f) axis = Vector3.forward;
            axis.Normalize();
            var side = Vector3.Cross(Vector3.up, axis) * Mathf.Sign(sideSign == 0f ? 1f : sideSign);
            var angle = angleDegrees * Mathf.Deg2Rad;
            var direction = (axis * Mathf.Cos(angle) + side * Mathf.Sin(angle)).normalized;
            look = head + side * distance * 0.34f + Vector3.down * 0.3f;
            return head + direction * distance + Vector3.down * 0.1f;
        }
    }
}
