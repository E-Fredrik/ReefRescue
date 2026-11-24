using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class CreatureZone : MonoBehaviour
    {
        [SerializeField] private ZoneId zone = ZoneId.Lagoon;
        [SerializeField] private Vector3 size = new Vector3(40f, 6f, 40f);
        [SerializeField] private float shoreMargin = 4f;
        [SerializeField] private float edgeMargin = 1.5f;
        [SerializeField] private float waterSurfaceY = 0f;
        [SerializeField] private float minDepthBelowSurface = 1.5f;

        public ZoneId Zone => zone;

        public ZoneBounds Bounds => new ZoneBounds(transform.position, transform.rotation, size, shoreMargin, edgeMargin, waterSurfaceY, minDepthBelowSurface);

        void OnDrawGizmos()
        {
            var bounds = Bounds;
            var previous = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.color = new Color(0.31f, 0.76f, 0.79f, 0.9f);
            Gizmos.DrawWireCube(Vector3.zero, bounds.HalfSize * 2f);
            var min = bounds.LocalMin;
            var max = bounds.LocalMax;
            Gizmos.color = new Color(0.95f, 0.85f, 0.65f, 0.35f);
            var shoreBand = new Vector3(max.x - min.x, max.y - min.y, bounds.ShoreMargin);
            Gizmos.DrawCube(new Vector3(0f, 0f, -bounds.HalfSize.z + bounds.ShoreMargin * 0.5f), shoreBand);
            Gizmos.matrix = previous;
            Gizmos.color = new Color(0.31f, 0.76f, 0.79f, 0.6f);
            var ceilingCentre = new Vector3(transform.position.x, bounds.CeilingY, transform.position.z);
            Gizmos.DrawLine(ceilingCentre - transform.right * bounds.HalfSize.x, ceilingCentre + transform.right * bounds.HalfSize.x);
            Gizmos.DrawLine(ceilingCentre - transform.forward * bounds.HalfSize.z, ceilingCentre + transform.forward * bounds.HalfSize.z);
        }
    }
}
