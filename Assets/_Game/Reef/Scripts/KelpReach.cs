using UnityEngine;

namespace ReefRescue.Reef
{
    [DefaultExecutionOrder(-50)]
    public class KelpReach : MonoBehaviour
    {
        [SerializeField] private float waterSurfaceY = 0f;
        [SerializeField, Min(1f)] private float growth = 1.5f;
        [SerializeField, Range(0f, 1f)] private float surfaceReachShare = 0.3f;
        [SerializeField, Min(0f)] private float tipGapBelowSurface = 0.4f;
        [SerializeField, Min(1f)] private float maxSurfaceStretch = 2.2f;

        void Awake()
        {
            var body = GetComponentInChildren<Renderer>();
            if (!body) return;
            var bounds = body.bounds;
            var target = TargetHeight(bounds.size.y, waterSurfaceY - bounds.min.y, ReachesSurface(transform.position, surfaceReachShare), growth, tipGapBelowSurface, maxSurfaceStretch);
            if (target <= bounds.size.y) return;
            var ratio = target / bounds.size.y;
            var widen = Mathf.Sqrt(ratio);
            var scale = transform.localScale;
            transform.localScale = new Vector3(scale.x * widen, scale.y * ratio, scale.z * widen);
        }

        public static float TargetHeight(float height, float depth, bool reachSurface, float growth, float tipGap, float maxSurfaceStretch)
        {
            var ceiling = depth - tipGap;
            if (height <= 0f || ceiling <= height) return height;
            var surfaceInReach = reachSurface && ceiling <= height * maxSurfaceStretch;
            return Mathf.Min(surfaceInReach ? ceiling : height * growth, ceiling);
        }

        public static bool ReachesSurface(Vector3 position, float share)
        {
            var hash = Mathf.Abs(Mathf.Sin(position.x * 12.9898f + position.z * 78.233f) * 43758.5453f) % 1f;
            return hash < share;
        }
    }
}
