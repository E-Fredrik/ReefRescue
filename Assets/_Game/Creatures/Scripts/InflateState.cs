using UnityEngine;

namespace ReefRescue.Creatures
{
    public class InflateState
    {
        public float Value { get; private set; }

        public float Target { get; private set; }

        public float Eased => Mathf.SmoothStep(0f, 1f, Value);

        public bool IsFullyInflated => Value >= 1f;

        public bool IsDeflated => Value <= 0f;

        public void SetTarget(float target)
        {
            Target = Mathf.Clamp01(target);
        }

        public void Snap(float value)
        {
            Value = Mathf.Clamp01(value);
            Target = Value;
        }

        public void Step(float deltaTime, float inflateSeconds, float deflateSeconds)
        {
            if (deltaTime <= 0f || Mathf.Approximately(Value, Target))
            {
                Value = Mathf.Approximately(Value, Target) ? Target : Value;
                return;
            }
            float seconds = Target > Value ? inflateSeconds : deflateSeconds;
            float rate = seconds > 0f ? 1f / seconds : float.PositiveInfinity;
            Value = Mathf.MoveTowards(Value, Target, rate * deltaTime);
        }
    }
}
