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

        const string NavBuoyMeshPath = "Assets/_Game/Reef/Meshes/SM_NavBuoy.asset";
        const string NavBuoyPrefabPath = "Assets/_Game/Reef/Prefabs/P_NavBuoy.prefab";

        const float CanopyClusterRadius = 1.3f;
        static readonly Vector2 TreeBarkUv = new Vector2(0.69f, 0.06f);
        static readonly (float spread, float stretch, float clearance)[] CanopyShapes =
        {
            (1.0f, 1.0f, 0.95f),
            (0.8f, 1.35f, 1.25f),
            (1.2f, 0.85f, 0.75f),
        };

        static readonly string[] IslandFbxs = { IslandBroadFbx, IslandPeakFbx, IslandRidgeFbx };
        static readonly string[] IslandCleanMeshPaths =
        {
            "Assets/_Game/Reef/Meshes/SM_PelangiIslandBroad_Clean.asset",
            "Assets/_Game/Reef/Meshes/SM_PelangiIslandPeak_Clean.asset",
            "Assets/_Game/Reef/Meshes/SM_PelangiIslandRidge_Clean.asset",
        };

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
            var navBuoyPrefab = BuildNavBuoyPrefab();

            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            try
            {
                ApplyWaterSurfaceInScene(waterMesh);
                BuildWorldBackdropInScene(boats, palmLeaningPrefab, almondTreePrefab, navBuoyPrefab, mats);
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

        [MenuItem("Reef Rescue/Apply Targeted Polish Updates")]
        public static void ApplyAllTargetedPolishUpdates()
        {
            ApplyCoralBlendShader();
            LagoonSlopeBuilder.BuildAndApply();
            RebuildWaterAndSandWings();
            FinalProjectBuilder.RebuildZone1To2Bridge();
        }

        [MenuItem("Reef Rescue/Apply Coral Blend Shader")]
        public static void ApplyCoralBlendShader()
        {
            var coralShader = Shader.Find("Reef Rescue/Coral Blend");
            if (!coralShader)
                throw new InvalidOperationException("Could not find shader: Reef Rescue/Coral Blend");

            string[] paths =
            {
                "Assets/_Game/Reef/Materials/M_Coral_Brain.mat",
                "Assets/_Game/Reef/Materials/M_Coral_Branching.mat",
                "Assets/_Game/Reef/Materials/M_Coral_Fan.mat",
                "Assets/_Game/Reef/Materials/M_Coral_Table.mat"
            };

            foreach (var path in paths)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat) continue;
                var bleached = mat.HasProperty("_BleachedMap") ? mat.GetTexture("_BleachedMap") : null;
                var healthy = mat.HasProperty("_HealthyMap") ? mat.GetTexture("_HealthyMap") : null;
                var smooth = mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness") : 0.2f;
                var softness = mat.HasProperty("_WaveSoftness") ? mat.GetFloat("_WaveSoftness") : 3f;

                mat.shader = coralShader;
                if (bleached) mat.SetTexture("_BleachedMap", bleached);
                if (healthy) mat.SetTexture("_HealthyMap", healthy);
                mat.SetFloat("_Smoothness", smooth);
                mat.SetFloat("_WaveSoftness", softness);
                mat.SetColor("_HealthyTint", Color.white);
                mat.SetFloat("_HueShift", 0f);
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[BoatAndWorldBuilder] Updated M_Coral_* materials to Reef Rescue/Coral Blend.");
        }

        [MenuItem("Reef Rescue/Rebuild Water & Sand Wings")]
        public static void RebuildWaterAndSandWings()
        {
            var waterMesh = BuildWaterSurfaceMesh();
            UpdateWaterSurfacePrefab(waterMesh);
            var seabedMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_SeabedBlend.mat");
            var causticsMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_Caustics.mat");
            var wingMats = seabedMat && causticsMat ? new[] { seabedMat, causticsMat } : seabedMat ? new[] { seabedMat } : Array.Empty<Material>();

            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            try
            {
                ApplyWaterSurfaceInScene(waterMesh);

                var westWingMesh = BuildBeachWingMesh("SM_BeachWing_West", "Assets/_Game/Reef/Meshes/SM_BeachWing_West.asset", -39.5f, -130f, sampleWestEdge: true, SampleBeachSandEdgeProfile(true));
                var eastWingMesh = BuildBeachWingMesh("SM_BeachWing_East", "Assets/_Game/Reef/Meshes/SM_BeachWing_East.asset", 39.5f, 130f, sampleWestEdge: false, SampleBeachSandEdgeProfile(false));
                var flankWestMesh = BuildSeabedFlankMesh("SM_SeabedFlank_West", "Assets/_Game/Reef/Meshes/SM_SeabedFlank_West.asset", -64f, -39f);
                var flankEastMesh = BuildSeabedFlankMesh("SM_SeabedFlank_East", "Assets/_Game/Reef/Meshes/SM_SeabedFlank_East.asset", 39f, 64f);

                UpdateMeshChild("WorldBackdrop/CoastalTownAndHills/BeachSandWing_West", westWingMesh, wingMats);
                UpdateMeshChild("WorldBackdrop/CoastalTownAndHills/BeachSandWing_East", eastWingMesh, wingMats);
                UpdateMeshChild("WorldBackdrop/CoastalTownAndHills/SeabedFlank_West", flankWestMesh, wingMats);
                UpdateMeshChild("WorldBackdrop/CoastalTownAndHills/SeabedFlank_East", flankEastMesh, wingMats);

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Failed saving {MainScenePath}");

                Debug.Log($"[BoatAndWorldBuilder] Rebuilt SM_WaterSurface ({waterMesh.vertexCount} verts) + M_SeabedBlend wings/flanks.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BoatAndWorldBuilder] RebuildWaterAndSandWings failed: {ex}");
                throw;
            }
        }

        static void UpdateMeshChild(string hierarchyPath, Mesh mesh, Material[] materials)
        {
            var go = GameObject.Find(hierarchyPath);
            if (!go) return;
            var mf = go.GetComponent<MeshFilter>();
            if (mf) mf.sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr && materials != null && materials.Length > 0)
            {
                mr.sharedMaterials = materials;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            var mc = go.GetComponent<MeshCollider>();
            if (mc)
            {
                mc.sharedMesh = mesh;
                mc.convex = false;
                mc.isTrigger = false;
            }
            EditorUtility.SetDirty(go);
        }

        static Mesh BuildWaterSurfaceMesh()
        {
            var xCoords = BuildAxisCoords(-280f, -120f, 120f, 280f, 1.75f, 20.0f);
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
            public Material mountain;
            public Material cloud;
            public Material whiteCabin;
            public Material windowGlass;
            public Material grassHill;
            public Material pastelCream;
            public Material redBuoy;
            public Material slopeSand;
            public Material caustics;
            public Material rockDropOff;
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
                mountain = MakeMountainMat(),
                cloud = MakeCloudMat(),
                whiteCabin = MakeLitMat("M_World_WhiteCabin", new Color(0.95f, 0.96f, 0.94f, 1f), 0.2f),
                windowGlass = MakeLitMat("M_World_Glass", new Color(0.24f, 0.62f, 0.72f, 1f), 0.75f),
                grassHill = MakeLitMat("M_World_GrassHill", new Color(0.32f, 0.62f, 0.36f, 1f), 0.05f),
                pastelCream = MakeLitMat("M_World_TownCream", new Color(0.94f, 0.89f, 0.78f, 1f), 0.08f),
                redBuoy = MakeLitMat("M_World_RedBuoy", new Color(0.92f, 0.22f, 0.20f, 1f), 0.3f),
                slopeSand = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_SeabedBlend.mat"),
                caustics = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_Caustics.mat"),
                rockDropOff = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/World/M_World_CliffRock.mat")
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

        static Material MakeMountainMat()
        {
            var path = $"{MaterialsFolder}/M_PelangiMountain.mat";
            var shader = Shader.Find("Reef Rescue/Coastal Mountain")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader) { name = "M_PelangiMountain" };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            if (mat.HasProperty("_SandColor")) mat.SetColor("_SandColor", new Color(0.90f, 0.83f, 0.64f, 1f));
            if (mat.HasProperty("_RockLight")) mat.SetColor("_RockLight", new Color(0.45f, 0.51f, 0.54f, 1f));
            if (mat.HasProperty("_RockDark")) mat.SetColor("_RockDark", new Color(0.30f, 0.37f, 0.41f, 1f));
            if (mat.HasProperty("_GrassColor")) mat.SetColor("_GrassColor", new Color(0.24f, 0.56f, 0.36f, 1f));
            if (mat.HasProperty("_GrassLight")) mat.SetColor("_GrassLight", new Color(0.34f, 0.67f, 0.42f, 1f));
            if (mat.HasProperty("_NoiseScale")) mat.SetFloat("_NoiseScale", 0.08f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        static Material MakeCloudMat()
        {
            var path = $"{MaterialsFolder}/M_World_Cloud.mat";
            var shader = Shader.Find("Reef Rescue/Stylized Cloud")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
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
            if (mat.HasProperty("_TopColor")) mat.SetColor("_TopColor", new Color(1.0f, 0.995f, 0.98f, 1f));
            if (mat.HasProperty("_BottomColor")) mat.SetColor("_BottomColor", new Color(0.82f, 0.89f, 0.95f, 1f));
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", 0.14f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.98f, 0.99f, 1.0f, 1f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.98f, 0.99f, 1.0f, 1f));
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Material>(path);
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
            bool shadows = true,
            bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            var col = go.GetComponent<Collider>();
            if (col && !keepCollider) UnityEngine.Object.DestroyImmediate(col);
            else if (col) col.isTrigger = false;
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

        static Mesh SaveOrUpdateMeshAsset(Mesh sourceMesh, string assetPath)
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Reef/Meshes"))
                AssetDatabase.CreateFolder("Assets/_Game/Reef", "Meshes");

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing)
            {
                EditorUtility.CopySerialized(sourceMesh, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(sourceMesh);
                AssetDatabase.SaveAssets();
                return existing;
            }
            AssetDatabase.CreateAsset(sourceMesh, assetPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        }

        static Mesh BuildCleanIslandMesh(string fbxPath, string outputMeshPath)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (!fbx) throw new InvalidOperationException($"Missing FBX: {fbxPath}");
            var mf = fbx.GetComponentInChildren<MeshFilter>(true);
            if (!mf || !mf.sharedMesh) throw new InvalidOperationException($"Missing mesh on {fbxPath}");

            var src = mf.sharedMesh;
            var verts = src.vertices;
            var norms = src.normals;
            var uvs = src.uv;
            var tris = src.triangles;
            var nVerts = verts.Length;

            var posKeyToRoot = new Dictionary<Vector3Int, int>(nVerts);
            var parent = new int[nVerts];
            for (var i = 0; i < nVerts; i++)
            {
                var p = verts[i];
                var key = new Vector3Int(Mathf.RoundToInt(p.x * 50f), Mathf.RoundToInt(p.y * 50f), Mathf.RoundToInt(p.z * 50f));
                if (posKeyToRoot.TryGetValue(key, out var first))
                {
                    parent[i] = first;
                }
                else
                {
                    posKeyToRoot[key] = i;
                    parent[i] = i;
                }
            }

            int FindRoot(int x)
            {
                while (parent[x] != x)
                {
                    parent[x] = parent[parent[x]];
                    x = parent[x];
                }
                return x;
            }

            for (var i = 0; i < tris.Length; i += 3)
            {
                var r0 = FindRoot(tris[i]);
                var r1 = FindRoot(tris[i + 1]);
                var r2 = FindRoot(tris[i + 2]);
                if (r1 != r0) parent[r1] = r0;
                if (r2 != r0) parent[r2] = r0;
            }

            var compTriCounts = new Dictionary<int, int>();
            for (var i = 0; i < tris.Length; i += 3)
            {
                var r = FindRoot(tris[i]);
                compTriCounts.TryGetValue(r, out var c);
                compTriCounts[r] = c + 1;
            }

            var mainRoot = -1;
            var maxTris = -1;
            foreach (var kv in compTriCounts)
            {
                if (kv.Value > maxTris)
                {
                    maxTris = kv.Value;
                    mainRoot = kv.Key;
                }
            }

            var mountainTris = new List<int>(maxTris * 3);
            var foliageComps = new List<List<int>>();
            var compIndexByRoot = new Dictionary<int, int>();
            for (var i = 0; i < tris.Length; i += 3)
            {
                var root = FindRoot(tris[i]);
                if (root == mainRoot)
                {
                    mountainTris.Add(tris[i]); mountainTris.Add(tris[i + 1]); mountainTris.Add(tris[i + 2]);
                    continue;
                }
                if (!compIndexByRoot.TryGetValue(root, out var compIndex))
                {
                    compIndex = foliageComps.Count;
                    compIndexByRoot[root] = compIndex;
                    foliageComps.Add(new List<int>());
                }
                foliageComps[compIndex].Add(tris[i]); foliageComps[compIndex].Add(tris[i + 1]); foliageComps[compIndex].Add(tris[i + 2]);
            }

            if (foliageComps.Count == 0)
                throw new InvalidOperationException($"Expected separate foliage components on {fbxPath}, got 0 foliage tris (components={compTriCounts.Count}).");
            if (norms == null || norms.Length != nVerts || uvs == null || uvs.Length != nVerts)
                throw new InvalidOperationException($"Island mesh {fbxPath} needs normals and UVs on every vertex.");

            var vertList = new List<Vector3>(verts);
            var normList = new List<Vector3>(norms);
            var uvList = new List<Vector2>(uvs);
            var foliageTris = new List<int>(tris.Length - maxTris * 3);
            GrowIslandTreeTrunks(vertList, normList, uvList, mountainTris, foliageComps, foliageTris);

            var clean = new Mesh
            {
                name = System.IO.Path.GetFileNameWithoutExtension(outputMeshPath),
                indexFormat = vertList.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            clean.SetVertices(vertList);
            clean.SetNormals(normList);
            clean.SetUVs(0, uvList);
            clean.subMeshCount = 2;
            clean.SetTriangles(mountainTris, 0);
            clean.SetTriangles(foliageTris, 1);
            clean.RecalculateBounds();
            return SaveOrUpdateMeshAsset(clean, outputMeshPath);
        }

        static void GrowIslandTreeTrunks(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> groundTris, List<List<int>> foliageComps, List<int> foliageTris)
        {
            var atlas = new Texture2D(2, 2);
            atlas.LoadImage(System.IO.File.ReadAllBytes(PelangiAtlasPath));

            var trees = new List<List<int>>();
            var treeAnchors = new List<Vector3>();
            for (var c = 0; c < foliageComps.Count; c++)
            {
                var comp = foliageComps[c];
                foliageTris.AddRange(comp);
                var uvSum = Vector2.zero;
                var posSum = Vector3.zero;
                foreach (var v in comp) { uvSum += uvs[v]; posSum += verts[v]; }
                var tint = atlas.GetPixelBilinear(uvSum.x / comp.Count, uvSum.y / comp.Count);
                if (tint.g < tint.r * 1.3f || tint.g < tint.b * 1.1f) continue;

                var anchor = posSum / comp.Count;
                var treeIndex = treeAnchors.FindIndex(a => (a - anchor).sqrMagnitude < CanopyClusterRadius * CanopyClusterRadius);
                if (treeIndex < 0)
                {
                    treeIndex = trees.Count;
                    trees.Add(new List<int>());
                    treeAnchors.Add(anchor);
                }
                trees[treeIndex].AddRange(comp);
            }
            UnityEngine.Object.DestroyImmediate(atlas);

            var bark = new PartMesh(1);
            foreach (var tree in trees)
            {
                var canopyVerts = new HashSet<int>(tree);
                var center = Vector3.zero;
                var minY = float.MaxValue;
                foreach (var v in canopyVerts)
                {
                    center += verts[v];
                    minY = Mathf.Min(minY, verts[v].y);
                }
                center /= canopyVerts.Count;

                var ground = IslandGroundHeight(groundTris, verts, center.x, center.z) ?? minY;
                var shape = CanopyShapes[Mathf.Abs(Mathf.RoundToInt(center.x * 13f + center.z * 7f)) % CanopyShapes.Length];
                var lift = ground + shape.clearance;
                foreach (var v in canopyVerts)
                {
                    var local = verts[v] - new Vector3(center.x, minY, center.z);
                    verts[v] = new Vector3(center.x + local.x * shape.spread, lift + local.y * shape.stretch, center.z + local.z * shape.spread);
                    var n = norms[v];
                    norms[v] = new Vector3(n.x / shape.spread, n.y / shape.stretch, n.z / shape.spread).normalized;
                }

                var top = lift + (center.y - minY) * shape.stretch;
                var girth = Mathf.Sqrt(shape.spread);
                bark.Lathe(0, new[]
                {
                    new Vector2(0.30f * girth, ground - 0.40f),
                    new Vector2(0.21f * girth, ground + 0.12f),
                    new Vector2(0.16f * girth, Mathf.Lerp(ground, top, 0.55f)),
                    new Vector2(0.12f * girth, top),
                }, 9, new Vector3(center.x, 0f, center.z), Vector3.up, Vector3.right);
            }

            var barkMesh = bark.ToMesh("IslandTreeBark");
            var barkVerts = barkMesh.vertices;
            var barkNorms = barkMesh.normals;
            var barkTris = barkMesh.triangles;
            var offset = verts.Count;
            verts.AddRange(barkVerts);
            norms.AddRange(barkNorms);
            for (var i = 0; i < barkVerts.Length; i++) uvs.Add(TreeBarkUv);
            foreach (var t in barkTris) foliageTris.Add(offset + t);
            UnityEngine.Object.DestroyImmediate(barkMesh);
        }

        static float? IslandGroundHeight(List<int> groundTris, List<Vector3> verts, float x, float z)
        {
            float? best = null;
            for (var i = 0; i < groundTris.Count; i += 3)
            {
                var a = verts[groundTris[i]];
                var b = verts[groundTris[i + 1]];
                var c = verts[groundTris[i + 2]];
                var d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(d) < 1e-8f) continue;
                var w1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
                var w2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
                var w3 = 1f - w1 - w2;
                if (w1 < 0f || w2 < 0f || w3 < 0f) continue;
                var y = w1 * a.y + w2 * b.y + w3 * c.y;
                if (best == null || y > best) best = y;
            }
            return best;
        }

        static GameObject SpawnCleanIsland(Mesh cleanMesh, string name, Transform parent, Vector3 pos, float yaw, Vector3 scale, Material mountainMat, Material foliageMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = cleanMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { mountainMat, foliageMat };
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }

        public static readonly string[] CloudMeshNames = { "A", "B", "C", "D", "E", "F" };

        public static (Vector3 center, float radius)[] CloudLobes(int seed)
        {
            var rng = new System.Random(seed);
            float R(float min, float max) => min + (float)rng.NextDouble() * (max - min);
            var lobes = new List<(Vector3, float)>();
            var halfWidth = R(1.3f, 2.0f);
            var baseCount = 4 + rng.Next(3);
            for (var i = 0; i < baseCount; i++)
            {
                var x = Mathf.Lerp(-halfWidth, halfWidth, (float)i / (baseCount - 1)) + R(-0.2f, 0.2f);
                var edge = 1f - Mathf.Abs(x) / (halfWidth + 0.5f);
                lobes.Add((new Vector3(x, R(0.0f, 0.2f), R(-0.55f, 0.55f)), R(0.62f, 0.85f) * (0.75f + 0.35f * edge)));
            }
            var peakX = R(-0.5f, 0.5f);
            var topCount = 2 + rng.Next(3);
            for (var i = 0; i < topCount; i++)
            {
                var x = peakX + R(-0.85f, 0.85f);
                var centre = 1f - Mathf.Abs(x - peakX);
                lobes.Add((new Vector3(x, R(0.55f, 0.85f) + 0.35f * centre, R(-0.4f, 0.4f)), R(0.75f, 1.05f)));
            }
            var bumpCount = 2 + rng.Next(3);
            for (var i = 0; i < bumpCount; i++)
            {
                var x = peakX + R(-1.1f, 1.1f);
                var centre = Mathf.Clamp01(1f - Mathf.Abs(x - peakX) * 0.6f);
                lobes.Add((new Vector3(x, R(0.9f, 1.25f) * centre + 0.35f, R(-0.45f, 0.45f)), R(0.45f, 0.65f)));
            }
            lobes.Sort((a, b) => b.Item2.CompareTo(a.Item2));
            return lobes.ToArray();
        }

        public static void BuildSkyClouds(Transform parent, Material cloudMaterial)
        {
            var meshes = new Mesh[CloudMeshNames.Length];
            for (var i = 0; i < meshes.Length; i++)
                meshes[i] = BuildCumulusCloudMesh($"SM_Cloud_{CloudMeshNames[i]}", $"Assets/_Game/Reef/Meshes/SM_Cloud_{CloudMeshNames[i]}.asset", CloudLobes(4100 + i * 37), -0.35f, 0.26f, 4);

            var cloudsRoot = new GameObject("SkyClouds");
            cloudsRoot.transform.SetParent(parent, false);
            var rng = new System.Random(2027);
            float R(float min, float max) => min + (float)rng.NextDouble() * (max - min);
            var bayCentre = new Vector2(0f, 40f);
            var placed = new List<Vector3>();
            var clusterCount = 0;
            for (var attempt = 0; attempt < 400 && placed.Count < 17; attempt++)
            {
                var centre = new Vector2(R(-300f, 300f), R(-230f, 310f));
                var groupSize = 1 + rng.Next(clusterCount % 3 == 0 ? 4 : 2);
                clusterCount++;
                for (var member = 0; member < groupSize && placed.Count < 17; member++)
                {
                    var angle = R(0f, Mathf.PI * 2f);
                    var offset = member == 0 ? Vector2.zero : new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * R(32f, 58f);
                    var flat = centre + offset;
                    if (Mathf.Abs(flat.x) > 320f) continue;
                    var tooClose = false;
                    foreach (var other in placed)
                        if (Vector2.Distance(flat, new Vector2(other.x, other.z)) < 30f) tooClose = true;
                    if (tooClose) continue;
                    if (member == 0)
                    {
                        var clearOfGroups = true;
                        foreach (var other in placed)
                            if (Vector2.Distance(flat, new Vector2(other.x, other.z)) < 95f) clearOfGroups = false;
                        if (!clearOfGroups) break;
                    }
                    var horizon = Mathf.InverseLerp(90f, 300f, Vector2.Distance(flat, bayCentre));
                    var height = Mathf.Lerp(R(96f, 118f), R(58f, 72f), horizon);
                    placed.Add(new Vector3(flat.x, height, flat.y));

                    var index = placed.Count - 1;
                    var cloud = new GameObject($"Cloud_{index:00}");
                    cloud.transform.SetParent(cloudsRoot.transform, false);
                    cloud.transform.position = placed[index];
                    cloud.transform.rotation = Quaternion.Euler(0f, R(0f, 360f), 0f);
                    var size = Mathf.Lerp(R(3.6f, 6.2f), R(8.5f, 12.5f), horizon);
                    cloud.transform.localScale = new Vector3(size * R(1.0f, 1.2f), size * R(0.85f, 1.05f), size * R(0.9f, 1.1f));

                    var mf = cloud.AddComponent<MeshFilter>();
                    mf.sharedMesh = meshes[rng.Next(meshes.Length)];
                    var mr = cloud.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = cloudMaterial;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    cloud.AddComponent<CloudDrift>().Configure(R(0.6f, 1.25f), 340f);
                }
            }
        }

        static Mesh BuildCumulusCloudMesh(string meshName, string assetPath, (Vector3 center, float radius)[] lobes, float flatBottomY, float blend = 0.55f, int subdivisions = 3)
        {
            float SmoothMin(float a, float b, float k)
            {
                var h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
                return Mathf.Lerp(b, a, h) - k * h * (1f - h);
            }

            float SmoothMax(float a, float b, float k) => -SmoothMin(-a, -b, k);

            float EvalSdf(Vector3 p)
            {
                var d = float.MaxValue;
                for (var i = 0; i < lobes.Length; i++)
                {
                    var sd = Vector3.Distance(p, lobes[i].center) - lobes[i].radius;
                    d = i == 0 ? sd : SmoothMin(d, sd, blend);
                }
                var bottomPlane = flatBottomY - p.y;
                return SmoothMax(d, bottomPlane, 0.28f);
            }

            var t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var vList = new List<Vector3>
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };
            var triList = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            var midpointCache = new Dictionary<long, int>();
            int GetMid(int i1, int i2)
            {
                long k = i1 < i2 ? (((long)i1 << 32) | (uint)i2) : (((long)i2 << 32) | (uint)i1);
                if (midpointCache.TryGetValue(k, out var cached)) return cached;
                var mid = ((vList[i1] + vList[i2]) * 0.5f).normalized;
                var idx = vList.Count;
                vList.Add(mid);
                midpointCache[k] = idx;
                return idx;
            }
            for (var sub = 0; sub < subdivisions; sub++)
            {
                var nextTris = new List<int>(triList.Count * 4);
                for (var i = 0; i < triList.Count; i += 3)
                {
                    var a = triList[i]; var b = triList[i + 1]; var c = triList[i + 2];
                    var ab = GetMid(a, b); var bc = GetMid(b, c); var ca = GetMid(c, a);
                    nextTris.Add(a); nextTris.Add(ab); nextTris.Add(ca);
                    nextTris.Add(b); nextTris.Add(bc); nextTris.Add(ab);
                    nextTris.Add(c); nextTris.Add(ca); nextTris.Add(bc);
                    nextTris.Add(ab); nextTris.Add(bc); nextTris.Add(ca);
                }
                triList = nextTris;
            }

            var origin = new Vector3(0f, flatBottomY + 0.65f, 0f);
            var verts = new Vector3[vList.Count];
            var norms = new Vector3[vList.Count];
            const float eps = 0.02f;
            for (var i = 0; i < vList.Count; i++)
            {
                var dir = vList[i];
                var lo = 0.05f;
                var hi = 6.5f;
                for (var step = 0; step < 16; step++)
                {
                    var mid = 0.5f * (lo + hi);
                    if (EvalSdf(origin + dir * mid) < 0f) lo = mid;
                    else hi = mid;
                }
                var p = origin + dir * (0.5f * (lo + hi));
                verts[i] = p;
                norms[i] = new Vector3(
                    EvalSdf(p + new Vector3(eps, 0f, 0f)) - EvalSdf(p - new Vector3(eps, 0f, 0f)),
                    EvalSdf(p + new Vector3(0f, eps, 0f)) - EvalSdf(p - new Vector3(0f, eps, 0f)),
                    EvalSdf(p + new Vector3(0f, 0f, eps)) - EvalSdf(p - new Vector3(0f, 0f, eps))
                ).normalized;
            }

            var mesh = new Mesh { name = meshName };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = triList.ToArray();
            mesh.RecalculateBounds();
            return SaveOrUpdateMeshAsset(mesh, assetPath);
        }

        static Mesh BuildBeachWingMesh(string meshName, string assetPath, float xInner, float xOuter, bool sampleWestEdge, Dictionary<float, float> shoreProfileY)
        {
            float SampleShoreY(float z)
            {
                if (shoreProfileY == null || shoreProfileY.Count == 0) return 0.45f;
                var bestD = float.MaxValue;
                var bestY = 0.45f;
                foreach (var kv in shoreProfileY)
                {
                    var d = Mathf.Abs(kv.Key - z);
                    if (d < bestD)
                    {
                        bestD = d;
                        bestY = kv.Value;
                    }
                }
                return bestY;
            }

            var zList = new List<float>();
            for (var z = -44f; z < 0f; z += 4f) zList.Add(z);
            zList.Add(0f);
            for (var z = 1.0f; z <= 27f; z += 1.0f) zList.Add(z);
            zList.Add(28.5f);
            zList.Add(30.5f);

            const int nx = 24;
            var nz = zList.Count;
            var verts = new Vector3[nx * nz];
            var uvs = new Vector2[nx * nz];
            var minX = Mathf.Min(xInner, xOuter);
            var maxX = Mathf.Max(xInner, xOuter);

            var edgeShoreY = SampleShoreY(0f);

            for (var ix = 0; ix < nx; ix++)
            {
                var ux = ix / (float)(nx - 1);
                var x = Mathf.Lerp(minX, maxX, ux);
                var seamDist = Mathf.Abs(x - xInner);
                var inlandBlend = Mathf.Clamp01(seamDist / 20f);

                for (var iz = 0; iz < nz; iz++)
                {
                    var z = zList[iz];
                    float y;
                    if (z <= 0f)
                    {
                        var shoreEdgeY = SampleShoreY(Mathf.Clamp(z, -40f, 0f));
                        var outerRise = Mathf.Lerp(shoreEdgeY, 0.65f, inlandBlend * 0.45f);
                        y = outerRise;
                    }
                    else if (z <= 27f)
                    {
                        var t = Mathf.Clamp01(z / 27f);
                        var s = t * t * (3f - 2f * t);
                        y = Mathf.Lerp(edgeShoreY, -7.86f, s);
                    }
                    else
                    {
                        var tailT = Mathf.Clamp01((z - 27f) / 3.5f);
                        y = Mathf.Lerp(-7.86f, -8.12f, tailT * tailT);
                    }
                    var idx = ix * nz + iz;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(0.06f + 0.88f * Mathf.PingPong(x * 0.035f + z * 0.025f, 1f), 0.225f);
                }
            }

            var tris = new int[(nx - 1) * (nz - 1) * 6];
            var ti = 0;
            for (var ix = 0; ix < nx - 1; ix++)
            {
                for (var iz = 0; iz < nz - 1; iz++)
                {
                    var a = ix * nz + iz;
                    var b = (ix + 1) * nz + iz;
                    var c = ix * nz + (iz + 1);
                    var d = (ix + 1) * nz + (iz + 1);
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = b;
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(tris, 0);
            mesh.SetTriangles(tris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveOrUpdateMeshAsset(mesh, assetPath);
        }

        static Dictionary<float, float> SampleBeachSandEdgeProfile(bool westEdge)
        {
            var result = new Dictionary<float, float>();
            var sandGo = GameObject.Find("BeachDockHut/P_Beach/SM_BeachSand") ?? GameObject.Find("SM_BeachSand");
            var mf = sandGo ? sandGo.GetComponentInChildren<MeshFilter>(true) : null;
            if (!mf || !mf.sharedMesh) return result;
            var verts = mf.sharedMesh.vertices;
            foreach (var v in verts)
            {
                var w = mf.transform.TransformPoint(v);
                if (westEdge ? w.x <= -39.2f : w.x >= 39.2f)
                {
                    var zKey = Mathf.Round(w.z * 2f) * 0.5f;
                    if (!result.ContainsKey(zKey) || w.y > result[zKey])
                        result[zKey] = w.y;
                }
            }
            return result;
        }

        static Mesh BuildSeabedFlankMesh(string meshName, string assetPath, float xMin, float xMax)
        {
            float SeabedDepthAtZ(float z)
            {
                if (z <= 81f) return -8.0f;
                if (z <= 119f) return Mathf.Lerp(-8.0f, -14.0f, Mathf.SmoothStep(81f, 119f, z));
                if (z <= 171f) return -14.0f;
                if (z <= 206f) return Mathf.Lerp(-14.0f, -22.5f, Mathf.SmoothStep(171f, 206f, z));
                return -22.5f;
            }

            const int nx = 10;
            const int nz = 40;
            var verts = new Vector3[nx * nz];
            var uvs = new Vector2[nx * nz];
            for (var ix = 0; ix < nx; ix++)
            {
                var x = Mathf.Lerp(xMin, xMax, ix / (float)(nx - 1));
                for (var iz = 0; iz < nz; iz++)
                {
                    var z = Mathf.Lerp(24f, 272f, iz / (float)(nz - 1));
                    var y = SeabedDepthAtZ(z);
                    var idx = ix * nz + iz;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(0.06f + 0.88f * Mathf.PingPong(x * 0.035f + z * 0.025f, 1f), 0.225f);
                }
            }
            var tris = new int[(nx - 1) * (nz - 1) * 6];
            var ti = 0;
            for (var ix = 0; ix < nx - 1; ix++)
            {
                for (var iz = 0; iz < nz - 1; iz++)
                {
                    var a = ix * nz + iz;
                    var b = (ix + 1) * nz + iz;
                    var c = ix * nz + (iz + 1);
                    var d = (ix + 1) * nz + (iz + 1);
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = b;
                }
            }
            var mesh = new Mesh { name = meshName };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(tris, 0);
            mesh.SetTriangles(tris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveOrUpdateMeshAsset(mesh, assetPath);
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

        static void BuildWorldBackdropInScene(BoatPrefabs boats, GameObject palmLeaningPrefab, GameObject almondTreePrefab, GameObject navBuoyPrefab, WorldMaterials mats)
        {
            var existing = GameObject.Find("WorldBackdrop");
            if (existing) UnityEngine.Object.DestroyImmediate(existing);

            var root = new GameObject("WorldBackdrop");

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

            SpawnVessel(boats.ferry, "Ferry_BayCruise", new Vector3(34f, 0f, 58f), -42f, new Vector3(1.5f, 0f, 2.5f), 0.05f);
            SpawnVessel(boats.ferry, "Ferry_OuterChannel", new Vector3(-54f, 0f, 128f), 58f, new Vector3(2.5f, 0f, 3.0f), 0.045f);
            SpawnVessel(boats.sailboat, "Sailboat_WestLagoon", new Vector3(-32f, 0f, 38f), 35f, new Vector3(1.8f, 0f, 2.2f), 0.07f);
            SpawnVessel(boats.sailboat, "Sailboat_CoralGarden", new Vector3(44f, 0f, 118f), -65f, new Vector3(2.2f, 0f, 2.8f), 0.06f);
            SpawnVessel(boats.sailboat, "Sailboat_OuterBay", new Vector3(-28f, 0f, 194f), 112f, new Vector3(2.6f, 0f, 2.4f), 0.055f);
            SpawnVessel(boats.dinghy, "Dinghy_WestShallows", new Vector3(-20f, 0f, 18f), 24f, new Vector3(0.8f, 0f, 0.8f), 0.09f);
            SpawnVessel(boats.dinghy, "Dinghy_EastDock", new Vector3(29f, 0f, 29f), -30f, new Vector3(0.9f, 0f, 1.0f), 0.085f);
            SpawnVessel(boats.motorboat, "FishingBoat_East", new Vector3(27f, 0f, 16f), -18f, new Vector3(1.0f, 0f, 1.4f), 0.07f);
            SpawnVessel(boats.motorboat, "FishingBoat_WestMid", new Vector3(-38f, 0f, 76f), 48f, new Vector3(1.8f, 0f, 2.0f), 0.065f);
            SpawnVessel(boats.motorboat, "FishingBoat_DeepEast", new Vector3(40f, 0f, 168f), -125f, new Vector3(2.0f, 0f, 2.2f), 0.06f);
            SpawnVessel(boats.speedboat, "Speedboat_West", new Vector3(-16f, 0f, 48f), 72f, new Vector3(2.4f, 0f, 1.5f), 0.11f);
            SpawnVessel(boats.speedboat, "Speedboat_East", new Vector3(34f, 0f, 94f), -55f, new Vector3(2.6f, 0f, 2.2f), 0.10f);
            SpawnVessel(boats.jetski, "JetSki_WestShore", new Vector3(-24f, 0f, 14f), 15f, new Vector3(1.8f, 0f, 1.6f), 0.16f);
            SpawnVessel(boats.jetski, "JetSki_EastShore", new Vector3(21f, 0f, 22f), -40f, new Vector3(1.6f, 0f, 1.9f), 0.15f);
            SpawnVessel(boats.jetski, "JetSki_MidBay", new Vector3(-31f, 0f, 62f), 85f, new Vector3(2.5f, 0f, 2.2f), 0.14f);

            var townRoot = new GameObject("CoastalTownAndHills");
            townRoot.transform.SetParent(root.transform, false);

            AddPart("TownGround", PrimitiveType.Cube, townRoot.transform, new Vector3(0f, -0.5f, -112f), new Vector3(360f, 2f, 152f), mats.grassHill, keepCollider: true);
            AddPart("BoardwalkRoad", PrimitiveType.Cube, townRoot.transform, new Vector3(0f, 0.55f, -43.5f), new Vector3(220f, 0.22f, 7.5f), mats.pastelCream, keepCollider: true);

            var westWingMesh = BuildBeachWingMesh("SM_BeachWing_West", "Assets/_Game/Reef/Meshes/SM_BeachWing_West.asset", -39.5f, -130f, sampleWestEdge: true, SampleBeachSandEdgeProfile(true));
            var eastWingMesh = BuildBeachWingMesh("SM_BeachWing_East", "Assets/_Game/Reef/Meshes/SM_BeachWing_East.asset", 39.5f, 130f, sampleWestEdge: false, SampleBeachSandEdgeProfile(false));
            var sandWingMat = mats.slopeSand ? mats.slopeSand : mats.pastelCream;
            void AddSolidMeshChild(string childName, Mesh m, Material[] meshMats, Transform parent)
            {
                var go = new GameObject(childName);
                go.transform.SetParent(parent, false);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>();
                if (meshMats != null && meshMats.Length > 0) mr.sharedMaterials = meshMats;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = m;
                mc.convex = false;
                mc.isTrigger = false;
            }
            var wingMats = sandWingMat && mats.caustics ? new[] { sandWingMat, mats.caustics } : sandWingMat ? new[] { sandWingMat } : Array.Empty<Material>();
            AddSolidMeshChild("BeachSandWing_West", westWingMesh, wingMats, townRoot.transform);
            AddSolidMeshChild("BeachSandWing_East", eastWingMesh, wingMats, townRoot.transform);

            var flankWestMesh = BuildSeabedFlankMesh("SM_SeabedFlank_West", "Assets/_Game/Reef/Meshes/SM_SeabedFlank_West.asset", -64f, -39f);
            var flankEastMesh = BuildSeabedFlankMesh("SM_SeabedFlank_East", "Assets/_Game/Reef/Meshes/SM_SeabedFlank_East.asset", 39f, 64f);
            AddSolidMeshChild("SeabedFlank_West", flankWestMesh, wingMats, townRoot.transform);
            AddSolidMeshChild("SeabedFlank_East", flankEastMesh, wingMats, townRoot.transform);

            const float groundTopY = 0.5f;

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

            float[] row2X = { -98f, -79f, -60f, -42f, -24f, -6f, 12f, 30f, 49f, 68f, 88f, 106f };
            for (var i = 0; i < row2X.Length; i++)
            {
                var fbx = (i % 3 == 1) ? ShophousesFbx : (i == 0 || i == row2X.Length - 1 ? HarborWarehousesFbx : CivicBlocksFbx);
                var z = -69f - (i % 2) * 4.5f;
                var hScale = fbx == CivicBlocksFbx ? 0.95f + (i % 3) * 0.18f : 1.05f;
                var yaw = (i % 2 == 0 ? 3f : -3f);
                SpawnStaticModel(fbx, $"CityRow2_{i:00}", townRoot.transform, new Vector3(row2X[i], groundTopY, z), yaw, new Vector3(1.05f, hScale, 1.05f), mats.pelangiCoast);
            }

            float[] row3X = { -92f, -73f, -55f, -37f, -19f, -1f, 17f, 35f, 54f, 73f, 92f };
            for (var i = 0; i < row3X.Length; i++)
            {
                var fbx = (i % 4 == 2) ? ShophousesFbx : CivicBlocksFbx;
                var z = -88f - (i % 3) * 3.5f;
                var hScale = fbx == CivicBlocksFbx ? 1.15f + (i % 3) * 0.25f : 1.15f;
                var yaw = ((i * 7) % 11 - 5) * 1.2f;
                SpawnStaticModel(fbx, $"CityRow3_{i:00}", townRoot.transform, new Vector3(row3X[i], groundTopY, z), yaw, new Vector3(1.1f, hScale, 1.1f), mats.pelangiCoast);
            }

            float[] row4X = { -84f, -64f, -44f, -24f, -4f, 16f, 36f, 56f, 76f, 96f };
            for (var i = 0; i < row4X.Length; i++)
            {
                var fbx = (i % 3 == 0) ? HarborWarehousesFbx : CivicBlocksFbx;
                var z = -107f - (i % 2) * 5f;
                var hScale = fbx == CivicBlocksFbx ? 1.25f + (i % 2) * 0.30f : 1.1f;
                SpawnStaticModel(fbx, $"CityRow4_{i:00}", townRoot.transform, new Vector3(row4X[i], groundTopY, z), (i % 2 == 0 ? 5f : -5f), new Vector3(1.15f, hScale, 1.15f), mats.pelangiCoast);
            }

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

            var cleanBroadMesh = BuildCleanIslandMesh(IslandFbxs[0], IslandCleanMeshPaths[0]);
            var cleanPeakMesh = BuildCleanIslandMesh(IslandFbxs[1], IslandCleanMeshPaths[1]);
            var cleanRidgeMesh = BuildCleanIslandMesh(IslandFbxs[2], IslandCleanMeshPaths[2]);
            Mesh CleanMeshFor(string fbxPath) =>
                fbxPath == IslandPeakFbx ? cleanPeakMesh : (fbxPath == IslandRidgeFbx ? cleanRidgeMesh : cleanBroadMesh);

            var mountainsRoot = new GameObject("MountainBackdrop");
            mountainsRoot.transform.SetParent(root.transform, false);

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
                SpawnCleanIsland(CleanMeshFor(m.fbx), $"BackdropMountain_{i:00}", mountainsRoot.transform, m.pos, m.yaw, new Vector3(m.sx, m.sy, m.sz), mats.mountain, mats.pelangiCoast);
            }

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
                SpawnCleanIsland(CleanMeshFor(h.fbx), $"HeadlandMountain_{i:00}", mountainsRoot.transform, h.pos, h.yaw, new Vector3(h.scale, h.scale, h.scale), mats.mountain, mats.pelangiCoast);
            }

            SpawnCleanIsland(cleanBroadMesh, "HorizonIsland_West", mountainsRoot.transform, new Vector3(-86f, -0.6f, 312f), 22f, new Vector3(1.25f, 1.25f, 1.25f), mats.mountain, mats.pelangiCoast);
            SpawnCleanIsland(cleanPeakMesh, "HorizonIsland_Center", mountainsRoot.transform, new Vector3(12f, -0.6f, 355f), -16f, new Vector3(1.45f, 1.45f, 1.45f), mats.mountain, mats.pelangiCoast);
            SpawnCleanIsland(cleanRidgeMesh, "HorizonIsland_East", mountainsRoot.transform, new Vector3(104f, -0.6f, 322f), -28f, new Vector3(1.30f, 1.30f, 1.30f), mats.mountain, mats.pelangiCoast);

            var lh = new GameObject("CoastalLighthouse");
            lh.transform.SetParent(mountainsRoot.transform, false);
            lh.transform.position = new Vector3(-62f, 11.5f, 304f);
            AddPart("TowerWhite1", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 2f, 0f), new Vector3(3.2f, 2f, 3.2f), mats.whiteCabin);
            AddPart("TowerRed", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 5.5f, 0f), new Vector3(2.8f, 1.5f, 2.8f), mats.redBuoy);
            AddPart("TowerWhite2", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 8.5f, 0f), new Vector3(2.5f, 1.5f, 2.5f), mats.whiteCabin);
            AddPart("LanternGlass", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 10.6f, 0f), new Vector3(2.0f, 0.9f, 2.0f), mats.windowGlass);
            AddPart("LanternCap", PrimitiveType.Sphere, lh.transform, new Vector3(0f, 11.7f, 0f), new Vector3(2.4f, 1.4f, 2.4f), mats.redBuoy);

            BuildSkyClouds(root.transform, mats.cloud);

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
                DressBuoy(buoy.transform, navBuoyPrefab, i);
            }

            EditorUtility.SetDirty(root);
        }

        public static void RebuildIslandTreeMeshes()
        {
            for (var i = 0; i < IslandFbxs.Length; i++)
                BuildCleanIslandMesh(IslandFbxs[i], IslandCleanMeshPaths[i]);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildPerimeterBuoys()
        {
            var prefab = BuildNavBuoyPrefab();
            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            var buoysRoot = GameObject.Find("WorldBackdrop/PerimeterBuoys");
            if (!buoysRoot) throw new InvalidOperationException("WorldBackdrop/PerimeterBuoys is missing from Main.unity.");
            for (var i = 0; i < buoysRoot.transform.childCount; i++)
                DressBuoy(buoysRoot.transform.GetChild(i), prefab, i);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Failed saving {MainScenePath}");
        }

        static void DressBuoy(Transform buoy, GameObject navBuoyPrefab, int index)
        {
            if (buoy.childCount == 1 && PrefabUtility.GetCorrespondingObjectFromSource(buoy.GetChild(0).gameObject) == navBuoyPrefab)
                return;
            for (var c = buoy.childCount - 1; c >= 0; c--)
                UnityEngine.Object.DestroyImmediate(buoy.GetChild(c).gameObject);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(navBuoyPrefab, buoy);
            visual.name = "NavBuoy";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(0f, index * 37f, 0f);
        }

        static GameObject BuildNavBuoyPrefab()
        {
            var materials = new[]
            {
                MakeLitMat("M_World_NavBuoyRed", new Color32(0xFF, 0x4D, 0x4D, 0xFF), 0.45f),
                MakeLitMat("M_World_NavBuoyWhite", new Color32(0xF4, 0xF0, 0xE6, 0xFF), 0.35f),
                MakeLitMat("M_World_NavBuoyMetal", new Color32(0x7D, 0x8B, 0x99, 0xFF), 0.5f),
                MakeLitMat("M_World_NavBuoyLamp", new Color32(0xF6, 0xC9, 0x45, 0xFF), 0.7f),
                MakeLitMat("M_World_NavBuoyFoam", new Color32(0xBF, 0xF1, 0xEE, 0xFF), 0.1f),
            };
            var lamp = materials[3];
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor", (Color)new Color32(0xF6, 0xC9, 0x45, 0xFF) * 1.6f);
            lamp.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(lamp);

            var mesh = SaveOrUpdateMeshAsset(BuildNavBuoyMesh(), NavBuoyMeshPath);

            var root = new GameObject("P_NavBuoy");
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = ShadowCastingMode.On;
            var saved = PrefabUtility.SaveAsPrefabAsset(root, NavBuoyPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return saved;
        }

        static Mesh BuildNavBuoyMesh()
        {
            const int red = 0, white = 1, metal = 2, lamp = 3, foam = 4;
            const int round = 40;
            var buoy = new PartMesh(5);
            var axis = Vector3.zero;

            buoy.Lathe(red, new[]
            {
                new Vector2(0f, -0.42f), new Vector2(0.30f, -0.42f), new Vector2(0.42f, -0.36f), new Vector2(0.50f, -0.24f),
                new Vector2(0.55f, -0.10f), new Vector2(0.58f, 0.02f), new Vector2(0.61f, 0.06f),
            }, round, axis, Vector3.up, Vector3.right);
            buoy.Lathe(white, new[]
            {
                new Vector2(0.61f, 0.06f), new Vector2(0.665f, 0.10f), new Vector2(0.685f, 0.15f), new Vector2(0.665f, 0.20f), new Vector2(0.61f, 0.235f),
            }, round, axis, Vector3.up, Vector3.right);
            buoy.Lathe(red, new[]
            {
                new Vector2(0.61f, 0.235f), new Vector2(0.55f, 0.26f), new Vector2(0.44f, 0.275f), new Vector2(0f, 0.285f),
            }, round, axis, Vector3.up, Vector3.right);
            buoy.Lathe(foam, Ellipse(0.62f, 0f, 0.085f, 0.035f, 16), round, axis, Vector3.up, Vector3.right);

            const float cageBottomY = 0.27f, cageTopY = 1.22f, cageBottomR = 0.36f, cageTopR = 0.15f;
            float CageRadius(float y) => Mathf.Lerp(cageBottomR, cageTopR, (y - cageBottomY) / (cageTopY - cageBottomY));
            for (var leg = 0; leg < 4; leg++)
            {
                var a = (leg + 0.5f) * Mathf.PI * 0.5f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                buoy.Tube(red, dir * cageBottomR + Vector3.up * cageBottomY, dir * cageTopR + Vector3.up * cageTopY, 0.035f, 0.028f, 10);
            }
            foreach (var ringY in new[] { 0.45f, 1.06f })
                buoy.Lathe(red, Ellipse(CageRadius(ringY), ringY, 0.022f, 0.022f, 10), 28, axis, Vector3.up, Vector3.right);

            const float bandLow = 0.62f, bandHigh = 0.90f, bandWall = 0.025f;
            var bandOuterLow = CageRadius(bandLow) + 0.06f;
            var bandOuterHigh = CageRadius(bandHigh) + 0.06f;
            buoy.Lathe(white, new[]
            {
                new Vector2(bandOuterLow, bandLow), new Vector2(bandOuterHigh, bandHigh),
                new Vector2(bandOuterHigh - bandWall, bandHigh), new Vector2(bandOuterLow - bandWall, bandLow), new Vector2(bandOuterLow, bandLow),
            }, round, axis, Vector3.up, Vector3.right);

            buoy.Lathe(red, new[] { new Vector2(0f, 1.20f), new Vector2(0.22f, 1.20f) }, round, axis, Vector3.up, Vector3.right);
            buoy.Lathe(red, new[] { new Vector2(0.22f, 1.20f), new Vector2(0.22f, 1.25f) }, round, axis, Vector3.up, Vector3.right);
            buoy.Lathe(red, new[] { new Vector2(0.22f, 1.25f), new Vector2(0f, 1.25f) }, round, axis, Vector3.up, Vector3.right);
            buoy.Lathe(metal, new[] { new Vector2(0.10f, 1.25f), new Vector2(0.10f, 1.31f), new Vector2(0f, 1.31f) }, 24, axis, Vector3.up, Vector3.right);
            buoy.Lathe(lamp, new[]
            {
                new Vector2(0.085f, 1.31f), new Vector2(0.095f, 1.36f), new Vector2(0.095f, 1.44f), new Vector2(0.085f, 1.49f),
            }, 24, axis, Vector3.up, Vector3.right);
            buoy.Lathe(red, new[]
            {
                new Vector2(0f, 1.49f), new Vector2(0.11f, 1.49f), new Vector2(0.10f, 1.53f), new Vector2(0.07f, 1.57f), new Vector2(0f, 1.59f),
            }, 24, axis, Vector3.up, Vector3.right);
            buoy.Tube(metal, new Vector3(0f, 1.58f, 0f), new Vector3(0f, 1.69f, 0f), 0.018f, 0.018f, 8);

            var topMark = new Vector2[13];
            for (var k = 0; k < topMark.Length; k++)
            {
                var phi = k * Mathf.PI / (topMark.Length - 1);
                topMark[k] = new Vector2(0.095f * Mathf.Sin(phi), 1.77f - 0.095f * Mathf.Cos(phi));
            }
            buoy.Lathe(red, topMark, 24, axis, Vector3.up, Vector3.right);

            return buoy.ToMesh("SM_NavBuoy");
        }

        static Vector2[] Ellipse(float centerR, float centerY, float radiusR, float radiusY, int steps)
        {
            var points = new Vector2[steps + 1];
            for (var k = 0; k <= steps; k++)
            {
                var phi = k * Mathf.PI * 2f / steps;
                points[k] = new Vector2(centerR + radiusR * Mathf.Sin(phi), centerY - radiusY * Mathf.Cos(phi));
            }
            return points;
        }

        sealed class PartMesh
        {
            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<int>[] tris;

            public PartMesh(int subMeshes)
            {
                tris = new List<int>[subMeshes];
                for (var i = 0; i < subMeshes; i++) tris[i] = new List<int>();
            }

            public void Lathe(int subMesh, Vector2[] profile, int segments, Vector3 origin, Vector3 up, Vector3 right)
            {
                var forward = Vector3.Cross(right, up);
                var ringStart = new int[profile.Length];
                for (var i = 0; i < profile.Length; i++)
                {
                    ringStart[i] = verts.Count;
                    if (profile[i].x < 1e-4f)
                    {
                        verts.Add(origin + up * profile[i].y);
                        continue;
                    }
                    for (var j = 0; j < segments; j++)
                    {
                        var a = j * Mathf.PI * 2f / segments;
                        verts.Add(origin + up * profile[i].y + (right * Mathf.Cos(a) + forward * Mathf.Sin(a)) * profile[i].x);
                    }
                }

                var t = tris[subMesh];
                for (var i = 0; i < profile.Length - 1; i++)
                {
                    var poleLow = profile[i].x < 1e-4f;
                    var poleHigh = profile[i + 1].x < 1e-4f;
                    if (poleLow && poleHigh) continue;
                    for (var j = 0; j < segments; j++)
                    {
                        var jn = (j + 1) % segments;
                        var a = poleLow ? ringStart[i] : ringStart[i] + j;
                        var b = poleLow ? ringStart[i] : ringStart[i] + jn;
                        var c = poleHigh ? ringStart[i + 1] : ringStart[i + 1] + j;
                        var d = poleHigh ? ringStart[i + 1] : ringStart[i + 1] + jn;
                        if (!poleLow) { t.Add(a); t.Add(c); t.Add(b); }
                        if (!poleHigh) { t.Add(b); t.Add(c); t.Add(d); }
                    }
                }
            }

            public void Tube(int subMesh, Vector3 from, Vector3 to, float fromRadius, float toRadius, int sides)
            {
                var up = (to - from).normalized;
                var right = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
                var length = (to - from).magnitude;
                Lathe(subMesh, new[]
                {
                    new Vector2(0f, 0f), new Vector2(fromRadius, 0f), new Vector2(toRadius, length), new Vector2(0f, length),
                }, sides, from, up, right);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(verts);
                mesh.subMeshCount = tris.Length;
                for (var i = 0; i < tris.Length; i++) mesh.SetTriangles(tris[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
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
            so.FindProperty("boundsSize").vector3Value = new Vector3(84f, 80f, 304f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(swim.gameObject);
        }
    }
}
