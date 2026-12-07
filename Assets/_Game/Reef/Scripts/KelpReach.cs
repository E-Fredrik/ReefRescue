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
        [SerializeField] private GameObject[] tallVariants = new GameObject[0];
        [SerializeField] private float[] tallVariantHeights = new float[0];
        [SerializeField] private Vector2 tallVariantScaleRange = new Vector2(0.7f, 1.4f);

        void Awake()
        {
            var body = GetComponentInChildren<Renderer>();
            if (!body) return;
            var bounds = body.bounds;
            var depth = waterSurfaceY - bounds.min.y;
            var reachSurface = ReachesSurface(transform.position, surfaceReachShare);
            if (reachSurface && TryGrowTallVariant(body, depth - tipGapBelowSurface)) return;
            var target = TargetHeight(bounds.size.y, depth, reachSurface, growth, tipGapBelowSurface, maxSurfaceStretch);
            if (target <= bounds.size.y) return;
            var ratio = target / bounds.size.y;
            var widen = Mathf.Sqrt(ratio);
            var scale = transform.localScale;
            transform.localScale = new Vector3(scale.x * widen, scale.y * ratio, scale.z * widen);
        }

        bool TryGrowTallVariant(Renderer body, float targetHeight)
        {
            var index = PickTallVariant(tallVariantHeights, targetHeight, tallVariantScaleRange.x, tallVariantScaleRange.y);
            if (index < 0 || index >= tallVariants.Length || !tallVariants[index]) return false;
            var size = targetHeight / tallVariantHeights[index];
            var tall = Instantiate(tallVariants[index], transform);
            tall.transform.position = new Vector3(transform.position.x, body.bounds.min.y, transform.position.z);
            tall.transform.localRotation = Quaternion.identity;
            var lossy = transform.lossyScale;
            tall.transform.localScale = new Vector3(size / lossy.x, size / lossy.y, size / lossy.z);
            foreach (var renderer in tall.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterial = body.sharedMaterial;
            if (!tall.GetComponent<KelpSway>()) tall.AddComponent<KelpSway>();
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                if (!renderer.transform.IsChildOf(tall.transform)) renderer.enabled = false;
            if (TryGetComponent<Animator>(out var animator)) animator.enabled = false;
            return true;
        }

        public static int PickTallVariant(float[] heights, float targetHeight, float minScale, float maxScale)
        {
            var best = -1;
            var bestFit = float.MaxValue;
            for (var i = 0; i < heights.Length; i++)
            {
                if (heights[i] <= 0f) continue;
                var scale = targetHeight / heights[i];
                if (scale < minScale || scale > maxScale) continue;
                var fit = Mathf.Abs(Mathf.Log(scale));
                if (fit < bestFit)
                {
                    bestFit = fit;
                    best = i;
                }
            }
            return best;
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
