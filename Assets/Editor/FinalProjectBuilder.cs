using System;
using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Creatures;
using ReefRescue.Player;
using ReefRescue.Reef;
using ReefRescue.Story;
using ReefRescue.Townsfolk;
using ReefRescue.TrashBeach;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ReefRescue.Editor
{
    public static class FinalProjectBuilder
    {
        const string MainScenePath = "Assets/Scenes/Main.unity";
        const string DockPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_Dock.prefab";
        const string PlayerPrefabPath = "Assets/_Game/Player/Player.prefab";
        const string ShopAssetPath = "Assets/_Game/TrashBeach/Data/SO_Shop.asset";
        const string StoryTuningPath = "Assets/_Game/Story/Data/SO_StoryTuning.asset";
        const string CreatureStatsPath = "Assets/_Game/Creatures/Data/SO_CreatureStats.asset";
        const string ZoneSettingsPath = "Assets/_Game/Reef/Data/SO_ZoneSettings.asset";
        const string InputActionsGuid = "052faaac586de48259a63d0c4782560b";
        const string CausticsMatPath = "Assets/_Game/Reef/Materials/M_Caustics.mat";
        const string SlopeMatPath = "Assets/_Game/Reef/Materials/M_LagoonSlope.mat";
        const string RockDropOffMatPath = "Assets/_Game/Reef/Materials/World/M_World_CliffRock.mat";

        const string Zone1ReefPath = "Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab";
        const string Zone2GardenPath = "Assets/_Game/Reef/Prefabs/P_Zone2_Garden.prefab";
        const string Zone3DropOffPath = "Assets/_Game/Reef/Prefabs/P_Zone3_DropOff.prefab";
        const string Zone1AtmoPath = "Assets/_Game/Reef/Prefabs/P_Zone1_Atmosphere.prefab";
        const string Zone2AtmoPath = "Assets/_Game/Reef/Prefabs/P_Zone2_Atmosphere.prefab";
        const string Zone3AtmoPath = "Assets/_Game/Reef/Prefabs/P_Zone3_Atmosphere.prefab";

        const string TurtlePrefabPath = "Assets/_Game/Creatures/Prefabs/P_TurtleGhostNet.prefab";
        const string TurtleCtrlPath = "Assets/_Game/Creatures/Animations/AC_SeaTurtle.controller";
        const string IvanCtrlPath = "Assets/_Game/Player/Animations/AC_Ivan.controller";

        const string SarisShackPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_SarisShack.prefab";
        const string ClinicPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_Clinic.prefab";
        const string PalmTreePrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_PalmTree.prefab";
        const string BeachPalmLeaningPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_BeachPalmLeaning.prefab";
        const string BeachAlmondTreePrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_BeachAlmondTree.prefab";
        const string DrainTrapPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_DrainTrashTrap.prefab";
        const string CupStandPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_CupDepositStand.prefab";
        const string NetBinPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_NetDropOffBin.prefab";
        const string RecyclingStationPath = "Assets/_Game/TrashBeach/Prefabs/P_RecyclingStation.prefab";

        const string BeachTouristPrefabPath = "Assets/_Game/Townsfolk/Prefabs/P_BeachTourist.prefab";
        const string SnorkelTouristPrefabPath = "Assets/_Game/Townsfolk/Prefabs/P_SnorkelTourist.prefab";

        const string StoryOverlaysUiPrefabPath = "Assets/_Game/Story/UI/P_StoryOverlaysUI.prefab";

        [MenuItem("Reef Rescue/Build Complete Project")]
        public static void BuildAll()
        {
            LagoonSlopeBuilder.BuildAndApply();
            BoatAndWorldBuilder.BuildAll();
            PlayerRigPolishBuilder.ApplyAll();

            var tuning = EnsureStoryTuningAsset();
            UpgradeShopDataAsset();
            UpgradePlayerPrefab();
            UpgradeRecyclingStationPrefab();
            BuildZone3ProfilesAndPrefabs();
            FixZone1AndZone2Prefabs();
            BuildTurtleAndGhostNetPrefab();
            BuildStormDrainPipeBuried();
            BuildBeachAndPelangiPrefabs();
            BuildTouristPrefabs();
            BuildStoryOverlaysUiPrefab();

            WorldPolishBuilder.ApplyAll();
            EnsureIvanAnimatorHasTangledState();

            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            try
            {
                FixWorldBarrierAndScrapBarge();
                BuildDockFoundationToSand();
                BuildTerrainBridges();
                ConfigureLifeguardTowerCrouchColliders();
                PlaceBeachPropsTownsfolkAndTourists();
                PlaceZone2Zone3AndStormDrain();
                PopulateCreaturesAcrossAllZones();
                PopulateAllFifteenTrashTypes();
                RelocateDockAndDryTrashUnderwater();
                GroundPlayerAndShoreSpawns();
                ReefEnvironmentArt.Apply();
                WireFullStoryEndingAndSaveSystem(tuning);

                StoryCutsceneBuilder.ApplyInScene();
                SpeedboatBuilder.ApplyInScene();
                AudioSettingsBuilder.ApplyInScene();

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Failed saving {MainScenePath}");

                Debug.Log("[FinalProjectBuilder] Complete Reef Rescue world, story, 3 zones, dock foundation, 15 trash types, and endings wired cleanly.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FinalProjectBuilder] Failed: {ex}");
                throw;
            }
        }

        [MenuItem("Reef Rescue/Build Windows Standalone")]
        public static void BuildWindowsPlayer()
        {
            var outDir = "Builds/ReefRescue";
            System.IO.Directory.CreateDirectory(outDir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = $"{outDir}/ReefRescue.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows Standalone build failed: {report.summary.result} (errors={report.summary.totalErrors})");
            Debug.Log($"[FinalProjectBuilder] Windows Standalone build succeeded: {options.locationPathName} ({report.summary.totalSize} bytes)");
        }

        static StoryTuning EnsureStoryTuningAsset()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Story/Data"))
                AssetDatabase.CreateFolder("Assets/_Game/Story", "Data");
            var asset = AssetDatabase.LoadAssetAtPath<StoryTuning>(StoryTuningPath);
            if (!asset)
            {
                asset = ScriptableObject.CreateInstance<StoryTuning>();
                AssetDatabase.CreateAsset(asset, StoryTuningPath);
                AssetDatabase.SaveAssets();
            }
            AssetDatabase.ImportAsset(StoryTuningPath);
            return AssetDatabase.LoadAssetAtPath<StoryTuning>(StoryTuningPath);
        }

        static void UpgradeShopDataAsset()
        {
            var shop = AssetDatabase.LoadAssetAtPath<ShopSettings>(ShopAssetPath);
            if (!shop) throw new InvalidOperationException($"Missing {ShopAssetPath}");

            Texture2D Icon(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Game/Player/Textures/Icons/{file}.png");

            var so = new SerializedObject(shop);
            var upgradesProp = so.FindProperty("upgrades");
            upgradesProp.arraySize = 6;

            void SetEntry(
                int idx,
                UpgradeKind kind,
                string title,
                string tagline,
                string desc,
                string statLabel,
                string statFormat,
                string buyLabel,
                string boughtTitle,
                string boughtDetail,
                Texture2D icon,
                float[] vals,
                int[] costs,
                string ownedText = "Equipped",
                string unownedText = "Not owned")
            {
                var el = upgradesProp.GetArrayElementAtIndex(idx);
                el.FindPropertyRelative("kind").enumValueIndex = (int)kind;
                el.FindPropertyRelative("title").stringValue = title;
                el.FindPropertyRelative("tagline").stringValue = tagline;
                el.FindPropertyRelative("description").stringValue = desc;
                el.FindPropertyRelative("statLabel").stringValue = statLabel;
                el.FindPropertyRelative("statFormat").stringValue = statFormat;
                el.FindPropertyRelative("buyLabel").stringValue = buyLabel;
                el.FindPropertyRelative("boughtTitle").stringValue = boughtTitle;
                el.FindPropertyRelative("boughtDetail").stringValue = boughtDetail;
                el.FindPropertyRelative("ownedStatText").stringValue = ownedText;
                el.FindPropertyRelative("unownedStatText").stringValue = unownedText;
                el.FindPropertyRelative("icon").objectReferenceValue = icon;

                var vProp = el.FindPropertyRelative("values");
                vProp.arraySize = vals.Length;
                for (var i = 0; i < vals.Length; i++) vProp.GetArrayElementAtIndex(i).floatValue = vals[i];

                var cProp = el.FindPropertyRelative("costs");
                cProp.arraySize = costs.Length;
                for (var i = 0; i < costs.Length; i++) cProp.GetArrayElementAtIndex(i).intValue = costs[i];
            }

            SetEntry(0, UpgradeKind.Tank, "Oxygen tank", "Stay underwater longer",
                "Stay underwater longer on deeper dives to reach Coral Garden and the Drop-Off.",
                "OXYGEN CAPACITY", "{0:0} s", "UPGRADE TANK", "TANK UPGRADED", "New capacity equipped",
                Icon("T_IconDiveTank"), new[] { 60f, 75f, 90f, 120f }, new[] { 80, 140, 220 });

            SetEntry(1, UpgradeKind.Bag, "Dive bag", "Carry more trash",
                "Carry more trash per dive before swimming back to the sorting bins.",
                "BAG SPACE", "{0:0} items", "UPGRADE BAG", "BAG UPGRADED", "More room for trash",
                Icon("T_IconDiveBag"), new[] { 6f, 8f, 10f, 12f }, new[] { 60, 120, 200 });

            SetEntry(2, UpgradeKind.Fins, "Fins", "Swim faster",
                "Push faster through currents across the lagoon, coral garden, and drop-off.",
                "SWIM SPEED", "x{0:0.0}", "UPGRADE FINS", "FINS UPGRADED", "Faster strokes equipped",
                Icon("T_IconFins"), new[] { 1f, 1.2f, 1.4f }, new[] { 70, 150 });

            SetEntry(3, UpgradeKind.Torch, "Dive torch", "Light deep waters",
                "Press [F] underwater to illuminate dark caves and spot hidden marine debris.",
                "STATUS", "{0}", "BUY TORCH", "TORCH EQUIPPED", "Press [F] underwater",
                Icon("T_IconTorch"), new[] { 0f, 1f }, new[] { 90 });

            SetEntry(4, UpgradeKind.Armor, "Dive armour", "Block creature stings",
                "Absorbs jellyfish stings and pufferfish spikes until durability runs out; repairable here.",
                "DURABILITY", "{0:0} HP", "BUY DIVE ARMOUR", "ARMOUR EQUIPPED", "Stings & spikes blocked",
                Icon("T_IconDiveArmor"), new[] { 0f, 60f }, new[] { 100 });

            SetEntry(5, UpgradeKind.DangerGoggles, "Danger goggles", "Spot sea hazards",
                "Highlights dangerous jellyfish and pufferfish with a glowing warning outline through fog.",
                "STATUS", "{0}", "BUY DANGER GOGGLES", "GOGGLES EQUIPPED", "Hazards highlighted in fog",
                Icon("T_IconDangerGoggles"), new[] { 0f, 1f }, new[] { 130 });

            so.FindProperty("armorRepairCost").intValue = 40;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(shop);
            AssetDatabase.SaveAssets();
        }

        static void UpgradePlayerPrefab()
        {
            var stats = AssetDatabase.LoadAssetAtPath<CreatureStats>(CreatureStatsPath);
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var armor = root.GetComponent<Armor>();
                if (!armor) armor = root.AddComponent<Armor>();
                var soArmor = new SerializedObject(armor);
                soArmor.FindProperty("stats").objectReferenceValue = stats;
                soArmor.FindProperty("equipOnStart").boolValue = false;
                soArmor.ApplyModifiedPropertiesWithoutUndo();

                var goggles = root.GetComponent<DangerGoggles>();
                if (!goggles) goggles = root.AddComponent<DangerGoggles>();
                var soGoggles = new SerializedObject(goggles);
                soGoggles.FindProperty("equipOnStart").boolValue = false;
                soGoggles.ApplyModifiedPropertiesWithoutUndo();

                var wb = root.GetComponent<WorldBoundary>();
                if (!wb) wb = root.AddComponent<WorldBoundary>();
                var soWb = new SerializedObject(wb);
                soWb.FindProperty("boundsCenter").vector3Value = new Vector3(0f, -8f, 114f);
                soWb.FindProperty("boundsSize").vector3Value = new Vector3(84f, 80f, 304f);
                soWb.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void UpgradeRecyclingStationPrefab()
        {
            const string matDir = "Assets/_Game/TrashBeach/Materials";
            var cabinetMat = EnsureLitColorMaterial($"{matDir}/M_RecycleCabinetBody.mat", "M_RecycleCabinetBody", new Color(0.086f, 0.235f, 0.302f, 1f), 0.22f);
            var trimMat = EnsureLitColorMaterial($"{matDir}/M_RecycleCabinetTrim.mat", "M_RecycleCabinetTrim", new Color(0.239f, 0.357f, 0.412f, 1f), 0.25f);
            var plinthMat = EnsureLitColorMaterial($"{matDir}/M_RecyclePlinth.mat", "M_RecyclePlinth", new Color(0.431f, 0.471f, 0.486f, 1f), 0.12f);
            var slotDarkMat = EnsureLitColorMaterial($"{matDir}/M_RecycleSlotDark.mat", "M_RecycleSlotDark", new Color(0.043f, 0.090f, 0.118f, 1f), 0.05f);

            var titleFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Game/Core/Fonts/Fredoka-SemiBold SDF.asset");
            var labelFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Game/Core/Fonts/Nunito-Bold SDF.asset") ?? titleFont;

            var sections = new[]
            {
                (bin: BinType.Plastic,   name: "Bin_Plastic",   label: "PLASTIC",   keyNum: "1", x: -1.41f, color: new Color(1.00f, 0.824f, 0.247f, 1f), matPath: $"{matDir}/M_RecyclePlastic.mat",   iconPath: $"{matDir}/M_BinIcon_Plastic.mat"),
                (bin: BinType.Metal,     name: "Bin_Metal",     label: "METAL",     keyNum: "2", x: -0.47f, color: new Color(0.239f, 0.545f, 1.00f, 1f), matPath: $"{matDir}/M_RecycleMetal.mat",     iconPath: $"{matDir}/M_BinIcon_Metal.mat"),
                (bin: BinType.Glass,     name: "Bin_Glass",     label: "GLASS",     keyNum: "3", x:  0.47f, color: new Color(0.235f, 0.769f, 0.486f, 1f), matPath: $"{matDir}/M_RecycleGlass.mat",     iconPath: $"{matDir}/M_BinIcon_Glass.mat"),
                (bin: BinType.Hazardous, name: "Bin_Hazardous", label: "HAZARDOUS", keyNum: "4", x:  1.41f, color: new Color(1.00f, 0.302f, 0.302f, 1f), matPath: $"{matDir}/M_RecycleHazardous.mat", iconPath: $"{matDir}/M_BinIcon_Hazardous.mat"),
            };

            var root = PrefabUtility.LoadPrefabContents(RecyclingStationPath);
            try
            {
                for (var i = root.transform.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

                var station = root.GetComponent<TrashStation>();
                if (!station) station = root.AddComponent<TrashStation>();
                var soStation = new SerializedObject(station);
                soStation.FindProperty("kind").enumValueIndex = (int)StationKind.Recycling;
                soStation.ApplyModifiedPropertiesWithoutUndo();

                var trig = root.GetComponent<BoxCollider>();
                if (!trig) trig = root.AddComponent<BoxCollider>();
                trig.isTrigger = true;
                trig.center = new Vector3(0f, 1.05f, 0f);
                trig.size = new Vector3(4.6f, 2.2f, 2.9f);

                var lidAnim = root.GetComponent<BinLidAnimator>();
                if (!lidAnim) lidAnim = root.AddComponent<BinLidAnimator>();

                GameObject AddVisualBox(string objName, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = objName;
                    go.transform.SetParent(parent, false);
                    go.transform.localPosition = localPos;
                    go.transform.localScale = localScale;
                    UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                    var mr = go.GetComponent<MeshRenderer>();
                    if (mr && mat) mr.sharedMaterial = mat;
                    return go;
                }

                void AddTmpText(string objName, Transform parent, string text, Vector3 localPos, float yaw, Vector2 sizeDelta, float fontSize, Color color, TMPro.TMP_FontAsset font)
                {
                    var go = new GameObject(objName);
                    go.transform.SetParent(parent, false);
                    var tmp = go.AddComponent<TMPro.TextMeshPro>();
                    var rt = go.GetComponent<RectTransform>();
                    rt.localPosition = localPos;
                    rt.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    rt.sizeDelta = sizeDelta;
                    tmp.text = text;
                    tmp.font = font;
                    tmp.fontSize = fontSize;
                    tmp.color = color;
                    tmp.alignment = TMPro.TextAlignmentOptions.Center;
                    tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                    var mr = go.GetComponent<MeshRenderer>();
                    if (mr)
                    {
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                    }
                }

                void AddQuadIcon(string objName, Transform parent, Vector3 localPos, float yaw, Vector3 scale, Material mat)
                {
                    if (!mat) return;
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    q.name = objName;
                    q.transform.SetParent(parent, false);
                    q.transform.localPosition = localPos;
                    q.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    q.transform.localScale = scale;
                    UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                    var mr = q.GetComponent<MeshRenderer>();
                    if (mr)
                    {
                        mr.sharedMaterial = mat;
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }

                var cabinet = new GameObject("UnifiedBinCabinet");
                cabinet.transform.SetParent(root.transform, false);
                var solidCol = cabinet.AddComponent<BoxCollider>();
                solidCol.isTrigger = false;
                solidCol.center = new Vector3(0f, 0.72f, 0f);
                solidCol.size = new Vector3(3.94f, 1.44f, 1.16f);

                AddVisualBox("BasePlinth", cabinet.transform, new Vector3(0f, -0.075f, 0f), new Vector3(3.96f, 0.35f, 1.14f), plinthMat);
                AddVisualBox("BodyEnclosure", cabinet.transform, new Vector3(0f, 0.62f, 0f), new Vector3(3.84f, 1.06f, 1.04f), cabinetMat);
                AddVisualBox("SideWall_Left", cabinet.transform, new Vector3(-1.90f, 0.66f, 0f), new Vector3(0.08f, 1.14f, 1.08f), trimMat);
                AddVisualBox("SideWall_Right", cabinet.transform, new Vector3(1.90f, 0.66f, 0f), new Vector3(0.08f, 1.14f, 1.08f), trimMat);
                AddVisualBox("Divider_1", cabinet.transform, new Vector3(-0.94f, 0.66f, 0f), new Vector3(0.06f, 1.12f, 1.08f), trimMat);
                AddVisualBox("Divider_2", cabinet.transform, new Vector3(0.0f, 0.66f, 0f), new Vector3(0.06f, 1.12f, 1.08f), trimMat);
                AddVisualBox("Divider_3", cabinet.transform, new Vector3(0.94f, 0.66f, 0f), new Vector3(0.06f, 1.12f, 1.08f), trimMat);
                AddVisualBox("HeaderPost_Left", cabinet.transform, new Vector3(-1.86f, 1.44f, -0.24f), new Vector3(0.10f, 1.72f, 0.10f), trimMat);
                AddVisualBox("HeaderPost_Right", cabinet.transform, new Vector3(1.86f, 1.44f, -0.24f), new Vector3(0.10f, 1.72f, 0.10f), trimMat);
                AddVisualBox("SignBoardBacking", cabinet.transform, new Vector3(0f, 1.74f, -0.24f), new Vector3(3.82f, 0.96f, 0.08f), cabinetMat);
                AddVisualBox("HeaderCap", cabinet.transform, new Vector3(0f, 2.26f, -0.20f), new Vector3(3.98f, 0.10f, 0.34f), trimMat);
                AddVisualBox("SignTitleBar", cabinet.transform, new Vector3(0f, 2.02f, -0.24f), new Vector3(3.74f, 0.28f, 0.10f), trimMat);

                AddTmpText("MainTitle_Ocean", cabinet.transform, "RECYCLING BIN", new Vector3(0f, 2.02f, -0.182f), 180f, new Vector2(3.6f, 0.26f), 2.15f, Color.white, titleFont);
                AddTmpText("MainTitle_Beach", cabinet.transform, "RECYCLING BIN", new Vector3(0f, 2.02f, -0.298f), 0f, new Vector2(3.6f, 0.26f), 2.15f, Color.white, titleFont);

                var lidPivots = new Transform[sections.Length];
                for (var i = 0; i < sections.Length; i++)
                {
                    var s = sections[i];
                    var secMat = EnsureLitColorMaterial(s.matPath, System.IO.Path.GetFileNameWithoutExtension(s.matPath), s.color, 0.35f);
                    var iconMat = AssetDatabase.LoadAssetAtPath<Material>(s.iconPath);

                    var secGo = new GameObject(s.name);
                    secGo.transform.SetParent(root.transform, false);
                    secGo.transform.localPosition = new Vector3(s.x, 0f, 0f);

                    AddVisualBox("TopCollar", secGo.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.84f, 0.05f, 0.92f), secMat);
                    AddVisualBox("ChuteRecess", secGo.transform, new Vector3(0f, 1.155f, 0.04f), new Vector3(0.72f, 0.06f, 0.68f), slotDarkMat);
                    AddVisualBox("FrontBand", secGo.transform, new Vector3(0f, 0.92f, 0.525f), new Vector3(0.82f, 0.16f, 0.03f), secMat);
                    AddVisualBox("BackBand", secGo.transform, new Vector3(0f, 0.92f, -0.525f), new Vector3(0.82f, 0.16f, 0.03f), secMat);
                    AddVisualBox("FrontPlate", secGo.transform, new Vector3(0f, 0.56f, 0.525f), new Vector3(0.78f, 0.24f, 0.02f), secMat);
                    AddVisualBox("BackPlate", secGo.transform, new Vector3(0f, 0.56f, -0.525f), new Vector3(0.78f, 0.24f, 0.02f), secMat);

                    var darkLabel = s.bin == BinType.Plastic ? new Color(0.10f, 0.16f, 0.20f, 1f) : Color.white;
                    AddTmpText("BodyLabel_Front", secGo.transform, s.label, new Vector3(0f, 0.56f, 0.542f), 180f, new Vector2(0.76f, 0.22f), 1.35f, darkLabel, titleFont);
                    AddTmpText("BodyLabel_Back", secGo.transform, s.label, new Vector3(0f, 0.56f, -0.542f), 0f, new Vector2(0.76f, 0.22f), 1.35f, darkLabel, titleFont);

                    var pivotGo = new GameObject("LidPivot");
                    pivotGo.transform.SetParent(secGo.transform, false);
                    pivotGo.transform.localPosition = new Vector3(0f, 1.18f, -0.34f);
                    lidPivots[i] = pivotGo.transform;

                    AddVisualBox("LidPanel", pivotGo.transform, new Vector3(0f, 0.025f, 0.36f), new Vector3(0.80f, 0.05f, 0.72f), secMat);
                    AddVisualBox("LidHandle", pivotGo.transform, new Vector3(0f, 0.065f, 0.62f), new Vector3(0.32f, 0.035f, 0.06f), trimMat);

                    AddVisualBox("HeaderTile", secGo.transform, new Vector3(0f, 1.56f, -0.24f), new Vector3(0.82f, 0.52f, 0.10f), secMat);
                    AddQuadIcon("Icon_Ocean", secGo.transform, new Vector3(0f, 1.65f, -0.184f), 180f, new Vector3(0.24f, 0.24f, 1f), iconMat);
                    AddQuadIcon("Icon_Beach", secGo.transform, new Vector3(0f, 1.65f, -0.296f), 0f, new Vector3(0.24f, 0.24f, 1f), iconMat);
                    AddTmpText("SignLabel_Ocean", secGo.transform, s.label, new Vector3(0f, 1.43f, -0.182f), 180f, new Vector2(0.78f, 0.18f), 1.25f, darkLabel, labelFont);
                    AddTmpText("SignLabel_Beach", secGo.transform, s.label, new Vector3(0f, 1.43f, -0.298f), 0f, new Vector2(0.78f, 0.18f), 1.25f, darkLabel, labelFont);
                }

                var soLid = new SerializedObject(lidAnim);
                soLid.FindProperty("openDurationSeconds").floatValue = 0.9f;
                soLid.FindProperty("openAngleDegrees").floatValue = 58f;
                var slotsProp = soLid.FindProperty("slots");
                slotsProp.arraySize = sections.Length;
                for (var i = 0; i < sections.Length; i++)
                {
                    var el = slotsProp.GetArrayElementAtIndex(i);
                    el.FindPropertyRelative("bin").enumValueIndex = (int)sections[i].bin;
                    el.FindPropertyRelative("animator").objectReferenceValue = null;
                    el.FindPropertyRelative("lidTransform").objectReferenceValue = lidPivots[i];
                }
                soLid.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, RecyclingStationPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void BuildZone3ProfilesAndPrefabs()
        {
            var z1Bleached = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Game/Reef/Data/SO_Zone1_Bleached.asset");
            var z1Healed = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Game/Reef/Data/SO_Zone1_Healed.asset");

            VolumeProfile EnsureProfile(string path, VolumeProfile template, float exposure, Color filter, float saturation, float temp, float bloom)
            {
                var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
                if (!existing)
                {
                    AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(template), path);
                    AssetDatabase.ImportAsset(path);
                    existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
                }
                if (existing.TryGet<ColorAdjustments>(out var ca))
                {
                    ca.postExposure.overrideState = true;
                    ca.postExposure.value = exposure;
                    ca.colorFilter.overrideState = true;
                    ca.colorFilter.value = filter;
                    ca.saturation.overrideState = true;
                    ca.saturation.value = saturation;
                }
                if (existing.TryGet<WhiteBalance>(out var wb))
                {
                    wb.temperature.overrideState = true;
                    wb.temperature.value = temp;
                }
                if (existing.TryGet<Bloom>(out var bl))
                {
                    bl.intensity.overrideState = true;
                    bl.intensity.value = bloom;
                }
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var z3Bleached = EnsureProfile(
                "Assets/_Game/Reef/Data/SO_Zone3_Bleached.asset",
                z1Bleached,
                -0.45f,
                new Color(0.55f, 0.72f, 0.92f, 1f),
                -48f,
                -22f,
                0.18f);

            var z3Healed = EnsureProfile(
                "Assets/_Game/Reef/Data/SO_Zone3_Healed.asset",
                z1Healed,
                0.08f,
                new Color(0.84f, 0.95f, 1f, 1f),
                14f,
                2f,
                0.55f);

            if (AssetDatabase.LoadAssetAtPath<GameObject>(Zone2AtmoPath))
            {
                var z2Atmo = PrefabUtility.LoadPrefabContents(Zone2AtmoPath);
                try
                {
                    var z2Box = z2Atmo.GetComponent<BoxCollider>();
                    if (z2Box)
                    {
                        z2Box.center = new Vector3(0f, -2f, 42.5f);
                        z2Box.size = new Vector3(84f, 16f, 85f);
                    }
                    PrefabUtility.SaveAsPrefabAsset(z2Atmo, Zone2AtmoPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(z2Atmo);
                }
            }

            if (!AssetDatabase.LoadAssetAtPath<GameObject>(Zone3AtmoPath))
                AssetDatabase.CopyAsset(Zone2AtmoPath, Zone3AtmoPath);
            AssetDatabase.ImportAsset(Zone3AtmoPath);

            var atmoRoot = PrefabUtility.LoadPrefabContents(Zone3AtmoPath);
            try
            {
                atmoRoot.name = "P_Zone3_Atmosphere";
                var vols = atmoRoot.GetComponents<Volume>();
                if (vols.Length >= 1) vols[0].sharedProfile = z3Bleached;
                if (vols.Length >= 2) vols[1].sharedProfile = z3Healed;
                var za = atmoRoot.GetComponent<ZoneAtmosphere>();
                var soZa = new SerializedObject(za);
                soZa.FindProperty("zone").enumValueIndex = (int)ZoneId.DropOff;
                if (vols.Length >= 2) soZa.FindProperty("healedVolume").objectReferenceValue = vols[1];
                soZa.ApplyModifiedPropertiesWithoutUndo();
                var box = atmoRoot.GetComponent<BoxCollider>();
                if (box)
                {
                    box.size = new Vector3(90f, 25.5f, 92f);
                    box.center = new Vector3(0f, 1.75f, 45f);
                }
                PrefabUtility.SaveAsPrefabAsset(atmoRoot, Zone3AtmoPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(atmoRoot);
            }

            if (!AssetDatabase.LoadAssetAtPath<GameObject>(Zone3DropOffPath))
                AssetDatabase.CopyAsset(Zone1ReefPath, Zone3DropOffPath);
            AssetDatabase.ImportAsset(Zone3DropOffPath);

            var zoneSettings = AssetDatabase.LoadAssetAtPath<ZoneSettings>(ZoneSettingsPath);
            var actions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(AssetDatabase.GUIDToAssetPath(InputActionsGuid));
            var seabedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Seabed_Lagoon.prefab");
            var root = PrefabUtility.LoadPrefabContents(Zone3DropOffPath);
            try
            {
                root.name = "P_Zone3_DropOff";
                var zh = root.GetComponent<ZoneHealth>();
                var soZh = new SerializedObject(zh);
                soZh.FindProperty("zone").enumValueIndex = (int)ZoneId.DropOff;
                soZh.FindProperty("settings").objectReferenceValue = zoneSettings;
                soZh.ApplyModifiedPropertiesWithoutUndo();

                var cp = root.GetComponent<CoralPlanter>();
                if (!cp) cp = root.AddComponent<CoralPlanter>();
                var soCp = new SerializedObject(cp);
                soCp.FindProperty("actions").objectReferenceValue = actions;
                soCp.ApplyModifiedPropertiesWithoutUndo();

                foreach (var cz in root.GetComponentsInChildren<CreatureZone>(true))
                {
                    var soCz = new SerializedObject(cz);
                    soCz.FindProperty("zone").enumValueIndex = (int)ZoneId.DropOff;
                    soCz.ApplyModifiedPropertiesWithoutUndo();
                }

                var kelp = root.transform.Find("KelpForests");
                if (kelp)
                {
                    for (var i = kelp.childCount - 1; i >= 30; i--)
                        UnityEngine.Object.DestroyImmediate(kelp.GetChild(i).gameObject);
                }

                for (var i = root.transform.childCount - 1; i >= 0; i--)
                {
                    if (root.transform.GetChild(i).name == "P_Seabed_Lagoon")
                        UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                }
                if (seabedPrefab)
                {
                    var seabedInst = (GameObject)PrefabUtility.InstantiatePrefab(seabedPrefab, root.transform);
                    seabedInst.name = "P_Seabed_Lagoon";
                    seabedInst.transform.localPosition = new Vector3(0f, -8f, 55f);
                    seabedInst.transform.localRotation = Quaternion.identity;
                    seabedInst.transform.localScale = Vector3.one;
                }

                PrefabUtility.SaveAsPrefabAsset(root, Zone3DropOffPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
        }

        static void FixZone1AndZone2Prefabs()
        {
            var actions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(AssetDatabase.GUIDToAssetPath(InputActionsGuid));
            var zoneSettings = AssetDatabase.LoadAssetAtPath<ZoneSettings>(ZoneSettingsPath);

            void PatchZone(string path, ZoneId expectedZone)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var zh = root.GetComponent<ZoneHealth>();
                    var soZh = new SerializedObject(zh);
                    soZh.FindProperty("zone").enumValueIndex = (int)expectedZone;
                    if (zoneSettings) soZh.FindProperty("settings").objectReferenceValue = zoneSettings;
                    soZh.ApplyModifiedPropertiesWithoutUndo();

                    var cp = root.GetComponent<CoralPlanter>();
                    if (!cp) cp = root.AddComponent<CoralPlanter>();
                    var soCp = new SerializedObject(cp);
                    soCp.FindProperty("actions").objectReferenceValue = actions;
                    soCp.ApplyModifiedPropertiesWithoutUndo();

                    foreach (var cz in root.GetComponentsInChildren<CreatureZone>(true))
                    {
                        var soCz = new SerializedObject(cz);
                        soCz.FindProperty("zone").enumValueIndex = (int)expectedZone;
                        soCz.ApplyModifiedPropertiesWithoutUndo();
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            PatchZone(Zone1ReefPath, ZoneId.Lagoon);
            PatchZone(Zone2GardenPath, ZoneId.CoralGarden);
        }

        static AnimatorController BuildSimpleTwoStateController(string ctrlPath, string fbxPath, string boolParam, string stateDefaultKey, string stateAltKey)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existing) return existing;

            var clips = new List<AnimationClip>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                    clips.Add(clip);
            }
            if (clips.Count == 0) return null;

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter(boolParam, AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;

            var clipA = clips[0];
            var clipB = clips[0];
            foreach (var c in clips)
            {
                var lower = c.name.ToLowerInvariant();
                if (lower.Contains(stateDefaultKey)) clipA = c;
                if (lower.Contains(stateAltKey)) clipB = c;
            }

            var stA = sm.AddState("Default");
            stA.motion = clipA;
            sm.defaultState = stA;

            if (clipB != clipA)
            {
                var stB = sm.AddState("Alternate");
                stB.motion = clipB;
                var toB = stA.AddTransition(stB);
                toB.AddCondition(AnimatorConditionMode.If, 0f, boolParam);
                toB.hasExitTime = false;
                toB.duration = 0.2f;

                var toA = stB.AddTransition(stA);
                toA.AddCondition(AnimatorConditionMode.IfNot, 0f, boolParam);
                toA.hasExitTime = false;
                toA.duration = 0.2f;
            }
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        static void BuildTurtleAndGhostNetPrefab()
        {
            var turtleFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Creatures/Models/SK_SeaTurtle.fbx");
            var netFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Models/SK_GhostNet.fbx");
            if (!turtleFbx || !netFbx) throw new InvalidOperationException("Missing SK_SeaTurtle.fbx or SK_GhostNet.fbx");

            var ctrl = BuildSimpleTwoStateController(TurtleCtrlPath, "Assets/_Game/Creatures/Models/SK_SeaTurtle.fbx", "Freed", "struggle", "swim");

            var root = new GameObject("P_TurtleGhostNet");
            var turtleGo = (GameObject)PrefabUtility.InstantiatePrefab(turtleFbx, root.transform);
            turtleGo.name = "SK_SeaTurtle";
            turtleGo.transform.localPosition = Vector3.zero;
            turtleGo.transform.localScale = Vector3.one * 1.45f;
            var anim = turtleGo.GetComponent<Animator>();
            if (!anim) anim = turtleGo.AddComponent<Animator>();
            if (ctrl) anim.runtimeAnimatorController = ctrl;

            var netGo = (GameObject)PrefabUtility.InstantiatePrefab(netFbx, root.transform);
            netGo.name = "GhostNetWrapper";
            netGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            netGo.transform.localScale = Vector3.one * 1.65f;
            var ghostNet = netGo.AddComponent<GhostNet>();

            var ringGo = CreateBeaconRing(root.transform, new Color(0.28f, 0.92f, 0.88f, 0.55f), 2.1f);
            var trapped = root.AddComponent<TrappedSeaTurtle>();
            var so = new SerializedObject(trapped);
            so.FindProperty("ghostNet").objectReferenceValue = ghostNet;
            so.FindProperty("animator").objectReferenceValue = anim;
            so.FindProperty("beaconRing").objectReferenceValue = ringGo;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, TurtlePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        static GameObject CreateBeaconRing(Transform parent, Color color, float diameter, string matName = "M_BeaconRing")
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "RescueBeaconRing";
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            ring.transform.localScale = new Vector3(diameter, 0.03f, diameter);
            UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var mr = ring.GetComponent<MeshRenderer>();
            if (mr && shader)
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Game/Creatures/Materials"))
                    AssetDatabase.CreateFolder("Assets/_Game/Creatures", "Materials");
                var matPath = $"Assets/_Game/Creatures/Materials/{matName}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!mat)
                {
                    mat = new Material(shader) { name = matName };
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    mat.shader = shader;
                }
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssets();
                mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            }
            return ring;
        }

        static void EnsureIvanAnimatorHasTangledState()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(IvanCtrlPath);
            if (!ctrl) return;
            var hasParam = false;
            foreach (var p in ctrl.parameters)
                if (p.name == "Tangled") hasParam = true;
            if (!hasParam) ctrl.AddParameter("Tangled", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            AnimatorState tangledState = null;
            AnimatorState defaultState = sm.defaultState;
            foreach (var st in sm.states)
                if (st.state.name == "Tangled") tangledState = st.state;

            if (tangledState == null)
            {
                AnimationClip tangledClip = null;
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Player/Models/SK_Ivan.fbx"))
                {
                    if (obj is AnimationClip c && !c.name.StartsWith("__preview__", StringComparison.Ordinal) &&
                        c.name.ToLowerInvariant().Contains("tangl"))
                    {
                        tangledClip = c;
                        break;
                    }
                }
                if (tangledClip && defaultState)
                {
                    tangledState = sm.AddState("Tangled");
                    tangledState.motion = tangledClip;
                    var toTangled = defaultState.AddTransition(tangledState);
                    toTangled.AddCondition(AnimatorConditionMode.If, 0f, "Tangled");
                    toTangled.hasExitTime = false;
                    toTangled.duration = 0.2f;

                    var toDefault = tangledState.AddTransition(defaultState);
                    toDefault.AddCondition(AnimatorConditionMode.IfNot, 0f, "Tangled");
                    toDefault.hasExitTime = false;
                    toDefault.duration = 0.2f;
                }
            }
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
        }

        static void BuildBeachAndPelangiPrefabs()
        {
            GameObject MakeModelPrefab(string fbxPath, string prefabPath, string goName, bool addMeshCollider = true, bool addCapsuleTrunk = false, bool addSway = false)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (!fbx) throw new InvalidOperationException($"Missing {fbxPath}");
                var root = new GameObject(goName);
                var child = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
                child.name = System.IO.Path.GetFileNameWithoutExtension(fbxPath);
                if (addMeshCollider)
                {
                    foreach (var mf in child.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (!mf.sharedMesh) continue;
                        var mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                    }
                }
                if (addCapsuleTrunk)
                {
                    var cap = root.AddComponent<CapsuleCollider>();
                    cap.center = new Vector3(0f, 2.2f, 0f);
                    cap.radius = 0.28f;
                    cap.height = 4.4f;
                }
                if (addSway) root.AddComponent<PalmSway>();

                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                UnityEngine.Object.DestroyImmediate(root);
                return saved;
            }

            MakeModelPrefab("Assets/_Game/TrashBeach/Models/SM_SarisShack.fbx", SarisShackPrefabPath, "P_SarisShack", addMeshCollider: true);
            UpgradeSarisShackPrefab();
            UpgradeShopHutPrefab();
            BuildClinicPrefab();
            MakeModelPrefab("Assets/_Game/TrashBeach/Models/SK_PalmTree.fbx", PalmTreePrefabPath, "P_PalmTree", addMeshCollider: false, addCapsuleTrunk: true, addSway: true);
            MakeModelPrefab("Assets/_Game/TrashBeach/Models/SM_DrainTrashTrap.fbx", DrainTrapPrefabPath, "P_DrainTrashTrap", addMeshCollider: true);
            MakeModelPrefab("Assets/_Game/TrashBeach/Models/SM_CupDepositStand.fbx", CupStandPrefabPath, "P_CupDepositStand", addMeshCollider: true);
            MakeModelPrefab("Assets/_Game/TrashBeach/Models/SM_NetDropOffBin.fbx", NetBinPrefabPath, "P_NetDropOffBin", addMeshCollider: true);
        }

        static void BuildClinicPrefab()
        {
            const string clinicFbxPath = "Assets/_Game/TrashBeach/Models/SM_PelangiClinic.fbx";
            const string atlasMatPath = "Assets/_Game/Reef/Materials/World/M_PelangiCoast.mat";
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(clinicFbxPath);
            if (!fbx) throw new InvalidOperationException($"Missing {clinicFbxPath}");
            var atlasMat = AssetDatabase.LoadAssetAtPath<Material>(atlasMatPath);

            var root = new GameObject("P_Clinic");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            model.name = "SM_PelangiClinic";
            BoatAndWorldBuilder.ApplyMaterialRecursive(model, atlasMat);
            foreach (var mesh in model.GetComponentsInChildren<MeshFilter>(true))
                mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(-1.77f, 1.44f, -0.13f);
            trigger.size = new Vector3(0.72f, 0.4f, 0.24f);

            var station = root.AddComponent<TrashStation>();
            var soStation = new SerializedObject(station);
            soStation.FindProperty("kind").enumValueIndex = (int)StationKind.Clinic;
            soStation.ApplyModifiedPropertiesWithoutUndo();

            var sfx = root.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;

            var clinicComp = root.AddComponent<Clinic>();
            var soClinic = new SerializedObject(clinicComp);
            soClinic.FindProperty("sfx").objectReferenceValue = sfx;
            soClinic.FindProperty("fullHealCost").intValue = 60;
            soClinic.FindProperty("minHealCost").intValue = 5;
            soClinic.ApplyModifiedPropertiesWithoutUndo();

            AddClinicWorker(root.transform);
            AddClinicSeat(root.transform, "WaitingBenchLeft", -1.1f);
            AddClinicSeat(root.transform, "WaitingBenchRight", -0.1f);

            PrefabUtility.SaveAsPrefabAsset(root, ClinicPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        static void AddClinicWorker(Transform parent)
        {
            const string clinicDir = "Assets/_Game/TrashBeach";
            const string sourcePath = clinicDir + "/Models/SK_ClinicWorker.fbx";
            const string animationFolder = clinicDir + "/Animations";
            const string controllerPath = animationFolder + "/AC_ClinicWorker.controller";
            var importer = AssetImporter.GetAtPath(sourcePath) as ModelImporter;
            if (!importer) throw new InvalidOperationException($"Missing {sourcePath}");
            if (importer.clipAnimations.Length == 0 || !importer.clipAnimations[0].loopTime)
            {
                var clips = importer.defaultClipAnimations;
                if (clips.Length != 1) throw new InvalidOperationException("Expected one clinic worker idle clip.");
                clips[0].name = "A_ClinicWorker_Idle";
                clips[0].loopTime = true;
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }

            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            var worker = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parent);
            worker.name = "ClinicWorker";
            worker.transform.localPosition = new Vector3(-1.77f, 0.17f, -1.21f);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(clinicDir + "/Textures/T_ClinicWorker_BaseColor.png");
            BoatAndWorldBuilder.ApplyMaterialRecursive(worker,
                EnsureLitTexMaterial(clinicDir + "/Materials/M_ClinicWorker.mat", "M_ClinicWorker", Color.white, 0.18f, baseMap: texture));

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller)
            {
                if (!AssetDatabase.IsValidFolder(animationFolder))
                    AssetDatabase.CreateFolder(clinicDir, "Animations");
                AnimationClip idle = null;
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(sourcePath))
                    if (asset is AnimationClip clip && clip.name == "A_ClinicWorker_Idle")
                        idle = clip;
                if (!idle) throw new InvalidOperationException("Clinic worker idle failed to import.");
                controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(controllerPath, idle);
            }

            if (!worker.TryGetComponent<Animator>(out var animator))
                animator = worker.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            var collider = worker.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.86f, 0f);
            collider.radius = 0.19f;
            collider.height = 1.72f;
        }

        static void AddClinicSeat(Transform parent, string seatName, float depth)
        {
            var seat = new GameObject(seatName);
            seat.transform.SetParent(parent, false);
            seat.transform.localPosition = new Vector3(2.8f, 0.685f, depth);
            seat.AddComponent<LifeguardChair>().ConfigureCustomSeat(
                Vector3.zero, new Vector3(-0.95f, -0.515f, 0f), Vector3.left,
                "[E] Sit on clinic bench", 0.76f, 2.3f, 95f, counterStool: false, requireClearView: true);
        }

        static Material EnsureLitColorMaterial(string path, string matName, Color color, float smoothness, float metallic = 0f) =>
            EnsureLitTexMaterial(path, matName, color, smoothness, metallic, null);

        static Material EnsureLitTexMaterial(string path, string matName, Color color, float smoothness, float metallic = 0f, Texture2D baseMap = null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
                mat.name = matName;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (baseMap != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseMap);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        static GameObject AddSolidBoxColliderChild(Transform parent, string boxName, Vector3 center, Vector3 size, Vector3? euler = null)
        {
            var go = new GameObject(boxName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.identity;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = false;
            bc.size = size;
            return go;
        }

        static void UpgradeShopHutPrefab()
        {
            const string shopPrefabPath = "Assets/_Game/TrashBeach/Prefabs/P_ShopHut.prefab";
            var root = PrefabUtility.LoadPrefabContents(shopPrefabPath);
            try
            {
                var old = root.transform.Find("ShopColliders");
                if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);

                var colRoot = new GameObject("ShopColliders");
                colRoot.transform.SetParent(root.transform, false);
                AddSolidBoxColliderChild(colRoot.transform, "InteriorBlock", new Vector3(0f, 1.44f, -0.04f), new Vector3(5.56f, 2.88f, 4.30f));
                AddSolidBoxColliderChild(colRoot.transform, "FrontCounterLip", new Vector3(0f, 0.76f, 2.04f), new Vector3(5.40f, 1.52f, 0.56f));
                AddSolidBoxColliderChild(colRoot.transform, "RoofEavesBase", new Vector3(0f, 2.60f, 0f), new Vector3(6.24f, 0.24f, 5.26f));
                AddSolidBoxColliderChild(colRoot.transform, "RoofSlopeFront", new Vector3(0f, 2.96f, 1.28f), new Vector3(6.24f, 0.26f, 2.90f), new Vector3(19.7f, 0f, 0f));
                AddSolidBoxColliderChild(colRoot.transform, "RoofSlopeBack", new Vector3(0f, 2.96f, -1.28f), new Vector3(6.24f, 0.26f, 2.90f), new Vector3(-19.7f, 0f, 0f));
                AddSolidBoxColliderChild(colRoot.transform, "RoofPeak", new Vector3(0f, 3.35f, 0f), new Vector3(6.24f, 0.26f, 0.65f));

                PrefabUtility.SaveAsPrefabAsset(root, shopPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void UpgradeSarisShackPrefab()
        {
            var boardMat = EnsureLitColorMaterial(
                "Assets/_Game/TrashBeach/Materials/M_SariBannerBoard.mat",
                "M_SariBannerBoard",
                new Color(0.06f, 0.30f, 0.39f, 1f),
                0.18f);
            var trimMat = EnsureLitColorMaterial(
                "Assets/_Game/TrashBeach/Materials/M_SariBannerTrim.mat",
                "M_SariBannerTrim",
                new Color(0.62f, 0.39f, 0.20f, 1f),
                0.15f);
            var titleFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Game/Core/Fonts/Fredoka-SemiBold SDF.asset");
            var subFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Game/Core/Fonts/Nunito-Bold SDF.asset");

            var root = PrefabUtility.LoadPrefabContents(SarisShackPrefabPath);
            try
            {
                foreach (var oldName in new[] { "ShackColliders", "BannerReplacement", "StoolSeat_Left", "StoolSeat_Center", "StoolSeat_Right" })
                {
                    var old = root.transform.Find(oldName);
                    if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
                }

                var colRoot = new GameObject("ShackColliders");
                colRoot.transform.SetParent(root.transform, false);
                AddSolidBoxColliderChild(colRoot.transform, "InteriorBlock", new Vector3(0f, 1.40f, 0.02f), new Vector3(4.16f, 2.80f, 3.16f));
                AddSolidBoxColliderChild(colRoot.transform, "FrontCounterLip", new Vector3(0f, 0.76f, 1.46f), new Vector3(4.04f, 1.52f, 0.52f));
                AddSolidBoxColliderChild(colRoot.transform, "RoofEavesBase", new Vector3(0f, 2.66f, 0f), new Vector3(4.76f, 0.24f, 3.80f));
                AddSolidBoxColliderChild(colRoot.transform, "RoofSlopeFront", new Vector3(0f, 2.97f, 0.90f), new Vector3(4.76f, 0.26f, 2.15f), new Vector3(21f, 0f, 0f));
                AddSolidBoxColliderChild(colRoot.transform, "RoofSlopeBack", new Vector3(0f, 2.97f, -0.90f), new Vector3(4.76f, 0.26f, 2.15f), new Vector3(-21f, 0f, 0f));
                AddSolidBoxColliderChild(colRoot.transform, "RoofPeak", new Vector3(0f, 3.28f, 0f), new Vector3(4.76f, 0.26f, 0.55f));

                var banner = new GameObject("BannerReplacement");
                banner.transform.SetParent(root.transform, false);

                void AddBannerPiece(string pieceName, Vector3 pos, Vector3 scale, Material mat)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = pieceName;
                    go.transform.SetParent(banner.transform, false);
                    go.transform.localPosition = pos;
                    go.transform.localScale = scale;
                    UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                    var mr = go.GetComponent<MeshRenderer>();
                    if (mr && mat) mr.sharedMaterial = mat;
                }

                AddBannerPiece("BannerBoard", new Vector3(0f, 2.34f, 1.878f), new Vector3(2.82f, 0.54f, 0.056f), boardMat);
                AddBannerPiece("TrimTop", new Vector3(0f, 2.615f, 1.884f), new Vector3(2.90f, 0.05f, 0.068f), trimMat);
                AddBannerPiece("TrimBottom", new Vector3(0f, 2.065f, 1.884f), new Vector3(2.90f, 0.05f, 0.068f), trimMat);
                AddBannerPiece("TrimLeft", new Vector3(-1.425f, 2.34f, 1.884f), new Vector3(0.05f, 0.58f, 0.068f), trimMat);
                AddBannerPiece("TrimRight", new Vector3(1.425f, 2.34f, 1.884f), new Vector3(0.05f, 0.58f, 0.068f), trimMat);

                void AddBannerText(string objName, string txt, Vector3 localPos, Vector2 sizeDelta, float fontSize, Color color, TMPro.TMP_FontAsset font, float charSpace)
                {
                    var go = new GameObject(objName);
                    go.transform.SetParent(banner.transform, false);
                    var tmp = go.AddComponent<TMPro.TextMeshPro>();
                    var rt = go.GetComponent<RectTransform>();
                    rt.localPosition = localPos;
                    rt.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    rt.sizeDelta = sizeDelta;
                    tmp.text = txt;
                    tmp.font = font;
                    tmp.fontSize = fontSize;
                    tmp.color = color;
                    tmp.alignment = TMPro.TextAlignmentOptions.Center;
                    tmp.characterSpacing = charSpace;
                    tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                    var mr = go.GetComponent<MeshRenderer>();
                    if (mr)
                    {
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                    }
                }

                AddBannerText("BannerTitle", "SARI'S SHACK", new Vector3(0f, 2.405f, 1.918f), new Vector2(2.68f, 0.30f), 2.45f,
                    new Color(1f, 0.94f, 0.75f, 1f), titleFont, 4f);
                AddBannerText("BannerSubtitle", "COLD DRINKS & BEACH SNACKS", new Vector3(0f, 2.205f, 1.918f), new Vector2(2.68f, 0.18f), 1.05f,
                    new Color(0.75f, 0.96f, 0.94f, 1f), subFont ? subFont : titleFont, 6f);

                string[] stoolNames = { "StoolSeat_Left", "StoolSeat_Center", "StoolSeat_Right" };
                float[] stoolXs = { -1.333f, 0f, 1.333f };
                for (var i = 0; i < stoolNames.Length; i++)
                {
                    var seatGo = new GameObject(stoolNames[i]);
                    seatGo.transform.SetParent(root.transform, false);
                    seatGo.transform.localPosition = new Vector3(stoolXs[i], 0.805f, 2.244f);
                    var chair = seatGo.AddComponent<LifeguardChair>();
                    chair.ConfigureCustomSeat(
                        Vector3.zero,
                        new Vector3(0f, -0.78f, 0.78f),
                        Vector3.back,
                        "[E] Sit on stool",
                        0.76f,
                        2.35f,
                        125f,
                        counterStool: true);
                }

                PrefabUtility.SaveAsPrefabAsset(root, SarisShackPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void BuildTouristPrefabs()
        {
            void MakeTourist(string fbxPath, string ctrlPath, string prefabPath, string name)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (!fbx) return;
                var ctrl = BuildSimpleTwoStateController(ctrlPath, fbxPath, "Talking", "idle", "talk");

                var root = new GameObject(name);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
                model.name = System.IO.Path.GetFileNameWithoutExtension(fbxPath);
                var renderers = model.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    var b = renderers[0].bounds;
                    for (var i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                    if (b.size.y > 0.1f)
                    {
                        var sy = 1.68f / b.size.y;
                        var widthRatio = Mathf.Max(b.size.x, b.size.z) / b.size.y;
                        var sxz = widthRatio < 0.28f ? sy * (0.31f / Mathf.Max(0.12f, widthRatio)) : sy;
                        model.transform.localScale = new Vector3(sxz, sy, sxz);
                    }
                }
                var anim = model.GetComponentInChildren<Animator>(true);
                if (anim && ctrl) anim.runtimeAnimatorController = ctrl;

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                UnityEngine.Object.DestroyImmediate(root);
            }

            MakeTourist(
                "Assets/_Game/Townsfolk/Models/SK_BeachTourist.fbx",
                "Assets/_Game/Townsfolk/Animations/AC_BeachTourist.controller",
                BeachTouristPrefabPath,
                "P_BeachTourist");

            MakeTourist(
                "Assets/_Game/Townsfolk/Models/SK_SnorkelTourist.fbx",
                "Assets/_Game/Townsfolk/Animations/AC_SnorkelTourist.controller",
                SnorkelTouristPrefabPath,
                "P_SnorkelTourist");
        }

        static void BuildStoryOverlaysUiPrefab()
        {
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Game/Story/UI/StoryOverlays.uxml");
            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Game/Player/UI/PS_Game.asset");
            if (!uxml || !panelSettings) throw new InvalidOperationException("Missing StoryOverlays.uxml or PS_Game.asset");

            var root = new GameObject("P_StoryOverlaysUI");
            var doc = root.AddComponent<UIDocument>();
            doc.panelSettings = panelSettings;
            doc.visualTreeAsset = uxml;
            doc.sortingOrder = 35;
            root.AddComponent<StoryOverlaysUi>();

            PrefabUtility.SaveAsPrefabAsset(root, StoryOverlaysUiPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        static void BuildDockFoundationToSand()
        {
            var sceneDock = GameObject.Find("P_Dock");
            var beach = GameObject.Find("P_Beach");
            var slope = GameObject.Find("GreyBox/Zone1_Lagoon/Slope");
            var seabed = GameObject.Find("P_Seabed_Lagoon");

            var terrainCols = new List<Collider>();
            if (beach) terrainCols.AddRange(beach.GetComponentsInChildren<Collider>(true));
            if (slope) terrainCols.AddRange(slope.GetComponentsInChildren<Collider>(true));
            if (seabed) terrainCols.AddRange(seabed.GetComponentsInChildren<Collider>(true));

            var dockPos = sceneDock ? sceneDock.transform.position : new Vector3(12f, 1.05f, 10f);
            var dockRot = sceneDock ? sceneDock.transform.rotation : Quaternion.identity;

            Physics.SyncTransforms();

            float SampleWorldGroundY(Vector3 worldXZ)
            {
                var ray = new Ray(new Vector3(worldXZ.x, 10f, worldXZ.z), Vector3.down);
                var bestY = -7.85f;
                var found = false;
                foreach (var c in terrainCols)
                {
                    if (!c || !c.enabled) continue;
                    if (c.Raycast(ray, out var hit, 35f))
                    {
                        if (!found || hit.point.y > bestY)
                        {
                            bestY = hit.point.y;
                            found = true;
                        }
                    }
                }
                return found ? bestY : (worldXZ.z <= 0f ? 0.45f : -4.5f);
            }

            var timberMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/TrashBeach/Materials/M_DockStringer.mat");
            var braceMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/TrashBeach/Materials/M_DockPlankLight.mat") ?? timberMat;

            var dockRoot = PrefabUtility.LoadPrefabContents(DockPrefabPath);
            try
            {
                var smDock = dockRoot.transform.Find("SM_Dock");
                var mrDock = smDock ? smDock.GetComponentInChildren<MeshRenderer>(true) : null;
                var deckMinZ = -9.8f;
                var deckMaxZ = 9.8f;
                var deckWidthX = 1.75f;
                var deckUndersideLocalY = -0.18f;

                if (mrDock)
                {
                    var localCenter = dockRoot.transform.InverseTransformPoint(mrDock.bounds.center);
                    var ext = mrDock.bounds.extents;
                    deckMinZ = localCenter.z - ext.z + 0.45f;
                    deckMaxZ = localCenter.z + ext.z - 0.45f;
                    deckWidthX = Mathf.Max(1.4f, ext.x - 0.25f);
                    deckUndersideLocalY = localCenter.y + ext.y - 0.35f;
                }

                var oldFoundation = dockRoot.transform.Find("DockFoundation");
                if (oldFoundation) UnityEngine.Object.DestroyImmediate(oldFoundation.gameObject);

                var foundation = new GameObject("DockFoundation");
                foundation.transform.SetParent(dockRoot.transform, false);

                var stationsZ = new List<float> { -10.8f };
                const int bayCount = 6;
                for (var s = 0; s < bayCount; s++)
                    stationsZ.Add(Mathf.Lerp(deckMinZ, deckMaxZ, s / (float)(bayCount - 1)));

                float[] sideXs = { -deckWidthX, deckWidthX };

                for (var i = 0; i < stationsZ.Count; i++)
                {
                    var lz = stationsZ[i];
                    var topY = i == 0 ? -0.35f : Mathf.Min(-0.08f, deckUndersideLocalY + 0.12f);
                    var deepestGroundLocalY = float.MaxValue;

                    for (var sx = 0; sx < sideXs.Length; sx++)
                    {
                        var lx = sideXs[sx];
                        var worldXZ = dockPos + dockRot * new Vector3(lx, 0f, lz);
                        var groundWorldY = SampleWorldGroundY(worldXZ);
                        var groundLocalY = groundWorldY - dockPos.y;
                        var bottomLocalY = groundLocalY - 1.35f;
                        if (bottomLocalY < deepestGroundLocalY) deepestGroundLocalY = bottomLocalY;

                        var spanHeight = Mathf.Max(1.0f, topY - bottomLocalY);
                        var piling = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        piling.name = $"Piling_{(sx == 0 ? "L" : "R")}_{i:00}";
                        piling.transform.SetParent(foundation.transform, false);
                        piling.transform.localPosition = new Vector3(lx, bottomLocalY + spanHeight * 0.5f, lz);
                        piling.transform.localScale = new Vector3(0.32f, spanHeight * 0.5f, 0.32f);
                        var col = piling.GetComponent<CapsuleCollider>();
                        if (col) col.isTrigger = false;
                        var mr = piling.GetComponent<MeshRenderer>();
                        if (mr && timberMat) mr.sharedMaterial = timberMat;
                    }

                    var upperBeam = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    upperBeam.name = $"TransomBeam_{i:00}";
                    upperBeam.transform.SetParent(foundation.transform, false);
                    upperBeam.transform.localPosition = new Vector3(0f, topY - 0.14f, lz);
                    upperBeam.transform.localScale = new Vector3(deckWidthX * 2f + 0.25f, 0.22f, 0.24f);
                    UnityEngine.Object.DestroyImmediate(upperBeam.GetComponent<Collider>());
                    var ubMr = upperBeam.GetComponent<MeshRenderer>();
                    if (ubMr && braceMat) ubMr.sharedMaterial = braceMat;

                    if (topY - deepestGroundLocalY > 3.2f)
                    {
                        var lowerBeam = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        lowerBeam.name = $"LowerBrace_{i:00}";
                        lowerBeam.transform.SetParent(foundation.transform, false);
                        lowerBeam.transform.localPosition = new Vector3(0f, (topY + deepestGroundLocalY) * 0.5f + 0.4f, lz);
                        lowerBeam.transform.localScale = new Vector3(deckWidthX * 2f + 0.15f, 0.18f, 0.18f);
                        UnityEngine.Object.DestroyImmediate(lowerBeam.GetComponent<Collider>());
                        var lbMr = lowerBeam.GetComponent<MeshRenderer>();
                        if (lbMr && timberMat) lbMr.sharedMaterial = timberMat;
                    }
                }

                var dockSteps = dockRoot.transform.Find("DockSteps");
                if (dockSteps)
                {
                    foreach (var postName in new[] { "PostLeft", "PostRight" })
                    {
                        var post = dockSteps.Find(postName);
                        if (!post) continue;
                        post.localPosition = new Vector3(post.localPosition.x, -0.92f, post.localPosition.z);
                        post.localScale = new Vector3(post.localScale.x, 0.85f, post.localScale.z);
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(dockRoot, DockPrefabPath);
                Debug.Log("[FinalProjectBuilder] Built solid DockFoundation pilings grounded 1.35m below sand/seabed surface.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(dockRoot);
            }
        }

        [MenuItem("Reef Rescue/Rebuild Zone1 To Zone2 Bridge")]
        public static void RebuildZone1To2Bridge()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            try
            {
                var seabedBlend = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_SeabedBlend.mat");
                var slopeMat = seabedBlend ? seabedBlend : AssetDatabase.LoadAssetAtPath<Material>(SlopeMatPath);
                var caustics = AssetDatabase.LoadAssetAtPath<Material>(CausticsMatPath);
                var bridgesRoot = GameObject.Find("GreyBox/ZoneBridges");
                var existing = GameObject.Find("GreyBox/ZoneBridges/Zone1To2Slope");
                if (existing) UnityEngine.Object.DestroyImmediate(existing);
                var parent = bridgesRoot ? bridgesRoot.transform : GameObject.Find("GreyBox")?.transform;

                CreateTransitionSlopeMesh(
                    "Assets/_Game/Reef/Meshes/SM_Zone1To2Slope.asset",
                    "Zone1To2Slope",
                    parent,
                    81f, 119f,
                    -8.0f, -14.0f,
                    96f,
                    slopeMat,
                    caustics,
                    useSandPaletteUv: true);

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Failed saving Main.unity after rebuilding Zone1To2Slope.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FinalProjectBuilder] RebuildZone1To2Bridge failed: {ex}");
                throw;
            }
        }

        static void BuildTerrainBridges()
        {
            var seabedBlend = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_SeabedBlend.mat");
            var slopeMat = seabedBlend ? seabedBlend : AssetDatabase.LoadAssetAtPath<Material>(SlopeMatPath);
            var rockMat = AssetDatabase.LoadAssetAtPath<Material>(RockDropOffMatPath);
            var caustics = AssetDatabase.LoadAssetAtPath<Material>(CausticsMatPath);

            var bridgesRoot = GameObject.Find("GreyBox/ZoneBridges");
            if (bridgesRoot) UnityEngine.Object.DestroyImmediate(bridgesRoot);
            var greyBox = GameObject.Find("GreyBox");
            bridgesRoot = new GameObject("ZoneBridges");
            if (greyBox) bridgesRoot.transform.SetParent(greyBox.transform, false);

            CreateTransitionSlopeMesh(
                "Assets/_Game/Reef/Meshes/SM_Zone1To2Slope.asset",
                "Zone1To2Slope",
                bridgesRoot.transform,
                81f, 119f,
                -8.0f, -14.0f,
                96f,
                slopeMat,
                caustics,
                useSandPaletteUv: true);

            CreateTransitionSlopeMesh(
                "Assets/_Game/Reef/Meshes/SM_Zone2To3DropOff.asset",
                "Zone2To3DropOff",
                bridgesRoot.transform,
                171f, 206f,
                -14.0f, -22.5f,
                96f,
                rockMat ? rockMat : slopeMat,
                caustics,
                useSandPaletteUv: false);
        }

        static Collider[] FindSeabedCollidersNearZ(float centerZ)
        {
            var list = new List<Collider>();
            foreach (var tf in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (tf.name != "P_Seabed_Lagoon") continue;
                if (Mathf.Abs(tf.position.z - centerZ) <= 35f)
                    list.AddRange(tf.GetComponentsInChildren<Collider>(true));
            }
            return list.ToArray();
        }

        static float SampleSeabedHeightAt(Collider[] cols, float x, float z, float fallbackY)
        {
            if (cols != null && cols.Length > 0)
            {
                var ray = new Ray(new Vector3(x, 5f, z), Vector3.down);
                foreach (var c in cols)
                {
                    if (!c || !c.enabled) continue;
                    if (c.Raycast(ray, out var hit, 40f))
                        return hit.point.y;
                }
            }
            return fallbackY;
        }

        static void CreateTransitionSlopeMesh(
            string assetPath,
            string goName,
            Transform parent,
            float zStart,
            float zEnd,
            float yStart,
            float yEnd,
            float widthX,
            Material mainMat,
            Material causticsMat,
            bool useSandPaletteUv = false)
        {
            const int nx = 32;
            const int nz = 36;
            var verts = new Vector3[nx * nz];
            var norms = new Vector3[nx * nz];
            var uvs = new Vector2[nx * nz];

            var sandUvY = 0.225f;
            var startCols = useSandPaletteUv ? FindSeabedCollidersNearZ(55f) : Array.Empty<Collider>();
            var endCols = useSandPaletteUv ? FindSeabedCollidersNearZ(145f) : Array.Empty<Collider>();
            Physics.SyncTransforms();

            if (useSandPaletteUv)
            {
                var seabed = GameObject.Find("P_Seabed_Lagoon");
                var mfSeabed = seabed ? seabed.GetComponentInChildren<MeshFilter>(true) : null;
                if (mfSeabed && mfSeabed.sharedMesh && mfSeabed.sharedMesh.uv != null && mfSeabed.sharedMesh.uv.Length > 0)
                {
                    var sUvs = mfSeabed.sharedMesh.uv;
                    double sumV = 0;
                    var count = 0;
                    for (var i = 0; i < sUvs.Length; i++)
                    {
                        var v = sUvs[i].y;
                        if (v >= 0.202f && v < 0.248f)
                        {
                            sumV += v;
                            count++;
                        }
                    }
                    if (count > 0)
                        sandUvY = Mathf.Clamp((float)(sumV / count), 0.214f, 0.238f);
                }
            }

            var extendedStart = useSandPaletteUv ? zStart - 3.5f : zStart;
            var extendedEnd = useSandPaletteUv ? zEnd + 3.5f : zEnd;

            for (var ix = 0; ix < nx; ix++)
            {
                var ux = ix / (float)(nx - 1);
                var x = Mathf.Lerp(-widthX * 0.5f, widthX * 0.5f, ux);
                var zCrossStart = zStart - 0.8f + 0.9f * Mathf.Sin(x * 0.17f);
                var zCrossEnd = zEnd + 0.8f + 0.9f * Mathf.Cos(x * 0.19f);

                for (var iz = 0; iz < nz; iz++)
                {
                    var uz = iz / (float)(nz - 1);
                    var z = Mathf.Lerp(extendedStart, extendedEnd, uz);
                    var tRamp = Mathf.Clamp01((z - zStart) / Mathf.Max(0.1f, zEnd - zStart));
                    var s = tRamp * tRamp * (3f - 2f * tRamp);
                    var y = Mathf.Lerp(yStart, yEnd, s)
                          + Mathf.Sin(x * 0.12f + z * 0.1f) * Mathf.Sin(Mathf.PI * tRamp) * 0.25f;

                    if (useSandPaletteUv)
                    {
                        if (z <= zStart + 4.5f)
                        {
                            var exact = SampleSeabedHeightAt(startCols, Mathf.Clamp(x, -35f, 35f), z, yStart);
                            var blend = 1f - Mathf.SmoothStep(zStart + 1.5f, zStart + 4.5f, z);
                            var tuck = z < zCrossStart ? Mathf.Lerp(0f, -0.18f, Mathf.SmoothStep(zCrossStart, extendedStart, z)) : 0.03f;
                            y = Mathf.Lerp(y, exact + tuck, blend);
                        }
                        else if (z >= zEnd - 4.5f)
                        {
                            var exact = SampleSeabedHeightAt(endCols, Mathf.Clamp(x, -35f, 35f), z, yEnd);
                            var blend = Mathf.SmoothStep(zEnd - 4.5f, zEnd - 1.5f, z);
                            var tuck = z > zCrossEnd ? Mathf.Lerp(0f, -0.18f, Mathf.SmoothStep(zCrossEnd, extendedEnd, z)) : 0.03f;
                            y = Mathf.Lerp(y, exact + tuck, blend);
                        }
                    }

                    var idx = ix * nz + iz;
                    verts[idx] = new Vector3(x, y, z);
                    norms[idx] = Vector3.up;
                    uvs[idx] = useSandPaletteUv
                        ? new Vector2(0.06f + 0.88f * Mathf.PingPong(x * 0.035f + z * 0.025f, 1f), sandUvY)
                        : new Vector2(x * 0.08f, z * 0.08f);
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
                    tris[t++] = a; tris[t++] = c; tris[t++] = d;
                    tris[t++] = a; tris[t++] = d; tris[t++] = b;
                }
            }

            var mesh = new Mesh { name = goName };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.subMeshCount = causticsMat ? 2 : 1;
            mesh.SetTriangles(tris, 0);
            if (causticsMat) mesh.SetTriangles(tris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            Mesh saved;
            if (existing)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                saved = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, assetPath);
                saved = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            }
            AssetDatabase.SaveAssets();

            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = saved;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = causticsMat ? new[] { mainMat, causticsMat } : new[] { mainMat };
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = saved;
        }

        static float GroundYAt(float x, float z, float fallbackY = 0.5f)
        {
            Physics.SyncTransforms();
            var hits = Physics.RaycastAll(new Vector3(x, 12f, z), Vector3.down, 45f, ~0, QueryTriggerInteraction.Ignore);
            var bestY = float.MinValue;
            var found = false;
            foreach (var h in hits)
            {
                var n = h.collider.name.ToLowerInvariant();
                var rootName = h.collider.transform.root ? h.collider.transform.root.name.ToLowerInvariant() : n;
                if (n.Contains("water") || n.Contains("boundary") || n.Contains("trash") ||
                    n.Contains("recycl") || n.Contains("bin") || n.Contains("tree") || n.Contains("palm") ||
                    rootName.Contains("dock") || rootName.Contains("shophut") || rootName.Contains("lifeguard") ||
                    rootName.Contains("saris") || rootName.Contains("barge") || rootName.Contains("recycl") ||
                    rootName.Contains("player") || rootName.Contains("cloud"))
                    continue;
                if (!found || h.point.y > bestY)
                {
                    bestY = h.point.y;
                    found = true;
                }
            }
            return found ? bestY : fallbackY;
        }

        static GameObject FindSceneObjectIncludingInactive(string targetName)
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == targetName) return root;
                foreach (var tf in root.GetComponentsInChildren<Transform>(true))
                    if (tf.name == targetName) return tf.gameObject;
            }
            return null;
        }

        static float SeabedYAt(float x, float z, float fallbackY = -7.85f)
        {
            Physics.SyncTransforms();
            var hits = Physics.RaycastAll(new Vector3(x, 12f, z), Vector3.down, 45f, ~0, QueryTriggerInteraction.Ignore);
            var bestY = float.MinValue;
            var found = false;
            foreach (var h in hits)
            {
                var n = h.collider.name.ToLowerInvariant();
                var rootName = h.collider.transform.root ? h.collider.transform.root.name.ToLowerInvariant() : n;
                var isTerrain = rootName.Contains("seabed") || rootName.Contains("beach") || n.Contains("seabed") ||
                                n.Contains("slope") || n.Contains("lagoonfloor");
                if (!isTerrain) continue;
                if (!found || h.point.y > bestY)
                {
                    bestY = h.point.y;
                    found = true;
                }
            }
            return found ? bestY : fallbackY;
        }

        static void FixWorldBarrierAndScrapBarge()
        {
            var player = FindSceneObjectIncludingInactive("Player");
            if (player)
            {
                var boundaries = player.GetComponents<WorldBoundary>();
                WorldBoundary keep = null;
                foreach (var b in boundaries)
                {
                    if (!b) continue;
                    if (!keep && !PrefabUtility.IsAddedComponentOverride(b))
                        keep = b;
                }
                if (!keep && boundaries.Length > 0) keep = boundaries[0];
                if (!keep) keep = player.AddComponent<WorldBoundary>();
                foreach (var b in boundaries)
                {
                    if (b && b != keep)
                        UnityEngine.Object.DestroyImmediate(b);
                }
                var soWb = new SerializedObject(keep);
                soWb.FindProperty("boundsCenter").vector3Value = new Vector3(0f, -8f, 114f);
                soWb.FindProperty("boundsSize").vector3Value = new Vector3(84f, 80f, 304f);
                soWb.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(player);
            }

            foreach (var wallPath in new[]
            {
                "GreyBox/Zone1_Lagoon/WallBack", "GreyBox/Zone1_Lagoon/WallLeft", "GreyBox/Zone1_Lagoon/WallRight",
                "GreyBox/Beach/BinSpot1", "GreyBox/Beach/BinSpot2", "GreyBox/Beach/BinSpot3", "GreyBox/Beach/BinSpot4"
            })
            {
                var wallGo = GameObject.Find(wallPath);
                if (!wallGo) continue;
                foreach (var col in wallGo.GetComponents<Collider>())
                    col.enabled = false;
                wallGo.SetActive(false);
                EditorUtility.SetDirty(wallGo);
            }

            var floor = GameObject.Find("GreyBox/Zone1_Lagoon/LagoonFloor");
            if (floor)
            {
                var maxZ = floor.transform.position.z + floor.transform.localScale.z * 0.5f;
                if (maxZ > 81.5f)
                {
                    var minZ = floor.transform.position.z - floor.transform.localScale.z * 0.5f;
                    var newSizeZ = Mathf.Max(10f, 81.5f - minZ);
                    floor.transform.position = new Vector3(floor.transform.position.x, floor.transform.position.y, minZ + newSizeZ * 0.5f);
                    floor.transform.localScale = new Vector3(floor.transform.localScale.x, floor.transform.localScale.y, newSizeZ);
                    EditorUtility.SetDirty(floor);
                }
            }

            var barge = FindSceneObjectIncludingInactive("P_ScrapBarge");
            if (barge)
            {
                barge.transform.position = new Vector3(7.9f, -0.28f, 13.5f);
                EditorUtility.SetDirty(barge);
            }

            var recycling = FindSceneObjectIncludingInactive("P_RecyclingStation");
            if (recycling)
            {
                var ry = GroundYAt(3.0f, -5.5f, 0.48f);
                recycling.transform.position = new Vector3(3.0f, ry, -5.5f);
                recycling.transform.rotation = Quaternion.identity;
                EditorUtility.SetDirty(recycling);
            }
        }

        static Mesh BuildStormDrainPipeMesh()
        {
            const string meshPath = StormDrainPipeMeshPath;
            const int radialSegments = 28;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var outerTris = new List<int>();
            var innerTris = new List<int>();
            var rimTris = new List<int>();

            void AddTubeStrip(Vector3[] centers, Vector3[] tangents, float[] radii, float vStart, float vStep, List<int> tris, bool reverseWinding)
            {
                var baseVertex = verts.Count;
                for (var r = 0; r < centers.Length; r++)
                {
                    var c = centers[r];
                    var t = tangents[r].normalized;
                    var right = Vector3.right;
                    var binormal = Vector3.Cross(t, right).normalized;
                    var rad = radii[r];
                    var vCoord = vStart + r * vStep;

                    for (var j = 0; j <= radialSegments; j++)
                    {
                        var phi = (j / (float)radialSegments) * Mathf.PI * 2f;
                        var radialDir = Mathf.Cos(phi) * right + Mathf.Sin(phi) * binormal;
                        verts.Add(c + radialDir * rad);
                        uvs.Add(new Vector2(j / (float)radialSegments, vCoord));
                    }
                }

                var stride = radialSegments + 1;
                for (var r = 0; r < centers.Length - 1; r++)
                {
                    for (var j = 0; j < radialSegments; j++)
                    {
                        var v00 = baseVertex + r * stride + j;
                        var v01 = v00 + 1;
                        var v10 = baseVertex + (r + 1) * stride + j;
                        var v11 = v10 + 1;
                        if (!reverseWinding)
                        {
                            tris.Add(v00); tris.Add(v01); tris.Add(v11);
                            tris.Add(v00); tris.Add(v11); tris.Add(v10);
                        }
                        else
                        {
                            tris.Add(v00); tris.Add(v11); tris.Add(v01);
                            tris.Add(v00); tris.Add(v10); tris.Add(v11);
                        }
                    }
                }
            }

            var shaftCenters = new List<Vector3>();
            var shaftTangents = new List<Vector3>();
            var shaftRadii = new List<float>();

            shaftCenters.Add(new Vector3(0f, -2.20f, -1.15f)); shaftTangents.Add(Vector3.up); shaftRadii.Add(0.58f);
            shaftCenters.Add(new Vector3(0f, 0.45f, -1.15f)); shaftTangents.Add(Vector3.up); shaftRadii.Add(0.58f);

            const int elbowSteps = 12;
            const float bendR = 0.85f;
            var pivot = new Vector3(0f, 0.45f, -0.30f);
            for (var s = 1; s <= elbowSteps; s++)
            {
                var theta = (s / (float)elbowSteps) * (Mathf.PI * 0.5f);
                var c = pivot + new Vector3(0f, Mathf.Sin(theta) * bendR, -Mathf.Cos(theta) * bendR);
                var t = new Vector3(0f, Mathf.Cos(theta), Mathf.Sin(theta));
                shaftCenters.Add(c);
                shaftTangents.Add(t);
                shaftRadii.Add(0.58f);
            }

            shaftCenters.Add(new Vector3(0f, 1.30f, 0.18f)); shaftTangents.Add(Vector3.forward); shaftRadii.Add(0.58f);
            AddTubeStrip(shaftCenters.ToArray(), shaftTangents.ToArray(), shaftRadii.ToArray(), 0f, 0.1f, outerTris, false);

            AddTubeStrip(
                new[] { new Vector3(0f, 1.30f, 0.18f), new Vector3(0f, 1.30f, 0.21f) },
                new[] { Vector3.forward, Vector3.forward },
                new[] { 0.58f, 0.76f },
                0.0f, 0.12f, rimTris, false);
            AddTubeStrip(
                new[] { new Vector3(0f, 1.30f, 0.21f), new Vector3(0f, 1.30f, 0.75f) },
                new[] { Vector3.forward, Vector3.forward },
                new[] { 0.76f, 0.76f },
                0.12f, 0.68f, rimTris, false);
            AddTubeStrip(
                new[] { new Vector3(0f, 1.30f, 0.75f), new Vector3(0f, 1.30f, 0.79f), new Vector3(0f, 1.30f, 0.80f), new Vector3(0f, 1.30f, 0.78f) },
                new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward },
                new[] { 0.76f, 0.73f, 0.54f, 0.50f },
                0.80f, 0.06f, rimTris, false);

            AddTubeStrip(
                new[] { new Vector3(0f, 1.30f, 0.78f), new Vector3(0f, 1.30f, -0.28f) },
                new[] { Vector3.forward, Vector3.forward },
                new[] { 0.50f, 0.50f },
                0f, 1f, innerTris, false);

            var capCenterIdx = verts.Count;
            var capCenter = new Vector3(0f, 1.30f, -0.28f);
            verts.Add(capCenter);
            uvs.Add(new Vector2(0.5f, 0.5f));
            var ringStart = verts.Count;
            for (var j = 0; j <= radialSegments; j++)
            {
                var phi = (j / (float)radialSegments) * Mathf.PI * 2f;
                verts.Add(capCenter + new Vector3(Mathf.Cos(phi) * 0.50f, -Mathf.Sin(phi) * 0.50f, 0f));
                uvs.Add(new Vector2(0.5f, 0.5f));
            }
            for (var j = 0; j < radialSegments; j++)
            {
                innerTris.Add(capCenterIdx);
                innerTris.Add(ringStart + j + 1);
                innerTris.Add(ringStart + j);
            }

            var mesh = new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(StormDrainPipeMeshPath) };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 3;
            mesh.SetTriangles(outerTris, 0);
            mesh.SetTriangles(innerTris, 1);
            mesh.SetTriangles(rimTris, 2);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                AssetDatabase.SaveAssets();
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, meshPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        }

        static Texture2D SaveProceduralPng(string assetPath, int width, int height, Func<int, int, Color> pixelFunc)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                    pixels[y * width + x] = pixelFunc(x, y);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            var png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            System.IO.File.WriteAllBytes(assetPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        const string StormDrainPrefabPath = "Assets/_Game/Reef/Prefabs/P_StormDrain.prefab";
        const string StormDrainConcreteTexPath = "Assets/_Game/Reef/Textures/T_StormDrainConcrete.png";
        const string StormDrainPipeMeshPath = "Assets/_Game/Reef/Meshes/SM_StormDrainPipe.asset";
        const string StormDrainPipeName = "StormDrainPipe";
        const string LegacyStormDrainPipeName = "SM_StormDrainPipe";

        public static void RefreshStormDrainRim()
        {
            var concreteTex = AssetDatabase.LoadAssetAtPath<Texture2D>(StormDrainConcreteTexPath);
            if (!concreteTex) throw new InvalidOperationException($"Missing {StormDrainConcreteTexPath}");
            var rimMat = EnsureStormDrainRimMaterial(concreteTex);

            var root = PrefabUtility.LoadPrefabContents(StormDrainPrefabPath);
            try
            {
                var legacy = root.transform.Find(LegacyStormDrainPipeName);
                if (legacy) UnityEngine.Object.DestroyImmediate(legacy.gameObject);
                var pipe = root.transform.Find(StormDrainPipeName);
                if (!pipe) throw new InvalidOperationException("P_StormDrain has no pipe child to refresh.");
                var materials = pipe.GetComponent<MeshRenderer>().sharedMaterials;
                materials[2] = rimMat;
                pipe.GetComponent<MeshRenderer>().sharedMaterials = materials;
                PrefabUtility.SaveAsPrefabAsset(root, StormDrainPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
        }

        static Material EnsureStormDrainRimMaterial(Texture2D concreteTex)
        {
            var mat = EnsureLitTexMaterial(
                "Assets/_Game/Reef/Materials/M_StormDrainRim.mat",
                "M_StormDrainRim",
                new Color(0.80f, 0.78f, 0.64f, 1f),
                0.14f,
                0f,
                concreteTex);
            mat.SetTexture("_MainTex", concreteTex);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        static void BuildStormDrainPipeBuried()
        {
            const string drainPath = StormDrainPrefabPath;
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Reef/Textures"))
                AssetDatabase.CreateFolder("Assets/_Game/Reef", "Textures");

            const string concreteTexPath = StormDrainConcreteTexPath;

            float Hash2D(int x, int y, int seed)
            {
                unchecked
                {
                    var n = x * 374761393 + y * 668265263 + seed * 1442695041;
                    n = (n ^ (n >> 13)) * 1274126177;
                    n ^= n >> 16;
                    return (n & 0x7FFFFFFF) / (float)0x7FFFFFFF;
                }
            }

            var concreteTex = SaveProceduralPng(concreteTexPath, 256, 256, (x, y) =>
            {
                var u = x / 256f;
                var v = y / 256f;
                var fine = Hash2D(x, y, 17);
                var coarse = Hash2D(x / 4, y / 4, 41);
                var baseVal = 0.56f + (fine - 0.5f) * 0.14f + (coarse - 0.5f) * 0.10f;

                var streakNoise = Hash2D(x / 3, 0, 93);
                var streakWave = Mathf.Sin(u * Mathf.PI * 14f + streakNoise * 3.2f) * 0.5f + 0.5f;
                var streakStrength = Mathf.Clamp01((streakWave - 0.58f) * 2.4f) * (0.45f + 0.55f * (1f - v));
                var rustTint = new Color(0.24f, 0.19f, 0.14f, 1f);
                var algaeTint = new Color(0.20f, 0.28f, 0.19f, 1f);
                var streakColor = streakNoise > 0.45f ? algaeTint : rustTint;
                var concreteColor = new Color(baseVal, baseVal + 0.01f, baseVal, 1f);
                return Color.Lerp(concreteColor, streakColor, streakStrength * 0.65f);
            });

            var concreteMat = EnsureLitTexMaterial(
                "Assets/_Game/Reef/Materials/M_StormDrainConcrete.mat",
                "M_StormDrainConcrete",
                new Color(0.58f, 0.60f, 0.59f, 1f),
                0.16f,
                0.04f,
                concreteTex);
            var interiorMat = EnsureLitTexMaterial(
                "Assets/_Game/Reef/Materials/M_StormDrainInterior.mat",
                "M_StormDrainInterior",
                new Color(0.03f, 0.04f, 0.04f, 1f),
                0.08f,
                0f);
            var rimMat = EnsureStormDrainRimMaterial(concreteTex);
            var rustMat = EnsureLitTexMaterial(
                "Assets/_Game/Reef/Materials/M_StormDrainRust.mat",
                "M_StormDrainRust",
                new Color(0.26f, 0.17f, 0.12f, 1f),
                0.24f,
                0.58f);

            var pipeMesh = BuildStormDrainPipeMesh();

            var root = PrefabUtility.LoadPrefabContents(drainPath);
            try
            {
                foreach (var oldName in new[] { "BuriedPipeSleeve", "ConcreteHeadwall", "PipeEmbankmentMound", StormDrainPipeName, LegacyStormDrainPipeName, "PipeGrateBar_0", "PipeGrateBar_1", "PipeGrateBar_2" })
                {
                    var old = root.transform.Find(oldName);
                    if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
                }

                var pipeGo = new GameObject(StormDrainPipeName);
                pipeGo.transform.SetParent(root.transform, false);
                var pipeMf = pipeGo.AddComponent<MeshFilter>();
                pipeMf.sharedMesh = pipeMesh;
                var pipeMr = pipeGo.AddComponent<MeshRenderer>();
                pipeMr.sharedMaterials = new[] { concreteMat, interiorMat, rimMat };
                var pipeMc = pipeGo.AddComponent<MeshCollider>();
                pipeMc.sharedMesh = pipeMesh;
                pipeMc.convex = false;

                float[] grateXs = { -0.24f, 0f, 0.24f };
                float[] grateHeights = { 0.84f, 0.96f, 0.84f };
                for (var g = 0; g < grateXs.Length; g++)
                {
                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bar.name = $"PipeGrateBar_{g}";
                    bar.transform.SetParent(pipeGo.transform, false);
                    bar.transform.localPosition = new Vector3(grateXs[g], 1.30f, 0.70f);
                    bar.transform.localRotation = Quaternion.identity;
                    bar.transform.localScale = new Vector3(0.045f, grateHeights[g], 0.045f);
                    var barCol = bar.GetComponent<Collider>();
                    if (barCol) UnityEngine.Object.DestroyImmediate(barCol);
                    var barMr = bar.GetComponent<MeshRenderer>();
                    if (barMr) barMr.sharedMaterial = rustMat;
                }

                var sleeve = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                sleeve.name = "BuriedPipeSleeve";
                sleeve.transform.SetParent(root.transform, false);
                sleeve.transform.localPosition = new Vector3(0f, -1.60f, -1.15f);
                sleeve.transform.localRotation = Quaternion.identity;
                sleeve.transform.localScale = new Vector3(1.14f, 1.6f, 1.14f);
                var sleeveMr = sleeve.GetComponent<MeshRenderer>();
                if (sleeveMr) sleeveMr.sharedMaterial = concreteMat;

                var rockMat = AssetDatabase.LoadAssetAtPath<Material>(RockDropOffMatPath) ?? concreteMat;
                var sandMat = AssetDatabase.LoadAssetAtPath<Material>(SlopeMatPath) ?? rockMat;
                var moundRoot = new GameObject("PipeEmbankmentMound");
                moundRoot.transform.SetParent(root.transform, false);
                Vector3[] moundOffsets =
                {
                    new Vector3(-0.78f, -0.04f, -1.15f),
                    new Vector3(0.78f, -0.04f, -1.15f),
                    new Vector3(0f, -0.02f, -1.92f),
                    new Vector3(0f, -0.08f, -0.38f),
                };
                Vector3[] moundScales =
                {
                    new Vector3(1.35f, 0.55f, 1.55f),
                    new Vector3(1.35f, 0.55f, 1.55f),
                    new Vector3(1.80f, 0.60f, 1.35f),
                    new Vector3(1.55f, 0.45f, 1.15f),
                };
                for (var i = 0; i < moundOffsets.Length; i++)
                {
                    var blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    blob.name = $"Embankment_{i:00}";
                    blob.transform.SetParent(moundRoot.transform, false);
                    blob.transform.localPosition = moundOffsets[i];
                    blob.transform.localRotation = Quaternion.Euler(4f * i, 37f * i, 0f);
                    blob.transform.localScale = moundScales[i];
                    var sc = blob.GetComponent<SphereCollider>();
                    if (sc) UnityEngine.Object.DestroyImmediate(sc);
                    var bMr = blob.GetComponent<MeshRenderer>();
                    if (bMr) bMr.sharedMaterial = i % 2 == 0 ? sandMat : rockMat;
                }

                var outflow = root.transform.Find("Outflow");
                if (outflow)
                {
                    outflow.localPosition = new Vector3(0f, 1.30f, 0.84f);
                    outflow.localRotation = Quaternion.identity;
                    var ps = outflow.GetComponent<ParticleSystem>();
                    if (ps)
                    {
                        var shape = ps.shape;
                        shape.radius = 0.26f;
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, drainPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void ConfigureLifeguardTowerCrouchColliders()
        {
            var tower = FindSceneObjectIncludingInactive("LifeguardTower");
            if (!tower) return;

            var oldColRoot = tower.transform.Find("TowerColliders");
            if (oldColRoot) UnityEngine.Object.DestroyImmediate(oldColRoot.gameObject);

            foreach (var mc in tower.GetComponentsInChildren<MeshCollider>(true))
                mc.enabled = false;

            var mf = tower.GetComponentInChildren<MeshFilter>(true);
            var meshBounds = mf && mf.sharedMesh
                ? mf.sharedMesh.bounds
                : new Bounds(new Vector3(1.66f, 3.14f, 0f), new Vector3(7.42f, 6.28f, 3.18f));
            LifeguardChair.ResolveLayout(meshBounds, out var seatLocal, out _, out _, out var stairsSign);

            var colRoot = new GameObject("TowerColliders");
            colRoot.transform.SetParent(tower.transform, false);

            var towerCenterX = -stairsSign * 0.2f;
            var postHalfX = 1.35f;
            var postHalfZ = 1.15f;

            void AddBox(string boxName, Vector3 center, Vector3 size, Vector3? euler = null) =>
                AddSolidBoxColliderChild(colRoot.transform, boxName, center, size, euler);

            AddBox("Post_FL", new Vector3(towerCenterX - postHalfX, 1.30f, postHalfZ), new Vector3(0.34f, 2.60f, 0.34f));
            AddBox("Post_FR", new Vector3(towerCenterX + postHalfX, 1.30f, postHalfZ), new Vector3(0.34f, 2.60f, 0.34f));
            AddBox("Post_BL", new Vector3(towerCenterX - postHalfX, 1.30f, -postHalfZ), new Vector3(0.34f, 2.60f, 0.34f));
            AddBox("Post_BR", new Vector3(towerCenterX + postHalfX, 1.30f, -postHalfZ), new Vector3(0.34f, 2.60f, 0.34f));

            AddBox("UnderDeckBeam", new Vector3(towerCenterX, 1.98f, 0f), new Vector3(3.04f, 1.20f, 2.62f));
            AddBox("PlatformDeck", new Vector3(0f, 2.54f, 0f), new Vector3(3.64f, 0.16f, 2.74f));
            AddBox("ChairBase", new Vector3(seatLocal.x, 2.84f, seatLocal.z), new Vector3(0.95f, 0.56f, 0.95f));

            AddBox("Fence_Front", new Vector3(0f, 3.15f, 1.24f), new Vector3(3.64f, 1.12f, 0.22f));
            AddBox("Fence_Back", new Vector3(0f, 3.15f, -1.24f), new Vector3(3.64f, 1.12f, 0.22f));
            AddBox("Fence_FarSide", new Vector3(-stairsSign * 1.72f, 3.15f, 0f), new Vector3(0.22f, 1.12f, 2.64f));
            AddBox("Fence_StairSide_Front", new Vector3(stairsSign * 1.72f, 3.15f, 0.89f), new Vector3(0.22f, 1.12f, 0.80f));
            AddBox("Fence_StairSide_Back", new Vector3(stairsSign * 1.72f, 3.15f, -1.09f), new Vector3(0.22f, 1.12f, 0.40f));

            var stairBottom = new Vector3(stairsSign * 5.20f, 0.55f, 0f);
            var stairTop = new Vector3(stairsSign * 1.75f, 3.05f, 0f);
            var stairDelta = stairTop - stairBottom;
            var stairEuler = Quaternion.LookRotation(stairDelta.normalized, Vector3.up).eulerAngles;
            var stairMid = (stairBottom + stairTop) * 0.5f;
            AddBox("StairRail_Front", new Vector3(stairMid.x, stairMid.y + 0.42f, 0.48f), new Vector3(0.16f, 0.95f, stairDelta.magnitude + 0.2f), stairEuler);
            AddBox("StairRail_Back", new Vector3(stairMid.x, stairMid.y + 0.42f, -0.88f), new Vector3(0.16f, 0.95f, stairDelta.magnitude + 0.2f), stairEuler);

            AddBox("UpperPost_FL", new Vector3(-1.44f, 3.72f, 1.04f), new Vector3(0.24f, 2.24f, 0.24f));
            AddBox("UpperPost_FR", new Vector3(1.44f, 3.72f, 1.04f), new Vector3(0.24f, 2.24f, 0.24f));
            AddBox("UpperPost_BL", new Vector3(-1.44f, 3.72f, -1.04f), new Vector3(0.24f, 2.24f, 0.24f));
            AddBox("UpperPost_BR", new Vector3(1.44f, 3.72f, -1.04f), new Vector3(0.24f, 2.24f, 0.24f));
            AddBox("RoofBase", new Vector3(0f, 4.82f, 0f), new Vector3(4.12f, 0.20f, 3.20f));
            AddBox("RoofSlopeFront", new Vector3(0f, 5.18f, 0.78f), new Vector3(3.96f, 0.22f, 1.72f), new Vector3(26f, 0f, 0f));
            AddBox("RoofSlopeBack", new Vector3(0f, 5.18f, -0.78f), new Vector3(3.96f, 0.22f, 1.72f), new Vector3(-26f, 0f, 0f));
            AddBox("RoofPeak", new Vector3(0f, 5.52f, 0f), new Vector3(2.60f, 0.26f, 0.62f));

            EditorUtility.SetDirty(tower);
        }

        static void GroundPlayerAndShoreSpawns()
        {
            Physics.SyncTransforms();
            var sandGo = FindSceneObjectIncludingInactive("SM_BeachSand");
            var sandCol = sandGo ? sandGo.GetComponent<Collider>() : null;

            float ResolveSandY(float x, float z)
            {
                if (sandCol && sandCol.enabled && sandCol.Raycast(new Ray(new Vector3(x, 12f, z), Vector3.down), out var hit, 45f))
                    return hit.point.y;
                return GroundYAt(x, z, 0.5f);
            }

            var player = FindSceneObjectIncludingInactive("Player");
            if (player)
            {
                var p = player.transform.position;
                var gy = ResolveSandY(p.x, p.z);
                player.transform.position = new Vector3(p.x, gy + 0.02f, p.z);
                EditorUtility.SetDirty(player);
            }
            var shore = FindSceneObjectIncludingInactive("RescueShore");
            if (shore)
            {
                var s = shore.transform.position;
                var gy = ResolveSandY(s.x, s.z);
                shore.transform.position = new Vector3(s.x, gy + 0.02f, s.z);
                EditorUtility.SetDirty(shore);
            }
        }

        static void PlaceBeachPropsTownsfolkAndTourists()
        {
            var oldShack = GameObject.Find("P_SarisShack");
            if (oldShack) UnityEngine.Object.DestroyImmediate(oldShack);
            var shackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SarisShackPrefabPath);
            var beachRoot = GameObject.Find("BeachDockHut");
            var shackPos = new Vector3(15f, GroundYAt(15f, -18f), -18f);
            if (shackPrefab)
            {
                var shack = (GameObject)PrefabUtility.InstantiatePrefab(shackPrefab, beachRoot ? beachRoot.transform : null);
                shack.transform.position = shackPos;
                shack.transform.rotation = Quaternion.Euler(0f, -32f, 0f);
                EditorUtility.SetDirty(shack);
            }

            var oldClinic = GameObject.Find("P_Clinic");
            if (oldClinic) UnityEngine.Object.DestroyImmediate(oldClinic);
            var clinicPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ClinicPrefabPath);
            if (clinicPrefab)
            {
                var clinicPos = new Vector3(5.5f, GroundYAt(5.5f, -29f) - 0.04f, -29f);
                var clinicGo = (GameObject)PrefabUtility.InstantiatePrefab(clinicPrefab, beachRoot ? beachRoot.transform : null);
                clinicGo.name = "P_Clinic";
                clinicGo.transform.position = clinicPos;
                clinicGo.transform.rotation = Quaternion.identity;
                EditorUtility.SetDirty(clinicGo);
            }

            var palmsRoot = GameObject.Find("BeachPalms");
            if (palmsRoot) UnityEngine.Object.DestroyImmediate(palmsRoot);
            palmsRoot = new GameObject("BeachPalms");
            if (beachRoot) palmsRoot.transform.SetParent(beachRoot.transform, false);
            var palmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PalmTreePrefabPath);
            var leaningPalmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BeachPalmLeaningPrefabPath);
            var almondPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BeachAlmondTreePrefabPath);
            if (palmPrefab || leaningPalmPrefab || almondPrefab)
            {
                (Vector2 pos, int kind, float yaw)[] treeSpots =
                {
                    (new Vector2(-24f, -29f), 1, 20f),
                    (new Vector2(-26f, -18f), 2, 75f),
                    (new Vector2(-23f, -8f),  0, 110f),
                    (new Vector2(-19f, -33f), 1, -35f),
                    (new Vector2(-10f, -34f), 2, 145f),
                    (new Vector2(-1.5f, -34f), 1, 45f),
                    (new Vector2(11.5f, -31.5f), 2, -25f),
                    (new Vector2(10.5f, -35.5f), 1, 160f),
                    (new Vector2(21f, -29f),  1, -60f),
                    (new Vector2(24f, -19f),  2, 30f),
                    (new Vector2(22f, -9f),   0, -110f),
                    (new Vector2(26f, -26f),  1, 95f),
                    (new Vector2(-31f, -24f), 2, 120f),
                    (new Vector2(30f, -22f),  1, -80f)
                };
                for (var i = 0; i < treeSpots.Length; i++)
                {
                    var spot = treeSpots[i];
                    var chosen = spot.kind == 2 ? (almondPrefab ?? palmPrefab)
                        : spot.kind == 1 ? (leaningPalmPrefab ?? palmPrefab)
                        : (palmPrefab ?? leaningPalmPrefab);
                    if (!chosen) continue;
                    var tree = (GameObject)PrefabUtility.InstantiatePrefab(chosen, palmsRoot.transform);
                    tree.name = $"BeachTree_{i:00}";
                    tree.transform.position = new Vector3(spot.pos.x, GroundYAt(spot.pos.x, spot.pos.y) - 0.05f, spot.pos.y);
                    tree.transform.rotation = Quaternion.Euler(0f, spot.yaw, 0f);
                    var s = 0.94f + (i % 3) * 0.12f;
                    tree.transform.localScale = new Vector3(s, s, s);
                }
            }

            var npcContainer = GameObject.Find("Townsfolk");
            if (npcContainer) UnityEngine.Object.DestroyImmediate(npcContainer);
            npcContainer = new GameObject("Townsfolk");
            if (beachRoot) npcContainer.transform.SetParent(beachRoot.transform, false);

            GameObject SpawnTownsfolk(string prefabPath, string name, Vector3 pos, float yaw)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (!pf) return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, npcContainer.transform);
                go.name = name;
                go.transform.position = new Vector3(pos.x, GroundYAt(pos.x, pos.z), pos.z);
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                return go;
            }

            SpawnTownsfolk("Assets/_Game/Townsfolk/Prefabs/P_BuSari.prefab", "P_BuSari", new Vector3(12.2f, 0.5f, -16.2f), -135f);
            SpawnTownsfolk("Assets/_Game/Townsfolk/Prefabs/P_PakDarto.prefab", "P_PakDarto", new Vector3(8.5f, 0.5f, -3.5f), -150f);
            SpawnTownsfolk("Assets/_Game/Townsfolk/Prefabs/P_PakHadi.prefab", "P_PakHadi", new Vector3(-9.5f, 0.5f, -11.5f), 145f);

            var touristsRoot = GameObject.Find("BeachTourists");
            if (touristsRoot) UnityEngine.Object.DestroyImmediate(touristsRoot);
            touristsRoot = new GameObject("BeachTourists");
            var bTourist = AssetDatabase.LoadAssetAtPath<GameObject>(BeachTouristPrefabPath);
            var sTourist = AssetDatabase.LoadAssetAtPath<GameObject>(SnorkelTouristPrefabPath);
            var spawnedTourists = new List<GameObject>();
            Vector3[] touristSpots =
            {
                new Vector3(4.2f, 0f, -19.5f),
                new Vector3(17.5f, 0f, -11.5f),
                new Vector3(-16.5f, 0f, -15.5f),
                new Vector3(14.5f, 0f, -22.5f),
                new Vector3(6.5f, 0f, -2.0f),
                new Vector3(-3.5f, 0f, -24.5f),
            };
            for (var i = 0; i < touristSpots.Length; i++)
            {
                var pf = i % 2 == 0 ? bTourist : sTourist;
                if (!pf) continue;
                var pos = touristSpots[i];
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, touristsRoot.transform);
                inst.name = $"Tourist_{i:00}";
                inst.transform.position = new Vector3(pos.x, GroundYAt(pos.x, pos.z), pos.z);
                inst.transform.rotation = Quaternion.Euler(0f, i * 40f - 20f, 0f);
                inst.SetActive(false);
                spawnedTourists.Add(inst);
            }
            var crowd = touristsRoot.AddComponent<BeachTouristCrowd>();
            crowd.SetTourists(spawnedTourists.ToArray());
        }

        static void PlaceZone2Zone3AndStormDrain()
        {
            void ReplaceScenePrefab(string objName, string prefabPath, Vector3 pos, float rotY = 0f)
            {
                var existing = GameObject.Find(objName);
                if (existing) UnityEngine.Object.DestroyImmediate(existing);
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (!pf) throw new InvalidOperationException($"Missing prefab: {prefabPath}");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                go.name = objName;
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                EditorUtility.SetDirty(go);
            }

            ReplaceScenePrefab("P_StormDrain", "Assets/_Game/Reef/Prefabs/P_StormDrain.prefab", new Vector3(-18.5f, SeabedYAt(-18.5f, 59f, -7.85f) - 0.05f, 59f), 58f);
            ReplaceScenePrefab("P_Zone2_Garden", Zone2GardenPath, new Vector3(0f, -6f, 90f));
            ReplaceScenePrefab("P_Zone2_Atmosphere", Zone2AtmoPath, new Vector3(0f, -6f, 90f));
            ReplaceScenePrefab("P_Zone3_DropOff", Zone3DropOffPath, new Vector3(0f, -14.5f, 178f));
            ReplaceScenePrefab("P_Zone3_Atmosphere", Zone3AtmoPath, new Vector3(0f, -14.5f, 178f));

            var pelangiGo = GameObject.Find("PelangiPlanProps");
            if (pelangiGo) UnityEngine.Object.DestroyImmediate(pelangiGo);
            pelangiGo = new GameObject("PelangiPlanProps");

            var trapPf = AssetDatabase.LoadAssetAtPath<GameObject>(DrainTrapPrefabPath);
            var cupPf = AssetDatabase.LoadAssetAtPath<GameObject>(CupStandPrefabPath);
            var binPf = AssetDatabase.LoadAssetAtPath<GameObject>(NetBinPrefabPath);

            var drainGo = GameObject.Find("P_StormDrain");
            var propObjs = new List<GameObject>();
            if (trapPf)
            {
                var trap = (GameObject)PrefabUtility.InstantiatePrefab(trapPf, pelangiGo.transform);
                trap.name = "DrainTrashTrap";
                if (drainGo)
                {
                    trap.transform.position = drainGo.transform.position + drainGo.transform.rotation * new Vector3(0f, 1.30f, 0.88f);
                    trap.transform.rotation = drainGo.transform.rotation;
                }
                else
                {
                    trap.transform.position = new Vector3(-17.4f, -7.75f, 59.7f);
                    trap.transform.rotation = Quaternion.Euler(0f, 58f, 0f);
                }
                trap.SetActive(false);
                propObjs.Add(trap);
            }
            if (cupPf)
            {
                var stand = (GameObject)PrefabUtility.InstantiatePrefab(cupPf, pelangiGo.transform);
                stand.name = "CupDepositStand";
                stand.transform.position = new Vector3(11.6f, GroundYAt(11.6f, -18.5f), -18.5f);
                stand.transform.rotation = Quaternion.Euler(0f, -35f, 0f);
                stand.SetActive(false);
                propObjs.Add(stand);
            }
            if (binPf)
            {
                var netBin = (GameObject)PrefabUtility.InstantiatePrefab(binPf, pelangiGo.transform);
                netBin.name = "NetDropOffBin";
                netBin.transform.position = new Vector3(7.6f, GroundYAt(7.6f, -2.5f), -2.5f);
                netBin.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                netBin.SetActive(false);
                propObjs.Add(netBin);
            }

            var planComp = pelangiGo.AddComponent<PelangiPlanProps>();
            planComp.SetTargets(propObjs.ToArray(), GameObject.Find("P_StormDrain")?.GetComponent<StormDrain>());
        }

        static void PopulateCreaturesAcrossAllZones()
        {
            var creaturesRoot = GameObject.Find("Creatures");
            if (!creaturesRoot) creaturesRoot = new GameObject("Creatures");

            for (var i = creaturesRoot.transform.childCount - 1; i >= 0; i--)
            {
                var child = creaturesRoot.transform.GetChild(i);
                if (child.name.Contains("_Pufferfish_"))
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            var z1Zone = GameObject.Find("Zone1_Creatures")?.GetComponent<CreatureZone>();
            var jellyPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Creatures/Prefabs/P_Jellyfish.prefab");
            var pufferPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Creatures/Prefabs/P_Pufferfish.prefab");
            var zonePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Creatures/Prefabs/P_CreatureZone.prefab");
            string[] schools =
            {
                "Assets/_Game/Creatures/Prefabs/P_FishSchool_Clownfish.prefab",
                "Assets/_Game/Creatures/Prefabs/P_FishSchool_BlueTang.prefab",
                "Assets/_Game/Creatures/Prefabs/P_FishSchool_Butterflyfish.prefab"
            };

            if (z1Zone)
            {
                foreach (var jt in UnityEngine.Object.FindObjectsByType<JellyfishThinning>(FindObjectsInactive.Include))
                {
                    if (jt.transform.position.z < 90f && jt.transform.parent != z1Zone.transform)
                        jt.transform.SetParent(z1Zone.transform, true);
                }
                if (jellyPf && z1Zone.GetComponentsInChildren<JellyfishThinning>(true).Length < 4)
                {
                    Vector3[] z1Jellies = { new Vector3(-5f, -4.5f, 44f), new Vector3(7f, -4.2f, 54f) };
                    foreach (var jp in z1Jellies)
                    {
                        var j = (GameObject)PrefabUtility.InstantiatePrefab(jellyPf, z1Zone.transform);
                        j.transform.position = jp;
                    }
                }
            }

            void BuildZoneCreatures(string zoneName, ZoneId zoneId, Vector3 center, Vector3 boxSize, int jellyCount, int pufferCount, float floorY)
            {
                var old = GameObject.Find(zoneName);
                if (old) UnityEngine.Object.DestroyImmediate(old);

                var czGo = zonePf ? (GameObject)PrefabUtility.InstantiatePrefab(zonePf, creaturesRoot.transform) : new GameObject(zoneName);
                czGo.name = zoneName;
                czGo.transform.position = center;
                var box = czGo.GetComponent<BoxCollider>();
                if (box) box.size = boxSize;
                var cz = czGo.GetComponent<CreatureZone>();
                if (cz)
                {
                    var soCz = new SerializedObject(cz);
                    soCz.FindProperty("zone").enumValueIndex = (int)zoneId;
                    soCz.ApplyModifiedPropertiesWithoutUndo();
                }

                foreach (var sPath in schools)
                {
                    var spf = AssetDatabase.LoadAssetAtPath<GameObject>(sPath);
                    if (!spf) continue;
                    var s = (GameObject)PrefabUtility.InstantiatePrefab(spf, czGo.transform);
                    s.transform.localPosition = Vector3.zero;
                }

                var rng = new System.Random((int)zoneId * 913 + 77);
                for (var i = 0; i < jellyCount && jellyPf; i++)
                {
                    var j = (GameObject)PrefabUtility.InstantiatePrefab(jellyPf, czGo.transform);
                    j.transform.position = new Vector3(
                        center.x + Mathf.Lerp(-boxSize.x * 0.36f, boxSize.x * 0.36f, (float)rng.NextDouble()),
                        center.y + Mathf.Lerp(-1.2f, 1.8f, (float)rng.NextDouble()),
                        center.z + Mathf.Lerp(-boxSize.z * 0.34f, boxSize.z * 0.34f, (float)rng.NextDouble()));
                }

                for (var i = 0; i < pufferCount && pufferPf; i++)
                {
                    var p = (GameObject)PrefabUtility.InstantiatePrefab(pufferPf, czGo.transform);
                    p.name = $"{zoneName}_Pufferfish_{i:00}";
                    p.transform.position = new Vector3(
                        center.x + Mathf.Lerp(-14f, 14f, (float)rng.NextDouble()),
                        floorY + 1.8f + (float)rng.NextDouble() * 1.4f,
                        center.z + Mathf.Lerp(-13f, 13f, (float)rng.NextDouble()));
                }
            }

            BuildZoneCreatures("Zone2_Creatures", ZoneId.CoralGarden, new Vector3(0f, -10.5f, 143f), new Vector3(34f, 8f, 38f), 5, 4, -13.8f);
            BuildZoneCreatures("Zone3_Creatures", ZoneId.DropOff, new Vector3(0f, -18.5f, 232f), new Vector3(36f, 9f, 40f), 6, 5, -22.2f);

            var oldTurtle = GameObject.Find("P_TurtleGhostNet");
            if (oldTurtle) UnityEngine.Object.DestroyImmediate(oldTurtle);
            var turtlePf = AssetDatabase.LoadAssetAtPath<GameObject>(TurtlePrefabPath);
            if (turtlePf)
            {
                var turtle = (GameObject)PrefabUtility.InstantiatePrefab(turtlePf, creaturesRoot.transform);
                turtle.name = "P_TurtleGhostNet";
                var tx = 3.6f;
                var tz = 229f;
                turtle.transform.position = new Vector3(tx, GroundYAt(tx, tz, -22.2f) + 1.05f, tz);
                turtle.transform.rotation = Quaternion.Euler(0f, -145f, 0f);
            }
        }

        static void PopulateAllFifteenTrashTypes()
        {
            GameObject LoadTrash(string shortName) =>
                AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/TrashBeach/Prefabs/P_Trash_{shortName}.prefab");

            void SpawnZoneTrash(string rootName, ZoneId zoneId, string[] shortNames, float zMin, float zMax, float xHalf, float fallbackY, int seed, bool startActive = true)
            {
                var existing = FindSceneObjectIncludingInactive(rootName);
                if (existing) UnityEngine.Object.DestroyImmediate(existing);
                var container = new GameObject(rootName);
                container.SetActive(startActive);

                var rng = new System.Random(seed);
                for (var i = 0; i < shortNames.Length; i++)
                {
                    var pf = LoadTrash(shortNames[i]);
                    if (!pf) continue;
                    var x = Mathf.Lerp(-xHalf, xHalf, (float)rng.NextDouble());
                    var z = Mathf.Lerp(zMin, zMax, (float)rng.NextDouble());
                    var y = GroundYAt(x, z, fallbackY);
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, container.transform);
                    go.transform.position = new Vector3(x, y, z);
                    TrashNaturalPose.PlaceOnSurface(go.transform, new Vector3(x, y, z), Vector3.up, seed + i, 0.015f);

                    var item = go.GetComponent<TrashItem>();
                    if (item) item.Setup(item.Type, zoneId, false);
                    EditorUtility.SetDirty(go);
                }
            }

            string[] rainDrainItems =
            {
                "Cup", "Straw", "PlasticBag", "Wrapper", "PlasticBottle",
                "RustyPaintCan", "SodaCan", "GlassBottle", "FlipFlop", "FishingLine"
            };
            SpawnZoneTrash("DrainSetbackTrash", ZoneId.Lagoon, rainDrainItems, 58f, 69f, 7.5f, -7.85f, 2201, startActive: false);
            var drainRoot = FindSceneObjectIncludingInactive("DrainSetbackTrash");
            if (drainRoot)
            {
                foreach (Transform c in drainRoot.transform)
                    c.position = new Vector3(c.position.x - 10f, GroundYAt(c.position.x - 10f, c.position.z, -7.85f) + 0.02f, c.position.z);
            }

            string[] z2Types =
            {
                "GlassBottle", "FlipFlop", "FishingLine", "PlasticCrate", "GlassBottle", "FlipFlop",
                "FishingLine", "PlasticCrate", "Tyre", "RustyPaintCan", "Cup", "Straw",
                "GlassBottle", "FlipFlop", "FishingLine", "PlasticCrate", "SodaCan", "PlasticBottle",
                "PlasticBag", "Wrapper", "Tyre", "GlassBottle", "FlipFlop", "FishingLine"
            };
            SpawnZoneTrash("Zone2_Trash", ZoneId.CoralGarden, z2Types, 126f, 162f, 15.5f, -13.85f, 3307);

            string[] z3Types =
            {
                "Tyre", "RustyPaintCan", "ShoppingTrolley", "GhostNet", "UnderwaterCamera", "FishingLine",
                "PlasticCrate", "GlassBottle", "Tyre", "RustyPaintCan", "ShoppingTrolley", "GhostNet",
                "UnderwaterCamera", "FishingLine", "PlasticCrate", "GlassBottle", "FlipFlop", "Tyre",
                "RustyPaintCan", "ShoppingTrolley", "UnderwaterCamera", "FishingLine", "GhostNet", "PlasticCrate"
            };
            SpawnZoneTrash("Zone3_Trash", ZoneId.DropOff, z3Types, 212f, 250f, 16.5f, -22.2f, 4409);

            string[] endingBTypes = { "Cup", "Straw", "PlasticBag", "Wrapper", "SodaCan", "PlasticBottle", "RustyPaintCan", "Cup" };
            SpawnZoneTrash("EndingB_DriftTrash", ZoneId.Lagoon, endingBTypes, 24f, 64f, 14f, -7.85f, 5511, startActive: false);
        }

        static void RelocateDockAndDryTrashUnderwater()
        {
            Physics.SyncTransforms();
            var dock = FindSceneObjectIncludingInactive("P_Dock");
            var hasDockBounds = false;
            var dockBounds = new Bounds(new Vector3(12f, 1f, 10f), new Vector3(8f, 10f, 24f));
            if (dock)
            {
                var rends = dock.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    dockBounds = rends[0].bounds;
                    for (var i = 1; i < rends.Length; i++) dockBounds.Encapsulate(rends[i].bounds);
                    dockBounds.Expand(new Vector3(3.0f, 20f, 3.0f));
                    hasDockBounds = true;
                }
            }

            var rng = new System.Random(7703);
            foreach (var item in UnityEngine.Object.FindObjectsByType<TrashItem>(FindObjectsInactive.Include))
            {
                if (!item) continue;
                var p = item.transform.position;
                var insideDock = hasDockBounds && p.x >= dockBounds.min.x && p.x <= dockBounds.max.x && p.z >= dockBounds.min.z && p.z <= dockBounds.max.z;
                if (!insideDock && p.y <= -0.35f) continue;

                float nx = 0f, nz = 32f, ny = -6.5f;
                for (var attempt = 0; attempt < 20; attempt++)
                {
                    nx = attempt % 2 == 0
                        ? Mathf.Lerp(-17f, 5f, (float)rng.NextDouble())
                        : Mathf.Lerp(17.5f, 22.5f, (float)rng.NextDouble());
                    nz = Mathf.Lerp(24f, 60f, (float)rng.NextDouble());
                    ny = GroundYAt(nx, nz, -6.5f);
                    var stillInDock = hasDockBounds && nx >= dockBounds.min.x && nx <= dockBounds.max.x && nz >= dockBounds.min.z && nz <= dockBounds.max.z;
                    if (!stillInDock && ny <= -0.6f) break;
                }
                TrashNaturalPose.PlaceOnSurface(item.transform, new Vector3(nx, ny, nz), Vector3.up, rng.Next(), 0.015f);
                EditorUtility.SetDirty(item.gameObject);
            }
        }

        static void WireFullStoryEndingAndSaveSystem(StoryTuning tuning)
        {
            var swim = UnityEngine.Object.FindAnyObjectByType<SwimController>(FindObjectsInactive.Include);
            var wallet = UnityEngine.Object.FindAnyObjectByType<Wallet>(FindObjectsInactive.Include);
            var trashLog = UnityEngine.Object.FindAnyObjectByType<TrashLog>(FindObjectsInactive.Include);
            var spill = UnityEngine.Object.FindAnyObjectByType<TrashSpill>(FindObjectsInactive.Include);
            var collector = UnityEngine.Object.FindAnyObjectByType<TrashCollector>(FindObjectsInactive.Include);
            var shop = UnityEngine.Object.FindAnyObjectByType<Shop>(FindObjectsInactive.Include);
            var hud = UnityEngine.Object.FindAnyObjectByType<GameHud>(FindObjectsInactive.Include);
            var menus = UnityEngine.Object.FindAnyObjectByType<GameMenus>(FindObjectsInactive.Include);
            var dialogue = UnityEngine.Object.FindAnyObjectByType<DialogueBox>(FindObjectsInactive.Include);
            var chapterOne = UnityEngine.Object.FindAnyObjectByType<ChapterOneStory>(FindObjectsInactive.Include);
            var audioMgr = UnityEngine.Object.FindAnyObjectByType<GameAudioManager>(FindObjectsInactive.Include);
            var stormDrain = UnityEngine.Object.FindAnyObjectByType<StormDrain>(FindObjectsInactive.Include);
            var pelangiProps = UnityEngine.Object.FindAnyObjectByType<PelangiPlanProps>(FindObjectsInactive.Include);
            var touristCrowd = UnityEngine.Object.FindAnyObjectByType<BeachTouristCrowd>(FindObjectsInactive.Include);
            var trappedTurtle = UnityEngine.Object.FindAnyObjectByType<TrappedSeaTurtle>(FindObjectsInactive.Include);

            var rescueShore = GameObject.Find("RescueShore");
            var ivanBeach = GameObject.Find("Ivan");
            var buSari = GameObject.Find("P_BuSari");
            var pakDarto = GameObject.Find("P_PakDarto");
            var pakHadi = GameObject.Find("P_PakHadi");

            ZoneHealth lagoonZone = null, gardenZone = null, dropOffZone = null;
            foreach (var zh in UnityEngine.Object.FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include))
            {
                if (zh.Zone == ZoneId.Lagoon) lagoonZone = zh;
                else if (zh.Zone == ZoneId.CoralGarden) gardenZone = zh;
                else if (zh.Zone == ZoneId.DropOff) dropOffZone = zh;
            }

            var oldOverlays = GameObject.Find("P_StoryOverlaysUI");
            if (oldOverlays) UnityEngine.Object.DestroyImmediate(oldOverlays);
            var overlaysPf = AssetDatabase.LoadAssetAtPath<GameObject>(StoryOverlaysUiPrefabPath);
            var overlaysGo = (GameObject)PrefabUtility.InstantiatePrefab(overlaysPf);
            overlaysGo.name = "P_StoryOverlaysUI";
            var overlaysUi = overlaysGo.GetComponent<StoryOverlaysUi>();
            overlaysUi.SetSwim(swim);

            if (menus)
            {
                var soMenus = new SerializedObject(menus);
                var arr = soMenus.FindProperty("hiddenWhileMenuOpen");
                var overlayDoc = overlaysGo.GetComponent<UIDocument>();
                var found = false;
                for (var i = 0; i < arr.arraySize; i++)
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == overlayDoc) found = true;
                if (!found && overlayDoc)
                {
                    arr.arraySize++;
                    arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = overlayDoc;
                    soMenus.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(menus);
                }
            }

            GameObject oldIvanTrapped;
            while ((oldIvanTrapped = FindSceneObjectIncludingInactive("IvanTrapped")) != null)
                UnityEngine.Object.DestroyImmediate(oldIvanTrapped);
            var ivanTrappedGo = new GameObject("IvanTrapped");
            ivanTrappedGo.transform.position = new Vector3(-1.4f, GroundYAt(-1.4f, 228.5f, -22.2f) + 0.85f, 228.5f);
            ivanTrappedGo.transform.rotation = Quaternion.Euler(0f, 155f, 0f);

            var ivanFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Player/Models/SK_Ivan.fbx");
            var ivanCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(IvanCtrlPath);
            Animator trappedAnim = null;
            if (ivanFbx)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(ivanFbx, ivanTrappedGo.transform);
                model.name = "SK_Ivan_Trapped";
                var r = model.GetComponentsInChildren<Renderer>(true);
                if (r.Length > 0)
                {
                    var b = r[0].bounds;
                    for (var i = 1; i < r.Length; i++) b.Encapsulate(r[i].bounds);
                    if (b.size.y > 0.1f)
                    {
                        var sy = 1.74f / b.size.y;
                        model.transform.localScale = new Vector3(sy * 1.12f, sy, sy * 1.12f);
                    }
                }
                trappedAnim = model.GetComponentInChildren<Animator>(true);
                if (!trappedAnim) trappedAnim = model.AddComponent<Animator>();
                if (ivanCtrl) trappedAnim.runtimeAnimatorController = ivanCtrl;
            }
            var netFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Models/SK_GhostNet.fbx");
            GhostNet ivanNet = null;
            if (netFbx)
            {
                var netGo = (GameObject)PrefabUtility.InstantiatePrefab(netFbx, ivanTrappedGo.transform);
                netGo.name = "IvanGhostNet";
                netGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
                netGo.transform.localScale = Vector3.one * 1.55f;
                ivanNet = netGo.AddComponent<GhostNet>();
                var soNet = new SerializedObject(ivanNet);
                soNet.FindProperty("cutPrompt").stringValue = "[E] Cut Ivan free";
                soNet.ApplyModifiedPropertiesWithoutUndo();
            }
            var ivanRing = CreateBeaconRing(ivanTrappedGo.transform, new Color(1f, 0.56f, 0.22f, 0.65f), 2.2f, "M_BeaconRing_Ivan");
            var trappedIvanComp = ivanTrappedGo.AddComponent<TrappedIvan>();
            trappedIvanComp.Configure(ivanNet, ivanBeach, ivanRing);
            var soTi = new SerializedObject(trappedIvanComp);
            soTi.FindProperty("animator").objectReferenceValue = trappedAnim;
            soTi.ApplyModifiedPropertiesWithoutUndo();
            ivanTrappedGo.SetActive(false);

            var oldFlyover = GameObject.Find("EndingFlyover");
            if (oldFlyover) UnityEngine.Object.DestroyImmediate(oldFlyover);
            var flyGo = new GameObject("EndingFlyover");
            var camObj = new GameObject("FlyoverCamera");
            camObj.transform.SetParent(flyGo.transform, false);
            var flyCam = camObj.AddComponent<Camera>();
            flyCam.fieldOfView = 55f;
            flyCam.farClipPlane = 900f;
            flyCam.depth = 12f;
            flyCam.enabled = false;
            var urp = camObj.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            urp.requiresDepthOption = CameraOverrideOption.On;

            GameObject badgeObj = null;
            var badgeFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Player/Models/SM_LifeguardBadge.fbx");
            if (badgeFbx)
            {
                badgeObj = (GameObject)PrefabUtility.InstantiatePrefab(badgeFbx, flyGo.transform);
                badgeObj.name = "AwardBadge";
                badgeObj.transform.localScale = Vector3.one * 1.6f;
                badgeObj.SetActive(false);
            }

            var flyComp = flyGo.AddComponent<EndingFlyover>();
            var atmoList = UnityEngine.Object.FindObjectsByType<ZoneAtmosphere>(FindObjectsInactive.Include);
            var zoneList = new[] { lagoonZone, gardenZone, dropOffZone };
            flyComp.ConfigureReferences(
                flyCam,
                swim,
                swim ? swim.GetComponent<DiverArms>() : null,
                pelangiProps,
                stormDrain,
                FindSceneObjectIncludingInactive("EndingB_DriftTrash"),
                badgeObj,
                atmoList,
                zoneList);

            var storyGo = chapterOne ? chapterOne.gameObject : GameObject.Find("Story");
            if (!storyGo) storyGo = new GameObject("Story");

            var beachRating = storyGo.GetComponent<BeachRating>();
            if (!beachRating) beachRating = storyGo.AddComponent<BeachRating>();
            beachRating.Configure(tuning, spill);

            var tracker = storyGo.GetComponent<ReefProgressTracker>();
            if (!tracker) tracker = storyGo.AddComponent<ReefProgressTracker>();
            tracker.RegisterZones(lagoonZone, gardenZone, dropOffZone);
            var soTracker = new SerializedObject(tracker);
            soTracker.FindProperty("wallet").objectReferenceValue = wallet;
            soTracker.ApplyModifiedPropertiesWithoutUndo();

            Texture2D Portrait(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Game/Player/Textures/Portraits/{file}.png");

            var storyMgr = storyGo.GetComponent<StoryManager>();
            if (!storyMgr) storyMgr = storyGo.AddComponent<StoryManager>();
            var soSm = new SerializedObject(storyMgr);
            soSm.FindProperty("tuning").objectReferenceValue = tuning;
            soSm.FindProperty("swim").objectReferenceValue = swim;
            soSm.FindProperty("wallet").objectReferenceValue = wallet;
            soSm.FindProperty("trashLog").objectReferenceValue = trashLog;
            soSm.FindProperty("beachRating").objectReferenceValue = beachRating;
            soSm.FindProperty("reefTracker").objectReferenceValue = tracker;
            soSm.FindProperty("audioManager").objectReferenceValue = audioMgr;
            soSm.FindProperty("menus").objectReferenceValue = menus;
            soSm.FindProperty("hud").objectReferenceValue = hud;
            soSm.FindProperty("dialogue").objectReferenceValue = dialogue;
            soSm.FindProperty("overlays").objectReferenceValue = overlaysUi;
            soSm.FindProperty("chapterOne").objectReferenceValue = chapterOne;
            soSm.FindProperty("lagoonZone").objectReferenceValue = lagoonZone;
            soSm.FindProperty("gardenZone").objectReferenceValue = gardenZone;
            soSm.FindProperty("dropOffZone").objectReferenceValue = dropOffZone;
            soSm.FindProperty("lagoonHealedSequence").objectReferenceValue = lagoonZone ? lagoonZone.GetComponentInChildren<ZoneHealedSequence>(true) : null;
            soSm.FindProperty("gardenHealedSequence").objectReferenceValue = gardenZone ? gardenZone.GetComponentInChildren<ZoneHealedSequence>(true) : null;
            soSm.FindProperty("dropOffHealedSequence").objectReferenceValue = dropOffZone ? dropOffZone.GetComponentInChildren<ZoneHealedSequence>(true) : null;
            soSm.FindProperty("stormDrain").objectReferenceValue = stormDrain;
            soSm.FindProperty("drainSetbackTrashRoot").objectReferenceValue = FindSceneObjectIncludingInactive("DrainSetbackTrash");
            soSm.FindProperty("trappedIvan").objectReferenceValue = trappedIvanComp;
            soSm.FindProperty("trappedTurtle").objectReferenceValue = trappedTurtle;
            soSm.FindProperty("pelangiProps").objectReferenceValue = pelangiProps;
            soSm.FindProperty("touristCrowd").objectReferenceValue = touristCrowd;
            soSm.FindProperty("endingFlyover").objectReferenceValue = flyComp;
            soSm.FindProperty("towerSpawnPoint").objectReferenceValue = rescueShore ? rescueShore.transform : null;
            soSm.FindProperty("ivanTransform").objectReferenceValue = ivanBeach ? ivanBeach.transform : null;
            soSm.FindProperty("buSariTransform").objectReferenceValue = buSari ? buSari.transform : null;
            soSm.FindProperty("pakDartoTransform").objectReferenceValue = pakDarto ? pakDarto.transform : null;
            soSm.FindProperty("pakHadiTransform").objectReferenceValue = pakHadi ? pakHadi.transform : null;
            soSm.FindProperty("ivanPortrait").objectReferenceValue = Portrait("T_Ivan_Portrait");
            soSm.FindProperty("buSariPortrait").objectReferenceValue = Portrait("T_BuSari_Portrait");
            soSm.FindProperty("pakDartoPortrait").objectReferenceValue = Portrait("T_PakDarto_Portrait");
            soSm.FindProperty("pakHadiPortrait").objectReferenceValue = Portrait("T_PakHadi_Portrait");
            soSm.ApplyModifiedPropertiesWithoutUndo();

            void WireNpc(GameObject go, string speaker, Texture2D portrait)
            {
                if (!go) return;
                var npc = go.GetComponent<TownsfolkNpc>();
                if (!npc) npc = go.AddComponent<TownsfolkNpc>();
                npc.Configure(speaker, portrait, storyMgr, beachRating, dialogue, swim);
                EditorUtility.SetDirty(go);
            }
            WireNpc(buSari, "Bu Sari", Portrait("T_BuSari_Portrait"));
            WireNpc(pakDarto, "Pak Darto", Portrait("T_PakDarto_Portrait"));
            WireNpc(pakHadi, "Pak Hadi", Portrait("T_PakHadi_Portrait"));
            WireNpc(ivanBeach, "Ivan", Portrait("T_Ivan_Portrait"));

            if (shop && swim)
            {
                var soShop = new SerializedObject(shop);
                soShop.FindProperty("tools").objectReferenceValue = swim.GetComponent<DiverTools>();
                soShop.FindProperty("armor").objectReferenceValue = swim.GetComponent<Armor>();
                soShop.FindProperty("goggles").objectReferenceValue = swim.GetComponent<DangerGoggles>();
                soShop.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(shop);
            }

            var clinicComp = UnityEngine.Object.FindAnyObjectByType<Clinic>(FindObjectsInactive.Include);
            var spillToast = UnityEngine.Object.FindAnyObjectByType<SpillToast>(FindObjectsInactive.Include);
            if (clinicComp)
            {
                var soClinic = new SerializedObject(clinicComp);
                soClinic.FindProperty("health").objectReferenceValue = swim ? swim.GetComponent<PlayerHealth>() : null;
                soClinic.FindProperty("wallet").objectReferenceValue = wallet;
                soClinic.FindProperty("toast").objectReferenceValue = spillToast;
                soClinic.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(clinicComp);
            }
            if (collector && clinicComp)
            {
                var soCol = new SerializedObject(collector);
                soCol.FindProperty("clinic").objectReferenceValue = clinicComp;
                soCol.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(collector);
            }

            var session = storyGo.GetComponent<GameSessionController>();
            if (session)
            {
                var soSes = new SerializedObject(session);
                soSes.FindProperty("lagoonZone").objectReferenceValue = lagoonZone;
                soSes.FindProperty("gardenZone").objectReferenceValue = gardenZone;
                soSes.FindProperty("dropOffZone").objectReferenceValue = dropOffZone;
                soSes.FindProperty("beachRating").objectReferenceValue = beachRating;
                soSes.FindProperty("storyManager").objectReferenceValue = storyMgr;
                soSes.FindProperty("trappedTurtle").objectReferenceValue = trappedTurtle;
                soSes.FindProperty("trappedIvan").objectReferenceValue = trappedIvanComp;
                soSes.ApplyModifiedPropertiesWithoutUndo();
            }

            var lifeguard = UnityEngine.Object.FindAnyObjectByType<LifeguardRescue>(FindObjectsInactive.Include);
            if (lifeguard)
            {
                var soLg = new SerializedObject(lifeguard);
                soLg.FindProperty("swim").objectReferenceValue = swim;
                soLg.FindProperty("wallet").objectReferenceValue = wallet;
                soLg.FindProperty("spill").objectReferenceValue = spill;
                soLg.FindProperty("dialogue").objectReferenceValue = dialogue;
                soLg.FindProperty("shore").objectReferenceValue = rescueShore ? rescueShore.transform : null;
                soLg.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(lifeguard);
            }

            var tutorial = UnityEngine.Object.FindAnyObjectByType<TutorialGuide>(FindObjectsInactive.Include);
            if (tutorial)
            {
                var soTut = new SerializedObject(tutorial);
                soTut.FindProperty("storyManager").objectReferenceValue = storyMgr;
                soTut.FindProperty("lagoonZone").objectReferenceValue = lagoonZone;
                soTut.FindProperty("gardenZone").objectReferenceValue = gardenZone;
                soTut.FindProperty("dropOffZone").objectReferenceValue = dropOffZone;
                soTut.FindProperty("collector").objectReferenceValue = collector;
                soTut.FindProperty("diverTools").objectReferenceValue = swim ? swim.GetComponent<DiverTools>() : null;
                soTut.FindProperty("trappedIvan").objectReferenceValue = trappedIvanComp;
                soTut.FindProperty("trappedTurtle").objectReferenceValue = trappedTurtle;
                soTut.FindProperty("stormDrainTarget").objectReferenceValue = stormDrain ? stormDrain.transform : null;
                soTut.FindProperty("pakHadiTarget").objectReferenceValue = pakHadi ? pakHadi.transform : null;
                soTut.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(tutorial);
            }

            EditorUtility.SetDirty(storyGo);
        }
    }
}
