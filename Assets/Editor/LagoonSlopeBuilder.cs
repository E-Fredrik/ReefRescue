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
        const string SlopeMatPath = "Assets/_Game/Reef/Materials/M_LagoonSlope.mat";
        const string SlopeShaderName = "Reef Rescue/Beach Sand Slope";
        const string CausticsMatPath = "Assets/_Game/Reef/Materials/M_Caustics.mat";
        const float SlopeLength = 27.0f;

        [MenuItem("Reef Rescue/Rebuild Lagoon Slope")]
        public static void BuildAndApply()
        {
            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            try
            {
                var beachSand = FindBeachSand();
                var shorePoints = ExtractShorePointsWithTangents(beachSand, out var beachSlopes, out var shoreUVs);
                if (shorePoints.Count < 10)
                    throw new InvalidOperationException($"Expected at least 10 shoreline vertices on SM_BeachSand, found {shorePoints.Count}.");

                var seabedFloorY = SampleSeabedHeights(shorePoints);
                var seabedUvY = SampleSeabedSandUvY();
                var minShoreUvY = shoreUVs.Min(u => u.y);
                var maxShoreUvY = shoreUVs.Max(u => u.y);
                Debug.Log($"[LagoonSlopeBuilder] Sampled sand palette UVs: shoreUV.y=[{minShoreUvY:F4}, {maxShoreUvY:F4}], seabedUV.y={seabedUvY:F4}");

                var slopeMesh = BuildSlopeMesh(shorePoints, beachSlopes, shoreUVs, seabedUvY, seabedFloorY);
                var savedMesh = SaveMeshAsset(slopeMesh);
                var slopeMat = EnsureSlopeMaterial();
                ApplyToSceneSlope(savedMesh, slopeMat);

                SeatSlopeTrash(savedMesh);
                CheckTrashClearance(savedMesh);

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Failed to save {MainScenePath}");

                var minShoreY = shorePoints.Min(p => p.y);
                var maxShoreY = shorePoints.Max(p => p.y);
                Debug.Log($"[LagoonSlopeBuilder] Built smooth SM_LagoonSlope: shorePoints={shorePoints.Count}, verts={savedMesh.vertexCount}, shoreY=[{minShoreY:F3}, {maxShoreY:F3}], bounds={savedMesh.bounds}");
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

        static List<Vector3> ExtractShorePointsWithTangents(MeshFilter beachSand, out List<float> slopes, out List<Vector2> shoreUVs)
        {
            var mesh = beachSand.sharedMesh;
            if (!mesh) throw new InvalidOperationException("SM_BeachSand has no sharedMesh.");

            var verts = mesh.vertices;
            var meshUvs = mesh.uv;
            var hasUvs = meshUvs != null && meshUvs.Length == verts.Length;
            var worldVerts = new Vector3[verts.Length];
            var maxZ = float.MinValue;
            for (var i = 0; i < verts.Length; i++)
            {
                var w = beachSand.transform.TransformPoint(verts[i]);
                worldVerts[i] = w;
                if (w.z > maxZ) maxZ = w.z;
            }

            var buckets = new List<(float sumX, float sumY, float sumU, float sumV, int count)>();
            for (var i = 0; i < worldVerts.Length; i++)
            {
                var w = worldVerts[i];
                if (w.z < maxZ - 0.05f) continue;

                var uv = hasUvs ? meshUvs[i] : new Vector2(0.5f, 0.235f);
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
                    buckets[foundIdx] = (cur.sumX + w.x, cur.sumY + w.y, cur.sumU + uv.x, cur.sumV + uv.y, cur.count + 1);
                }
                else
                {
                    buckets.Add((w.x, w.y, uv.x, uv.y, 1));
                }
            }

            var indexed = new List<(Vector3 pos, Vector2 uv)>(buckets.Count);
            foreach (var b in buckets)
                indexed.Add((new Vector3(b.sumX / b.count, b.sumY / b.count, maxZ), new Vector2(b.sumU / b.count, b.sumV / b.count)));

            indexed.Sort((a, b) => a.pos.x.CompareTo(b.pos.x));

            var result = new List<Vector3>(indexed.Count);
            shoreUVs = new List<Vector2>(indexed.Count);
            foreach (var item in indexed)
            {
                result.Add(item.pos);
                shoreUVs.Add(item.uv);
            }

            // Estimate gentle incoming beach tangent dy/dz near the shoreline for C1 crest continuity
            slopes = new List<float>(result.Count);
            foreach (var shore in result)
            {
                var sumInlandY = 0f;
                var sumInlandZ = 0f;
                var count = 0;
                for (var i = 0; i < worldVerts.Length; i++)
                {
                    var w = worldVerts[i];
                    if (Mathf.Abs(w.x - shore.x) <= 0.6f && w.z < maxZ - 0.5f && w.z > maxZ - 4.0f)
                    {
                        sumInlandY += w.y;
                        sumInlandZ += w.z;
                        count++;
                    }
                }
                var slope = -0.02f;
                if (count > 0)
                {
                    var avgY = sumInlandY / count;
                    var avgZ = sumInlandZ / count;
                    var dz = Mathf.Max(0.25f, maxZ - avgZ);
                    slope = Mathf.Clamp((shore.y - avgY) / dz, -0.09f, 0.01f);
                }
                slopes.Add(slope);
            }
            return result;
        }

        static float[] SampleSeabedHeights(List<Vector3> shorePoints)
        {
            var heights = new float[shorePoints.Count];
            var shoreZ = shorePoints[0].z;
            var seabed = GameObject.Find("P_Seabed_Lagoon");
            Collider[] cols = seabed ? seabed.GetComponentsInChildren<Collider>(true) : Array.Empty<Collider>();
            Physics.SyncTransforms();

            for (var i = 0; i < shorePoints.Count; i++)
            {
                var found = false;
                var ray = new Ray(new Vector3(shorePoints[i].x, 5f, shoreZ + SlopeLength), Vector3.down);
                foreach (var c in cols)
                {
                    if (!c || !c.enabled) continue;
                    if (c.Raycast(ray, out var hit, 30f))
                    {
                        heights[i] = hit.point.y;
                        found = true;
                        break;
                    }
                }
                heights[i] = found ? heights[i] : -7.86f;
            }
            return heights;
        }

        static float SampleSeabedSandUvY()
        {
            var seabed = GameObject.Find("P_Seabed_Lagoon");
            if (seabed)
            {
                var mf = seabed.GetComponentInChildren<MeshFilter>(true);
                if (mf && mf.sharedMesh && mf.sharedMesh.uv != null && mf.sharedMesh.uv.Length > 0)
                {
                    var uvs = mf.sharedMesh.uv;
                    double sumV = 0;
                    for (var i = 0; i < uvs.Length; i++) sumV += uvs[i].y;
                    var avgV = (float)(sumV / uvs.Length);
                    return Mathf.Clamp(avgV, 0.208f, 0.292f);
                }
            }
            return 0.265f;
        }

        static Mesh BuildSlopeMesh(List<Vector3> shorePoints, List<float> beachSlopes, List<Vector2> shoreUVs, float seabedUvY, float[] seabedFloorY)
        {
            var nx = shorePoints.Count;
            var shoreZ = shorePoints[0].z;

            // Smooth dense Z profile:
            // row 0: tucked skirt under beach (-0.85m)
            // row 1: exact shoreZ (t = 0)
            // rows 2..53: 52 dense samples across shoreZ .. shoreZ + SlopeLength (denser at crest and toe)
            // rows 54..55: gentle flat seabed skirt under P_Seabed_Lagoon
            var zList = new List<float>(60);
            zList.Add(shoreZ - 0.85f);
            zList.Add(shoreZ);
            const int spanSamples = 52;
            for (var k = 1; k <= spanSamples; k++)
            {
                var u = k / (float)spanSamples;
                // Slightly cluster samples near u=0 and u=1 while keeping monotonic growth
                var warped = u - 0.055f * Mathf.Sin(2f * Mathf.PI * u);
                zList.Add(shoreZ + Mathf.Clamp01(warped) * SlopeLength);
            }
            zList.Add(shoreZ + SlopeLength + 0.9f);
            zList.Add(shoreZ + SlopeLength + 2.2f);

            var nz = zList.Count;
            var gridPos = new Vector3[nx, nz];
            for (var ix = 0; ix < nx; ix++)
            {
                var x = shorePoints[ix].x;
                var yShore = shorePoints[ix].y;
                var yFloor = seabedFloorY[ix];
                // Match incoming beach tangent at crest (converted to dY/dt across SlopeLength), zero slope at floor
                var m0 = Mathf.Clamp(beachSlopes[ix] * SlopeLength, -1.6f, 0.2f);
                var m1 = 0f;

                for (var iz = 0; iz < nz; iz++)
                {
                    var z = zList[iz];
                    float y;
                    if (iz == 0)
                    {
                        y = yShore - 0.14f;
                    }
                    else if (iz == 1)
                    {
                        y = yShore;
                    }
                    else if (iz <= spanSamples + 1)
                    {
                        var t = Mathf.Clamp01((z - shoreZ) / SlopeLength);
                        var t2 = t * t;
                        var t3 = t2 * t;
                        // C1 Cubic Hermite spline: smooth roll-off at beach crest AND smooth fillet into ocean floor
                        var h00 = 2f * t3 - 3f * t2 + 1f;
                        var h10 = t3 - 2f * t2 + t;
                        var h01 = -2f * t3 + 3f * t2;
                        var h11 = t3 - t2;
                        var yBase = h00 * yShore + h10 * m0 + h01 * yFloor + h11 * m1;

                        // Gentle organic sandbar undulation fading cleanly to zero at both endpoints
                        var env = Mathf.Sin(Mathf.PI * t);
                        env *= env;
                        var sandbar = 0.07f * env * Mathf.Sin(x * 0.14f + z * 0.11f)
                                    + 0.03f * env * Mathf.Cos(x * 0.39f - z * 0.31f);
                        y = yBase + sandbar;
                    }
                    else if (iz == nz - 2)
                    {
                        y = yFloor - 0.16f;
                    }
                    else
                    {
                        y = yFloor - 0.42f;
                    }
                    gridPos[ix, iz] = new Vector3(x, y, z);
                }
            }

            // Compute smooth shared vertex normals across entire grid
            var gridNormals = new Vector3[nx, nz];
            for (var ix = 0; ix < nx - 1; ix++)
            {
                for (var iz = 0; iz < nz - 1; iz++)
                {
                    var p00 = gridPos[ix, iz];
                    var p10 = gridPos[ix + 1, iz];
                    var p01 = gridPos[ix, iz + 1];
                    var p11 = gridPos[ix + 1, iz + 1];

                    var n1 = Vector3.Cross(p01 - p00, p11 - p00).normalized;
                    var n2 = Vector3.Cross(p11 - p00, p10 - p00).normalized;
                    var qn = (n1 + n2).normalized;

                    gridNormals[ix, iz] += qn;
                    gridNormals[ix + 1, iz] += qn;
                    gridNormals[ix, iz + 1] += qn;
                    gridNormals[ix + 1, iz + 1] += qn;
                }
            }

            // Emit shared continuous vertices (zero facet seams or blotchy squares)
            var vertCount = nx * nz;
            var vertices = new Vector3[vertCount];
            var normals = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];

            const float SandUvMin = 0.208f;
            const float SandUvMax = 0.292f;
            var vSeabed = Mathf.Clamp(seabedUvY, SandUvMin, SandUvMax);

            for (var ix = 0; ix < nx; ix++)
            {
                var vShore = Mathf.Clamp(shoreUVs[ix].y, SandUvMin, SandUvMax);
                for (var iz = 0; iz < nz; iz++)
                {
                    var idx = ix * nz + iz;
                    var p = gridPos[ix, iz];
                    vertices[idx] = p;
                    var n = gridNormals[ix, iz].sqrMagnitude > 1e-6f ? gridNormals[ix, iz].normalized : Vector3.up;
                    if (iz == 1)
                        n = Vector3.Slerp(n, Vector3.up, 0.45f).normalized;
                    normals[idx] = n;

                    var tSpan = iz <= 1 ? 0f : (iz <= spanSamples + 1 ? Mathf.Clamp01((zList[iz] - shoreZ) / SlopeLength) : 1f);
                    var v = Mathf.Clamp(Mathf.Lerp(vShore, vSeabed, tSpan), SandUvMin, SandUvMax);
                    var u = 0.06f + 0.88f * Mathf.PingPong(p.x * 0.035f + p.z * 0.025f, 1f);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            var quadCount = (nx - 1) * (nz - 1);
            var triangles = new int[quadCount * 6];
            var tIdx = 0;
            for (var ix = 0; ix < nx - 1; ix++)
            {
                for (var iz = 0; iz < nz - 1; iz++)
                {
                    var v00 = ix * nz + iz;
                    var v10 = (ix + 1) * nz + iz;
                    var v01 = ix * nz + (iz + 1);
                    var v11 = (ix + 1) * nz + (iz + 1);

                    triangles[tIdx + 0] = v00;
                    triangles[tIdx + 1] = v01;
                    triangles[tIdx + 2] = v11;
                    triangles[tIdx + 3] = v00;
                    triangles[tIdx + 4] = v11;
                    triangles[tIdx + 5] = v10;
                    tIdx += 6;
                }
            }

            var mesh = new Mesh { name = "SM_LagoonSlope" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(triangles, 0);
            mesh.SetTriangles(triangles, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        static Material EnsureSlopeMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (!shader)
                throw new InvalidOperationException("Shader not found: Universal Render Pipeline/Lit");

            var reefMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_ReefSurface.mat");
            var sandTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Reef/Textures/T_ReefSurface_BaseColor.png");
            if (!sandTex && reefMat) sandTex = reefMat.GetTexture("_BaseMap") as Texture2D;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(SlopeMatPath);
            if (!mat)
            {
                mat = new Material(shader) { name = "M_LagoonSlope" };
                AssetDatabase.CreateAsset(mat, SlopeMatPath);
            }
            else
            {
                mat.shader = shader;
            }

            if (reefMat) mat.CopyPropertiesFromMaterial(reefMat);
            if (sandTex)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", sandTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", sandTex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Material>(SlopeMatPath);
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

        static void ApplyToSceneSlope(Mesh slopeMesh, Material slopeMat)
        {
            var slopeGo = GameObject.Find("GreyBox/Zone1_Lagoon/Slope");
            if (!slopeGo) throw new InvalidOperationException("Could not find GreyBox/Zone1_Lagoon/Slope in Main.unity.");

            slopeGo.transform.localPosition = Vector3.zero;
            slopeGo.transform.localRotation = Quaternion.identity;
            slopeGo.transform.localScale = Vector3.one;

            var mf = slopeGo.GetComponent<MeshFilter>();
            if (!mf) mf = slopeGo.AddComponent<MeshFilter>();
            mf.sharedMesh = slopeMesh;

            var caustics = AssetDatabase.LoadAssetAtPath<Material>(CausticsMatPath);
            if (!caustics) throw new InvalidOperationException($"Missing material: {CausticsMatPath}");

            var mr = slopeGo.GetComponent<MeshRenderer>();
            if (!mr) mr = slopeGo.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { slopeMat, caustics };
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

        static void SeatSlopeTrash(Mesh slopeMesh)
        {
            var slopeGo = GameObject.Find("GreyBox/Zone1_Lagoon/Slope");
            var mc = slopeGo ? slopeGo.GetComponent<MeshCollider>() : null;
            if (!mc) return;

            Physics.SyncTransforms();
            var items = UnityEngine.Object.FindObjectsByType<TrashItem>(FindObjectsInactive.Include);
            foreach (var item in items)
            {
                var p = item.transform.position;
                if (p.z < -0.5f || p.z > SlopeLength + 0.5f) continue;
                var ray = new Ray(new Vector3(p.x, p.y + 8f, p.z), Vector3.down);
                if (mc.Raycast(ray, out var hit, 30f))
                {
                    if (p.y < hit.point.y + 0.08f)
                    {
                        item.transform.position = new Vector3(p.x, hit.point.y + 0.10f, p.z);
                        EditorUtility.SetDirty(item.transform);
                    }
                }
            }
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
                if (p.z < -0.5f || p.z > SlopeLength) continue;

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
