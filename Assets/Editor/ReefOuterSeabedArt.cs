using System.Collections.Generic;
using System.Linq;
using ReefRescue.Core;
using ReefRescue.Reef;
using ReefRescue.TrashBeach;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ReefRescue.Editor
{
    public static class ReefOuterSeabedArt
    {
        const string MainScene = "Assets/Scenes/Main.unity";
        const string PrefabFolder = "Assets/_Game/Reef/Prefabs";
        const string RootName = "OuterSeabed";
        const string SurroundName = "SeabedSurround";
        const string SurroundMeshPath = "Assets/_Game/Reef/Meshes/SM_SeabedSurround.asset";
        const float HalfWidth = 37f;
        const float Spacing = 2.6f;
        const float ClearOfExisting = 3.0f;
        const float ClearOfGameplay = 3.5f;
        const float PlayEdgeX = 39f;
        const float PlayEndZ = 270f;
        const float SurroundStartZ = 24f;
        const float SurroundMeshStartZ = -12f;
        public const float BankTop = -1.6f;

        static readonly (string prefab, float weight, Vector2 scale)[] Pool =
        {
            ("P_Rock_A", 1.6f, new Vector2(0.6f, 1.8f)),
            ("P_Rock_B", 1.6f, new Vector2(0.6f, 1.7f)),
            ("P_Rock_C", 1.6f, new Vector2(0.5f, 1.6f)),
            ("P_SeaGrass", 1.2f, new Vector2(0.8f, 1.4f)),
            ("P_Coral_Brain", 0.8f, new Vector2(0.7f, 1.3f)),
            ("P_Coral_Branching", 0.8f, new Vector2(0.7f, 1.3f)),
            ("P_Coral_Fan", 0.7f, new Vector2(0.7f, 1.25f)),
            ("P_Coral_Table", 0.6f, new Vector2(0.7f, 1.2f)),
            ("P_Kelp", 1.8f, new Vector2(0.8f, 1.4f)),
        };

        static readonly (ZoneId zone, float zMin, float zMax)[] Areas =
        {
            (ZoneId.Lagoon, 22f, 82f),
            (ZoneId.CoralGarden, 118f, 172f),
            (ZoneId.DropOff, 207f, 270f),
        };

        public static float SeabedDepthAtZ(float z)
        {
            if (z <= 81f) return -8.0f;
            if (z <= 119f) return Mathf.Lerp(-8.0f, -14.0f, Mathf.SmoothStep(81f, 119f, z));
            if (z <= 171f) return -14.0f;
            if (z <= 206f) return Mathf.Lerp(-14.0f, -22.5f, Mathf.SmoothStep(171f, 206f, z));
            return -22.5f;
        }

        public static float DistanceOutsidePlay(float x, float z)
        {
            var dx = Mathf.Max(0f, Mathf.Abs(x) - PlayEdgeX);
            var dz = Mathf.Max(0f, z - PlayEndZ);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        const float EdgeStep = 1.5f;
        const float ScanLimitX = 90f;
        const float ScanEndZ = 330f;
        static float[] westEdgeX;
        static float[] eastEdgeX;
        static float[] westEdgeY;
        static float[] eastEdgeY;
        static float[] endEdgeZ;
        static float[] endEdgeY;

        static float? FloorAt(float x, float z)
        {
            var best = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(new Vector3(x, 10f, z), Vector3.down, 70f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!IsSeabedFloor(hit.collider.name) || hit.point.y > -2f) continue;
                best = Mathf.Max(best, hit.point.y);
            }
            return float.IsNegativeInfinity(best) ? (float?)null : best;
        }

        public static bool IsSeabedFloor(string colliderName) =>
            colliderName == "LagoonFloor" || colliderName == "Slope" || colliderName == "Zone1To2Slope" || colliderName == "Zone2To3DropOff" ||
            colliderName == "Reef Shelf" || colliderName.StartsWith("Tile_");

        static (float x, float y) ScanSide(float z, float sign)
        {
            var lastX = 0f;
            var lastY = FloorAt(0f, z) ?? SeabedDepthAtZ(z);
            for (var x = 1f; x <= ScanLimitX; x += 1f)
            {
                var y = FloorAt(sign * x, z);
                if (!y.HasValue) break;
                lastX = x;
                lastY = y.Value;
            }
            return (lastX, lastY);
        }

        static void SampleEdges()
        {
            var nz = Mathf.CeilToInt((ScanEndZ - SurroundStartZ) / EdgeStep) + 1;
            westEdgeX = new float[nz];
            eastEdgeX = new float[nz];
            westEdgeY = new float[nz];
            eastEdgeY = new float[nz];
            for (var i = 0; i < nz; i++)
            {
                var z = SurroundStartZ + i * EdgeStep;
                (westEdgeX[i], westEdgeY[i]) = ScanSide(z, -1f);
                (eastEdgeX[i], eastEdgeY[i]) = ScanSide(z, 1f);
            }
            var nx = Mathf.CeilToInt(ScanLimitX * 2f / EdgeStep) + 1;
            endEdgeZ = new float[nx];
            endEdgeY = new float[nx];
            for (var i = 0; i < nx; i++)
            {
                var x = -ScanLimitX + i * EdgeStep;
                var lastZ = ScanEndZ + 500f;
                var lastY = SeabedDepthAtZ(PlayEndZ);
                for (var z = SurroundStartZ; z <= ScanEndZ; z += 1f)
                {
                    var y = FloorAt(x, z);
                    if (!y.HasValue) continue;
                    lastZ = z;
                    lastY = y.Value;
                }
                endEdgeZ[i] = lastZ;
                endEdgeY[i] = lastY;
            }
        }

        static float Profile(float[] values, float t)
        {
            var f = Mathf.Clamp(t / EdgeStep, 0f, values.Length - 1);
            var a = Mathf.FloorToInt(f);
            var b = Mathf.Min(a + 1, values.Length - 1);
            return Mathf.Lerp(values[a], values[b], f - a);
        }

        public static float RiseAndHills(float edgeHeight, float x, float z, float d)
        {
            var riseLength = Mathf.Max(14f, (BankTop - edgeHeight) * 1.4f);
            var rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / riseLength));
            var hills = (Mathf.PerlinNoise(x * 0.03f + 31f, z * 0.03f + 7f) - 0.5f) * 2.4f + (Mathf.PerlinNoise(x * 0.09f, z * 0.09f) - 0.5f) * 0.8f;
            var y = Mathf.Lerp(edgeHeight - 0.15f, BankTop - 0.4f, rise) + hills * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / 20f));
            return Mathf.Min(y, BankTop);
        }

        static float OutsideDistance(float x, float z, out float edgeHeight)
        {
            var zc = Mathf.Clamp(z, SurroundStartZ, ScanEndZ) - SurroundStartZ;
            var sideX = Profile(x < 0f ? westEdgeX : eastEdgeX, zc);
            var sideY = Profile(x < 0f ? westEdgeY : eastEdgeY, zc);
            var xc = Mathf.Clamp(x, -ScanLimitX, ScanLimitX) + ScanLimitX;
            var endZ = Profile(endEdgeZ, xc);
            var endY = Profile(endEdgeY, xc);
            var dx = Mathf.Max(0f, Mathf.Abs(x) - sideX);
            var dz = Mathf.Max(0f, z - endZ);
            edgeHeight = dz > dx ? endY : sideY;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static float SurroundHeight(float x, float z)
        {
            var floor = FloorAt(x, z);
            if (floor.HasValue) return floor.Value - 0.3f;
            var d = OutsideDistance(x, z, out var edgeHeight);
            return RiseAndHills(edgeHeight, x, z, d);
        }

        static float OutsideDistance(float x, float z) => OutsideDistance(x, z, out _);

        [MenuItem("Reef Rescue/Decorate Outer Seabed")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(MainScene);
            Physics.SyncTransforms();
            foreach (var flankName in new[] { "SeabedFlank_West", "SeabedFlank_East" })
            {
                var flank = GameObject.Find(flankName);
                if (flank && flank.TryGetComponent<MeshRenderer>(out var flankRenderer)) flankRenderer.enabled = false;
            }
            foreach (var backdrop in new[] { "MountainBackdrop" })
            {
                var root = GameObject.Find("WorldBackdrop/" + backdrop);
                if (!root) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("HeadlandMountain") || r.name.StartsWith("HorizonIsland")) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            BuildSurround();
            Physics.SyncTransforms();
            var prefabs = Pool.Select(p => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{p.prefab}.prefab")).ToArray();
            var zones = Object.FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var zone in zones)
            {
                var old = zone.transform.Find(RootName);
                if (old) Object.DestroyImmediate(old.gameObject);
            }

            var occupied = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(r => r.bounds.center.y < -2f && r.bounds.size.x < 14f && r.bounds.size.z < 14f && Mathf.Max(r.bounds.size.x, r.bounds.size.y, r.bounds.size.z) > 0.9f && r is not ParticleSystemRenderer)
                .Select(r => r.bounds.center).ToList();
            var gameplay = Object.FindObjectsByType<TrashItem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(t => t.transform.position)
                .Concat(Object.FindObjectsByType<PlantingSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(s => s.transform.position))
                .ToList();

            var rng = new System.Random(5150);
            float R(float min, float max) => min + (float)rng.NextDouble() * (max - min);
            var total = 0;
            foreach (var (zoneId, zMin, zMax) in Areas)
            {
                var zone = zones.FirstOrDefault(z => z.Zone == zoneId);
                if (!zone) continue;
                var parent = new GameObject(RootName).transform;
                parent.SetParent(zone.transform, false);
                var placed = new List<Vector3>();
                var offset = R(0f, 100f);
                for (var x = -HalfWidth; x <= HalfWidth; x += Spacing)
                for (var z = zMin; z <= zMax; z += Spacing)
                {
                    var p = new Vector3(x + R(-1.3f, 1.3f), 0f, z + R(-1.3f, 1.3f));
                    var cluster = Mathf.PerlinNoise(p.x * 0.075f + offset, p.z * 0.075f + offset);
                    if (cluster < 0.3f || rng.NextDouble() > Mathf.InverseLerp(0.3f, 0.65f, cluster) + 0.4f) continue;
                    if (!Physics.Raycast(new Vector3(p.x, 5f, p.z), Vector3.down, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.normal.y < 0.93f || hit.point.y > -3f) continue;
                    if (hit.collider.GetComponentInParent<TrashItem>()) continue;
                    p = hit.point;
                    if (occupied.Any(o => (o - p).sqrMagnitude < ClearOfExisting * ClearOfExisting)) continue;
                    if (gameplay.Any(o => (o - p).sqrMagnitude < ClearOfGameplay * ClearOfGameplay)) continue;
                    if (placed.Any(o => (o - p).sqrMagnitude < 2.2f * 2.2f)) continue;

                    var pick = Pick(rng);
                    if (!Place(prefabs[pick], Pool[pick], parent, hit.point, hit.normal, placed, occupied, rng)) continue;
                    var extras = rng.Next(0, 4);
                    for (var e = 0; e < extras; e++)
                    {
                        var angle = R(0f, Mathf.PI * 2f);
                        var near = p + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * R(1.1f, 2.0f);
                        if (!Physics.Raycast(new Vector3(near.x, p.y + 4f, near.z), Vector3.down, out var nearHit, 10f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        if (nearHit.normal.y < 0.93f || nearHit.collider.GetComponentInParent<TrashItem>()) continue;
                        if (gameplay.Any(o => (o - nearHit.point).sqrMagnitude < ClearOfGameplay * ClearOfGameplay)) continue;
                        var small = ExtraPick(rng);
                        Place(prefabs[small], Pool[small], parent, nearHit.point, nearHit.normal, placed, null, rng);
                    }
                }
                total += placed.Count;
                Debug.Log($"REEFDECOR {zoneId} placed {placed.Count}");
            }

            total += DecorateSurround(prefabs, rng);

            var sand = GameObject.Find("SM_BeachSand");
            var seabedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_SeabedBlend.mat");
            if (sand && seabedMaterial && sand.TryGetComponent<MeshRenderer>(out var sandRenderer))
                sandRenderer.sharedMaterial = seabedMaterial;

            Debug.Log($"REEFDECOR total {total}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void BuildSurround()
        {
            const float minX = -300f, maxX = 300f, maxZ = 522f, step = 3f;
            SampleEdges();
            var nx = Mathf.RoundToInt((maxX - minX) / step) + 1;
            var nz = Mathf.RoundToInt((maxZ - SurroundMeshStartZ) / step) + 1;
            var verts = new Vector3[nx * nz];
            for (var ix = 0; ix < nx; ix++)
            for (var iz = 0; iz < nz; iz++)
            {
                var x = minX + ix * step;
                var z = SurroundMeshStartZ + iz * step;
                verts[ix * nz + iz] = new Vector3(x, SurroundHeight(x, z), z);
            }
            var tris = new List<int>((nx - 1) * (nz - 1) * 6);
            for (var ix = 0; ix < nx - 1; ix++)
            for (var iz = 0; iz < nz - 1; iz++)
            {
                var a = ix * nz + iz;
                var b = (ix + 1) * nz + iz;
                var c = ix * nz + iz + 1;
                var d = (ix + 1) * nz + iz + 1;
                tris.Add(a); tris.Add(c); tris.Add(d);
                tris.Add(a); tris.Add(d); tris.Add(b);
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SurroundMeshPath);
            var isNew = !mesh;
            if (isNew) mesh = new Mesh { name = "SM_SeabedSurround" };
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(tris, 0);
            mesh.SetTriangles(tris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, SurroundMeshPath);
            else EditorUtility.SetDirty(mesh);

            var parent = GameObject.Find("WorldBackdrop");
            var existing = parent ? parent.transform.Find(SurroundName) : null;
            var go = existing ? existing.gameObject : new GameObject(SurroundName);
            if (parent) go.transform.SetParent(parent.transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            var filter = go.GetComponent<MeshFilter>();
            if (!filter) filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            if (!renderer) renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[]
            {
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_SeabedBlend.mat"),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_Caustics.mat")
            };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var oldDecor = go.transform.Find("SurroundDecor");
            if (oldDecor) Object.DestroyImmediate(oldDecor.gameObject);
            Physics.SyncTransforms();
        }

        static int DecorateSurround(GameObject[] prefabs, System.Random rng)
        {
            float R(float min, float max) => min + (float)rng.NextDouble() * (max - min);
            var surround = GameObject.Find("WorldBackdrop/" + SurroundName);
            if (!surround) return 0;
            var parent = new GameObject("SurroundDecor").transform;
            parent.SetParent(surround.transform, false);
            var placed = new List<Vector3>();
            for (var x = -PlayEdgeX - 45f; x <= PlayEdgeX + 45f; x += 4.2f)
            for (var z = SurroundStartZ + 4f; z <= PlayEndZ + 32f; z += 4.2f)
            {
                var px = x + R(-1.6f, 1.6f);
                var pz = z + R(-1.6f, 1.6f);
                if (FloorAt(px, pz).HasValue) continue;
                var d = OutsideDistance(px, pz);
                if (d < 2f || d > 32f || Mathf.Abs(px) < 43f && pz < PlayEndZ) continue;
                if (Mathf.PerlinNoise(px * 0.08f + 61f, pz * 0.08f + 13f) < 0.33f) continue;
                if (rng.NextDouble() < d / 45f) continue;
                var y = SurroundHeight(px, pz);
                if (y > BankTop - 2f) continue;
                var point = new Vector3(px, y, pz);
                var roll = rng.NextDouble();
                var pick = roll < 0.45 ? rng.Next(0, 3) : roll < 0.75 ? 8 : 3;
                if (pick == 8 && d > 10f) pick = rng.Next(0, 3);
                if (pick == 3 && rng.NextDouble() < 0.5) pick = rng.Next(0, 3);
                Place(prefabs[pick], Pool[pick], parent, point, Vector3.up, placed, null, rng);
            }
            foreach (var collider in parent.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            Debug.Log($"REEFDECOR surround placed {placed.Count}");
            return placed.Count;
        }

        static bool Place(GameObject prefab, (string prefab, float weight, Vector2 scale) entry, Transform parent, Vector3 point, Vector3 normal, List<Vector3> placed, List<Vector3> occupied, System.Random rng)
        {
            if (!prefab) return false;
            float R(float min, float max) => min + (float)rng.NextDouble() * (max - min);
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            item.name = $"{entry.prefab}_{placed.Count:000}";
            var tilt = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, normal, 0.6f));
            item.transform.SetPositionAndRotation(point - normal * 0.05f, tilt * Quaternion.Euler(0f, R(0f, 360f), 0f));
            var s = R(entry.scale.x, entry.scale.y);
            item.transform.localScale = Vector3.Scale(item.transform.localScale, new Vector3(s, s * R(0.85f, 1.15f), s));
            placed.Add(point);
            occupied?.Add(point);
            return true;
        }

        static int ExtraPick(System.Random rng)
        {
            var roll = rng.NextDouble();
            if (roll < 0.25) return 3;
            if (roll < 0.5) return 8;
            if (roll < 0.8) return rng.Next(0, 3);
            return 4 + rng.Next(4);
        }

        static int Pick(System.Random rng)
        {
            var sum = Pool.Sum(p => p.weight);
            var roll = (float)rng.NextDouble() * sum;
            for (var i = 0; i < Pool.Length; i++)
            {
                roll -= Pool[i].weight;
                if (roll <= 0f) return i;
            }
            return Pool.Length - 1;
        }
    }
}
