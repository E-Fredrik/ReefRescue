using System;
using System.Linq;
using ReefRescue.Reef;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ReefRescue.Editor
{
    public static class CityEnvironmentArt
    {
        const string ModelFolder = "Assets/_Game/Reef/Models";
        const string TreeFolder = "Assets/_Game/TrashBeach/Prefabs";
        const string CoastMaterialPath = "Assets/_Game/Reef/Materials/World/M_PelangiCoast.mat";

        enum Building { Shop, Civic, Warehouse, Courtyard, Veranda }

        static readonly string[] BuildingModels =
        {
            "SM_PelangiShophouses",
            "SM_PelangiCivicBlocks",
            "SM_PelangiHarborWarehouses",
            "SM_PelangiCourtyardHouse",
            "SM_PelangiVerandaHouse"
        };

        static readonly (string name, (Building kind, float x, float z, float yaw, float width, float height)[] lots)[] Districts =
        {
            ("FishingYards", new[]
            {
                (Building.Warehouse, -94f, -53f, 6f, 1.10f, 1.00f),
                (Building.Warehouse, -73f, -60f, -6f, .87f, .92f),
                (Building.Courtyard, -94f, -68f, 19f, 1.25f, .95f),
                (Building.Shop, -82f, -75f, 1f, .86f, .93f),
                (Building.Warehouse, -75f, -99f, 0f, 1.03f, .92f),
                (Building.Veranda, -99f, -83f, 22f, 1.30f, 1.06f),
                (Building.Courtyard, -106f, -91f, 9f, 1.04f, 1.10f),
                (Building.Veranda, -96f, -97f, -14f, 1.04f, .95f),
            }),
            ("MarketLanes", new[]
            {
                (Building.Shop, -46f, -56f, 5f, 1.00f, 1.00f),
                (Building.Shop, -36f, -64f, -7f, .88f, .86f),
                (Building.Courtyard, -51f, -62f, -82f, 1.05f, .97f),
                (Building.Shop, -46f, -76f, 15f, .90f, 1.09f),
                (Building.Civic, -35f, -94f, -8f, 1.00f, 1.02f),
                (Building.Courtyard, -49f, -96f, 6f, .94f, 1.15f),
                (Building.Veranda, -39f, -113f, -12f, 1.15f, .96f),
            }),
            ("CivicSquare", new[]
            {
                (Building.Courtyard, -14f, -69f, 18f, 1.10f, 1.15f),
                (Building.Veranda, 16f, -68f, -22f, 1.10f, 1.20f),
                (Building.Shop, -12f, -76f, -4f, .92f, 1.14f),
                (Building.Civic, 15f, -82f, 9f, .99f, .98f),
                (Building.Civic, -11f, -94f, -12f, 1.10f, 1.18f),
                (Building.Courtyard, 16f, -96f, 9f, 1.22f, 1.12f),
                (Building.Veranda, 2f, -113f, -12f, 1.10f, .93f),
                (Building.Courtyard, 13f, -112f, -7f, 1.16f, .88f),
            }),
            ("HillsideQuarter", new[]
            {
                (Building.Shop, 43f, -62f, -8f, 1.00f, 1.07f),
                (Building.Veranda, 53f, -65f, -10f, 1.14f, 1.25f),
                (Building.Civic, 38f, -70f, 4f, .98f, 1.17f),
                (Building.Courtyard, 40f, -77f, 8f, 1.08f, 1.13f),
                (Building.Civic, 48f, -94f, -9f, .97f, 1.30f),
                (Building.Veranda, 36f, -93f, 8f, 1.19f, 1.03f),
                (Building.Courtyard, 42f, -106f, -23f, 1.18f, .98f),
                (Building.Courtyard, 55f, -112f, 3f, 1.01f, 1.13f),
            }),
            ("EastGardens", new[]
            {
                (Building.Veranda, 74f, -54f, -7f, 1.16f, 1.04f),
                (Building.Courtyard, 86f, -57f, 10f, 1.22f, 1.16f),
                (Building.Veranda, 98f, -55f, -12f, 1.35f, .93f),
                (Building.Shop, 80f, -69f, -9f, .90f, .80f),
                (Building.Courtyard, 96f, -67f, 15f, 1.22f, .88f),
                (Building.Warehouse, 94f, -90f, 0f, .87f, .85f),
                (Building.Civic, 75f, -98f, 11f, .89f, .81f),
                (Building.Veranda, 101f, -107f, 15f, 1.20f, 1.03f),
            }),
        };

        [MenuItem("Reef Rescue/Apply Town and Mountain Art")]
        public static void ApplyToMain()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            Apply(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Unable to save {scene.path}");
        }

        public static void Apply(Scene scene)
        {
            var backdrop = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "WorldBackdrop");
            if (!backdrop) throw new InvalidOperationException($"WorldBackdrop is missing from {scene.path}");

            var town = backdrop.transform.Find("CoastalTownAndHills");
            var mountains = backdrop.transform.Find("MountainBackdrop");
            if (!town || !mountains) throw new InvalidOperationException("Town or mountain backdrop is missing");
            var skyline = town.Find("TownSkyline");
            if (!skyline) throw new InvalidOperationException("TownSkyline is missing");

            var material = Load<Material>(CoastMaterialPath);
            var models = BuildingModels.Select(LoadModel).ToArray();
            var hall = LoadModel("SM_PelangiClockHall");
            var street = LoadModel("SM_PelangiStreet");
            var paving = LoadModel("SM_PelangiPaving");
            var almond = Load<GameObject>($"{TreeFolder}/P_BeachAlmondTree.prefab");
            var palm = Load<GameObject>($"{TreeFolder}/P_BeachPalmLeaning.prefab");
            var mountainMaterial = Load<Material>("Assets/_Game/Reef/Materials/World/M_PelangiMountain.mat");
            var escarpment = LoadModel("SM_PelangiEscarpment");
            var distantRange = LoadModel("SM_PelangiDistantRange");
            var headland = LoadModel("SM_PelangiHeadland");
            var escarpmentCanopy = LoadModel("SM_PelangiEscarpmentCanopy");
            var headlandCanopy = LoadModel("SM_PelangiHeadlandCanopy");

            RemovePreviousTown(town);
            RemovePreviousTown(skyline);
            var districts = MakeRoot("TownDistricts", skyline);
            foreach (var (name, lots) in Districts)
            {
                var district = MakeRoot(name, districts);
                for (var i = 0; i < lots.Length; i++)
                {
                    var (kind, x, z, yaw, width, height) = lots[i];
                    DropAtlasModel(models[(int)kind], $"Building_{i + 1:00}", district, x, z, yaw,
                        new Vector3(width, height, width), material);
                }
            }

            var square = districts.Find("CivicSquare");
            DropAtlasModel(hall, "PelangiClockHall", square, 1.5f, -65.5f, -4f, new Vector3(1.20f, 1.16f, 1.15f), material);

            var paved = MakeRoot("TownStreets", skyline);
            foreach (var (x, length, width) in new[] { (-59f, 59f, 6.7f), (-24f, 47f, 5.1f), (26f, 57f, 6.1f), (62f, 54f, 5.0f) })
                DropAtlasModel(street, $"ConnectingStreet_{x}", paved, x, -46.75f - length / 2f, 0f,
                    new Vector3(width, 1f, length), material);

            DropAtlasModel(street, "MarketCrossStreet", paved, -57f, -84.5f, 0f, new Vector3(71f, .82f, 5.3f), material);
            DropAtlasModel(street, "GardenCrossStreet", paved, 68f, -81.5f, 0f, new Vector3(84f, .82f, 5.3f), material);
            DropAtlasModel(paving, "ClockHallSquare", paved, 1.5f, -52.8f, 0f, new Vector3(31f, 1.06f, 14f), material);
            DropAtlasModel(paving, "MarketCourt", paved, -38f, -49.8f, 0f, new Vector3(20f, 1f, 9.6f), material);
            DropAtlasModel(paving, "GardenCourt", paved, 87f, -48.5f, 0f, new Vector3(22f, 1f, 6f), material);
            DropAtlasModel(paving, "ClockHallForecourt", paved, 1.5f, -59.8f, 0f, new Vector3(14f, .84f, 7f), material);
            DropAtlasModel(paving, "MarketLane", paved, -24.5f, -87f, 0f, new Vector3(12f, .92f, 6f), material);
            DropAtlasModel(paving, "HillsideCourt", paved, 28f, -103f, -7f, new Vector3(12.5f, .93f, 11f), material);
            DropAtlasModel(paving, "FishingCooperativeYard", paved, -82f, -51.5f, -3f, new Vector3(20f, .97f, 9f), material);
            DropAtlasModel(street, "CivicCrossStreet", paved, 1f, -86.1f, 3f, new Vector3(53f, .75f, 4.6f), material);
            DropAtlasModel(street, "HillsideStreet", paved, 43f, -104.1f, 4f, new Vector3(32f, .78f, 3.8f), material);

            var trees = MakeRoot("TownTrees", skyline);
            var rng = new System.Random(642);
            foreach (var (x, z, count) in new[]
            {
                (-104f,-47.5f,4), (-62f,-40f,4), (-47f,-46.5f,3), (-31f,-40f,3),
                (-17f,-56f,2), (19f,-57f,2), (24f,-40f,4), (46f,-46.5f,3),
                (67f,-44f,3), (104f,-52f,3), (-61f,-103f,5), (-17f,-109f,4),
                (22f,-118f,5), (63f,-111f,5), (91f,-115f,5),
            })
            {
                for (var i = 0; i < count; i++)
                {
                    var angle = (i + (float)rng.NextDouble() * .5f) * Mathf.PI * 2f / count;
                    var radius = i == 0 ? .8f : Mathf.Lerp(2.8f, 5.8f, (float)rng.NextDouble());
                    var scale = Mathf.Lerp(.75f, 1.36f, (float)rng.NextDouble());
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(i % 4 == 2 ? palm : almond, trees);
                    instance.transform.SetLocalPositionAndRotation(
                        new Vector3(x + Mathf.Cos(angle) * radius, .5f, z + Mathf.Sin(angle) * radius),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                    instance.transform.localScale *= scale;
                }
            }

            for (var i = mountains.childCount - 1; i >= 0; i--)
            {
                var child = mountains.GetChild(i);
                if (child.name.StartsWith("BackdropMountain_", StringComparison.Ordinal) ||
                    child.name == "HeadlandMountain_00" || child.name == "HeadlandMountain_05" ||
                    child.name == "RidgeLandscape")
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            var ridgeLandscape = MakeRoot("RidgeLandscape", mountains);
            var front = new Vector3(-3f, -.8f, -178f);
            var rear = new Vector3(21f, -.8f, -251f);
            var west = new Vector3(-105f, -.55f, -10f);
            var east = new Vector3(108f, -.55f, -6f);
            var eastScale = new Vector3(1.10f, 1.16f, .94f);
            DropModel(escarpment, "InlandEscarpment", ridgeLandscape, front, 0f, Vector3.one, mountainMaterial);
            DropModel(distantRange, "DistantRange", ridgeLandscape, rear, -3f, new Vector3(1f, 1.32f, 1f), mountainMaterial);
            DropModel(distantRange, "EasternShoulder", ridgeLandscape, new Vector3(181f, -.7f, -243f), 9f,
                new Vector3(.81f, .58f, 1.06f), mountainMaterial);
            DropModel(escarpmentCanopy, "InlandForest", ridgeLandscape, front, 0f, Vector3.one, material);
            DropModel(headland, "WestHeadland", ridgeLandscape, west, -13f, Vector3.one, mountainMaterial);
            DropModel(headlandCanopy, "WestHeadlandForest", ridgeLandscape, west, -13f, Vector3.one, material);
            DropModel(headland, "EastHeadland", ridgeLandscape, east, 167f, eastScale, mountainMaterial);
            DropModel(headlandCanopy, "EastHeadlandForest", ridgeLandscape, east, 167f, eastScale, material);
            RegisterAboveWaterRoots(scene, skyline, mountains, backdrop.transform.Find("Boats"),
                backdrop.transform.Find("SkyClouds"), backdrop.transform.Find("BirdFlocks"));

            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void RemovePreviousTown(Transform town)
        {
            for (var i = town.childCount - 1; i >= 0; i--)
            {
                var child = town.GetChild(i);
                var name = child.name;
                if (name.StartsWith("CityRow", StringComparison.Ordinal) ||
                    name.StartsWith("TownTree_", StringComparison.Ordinal) ||
                    name == "TownDistricts" || name == "TownStreets" || name == "TownTrees")
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        static void RegisterAboveWaterRoots(Scene scene, params Transform[] roots)
        {
            var fog = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<UnderwaterFog>(true))
                .FirstOrDefault();
            if (!fog) return;

            var serialized = new SerializedObject(fog);
            var entries = serialized.FindProperty("hideWhenUnderwater");
            for (var i = entries.arraySize - 1; i >= 0; i--)
            {
                if (entries.GetArrayElementAtIndex(i).objectReferenceValue) continue;
                entries.GetArrayElementAtIndex(i).objectReferenceValue = null;
                entries.DeleteArrayElementAtIndex(i);
            }

            foreach (var root in roots)
            {
                if (!root) continue;
                var exists = false;
                for (var i = 0; i < entries.arraySize; i++)
                    exists |= entries.GetArrayElementAtIndex(i).objectReferenceValue == root.gameObject;
                if (exists) continue;
                var index = entries.arraySize;
                entries.arraySize++;
                entries.GetArrayElementAtIndex(index).objectReferenceValue = root.gameObject;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void DropAtlasModel(GameObject model, string name, Transform parent, float x, float z, float yaw, Vector3 scale, Material material) =>
            DropModel(model, name, parent, new Vector3(x, .5f, z), yaw, scale, material);

        static void DropModel(GameObject model, string name, Transform parent, Vector3 position, float yaw, Vector3 scale, Material material)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            instance.name = name;
            instance.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            instance.transform.localScale = scale;
            BoatAndWorldBuilder.ApplyMaterialRecursive(instance, material);
        }

        static Transform MakeRoot(string name, Transform parent)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            return root;
        }

        static GameObject LoadModel(string name) => Load<GameObject>($"{ModelFolder}/{name}.fbx");

        static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException($"Missing environment asset {path}");
            return asset;
        }
    }
}
