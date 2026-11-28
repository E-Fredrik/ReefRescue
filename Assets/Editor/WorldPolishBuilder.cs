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
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.Editor
{
    public static class WorldPolishBuilder
    {
        const string MainScenePath = "Assets/Scenes/Main.unity";
        const string Zone1ReefPrefabPath = "Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab";
        const string Zone2GardenPrefabPath = "Assets/_Game/Reef/Prefabs/P_Zone2_Garden.prefab";
        const string KelpPrefabPath = "Assets/_Game/Reef/Prefabs/P_Kelp.prefab";
        const string KelpFbxPath = "Assets/_Game/Reef/Models/SK_Kelp.fbx";
        const string PufferPrefabPath = "Assets/_Game/Creatures/Prefabs/P_Pufferfish.prefab";
        const string RescueTowPrefabPath = "Assets/_Game/Player/Prefabs/P_RescueTow.prefab";
        const string IvanFbxPath = "Assets/_Game/Player/Models/SK_Ivan.fbx";
        const string IvanCtrlPath = "Assets/_Game/Player/Animations/AC_Ivan.controller";

        [MenuItem("Reef Rescue/Run All Playtest Polish Builders")]
        public static void RunAllBuilders()
        {
            BoatAndWorldBuilder.BuildAll();
            LagoonSlopeBuilder.BuildAndApply();
            PlayerRigPolishBuilder.ApplyAll();
            ApplyAll();
        }

        [MenuItem("Reef Rescue/Polish World, Kelp, Corals, Trash & Wiring")]
        public static void ApplyAll()
        {
            var baseKelpHeight = MeasureModelHeight(KelpFbxPath, 1.0f);
            Debug.Log($"[WorldPolishBuilder] SK_Kelp native height={baseKelpHeight:F3}m");

            RebuildKelpForestInPrefab(Zone1ReefPrefabPath, baseKelpHeight, isZone1: true);
            RebuildKelpForestInPrefab(Zone2GardenPrefabPath, baseKelpHeight, isZone1: false);
            EnsurePufferfishSwimComponent();
            NormalizeAllNpcPrefabs();
            NormalizeIvanInRescueTow();

            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            try
            {
                SpreadSceneCoralsNaturally();
                SeatAllSceneTrashNaturally();
                NormalizeIvanInMainScene();
                PopulateLagoonFishAndPufferfish();
                WireCoreStoryAudioAndMenus();

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Failed saving {MainScenePath}");

                Debug.Log("[WorldPolishBuilder] Completed world polish: kelp forests, spread corals, laying trash, NPC scaling, creatures, hero menu camera, save system, tutorial & audio.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WorldPolishBuilder] Failed: {ex}");
                throw;
            }
        }

        static float MeasureModelHeight(string assetPath, float fallback)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (!asset) return fallback;
            var inst = UnityEngine.Object.Instantiate(asset);
            try
            {
                var bounds = CombinedBounds(inst);
                return bounds.size.y > 0.05f ? bounds.size.y : fallback;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inst);
            }
        }

        static Bounds CombinedBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            var b = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        static void RebuildKelpForestInPrefab(string prefabPath, float baseKelpHeight, bool isZone1)
        {
            var kelpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KelpPrefabPath);
            if (!kelpPrefab) throw new InvalidOperationException($"Missing {KelpPrefabPath}");

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                // Remove ALL old isolated shrub-like P_Kelp instances recursively
                var toRemove = new List<GameObject>();
                foreach (var tf in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tf == root.transform) continue;
                    if (tf.name.StartsWith("P_Kelp", StringComparison.OrdinalIgnoreCase) &&
                        !(tf.parent && tf.parent.name.StartsWith("P_Kelp", StringComparison.OrdinalIgnoreCase)))
                        toRemove.Add(tf.gameObject);
                }
                foreach (var go in toRemove) UnityEngine.Object.DestroyImmediate(go);

                var forestRoot = root.transform.Find("KelpForests");
                if (forestRoot) UnityEngine.Object.DestroyImmediate(forestRoot.gameObject);
                forestRoot = new GameObject("KelpForests").transform;
                forestRoot.SetParent(root.transform, false);

                // Gather planting spots so kelp groves never block a planting marker
                var avoidSpots = new List<Vector3>();
                foreach (var ps in root.GetComponentsInChildren<PlantingSpot>(true))
                    avoidSpots.Add(ps.transform.localPosition);

                var clusters = isZone1
                    ? new[]
                    {
                        new Vector3(-13f, -7.85f, 36f),
                        new Vector3(14f, -7.85f, 38f),
                        new Vector3(-16f, -7.85f, 47f),
                        new Vector3(12f, -7.85f, 49f),
                        new Vector3(-11f, -7.85f, 57f),
                        new Vector3(14f, -7.85f, 56f),
                        new Vector3(-4f, -7.85f, 64f),
                        new Vector3(5f, -7.85f, 63f),
                        new Vector3(0.5f, -7.85f, 42f),
                    }
                    : new[]
                    {
                        new Vector3(-14f, -7.85f, 38f),
                        new Vector3(14f, -7.85f, 40f),
                        new Vector3(-12f, -7.85f, 48f),
                        new Vector3(13f, -7.85f, 51f),
                        new Vector3(0f, -7.85f, 57f),
                        new Vector3(-15f, -7.85f, 61f),
                        new Vector3(14f, -7.85f, 63f),
                    };

                var rng = new System.Random(isZone1 ? 771 : 882);
                var count = 0;
                for (var c = 0; c < clusters.Length; c++)
                {
                    var center = clusters[c];
                    var stalks = isZone1 ? 6 : 5;
                    for (var s = 0; s < stalks; s++)
                    {
                        var angle = s * Mathf.PI * 2f / stalks + (float)rng.NextDouble() * 0.45f;
                        var radius = s == 0 ? 0.15f : 0.65f + (float)rng.NextDouble() * 1.15f;
                        var pos = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

                        var nearSpot = false;
                        foreach (var sp in avoidSpots)
                        {
                            if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(sp.x, sp.z)) < 2.2f)
                            {
                                nearSpot = true;
                                break;
                            }
                        }
                        if (nearSpot) continue;

                        var kelp = (GameObject)PrefabUtility.InstantiatePrefab(kelpPrefab, forestRoot);
                        kelp.name = $"P_Kelp_{c:00}_{s}";
                        kelp.transform.localPosition = pos;
                        kelp.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

                        // Inner core stalks reach up ~5.8..7.3m near the water surface; outer stalks stair-step naturally
                        var targetWorldH = s < 2
                            ? (5.8f + (float)rng.NextDouble() * 1.5f)
                            : s < 4
                                ? (3.8f + (float)rng.NextDouble() * 1.4f)
                                : (2.3f + (float)rng.NextDouble() * 1.1f);
                        var sy = targetWorldH / Mathf.Max(0.4f, baseKelpHeight);
                        var sxz = 1.25f + (float)rng.NextDouble() * 0.45f;
                        kelp.transform.localScale = new Vector3(sxz, sy, sxz);
                        count++;
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"[WorldPolishBuilder] Built {count} clustered tall kelp stalks in {prefabPath}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void EnsurePufferfishSwimComponent()
        {
            var root = PrefabUtility.LoadPrefabContents(PufferPrefabPath);
            try
            {
                if (!root.GetComponent<PufferfishSwim>())
                    root.AddComponent<PufferfishSwim>();
                PrefabUtility.SaveAsPrefabAsset(root, PufferPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void SpreadSceneCoralsNaturally()
        {
            var coralsRoot = GameObject.Find("Corals");
            if (!coralsRoot) return;

            var seabed = GameObject.Find("P_Seabed_Lagoon");
            var seabedCols = seabed ? seabed.GetComponentsInChildren<Collider>(true) : Array.Empty<Collider>();
            Physics.SyncTransforms();

            // Natural scattered reef coordinates far from the old 4x3 (x in -3.3..3.3, z in 28.2..31.5) showcase grid
            var spots = new[]
            {
                new Vector2(-11.5f, 34.5f),
                new Vector2(-9.2f, 36.8f),
                new Vector2(10.8f, 33.4f),
                new Vector2(12.6f, 35.9f),
                new Vector2(-14.5f, 44.2f),
                new Vector2(15.2f, 43.1f),
                new Vector2(-7.8f, 48.5f),
                new Vector2(7.6f, 46.8f),
                new Vector2(-13.4f, 55.2f),
                new Vector2(11.9f, 54.4f),
                new Vector2(-5.4f, 61.5f),
                new Vector2(8.3f, 60.2f),
            };

            var rng = new System.Random(4242);
            var childIdx = 0;
            foreach (Transform coral in coralsRoot.transform)
            {
                var pt = spots[childIdx % spots.Length];
                if (childIdx >= spots.Length)
                    pt += new Vector2((float)(rng.NextDouble() - 0.5) * 4f, (float)(rng.NextDouble() - 0.5) * 4f);

                var hitY = -7.85f;
                var hitNormal = Vector3.up;
                var ray = new Ray(new Vector3(pt.x, 4f, pt.y), Vector3.down);
                foreach (var c in seabedCols)
                {
                    if (c && c.enabled && c.Raycast(ray, out var hit, 25f))
                    {
                        hitY = hit.point.y;
                        hitNormal = hit.normal;
                        break;
                    }
                }

                coral.position = new Vector3(pt.x, hitY - 0.03f, pt.y);
                var yaw = (float)rng.NextDouble() * 360f;
                coral.rotation = Quaternion.FromToRotation(Vector3.up, hitNormal) * Quaternion.Euler(0f, yaw, 0f);
                var scale = 0.9f + (float)rng.NextDouble() * 0.45f;
                coral.localScale = new Vector3(scale, scale, scale);
                EditorUtility.SetDirty(coral);
                childIdx++;
            }
            Debug.Log($"[WorldPolishBuilder] Spread {childIdx} corals naturally across lagoon reef floor.");
        }

        static void SeatAllSceneTrashNaturally()
        {
            Physics.SyncTransforms();
            var items = UnityEngine.Object.FindObjectsByType<TrashItem>(FindObjectsInactive.Include);
            var hits = new RaycastHit[24];
            var seed = 101;
            foreach (var item in items)
            {
                seed++;
                var p = item.transform.position;
                var count = Physics.RaycastNonAlloc(new Vector3(p.x, p.y + 8f, p.z), Vector3.down, hits, 35f, ~0, QueryTriggerInteraction.Ignore);
                var bestDist = float.MaxValue;
                var hitPoint = p;
                var hitNormal = Vector3.up;
                var foundGround = false;

                for (var i = 0; i < count; i++)
                {
                    var h = hits[i];
                    if (h.collider.transform.IsChildOf(item.transform) || h.collider.GetComponentInParent<TrashItem>()) continue;
                    var colName = h.collider.name.ToLowerInvariant();
                    // Ignore water or dock overhead if trash is intended for seafloor; hit sand/seabed/slope/rock
                    if (colName.Contains("water") || colName.Contains("boundary")) continue;
                    if (h.distance < bestDist)
                    {
                        bestDist = h.distance;
                        hitPoint = h.point;
                        hitNormal = h.normal;
                        foundGround = true;
                    }
                }

                if (!foundGround) hitPoint.y = p.y;
                TrashNaturalPose.PlaceOnSurface(item.transform, hitPoint, hitNormal, seed, 0.015f);
                EditorUtility.SetDirty(item.transform);
            }
            Debug.Log($"[WorldPolishBuilder] Laid {items.Length} TrashItems naturally onto sand & seabed.");
        }

        static void NormalizeAllNpcPrefabs()
        {
            var townsfolk = new[]
            {
                ("Assets/_Game/Townsfolk/Prefabs/P_BuSari.prefab", 1.64f),
                ("Assets/_Game/Townsfolk/Prefabs/P_PakDarto.prefab", 1.72f),
                ("Assets/_Game/Townsfolk/Prefabs/P_PakHadi.prefab", 1.75f),
            };
            foreach (var (path, targetH) in townsfolk)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    NormalizeNpcScale(root.transform, targetH);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        static void NormalizeNpcScale(Transform tf, float targetHeight)
        {
            tf.localScale = Vector3.one;
            var b = CombinedBounds(tf.gameObject);
            if (b.size.y < 0.1f) return;
            var scaleY = targetHeight / b.size.y;
            // Preserve healthy human width ratio if mesh is unusually lanky
            var widthRatio = Mathf.Max(b.size.x, b.size.z) / b.size.y;
            var scaleXZ = widthRatio < 0.28f ? scaleY * (0.31f / Mathf.Max(0.12f, widthRatio)) : scaleY;
            tf.localScale = new Vector3(scaleXZ, scaleY, scaleXZ);
            EditorUtility.SetDirty(tf);
            Debug.Log($"[WorldPolishBuilder] Normalized {tf.name}: rawSize={b.size} -> scale=({scaleXZ:F3}, {scaleY:F3}, {scaleXZ:F3})");
        }

        static AnimatorController EnsureIvanAnimatorController()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(IvanCtrlPath);
            if (existing) return existing;

            var clips = new List<AnimationClip>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(IvanFbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                    clips.Add(clip);
            }
            if (clips.Count == 0) return null;

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(IvanCtrlPath);
            ctrl.AddParameter(Townsperson.TalkingParameter, AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;

            AnimationClip idleClip = clips[0];
            AnimationClip talkClip = clips[0];
            foreach (var c in clips)
            {
                var n = c.name.ToLowerInvariant();
                if (n.Contains("idle")) idleClip = c;
                if (n.Contains("talk")) talkClip = c;
            }

            var idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            if (talkClip != idleClip)
            {
                var talkState = sm.AddState("Talk");
                talkState.motion = talkClip;
                var toTalk = idleState.AddTransition(talkState);
                toTalk.AddCondition(AnimatorConditionMode.If, 0f, Townsperson.TalkingParameter);
                toTalk.hasExitTime = false;
                toTalk.duration = 0.2f;

                var toIdle = talkState.AddTransition(idleState);
                toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, Townsperson.TalkingParameter);
                toIdle.hasExitTime = false;
                toIdle.duration = 0.2f;
            }
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        static void NormalizeIvanInRescueTow()
        {
            var ctrl = EnsureIvanAnimatorController();
            var root = PrefabUtility.LoadPrefabContents(RescueTowPrefabPath);
            try
            {
                var ivan = root.transform.Find("Rig/Ivan");
                if (ivan)
                {
                    NormalizeNpcScale(ivan, 1.74f);
                    var anim = ivan.GetComponent<Animator>();
                    if (anim && ctrl) anim.runtimeAnimatorController = ctrl;
                }
                PrefabUtility.SaveAsPrefabAsset(root, RescueTowPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void NormalizeIvanInMainScene()
        {
            var ctrl = EnsureIvanAnimatorController();
            var ivan = GameObject.Find("Ivan");
            if (!ivan) return;

            NormalizeNpcScale(ivan.transform, 1.74f);
            var tp = ivan.GetComponent<Townsperson>();
            if (!tp) tp = ivan.AddComponent<Townsperson>();
            tp.Init("Ivan");

            var anim = ivan.GetComponent<Animator>();
            if (!anim) anim = ivan.AddComponent<Animator>();
            if (ctrl) anim.runtimeAnimatorController = ctrl;

            // Ground Ivan flush onto BeachSand
            Physics.SyncTransforms();
            var p = ivan.transform.position;
            if (Physics.Raycast(new Vector3(p.x, p.y + 4f, p.z), Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore))
                ivan.transform.position = new Vector3(p.x, hit.point.y, p.z);

            EditorUtility.SetDirty(ivan);
        }

        static void PopulateLagoonFishAndPufferfish()
        {
            var z1Go = GameObject.Find("Zone1_Creatures");
            var cz = z1Go ? z1Go.GetComponent<CreatureZone>() : null;
            if (!cz) return;

            // Ensure Zone1_Creatures has active swimming fish schools & multiple patrolling pufferfish
            var existingSchools = cz.GetComponentsInChildren<FishSchool>(true);
            if (existingSchools.Length == 0)
            {
                string[] schoolPrefabs =
                {
                    "Assets/_Game/Creatures/Prefabs/P_FishSchool_Clownfish.prefab",
                    "Assets/_Game/Creatures/Prefabs/P_FishSchool_BlueTang.prefab",
                    "Assets/_Game/Creatures/Prefabs/P_FishSchool_Butterflyfish.prefab",
                };
                foreach (var path in schoolPrefabs)
                {
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!pf) continue;
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, cz.transform);
                    inst.transform.localPosition = Vector3.zero;
                    EditorUtility.SetDirty(inst);
                }
            }

            var creaturesRoot = GameObject.Find("Creatures");
            var pufferPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PufferPrefabPath);
            if (creaturesRoot && pufferPrefab)
            {
                var currentPuffers = UnityEngine.Object.FindObjectsByType<PufferfishSpikes>(FindObjectsInactive.Include);
                if (currentPuffers.Length < 3)
                {
                    Vector3[] extraSpots =
                    {
                        new Vector3(9.5f, -5.2f, 44f),
                        new Vector3(-1.5f, -5.8f, 62f),
                    };
                    foreach (var pos in extraSpots)
                    {
                        var puff = (GameObject)PrefabUtility.InstantiatePrefab(pufferPrefab, creaturesRoot.transform);
                        puff.transform.position = pos;
                        EditorUtility.SetDirty(puff);
                    }
                }
            }
        }

        static void WireCoreStoryAudioAndMenus()
        {
            var swim = UnityEngine.Object.FindAnyObjectByType<SwimController>(FindObjectsInactive.Include);
            var menus = UnityEngine.Object.FindAnyObjectByType<GameMenus>(FindObjectsInactive.Include);
            var hud = UnityEngine.Object.FindAnyObjectByType<GameHud>(FindObjectsInactive.Include);
            var dialogue = UnityEngine.Object.FindAnyObjectByType<DialogueBox>(FindObjectsInactive.Include);
            var shopPanel = UnityEngine.Object.FindAnyObjectByType<ShopPanel>(FindObjectsInactive.Include);
            var stationPanel = UnityEngine.Object.FindAnyObjectByType<StationPanel>(FindObjectsInactive.Include);
            var trashLogPanel = UnityEngine.Object.FindAnyObjectByType<TrashLogPanel>(FindObjectsInactive.Include);
            var spillToast = UnityEngine.Object.FindAnyObjectByType<SpillToast>(FindObjectsInactive.Include);
            var story = UnityEngine.Object.FindAnyObjectByType<ChapterOneStory>(FindObjectsInactive.Include);
            var wallet = UnityEngine.Object.FindAnyObjectByType<Wallet>(FindObjectsInactive.Include);
            var shop = UnityEngine.Object.FindAnyObjectByType<Shop>(FindObjectsInactive.Include);
            var trashLog = UnityEngine.Object.FindAnyObjectByType<TrashLog>(FindObjectsInactive.Include);
            var collector = UnityEngine.Object.FindAnyObjectByType<TrashCollector>(FindObjectsInactive.Include);
            var rescueCard = UnityEngine.Object.FindAnyObjectByType<RescueCard>(FindObjectsInactive.Include);
            var ivan = GameObject.Find("Ivan");
            var bins = GameObject.Find("P_RecyclingStation");
            var shopHut = GameObject.Find("P_ShopHut");

            ZoneHealth lagoonZone = null;
            foreach (var zh in UnityEngine.Object.FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include))
            {
                if (zh.Zone == ZoneId.Lagoon)
                {
                    lagoonZone = zh;
                    break;
                }
            }

            // 1. Hero Menu Camera
            var heroGo = GameObject.Find("HeroMenuCamera");
            if (!heroGo) heroGo = new GameObject("HeroMenuCamera");
            var heroCamComp = heroGo.GetComponent<Camera>();
            if (!heroCamComp) heroCamComp = heroGo.AddComponent<Camera>();
            heroCamComp.fieldOfView = 58f;
            heroCamComp.nearClipPlane = 0.2f;
            heroCamComp.farClipPlane = 900f;
            heroCamComp.depth = 5f;
            var urpCam = heroGo.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (!urpCam) urpCam = heroGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.requiresDepthOption = UnityEngine.Rendering.Universal.CameraOverrideOption.On;
            var heroScript = heroGo.GetComponent<MainMenuHeroCamera>();
            if (!heroScript) heroScript = heroGo.AddComponent<MainMenuHeroCamera>();
            var soHero = new SerializedObject(heroScript);
            soHero.FindProperty("menus").objectReferenceValue = menus;
            soHero.FindProperty("playerSwim").objectReferenceValue = swim;
            soHero.FindProperty("diverArms").objectReferenceValue = swim ? swim.GetComponent<DiverArms>() : null;
            soHero.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(heroGo);

            // 2. Wire GameMenus hiddenWhileMenuOpen to include ALL overlay panels (Shop, Station, TrashLog, SpillToast, Hud, Dialogue, Rescue, StoryOverlays)
            if (menus)
            {
                var storyOverlays = UnityEngine.Object.FindAnyObjectByType<StoryOverlaysUi>(FindObjectsInactive.Include);
                var docs = new List<UIDocument>();
                void AddDoc(Component c)
                {
                    if (!c) return;
                    var d = c.GetComponent<UIDocument>();
                    if (d && !docs.Contains(d)) docs.Add(d);
                }
                AddDoc(hud);
                AddDoc(dialogue);
                AddDoc(rescueCard);
                AddDoc(shopPanel);
                AddDoc(stationPanel);
                AddDoc(trashLogPanel);
                AddDoc(spillToast);
                AddDoc(storyOverlays);
                if (!storyOverlays)
                {
                    var overlayGo = GameObject.Find("P_StoryOverlaysUI");
                    if (overlayGo) AddDoc(overlayGo.GetComponent<UIDocument>());
                }

                var soMenus = new SerializedObject(menus);
                var arr = soMenus.FindProperty("hiddenWhileMenuOpen");
                for (var i = 0; i < arr.arraySize; i++)
                {
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue is UIDocument existingDoc && existingDoc && !docs.Contains(existingDoc))
                        docs.Add(existingDoc);
                }
                arr.arraySize = docs.Count;
                for (var i = 0; i < docs.Count; i++)
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = docs[i];
                soMenus.FindProperty("trashLog").objectReferenceValue = trashLog;
                soMenus.FindProperty("trashLogPanel").objectReferenceValue = trashLogPanel;
                soMenus.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(menus);
            }

            if (hud)
            {
                var soHud = new SerializedObject(hud);
                soHud.FindProperty("trashLog").objectReferenceValue = trashLog;
                soHud.FindProperty("trashLogPanel").objectReferenceValue = trashLogPanel;
                soHud.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(hud);
            }

            if (hud)
            {
                var hudDoc = hud.GetComponent<UIDocument>();
                if (hudDoc)
                {
                    void WireHiddenWhileOpen(Component panel)
                    {
                        if (!panel) return;
                        var soPanel = new SerializedObject(panel);
                        var hiddenProp = soPanel.FindProperty("hiddenWhileOpen");
                        if (hiddenProp == null) return;
                        hiddenProp.arraySize = 1;
                        hiddenProp.GetArrayElementAtIndex(0).objectReferenceValue = hudDoc;
                        soPanel.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(panel);
                    }
                    WireHiddenWhileOpen(trashLogPanel);
                    WireHiddenWhileOpen(shopPanel);
                    WireHiddenWhileOpen(stationPanel);
                }
            }

            // 3. Wire ChapterOneStory.ivan
            if (story && ivan)
            {
                var soStory = new SerializedObject(story);
                var prop = soStory.FindProperty("ivan");
                if (prop != null) prop.objectReferenceValue = ivan.transform;
                soStory.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(story);
            }

            // 4. TutorialGuide on Story GO
            var storyGo = story ? story.gameObject : GameObject.Find("Story");
            if (storyGo)
            {
                var tut = storyGo.GetComponent<TutorialGuide>();
                if (!tut) tut = storyGo.AddComponent<TutorialGuide>();
                var soTut = new SerializedObject(tut);
                soTut.FindProperty("swim").objectReferenceValue = swim;
                soTut.FindProperty("hud").objectReferenceValue = hud;
                soTut.FindProperty("menus").objectReferenceValue = menus;
                soTut.FindProperty("dialogue").objectReferenceValue = dialogue;
                soTut.FindProperty("shopPanel").objectReferenceValue = shopPanel;
                soTut.FindProperty("binsTarget").objectReferenceValue = bins ? bins.transform : null;
                soTut.FindProperty("shopTarget").objectReferenceValue = shopHut ? shopHut.transform : null;
                soTut.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(storyGo);

                // 5. GameSessionController
                var session = storyGo.GetComponent<GameSessionController>();
                if (!session) session = storyGo.AddComponent<GameSessionController>();
                var soSes = new SerializedObject(session);
                soSes.FindProperty("swim").objectReferenceValue = swim;
                soSes.FindProperty("wallet").objectReferenceValue = wallet;
                soSes.FindProperty("shop").objectReferenceValue = shop;
                soSes.FindProperty("trashLog").objectReferenceValue = trashLog;
                soSes.FindProperty("collector").objectReferenceValue = collector;
                soSes.FindProperty("story").objectReferenceValue = story;
                soSes.FindProperty("tutorial").objectReferenceValue = tut;
                soSes.FindProperty("lagoonZone").objectReferenceValue = lagoonZone;
                soSes.FindProperty("menus").objectReferenceValue = menus;
                soSes.FindProperty("heroCamera").objectReferenceValue = heroScript;
                soSes.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(storyGo);
            }

            // 6. GameAudioManager on AudioManager GO
            var audioGo = GameObject.Find("AudioManager");
            if (!audioGo) audioGo = new GameObject("AudioManager");
            var audioMgr = audioGo.GetComponent<GameAudioManager>();
            if (!audioMgr) audioMgr = audioGo.AddComponent<GameAudioManager>();
            var soAudio = new SerializedObject(audioMgr);
            soAudio.FindProperty("swim").objectReferenceValue = swim;
            soAudio.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(audioGo);
        }
    }
}
