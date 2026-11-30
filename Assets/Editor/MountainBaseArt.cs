using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ReefRescue.Editor
{
    public static class MountainBaseArt
    {
        const string MainScene = "Assets/Scenes/Main.unity";
        const string MeshFolder = "Assets/_Game/Reef/Meshes";
        const string SkirtMaterialPath = "Assets/_Game/Reef/Materials/M_MountainBaseSand.mat";
        const string RootName = "MountainBases";
        const float RimBand = 1.2f;
        const float BuryBelowSeabed = 1.5f;
        const float Flare = 0.35f;
        const float WaterLine = 0f;
        const float SandLightLift = 1.6f;

        [MenuItem("Reef Rescue/Extend Mountain Bases")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(MainScene);
            var backdrop = GameObject.Find("WorldBackdrop");
            var old = backdrop.transform.Find(RootName);
            if (old) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(RootName).transform;
            root.SetParent(backdrop.transform, false);

            var surround = GameObject.Find("WorldBackdrop/SeabedSurround");
            MeshCollider tempCollider = null;
            if (surround && !surround.GetComponent<Collider>())
            {
                tempCollider = surround.AddComponent<MeshCollider>();
                tempCollider.sharedMesh = surround.GetComponent<MeshFilter>().sharedMesh;
            }
            Physics.SyncTransforms();

            var material = SkirtMaterial();
            var caustics = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_Caustics.mat");
            var mountains = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(r => r.sharedMaterial && r.sharedMaterial.name == "M_PelangiMountain" && r.bounds.min.y < WaterLine + 0.5f && r.bounds.max.z > -20f)
                .ToList();
            var built = 0;
            foreach (var mountain in mountains)
            {
                var mesh = BuildSkirt(mountain);
                if (!mesh) continue;
                var go = new GameObject(mountain.name + "_Base");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = caustics ? new[] { material, caustics } : new[] { material };
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                built++;
                Debug.Log($"REEFBASE {mountain.name} base bounds {mesh.bounds.min} .. {mesh.bounds.max}");
            }

            if (tempCollider) Object.DestroyImmediate(tempCollider);
            Debug.Log($"REEFBASE built {built} of {mountains.Count}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        static Material SkirtMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SkirtMaterialPath);
            if (!material)
            {
                var seabed = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_SeabedBlend.mat");
                material = new Material(seabed) { name = "M_MountainBaseSand" };
                AssetDatabase.CreateAsset(material, SkirtMaterialPath);
            }
            material.SetFloat("_RockSlope", 1f);
            material.SetFloat("_RockSoftness", 0.01f);
            material.SetFloat("_BandStrength", 0f);
            material.SetColor("_Rock", material.GetColor("_Sand"));
            material.SetColor("_RockDark", material.GetColor("_SandShadow"));
            EditorUtility.SetDirty(material);
            return material;
        }

        static Mesh BuildSkirt(MeshRenderer mountain)
        {
            var filter = mountain.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) return null;
            var source = filter.sharedMesh;
            var local = source.vertices;
            var world = local.Select(v => mountain.transform.TransformPoint(v)).ToArray();
            var minY = world.Min(v => v.y);
            if (minY > WaterLine + 0.5f) return null;

            var weld = new Dictionary<Vector3Int, int>();
            var welded = new int[world.Length];
            for (var i = 0; i < world.Length; i++)
            {
                var key = Vector3Int.RoundToInt(world[i] * 50f);
                if (!weld.TryGetValue(key, out var id)) weld[key] = id = i;
                welded[i] = id;
            }
            var edgeUse = new Dictionary<(int, int), int>();
            var edgeDir = new Dictionary<(int, int), (int, int)>();
            var tris = source.triangles;
            for (var t = 0; t < tris.Length; t += 3)
            for (var k = 0; k < 3; k++)
            {
                var a = welded[tris[t + k]];
                var b = welded[tris[t + (k + 1) % 3]];
                if (a == b) continue;
                var key = a < b ? (a, b) : (b, a);
                edgeUse[key] = edgeUse.TryGetValue(key, out var c) ? c + 1 : 1;
                edgeDir[key] = (a, b);
            }
            var rim = edgeUse.Where(e => e.Value == 1)
                .Select(e => edgeDir[e.Key])
                .Where(e => world[e.Item1].y < minY + RimBand && world[e.Item2].y < minY + RimBand)
                .ToList();
            if (rim.Count < 3)
            {
                var low = Enumerable.Range(0, world.Length).Where(i => world[i].y < Mathf.Max(minY + RimBand, WaterLine + 0.3f)).ToList();
                var hull = Hull(low, world);
                if (hull.Count < 3) return null;
                rim = new List<(int, int)>();
                for (var i = 0; i < hull.Count; i++) rim.Add((hull[i], hull[(i + 1) % hull.Count]));
            }

            var centre = world.Aggregate(Vector3.zero, (s, v) => s + v) / world.Length;
            var verts = new List<Vector3>();
            var faces = new List<int>();
            var columns = new Dictionary<int, int>();
            int Column(int i)
            {
                if (columns.TryGetValue(i, out var top)) return top;
                top = verts.Count;
                verts.Add(world[i] + Vector3.down * 0.05f);
                verts.Add(BottomPoint(world[i], centre));
                columns[i] = top;
                return top;
            }
            foreach (var (ia, ib) in rim)
            {
                var ta = Column(ia);
                var tb = Column(ib);
                if (verts[ta + 1].y >= verts[ta].y && verts[tb + 1].y >= verts[tb].y) continue;
                var a = verts[ta];
                var b = verts[tb];
                var normal = Vector3.Cross(b - a, verts[ta + 1] - a);
                var outward = new Vector3(a.x - centre.x, 0f, a.z - centre.z);
                if (Vector3.Dot(normal, outward) < 0f)
                    faces.AddRange(new[] { ta, tb, tb + 1, ta, tb + 1, ta + 1 });
                else
                    faces.AddRange(new[] { ta, tb + 1, tb, ta, ta + 1, tb + 1 });
            }
            if (faces.Count == 0) return null;

            var path = $"{MeshFolder}/SM_MountainBase_{mountain.name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var isNew = !mesh;
            if (isNew) mesh = new Mesh { name = $"SM_MountainBase_{mountain.name}" };
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(faces, 0);
            mesh.SetTriangles(faces, 1);
            mesh.RecalculateNormals();
            mesh.SetNormals(mesh.normals.Select(n => (n + Vector3.up * SandLightLift).normalized).ToArray());
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static List<int> Hull(List<int> indices, Vector3[] points)
        {
            var sorted = indices.Distinct().OrderBy(i => points[i].x).ThenBy(i => points[i].z).ToList();
            if (sorted.Count < 3) return sorted;
            float Cross(int o, int a, int b) =>
                (points[a].x - points[o].x) * (points[b].z - points[o].z) - (points[a].z - points[o].z) * (points[b].x - points[o].x);
            var hull = new List<int>();
            foreach (var p in sorted)
            {
                while (hull.Count >= 2 && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0f) hull.RemoveAt(hull.Count - 1);
                hull.Add(p);
            }
            var lower = hull.Count + 1;
            for (var i = sorted.Count - 2; i >= 0; i--)
            {
                var p = sorted[i];
                while (hull.Count >= lower && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0f) hull.RemoveAt(hull.Count - 1);
                hull.Add(p);
            }
            hull.RemoveAt(hull.Count - 1);
            return hull;
        }

        public static float SeabedBelow(Vector3 point)
        {
            var best = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(new Vector3(point.x, WaterLine + 1f, point.z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
            {
                var c = hit.collider;
                if (c.GetComponent<MeshRenderer>() is { } r && r.sharedMaterial && r.sharedMaterial.name == "M_PelangiMountain") continue;
                if (c.transform.parent && c.transform.parent.name == RootName) continue;
                if (c.bounds.size.x < 8f && c.bounds.size.z < 8f) continue;
                best = Mathf.Max(best, hit.point.y);
            }
            return float.IsNegativeInfinity(best) ? -25f : best;
        }

        static Vector3 BottomPoint(Vector3 rimPoint, Vector3 centre)
        {
            var seabed = SeabedBelow(rimPoint);
            var depth = Mathf.Max(0f, rimPoint.y - seabed);
            var outward = new Vector3(rimPoint.x - centre.x, 0f, rimPoint.z - centre.z).normalized;
            var flared = rimPoint + outward * depth * Flare;
            var flaredSeabed = SeabedBelow(flared);
            return new Vector3(flared.x, Mathf.Min(rimPoint.y, flaredSeabed - BuryBelowSeabed), flared.z);
        }
    }
}
