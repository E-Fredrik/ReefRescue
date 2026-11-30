using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ReefRescue.Editor
{
    public static class BeachEnvironmentArt
    {
        const string MainScene = "Assets/Scenes/Main.unity";
        const string Area = "Assets/_Game/TrashBeach";
        const string GroupName = "HarborWaterfront";

        static readonly (string model, string landmark, float x, float z, float yaw, float scale, bool solid)[] Placements =
        {
            ("HarborMarket", "Beach Market", -24.5f, -22.2f, -13f, 1f, true),
            ("HarborSkiffYard", "Dock Skiff Repair Yard", -10.1f, -2.55f, -24f, 1.0f, true),
            ("HarborNetRack", "Dock Net Mending", -14f, -4.4f, 22f, 1.06f, true),
            ("HarborNetRack", "West Shore Fishing Gear", -31.6f, -8.2f, -46f, 0.8f, true),
            ("HarborClinicShelter", "Clinic Shade", -0.7f, -28.9f, 7f, 1f, true),
            ("HarborDuneGarden", "Market Planting", -29.6f, -18.2f, -39f, 1.27f, false),
            ("HarborDuneGarden", "Market Path Planting", -21.4f, -17.5f, 20f, 0.86f, false),
            ("HarborDuneGarden", "West Dune Planting", -29.2f, -4.1f, -21f, 1.16f, false),
            ("HarborDuneGarden", "Clinic Planting", 0.1f, -25.8f, 16f, 0.81f, false),
            ("HarborDuneGarden", "Clinic Garden Edge", 10.3f, -29.6f, 65f, 1.12f, false),
            ("HarborDuneGarden", "Shack Planting", 19.7f, -14.4f, 127f, 0.95f, false),
            ("HarborDuneGarden", "Dock Garden Edge", 24.5f, -5.4f, 5f, 1.25f, false),
            ("HarborDuneGarden", "East Dune Planting", 29.7f, -10.4f, -24f, 1.42f, false),
        };

        public static void Apply() => Apply(SceneManager.GetActiveScene());

        public static void Apply(Scene scene)
        {
            if (scene.path != MainScene)
                throw new InvalidOperationException($"Open {MainScene} before dressing the waterfront.");

            var roots = scene.GetRootGameObjects();
            var backdrop = roots.First(root => root.name == "WorldBackdrop");
            var beachColliders = roots
                .SelectMany(root => root.GetComponentsInChildren<Collider>(false))
                .Where(collider => collider.enabled && IsBeachGround(collider.transform))
                .ToArray();
            Physics.SyncTransforms();
            var material = LoadMaterial();
            var placements = Placements.Select(placement =>
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Area}/Models/SM_{placement.model}.fbx");
                if (!model) throw new InvalidOperationException($"Missing Blender export SM_{placement.model}.fbx.");
                var y = BeachGroundY(beachColliders, placement.x, placement.z);
                return (model, placement.landmark, position: new Vector3(placement.x, y - 0.02f, placement.z), placement.yaw, placement.scale, placement.solid);
            }).ToArray();

            var previous = backdrop.transform.Find(GroupName);
            if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var group = new GameObject(GroupName);
            group.transform.SetParent(backdrop.transform, false);

            foreach (var placement in placements)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(placement.model, group.transform);
                instance.name = placement.landmark;
                instance.transform.SetPositionAndRotation(placement.position, Quaternion.Euler(0f, placement.yaw, 0f));
                instance.transform.localScale = Vector3.one * placement.scale;

                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterial = material;
                if (placement.solid)
                    foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
                        filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Placed {placements.Length} waterfront landmarks.");
        }

        static bool IsBeachGround(Transform target) => target.name == "SM_BeachSand" || target.name == "Beach";

        static float BeachGroundY(Collider[] sand, float x, float z)
        {
            var ray = new Ray(new Vector3(x, 12f, z), Vector3.down);
            var height = float.NegativeInfinity;
            foreach (var collider in sand)
                if (collider.Raycast(ray, out var hit, 20f)) height = Mathf.Max(height, hit.point.y);
            if (height < 0f) throw new InvalidOperationException($"No dry beach surface at ({x}, {z}).");
            return height;
        }

        static Material LoadMaterial()
        {
            const string path = Area + "/Materials/M_HarborWaterfront.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Area}/Textures/T_HarborWaterfront_BaseColor.png");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!atlas || !shader) throw new InvalidOperationException("Waterfront palette or URP Lit shader missing.");
            material = new Material(shader) { name = "M_HarborWaterfront" };
            material.SetTexture("_BaseMap", atlas);
            material.SetFloat("_Smoothness", 0.16f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
