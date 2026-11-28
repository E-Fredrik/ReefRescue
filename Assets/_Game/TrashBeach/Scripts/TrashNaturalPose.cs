using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public static class TrashNaturalPose
    {
        public static bool IsSideRestingType(string itemName)
        {
            if (string.IsNullOrEmpty(itemName)) return false;
            var n = itemName.ToLowerInvariant();
            return n.Contains("can")
                || n.Contains("bottle")
                || n.Contains("cup")
                || n.Contains("straw");
        }

        public static Quaternion ComputeRestingRotation(string itemName, Vector3 surfaceNormal, int seed)
        {
            var normal = surfaceNormal.sqrMagnitude > 1e-4f ? surfaceNormal.normalized : Vector3.up;
            var slopeAlign = Quaternion.FromToRotation(Vector3.up, normal);
            var h = unchecked((uint)(seed * 73856093 ^ (itemName != null ? itemName.GetHashCode() : 17)));
            var yaw = (h % 360u);
            var frac1 = ((h >> 8) & 255u) / 255f;
            var frac2 = ((h >> 16) & 255u) / 255f;

            if (IsSideRestingType(itemName))
            {
                // Cylinders & tall cups tip naturally onto their side with slight roll variation
                var tiltX = Mathf.Lerp(78f, 94f, frac1);
                var rollZ = Mathf.Lerp(-18f, 18f, frac2);
                return slopeAlign * Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tiltX, 0f, rollZ);
            }

            // Wide/flat items (tyres, crates, flip-flops, wrappers, nets, cameras) rest flush with subtle organic tilt
            var settleX = Mathf.Lerp(-12f, 12f, frac1);
            var settleZ = Mathf.Lerp(-12f, 12f, frac2);
            return slopeAlign * Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(settleX, 0f, settleZ);
        }

        public static void PlaceOnSurface(Transform item, Vector3 hitPoint, Vector3 hitNormal, int seed, float sinkAmount = 0.015f)
        {
            if (!item) return;
            item.position = hitPoint + Vector3.up * 0.25f;
            item.rotation = ComputeRestingRotation(item.name, hitNormal, seed);
            Physics.SyncTransforms();

            var renderers = item.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                item.position = hitPoint + Vector3.up * 0.05f;
                return;
            }

            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            var bottomOffset = bounds.min.y - item.position.y;
            item.position = new Vector3(hitPoint.x, hitPoint.y - bottomOffset - sinkAmount, hitPoint.z);
        }
    }
}
