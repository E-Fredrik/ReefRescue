using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ReefRescue.Story
{
    sealed class TutorialMarker
    {
        static readonly Color Tint = new Color32(79, 195, 201, 255);
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int WidthId = Shader.PropertyToID("_OutlineWidth");
        static readonly int CullId = Shader.PropertyToID("_Cull");

        readonly RaycastHit[] hits = new RaycastHit[24];
        readonly List<(Renderer source, Renderer outline)> outlines = new();
        readonly Material ringMaterial;
        readonly Material outlineMaterial;
        readonly Mesh ringMesh;
        readonly Transform ring;
        readonly int surfaceMask;
        readonly float surfaceLift;
        readonly float ringOpacity;
        readonly float outlineOpacity;
        Transform target;
        Renderer[] renderers;
        Collider[] colliders;

        public TutorialMarker(float surfaceLift, float outlineWidth, float ringOpacity, float outlineOpacity)
        {
            this.surfaceLift = surfaceLift;
            surfaceMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Water");
            this.ringOpacity = ringOpacity;
            this.outlineOpacity = outlineOpacity;
            var shader = Resources.Load<Shader>("TutorialTargetMarker");
            if (!shader) return;

            ringMaterial = new Material(shader);
            outlineMaterial = new Material(shader);
            outlineMaterial.SetFloat(WidthId, outlineWidth);
            outlineMaterial.SetFloat(CullId, (float)CullMode.Front);

            var go = new GameObject("Tutorial Surface Ring");
            go.SetActive(false);
            ring = go.transform;
            ringMesh = BuildRing();
            go.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ringMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public Bounds Focus(Transform next, Vector3 point)
        {
            if (target != next) BindTarget(next);
            var bounds = FindBounds(point);
            var bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            if (ring)
            {
                var normal = Vector3.up;
                var surface = bottom;
                var hitCount = Physics.RaycastNonAlloc(bounds.center + Vector3.up * 0.2f, Vector3.down, hits,
                    bounds.extents.y + 4f, surfaceMask, QueryTriggerInteraction.Ignore);
                var nearest = float.PositiveInfinity;
                for (var i = 0; i < hitCount; i++)
                {
                    var hit = hits[i];
                    if (hit.distance >= nearest || hit.collider is CharacterController ||
                        (target && hit.transform.IsChildOf(target))) continue;
                    nearest = hit.distance;
                    surface = hit.point;
                    normal = hit.normal;
                }

                var radius = Mathf.Clamp(new Vector2(bounds.extents.x, bounds.extents.z).magnitude * 1.05f, 0.37f, 5f);
                ring.SetPositionAndRotation(surface + normal * surfaceLift, Quaternion.FromToRotation(Vector3.up, normal));
                ring.localScale = new Vector3(radius, 1f, radius);
            }
            return bounds;
        }

        public void Show(float opacity)
        {
            if (ring) ring.gameObject.SetActive(opacity > 0f);
            if (ringMaterial) ringMaterial.SetColor(ColorId, WithAlpha(ringOpacity * opacity));
            if (outlineMaterial) outlineMaterial.SetColor(ColorId, WithAlpha(outlineOpacity * opacity));
            foreach (var (source, outline) in outlines)
                if (outline) outline.enabled = source && source.enabled && !source.forceRenderingOff && opacity > 0f;
        }

        public void Hide() => Show(0f);

        public void Dispose()
        {
            BindTarget(null);
            if (ring) Object.Destroy(ring.gameObject);
            if (ringMesh) Object.Destroy(ringMesh);
            if (ringMaterial) Object.Destroy(ringMaterial);
            if (outlineMaterial) Object.Destroy(outlineMaterial);
        }

        void BindTarget(Transform next)
        {
            foreach (var (_, outline) in outlines)
            {
                if (!outline) continue;
                outline.gameObject.SetActive(false);
                Object.Destroy(outline.gameObject);
            }
            outlines.Clear();
            target = next;
            renderers = target ? target.GetComponentsInChildren<Renderer>(true) : null;
            colliders = target ? target.GetComponentsInChildren<Collider>(true) : null;
            if (renderers == null || !outlineMaterial) return;

            foreach (var source in renderers)
            {
                if (!IsTargetGeometry(source)) continue;
                if (source is SkinnedMeshRenderer skinned && skinned.sharedMesh)
                {
                    var outline = CreateOutline(skinned).AddComponent<SkinnedMeshRenderer>();
                    outline.sharedMesh = skinned.sharedMesh;
                    outline.rootBone = skinned.rootBone;
                    outline.bones = skinned.bones;
                    outline.localBounds = skinned.localBounds;
                    AddOutline(source, outline, skinned.sharedMesh.subMeshCount);
                }
                else if (source.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh)
                {
                    var child = CreateOutline(source);
                    child.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    AddOutline(source, child.AddComponent<MeshRenderer>(), filter.sharedMesh.subMeshCount);
                }
            }
        }

        Bounds FindBounds(Vector3 point)
        {
            var bounds = new Bounds(point, Vector3.zero);
            var found = false;
            if (renderers != null)
            {
                foreach (var renderer in renderers)
                {
                    if (!IsTargetGeometry(renderer) || !renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.forceRenderingOff) continue;
                    IncludeBounds(ref bounds, ref found, renderer.bounds);
                }
            }

            if (found || colliders == null) return bounds;
            foreach (var collider in colliders)
                if (collider && collider.enabled && collider.gameObject.activeInHierarchy)
                    IncludeBounds(ref bounds, ref found, collider.bounds);

            return bounds;
        }

        static void IncludeBounds(ref Bounds bounds, ref bool found, Bounds next)
        {
            if (found) bounds.Encapsulate(next);
            else bounds = next;
            found = true;
        }

        static bool IsTargetGeometry(Renderer renderer) =>
            (renderer is MeshRenderer || renderer is SkinnedMeshRenderer) &&
            renderer && renderer.name != "HighlightOutline" && renderer.name != "Tutorial Target Outline";

        static GameObject CreateOutline(Renderer source)
        {
            var child = new GameObject("Tutorial Target Outline");
            child.layer = source.gameObject.layer;
            child.transform.SetParent(source.transform, false);
            return child;
        }

        void AddOutline(Renderer source, Renderer outline, int slots)
        {
            var materials = new Material[slots];
            for (var i = 0; i < materials.Length; i++) materials[i] = outlineMaterial;
            outline.sharedMaterials = materials;
            outline.shadowCastingMode = ShadowCastingMode.Off;
            outline.receiveShadows = false;
            outlines.Add((source, outline));
        }

        static Color WithAlpha(float alpha) => new Color(Tint.r, Tint.g, Tint.b, alpha);

        static Mesh BuildRing()
        {
            const int sides = 48;
            var vertices = new Vector3[sides * 2];
            var triangles = new int[sides * 6];
            for (var i = 0; i < sides; i++)
            {
                var angle = 2f * Mathf.PI * i / sides;
                var direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                var index = i * 2;
                var next = (index + 2) % vertices.Length;
                vertices[index] = direction;
                vertices[index + 1] = direction * 0.955f;
                var triangle = i * 6;
                triangles[triangle] = index;
                triangles[triangle + 1] = next;
                triangles[triangle + 2] = index + 1;
                triangles[triangle + 3] = next;
                triangles[triangle + 4] = next + 1;
                triangles[triangle + 5] = index + 1;
            }
            var mesh = new Mesh { name = "Tutorial Surface Ring", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
