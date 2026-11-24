using UnityEngine;

namespace ReefRescue.Creatures
{
    public static class JellyfishPulse
    {
        public const float ContractionEnd = 0.25f;

        public static float AverageLift => 2f / Mathf.PI * ContractionEnd;

        public static float Lift(float phase)
        {
            float wrapped = Mathf.Repeat(phase, 1f);
            return wrapped < ContractionEnd ? Mathf.Sin(Mathf.PI * wrapped / ContractionEnd) : 0f;
        }
    }
}
