using System;
using System.Collections.Generic;
using ReefRescue.Player;
using ReefRescue.Reef;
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
        const string PalmFbxPath = "Assets/_Game/TrashBeach/Models/SK_PalmTree.fbx";
        const string MaterialsFolder = "Assets/_Game/Reef/Materials/World";

        [MenuItem("Reef Rescue/Build Boats, Water & World Backdrop")]
        public static void BuildAll()
        {
            var waterMesh = BuildWaterSurfaceMesh();
            UpdateWaterSurfacePrefab(waterMesh);
            var mats = EnsureWorldMaterials();
            var ferryPrefab = BuildFerryPrefab(mats);
            var boatPrefab = BuildFishingBoatPrefab(mats);

            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            try
            {
                ApplyWaterSurfaceInScene(waterMesh);
                BuildWorldBackdropInScene(ferryPrefab, boatPrefab, mats);
                EnsurePlayerBoundary();

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Failed saving {MainScenePath}");

                Debug.Log($"[BoatAndWorldBuilder] Built SM_WaterSurface ({waterMesh.vertexCount} verts), ferry & fishing boats, coastal town backdrop, islands, lighthouse & perimeter buoys.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BoatAndWorldBuilder] Failed: {ex}");
                throw;
            }
        }

        static Mesh BuildWaterSurfaceMesh()
        {
            // Non-uniform X and Z spacing: ultra-fine near beach shoreline (z in -4.5..12), wider to horizon (-280..280, z to 360)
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
                    if (waterMat.HasProperty("_SwashReach")) waterMat.SetFloat("_SwashReach", 0.05f);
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

        struct WorldMaterials
        {
            public Material navyHull;
            public Material whiteCabin;
            public Material coralTrim;
            public Material windowGlass;
            public Material woodDeck;
            public Material grassHill;
            public Material cliffRock;
            public Material sandIsland;
            public Material pastelCream;
            public Material pastelAqua;
            public Material pastelPeach;
            public Material terracottaRoof;
            public Material redBuoy;
        }

        static WorldMaterials EnsureWorldMaterials()
        {
            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
                AssetDatabase.CreateFolder("Assets/_Game/Reef/Materials", "World");

            return new WorldMaterials
            {
                navyHull = MakeLitMat("M_World_NavyHull", new Color(0.08f, 0.24f, 0.36f, 1f), 0.25f),
                whiteCabin = MakeLitMat("M_World_WhiteCabin", new Color(0.95f, 0.96f, 0.94f, 1f), 0.2f),
                coralTrim = MakeLitMat("M_World_CoralTrim", new Color(0.96f, 0.48f, 0.32f, 1f), 0.2f),
                windowGlass = MakeLitMat("M_World_Glass", new Color(0.24f, 0.62f, 0.72f, 1f), 0.75f),
                woodDeck = MakeLitMat("M_World_WoodDeck", new Color(0.56f, 0.37f, 0.22f, 1f), 0.1f),
                grassHill = MakeLitMat("M_World_GrassHill", new Color(0.32f, 0.62f, 0.36f, 1f), 0.05f),
                cliffRock = MakeLitMat("M_World_CliffRock", new Color(0.42f, 0.47f, 0.50f, 1f), 0.08f),
                sandIsland = MakeLitMat("M_World_SandIsland", new Color(0.90f, 0.79f, 0.58f, 1f), 0.05f),
                pastelCream = MakeLitMat("M_World_TownCream", new Color(0.94f, 0.89f, 0.78f, 1f), 0.08f),
                pastelAqua = MakeLitMat("M_World_TownAqua", new Color(0.56f, 0.82f, 0.83f, 1f), 0.08f),
                pastelPeach = MakeLitMat("M_World_TownPeach", new Color(0.96f, 0.72f, 0.54f, 1f), 0.08f),
                terracottaRoof = MakeLitMat("M_World_Roof", new Color(0.84f, 0.42f, 0.30f, 1f), 0.1f),
                redBuoy = MakeLitMat("M_World_RedBuoy", new Color(0.92f, 0.22f, 0.20f, 1f), 0.3f)
            };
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

        static GameObject BuildFerryPrefab(WorldMaterials mats)
        {
            var root = new GameObject("P_FerryBoat");
            root.AddComponent<BoatBob>();
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.4f, 0f);
            col.size = new Vector3(6.2f, 4.4f, 20f);

            // Hull lower & upper body
            AddPart("HullBase", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(5.6f, 1.8f, 18.5f), mats.navyHull);
            AddPart("HullBow", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.55f, 9.6f), new Vector3(4.0f, 1.9f, 3.4f), mats.navyHull, Quaternion.Euler(0f, 45f, 0f));
            AddPart("WaterlineStripe", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.45f, 0f), new Vector3(5.8f, 0.35f, 19.0f), mats.coralTrim);
            AddPart("MainDeck", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.75f, 0f), new Vector3(5.8f, 0.25f, 19.4f), mats.woodDeck);

            // Passenger lower & upper cabins
            AddPart("LowerCabin", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.85f, -0.8f), new Vector3(4.8f, 2.0f, 12.8f), mats.whiteCabin);
            AddPart("LowerWindowsL", PrimitiveType.Cube, root.transform, new Vector3(-2.42f, 3.0f, -0.8f), new Vector3(0.08f, 0.85f, 10.6f), mats.windowGlass);
            AddPart("LowerWindowsR", PrimitiveType.Cube, root.transform, new Vector3(2.42f, 3.0f, -0.8f), new Vector3(0.08f, 0.85f, 10.6f), mats.windowGlass);

            AddPart("UpperDeckFloor", PrimitiveType.Cube, root.transform, new Vector3(0f, 3.95f, -0.6f), new Vector3(5.1f, 0.22f, 13.8f), mats.coralTrim);
            AddPart("Wheelhouse", PrimitiveType.Cube, root.transform, new Vector3(0f, 4.95f, 2.6f), new Vector3(4.0f, 1.8f, 4.6f), mats.whiteCabin);
            AddPart("BridgeVisor", PrimitiveType.Cube, root.transform, new Vector3(0f, 5.15f, 3.1f), new Vector3(4.12f, 0.8f, 3.9f), mats.windowGlass);
            AddPart("CabinRoof", PrimitiveType.Cube, root.transform, new Vector3(0f, 5.95f, 2.5f), new Vector3(4.3f, 0.24f, 5.0f), mats.whiteCabin);

            // Twin funnels & mast
            AddPart("FunnelL", PrimitiveType.Cylinder, root.transform, new Vector3(-1.1f, 5.2f, -4.4f), new Vector3(0.75f, 1.3f, 0.75f), mats.navyHull);
            AddPart("FunnelCapL", PrimitiveType.Cylinder, root.transform, new Vector3(-1.1f, 6.2f, -4.4f), new Vector3(0.78f, 0.3f, 0.78f), mats.coralTrim);
            AddPart("FunnelR", PrimitiveType.Cylinder, root.transform, new Vector3(1.1f, 5.2f, -4.4f), new Vector3(0.75f, 1.3f, 0.75f), mats.navyHull);
            AddPart("FunnelCapR", PrimitiveType.Cylinder, root.transform, new Vector3(1.1f, 6.2f, -4.4f), new Vector3(0.78f, 0.3f, 0.78f), mats.coralTrim);
            AddPart("RadarMast", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 6.9f, 2.8f), new Vector3(0.16f, 0.9f, 0.16f), mats.whiteCabin);

            // Railings & benches
            AddPart("BowRail", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.25f, 9.1f), new Vector3(4.4f, 0.12f, 0.12f), mats.whiteCabin);
            AddPart("SideRailL", PrimitiveType.Cube, root.transform, new Vector3(-2.82f, 2.25f, 0f), new Vector3(0.12f, 0.12f, 18.2f), mats.whiteCabin);
            AddPart("SideRailR", PrimitiveType.Cube, root.transform, new Vector3(2.82f, 2.25f, 0f), new Vector3(0.12f, 0.12f, 18.2f), mats.whiteCabin);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, FerryPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        static GameObject BuildFishingBoatPrefab(WorldMaterials mats)
        {
            var root = new GameObject("P_FishingBoat");
            root.AddComponent<BoatBob>();
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(2.8f, 2.2f, 7.6f);

            AddPart("Hull", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.3f, 0f), new Vector3(2.5f, 1.1f, 6.8f), mats.whiteCabin);
            AddPart("HullTrim", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.85f, 0f), new Vector3(2.62f, 0.24f, 7.0f), mats.pastelAqua);
            AddPart("Deck", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.95f, 0f), new Vector3(2.3f, 0.14f, 6.4f), mats.woodDeck);
            AddPart("Cabin", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.65f, 0.7f), new Vector3(1.8f, 1.3f, 2.2f), mats.whiteCabin);
            AddPart("CabinWindow", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.8f, 0.7f), new Vector3(1.86f, 0.5f, 1.6f), mats.windowGlass);
            AddPart("Canopy", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.38f, 0.4f), new Vector3(2.1f, 0.14f, 3.0f), mats.coralTrim);
            AddPart("Mast", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 2.8f, 2.3f), new Vector3(0.10f, 1.8f, 0.10f), mats.woodDeck);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, FishingBoatPrefabPath);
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
            Quaternion? localRot = null)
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
            if (mr && mat) mr.sharedMaterial = mat;
            return go;
        }

        static void BuildWorldBackdropInScene(GameObject ferryPrefab, GameObject boatPrefab, WorldMaterials mats)
        {
            var existing = GameObject.Find("WorldBackdrop");
            if (existing) UnityEngine.Object.DestroyImmediate(existing);

            var root = new GameObject("WorldBackdrop");

            // 1. Boats & Ferries in the Bay
            var boatsRoot = new GameObject("Boats");
            boatsRoot.transform.SetParent(root.transform, false);
            var ferryMain = (GameObject)PrefabUtility.InstantiatePrefab(ferryPrefab, boatsRoot.transform);
            ferryMain.name = "Ferry_BayCruise";
            ferryMain.transform.position = new Vector3(25f, -0.22f, 58f);
            ferryMain.transform.rotation = Quaternion.Euler(0f, -38f, 0f);

            var ferryOuter = (GameObject)PrefabUtility.InstantiatePrefab(ferryPrefab, boatsRoot.transform);
            ferryOuter.name = "Ferry_OuterChannel";
            ferryOuter.transform.position = new Vector3(-42f, -0.22f, 88f);
            ferryOuter.transform.rotation = Quaternion.Euler(0f, 62f, 0f);

            var boatL = (GameObject)PrefabUtility.InstantiatePrefab(boatPrefab, boatsRoot.transform);
            boatL.name = "FishingBoat_West";
            boatL.transform.position = new Vector3(-22f, -0.16f, 22f);
            boatL.transform.rotation = Quaternion.Euler(0f, 28f, 0f);

            var boatR = (GameObject)PrefabUtility.InstantiatePrefab(boatPrefab, boatsRoot.transform);
            boatR.name = "SnorkelBoat_East";
            boatR.transform.position = new Vector3(23f, -0.16f, 26f);
            boatR.transform.rotation = Quaternion.Euler(0f, -24f, 0f);

            // 2. Coastal Town & Rolling Green Hills behind the Beach (z = -46 .. -135)
            var townRoot = new GameObject("CoastalTownAndHills");
            townRoot.transform.SetParent(root.transform, false);

            // Broad coastal ground shelf connecting seamlessly behind Beach
            AddPart("TownGround", PrimitiveType.Cube, townRoot.transform, new Vector3(0f, -0.5f, -86f), new Vector3(240f, 2f, 100f), mats.grassHill);
            AddPart("BoardwalkRoad", PrimitiveType.Cube, townRoot.transform, new Vector3(0f, 0.56f, -44f), new Vector3(110f, 0.25f, 8f), mats.pastelCream);

            var rng = new System.Random(1402);
            Material[] buildingWalls = { mats.pastelCream, mats.pastelAqua, mats.pastelPeach, mats.whiteCabin };
            for (var i = 0; i < 24; i++)
            {
                var bx = -64f + i * 5.6f + ((float)rng.NextDouble() - 0.5f) * 1.4f;
                var bz = -54f - (i % 3) * 11f - (float)rng.NextDouble() * 5f;
                var w = 3.8f + (float)rng.NextDouble() * 3.0f;
                var h = 3.2f + (i % 4 == 0 ? 5.5f : (float)rng.NextDouble() * 3.8f);
                var d = 3.6f + (float)rng.NextDouble() * 2.4f;
                var wallMat = buildingWalls[i % buildingWalls.Length];

                var bldg = AddPart($"TownBuilding_{i:00}", PrimitiveType.Cube, townRoot.transform, new Vector3(bx, 0.5f + h * 0.5f, bz), new Vector3(w, h, d), wallMat);
                AddPart($"Roof_{i:00}", PrimitiveType.Cube, bldg.transform, new Vector3(0f, 0.54f, 0f), new Vector3(1.06f, 0.14f, 1.06f), mats.terracottaRoof);
                AddPart($"Window_{i:00}", PrimitiveType.Cube, bldg.transform, new Vector3(0f, 0.1f, 0.51f), new Vector3(0.65f, 0.35f, 0.04f), mats.windowGlass);
            }

            // Rolling coastal hills framing background skyline
            for (var i = 0; i < 11; i++)
            {
                var hx = -115f + i * 23f;
                var hz = -95f - (i % 2) * 18f;
                var radius = 26f + (i % 3) * 10f;
                var height = 14f + (i % 4) * 5.5f;
                AddPart($"CoastalHill_{i:00}", PrimitiveType.Sphere, townRoot.transform, new Vector3(hx, 0f, hz), new Vector3(radius, height, radius * 0.85f), mats.grassHill);
            }

            // Scatter background palm trees along the town promenade
            var palmAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PalmFbxPath);
            if (palmAsset)
            {
                for (var i = 0; i < 12; i++)
                {
                    var px = -48f + i * 8.6f;
                    var pz = -40f - (i % 2) * 5.5f;
                    var palm = (GameObject)PrefabUtility.InstantiatePrefab(palmAsset, townRoot.transform);
                    palm.name = $"TownPalm_{i:00}";
                    palm.transform.position = new Vector3(px, 0.5f, pz);
                    palm.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
                    var s = 0.9f + (i % 3) * 0.2f;
                    palm.transform.localScale = new Vector3(s, s, s);
                }
            }

            // 3. Left & Right Headland Peninsulas framing all 3 zones along Z = -24 .. 265
            var headlandsRoot = new GameObject("BayHeadlands");
            headlandsRoot.transform.SetParent(root.transform, false);
            for (var side = -1; side <= 1; side += 2)
            {
                var label = side < 0 ? "West" : "East";
                for (var k = 0; k < 12; k++)
                {
                    var hx = side * (54f + (k % 3) * 7f + k * 2.5f);
                    var hz = -24f + k * 24f;
                    var sx = 24f + (k % 2) * 8f;
                    var sy = 9f + (k % 3) * 4.5f;
                    var sz = 28f;
                    AddPart($"HeadlandCliff_{label}_{k}", PrimitiveType.Sphere, headlandsRoot.transform, new Vector3(hx, 1.5f, hz), new Vector3(sx, sy, sz), mats.cliffRock);
                    AddPart($"HeadlandCap_{label}_{k}", PrimitiveType.Sphere, headlandsRoot.transform, new Vector3(hx, sy * 0.35f + 1.5f, hz), new Vector3(sx * 0.88f, sy * 0.65f, sz * 0.88f), mats.grassHill);
                    AddPart($"HeadlandBeach_{label}_{k}", PrimitiveType.Cylinder, headlandsRoot.transform, new Vector3(hx - side * sx * 0.35f, -0.3f, hz), new Vector3(10f, 0.6f, 14f), mats.sandIsland);
                }
            }

            // 4. Distant Tropical Islands & Coastal Lighthouse across the Horizon beyond Zone 3 (z = 295 .. 345)
            var islandsRoot = new GameObject("HorizonIslandsAndLighthouse");
            islandsRoot.transform.SetParent(root.transform, false);

            BuildIsland(islandsRoot.transform, "Island_WestLighthouse", new Vector3(-68f, -0.4f, 298f), 40f, 16f, mats, palmAsset);
            BuildIsland(islandsRoot.transform, "Island_Center", new Vector3(14f, -0.4f, 338f), 52f, 20f, mats, palmAsset);
            BuildIsland(islandsRoot.transform, "Island_East", new Vector3(88f, -0.4f, 310f), 44f, 17f, mats, palmAsset);

            // Stylized Red & White Lighthouse on West Island
            var lh = new GameObject("CoastalLighthouse");
            lh.transform.SetParent(islandsRoot.transform, false);
            lh.transform.position = new Vector3(-62f, 5.8f, 294f);
            AddPart("TowerWhite1", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 2f, 0f), new Vector3(3.2f, 2f, 3.2f), mats.whiteCabin);
            AddPart("TowerRed", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 5.5f, 0f), new Vector3(2.8f, 1.5f, 2.8f), mats.redBuoy);
            AddPart("TowerWhite2", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 8.5f, 0f), new Vector3(2.5f, 1.5f, 2.5f), mats.whiteCabin);
            AddPart("LanternGlass", PrimitiveType.Cylinder, lh.transform, new Vector3(0f, 10.6f, 0f), new Vector3(2.0f, 0.9f, 2.0f), mats.windowGlass);
            AddPart("LanternCap", PrimitiveType.Sphere, lh.transform, new Vector3(0f, 11.7f, 0f), new Vector3(2.4f, 1.4f, 2.4f), mats.redBuoy);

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
                AddPart("Beacon", PrimitiveType.Sphere, buoy.transform, new Vector3(0f, 1.08f, 0f), new Vector3(0.32f, 0.32f, 0.32f), mats.coralTrim);
            }

            EditorUtility.SetDirty(root);
        }

        static void BuildIsland(Transform parent, string name, Vector3 pos, float radius, float height, WorldMaterials mats, GameObject palmAsset)
        {
            var island = new GameObject(name);
            island.transform.SetParent(parent, false);
            island.transform.position = pos;
            AddPart("SandShore", PrimitiveType.Cylinder, island.transform, new Vector3(0f, 0.2f, 0f), new Vector3(radius * 1.15f, 0.7f, radius), mats.sandIsland);
            AddPart("PeakMain", PrimitiveType.Sphere, island.transform, new Vector3(0f, 1.5f, 0f), new Vector3(radius * 0.82f, height, radius * 0.75f), mats.grassHill);
            AddPart("PeakSub", PrimitiveType.Sphere, island.transform, new Vector3(radius * 0.28f, 1.0f, -radius * 0.14f), new Vector3(radius * 0.52f, height * 0.68f, radius * 0.5f), mats.cliffRock);
            if (palmAsset)
            {
                for (var i = 0; i < 3; i++)
                {
                    var p = (GameObject)PrefabUtility.InstantiatePrefab(palmAsset, island.transform);
                    p.name = $"IslandPalm_{i}";
                    p.transform.localPosition = new Vector3((i - 1) * radius * 0.18f, height * 0.35f, (i % 2) * 3f);
                    p.transform.localScale = Vector3.one * 1.35f;
                }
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
            so.FindProperty("boundsSize").vector3Value = new Vector3(92f, 80f, 308f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(swim.gameObject);
        }
    }
}
