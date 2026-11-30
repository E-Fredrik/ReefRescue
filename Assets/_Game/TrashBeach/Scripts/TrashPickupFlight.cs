using UnityEngine;
using UnityEngine.Rendering;

namespace ReefRescue.TrashBeach
{
    public class TrashPickupFlight : MonoBehaviour
    {
        const float Seconds = 0.38f;

        Transform eye;
        Vector3 startPosition;
        Quaternion startRotation;
        Vector3 startScale;
        Vector3 handOffset;
        float elapsed;

        public static Vector3 HandOffset(bool leftHand) => new Vector3(leftHand ? -0.2f : 0.2f, -0.18f, 0.42f);

        public static float ShrinkAt(float t) => t < 0.6f ? Mathf.Lerp(1f, 0.45f, t / 0.6f) : Mathf.Lerp(0.45f, 0f, (t - 0.6f) / 0.4f);

        public static void Launch(TrashItem item, Transform eye, bool leftHand)
        {
            if (!item || !eye) return;
            var flight = new GameObject(item.name + "_Pickup");
            flight.transform.SetPositionAndRotation(item.transform.position, item.transform.rotation);
            flight.transform.localScale = item.transform.lossyScale;
            foreach (var source in item.GetComponentsInChildren<MeshFilter>())
            {
                var sourceRenderer = source.GetComponent<MeshRenderer>();
                if (!source.sharedMesh || !sourceRenderer || !sourceRenderer.enabled) continue;
                var part = new GameObject(source.name);
                part.transform.SetParent(flight.transform, false);
                part.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                part.transform.localScale = Vector3.Scale(source.transform.lossyScale, Inverse(item.transform.lossyScale));
                part.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = sourceRenderer.sharedMaterials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            var mover = flight.AddComponent<TrashPickupFlight>();
            mover.eye = eye;
            mover.startPosition = flight.transform.position;
            mover.startRotation = flight.transform.rotation;
            mover.startScale = flight.transform.localScale;
            mover.handOffset = HandOffset(leftHand);
        }

        static Vector3 Inverse(Vector3 v) => new Vector3(
            Mathf.Approximately(v.x, 0f) ? 0f : 1f / v.x,
            Mathf.Approximately(v.y, 0f) ? 0f : 1f / v.y,
            Mathf.Approximately(v.z, 0f) ? 0f : 1f / v.z);

        void Update()
        {
            elapsed += Time.deltaTime;
            var t = Mathf.Clamp01(elapsed / Seconds);
            if (!eye || t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            var eased = 1f - (1f - t) * (1f - t);
            var hand = eye.TransformPoint(handOffset);
            var lift = Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.12f;
            transform.position = Vector3.Lerp(startPosition, hand, eased) + lift;
            transform.rotation = Quaternion.Slerp(startRotation, eye.rotation, eased);
            transform.localScale = startScale * ShrinkAt(t);
        }
    }
}
