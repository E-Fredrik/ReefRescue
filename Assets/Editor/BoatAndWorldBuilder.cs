using System;
using System.Collections.Generic;
using ReefRescue.Player;
using ReefRescue.Reef;
using ReefRescue.TrashBeach;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ReefRescue.Editor
{
    public static class BoatAndWorldBuilder
    {
        const string MainScenePath = "Assets/Scenes/Main.unity";
        const string WaterMeshPath = "Assets/_Game/Reef/Meshes/SM_WaterSurface.asset";
        const string WaterPrefabPath = "Assets/_Game/Reef/Prefabs/P_WaterSurface.prefab";
        const string WaterMatPath = "Assets/_Game/Reef/Materials/M_WaterSurface.mat";

        const string FerryPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_FerryBoat.prefab";
        const string FishingBoatPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_FishingBoat.prefab";
        const string SailboatPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_BaySailboat.prefab";
        const string DinghyPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_LagoonDinghy.prefab";
        const string SpeedboatPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_BaySpeedboat.prefab";
        const string JetSkiPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_BayJetSki.prefab";
        const string BeachPalmLeaningPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_BeachPalmLeaning.prefab";
        const string BeachAlmondTreePrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_BeachAlmondTree.prefab";

        const string PelangiAtlasPath = "Assets/_Game/Reef/Textures/T_PelangiCoast_BaseColor.png";
        const string MaterialsFolder = "Assets/_Game/Reef/Materials/World";

        const string IslandBroadFbx = "Assets/_Game/Reef/Models/SM_PelangiIslandBroad.fbx";
        const string IslandPeakFbx = "Assets/_Game/Reef/Models/SM_PelangiIslandPeak.fbx";
        const string IslandRidgeFbx = "Assets/_Game/Reef/Models/SM_PelangiIslandRidge.fbx";
        const string ShophousesFbx = "Assets/_Game/Reef/Models/SM_PelangiShophouses.fbx";
        const string CivicBlocksFbx = "Assets/_Game/Reef/Models/SM_PelangiCivicBlocks.fbx";
        const string HarborWarehousesFbx = "Assets/_Game/Reef/Models/SM_PelangiHarborWarehouses.fbx";

        const string BeachPalmLeaningFbx = "Assets/_Game/TrashBeach/Models/SM_BeachPalmLeaning.fbx";
        const string BeachAlmondTreeFbx = "Assets/_Game/TrashBeach/Models/SM_BeachAlmondTree.fbx";
        const string FerryFbx = "Assets/_Game/TrashBeach/Models/SM_PelangiFerry.fbx";
        const string SailboatFbx = "Assets/_Game/TrashBeach/Models/SM_BaySailboat.fbx";
        const string DinghyFbx = "Assets/_Game/TrashBeach/Models/SM_LagoonDinghy.fbx";
        const string MotorboatFbx = "Assets/_Game/TrashBeach/Models/SM_HarborMotorboat.fbx";
        const string SpeedboatFbx = "Assets/_Game/TrashBeach/Models/SM_BaySpeedboat.fbx";
        const string JetSkiFbx = "Assets/_Game/TrashBeach/Models/SM_BayJetSki.fbx";

        [MenuItem("Reef Rescue/Build Boats, Water & World Backdrop")]
        public static void BuildAll()
        {
            var waterMesh = BuildWaterSurfaceMesh();
            UpdateWaterSurfacePrefab(waterMesh);
            var mats = EnsureWorldMaterials();

            var boats = new BoatPrefabs
            {
                ferry = BuildBoatPrefab("P_FerryBoat", FerryFbx, FerryPrefabPath, mats.pelangiCoast, 0.10f, 0.85f, 1.5f, 1.0f),
                motorboat = BuildBoatPrefab("P_FishingBoat", MotorboatFbx, FishingBoatPrefabPath, mats.pelangiCoast, 0.13f, 1.15f, 2.4f, 1.6f),
                sailboat = BuildBoatPrefab("P_BaySailboat", SailboatFbx, SailboatPrefabPath, mats.pelangiCoast, 0.14f, 1.05f, 3.0f, 1.8f),
                dinghy = BuildBoatPrefab("P_LagoonDinghy", DinghyFbx, DinghyPrefabPath, mats.pelangiCoast, 0.15f, 1.25f, 3.4f, 2.1f),
                speedboat = BuildBoatPrefab("P_BaySpeedboat", SpeedboatFbx, SpeedboatPrefabPath, mats.pelangiCoast, 0.14f, 1.30f, 2.8f, 1.9f),
                jetski = BuildBoatPrefab("P_BayJetSki", JetSkiFbx, JetSkiPrefabPath, mats.pelangiCoast, 0.16f, 1.45f, 4.2f, 2.8f)
            };

            var palmLeaningPrefab = BuildTreePrefab("P_BeachPalmLeaning", BeachPalmLeaningFbx, BeachPalmLeaningPrefabPath, mats.pelangiCoastDoubleSided, 2.0f, 0.8f);
            var almondTreePrefab = BuildTreePrefab("P_BeachAlmondTree", BeachAlmondTreeFbx, BeachAlmondTreePrefabPath, mats.pelangiCoast, 0.8f, 0.65f);

            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            try
            {
                ApplyWaterSurfaceInScene(waterMesh);
                BuildWorldBackdropInScene(boats, palmLeaningPrefab, almondTreePrefab, mats);
                EnsurePlayerBoundary();

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Failed saving {MainScenePath}");

                Debug.Log($"[BoatAndWorldBuilder] Built SM_WaterSurface ({waterMesh.vertexCount} verts), 15 vessels, big city, mountains, trees & sky clouds.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BoatAndWorldBuilder] Failed: {ex}");
                throw;
            }
        }

        static Mesh BuildWaterSurfaceMesh()
        {
            var xCoords = BuildAxisCoords(-280f, -44f, 44f, 280f, 1.5f, 20.0f);
            var zList = new List<float>();
            for (var z = -4.5f; z <= 12.01f; z += 0.35f) zList.Add(z);
            for (var z = 13.0f; z <= 42.01f; z += 2.0f) zList.Add(z);
            for (var z = 48.0f; z <= 144.01f; z += 8.0f) zList.Add(z);
            for (var z = 160.0f; z <= 360.01f; z += 25.0f) zList.Add(z);

            var nx = xCoords.Count;
            var nz = zList.Count;
            var verts = new Vector3[nx * nz];
            var norms = new Vector3[nx * nz];
            var uvs = new Vector2[nx * nz];

            for (var ix = 0; ix < nx; ix++)
            {
                for (var iz = 0; iz < nz; iz++)
                {
                    var idx = ix * nz + iz;
                    var x = xCoords[ix];
                    var z = zList[iz];
                    verts[idx] = new Vector3(x, 0f, z);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2((x + 280f) / 560f, (z + 4.5f) / 364.5f);
                }
            }

            var tris = new int[(nx - 1) * (nz - 1) * 6];
            var t = 0;
            for (var ix = 0; ix < nx - 1; ix++)
            {
                for (var iz = 0; iz < nz - 1; iz++)
                {
                    var a = ix * nz + iz;
                    var b = (ix + 1) * nz + iz;
                    var c = ix * nz + (iz + 1);
                    var d = (ix + 1) * nz + (iz + 1);
                    tris[t++] = a;
                    tris[t++] = c;
                    tris[t++] = d;
                    tris[t++] = a;
                    tris[t++] = d;
                    tris[t++] = b;
                }
            }

            if (!AssetDatabase.IsValidFolder("Assets/_Game/Reef/Meshes"))
                AssetDatabase.CreateFolder("Assets/_Game/Reef", "Meshes");

            var mesh = new Mesh { name = "SM_WaterSurface" };
            mesh.indexFormat = verts.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(WaterMeshPath);
            if (existing)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                AssetDatabase.SaveAssets();
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, WaterMeshPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Mesh>(WaterMeshPath);
        }

        static List<float> BuildAxisCoords(float min, float innerMin, float innerMax, float max, float fineStep, float outerStep)
        {
            var list = new List<float>();
            for (var x = min; x < innerMin - 0.1f; x += outerStep) list.Add(x);
            for (var x = innerMin; x <= innerMax + 0.01f; x += fineStep) list.Add(x);
            for (var x = innerMax + outerStep; x < max - 0.1f; x += outerStep) list.Add(x);
            list.Add(max);
            return list;
        }

        static void UpdateWaterSurfacePrefab(Mesh waterMesh)
        {
            var root = PrefabUtility.LoadPrefabContents(WaterPrefabPath);
            try
            {
                root.transform.localPosition = Vector3.zero;
                root.transform.localScale = Vector3.one;
                var mf = root.GetComponent<MeshFilter>();
                if (mf) mf.sharedMesh = waterMesh;
                var mr = root.GetComponent<MeshRenderer>();
                var waterMat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
                if (waterMat)
                {
                    if (waterMat.HasProperty("_SwashReach")) waterMat.SetFloat("_SwashReach", 0.08f);
                    EditorUtility.SetDirty(waterMat);
                }
                if (mr && waterMat) mr.sharedMaterial = waterMat;
                PrefabUtility.SaveAsPrefabAsset(root, WaterPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void ApplyWaterSurfaceInScene(Mesh waterMesh)
        {
            var go = GameObject.Find("P_WaterSurface");
            if (!go) return;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var mf = go.GetComponent<MeshFilter>();
            if (mf) mf.sharedMesh = waterMesh;
            EditorUtility.SetDirty(go);
        }

        struct BoatPrefabs
        {
            public GameObject ferry;
            public GameObject motorboat;
            public GameObject sailboat;
            public GameObject dinghy;
            public GameObject speedboat;
            public GameObject jetski;
        }

        struct WorldMaterials
        {
            public Material pelangiCoast;
            public Material pelangiCoastDoubleSided;
            public Material cloud;
            public Material whiteCabin;
            public Material windowGlass;
            public Material grassHill;
            public Material pastelCream;
            public Material redBuoy;
        }

        static WorldMaterials EnsureWorldMaterials()
        {
            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
                AssetDatabase.CreateFolder("Assets/_Game/Reef/Materials", "World");

            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(PelangiAtlasPath);
            if (!atlas) throw new InvalidOperationException($"Missing atlas texture at {PelangiAtlasPath}");

            return new WorldMaterials
            {
                pelangiCoast = MakeAtlasMat("M_PelangiCoast", atlas, 0.12f, doubleSided: false),
                pelangiCoastDoubleSided = MakeAtlasMat("M_PelangiCoast_DoubleSided", atlas, 0.10f, doubleSided: true),
                cloud = MakeCloudMat(),
                whiteCabin = MakeLitMat("M_World_WhiteCabin", new Color(0.95f, 0.96f, 0.94f, 1f), 0.2f),
                windowGlass = MakeLitMat("M_World_Glass", new Color(0.24f, 0.62f, 0.72f, 1f), 0.75f),
                grassHill = MakeLitMat("M_World_GrassHill", new Color(0.32f, 0.62f, 0.36f, 1f), 0.05f),
                pastelCream = MakeLitMat("M_World_TownCream", new Color(0.94f, 0.89f, 0.78f, 1f), 0.08f),
                redBuoy = MakeLitMat("M_World_RedBuoy", new Color(0.92f, 0.22f, 0.20f, 1f), 0.3f)
            };
        }

        static Material MakeAtlasMat(string name, Texture2D atlas, float smoothness, bool doubleSided)
        {
            var path = $"{MaterialsFolder}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", atlas);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", atlas);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", doubleSided ? 0f : 2f);
            if (doubleSided) mat.EnableKeyword("_DOUBLE_SIDED_NORMALS");
            else mat.DisableKeyword("_DOUBLE_SIDED_NORMALS");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material MakeCloudMat()
        {
            var path = $"{MaterialsFolder}/M_World_Cloud.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader) { name = "M_World_Cloud" };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.98f, 0.99f, 1.0f, 1f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.98f, 0.99f, 1.0f, 1f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", new Color(0.32f, 0.36f, 0.40f, 1f));
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material MakeLitMat(string name, Color color, float smoothness)
        {
            var path = $"{MaterialsFolder}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void ApplyMaterialRecursive(GameObject root, Material mat)
        {
            if (!root || !mat) return;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var count = Mathf.Max(1, mr.sharedMaterials.Length);
                var arr = new Material[count];
                for (var i = 0; i < count; i++) arr[i] = mat;
                mr.sharedMaterials = arr;
            }
        }

        static Bounds CombinedLocalBounds(GameObject root)
        {
            var rends = root.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            var b = rends[0].bounds;
            for (var i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        static void ConfigureBoatBob(BoatBob bob, float heaveAmp, float heaveSpeed, float rollDeg, float pitchDeg, Vector3 patrolAmp, float patrolSpeed = 0.08f)
        {
            var so = new SerializedObject(bob);
            so.FindProperty("heaveAmplitude").floatValue = heaveAmp;
            so.FindProperty("heaveSpeed").floatValue = heaveSpeed;
            so.FindProperty("rollAmplitudeDeg").floatValue = rollDeg;
            so.FindProperty("pitchAmplitudeDeg").floatValue = pitchDeg;
            so.FindProperty("patrolAmplitude").vector3Value = patrolAmp;
            so.FindProperty("patrolSpeed").floatValue = patrolSpeed;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject BuildBoatPrefab(
            string prefabName,
            string fbxPath,
            string prefabPath,
            Material atlasMat,
            float heaveAmp,
            float heaveSpeed,
            float rollDeg,
            float pitchDeg)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (!fbx) throw new InvalidOperationException($"Missing boat FBX: {fbxPath}");

            var root = new GameObject(prefabName);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            visual.name = System.IO.Path.GetFileNameWithoutExtension(fbxPath);
            ApplyMaterialRecursive(visual, atlasMat);

            var bob = root.AddComponent<BoatBob>();
            ConfigureBoatBob(bob, heaveAmp, heaveSpeed, rollDeg, pitchDeg, Vector3.zero);

            var b = CombinedLocalBounds(visual);
            var col = root.AddComponent<BoxCollider>();
            col.center = b.center;
            col.size = new Vector3(Mathf.Max(0.8f, b.size.x * 0.92f), Mathf.Max(0.9f, b.size.y * 0.85f), Mathf.Max(1.2f, b.size.z * 0.94f));

            var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        static GameObject BuildTreePrefab(
            string prefabName,
            string fbxPath,
            string prefabPath,
            Material mat,
            float swayAngle,
            float swaySpeed)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (!fbx) throw new InvalidOperationException($"Missing tree FBX: {fbxPath}");

            var root = new GameObject(prefabName);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            visual.name = System.IO.Path.GetFileNameWithoutExtension(fbxPath);
            ApplyMaterialRecursive(visual, mat);

            var cap = root.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 1.8f, 0f);
            cap.radius = 0.30f;
            cap.height = 3.6f;

            var sway = root.AddComponent<PalmSway>();
            var so = new SerializedObject(sway);
            so.FindProperty("swayAngle").floatValue = swayAngle;
            so.FindProperty("swaySpeed").floatValue = swaySpeed;
            so.ApplyModifiedPropertiesWithoutUndo();

            var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        static GameObject AddPart(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            Quaternion? localRot = null,
            bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            var col = go.GetComponent<Collider>();
            if (col) UnityEngine.Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr)
            {
                if (mat) mr.sharedMaterial = mat;
                if (!shadows)
                {
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }
            return go;
        }

        static GameObject SpawnStaticModel(string fbxPath, string name, Transform parent, Vector3 pos, float yaw, Vector3 scale, Material mat)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (!fbx) throw new InvalidOperationException($"Missing FBX: {fbxPath}");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parent);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            ApplyMaterialRecursive(go, mat);
            return go;
        }

        static void BuildWorldBackdropInScene(BoatPrefabs boats, GameObject palmLeaningPrefab, GameObject almondTreePrefab, WorldMaterials mats)
        {
            var existing = GameObject.Find("WorldBackdrop");
            if (existing) UnityEngine.Object.DestroyImmediate(existing);

            var root = new GameObject("WorldBackdrop");

            // 1. Boats & JetSkis sprinkled around Pelangi Bay (origins on waterline y = 0)
            var boatsRoot = new GameObject("Boats");
            boatsRoot.transform.SetParent(root.transform, false);

            void SpawnVessel(GameObject prefab, string name, Vector3 pos, float yaw, Vector3 patrolAmp, float patrolSpeed = 0.08f)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, boatsRoot.transform);
                inst.name = name;
                inst.transform.position = pos;
                inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (patrolAmp.sqrMagnitude > 0.001f && inst.TryGetComponent<BoatBob>(out var bob))
                {
                    var so = new SerializedObject(bob);
                    so.FindProperty("patrolAmplitude").vector3Value = patrolAmp;
                    so.FindProperty("patrolSpeed").floatValue = patrolSpeed;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // 2 Ferries
            SpawnVessel(boats.ferry, "Ferry_BayCruise", new Vector3(34f, 0f, 58f), -42f, new Vector3(1.5f, 0f, 2.5f), 0.05f);
            SpawnVessel(boats.ferry, "Ferry_OuterChannel", new Vector3(-54f, 0f, 128f), 58f, new Vector3(2.5f, 0f, 3.0f), 0.045f);
            // 3 Sailboats
            SpawnVessel(boats.sailboat, "Sailboat_WestLagoon", new Vector3(-32f, 0f, 38f), 35f, new Vector3(1.8f, 0f, 2.2f), 0.07f);
            SpawnVessel(boats.sailboat, "Sailboat_CoralGarden", new Vector3(44f, 0f, 118f), -65f, new Vector3(2.2f, 0f, 2.8f), 0.06f);
            SpawnVessel(boats.sailboat, "Sailboat_OuterBay", new Vector3(-28f, 0f, 194f), 112f, new Vector3(2.6f, 0f, 2.4f), 0.055f);
            // 2 Lagoon Dinghies
            SpawnVessel(boats.dinghy, "Dinghy_WestShallows", new Vector3(-20f, 0f, 18f), 24f, new Vector3(0.8f, 0f, 0.8f), 0.09f);
            SpawnVessel(boats.dinghy, "Dinghy_EastDock", new Vector3(29f, 0f, 29f), -30f, new Vector3(0.9f, 0f, 1.0f), 0.085f);
            // 3 Harbor Motorboats
            SpawnVessel(boats.motorboat, "FishingBoat_East", new Vector3(27f, 0f, 16f), -18f, new Vector3(1.0f, 0f, 1.4f), 0.07f);
            SpawnVessel(boats.motorboat, "FishingBoat_WestMid", new Vector3(-38f, 0f, 76f), 48f, new Vector3(1.8f, 0f, 2.0f), 0.065f);
            SpawnVessel(boats.motorboat, "FishingBoat_DeepEast", new Vector3(40f, 0f, 168f), -125f, new Vector3(2.0f, 0f, 2.2f), 0.06f);
            // 2 Speedboats
            SpawnVessel(boats.speedboat, "Speedboat_West", new Vector3(-16f, 0f, 48f), 72f, new Vector3(2.4f, 0f, 1.5f), 0.11f);
            SpawnVessel(boats.speedboat, "Speedboat_East", new Vector3(34f, 0f, 94f), -55f, new Vector3(2.6f, 0f, 2.2f), 0.10f);
            // 3 JetSkis
            SpawnVessel(boats.jetski, "JetSki_WestShore", new Vector3(-24f, 0f, 14f), 15f, new Vector3(1.8f, 0f, 1.6f), 0.16f);
            SpawnVessel(boats.jetski, "JetSki_EastShore", new Vector3(21f, 0f, 22f), -40f, new Vector3(1.6f, 0f, 1.9f), 0.15f);
            SpawnVessel(boats.jetski, "JetSki_MidBay", new Vector3(-31f, 0f, 62f), 85f, new Vector3(2.5f, 0f, 2.2f), 0.14f);

            // 2. Big Coastal City between beach land and mountains behind the shops
            var townRoot = new GameObject("CoastalTownAndHills");
            townRoot.transform.SetParent(root.transform, false);

            AddPart("TownGround", PrimitiveType.Cube, townRoot.transform, new Vector3(0f, -0.5f, -112f), new Vector3(360f, 2f, 152f), mats.grassHill);
            AddPart("BoardwalkRoad", PrimitiveType.Cube, townRoot.transform, new Vector3(0f, 0.55f, -43.5f), new Vector3(220f, 0.22f, 7.5f), mats.pastelCream);

            const float groundTopY = 0.5f;

            // Row 1: Waterfront Promenade (Z = -51..-55)
            float[] row1X = { -96f, -77f, -58f, -39f, -20f, -1f, 18f, 37f, 57f, 78f, 98f };
            for (var i = 0; i < row1X.Length; i++)
            {
                var x = row1X[i];
                var isWarehouse = i == 0 || i >= 8;
                var fbx = isWarehouse ? HarborWarehousesFbx : ShophousesFbx;
                var z = isWarehouse ? -54f : -51.5f;
                var yaw = (i % 3 - 1) * 4f;
                var s = isWarehouse ? 1.05f : 1.0f + (i % 2) * 0.08f;
                SpawnStaticModel(fbx, $"CityRow1_{i:00}", townRoot.transform, new Vector3(x, groundTopY, z), yaw, new Vector3(s, s, s), mats.pelangiCoast);
            }

            // Row 2: Mid-Town Boulevard (Z = -68..-74)
            float[] row2X = { -98f, -79f, -60f, -42f, -24f, -6f, 12f, 30f, 49f, 68f, 88f, 106f };
            for (var i = 0; i < row2X.Length; i++)
            {
                var fbx = (i % 3 == 1) ? ShophousesFbx : (i == 0 || i == row2X.Length - 1 ? HarborWarehousesFbx : CivicBlocksFbx);
                var z = -69f - (i % 2) * 4.5f;
                var hScale = fbx == CivicBlocksFbx ? 0.95f + (i % 3) * 0.18f : 1.05f;
                var yaw = (i % 2 == 0 ? 3f : -3f);
                SpawnStaticModel(fbx, $"CityRow2_{i:00}", townRoot.transform, new Vector3(row2X[i], groundTopY, z), yaw, new Vector3(1.05f, hScale, 1.05f), mats.pelangiCoast);
            }

            // Row 3: Downtown Skyline (Z = -88..-96)
            float[] row3X = { -92f, -73f, -55f, -37f, -19f, -1f, 17f, 35f, 54f, 73f, 92f };
            for (var i = 0; i < row3X.Length; i++)
            {
                var fbx = (i % 4 == 2) ? ShophousesFbx : CivicBlocksFbx;
                var z = -88f - (i % 3) * 3.5f;
                var hScale = fbx == CivicBlocksFbx ? 1.15f + (i % 3) * 0.25f : 1.15f;
                var yaw = ((i * 7) % 11 - 5) * 1.2f;
                SpawnStaticModel(fbx, $"CityRow3_{i:00}", townRoot.transform, new Vector3(row3X[i], groundTopY, z), yaw, new Vector3(1.1f, hScale, 1.1f), mats.pelangiCoast);
            }

            // Row 4: Foothill District against Mountains (Z = -106..-114)
            float[] row4X = { -84f, -64f, -44f, -24f, -4f, 16f, 36f, 56f, 76f, 96f };
            for (var i = 0; i < row4X.Length; i++)
            {
                var fbx = (i % 3 == 0) ? HarborWarehousesFbx : CivicBlocksFbx;
                var z = -107f - (i % 2) * 5f;
                var hScale = fbx == CivicBlocksFbx ? 1.25f + (i % 2) * 0.30f : 1.1f;
                SpawnStaticModel(fbx, $"CityRow4_{i:00}", townRoot.transform, new Vector3(row4X[i], groundTopY, z), (i % 2 == 0 ? 5f : -5f), new Vector3(1.15f, hScale, 1.15f), mats.pelangiCoast);
            }

            // New Beach Trees along town boardwalk & street pockets
            for (var i = 0; i < 20; i++)
            {
                var px = -92f + i * 9.7f;
                var pz = (i % 2 == 0) ? -40.8f : -46.8f;
                var treePrefab = (i % 3 == 1) ? almondTreePrefab : palmLeaningPrefab;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab, townRoot.transform);
                tree.name = $"TownTree_{i:00}";
                tree.transform.position = new Vector3(px, groundTopY, pz);
                tree.transform.rotation = Quaternion.Euler(0f, i * 43f, 0f);
                var s = 0.92f + (i % 3) * 0.14f;
                tree.transform.localScale = new Vector3(s, s, s);
            }

            // 3. Mountain Backdrop: behind city + bay headlands + horizon islands
            var mountainsRoot = new GameObject("MountainBackdrop");
            mountainsRoot.transform.SetParent(root.transform, false);

            // Behind city skyline (Z = -132 .. -176)
            (string fbx, Vector3 pos, float yaw, float sx, float sy, float sz)[] backMountains =
            {
                (IslandRidgeFbx, new Vector3(-165f, -1.2f, -148f), 14f, 1.7f, 1.8f, 1.6f),
                (IslandPeakFbx,  new Vector3(-118f, -1.2f, -152f), -22f, 1.8f, 2.0f, 1.7f),
                (IslandBroadFbx, new Vector3(-72f,  -1.2f, -142f), 8f,   1.6f, 1.7f, 1.5f),
                (IslandPeakFbx,  new Vector3(-24f,  -1.2f, -162f), 28f,  2.0f, 2.2f, 1.8f),
                (IslandRidgeFbx, new Vector3(18f,   -1.2f, -138f), -10f, 1.7f, 1.75f, 1.5f),
                (IslandPeakFbx,  new Vector3(64f,   -1.2f, -158f), -32f, 1.95f, 2.15f, 1.7f),
                (IslandBroadFbx, new Vector3(114f,  -1.2f, -146f), 19f,  1.65f, 1.8f, 1.5f),
                (IslandPeakFbx,  new Vector3(162f,  -1.2f, -156f), -18f, 1.85f, 2.0f, 1.7f),
                (IslandRidgeFbx, new Vector3(-2f,   -1.2f, -182f), 4f,   2.2f, 2.35f, 1.9f),
            };
            for (var i = 0; i < backMountains.Length; i++)
            {
                var m = backMountains[i];
                SpawnStaticModel(m.fbx, $"BackdropMountain_{i:00}", mountainsRoot.transform, m.pos, m.yaw, new Vector3(m.sx, m.sy, m.sz), mats.pelangiCoast);
            }

            // West & East Bay Headlands framing all 3 zones (kept safely outside playable X = +-46)
            (string fbx, Vector3 pos, float yaw, float scale)[] headlands =
            {
                (IslandBroadFbx, new Vector3(-92f,  -0.8f, -10f),  78f, 1.15f),
                (IslandRidgeFbx, new Vector3(-106f, -0.8f, 54f),   88f, 1.25f),
                (IslandPeakFbx,  new Vector3(-98f,  -0.8f, 118f),  72f, 1.20f),
                (IslandBroadFbx, new Vector3(-112f, -0.8f, 182f),  95f, 1.30f),
                (IslandRidgeFbx, new Vector3(-102f, -0.8f, 242f),  66f, 1.25f),
                (IslandBroadFbx, new Vector3(92f,   -0.8f, -6f),  -76f, 1.15f),
                (IslandPeakFbx,  new Vector3(104f,  -0.8f, 58f),  -84f, 1.20f),
                (IslandRidgeFbx, new Vector3(108f,  -0.8f, 124f), -92f, 1.30f),
                (IslandBroadFbx, new Vector3(98f,   -0.8f, 188f), -70f, 1.25f),
                (IslandPeakFbx,  new Vector3(106f,  -0.8f, 246f), -82f, 1.25f),
            };
            for (var i = 0; i < headlands.Length; i++)
            {
                var h = headlands[i];
                SpawnStaticModel(h.fbx, $"HeadlandMountain_{i:00}", mountainsRoot.transform, h.pos, h.yaw, new Vector3(h.scale, h.scale, h.scale), mats.pelangiCoast);
            }

            // Distant Horizon Islands beyond Zone 3 (z = 305 .. 365)
            SpawnStaticModel(IslandBroadFbx, "HorizonIsland_West", mountainsRoot.transform, new Vector3(-86f, -0.6f, 312f), 22f, new Vector3(1.25f, 1.25f, 1.25f), mats.pelangiCoast);
            SpawnStaticModel(IslandPeakFbx, "HorizonIsland_Center", mountainsRoot.transform, new Vector3(12f, -0.6f, 355f), -16f, new Vector3(1.45f, 1.45f, 1.45f), mats.pelangiCoast);
            SpawnStaticModel(IslandRidgeFbx, "HorizonIsland_East", mountainsRoot.transform, new Vector3(104f, -0.6f, 322f), -28f, new Vector3(1.30f, 1.30f, 1.30f), mats.pelangiCoast);

            // Stylized Red & White Lighthouse perched on West Horizon Island shoulder
            var lh = new GameObject("CoastalLighthouse");
            lh.transform.SetParent(mountainsRoot.transform, false);
            lh.transform.position = new Vector3(-62f, 11.5f, 304f);
            AddPart("TowerWhite1", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 2f, 0f), new Vector3(3.2f, 2f, 3.2f), mats.whiteCabin);
            AddPart("TowerRed", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 5.5f, 0f), new Vector3(2.8f, 1.5f, 2.8f), mats.redBuoy);
            AddPart("TowerWhite2", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 8.5f, 0f), new Vector3(2.5f, 1.5f, 2.5f), mats.whiteCabin);
            AddPart("LanternGlass", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 10.6f, 0f), new Vector3(2.0f, 0.9f, 2.0f), mats.windowGlass);
            AddPart("LanternCap", PrimitiveType.Sphere, lh.transform, new Vector3(0f, 11.7f, 0f), new Vector3(2.4f, 1.4f, 2.4f), mats.redBuoy);

            // 4. Stylized Drifting Sky Clouds
            var cloudsRoot = new GameObject("SkyClouds");
            cloudsRoot.transform.SetParent(root.transform, false);
            var cloudRng = new System.Random(2026);
            for (var i = 0; i < 26; i++)
            {
                var cx = -290f + (i / 25f) * 580f + ((float)cloudRng.NextDouble() - 0.5f) * 28f;
                var cy = 62f + (float)cloudRng.NextDouble() * 52f;
                var cz = -200f + (i % 7) * 88f + ((float)cloudRng.NextDouble() - 0.5f) * 36f;
                var cluster = new GameObject($"Cloud_{i:00}");
                cluster.transform.SetParent(cloudsRoot.transform, false);
                cluster.transform.position = new Vector3(cx, cy, cz);
                cluster.transform.rotation = Quaternion.Euler(0f, (float)cloudRng.NextDouble() * 50f - 25f, 0f);
                var drift = cluster.AddComponent<CloudDrift>();
                drift.Configure(0.65f + (float)cloudRng.NextDouble() * 1.05f, 340f);

                var puffs = 4 + (i % 3);
                var baseScale = 1.0f + (float)cloudRng.NextDouble() * 0.85f;
                for (var p = 0; p < puffs; p++)
                {
                    var ox = (p - (puffs - 1) * 0.5f) * 8.2f * baseScale;
                    var oy = (p == puffs / 2 ? 2.4f : (float)cloudRng.NextDouble() * 1.8f) * baseScale;
                    var oz = ((float)cloudRng.NextDouble() - 0.5f) * 5.0f * baseScale;
                    var sx = (11.5f + (float)cloudRng.NextDouble() * 5.5f) * baseScale;
                    var sy = (5.4f + (p == puffs / 2 ? 2.8f : 1.0f)) * baseScale;
                    var sz = (9.5f + (float)cloudRng.NextDouble() * 4.5f) * baseScale;
                    AddPart($"Puff_{p}", PrimitiveType.Sphere, cluster.transform, new Vector3(ox, oy, oz), new Vector3(sx, sy, sz), mats.cloud, null, shadows: false);
                }
            }

            // 5. Perimeter Warning Buoys marking playable 3-zone lagoon boundary (x = +-45, z = 14 .. 266)
            var buoysRoot = new GameObject("PerimeterBuoys");
            buoysRoot.transform.SetParent(root.transform, false);
            var buoyPoints = new List<Vector3>();
            for (var z = 14f; z <= 266f; z += 28f)
            {
                buoyPoints.Add(new Vector3(-45f, 0f, z));
                buoyPoints.Add(new Vector3(45f, 0f, z));
            }
            for (var x = -30f; x <= 30f; x += 15f)
                buoyPoints.Add(new Vector3(x, 0f, 266f));

            for (var i = 0; i < buoyPoints.Count; i++)
            {
                var buoy = new GameObject($"Buoy_{i:00}");
                buoy.transform.SetParent(buoysRoot.transform, false);
                buoy.transform.position = buoyPoints[i];
                buoy.AddComponent<BoatBob>();
                AddPart("Base", PrimitiveType.Cylinder, buoy.transform, new Vector3(0f, 0.0f, 0f), new Vector3(0.95f, 0.25f, 0.95f), mats.redBuoy);
                AddPart("Body", PrimitiveType.Cylinder, buoy.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.45f, 0.45f, 0.45f), mats.whiteCabin);
                AddPart("Beacon", PrimitiveType.Sphere, buoy.transform, new Vector3(0f, 1.08f, 0f), new Vector3(0.32f, 0.32f, 0.32f), mats.redBuoy);
            }

            EditorUtility.SetDirty(root);
        }

        static void EnsurePlayerBoundary()
        {
            var swim = UnityEngine.Object.FindAnyObjectByType<SwimController>(FindObjectsInactive.Include);
            if (!swim) return;

            var boundaries = swim.GetComponents<WorldBoundary>();
            WorldBoundary keep = null;
            foreach (var b in boundaries)
            {
                if (!b) continue;
                if (!keep && !PrefabUtility.IsAddedComponentOverride(b))
                    keep = b;
            }
            if (!keep && boundaries.Length > 0) keep = boundaries[0];
            if (!keep) keep = swim.gameObject.AddComponent<WorldBoundary>();

            foreach (var b in boundaries)
            {
                if (b && b != keep)
                    UnityEngine.Object.DestroyImmediate(b);
            }

            var so = new SerializedObject(keep);
            so.FindProperty("boundsCenter").vector3Value = new Vector3(0f, -8f, 114f);
            so.FindProperty("boundsSize").vector3Value = new Vector3(92f, 80f, 308f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(swim.gameObject);
        }
    }
}
