using System;
using System.Collections.Generic;
using System.Linq;
using ReefRescue.TrashBeach;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ReefRescue.Editor
{
    public static class LagoonSlopeBuilder
    {
        const string MainScenePath = "Assets/Scenes/Main.unity";
        const string SlopeMeshPath = "Assets/_Game/Reef/Meshes/SM_LagoonSlope.asset";
        const string ReefSurfaceMatPath = "Assets/_Game/Reef/Materials/M_ReefSurface.mat";
        const string CausticsMatPath = "Assets/_Game/Reef/Materials/M_Caustics.mat";

        [MenuItem("Reef Rescue/Rebuild Lagoon Slope")]
        public static void BuildAndApply()
        {
            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            try
            {
                var beachSand = FindBeachSand();
                var shorePoints = ExtractShorePoints(beachSand);
                if (shorePoints.Count < 10)
                    throw new InvalidOperationException($"Expected at least 10 shoreline vertices on SM_BeachSand, found {shorePoints.Count}.");

                var slopeMesh = BuildSlopeMesh(shorePoints);
                var savedMesh = SaveMeshAsset(slopeMesh);
                ApplyToSceneSlope(savedMesh);

                CheckTrashClearance(savedMesh);

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Failed to save {MainScenePath}");

                var minShoreY = shorePoints.Min(p => p.y);
                var maxShoreY = shorePoints.Max(p => p.y);
                Debug.Log($"[LagoonSlopeBuilder] Built SM_LagoonSlope: shorePoints={shorePoints.Count}, shoreY=[{minShoreY:F3}, {maxShoreY:F3}], bounds={savedMesh.bounds}, materials=2.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LagoonSlopeBuilder] Failed: {ex}");
                throw;
            }
        }

        static MeshFilter FindBeachSand()
        {
            var filters = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include);
            foreach (var mf in filters)
            {
                if (mf.name == "SM_BeachSand" && mf.transform.parent && mf.transform.parent.name == "P_Beach")
                    return mf;
            }
            foreach (var mf in filters)
            {
                if (mf.name == "SM_BeachSand")
                    return mf;
            }
            throw new InvalidOperationException("Could not find SM_BeachSand in Main.unity.");
        }

        static List<Vector3> ExtractShorePoints(MeshFilter beachSand)
        {
            var mesh = beachSand.sharedMesh;
            if (!mesh) throw new InvalidOperationException("SM_BeachSand has no sharedMesh.");

            var verts = mesh.vertices;
            var worldVerts = new Vector3[verts.Length];
            var maxZ = float.MinValue;
            for (var i = 0; i < verts.Length; i++)
            {
                var w = beachSand.transform.TransformPoint(verts[i]);
                worldVerts[i] = w;
                if (w.z > maxZ) maxZ = w.z;
            }

            var buckets = new List<(float sumX, float sumY, int count)>();
            for (var i = 0; i < worldVerts.Length; i++)
            {
                var w = worldVerts[i];
                if (w.z < maxZ - 0.05f) continue;

                var foundIdx = -1;
                for (var b = 0; b < buckets.Count; b++)
                {
                    var avgX = buckets[b].sumX / buckets[b].count;
                    if (Mathf.Abs(w.x - avgX) <= 0.05f)
                    {
                        foundIdx = b;
                        break;
                    }
                }
                if (foundIdx >= 0)
                {
                    var cur = buckets[foundIdx];
                    buckets[foundIdx] = (cur.sumX + w.x, cur.sumY + w.y, cur.count + 1);
                }
                else
                {
                    buckets.Add((w.x, w.y, 1));
                }
            }

            var result = new List<Vector3>(buckets.Count);
            foreach (var b in buckets)
                result.Add(new Vector3(b.sumX / b.count, b.sumY / b.count, maxZ));

            result.Sort((a, b) => a.x.CompareTo(b.x));
            return result;
        }

        static Mesh BuildSlopeMesh(List<Vector3> shorePoints)
        {
            var nx = shorePoints.Count;
            var shoreZ = shorePoints[0].z;

            // Z rows: 0 = tucked skirt (-0.80), 1 = exact shoreZ, 2..25 = 1..24m, 26 = 24.5, 27 = 25.25, 28 = 26.25, 29 = 27.5
            const int nz = 30;
            var zRows = new float[nz];
            zRows[0] = shoreZ - 0.80f;
            zRows[1] = shoreZ;
            for (var iz = 2; iz <= 25; iz++)
                zRows[iz] = shoreZ + (iz - 1);
            zRows[26] = shoreZ + 24.5f;
            zRows[27] = shoreZ + 25.25f;
            zRows[28] = shoreZ + 26.25f;
            zRows[29] = shoreZ + 27.5f;

            var gridPos = new Vector3[nx, nz];
            for (var ix = 0; ix < nx; ix++)
            {
                var x = shorePoints[ix].x;
                var yShore = shorePoints[ix].y;
                var yPlaneShore = 0.525f - 0.32f * shoreZ;

                for (var iz = 0; iz < nz; iz++)
                {
                    var z = zRows[iz];
                    float y;
                    if (iz == 0)
                    {
                        y = yShore - 0.14f;
                    }
                    else if (iz == 1)
                    {
                        y = yShore;
                    }
                    else if (z <= shoreZ + 24.5f + 0.001f)
                    {
                        var yPlane = 0.525f - 0.32f * z;
                        var u = Mathf.Clamp01((z - shoreZ) / 7.0f);
                        var s = u * u * (3f - 2f * u);
                        var yBase = yPlane + (yShore - yPlaneShore) * (1f - s);
                        var env = Mathf.Sin(Mathf.PI * Mathf.Clamp01((z - shoreZ) / 24.5f));
                        var ripple = 0.035f * env * Mathf.Sin(x * 0.33f + z * 0.27f) * Mathf.Cos(x * 0.19f - z * 0.21f);
                        y = yBase + ripple;
                    }
                    else if (iz == 27)
                    {
                        y = -7.68f;
                    }
                    else if (iz == 28)
                    {
                        y = -8.08f;
                    }
                    else
                    {
                        y = -8.35f;
                    }
                    gridPos[ix, iz] = new Vector3(x, y, z);
                }
            }

            // Compute smooth normals on the shared (nx, nz) grid first
            var gridSmoothNormals = new Vector3[nx, nz];
            for (var ix = 0; ix < nx - 1; ix++)
            {
                for (var iz = 0; iz < nz - 1; iz++)
                {
                    var p00 = gridPos[ix, iz];
                    var p10 = gridPos[ix + 1, iz];
                    var p01 = gridPos[ix, iz + 1];
                    var p11 = gridPos[ix + 1, iz + 1];

                    // Quad triangles: (p00, p01, p11) and (p00, p11, p10) -> +Y normal in Unity LH coords
                    var n1 = Vector3.Cross(p01 - p00, p11 - p00).normalized;
                    var n2 = Vector3.Cross(p11 - p00, p10 - p00).normalized;
                    var qn = (n1 + n2).normalized;

                    gridSmoothNormals[ix, iz] += qn;
                    gridSmoothNormals[ix + 1, iz] += qn;
                    gridSmoothNormals[ix, iz + 1] += qn;
                    gridSmoothNormals[ix + 1, iz + 1] += qn;
                }
            }
            for (var ix = 0; ix < nx; ix++)
                for (var iz = 0; iz < nz; iz++)
                    gridSmoothNormals[ix, iz] = gridSmoothNormals[ix, iz].sqrMagnitude > 1e-6f
                        ? gridSmoothNormals[ix, iz].normalized
                        : Vector3.up;

            // Emit per-quad non-shared vertices so UVs stay strictly inside one sand band per quad
            var quadCount = (nx - 1) * (nz - 1);
            var vertices = new Vector3[quadCount * 4];
            var normals = new Vector3[quadCount * 4];
            var uvs = new Vector2[quadCount * 4];
            var triangles = new int[quadCount * 6];

            var vIdx = 0;
            var tIdx = 0;
            for (var ix = 0; ix < nx - 1; ix++)
            {
                for (var iz = 0; iz < nz - 1; iz++)
                {
                    var p00 = gridPos[ix, iz];
                    var p10 = gridPos[ix + 1, iz];
                    var p01 = gridPos[ix, iz + 1];
                    var p11 = gridPos[ix + 1, iz + 1];

                    var faceNormal = (Vector3.Cross(p01 - p00, p11 - p00).normalized +
                                      Vector3.Cross(p11 - p00, p10 - p00).normalized).normalized;

                    vertices[vIdx + 0] = p00;
                    vertices[vIdx + 1] = p01;
                    vertices[vIdx + 2] = p11;
                    vertices[vIdx + 3] = p10;

                    normals[vIdx + 0] = (gridSmoothNormals[ix, iz] * 0.75f + faceNormal * 0.25f).normalized;
                    normals[vIdx + 1] = (gridSmoothNormals[ix, iz + 1] * 0.75f + faceNormal * 0.25f).normalized;
                    normals[vIdx + 2] = (gridSmoothNormals[ix + 1, iz + 1] * 0.75f + faceNormal * 0.25f).normalized;
                    normals[vIdx + 3] = (gridSmoothNormals[ix + 1, iz] * 0.75f + faceNormal * 0.25f).normalized;

                    // Select sand band cleanly inside T_ReefSurface_BaseColor.png (no crossing 0.200, 0.250, 0.300)
                    var warm = iz >= 3 && (QuadHash(ix, iz) % 10) < 3;
                    var vMin = warm ? 0.258f : 0.212f;
                    var vMax = warm ? 0.288f : 0.242f;

                    uvs[vIdx + 0] = new Vector2(0.08f, vMin);
                    uvs[vIdx + 1] = new Vector2(0.08f, vMax);
                    uvs[vIdx + 2] = new Vector2(0.92f, vMax);
                    uvs[vIdx + 3] = new Vector2(0.92f, vMin);

                    triangles[tIdx + 0] = vIdx + 0;
                    triangles[tIdx + 1] = vIdx + 1;
                    triangles[tIdx + 2] = vIdx + 2;
                    triangles[tIdx + 3] = vIdx + 0;
                    triangles[tIdx + 4] = vIdx + 2;
                    triangles[tIdx + 5] = vIdx + 3;

                    vIdx += 4;
                    tIdx += 6;
                }
            }

            var mesh = new Mesh
            {
                name = "SM_LagoonSlope"
            };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(triangles, 0);
            mesh.SetTriangles(triangles, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        static uint QuadHash(int ix, int iz)
        {
            unchecked
            {
                var h = (uint)(ix * 73856093) ^ (uint)(iz * 19349663) ^ 0x9E3779B9u;
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                return h;
            }
        }

        static Mesh SaveMeshAsset(Mesh sourceMesh)
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Reef/Meshes"))
                AssetDatabase.CreateFolder("Assets/_Game/Reef", "Meshes");

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(SlopeMeshPath);
            if (existing)
            {
                EditorUtility.CopySerialized(sourceMesh, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(sourceMesh);
                AssetDatabase.SaveAssets();
                return existing;
            }

            AssetDatabase.CreateAsset(sourceMesh, SlopeMeshPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Mesh>(SlopeMeshPath);
        }

        static void ApplyToSceneSlope(Mesh slopeMesh)
        {
            var slopeGo = GameObject.Find("GreyBox/Zone1_Lagoon/Slope");
            if (!slopeGo) throw new InvalidOperationException("Could not find GreyBox/Zone1_Lagoon/Slope in Main.unity.");

            slopeGo.transform.localPosition = Vector3.zero;
            slopeGo.transform.localRotation = Quaternion.identity;
            slopeGo.transform.localScale = Vector3.one;

            var mf = slopeGo.GetComponent<MeshFilter>();
            if (!mf) mf = slopeGo.AddComponent<MeshFilter>();
            mf.sharedMesh = slopeMesh;

            var reefSurface = AssetDatabase.LoadAssetAtPath<Material>(ReefSurfaceMatPath);
            var caustics = AssetDatabase.LoadAssetAtPath<Material>(CausticsMatPath);
            if (!reefSurface) throw new InvalidOperationException($"Missing material: {ReefSurfaceMatPath}");
            if (!caustics) throw new InvalidOperationException($"Missing material: {CausticsMatPath}");

            var mr = slopeGo.GetComponent<MeshRenderer>();
            if (!mr) mr = slopeGo.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { reefSurface, caustics };
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.enabled = true;

            var box = slopeGo.GetComponent<BoxCollider>();
            if (box) UnityEngine.Object.DestroyImmediate(box);

            var mc = slopeGo.GetComponent<MeshCollider>();
            if (!mc) mc = slopeGo.AddComponent<MeshCollider>();
            mc.sharedMesh = slopeMesh;
            mc.convex = false;
            mc.isTrigger = false;
            mc.enabled = true;

            EditorUtility.SetDirty(slopeGo);
        }

        static void CheckTrashClearance(Mesh slopeMesh)
        {
            var items = UnityEngine.Object.FindObjectsByType<TrashItem>(FindObjectsInactive.Include);
            var slopeGo = GameObject.Find("GreyBox/Zone1_Lagoon/Slope");
            var mc = slopeGo ? slopeGo.GetComponent<MeshCollider>() : null;
            if (!mc) return;

            Physics.SyncTransforms();
            var buried = new List<string>();
            foreach (var item in items)
            {
                var p = item.transform.position;
                if (p.z < -0.5f || p.z > 25.0f) continue;

                var ray = new Ray(new Vector3(p.x, p.y + 5f, p.z), Vector3.down);
                if (mc.Raycast(ray, out var hit, 20f))
                {
                    var clearance = p.y - hit.point.y;
                    if (clearance < -0.02f)
                        buried.Add($"{item.name}@{p} (slopeY={hit.point.y:F3}, clearance={clearance:F3})");
                }
            }
            if (buried.Count > 0)
                throw new InvalidOperationException("Buried trash items detected on slope: " + string.Join("; ", buried));
        }
    }
}
