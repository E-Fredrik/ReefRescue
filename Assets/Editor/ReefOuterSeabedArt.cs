using System.Collections.Generic;
using System.Linq;
using ReefRescue.Core;
using ReefRescue.Reef;
using ReefRescue.TrashBeach;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ReefRescue.Editor
{
    public static class ReefOuterSeabedArt
    {
        const string MainScene = "Assets/Scenes/Main.unity";
        const string PrefabFolder = "Assets/_Game/Reef/Prefabs";
        const string RootName = "OuterSeabed";
        const float HalfWidth = 40f;
        const float Spacing = 2.6f;
        const float ClearOfExisting = 3.2f;
        const float ClearOfGameplay = 3.5f;

        static readonly (string prefab, float weight, Vector2 scale)[] Pool =
        {
            ("P_Rock_A", 1.0f, new Vector2(0.6f, 1.7f)),
            ("P_Rock_B", 1.0f, new Vector2(0.6f, 1.6f)),
            ("P_Rock_C", 1.0f, new Vector2(0.5f, 1.5f)),
            ("P_SeaGrass", 2.6f, new Vector2(0.8f, 1.4f)),
            ("P_Coral_Brain", 0.9f, new Vector2(0.7f, 1.3f)),
            ("P_Coral_Branching", 0.9f, new Vector2(0.7f, 1.3f)),
            ("P_Coral_Fan", 0.8f, new Vector2(0.7f, 1.25f)),
            ("P_Coral_Table", 0.7f, new Vector2(0.7f, 1.2f)),
            ("P_Kelp", 0.9f, new Vector2(0.8f, 1.35f)),
        };

        static readonly (ZoneId zone, float zMin, float zMax)[] Areas =
        {
            (ZoneId.Lagoon, 22f, 82f),
            (ZoneId.CoralGarden, 118f, 172f),
            (ZoneId.DropOff, 207f, 266f),
        };

        [MenuItem("Reef Rescue/Decorate Outer Seabed")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(MainScene);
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
                    if (cluster < 0.36f || rng.NextDouble() > Mathf.InverseLerp(0.36f, 0.7f, cluster) + 0.3f) continue;
                    if (!Physics.Raycast(new Vector3(p.x, 5f, p.z), Vector3.down, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.normal.y < 0.93f || hit.point.y > -3f) continue;
                    if (hit.collider.GetComponentInParent<TrashItem>()) continue;
                    p = hit.point;
                    if (occupied.Any(o => (o - p).sqrMagnitude < ClearOfExisting * ClearOfExisting)) continue;
                    if (gameplay.Any(o => (o - p).sqrMagnitude < ClearOfGameplay * ClearOfGameplay)) continue;
                    if (placed.Any(o => (o - p).sqrMagnitude < 2.2f * 2.2f)) continue;

                    var pick = Pick(rng);
                    if (!Place(prefabs[pick], Pool[pick], parent, hit, placed, occupied, rng)) continue;
                    var extras = rng.Next(0, 4);
                    for (var e = 0; e < extras; e++)
                    {
                        var angle = R(0f, Mathf.PI * 2f);
                        var near = p + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * R(1.1f, 2.0f);
                        if (!Physics.Raycast(new Vector3(near.x, p.y + 4f, near.z), Vector3.down, out var nearHit, 10f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        if (nearHit.normal.y < 0.93f || nearHit.collider.GetComponentInParent<TrashItem>()) continue;
                        if (gameplay.Any(o => (o - nearHit.point).sqrMagnitude < ClearOfGameplay * ClearOfGameplay)) continue;
                        var small = rng.NextDouble() < 0.6 ? 3 : 4 + rng.Next(4);
                        Place(prefabs[small], Pool[small], parent, nearHit, placed, null, rng);
                    }
                }
                total += placed.Count;
                Debug.Log($"REEFDECOR {zoneId} placed {placed.Count}");
            }

            var sand = GameObject.Find("SM_BeachSand");
            var seabedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_SeabedBlend.mat");
            if (sand && seabedMaterial && sand.TryGetComponent<MeshRenderer>(out var sandRenderer))
            {
                sandRenderer.sharedMaterial = seabedMaterial;
                Debug.Log("REEFDECOR beach sand now uses " + seabedMaterial.name);
            }

            Debug.Log($"REEFDECOR total {total}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static bool Place(GameObject prefab, (string prefab, float weight, Vector2 scale) entry, Transform parent, RaycastHit hit, List<Vector3> placed, List<Vector3> occupied, System.Random rng)
        {
            if (!prefab) return false;
            float R(float min, float max) => min + (float)rng.NextDouble() * (max - min);
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            item.name = $"{entry.prefab}_{placed.Count:000}";
            var tilt = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, hit.normal, 0.6f));
            item.transform.SetPositionAndRotation(hit.point - hit.normal * 0.05f, tilt * Quaternion.Euler(0f, R(0f, 360f), 0f));
            var s = R(entry.scale.x, entry.scale.y);
            item.transform.localScale = Vector3.Scale(item.transform.localScale, new Vector3(s, s * R(0.85f, 1.15f), s));
            placed.Add(hit.point);
            occupied?.Add(hit.point);
            return true;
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
