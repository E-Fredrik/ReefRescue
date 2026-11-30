using System;
using System.Collections.Generic;
using System.Linq;
using ReefRescue.Reef;
using ReefRescue.TrashBeach;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ReefRescue.Editor
{
    public static class ReefEnvironmentArt
    {
        const string ReefPath = "Assets/_Game/Reef";
        const string ShelfName = "SM_ReefTerrace";
        const string GardenRootName = "Reef Gardens";

        static readonly Vector2[] LagoonGardens =
        {
            new(-5.5f, 34f), new(8f, 34f), new(-11f, 51.7f), new(7f, 46.5f),
            new(11f, 52.8f), new(-10f, 60.7f), new(15f, 66f),
        };

        static readonly Vector2[] GardenShelves =
        {
            new(-14f, 120f), new(13f, 128f), new(-10f, 139f), new(18f, 146f),
            new(-17f, 156f), new(8f, 165f),
        };

        static readonly Vector2[] DropOffShelves =
        {
            new(-15f, 208f), new(15f, 215f), new(-9f, 228f), new(20f, 236f),
            new(-18f, 247f),
        };

        static readonly Vector2[] GrassSkirts =
        {
            new(-2.4f, -1.5f), new(-2.1f, 1.0f), new(0.15f, -1.7f),
            new(2.6f, 1.2f), new(1.2f, 2.1f),
        };

        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            var lagoon = GameObject.Find("P_Zone1_Reef");
            if (!lagoon || scene.path != "Assets/Scenes/Main.unity") return;

            var shelf = AssetDatabase.LoadAssetAtPath<GameObject>($"{ReefPath}/Models/{ShelfName}.fbx");
            var grass = AssetDatabase.LoadAssetAtPath<GameObject>($"{ReefPath}/Prefabs/P_SeaGrass.prefab");
            var kelp = AssetDatabase.LoadAssetAtPath<GameObject>($"{ReefPath}/Prefabs/P_Kelp.prefab");
            if (!shelf || !grass || !kelp) throw new InvalidOperationException("The reef garden models must be imported before arranging the bay.");

            var shelfMaterial = ShelfMaterial();
            var root = GameObject.Find(GardenRootName) ?? new GameObject(GardenRootName);
            var kelpHeight = KelpHeight(kelp);
            var clearance = UnityEngine.Object.FindObjectsByType<TrashItem>(FindObjectsInactive.Include)
                .Where(item => item.gameObject.scene == scene).Select(item => item.transform.position)
                .Concat(UnityEngine.Object.FindObjectsByType<PlantingSpot>(FindObjectsInactive.Include)
                    .Where(spot => spot.gameObject.scene == scene).Select(spot => spot.transform.position)).ToArray();

            Physics.SyncTransforms();
            var lagoonRocks = BuildGardens(root.transform, "Lagoon", LagoonGardens, shelf, grass, shelfMaterial, clearance, 1f);
            var gardenRocks = BuildGardens(root.transform, "Coral Garden", GardenShelves, shelf, grass, shelfMaterial, clearance, 1.17f);
            var dropOffRocks = BuildGardens(root.transform, "Drop-Off", DropOffShelves, shelf, grass, shelfMaterial, clearance, 1.05f);

            ArrangeKelp(lagoon, lagoonRocks, kelpHeight, .93f, clearance);
            ArrangeKelp(GameObject.Find("P_Zone2_Garden"), gardenRocks, kelpHeight, 1.06f, clearance);
            ArrangeKelp(GameObject.Find("P_Zone3_DropOff"), dropOffRocks, kelpHeight, .79f, clearance);
            Physics.SyncTransforms();
            ArrangeLagoonCorals(lagoonRocks);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static Material ShelfMaterial()
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ReefPath}/Textures/T_ReefTerrace_BaseColor.png");
            var path = $"{ReefPath}/Materials/M_ReefTerrace.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader || !texture) throw new InvalidOperationException("Reef terrace requires URP Lit and its baked base colour.");

            material = new Material(shader) { name = "M_ReefTerrace" };
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", .16f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static (Vector3 Center, MeshCollider Terrace)[] BuildGardens(Transform parent, string zone, Vector2[] locations, GameObject shelf,
            GameObject grass, Material material, Vector3[] clearance, float size)
        {
            var group = Child(parent, zone).transform;
            var centers = new List<(Vector3, MeshCollider)>();
            for (var i = 0; i < locations.Length; i++)
            {
                var requested = locations[i];
                var name = $"Terrace {i + 1}";
                var terraceRoot = Child(group, name);
                var direction = Mathf.Sign(requested.x);
                if (!TryGardenLocation(requested, direction, clearance, out var floor))
                {
                    terraceRoot.SetActive(false);
                    continue;
                }
                terraceRoot.SetActive(true);
                terraceRoot.transform.position = floor.point;

                var scale = size * (.84f + i % 3 * .13f);
                var rotation = Quaternion.Euler(0f, 19f * i - 17f * direction, 0f);
                var rock = PlacePrefab(terraceRoot.transform, "Reef Shelf", shelf, floor.point - Vector3.up * .13f,
                    rotation, new Vector3(scale * 1.56f, size * 1.55f, scale * 1.35f));
                var filter = rock.GetComponentInChildren<MeshFilter>();
                ApplyStoneMaterial(filter, material);
                var collider = filter.GetComponent<MeshCollider>();
                if (!collider) collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                centers.Add((floor.point, collider));

                for (var j = 0; j < 5; j++)
                {
                    var angle = (.15f + j * .37f + i * .71f) * Mathf.PI;
                    var distance = 2.6f + j * .29f;
                    var offset = rotation * new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance * .79f);
                    var point = floor.point + offset;
                    var rubbleName = $"Rubble {j + 1}";
                    if (!TryFloor(point.x, point.z, out var rubbleFloor) || !Clear(rubbleFloor.point, clearance, 1.1f))
                    {
                        var previous = terraceRoot.transform.Find(rubbleName);
                        if (previous) previous.gameObject.SetActive(false);
                        continue;
                    }

                    var rubbleScale = scale * (.19f + (4 - j) * .038f);
                    var rubble = PlacePrefab(terraceRoot.transform, rubbleName, shelf, rubbleFloor.point - Vector3.up * .03f,
                        Quaternion.Euler(0f, i * 59f - j * 107f, 0f), new Vector3(rubbleScale, rubbleScale * 1.45f, rubbleScale));
                    ApplyStoneMaterial(rubble.GetComponentInChildren<MeshFilter>(), material);
                }

                for (var j = 0; j < GrassSkirts.Length; j++)
                {
                    var offset = GrassSkirts[(j + i) % GrassSkirts.Length];
                    var position = floor.point + rotation * new Vector3(offset.x * scale, 0f, offset.y * scale);
                    var grassName = $"Seagrass {j + 1}";
                    var previous = terraceRoot.transform.Find(grassName);
                    if (!TryFloor(position.x, position.z, out var grassFloor) || !Clear(grassFloor.point, clearance, 1.3f))
                    {
                        if (previous) previous.gameObject.SetActive(false);
                        continue;
                    }

                    var grassSize = .63f + ((i + 2 * j) % 4) * .16f;
                    PlacePrefab(terraceRoot.transform, grassName, grass, grassFloor.point - Vector3.up * .025f,
                        Quaternion.Euler(0f, j * 91f + i * 37f, 0f), new Vector3(grassSize * 1.4f, grassSize, grassSize));
                }
            }
            return centers.ToArray();
        }

        static bool TryGardenLocation(Vector2 origin, float direction, Vector3[] clearance, out RaycastHit hit)
        {
            for (var step = 0; step < 5; step++)
            {
                var x = origin.x + step * direction * 1.5f;
                var z = origin.y + (step % 2 == 0 ? 0f : 1.25f);
                if (TryFloor(x, z, out hit) && hit.normal.y >= .79f && Clear(hit.point, clearance, 3.7f)) return true;
            }
            hit = default;
            return false;
        }

        static void ApplyStoneMaterial(MeshFilter filter, Material material)
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }

        static void ArrangeKelp(GameObject zone, (Vector3 Center, MeshCollider Terrace)[] centers, float kelpHeight, float height, Vector3[] clearance)
        {
            if (!zone || centers.Length == 0) return;
            var forest = zone.transform.Find("KelpForests");
            if (!forest) return;

            for (var i = 0; i < forest.childCount; i++)
            {
                var plant = forest.GetChild(i);
                var stagger = i / centers.Length;
                var center = centers[i % centers.Length].Center;
                var direction = Mathf.Sign(center.x);
                var offset = new Vector3(direction * (1.7f + stagger * .54f), 0f, (stagger % 2 == 0 ? 1f : -1f) * (.65f + stagger * .5f));
                var position = center + offset;
                var foundGround = TryFloor(position.x, position.z, out var ground);
                var visible = stagger < 4 && foundGround && Clear(ground.point, clearance, 1.6f);
                plant.gameObject.SetActive(visible);
                PrefabUtility.RecordPrefabInstancePropertyModifications(plant.gameObject);
                if (!visible) continue;

                plant.SetPositionAndRotation(ground.point - Vector3.up * .045f, Quaternion.Euler(0f, 137.5f * i, 0f));
                var targetHeight = height * (1.38f + stagger * .57f + (i % 4) * .24f);
                var spread = .75f + (i % 3) * .10f;
                plant.localScale = new Vector3(spread, targetHeight / kelpHeight, spread);
                PrefabUtility.RecordPrefabInstancePropertyModifications(plant);
            }
        }

        static void ArrangeLagoonCorals((Vector3 Center, MeshCollider Terrace)[] centers)
        {
            var corals = GameObject.Find("Corals");
            if (!corals || centers.Length == 0) return;

            var i = 0;
            foreach (Transform coral in corals.transform)
            {
                var garden = centers[i % centers.Length];
                var tier = i / centers.Length;
                var origin = new Vector3(tier == 0 ? -.48f : 1.2f, 2.4f, tier * .2f - .15f);
                var terrace = garden.Terrace.transform;
                var ray = new Ray(terrace.TransformPoint(origin), Vector3.down);
                i++;
                if (!garden.Terrace.Raycast(ray, out var hit, 5f)) continue;

                coral.SetPositionAndRotation(hit.point - Vector3.up * .05f, Quaternion.Euler(0f, 137.5f * i, 0f));
                PrefabUtility.RecordPrefabInstancePropertyModifications(coral);
            }
        }

        static bool TryFloor(float x, float z, out RaycastHit closest)
        {
            closest = default;
            var distance = 44f;
            var origin = new Vector3(x, 1f, z);
            foreach (var hit in Physics.RaycastAll(origin, Vector3.down, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= distance || !IsSeabed(hit.transform)) continue;
                closest = hit;
                distance = hit.distance;
            }
            return closest.collider;
        }

        static bool IsSeabed(Transform part)
        {
            for (var node = part; node; node = node.parent)
            {
                var name = node.name;
                if (name.StartsWith("P_Seabed_", StringComparison.Ordinal) ||
                    name.StartsWith("SeabedFlank_", StringComparison.Ordinal) ||
                    name.StartsWith("Zone1To2Slope", StringComparison.Ordinal) ||
                    name.StartsWith("Zone2To3DropOff", StringComparison.Ordinal) ||
                    name == "LagoonFloor" || name == "Slope")
                    return true;
            }
            return false;
        }

        static bool Clear(Vector3 point, Vector3[] occupied, float radius)
        {
            var squaredDistance = radius * radius;
            foreach (var item in occupied)
            {
                var delta = item - point;
                if (delta.x * delta.x + delta.z * delta.z < squaredDistance && Mathf.Abs(delta.y) < 2.5f)
                    return false;
            }
            return true;
        }

        static float KelpHeight(GameObject prefab)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var height = instance.GetComponentsInChildren<Renderer>()
                .Select(renderer => renderer.bounds.size.y).DefaultIfEmpty(1f).Max();
            UnityEngine.Object.DestroyImmediate(instance);
            return Mathf.Max(.4f, height);
        }

        static GameObject Child(Transform parent, string name)
        {
            var previous = parent.Find(name);
            if (previous) return previous.gameObject;
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        static GameObject PlacePrefab(Transform parent, string name, GameObject prefab, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var previous = parent.Find(name);
            var instance = previous ? previous.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.SetActive(true);
            instance.transform.SetPositionAndRotation(pos, rot);
            instance.transform.localScale = scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            return instance;
        }
    }
}
