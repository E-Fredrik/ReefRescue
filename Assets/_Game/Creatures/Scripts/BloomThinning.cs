using UnityEngine;

namespace ReefRescue.Creatures
{
    public static class BloomThinning
    {
        public static float LeaveThreshold(float leaveOrder, float thinStartHealth, float thinEndHealth)
        {
            return Mathf.Lerp(thinStartHealth, thinEndHealth, Mathf.Clamp01(leaveOrder));
        }

        public static bool StaysAt(float zoneHealth, float leaveThreshold)
        {
            return zoneHealth < leaveThreshold;
        }

        public static float RemainingFraction(float zoneHealth, float thinStartHealth, float thinEndHealth)
        {
            if (thinEndHealth <= thinStartHealth)
            {
                return zoneHealth < thinStartHealth ? 1f : 0f;
            }
            return 1f - Mathf.Clamp01((zoneHealth - thinStartHealth) / (thinEndHealth - thinStartHealth));
        }

        public static float LeaveOrderFrom(Vector3 position)
        {
            float hash = Mathf.Sin(position.x * 12.9898f + position.y * 4.1414f + position.z * 78.233f) * 43758.5453f;
            return hash - Mathf.Floor(hash);
        }
    }
}
