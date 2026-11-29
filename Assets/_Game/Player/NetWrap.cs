using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Player
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class NetWrap : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] int meridians = 18;
        [SerializeField] int parallels = 8;
        [SerializeField] float topCap = 0.25f;
        [SerializeField] float squash = 0.75f;
        [SerializeField] int samplesPerLine = 18;
        [SerializeField] float padding = 0.08f;
        [SerializeField] float ropeWidth = 0.008f;
        [SerializeField] float jitter = 0.02f;
        [SerializeField] float heaveAmount = 0.035f;
        [SerializeField] float heaveSpeed = 2.4f;
        [SerializeField] int seed = 5;
        [SerializeField] int tails = 7;
        [SerializeField] float tailReach = 0.9f;
        [SerializeField] float maxPoseWaitSeconds = 2f;
        [SerializeField, Min(0f)] float poseSettleSeconds = 0.6f;

        Vector3 baseScale;
        bool built;

        void Awake() => baseScale = transform.localScale;

        void OnEnable()
        {
            if (!built) StartCoroutine(BuildWhenPosed());
        }

        IEnumerator BuildWhenPosed()
        {
            var animator = target ? target.GetComponentInParent<Animator>() : null;
            yield return new WaitForSeconds(poseSettleSeconds);
            for (var waited = 0f; animator && animator.isActiveAndEnabled && animator.IsInTransition(0) && waited < maxPoseWaitSeconds; waited += Time.deltaTime)
                yield return null;
            transform.localScale = baseScale;
            Build();
        }

        void Update()
        {
            var k = 1f + Mathf.Sin(Time.time * heaveSpeed) * heaveAmount;
            transform.localScale = new Vector3(baseScale.x * (2f - k), baseScale.y * k, baseScale.z * (2f - k));
        }

        public void Build()
        {
            if (!target) return;
            if (!TryPosedBounds(target, out var bounds)) return;
            var centre = bounds.center;
            var radii = bounds.extents + Vector3.one * padding;
            radii.y *= squash;
            centre.y = bounds.min.y + radii.y * 0.9f;
            var floor = bounds.min.y - 0.04f;
            var random = new System.Random(seed);
            float Jitter() => ((float)random.NextDouble() - 0.5f) * 2f * jitter;

            var lines = new List<Vector3[]>();
            for (var m = 0; m < meridians; m++)
            {
                var phi = m * Mathf.PI * 2f / meridians + Jitter();
                lines.Add(Line(t => Hull(centre, radii, Mathf.Lerp(topCap, Mathf.PI - 0.15f, t), phi + Mathf.Sin(t * 5f) * 0.12f), floor, Jitter));
            }
            for (var p = 1; p <= parallels; p++)
            {
                var theta = Mathf.Lerp(topCap, Mathf.PI - 0.15f, p / (parallels + 1f));
                lines.Add(Line(t => Hull(centre, radii, theta + Mathf.Sin(t * 9f) * 0.08f, t * Mathf.PI * 2f), floor, Jitter));
            }
            for (var d = 0; d < meridians / 2; d++)
            {
                var start = d * Mathf.PI * 4f / meridians;
                foreach (var twist in new[] { 2.2f, -2.2f })
                    lines.Add(Line(t => Hull(centre, radii, Mathf.Lerp(0.2f, Mathf.PI - 0.2f, t), start + t * twist), floor, Jitter));
            }

            for (var a = 0; a < tails; a++)
            {
                var phi = a * Mathf.PI * 2f / tails + Jitter() * 4f;
                var from = Hull(centre, radii, Mathf.PI * 0.55f, phi);
                var outward = new Vector3(Mathf.Cos(phi), 0f, Mathf.Sin(phi));
                var to = new Vector3(from.x, floor, from.z) + outward * tailReach;
                lines.Add(Line(t => Vector3.Lerp(from, to, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.2f), floor, Jitter));
            }

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var line in lines) AddRope(line, vertices, normals, triangles);
            var mesh = new Mesh { name = "NetWrap" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            built = true;
        }

        public static bool TryPosedBounds(Transform root, out Bounds bounds)
        {
            bounds = default;
            var found = false;
            var renderers = root.GetComponentsInChildren<Renderer>();
            var hasBody = System.Array.Exists(renderers, r => r.enabled && r is SkinnedMeshRenderer);
            foreach (var r in renderers)
            {
                if (!r.enabled || hasBody && r is not SkinnedMeshRenderer) continue;
                if (r is SkinnedMeshRenderer skinned && skinned.sharedMesh)
                {
                    var baked = new Mesh();
                    skinned.BakeMesh(baked);
                    var toWorld = Matrix4x4.TRS(skinned.transform.position, skinned.transform.rotation, Vector3.one);
                    foreach (var vertex in baked.vertices) Encapsulate(ref bounds, ref found, toWorld.MultiplyPoint3x4(vertex));
                    if (Application.isPlaying) Destroy(baked);
                    else DestroyImmediate(baked);
                    continue;
                }
                Encapsulate(ref bounds, ref found, r.bounds.min);
                Encapsulate(ref bounds, ref found, r.bounds.max);
            }
            return found;
        }

        static void Encapsulate(ref Bounds bounds, ref bool found, Vector3 point)
        {
            if (found) bounds.Encapsulate(point);
            else bounds = new Bounds(point, Vector3.zero);
            found = true;
        }

        static Vector3 Hull(Vector3 centre, Vector3 radii, float theta, float phi) => centre + new Vector3(
            radii.x * Mathf.Sin(theta) * Mathf.Cos(phi),
            radii.y * Mathf.Cos(theta),
            radii.z * Mathf.Sin(theta) * Mathf.Sin(phi));

        Vector3[] Line(System.Func<float, Vector3> along, float floor, System.Func<float> jitterFn)
        {
            var points = new Vector3[samplesPerLine];
            for (var i = 0; i < samplesPerLine; i++)
            {
                var world = along(i / (samplesPerLine - 1f)) + new Vector3(jitterFn(), jitterFn(), jitterFn());
                world.y = Mathf.Max(floor, world.y);
                points[i] = transform.InverseTransformPoint(world);
            }
            return points;
        }

        void AddRope(Vector3[] points, List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
        {
            var scale = transform.lossyScale;
            var width = ropeWidth / Mathf.Max(0.01f, (scale.x + scale.y + scale.z) / 3f);
            for (var i = 0; i < points.Length - 1; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                var dir = (b - a).normalized;
                var side = Vector3.Cross(dir, Vector3.up);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(dir, Vector3.right);
                side = side.normalized * width;
                var up = Vector3.Cross(side, dir).normalized * width;
                foreach (var offset in new[] { side, up })
                {
                    var n = Vector3.Cross(dir, offset).normalized;
                    var start = vertices.Count;
                    vertices.Add(a - offset);
                    vertices.Add(a + offset);
                    vertices.Add(b + offset);
                    vertices.Add(b - offset);
                    for (var k = 0; k < 4; k++) normals.Add(n);
                    triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                    triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                }
            }
        }
    }
}
