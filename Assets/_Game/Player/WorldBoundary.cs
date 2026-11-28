using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Player
{
    public class WorldBoundary : MonoBehaviour
    {
        [SerializeField] Vector3 boundsCenter = new Vector3(0f, -8f, 114f);
        [SerializeField] Vector3 boundsSize = new Vector3(92f, 80f, 308f);
        [SerializeField] float softMargin = 4.5f;
        [SerializeField] float pushStrength = 6.5f;

        CharacterController body;
        SwimController swim;
        bool warningActive;
        bool lastInWater;

        public Bounds PlayableBounds => new Bounds(boundsCenter, boundsSize);

        public static string BoundaryPrompt(bool inWater) =>
            inWater ? "Strong ocean currents ahead — stay inside the buoys" : "The ocean needs you, please head back";

        void Awake()
        {
            body = GetComponent<CharacterController>();
            swim = GetComponent<SwimController>();
        }

        void LateUpdate()
        {
            if (!body || !body.enabled || (swim && swim.IsLocked)) return;
            var bounds = PlayableBounds;
            var push = ComputeBoundaryPush(transform.position, bounds, softMargin);
            if (push.sqrMagnitude > 0.0001f)
            {
                body.Move(push * (pushStrength * Time.deltaTime));
                var inWater = (swim && (swim.IsSwimming || swim.IsUnderwater)) || transform.position.z > 2.5f;
                if (!warningActive || inWater != lastInWater)
                {
                    warningActive = true;
                    lastInWater = inWater;
                    GameEvents.RaisePromptChanged(BoundaryPrompt(inWater));
                }
            }
            else if (warningActive)
            {
                warningActive = false;
                GameEvents.RaisePromptChanged(string.Empty);
            }
        }

        public static Vector3 ComputeBoundaryPush(Vector3 position, Bounds bounds, float margin)
        {
            var push = Vector3.zero;
            var m = Mathf.Max(0.25f, margin);
            var min = bounds.min;
            var max = bounds.max;

            if (position.x < min.x + m) push.x = Mathf.Clamp01((min.x + m - position.x) / m);
            else if (position.x > max.x - m) push.x = -Mathf.Clamp01((position.x - (max.x - m)) / m);

            if (position.z < min.z + m) push.z = Mathf.Clamp01((min.z + m - position.z) / m);
            else if (position.z > max.z - m) push.z = -Mathf.Clamp01((position.z - (max.z - m)) / m);

            return push;
        }
    }
}
