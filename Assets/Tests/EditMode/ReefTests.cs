using NUnit.Framework;
using ReefRescue.Core;
using ReefRescue.Reef;
using UnityEditor;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class ReefTests
    {
        static UnderwaterSettings Underwater =>
            AssetDatabase.LoadAssetAtPath<UnderwaterSettings>("Assets/_Game/Reef/Data/SO_Underwater.asset");

        [Test]
        public void FogGetsDenserWithDepth()
        {
            Assert.Less(Underwater.FogDensity(2f), Underwater.FogDensity(8f));
            Assert.Less(Underwater.FogDensity(8f), Underwater.FogDensity(25f));
        }

        [Test]
        public void LightGetsDimmerWithDepth()
        {
            Assert.Greater(Underwater.SunBrightness(1f), Underwater.SunBrightness(20f));
            Assert.Greater(Underwater.AmbientColor(1f).grayscale, Underwater.AmbientColor(20f).grayscale);
        }

        [Test]
        public void FogStaysTheSameBelowTheDeepestPoint()
        {
            Assert.AreEqual(Underwater.FogDensity(30f), Underwater.FogDensity(500f));
            Assert.AreEqual(Underwater.FogColor(30f), Underwater.FogColor(500f));
        }

        [TestCase(-1f, 0f)]
        [TestCase(0.4f, 0.4f)]
        [TestCase(3f, 1f)]
        public void HealedAmountIsClamped(float amount, float expected)
        {
            var zone = new GameObject("Zone", typeof(ZoneAtmosphere));
            var atmosphere = zone.GetComponent<ZoneAtmosphere>();
            atmosphere.SetHealed(amount);
            Assert.AreEqual(expected, atmosphere.HealedAmount);
            Object.DestroyImmediate(zone);
        }

        [TestCase("Brain")]
        [TestCase("Branching")]
        [TestCase("Fan")]
        [TestCase("Table")]
        public void CoralPrefabBlendsItsOwnTexturesByHealth(string coral)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Reef/Prefabs/P_Coral_{coral}.prefab");
            var instance = Object.Instantiate(prefab);
            var health = instance.GetComponent<CoralHealth>();
            var renderer = instance.GetComponentInChildren<Renderer>();
            var material = renderer.sharedMaterial;
            Assert.AreEqual($"T_{coral}Coral_Bleached_BaseColor", material.GetTexture("_BleachedMap").name);
            Assert.AreEqual($"T_{coral}Coral_BaseColor", material.GetTexture("_HealthyMap").name);

            health.SetHealth(0.5f);
            Assert.AreEqual(0.5f, AppliedHealth(renderer));
            health.SetHealth(7f);
            Assert.AreEqual(1f, AppliedHealth(renderer));
            health.SetHealth(-1f);
            Assert.AreEqual(0f, AppliedHealth(renderer));
            Object.DestroyImmediate(instance);
        }

        [TearDown]
        public void TearDown() => GameEvents.ClearListeners();

        static ZoneHealthMeter Meter() => new ZoneHealthMeter(0.03f, 0.08f, 5);

        [Test]
        public void TrashAloneCannotHealTheZone()
        {
            var meter = Meter();
            for (var i = 0; i < 100; i++) meter.RemoveTrash();
            Assert.AreEqual(0.6f, meter.Value, 0.0001f);
            Assert.IsFalse(meter.IsHealed);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TrashAndPlantingHealTheZoneInAnyOrder(bool trashFirst)
        {
            var meter = Meter();
            if (!trashFirst) for (var i = 0; i < 5; i++) meter.PlantCoral();
            for (var i = 0; i < 20; i++) meter.RemoveTrash();
            if (trashFirst) for (var i = 0; i < 5; i++) meter.PlantCoral();
            Assert.AreEqual(1f, meter.Value);
            Assert.IsTrue(meter.IsHealed);
            meter.RemoveTrash();
            Assert.AreEqual(1f, meter.Value);
        }

        [Test]
        public void ZoneHealthReportsChangesAndHealsOnce()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab"));
            var zone = instance.GetComponent<ZoneHealth>();
            zone.Init(AssetDatabase.LoadAssetAtPath<ZoneSettings>("Assets/_Game/Reef/Data/SO_ZoneSettings.asset"));
            var reported = -1f;
            var healed = 0;
            GameEvents.ZoneHealthChanged += (id, health) => reported = health;
            GameEvents.ZoneHealed += id => healed++;

            zone.OnTrashRemoved(ZoneId.DropOff);
            Assert.AreEqual(-1f, reported);
            for (var i = 0; i < 100; i++) zone.OnTrashRemoved(ZoneId.Lagoon);
            Assert.AreEqual(zone.Value, reported);
            Assert.AreEqual(0, healed);
            foreach (var coral in instance.GetComponentsInChildren<CoralHealth>()) Assert.AreEqual(zone.Value * zone.Settings.ColourBeforeHealed, coral.Health, 0.0001f);

            foreach (var spot in zone.Spots)
            {
                zone.Plant(spot);
                zone.Plant(spot);
                Assert.IsTrue(spot.IsPlanted);
            }
            Assert.AreEqual(1f, reported);
            Assert.AreEqual(1, healed);
            zone.OnTrashRemoved(ZoneId.Lagoon);
            Assert.AreEqual(1, healed);
            Object.DestroyImmediate(instance);
        }

        [Test]
        public void HealedSequenceSpreadsTheWaveOverTheZoneCorals()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab"));
            var sequence = instance.GetComponentInChildren<ZoneHealedSequence>(true);
            sequence.Init();
            var settings = new SerializedObject(sequence);
            settings.FindProperty("wave").floatValue = 0.5f;
            settings.ApplyModifiedPropertiesWithoutUndo();

            sequence.Apply();

            Assert.Greater(sequence.WaveRadius, 0f);
            var block = new MaterialPropertyBlock();
            foreach (var coral in instance.GetComponentsInChildren<CoralHealth>())
            {
                coral.GetComponentInChildren<Renderer>().GetPropertyBlock(block);
                Assert.AreEqual(sequence.WaveRadius, block.GetFloat("_WaveRadius"), 0.0001f);
            }
            Object.DestroyImmediate(instance);
        }

        [Test]
        public void ZoneHealthCanDropAndHealAgain()
        {
            var meter = Meter();
            for (var i = 0; i < 5; i++) meter.PlantCoral();
            for (var i = 0; i < 20; i++) meter.RemoveTrash();
            Assert.IsTrue(meter.IsHealed);
            meter.Add(-0.3f);
            Assert.AreEqual(0.7f, meter.Value, 0.0001f);
            Assert.IsFalse(meter.IsHealed);
            meter.Add(-5f);
            Assert.AreEqual(0f, meter.Value);
            for (var i = 0; i < 40; i++) meter.RemoveTrash();
            Assert.IsTrue(meter.IsHealed);
        }

        [Test]
        public void RainDropsTheZoneAndCleaningHealsItAgainInFullColour()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab"));
            var zone = instance.GetComponent<ZoneHealth>();
            zone.Init(AssetDatabase.LoadAssetAtPath<ZoneSettings>("Assets/_Game/Reef/Data/SO_ZoneSettings.asset"));
            var reported = -1f;
            var healed = 0;
            GameEvents.ZoneHealthChanged += (id, health) => reported = health;
            GameEvents.ZoneHealed += id => healed++;
            foreach (var spot in zone.Spots) zone.Plant(spot);
            for (var i = 0; i < 100; i++) zone.OnTrashRemoved(ZoneId.Lagoon);
            Assert.AreEqual(1, healed);

            zone.Add(-0.25f);
            Assert.AreEqual(0.75f, reported, 0.0001f);
            var coral = instance.GetComponentInChildren<CoralHealth>();
            Assert.AreEqual(0.75f, coral.Health, 0.0001f);

            for (var i = 0; i < 100; i++) zone.OnTrashRemoved(ZoneId.Lagoon);
            Assert.AreEqual(1f, reported);
            Assert.AreEqual(2, healed);
            Assert.AreEqual(1f, coral.Health);
            Object.DestroyImmediate(instance);
        }

        [Test]
        public void CoralGardenIsItsOwnZoneWithPlantingSpots()
        {
            var garden = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone2_Garden.prefab");
            var zone = new SerializedObject(garden.GetComponent<ZoneHealth>());
            Assert.AreEqual((int)ZoneId.CoralGarden, zone.FindProperty("zone").enumValueIndex);
            Assert.Greater(garden.GetComponentsInChildren<PlantingSpot>(true).Length, 0);
            Assert.Greater(garden.GetComponentsInChildren<CoralHealth>(true).Length, 12);
            var atmosphere = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone2_Atmosphere.prefab").GetComponent<ZoneAtmosphere>());
            Assert.AreEqual((int)ZoneId.CoralGarden, atmosphere.FindProperty("zone").enumValueIndex);
        }

        [TestCase(-1f, 0f)]
        [TestCase(2f, 2f)]
        [TestCase(9f, 3f)]
        public void StormDrainFlowIsClamped(float amount, float expected)
        {
            var drain = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_StormDrain.prefab")).GetComponent<StormDrain>();
            drain.SetFlow(amount);
            Assert.AreEqual(expected, drain.Flow);
            Object.DestroyImmediate(drain.gameObject);
        }

        [TestCase(0f, 0, 1, 0f)]
        [TestCase(2.25f, 2, 3, 0.25f)]
        [TestCase(15.5f, 15, 0, 0.5f)]
        [TestCase(17f, 1, 2, 0f)]
        public void CausticsLoopThroughEveryFrame(float position, int current, int next, float blend)
        {
            var frame = CausticsFlipbook.Frame(position, 16);
            Assert.AreEqual(current, frame.current);
            Assert.AreEqual(next, frame.next);
            Assert.AreEqual(blend, frame.blend, 0.0001f);
        }

        [Test]
        public void LagoonReefHasSwayingKelpAndLightShaftsThatBrightenWhenHealed()
        {
            var reef = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab");
            Assert.Greater(reef.GetComponentsInChildren<SwayOffset>(true).Length, 0);
            var shafts = reef.GetComponentInChildren<LightShafts>(true);
            Assert.IsNotNull(shafts);
            var sequence = new SerializedObject(reef.GetComponentInChildren<ZoneHealedSequence>(true));
            Assert.AreEqual(shafts, sequence.FindProperty("shafts").objectReferenceValue);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Seabed_Lagoon.prefab").GetComponent<CausticsFlipbook>());
        }

        [TestCase(0f, 0f, 2f, true)]
        [TestCase(0f, 0f, 5f, false)]
        [TestCase(0f, 0f, -2f, false)]
        [TestCase(2f, 0f, 0.5f, false)]
        public void PlantingNeedsTheSpotCloseAndInView(float x, float y, float z, bool expected) =>
            Assert.AreEqual(expected, CoralPlanter.CanReach(Vector3.zero, Vector3.forward, new Vector3(x, y, z), 3f, 35f));

        [Test]
        public void LagoonSlopeIsStitchedToBeachShoreWithSmoothSandAndCaustics()
        {
            var slopeMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Reef/Meshes/SM_LagoonSlope.asset");
            Assert.IsNotNull(slopeMesh);
            Assert.AreEqual(2, slopeMesh.subMeshCount);
            Assert.Greater(slopeMesh.vertexCount, 0);

            var slopeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_LagoonSlope.mat");
            var reefSurfaceMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_ReefSurface.mat");
            Assert.IsNotNull(slopeMat, "M_LagoonSlope.mat missing");
            Assert.IsNotNull(reefSurfaceMat, "M_ReefSurface.mat missing");
            Assert.AreEqual("Universal Render Pipeline/Lit", slopeMat.shader.name);
            Assert.AreSame(reefSurfaceMat.GetTexture("_BaseMap"), slopeMat.GetTexture("_BaseMap"));

            var slopeUvs = slopeMesh.uv;
            Assert.AreEqual(slopeMesh.vertexCount, slopeUvs.Length);
            foreach (var uv in slopeUvs)
            {
                Assert.GreaterOrEqual(uv.y, 0.20f, $"Slope UV.y {uv.y} below sand band");
                Assert.LessOrEqual(uv.y, 0.30f, $"Slope UV.y {uv.y} above sand band");
            }

            var zoneBridgeMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Reef/Meshes/SM_Zone1To2Slope.asset");
            Assert.IsNotNull(zoneBridgeMesh);
            foreach (var uv in zoneBridgeMesh.uv)
            {
                Assert.GreaterOrEqual(uv.y, 0.20f, $"Zone1To2Slope UV.y {uv.y} below sand band");
                Assert.LessOrEqual(uv.y, 0.30f, $"Zone1To2Slope UV.y {uv.y} above sand band");
            }

            var verts = slopeMesh.vertices;
            var tris = slopeMesh.GetTriangles(0);
            Assert.Greater(tris.Length, 0);
            for (var i = 0; i < tris.Length; i += 3)
            {
                var a = verts[tris[i]];
                var b = verts[tris[i + 1]];
                var c = verts[tris[i + 2]];
                var normal = Vector3.Cross(b - a, c - a).normalized;
                Assert.Greater(normal.y, 0.5f, $"Triangle {i / 3} normal {normal} does not point upward");
            }

            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                Transform slopeTf = null;
                MeshFilter beachSandMf = null;
                Transform coralsRoot = null;
                var trashItems = new System.Collections.Generic.List<ReefRescue.TrashBeach.TrashItem>();
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (!slopeTf)
                    {
                        var found = root.name == "GreyBox" ? root.transform.Find("Zone1_Lagoon/Slope") : null;
                        if (found) slopeTf = found;
                    }
                    if (!beachSandMf && root.name == "BeachDockHut")
                    {
                        var found = root.transform.Find("P_Beach/SM_BeachSand");
                        if (found) beachSandMf = found.GetComponent<MeshFilter>();
                    }
                    if (root.name == "Corals") coralsRoot = root.transform;
                    trashItems.AddRange(root.GetComponentsInChildren<ReefRescue.TrashBeach.TrashItem>(true));
                }

                Assert.IsNotNull(slopeTf, "GreyBox/Zone1_Lagoon/Slope missing in Main.unity");
                Assert.IsNotNull(beachSandMf, "BeachDockHut/P_Beach/SM_BeachSand missing in Main.unity");

                var slopeMf = slopeTf.GetComponent<MeshFilter>();
                var slopeMr = slopeTf.GetComponent<MeshRenderer>();
                var slopeMc = slopeTf.GetComponent<MeshCollider>();
                Assert.IsNotNull(slopeMf);
                Assert.AreSame(slopeMesh, slopeMf.sharedMesh);
                Assert.IsNotNull(slopeMr);
                Assert.AreEqual(2, slopeMr.sharedMaterials.Length);
                Assert.AreEqual("M_LagoonSlope", slopeMr.sharedMaterials[0].name);
                Assert.AreEqual("M_Caustics", slopeMr.sharedMaterials[1].name);
                Assert.IsNull(slopeTf.GetComponent<BoxCollider>());
                Assert.IsNotNull(slopeMc);
                Assert.IsFalse(slopeMc.convex);
                Assert.IsFalse(slopeMc.isTrigger);
                Assert.AreSame(slopeMesh, slopeMc.sharedMesh);

                var slopeWorldVerts = new Vector3[verts.Length];
                var hasSkirt = false;
                var hasSeabedTuck = false;
                for (var i = 0; i < verts.Length; i++)
                {
                    var w = slopeTf.TransformPoint(verts[i]);
                    slopeWorldVerts[i] = w;
                    if (w.z < -0.5f) hasSkirt = true;
                    if (w.z > 27f && w.y < -8.0f) hasSeabedTuck = true;
                }
                Assert.IsTrue(hasSkirt, "Slope should extend past Z < -0.5f under beach");
                Assert.IsTrue(hasSeabedTuck, "Slope should tuck past Z > 27f below Y < -8.0f");

                var beachVerts = beachSandMf.sharedMesh.vertices;
                var maxZ = float.MinValue;
                var beachWorldVerts = new Vector3[beachVerts.Length];
                for (var i = 0; i < beachVerts.Length; i++)
                {
                    var w = beachSandMf.transform.TransformPoint(beachVerts[i]);
                    beachWorldVerts[i] = w;
                    if (w.z > maxZ) maxZ = w.z;
                }

                for (var i = 0; i < beachWorldVerts.Length; i++)
                {
                    var bw = beachWorldVerts[i];
                    if (bw.z < maxZ - 0.05f) continue;
                    var bestDist = float.MaxValue;
                    for (var j = 0; j < slopeWorldVerts.Length; j++)
                    {
                        var d = Vector3.Distance(bw, slopeWorldVerts[j]);
                        if (d < bestDist) bestDist = d;
                    }
                    Assert.LessOrEqual(bestDist, 0.005f, $"Shore vertex {bw} is not stitched to Slope (nearest={bestDist:F4})");
                }

                // Verify smooth C1 transition at top crest and bottom seabed toe
                Physics.SyncTransforms();
                Assert.IsTrue(slopeMc.Raycast(new Ray(new Vector3(0f, 5f, maxZ + 0.1f), Vector3.down), out var hitCrest0, 20f));
                Assert.IsTrue(slopeMc.Raycast(new Ray(new Vector3(0f, 5f, maxZ + 0.6f), Vector3.down), out var hitCrest1, 20f));
                var topSlope = Mathf.Abs((hitCrest1.point.y - hitCrest0.point.y) / 0.5f);
                Assert.Less(topSlope, 0.15f, "Slope top crest should roll smoothly from beach without sharp ridge");

                Assert.IsTrue(slopeMc.Raycast(new Ray(new Vector3(0f, 5f, maxZ + 26.2f), Vector3.down), out var hitToe0, 20f));
                Assert.IsTrue(slopeMc.Raycast(new Ray(new Vector3(0f, 5f, maxZ + 26.8f), Vector3.down), out var hitToe1, 20f));
                var bottomSlope = Mathf.Abs((hitToe1.point.y - hitToe0.point.y) / 0.6f);
                Assert.Less(bottomSlope, 0.15f, "Slope bottom toe should level smoothly into ocean floor");

                foreach (var item in trashItems)
                {
                    var p = item.transform.position;
                    if (p.z < 8f || p.z > 27f) continue;
                    if (slopeMc.Raycast(new Ray(new Vector3(p.x, p.y + 5f, p.z), Vector3.down), out var hit, 20f))
                        Assert.GreaterOrEqual(p.y, hit.point.y - 0.05f, $"Trash {item.name} buried below slope at {p}");
                }

                // Verify scene corals were spread naturally instead of clustered in the old z=[28..32] grid
                if (coralsRoot && coralsRoot.childCount > 0)
                {
                    var spreadOutCount = 0;
                    foreach (Transform c in coralsRoot)
                        if (c.position.z > 32.5f) spreadOutCount++;
                    Assert.Greater(spreadOutCount, 0, "Scene corals should be spread out across the reef floor");
                }
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void WaterSurfaceAndTallKelpForestsExist()
        {
            var waterMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Reef/Meshes/SM_WaterSurface.asset");
            Assert.IsNotNull(waterMesh);
            Assert.Greater(waterMesh.bounds.size.x, 400f);
            Assert.Greater(waterMesh.bounds.size.z, 200f);

            var reefPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab");
            var forest = reefPrefab.transform.Find("KelpForests");
            Assert.IsNotNull(forest, "KelpForests container missing in P_Zone1_Reef");
            Assert.GreaterOrEqual(forest.childCount, 40);
            var sway = reefPrefab.GetComponentsInChildren<SwayOffset>(true);
            Assert.GreaterOrEqual(sway.Length, 40);
            var maxKelpHeightScale = 0f;
            foreach (var s in sway)
                if (s.transform.lossyScale.y > maxKelpHeightScale) maxKelpHeightScale = s.transform.lossyScale.y;
            Assert.Greater(maxKelpHeightScale, 3.5f, "Tall kelp clusters should stretch upward near surface");

            var waterShaderSrc = System.IO.File.ReadAllText("Assets/_Game/Reef/Shaders/WaterSurface.shader");
            Assert.IsTrue(waterShaderSrc.Contains("SampleSceneDepth"), "WaterSurface.shader should use SampleSceneDepth for gap-free shoreline");
            Assert.IsFalse(waterShaderSrc.Contains("ApproxShoreHeight"), "WaterSurface.shader should not approximate shore height");
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_WaterSurface.mat");
            Assert.IsNotNull(waterMat);
            if (waterMat.HasProperty("_SwashReach"))
                Assert.LessOrEqual(waterMat.GetFloat("_SwashReach"), 0.1f);

            var pcRp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var mobRp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            Assert.IsNotNull(pcRp);
            Assert.IsNotNull(mobRp);
            Assert.AreEqual(1, new SerializedObject(pcRp).FindProperty("m_RequireDepthTexture").intValue, "PC_RPAsset must generate depth texture");
            Assert.AreEqual(1, new SerializedObject(mobRp).FindProperty("m_RequireDepthTexture").intValue, "Mobile_RPAsset must generate depth texture");
        }

        [Test]
        public void Zone3DropOffAndTerrainBridgesAndEndingFlyoverExistInScene()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/Main.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var zones = Object.FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include);
                Assert.IsTrue(System.Array.Exists(zones, z => z.Zone == ZoneId.Lagoon));
                Assert.IsTrue(System.Array.Exists(zones, z => z.Zone == ZoneId.CoralGarden));
                Assert.IsTrue(System.Array.Exists(zones, z => z.Zone == ZoneId.DropOff));

                Assert.IsNotNull(GameObject.Find("GreyBox/ZoneBridges/Zone1To2Slope"), "Zone1To2Slope missing");
                Assert.IsNotNull(GameObject.Find("GreyBox/ZoneBridges/Zone2To3DropOff"), "Zone2To3DropOff missing");
                Assert.IsNotNull(GameObject.Find("P_Zone3_DropOff"), "P_Zone3_DropOff missing");
                Assert.IsNotNull(Object.FindFirstObjectByType<EndingFlyover>(FindObjectsInactive.Include), "EndingFlyover missing");
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void ReefProgressTrackerRaisesAllZonesHealedOnceAllThreeZonesHeal()
        {
            GameEvents.ClearListeners();
            var zoneSettings = AssetDatabase.LoadAssetAtPath<ZoneSettings>("Assets/_Game/Reef/Data/SO_ZoneSettings.asset");
            var go = new GameObject("ReefProgressTest");
            var z1Go = new GameObject("Z1");
            var z2Go = new GameObject("Z2");
            var z3Go = new GameObject("Z3");
            try
            {
                var z1 = z1Go.AddComponent<ZoneHealth>();
                var z2 = z2Go.AddComponent<ZoneHealth>();
                var z3 = z3Go.AddComponent<ZoneHealth>();
                var tracker = go.AddComponent<ReefProgressTracker>();
                typeof(ReefProgressTracker).GetMethod("OnEnable",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(tracker, null);

                void SetZone(ZoneHealth zh, ZoneId id, float val)
                {
                    var so = new SerializedObject(zh);
                    so.FindProperty("zone").enumValueIndex = (int)id;
                    so.FindProperty("settings").objectReferenceValue = zoneSettings;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    zh.Init(zoneSettings);
                    zh.RestoreState(val, null);
                }

                SetZone(z1, ZoneId.Lagoon, 1f);
                SetZone(z2, ZoneId.CoralGarden, 1f);
                SetZone(z3, ZoneId.DropOff, 0.5f);
                tracker.RegisterZones(z1, z2, z3);

                var allHealedCount = 0;
                GameEvents.AllZonesHealed += () => allHealedCount++;

                Assert.IsFalse(tracker.AreAllZonesHealed);
                z3.Add(0.5f);
                GameEvents.RaiseZoneHealed(ZoneId.DropOff);

                Assert.IsTrue(tracker.AreAllZonesHealed);
                Assert.GreaterOrEqual(allHealedCount, 1);
            }
            finally
            {
                if (go && go.TryGetComponent<ReefProgressTracker>(out var tr))
                    typeof(ReefProgressTracker).GetMethod("OnDisable",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(tr, null);
                Object.DestroyImmediate(z1Go);
                Object.DestroyImmediate(z2Go);
                Object.DestroyImmediate(z3Go);
                Object.DestroyImmediate(go);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void StormDrainAndLightShaftsHideAboveWaterAndMainSceneIsWired()
        {
            Assert.IsFalse(StormDrain.ShouldRenderOutflow(1.2f, 0f, 1f));
            Assert.IsTrue(StormDrain.ShouldRenderOutflow(-2.0f, 0f, 1f));
            Assert.IsFalse(LightShafts.ShouldRenderShafts(1.2f, 0f));
            Assert.IsTrue(LightShafts.ShouldRenderShafts(-2.0f, 0f));

            var drainPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_StormDrain.prefab");
            Assert.IsNotNull(drainPf);
            Assert.IsNotNull(drainPf.transform.Find("BuriedPipeSleeve"), "Storm drain rear buried pipe missing");
            Assert.IsNotNull(drainPf.transform.Find("PipeEmbankmentMound"), "Storm drain embankment mound missing");

            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/Main.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var sm = Object.FindFirstObjectByType<ReefRescue.Story.StoryManager>(FindObjectsInactive.Include);
                Assert.IsNotNull(sm);
                var so = new SerializedObject(sm);
                Assert.IsNotNull(so.FindProperty("tuning").objectReferenceValue, "StoryManager.tuning missing");
                Assert.IsNotNull(so.FindProperty("drainSetbackTrashRoot").objectReferenceValue, "StoryManager.drainSetbackTrashRoot missing");
                Assert.IsNotNull(GameObject.Find("LifeguardTower/TowerColliders/UnderDeckBeam"), "Crouch-passable UnderDeckBeam missing on LifeguardTower");
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        static float AppliedHealth(Renderer renderer)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            return block.GetFloat("_Health");
        }

        [Test]
        public void LagoonSlopeLightSandUvsMarioPipeAndWorldCollisionsAreConfigured()
        {
            var slopeMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Reef/Meshes/SM_LagoonSlope.asset");
            var zoneBridgeMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Reef/Meshes/SM_Zone1To2Slope.asset");
            Assert.IsNotNull(slopeMesh);
            Assert.IsNotNull(zoneBridgeMesh);
            foreach (var uv in slopeMesh.uv)
            {
                Assert.GreaterOrEqual(uv.y, 0.20f);
                Assert.Less(uv.y, 0.25f, "Slope UVs must stay in light-sand band without crossing V=0.25 stripe");
            }
            foreach (var uv in zoneBridgeMesh.uv)
            {
                Assert.GreaterOrEqual(uv.y, 0.20f);
                Assert.Less(uv.y, 0.25f, "Zone1To2Slope UVs must stay in light-sand band");
            }

            var slopeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_LagoonSlope.mat");
            var reefMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/M_ReefSurface.mat");
            Assert.AreEqual(reefMat.GetFloat("_SpecularHighlights"), slopeMat.GetFloat("_SpecularHighlights"), 0.01f);

            var drainPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_StormDrain.prefab");
            var marioChild = drainPf.transform.Find("MarioDrainPipe");
            Assert.IsNotNull(marioChild, "MarioDrainPipe missing on P_StormDrain");
            var marioMf = marioChild.GetComponent<MeshFilter>();
            var marioMr = marioChild.GetComponent<MeshRenderer>();
            Assert.IsNotNull(marioMf);
            Assert.AreEqual(2, marioMf.sharedMesh.subMeshCount);
            Assert.AreEqual("M_MarioPipeGreen", marioMr.sharedMaterials[0].name);
            Assert.AreEqual("M_MarioPipeInterior", marioMr.sharedMaterials[1].name);

            var shopPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Prefabs/P_ShopHut.prefab");
            Assert.IsNotNull(shopPf.transform.Find("ShopColliders/InteriorBlock"), "Dive shop InteriorBlock missing");
            Assert.IsNotNull(shopPf.transform.Find("ShopColliders/RoofSlopeFront"), "Dive shop RoofSlopeFront missing");

            var shackPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Prefabs/P_SarisShack.prefab");
            Assert.IsNotNull(shackPf.transform.Find("ShackColliders/InteriorBlock"), "Sari's shack InteriorBlock missing");
            Assert.IsNotNull(shackPf.transform.Find("ShackColliders/RoofSlopeFront"), "Sari's shack RoofSlopeFront missing");
            var bannerTitle = shackPf.transform.Find("BannerReplacement/BannerTitle");
            Assert.IsNotNull(bannerTitle, "Sari's shack BannerTitle missing");
            var tmpComp = bannerTitle.GetComponent("TextMeshPro");
            Assert.IsNotNull(tmpComp);
            Assert.AreEqual("SARI'S SHACK", new SerializedObject(tmpComp).FindProperty("m_text").stringValue);
            Assert.IsNotNull(shackPf.transform.Find("StoolSeat_Left"));
            Assert.IsNotNull(shackPf.transform.Find("StoolSeat_Center"));
            Assert.IsNotNull(shackPf.transform.Find("StoolSeat_Right"));

            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/Main.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var drainGo = GameObject.Find("P_StormDrain");
                Assert.IsNotNull(drainGo);
                Assert.Less(drainGo.transform.position.y, -7.0f, "Storm drain must rest on seabed, not float mid-water");

                var bargeGo = GameObject.Find("P_ScrapBarge");
                Assert.IsNotNull(bargeGo);
                Assert.GreaterOrEqual(bargeGo.transform.position.z, 10f, "Scrap barge must sit seaward of beach sand slope");

                var playerGo = GameObject.Find("Player");
                Assert.IsNotNull(playerGo);
                var boundaries = playerGo.GetComponents<ReefRescue.Player.WorldBoundary>();
                Assert.AreEqual(1, boundaries.Length, "Player must have exactly one WorldBoundary component");
                Assert.Greater(boundaries[0].PlayableBounds.max.z, 240f, "PlayableBounds must cover Zone 2 & Zone 3");

                var wallBack = GameObject.Find("GreyBox/Zone1_Lagoon/WallBack");
                if (wallBack)
                {
                    var wallCol = wallBack.GetComponent<BoxCollider>();
                    Assert.IsTrue(!wallBack.activeInHierarchy || !wallCol || !wallCol.enabled,
                        "Old Zone 1 WallBack must not block passage to Zone 2");
                }

                Assert.IsNotNull(GameObject.Find("LifeguardTower/TowerColliders/RoofBase"));
                Assert.IsNotNull(GameObject.Find("LifeguardTower/TowerColliders/RoofSlopeFront"));
                Assert.IsNotNull(GameObject.Find("LifeguardTower/TowerColliders/RoofSlopeBack"));
                Assert.IsNotNull(GameObject.Find("LifeguardTower/TowerColliders/Fence_Front"));
                Assert.IsNotNull(GameObject.Find("LifeguardTower/TowerColliders/Fence_Back"));
                Assert.IsNotNull(GameObject.Find("LifeguardTower/TowerColliders/Fence_FarSide"));
                Assert.IsNotNull(GameObject.Find("LifeguardTower/TowerColliders/Fence_StairSide_Front"));
                Assert.IsNotNull(GameObject.Find("LifeguardTower/TowerColliders/Fence_StairSide_Back"));

                var platformCol = GameObject.Find("LifeguardTower/TowerColliders/PlatformDeck").GetComponent<BoxCollider>();
                var roofCol = GameObject.Find("LifeguardTower/TowerColliders/RoofBase").GetComponent<BoxCollider>();
                Physics.SyncTransforms();
                Assert.GreaterOrEqual(roofCol.bounds.min.y - platformCol.bounds.max.y, 2.0f,
                    "LifeguardTower must provide >= 2.0m clear standing headroom above PlatformDeck");

                var broadClean = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Reef/Meshes/SM_PelangiIslandBroad_Clean.asset");
                var peakClean = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Reef/Meshes/SM_PelangiIslandPeak_Clean.asset");
                var ridgeClean = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Reef/Meshes/SM_PelangiIslandRidge_Clean.asset");
                Assert.AreEqual(2, broadClean.subMeshCount);
                Assert.AreEqual(2, peakClean.subMeshCount);
                Assert.AreEqual(2, ridgeClean.subMeshCount);

                var mountainMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/World/M_PelangiMountain.mat");
                Assert.IsNotNull(mountainMat);
                Assert.AreEqual("Reef Rescue/Coastal Mountain", mountainMat.shader.name);

                var cloudMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Reef/Materials/World/M_World_Cloud.mat");
                Assert.IsNotNull(cloudMat);
                Assert.AreEqual("Reef Rescue/Stylized Cloud", cloudMat.shader.name);

                var cloudsRoot = GameObject.Find("WorldBackdrop/SkyClouds");
                Assert.IsNotNull(cloudsRoot);
                var clouds = cloudsRoot.GetComponentsInChildren<CloudDrift>(true);
                for (var i = 0; i < clouds.Length; i++)
                {
                    for (var j = i + 1; j < clouds.Length; j++)
                    {
                        var dist = Vector3.Distance(clouds[i].transform.position, clouds[j].transform.position);
                        Assert.GreaterOrEqual(dist, 25f, $"Clouds {clouds[i].name} and {clouds[j].name} overlap ({dist:F1}m)");
                    }
                }

                var wingWest = GameObject.Find("WorldBackdrop/CoastalTownAndHills/BeachSandWing_West")?.GetComponent<MeshCollider>();
                var wingEast = GameObject.Find("WorldBackdrop/CoastalTownAndHills/BeachSandWing_East")?.GetComponent<MeshCollider>();
                var townGround = GameObject.Find("WorldBackdrop/CoastalTownAndHills/TownGround")?.GetComponent<BoxCollider>();
                Assert.IsNotNull(wingWest);
                Assert.IsTrue(wingWest.enabled && !wingWest.isTrigger);
                Assert.LessOrEqual(wingWest.bounds.min.x, -45f);
                Assert.IsNotNull(wingEast);
                Assert.IsTrue(wingEast.enabled && !wingEast.isTrigger);
                Assert.GreaterOrEqual(wingEast.bounds.max.x, 45f);
                Assert.IsNotNull(townGround);
                Assert.IsTrue(townGround.enabled && !townGround.isTrigger);

                Assert.LessOrEqual(boundaries[0].PlayableBounds.max.x, 43f, "PlayableBounds X must keep player inside beach geometry");
                Assert.GreaterOrEqual(boundaries[0].PlayableBounds.min.x, -43f);
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
