using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ReefRescue.Core;
using ReefRescue.Creatures;
using ReefRescue.Reef;
using ReefRescue.Story;
using ReefRescue.TrashBeach;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ReefRescue.Tests
{
    public class ReefTests
    {
        const string MainScenePath = "Assets/Scenes/Main.unity";

        static UnderwaterSettings Underwater =>
            AssetDatabase.LoadAssetAtPath<UnderwaterSettings>("Assets/_Game/Reef/Data/SO_Underwater.asset");

        static (Scene scene, bool openedByTest) OpenMainAdditive()
        {
            var existing = SceneManager.GetSceneByPath(MainScenePath);
            if (existing.IsValid() && existing.isLoaded)
                return (existing, false);
            return (EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive), true);
        }

        static void CloseIfOpened(Scene scene, bool openedByTest)
        {
            if (openedByTest && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }

        static GameObject FindInScene(Scene scene, string pathOrName)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            var roots = scene.GetRootGameObjects();
            if (pathOrName.Contains("/"))
            {
                var slash = pathOrName.IndexOf('/');
                var rootName = pathOrName.Substring(0, slash);
                var subPath = pathOrName.Substring(slash + 1);
                foreach (var r in roots)
                {
                    if (r.name != rootName) continue;
                    var tf = r.transform.Find(subPath);
                    if (tf) return tf.gameObject;
                }
                return null;
            }

            foreach (var r in roots)
            {
                if (r.name == pathOrName) return r;
                foreach (var tf in r.GetComponentsInChildren<Transform>(true))
                    if (tf.name == pathOrName) return tf.gameObject;
            }
            return null;
        }

        static T FindFirstInScene<T>(Scene scene) where T : Component
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (var r in scene.GetRootGameObjects())
            {
                var comp = r.GetComponentInChildren<T>(true);
                if (comp) return comp;
            }
            return null;
        }

        static List<T> FindAllInScene<T>(Scene scene) where T : Component
        {
            var list = new List<T>();
            if (!scene.IsValid() || !scene.isLoaded) return list;
            foreach (var r in scene.GetRootGameObjects())
                list.AddRange(r.GetComponentsInChildren<T>(true));
            return list;
        }

        [Test]
        public void HealCameraHidesOnlyPlantsInsideItsClearance()
        {
            var plant = new UnityEngine.Bounds(UnityEngine.Vector3.zero, new UnityEngine.Vector3(2f, 6f, 2f));
            Assert.IsTrue(ReefRescue.Reef.ZoneHealedSequence.BlocksCamera(plant, new UnityEngine.Vector3(2f, 0f, 0f), 2.5f));
            Assert.IsFalse(ReefRescue.Reef.ZoneHealedSequence.BlocksCamera(plant, new UnityEngine.Vector3(6f, 0f, 0f), 2.5f));
        }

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
            try
            {
                var atmosphere = zone.GetComponent<ZoneAtmosphere>();
                atmosphere.SetHealed(amount);
                Assert.AreEqual(expected, atmosphere.HealedAmount);
            }
            finally
            {
                Object.DestroyImmediate(zone);
            }
        }

        [TestCase("Brain")]
        [TestCase("Branching")]
        [TestCase("Fan")]
        [TestCase("Table")]
        public void CoralPrefabBlendsItsOwnTexturesByHealth(string coral)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Reef/Prefabs/P_Coral_{coral}.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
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
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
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
            try
            {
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
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void HealedSequenceSpreadsTheWaveOverTheZoneCorals()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab"));
            try
            {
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
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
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
            try
            {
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
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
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
            try
            {
                drain.SetFlow(amount);
                Assert.AreEqual(expected, drain.Flow);
            }
            finally
            {
                Object.DestroyImmediate(drain.gameObject);
            }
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

            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                Transform slopeTf = null;
                MeshFilter beachSandMf = null;
                Transform coralsRoot = null;
                var trashItems = new List<TrashItem>();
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
                    trashItems.AddRange(root.GetComponentsInChildren<TrashItem>(true));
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
                Assert.AreEqual("M_SeabedBlend", slopeMr.sharedMaterials[0].name);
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
                CloseIfOpened(scene, openedByTest);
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
            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                var zones = FindAllInScene<ZoneHealth>(scene).ToArray();
                Assert.IsTrue(System.Array.Exists(zones, z => z.Zone == ZoneId.Lagoon));
                Assert.IsTrue(System.Array.Exists(zones, z => z.Zone == ZoneId.CoralGarden));
                Assert.IsTrue(System.Array.Exists(zones, z => z.Zone == ZoneId.DropOff));

                Assert.IsNotNull(FindInScene(scene, "GreyBox/ZoneBridges/Zone1To2Slope"), "Zone1To2Slope missing");
                Assert.IsNotNull(FindInScene(scene, "GreyBox/ZoneBridges/Zone2To3DropOff"), "Zone2To3DropOff missing");
                Assert.IsNotNull(FindInScene(scene, "P_Zone3_DropOff"), "P_Zone3_DropOff missing");
                Assert.IsNotNull(FindFirstInScene<EndingFlyover>(scene), "EndingFlyover missing");
            }
            finally
            {
                CloseIfOpened(scene, openedByTest);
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
            Assert.AreEqual(14f, LightShafts.SurfaceToFloorHeight(0f, -14f, 9f), 0.0001f);
            Assert.AreEqual(9f, LightShafts.SurfaceToFloorHeight(0f, float.MaxValue, 9f), 0.0001f);
            var sunAxis = LightShafts.SunAxis(new Vector2(-26f, -14f));
            Assert.AreEqual(1f, sunAxis.magnitude, 0.0001f);
            Assert.AreEqual(29f, Vector3.Angle(sunAxis, Vector3.up), 1f);
            Assert.Greater(sunAxis.x, 0f);
            Assert.Less(sunAxis.z, 0f);
            Assert.AreEqual(6f, KelpReach.TargetHeight(4f, 20f, false, 1.5f, 0.4f, 2.2f), 0.0001f);
            Assert.AreEqual(6f, KelpReach.TargetHeight(4f, 20f, true, 1.5f, 0.4f, 2.2f), 0.0001f);
            Assert.AreEqual(7.6f, KelpReach.TargetHeight(4f, 8f, true, 1.5f, 0.4f, 2.2f), 0.0001f);
            Assert.AreEqual(5.6f, KelpReach.TargetHeight(4f, 6f, false, 1.5f, 0.4f, 2.2f), 0.0001f);
            Assert.AreEqual(4f, KelpReach.TargetHeight(4f, 4.2f, true, 1.5f, 0.4f, 2.2f), 0.0001f);
            var tallHeights = new[] { 5f, 8f, 12f, 17f };
            Assert.AreEqual(0, KelpReach.PickTallVariant(tallHeights, 5.5f, 0.7f, 1.4f));
            Assert.AreEqual(1, KelpReach.PickTallVariant(tallHeights, 7.6f, 0.7f, 1.4f));
            Assert.AreEqual(3, KelpReach.PickTallVariant(tallHeights, 19.6f, 0.7f, 1.4f));
            Assert.AreEqual(-1, KelpReach.PickTallVariant(tallHeights, 2f, 0.7f, 1.4f));
            Assert.AreEqual(-1, KelpReach.PickTallVariant(tallHeights, 30f, 0.7f, 1.4f));
            var kelpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Kelp.prefab");
            var kelpReach = new SerializedObject(kelpPrefab.GetComponent<KelpReach>());
            Assert.AreEqual(4, kelpReach.FindProperty("tallVariants").arraySize);
            for (var i = 0; i < 4; i++)
                Assert.IsNotNull(kelpReach.FindProperty("tallVariants").GetArrayElementAtIndex(i).objectReferenceValue, "Tall kelp variant missing");

            var drainPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_StormDrain.prefab");
            Assert.IsNotNull(drainPf);
            Assert.IsNotNull(drainPf.transform.Find("BuriedPipeSleeve"), "Storm drain rear buried pipe missing");
            Assert.IsNotNull(drainPf.transform.Find("PipeEmbankmentMound"), "Storm drain embankment mound missing");

            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                var sm = FindFirstInScene<StoryManager>(scene);
                Assert.IsNotNull(sm);
                var so = new SerializedObject(sm);
                Assert.IsNotNull(so.FindProperty("tuning").objectReferenceValue, "StoryManager.tuning missing");
                Assert.IsNotNull(so.FindProperty("drainSetbackTrashRoot").objectReferenceValue, "StoryManager.drainSetbackTrashRoot missing");
                Assert.IsNotNull(FindInScene(scene, "LifeguardTower/TowerColliders/UnderDeckBeam"), "Crouch-passable UnderDeckBeam missing on LifeguardTower");
            }
            finally
            {
                CloseIfOpened(scene, openedByTest);
            }
        }

        static float AppliedHealth(Renderer renderer)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            return block.GetFloat("_Health");
        }

        [Test]
        public void LagoonSlopeLightSandUvsStormDrainPipeAndWorldCollisionsAreConfigured()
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
            var pipeChild = drainPf.transform.Find("StormDrainPipe");
            Assert.IsNotNull(pipeChild, "StormDrainPipe missing on P_StormDrain");
            Assert.IsNull(drainPf.transform.Find("SM_StormDrainPipe"), "Legacy SM_StormDrainPipe child must be gone from P_StormDrain");
            var pipeMf = pipeChild.GetComponent<MeshFilter>();
            var pipeMr = pipeChild.GetComponent<MeshRenderer>();
            Assert.IsNotNull(pipeMf);
            Assert.AreEqual(3, pipeMf.sharedMesh.subMeshCount);
            Assert.GreaterOrEqual(pipeMr.sharedMaterials.Length, 3);
            Assert.AreEqual("M_StormDrainConcrete", pipeMr.sharedMaterials[0].name);
            Assert.AreEqual("M_StormDrainInterior", pipeMr.sharedMaterials[1].name);
            Assert.AreEqual("M_StormDrainRim", pipeMr.sharedMaterials[2].name);

            var pipeVerts = pipeMf.sharedMesh.vertices;
            var boreTris = pipeMf.sharedMesh.GetTriangles(1);
            Assert.Greater(boreTris.Length, 0);
            var boreCenterXY = new Vector2(0f, 1.30f);
            var boreTriCount = 0;
            for (var i = 0; i < boreTris.Length; i += 3)
            {
                var a = pipeVerts[boreTris[i]];
                var b = pipeVerts[boreTris[i + 1]];
                var c = pipeVerts[boreTris[i + 2]];
                var triNormal = Vector3.Cross(b - a, c - a).normalized;
                var centroid = (a + b + c) / 3f;
                var radialOut = new Vector2(centroid.x - boreCenterXY.x, centroid.y - boreCenterXY.y);
                if (Mathf.Abs(triNormal.z) < 0.5f && radialOut.sqrMagnitude > 0.01f)
                {
                    boreTriCount++;
                    var dotInward = Vector2.Dot(new Vector2(triNormal.x, triNormal.y), -radialOut.normalized);
                    Assert.Greater(dotInward, 0.8f, $"Inner bore triangle {i / 3} normal {triNormal} does not point radially inward");
                }
                else
                {
                    Assert.Greater(triNormal.z, 0.8f, $"Inner back cap triangle {i / 3} normal {triNormal} does not point forward (+Z)");
                }
            }
            Assert.Greater(boreTriCount, 0, "Expected cylindrical inner bore triangles in Submesh 1");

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

            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                var drainGo = FindInScene(scene, "P_StormDrain");
                Assert.IsNotNull(drainGo);
                Assert.Less(drainGo.transform.position.y, -7.0f, "Storm drain must rest on seabed, not float mid-water");

                var trapRoot = FindInScene(scene, "PelangiPlanProps/DrainTrashTrap");
                Assert.IsNotNull(trapRoot);
                var trap = trapRoot.transform;
                var mount = drainGo.transform.InverseTransformPoint(trap.position);
                Assert.That(mount.x, Is.EqualTo(0f).Within(0.01f));
                Assert.That(mount.z, Is.GreaterThan(0.80f));
                Assert.That(mount.y, Is.LessThan(0.80f));
                Assert.That(mount.y + trap.localScale.y * 1.12f, Is.GreaterThan(2.06f));
                Assert.That(Quaternion.Angle(drainGo.transform.rotation, trap.rotation), Is.LessThan(0.1f));

                var bargeGo = FindInScene(scene, "P_ScrapBarge");
                Assert.IsNotNull(bargeGo);
                Assert.GreaterOrEqual(bargeGo.transform.position.z, 10f, "Scrap barge must sit seaward of beach sand slope");

                var playerGo = FindInScene(scene, "Player");
                Assert.IsNotNull(playerGo);
                var boundaries = playerGo.GetComponents<ReefRescue.Player.WorldBoundary>();
                Assert.AreEqual(1, boundaries.Length, "Player must have exactly one WorldBoundary component");
                Assert.Greater(boundaries[0].PlayableBounds.max.z, 240f, "PlayableBounds must cover Zone 2 & Zone 3");

                var wallBack = FindInScene(scene, "GreyBox/Zone1_Lagoon/WallBack");
                if (wallBack)
                {
                    var wallCol = wallBack.GetComponent<BoxCollider>();
                    Assert.IsTrue(!wallBack.activeInHierarchy || !wallCol || !wallCol.enabled,
                        "Old Zone 1 WallBack must not block passage to Zone 2");
                }

                Assert.IsNotNull(FindInScene(scene, "LifeguardTower/TowerColliders/RoofBase"));
                Assert.IsNotNull(FindInScene(scene, "LifeguardTower/TowerColliders/RoofSlopeFront"));
                Assert.IsNotNull(FindInScene(scene, "LifeguardTower/TowerColliders/RoofSlopeBack"));
                Assert.IsNotNull(FindInScene(scene, "LifeguardTower/TowerColliders/Fence_Front"));
                Assert.IsNotNull(FindInScene(scene, "LifeguardTower/TowerColliders/Fence_Back"));
                Assert.IsNotNull(FindInScene(scene, "LifeguardTower/TowerColliders/Fence_FarSide"));
                Assert.IsNotNull(FindInScene(scene, "LifeguardTower/TowerColliders/Fence_StairSide_Front"));
                Assert.IsNotNull(FindInScene(scene, "LifeguardTower/TowerColliders/Fence_StairSide_Back"));

                var platformCol = FindInScene(scene, "LifeguardTower/TowerColliders/PlatformDeck").GetComponent<BoxCollider>();
                var roofCol = FindInScene(scene, "LifeguardTower/TowerColliders/RoofBase").GetComponent<BoxCollider>();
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

                var cloudsRoot = FindInScene(scene, "WorldBackdrop/SkyClouds");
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

                var wingWest = FindInScene(scene, "WorldBackdrop/CoastalTownAndHills/BeachSandWing_West")?.GetComponent<MeshCollider>();
                var wingEast = FindInScene(scene, "WorldBackdrop/CoastalTownAndHills/BeachSandWing_East")?.GetComponent<MeshCollider>();
                var townGround = FindInScene(scene, "WorldBackdrop/CoastalTownAndHills/TownSkyline/TownGround")?.GetComponent<BoxCollider>();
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
                CloseIfOpened(scene, openedByTest);
            }
        }

        [Test]
        public void MainSceneAndPrefabsPassIntegrityChecks()
        {
            var z3DropOff = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone3_DropOff.prefab");
            Assert.IsNotNull(z3DropOff, "P_Zone3_DropOff.prefab missing");
            var z3Seabed = z3DropOff.transform.Find("P_Seabed_Lagoon");
            Assert.IsNotNull(z3Seabed, "P_Zone3_DropOff missing nested P_Seabed_Lagoon");
            Assert.IsTrue(System.Array.Exists(z3Seabed.GetComponentsInChildren<Collider>(true), c => c.enabled && !c.isTrigger),
                "P_Zone3_DropOff/P_Seabed_Lagoon must have an enabled non-trigger collider");

            var turtlePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Creatures/Prefabs/P_TurtleGhostNet.prefab");
            Assert.IsNotNull(turtlePf, "P_TurtleGhostNet.prefab missing");
            var beaconRing = turtlePf.transform.Find("RescueBeaconRing");
            Assert.IsNotNull(beaconRing, "P_TurtleGhostNet/RescueBeaconRing missing");
            Assert.IsNotNull(beaconRing.GetComponent<MeshRenderer>()?.sharedMaterial,
                "P_TurtleGhostNet/RescueBeaconRing sharedMaterial must not be null");

            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                var ivanTrappedCount = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var tf in root.GetComponentsInChildren<Transform>(true))
                        if (tf.name == "IvanTrapped") ivanTrappedCount++;
                }
                Assert.AreEqual(1, ivanTrappedCount, "Main.unity must contain exactly 1 IvanTrapped");

                var z2Creatures = FindInScene(scene, "Zone2_Creatures");
                var z3Creatures = FindInScene(scene, "Zone3_Creatures");
                var pufferCount = 0;
                if (z2Creatures) pufferCount += z2Creatures.GetComponentsInChildren<PufferfishSwim>(true).Length;
                if (z3Creatures) pufferCount += z3Creatures.GetComponentsInChildren<PufferfishSwim>(true).Length;
                var creaturesRoot = FindInScene(scene, "Creatures");
                if (creaturesRoot)
                {
                    foreach (Transform c in creaturesRoot.transform)
                        if (c.name.Contains("_Pufferfish_")) pufferCount++;
                }
                Assert.Greater(pufferCount, 0, "Zone 2/3 pufferfish missing");
                Assert.LessOrEqual(pufferCount, 9, $"Zone 2/3 pufferfish total ({pufferCount}) exceeded 9");

                var drainTrash = FindInScene(scene, "DrainSetbackTrash");
                Assert.IsNotNull(drainTrash, "DrainSetbackTrash missing in Main.unity");
                var wasActive = drainTrash.activeSelf;
                try
                {
                    drainTrash.SetActive(true);
                    var activeTrashCount = 0;
                    foreach (Transform c in drainTrash.transform)
                        if (c.gameObject.activeInHierarchy) activeTrashCount++;
                    Assert.GreaterOrEqual(activeTrashCount, 9,
                        $"DrainSetbackTrash must have >= 9 active children when enabled (found {activeTrashCount})");
                }
                finally
                {
                    drainTrash.SetActive(wasActive);
                }

                void AssertHiddenWhileOpenHasUiDoc(string label, Component panel)
                {
                    Assert.IsNotNull(panel, $"{label} component missing in Main.unity");
                    var arr = new SerializedObject(panel).FindProperty("hiddenWhileOpen");
                    Assert.IsNotNull(arr, $"{label}.hiddenWhileOpen property missing");
                    var hasDoc = false;
                    for (var i = 0; i < arr.arraySize; i++)
                    {
                        if (arr.GetArrayElementAtIndex(i).objectReferenceValue is UIDocument doc && doc != null)
                        {
                            hasDoc = true;
                            break;
                        }
                    }
                    Assert.IsTrue(hasDoc, $"{label}.hiddenWhileOpen must contain a non-null UIDocument");
                }

                AssertHiddenWhileOpenHasUiDoc("P_ShopUI", FindFirstInScene<ShopPanel>(scene));
                AssertHiddenWhileOpenHasUiDoc("P_StationUI", FindFirstInScene<StationPanel>(scene));

                Assert.IsNotNull(FindInScene(scene, "SpeedboatFerrySystem"), "SpeedboatFerrySystem missing in Main.unity");
                Assert.IsNotNull(FindInScene(scene, "Speedboat_MainlandDock"), "Speedboat_MainlandDock missing in Main.unity");
                Assert.IsNotNull(FindInScene(scene, "Speedboat_Zone2Anchor"), "Speedboat_Zone2Anchor missing in Main.unity");
                Assert.IsNotNull(FindInScene(scene, "StoryCutsceneCamera"), "StoryCutsceneCamera missing in Main.unity");
            }
            finally
            {
                CloseIfOpened(scene, openedByTest);
            }
        }

        [Test]
        public void PerimeterBuoysAreDressedNavigationBuoys()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_NavBuoy.prefab");
            Assert.IsNotNull(prefab, "P_NavBuoy prefab is missing");
            var mesh = prefab.GetComponent<MeshFilter>().sharedMesh;
            var materials = prefab.GetComponent<MeshRenderer>().sharedMaterials;
            Assert.AreEqual(5, mesh.subMeshCount, "Buoy needs red, white, metal, lamp and foam parts");
            Assert.AreEqual(mesh.subMeshCount, materials.Length);
            for (var i = 0; i < mesh.subMeshCount; i++)
            {
                Assert.Greater(mesh.GetIndexCount(i), 0, $"Buoy part {i} is empty");
                Assert.IsNotNull(materials[i], $"Buoy part {i} has no material");
            }
            Assert.Greater(mesh.vertexCount, 1500, "Buoy should be smooth, not a few primitive sides");
            Assert.Greater(mesh.bounds.max.y, 1.6f, "Buoy needs a tower with a top mark");
            Assert.Less(mesh.bounds.min.y, -0.3f, "Buoy float should sit below the waterline");
            Assert.Greater(mesh.bounds.extents.x, 0.65f, "Buoy float needs a flared collar");
            Assert.IsTrue(materials[3].IsKeywordEnabled("_EMISSION"), "Buoy lamp should glow");

            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                var root = FindInScene(scene, "WorldBackdrop/PerimeterBuoys");
                Assert.IsNotNull(root);
                Assert.Greater(root.transform.childCount, 20);
                foreach (Transform buoy in root.transform)
                {
                    Assert.IsNotNull(buoy.GetComponent<BoatBob>(), $"{buoy.name} should bob on the waves");
                    Assert.AreEqual(1, buoy.childCount, $"{buoy.name} should hold only the dressed buoy");
                    Assert.AreEqual(prefab, PrefabUtility.GetCorrespondingObjectFromSource(buoy.GetChild(0).gameObject), $"{buoy.name} is not a P_NavBuoy");
                }
            }
            finally
            {
                CloseIfOpened(scene, openedByTest);
            }
        }

        [Test]
        public void IslandTreeCanopiesSitOnGroundedTrunks()
        {
            var atlas = new Texture2D(2, 2);
            atlas.LoadImage(System.IO.File.ReadAllBytes("Assets/_Game/Reef/Textures/T_PelangiCoast_BaseColor.png"));
            try
            {
                foreach (var name in new[] { "Broad", "Peak", "Ridge" })
                {
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/_Game/Reef/Meshes/SM_PelangiIsland{name}_Clean.asset");
                    Assert.IsNotNull(mesh, name);
                    var verts = mesh.vertices;
                    var uvs = mesh.uv;
                    var ground = mesh.GetTriangles(0);
                    var parts = WeldedParts(verts, mesh.GetTriangles(1));

                    var canopies = new List<Bounds>();
                    var trunks = new List<Bounds>();
                    foreach (var part in parts)
                    {
                        var bounds = new Bounds(verts[part[0]], Vector3.zero);
                        var uvSum = Vector2.zero;
                        foreach (var v in part) { bounds.Encapsulate(verts[v]); uvSum += uvs[v]; }
                        var tint = atlas.GetPixelBilinear(uvSum.x / part.Count, uvSum.y / part.Count);
                        if (tint.g > tint.r * 1.3f && tint.g > tint.b * 1.1f) canopies.Add(bounds);
                        else if (tint.r > tint.g && tint.g > tint.b) trunks.Add(bounds);
                    }

                    Assert.Greater(canopies.Count, 60, $"{name}: expected the island's tree canopies");
                    foreach (var trunk in trunks)
                    {
                        var groundY = GroundHeight(verts, ground, trunk.center.x, trunk.center.z);
                        Assert.IsTrue(groundY.HasValue, $"{name}: trunk at {trunk.center} is off the island");
                        Assert.LessOrEqual(trunk.min.y, groundY.Value, $"{name}: trunk at {trunk.center} floats above the slope");
                    }
                    foreach (var canopy in canopies)
                    {
                        var hasTrunk = trunks.Exists(t =>
                            Mathf.Abs(t.center.x - canopy.center.x) <= canopy.extents.x + 0.25f &&
                            Mathf.Abs(t.center.z - canopy.center.z) <= canopy.extents.z + 0.25f &&
                            t.max.y >= canopy.min.y && t.max.y <= canopy.max.y);
                        Assert.IsTrue(hasTrunk, $"{name}: canopy at {canopy.center} has no trunk holding it up");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(atlas);
            }
        }

        static List<List<int>> WeldedParts(Vector3[] verts, int[] tris)
        {
            var parent = new Dictionary<Vector3Int, Vector3Int>();
            Vector3Int Key(int v) => new Vector3Int(Mathf.RoundToInt(verts[v].x * 50f), Mathf.RoundToInt(verts[v].y * 50f), Mathf.RoundToInt(verts[v].z * 50f));
            Vector3Int Root(Vector3Int k)
            {
                if (!parent.TryGetValue(k, out var p)) { parent[k] = k; return k; }
                while (p != k) { k = p; p = parent[k]; }
                return k;
            }
            for (var i = 0; i < tris.Length; i += 3)
            {
                var a = Root(Key(tris[i]));
                var b = Root(Key(tris[i + 1]));
                var c = Root(Key(tris[i + 2]));
                if (b != a) parent[b] = a;
                if (c != a) parent[c] = a;
            }
            var groups = new Dictionary<Vector3Int, HashSet<int>>();
            foreach (var t in tris)
            {
                var r = Root(Key(t));
                if (!groups.TryGetValue(r, out var set)) groups[r] = set = new HashSet<int>();
                set.Add(t);
            }
            var result = new List<List<int>>();
            foreach (var set in groups.Values) result.Add(new List<int>(set));
            return result;
        }

        static float? GroundHeight(Vector3[] verts, int[] tris, float x, float z)
        {
            float? best = null;
            for (var i = 0; i < tris.Length; i += 3)
            {
                var a = verts[tris[i]];
                var b = verts[tris[i + 1]];
                var c = verts[tris[i + 2]];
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

        [TestCase(10f, 0f, 0f)]
        [TestCase(10f, 10f, 0f)]
        [TestCase(10f, 13f, 1f)]
        [TestCase(10f, 30f, 1f)]
        public void HealedGrowthAppearsOnlyAfterTheWavePasses(float distance, float waveRadius, float expected) =>
            Assert.AreEqual(expected, ZoneHealedSequence.GrowAmount(distance, waveRadius, 3f), 0.0001f);

        [Test]
        public void HealedGrowthIsHalfGrownMidWayThroughTheFront() =>
            Assert.AreEqual(0.5f, ZoneHealedSequence.GrowAmount(10f, 11.5f, 3f), 0.0001f);

        [Test]
        public void BirdsGlideThenFlap()
        {
            Assert.AreEqual(8f, BirdFlock.FlapAngle(0f, 2.6f, 0.45f));
            var flapping = false;
            for (var t = 0f; t < 2f; t += 0.02f)
                if (Mathf.Abs(BirdFlock.FlapAngle(t, 2.6f, 0.45f)) > 20f) flapping = true;
            Assert.IsTrue(flapping);
        }

        [TestCase(0f, 0f)]
        [TestCase(-60f, -38f)]
        public void WorldMapPutsTheOriginAtItsCorner(float x, float z)
        {
            var uv = ReefRescue.Player.WorldMap.MapUv(new Vector3(x, 5f, z), new Vector2(x, z), 300f);
            Assert.AreEqual(Vector2.zero, uv);
        }

        [Test]
        public void MapArtDrawsSeaInTheBayAndLandAroundIt()
        {
            Assert.IsTrue(ReefRescue.Player.MapArt.IsWater(0f, 40f));
            Assert.IsFalse(ReefRescue.Player.MapArt.IsWater(0f, -20f));
            Assert.IsFalse(ReefRescue.Player.MapArt.IsWater(95f, 40f));
            Assert.IsTrue(ReefRescue.Player.MapArt.IsTown(110f, -55f));
            Assert.IsFalse(ReefRescue.Player.MapArt.IsTown(110f, 40f));
            Assert.Less(ReefRescue.Player.MapArt.WaterColor(230f).g, ReefRescue.Player.MapArt.WaterColor(40f).g);
        }

        [Test]
        public void WorldMapScalesByTheSpan()
        {
            var uv = ReefRescue.Player.WorldMap.MapUv(new Vector3(150f, 0f, 75f), Vector2.zero, 300f);
            Assert.AreEqual(0.5f, uv.x, 0.0001f);
            Assert.AreEqual(0.25f, uv.y, 0.0001f);
        }

        [TestCase(false, false, -5f, false)]
        [TestCase(true, false, -0.5f, false)]
        [TestCase(true, false, -1f, true)]
        [TestCase(true, true, -0.5f, true)]
        [TestCase(true, true, -0.3f, false)]
        public void DiversGoProneOnlyBelowTheSurface(bool swimming, bool wasDiving, float bodyY, bool expected) =>
            Assert.AreEqual(expected, ReefRescue.Player.SwimController.ComputeDivingState(swimming, wasDiving, bodyY, 0f, 0.75f, 0.45f));

        [Test]
        public void RecoveredHealthCannotPassTheUnplantedCoralLimit()
        {
            var meter = Meter();
            for (var i = 0; i < 4; i++) meter.PlantCoral();
            for (var i = 0; i < 100; i++) meter.RemoveTrash();
            Assert.AreEqual(0.92f, meter.Value, 0.0001f);
            meter.Add(-0.03f);
            meter.RemoveTrash();
            meter.Add(0.03f);
            meter.Add(0.03f);
            Assert.AreEqual(0.92f, meter.Value, 0.0001f);
            Assert.IsFalse(meter.IsHealed);
            meter.PlantCoral();
            Assert.IsTrue(meter.IsHealed);
        }

        [Test]
        public void RockBetweenTheDiverAndTheSpotBlocksPlanting()
        {
            var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                rock.transform.position = new Vector3(0f, 0f, 1.5f);
                Physics.SyncTransforms();
                var spot = new Vector3(0f, 0f, 3f);
                Assert.IsFalse(CoralPlanter.HasLineOfSight(Vector3.zero, spot, 0.35f, Physics.DefaultRaycastLayers));
                rock.transform.position = new Vector3(5f, 0f, 1.5f);
                Physics.SyncTransforms();
                Assert.IsTrue(CoralPlanter.HasLineOfSight(Vector3.zero, spot, 0.35f, Physics.DefaultRaycastLayers));
            }
            finally
            {
                Object.DestroyImmediate(rock);
            }
        }

        [Test]
        public void HealWaveReachesTheFarthestCoral()
        {
            var near = new GameObject("NearCoral");
            var far = new GameObject("FarCoral");
            try
            {
                near.transform.position = new Vector3(4f, 0f, 0f);
                far.transform.position = new Vector3(0f, 0f, 24f);
                var reach = ZoneHealedSequence.ReachToCover(Vector3.zero, new Component[] { near.transform }, new Component[] { far.transform }, 3f);
                Assert.AreEqual(27f, reach, 0.0001f);
                Assert.AreEqual(0f, ZoneHealedSequence.ReachToCover(Vector3.zero, null, new Component[0], 3f));
            }
            finally
            {
                Object.DestroyImmediate(near);
                Object.DestroyImmediate(far);
            }
        }

        [Test]
        public void HealedSequenceStopNowIsSafeWhenNotPlaying()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab"));
            try
            {
                var sequence = instance.GetComponentInChildren<ZoneHealedSequence>(true);
                sequence.Init();
                sequence.StopNow();
                Assert.IsFalse(sequence.IsPlaying);
                Assert.IsFalse(CutsceneState.IsActive);
            }
            finally
            {
                Object.DestroyImmediate(instance);
                CutsceneState.Clear();
            }
        }

        [Test]
        public void EndingBLagoonCanAlwaysBeCleanedBackToFull()
        {
            Assert.That(EndingFlyover.RecoverableHealth(0.55f, 8, 0.03f), Is.EqualTo(0.76f).Within(0.001f));
            Assert.That(EndingFlyover.RecoverableHealth(0.55f, 30, 0.03f), Is.EqualTo(0.55f).Within(0.001f));
        }

        [Test]
        public void EndingHealthChangesTheZoneWithoutHealingItAgain()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab"));
            try
            {
                var zone = instance.GetComponent<ZoneHealth>();
                zone.Init(AssetDatabase.LoadAssetAtPath<ZoneSettings>("Assets/_Game/Reef/Data/SO_ZoneSettings.asset"));
                foreach (var spot in zone.Spots) zone.Plant(spot);
                for (var i = 0; i < 100; i++) zone.OnTrashRemoved(ZoneId.Lagoon);
                Assert.IsTrue(zone.HealedOnce);
                var reported = -1f;
                var healed = 0;
                GameEvents.ZoneHealthChanged += (id, health) => reported = health;
                GameEvents.ZoneHealed += id => healed++;

                zone.ShowEndingHealth(0.55f);
                Assert.AreEqual(0.55f, zone.Value, 0.0001f);
                Assert.AreEqual(0.55f, reported, 0.0001f);
                Assert.AreEqual(0.55f, instance.GetComponentInChildren<CoralHealth>().Health, 0.0001f);

                zone.ShowEndingHealth(1f);
                Assert.AreEqual(1f, zone.Value, 0.0001f);
                Assert.AreEqual(0, healed);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void SoftParticleDotFadesToTheEdge()
        {
            Assert.AreEqual(1f, SoftParticles.Falloff(0f), 0.0001f);
            Assert.AreEqual(0f, SoftParticles.Falloff(1f), 0.0001f);
            Assert.AreEqual(0f, SoftParticles.Falloff(2f), 0.0001f);
            Assert.AreEqual(0.5f, SoftParticles.Falloff(0.5f), 0.0001f);
            Assert.IsNotNull(SoftParticles.Dot);
        }

        [Test]
        public void SeabedMountainAndCoralShadersHaveDepthNormalsPass()
        {
            string[] shaders =
            {
                "Assets/_Game/Reef/Shaders/SeabedBlend.shader",
                "Assets/_Game/Reef/Shaders/CoastalMountain.shader",
                "Assets/_Game/Reef/Shaders/BeachSandSlope.shader",
                "Assets/_Game/Reef/Shaders/CoralBlend.shader",
            };
            foreach (var path in shaders)
            {
                var src = System.IO.File.ReadAllText(path);
                Assert.IsTrue(src.Contains("\"LightMode\" = \"DepthNormals\""), $"{path} must define a DepthNormals pass so URP SSAO populates _CameraDepthTexture");
            }
        }

        [Test]
        public void BeachSandWingsUseSeabedBlendAndCaustics()
        {
            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                foreach (var name in new[] { "BeachSandWing_West", "BeachSandWing_East", "SeabedFlank_West", "SeabedFlank_East" })
                {
                    var go = FindInScene(scene, $"WorldBackdrop/CoastalTownAndHills/{name}");
                    Assert.IsNotNull(go, $"{name} missing in Main.unity");
                    var mr = go.GetComponent<MeshRenderer>();
                    Assert.IsNotNull(mr);
                    Assert.GreaterOrEqual(mr.sharedMaterials.Length, 2, $"{name} should use [M_SeabedBlend, M_Caustics]");
                    Assert.AreEqual("M_SeabedBlend", mr.sharedMaterials[0].name);
                    Assert.AreEqual("M_Caustics", mr.sharedMaterials[1].name);
                }
            }
            finally
            {
                CloseIfOpened(scene, openedByTest);
            }
        }

        [Test]
        public void UnderwaterFogIsMurkierBeforeHealingAndClearsWhenHealed()
        {
            var baseDensity = Underwater.FogDensity(6f);
            var murky = UnderwaterFog.EffectiveDensity(baseDensity, 0f, 1.52f, 0.44f);
            var mid = UnderwaterFog.EffectiveDensity(baseDensity, 0.5f, 1.52f, 0.44f);
            var clear = UnderwaterFog.EffectiveDensity(baseDensity, 1f, 1.52f, 0.44f);
            Assert.Greater(murky, baseDensity);
            Assert.Greater(murky, mid);
            Assert.Less(clear, baseDensity);
            Assert.Less(clear, mid);

            Assert.AreEqual(ZoneId.Lagoon, UnderwaterFog.ResolveZoneAtZ(55f));
            Assert.AreEqual(ZoneId.CoralGarden, UnderwaterFog.ResolveZoneAtZ(145f));
            Assert.AreEqual(ZoneId.DropOff, UnderwaterFog.ResolveZoneAtZ(225f));
        }

        [Test]
        public void KelpAndCoralGrowFromOceanFloorWithColorVariety()
        {
            var kelpFull = new Vector3(1.2f, 4.0f, 1.2f);
            var k0 = ZoneHealedSequence.EvaluateKelpGrowthScale(kelpFull, 0f);
            var kMid = ZoneHealedSequence.EvaluateKelpGrowthScale(kelpFull, 0.4f);
            var k1 = ZoneHealedSequence.EvaluateKelpGrowthScale(kelpFull, 1f);
            Assert.AreEqual(Vector3.zero, k0);
            Assert.Greater(kMid.y / kelpFull.y, kMid.x / kelpFull.x, "Kelp shoots upward smoothly from ocean floor");
            Assert.AreEqual(kelpFull.x, k1.x, 0.001f);
            Assert.AreEqual(kelpFull.y, k1.y, 0.001f);

            var coralRest = new Vector3(4f, -8f, 40f);
            var coralFull = new Vector3(1f, 1.2f, 1f);
            ZoneHealedSequence.EvaluateCoralFloorEmergence(coralFull, coralRest, 0f, 0.55f, out var cs0, out var cp0);
            ZoneHealedSequence.EvaluateCoralFloorEmergence(coralFull, coralRest, 1f, 0.55f, out var cs1, out var cp1);
            Assert.AreEqual(Vector3.zero, cs0);
            Assert.Less(cp0.y, coralRest.y, "Unhealed coral starts tucked below ocean floor");
            Assert.AreEqual(coralRest.y, cp1.y, 0.001f);
            Assert.AreEqual(coralFull.y, cs1.y, 0.001f);

            var floraSet = new HashSet<Color>();
            for (var i = 0; i < 7; i++)
                floraSet.Add(ZoneHealedSequence.EvaluateFloraTint(i, 1f));
            Assert.GreaterOrEqual(floraSet.Count, 5);

            var coralHues = new HashSet<float>();
            for (var i = 0; i < 16; i++)
            {
                CoralHealth.ComputeVarietyTint(new Vector3(i * 3.1f, -8f, 40f + i * 2.3f), out _, out var hue);
                coralHues.Add(hue);
            }
            Assert.GreaterOrEqual(coralHues.Count, 4, "Corals across reef positions should display diverse tropical hues");
        }

        [Test]
        public void HealedGrowthTakesItsTimeAfterTheWaveArrives()
        {
            var start = -1f;
            Assert.AreEqual(0f, ZoneHealedSequence.TimedGrowth(0f, ref start, 2f, 2.4f));
            Assert.AreEqual(-1f, start);
            Assert.AreEqual(0f, ZoneHealedSequence.TimedGrowth(0.2f, ref start, 3f, 2.4f));
            Assert.AreEqual(3f, start);
            Assert.AreEqual(0.5f, ZoneHealedSequence.TimedGrowth(1f, ref start, 4.2f, 2.4f), 0.0001f);
            Assert.AreEqual(1f, ZoneHealedSequence.TimedGrowth(1f, ref start, 9f, 2.4f));
        }

        [Test]
        public void RampsMeetTheSeabedWithoutALipOrCrease()
        {
            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                Physics.SyncTransforms();
                var surfaces = new HashSet<string> { "Slope", "Zone1To2Slope", "Zone2To3DropOff" };
                foreach (var x in new[] { -20f, 0f, 20f })
                {
                    float? previousY = null;
                    float? previousSlope = null;
                    for (var z = 10f; z <= 210f; z += 0.5f)
                    {
                        float? y = null;
                        foreach (var hit in Physics.RaycastAll(new Vector3(x, 20f, z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
                            if ((surfaces.Contains(hit.collider.name) || hit.collider.name.StartsWith("Tile_")) && (!y.HasValue || hit.point.y > y.Value))
                                y = hit.point.y;
                        if (!y.HasValue) { previousY = null; previousSlope = null; continue; }
                        if (previousY.HasValue)
                        {
                            var slope = (y.Value - previousY.Value) / 0.5f;
                            if (previousSlope.HasValue)
                                Assert.Less(Mathf.Abs(slope - previousSlope.Value), 0.35f, $"The seabed bends sharply at x {x}, z {z}");
                            previousSlope = slope;
                        }
                        previousY = y;
                    }
                }
            }
            finally
            {
                CloseIfOpened(scene, openedByTest);
            }
        }

        [Test]
        public void GrowingKelpStartsSmallAndSwaysUntilItSettles()
        {
            var full = new Vector3(1f, 2f, 1f);
            Assert.Less(ZoneHealedSequence.EvaluateKelpGrowthScale(full, 0.1f).y, 0.2f * full.y);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, ZoneHealedSequence.GrowthSway(0.3f, 2)), 1f);
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, ZoneHealedSequence.GrowthSway(1f, 2)), 0.01f);
        }

        [Test]
        public void SkyCloudsAreVariedAndScattered()
        {
            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                var clouds = FindInScene(scene, "WorldBackdrop/SkyClouds").GetComponentsInChildren<CloudDrift>(true);
                var meshes = new HashSet<string>();
                var heights = new List<float>();
                var sizes = new List<float>();
                var speeds = new HashSet<float>();
                foreach (var cloud in clouds)
                {
                    meshes.Add(cloud.GetComponent<MeshFilter>().sharedMesh.name);
                    heights.Add(cloud.transform.position.y);
                    sizes.Add(cloud.transform.localScale.x);
                }
                Assert.GreaterOrEqual(meshes.Count, 5, "Clouds reuse too few shapes");
                Assert.Greater(heights.Max() - heights.Min(), 25f, "Clouds all sit at the same height");
                Assert.Greater(sizes.Max() / sizes.Min(), 2f, "Clouds are all the same size");
                var nearest = clouds.Select(a => clouds.Where(b => b != a).Min(b => Vector2.Distance(new Vector2(a.transform.position.x, a.transform.position.z), new Vector2(b.transform.position.x, b.transform.position.z)))).ToList();
                Assert.Greater(nearest.Max() - nearest.Min(), 40f, "Clouds are evenly spaced like a grid");
            }
            finally
            {
                CloseIfOpened(scene, openedByTest);
            }
        }

        [Test]
        public void PlantedCoralGrowsFromASeedWithASoftOvershoot()
        {
            Assert.AreEqual(0.25f, PlantingSpot.GrowScale(0f), 1e-4f);
            Assert.AreEqual(1f, PlantingSpot.GrowScale(1f), 1e-4f);
            var peak = 0f;
            for (var g = 0f; g <= 1f; g += 0.05f) peak = Mathf.Max(peak, PlantingSpot.GrowScale(g));
            Assert.Greater(peak, 1.02f);
            Assert.Less(peak, 1.2f);
        }

        [Test]
        public void HealCutsceneOnlyGrowsWhatTheCameraSees()
        {
            Assert.IsTrue(ZoneHealedSequence.IsInView(new Vector3(0.5f, 0.5f, 5f)));
            Assert.IsFalse(ZoneHealedSequence.IsInView(new Vector3(1.4f, 0.5f, 5f)));
            Assert.IsFalse(ZoneHealedSequence.IsInView(new Vector3(0.5f, 0.5f, -2f)));
        }

        [Test]
        public void EachZoneHealsOnItsLastPieceOfTrashSoNoneIsLeftBehind()
        {
            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                var trash = new List<ReefRescue.TrashBeach.TrashItem>();
                foreach (var root in scene.GetRootGameObjects())
                    trash.AddRange(root.GetComponentsInChildren<ReefRescue.TrashBeach.TrashItem>(false)
                        .Where(t => !t.transform.parent || (t.transform.parent.name != "DrainSetbackTrash" && t.transform.parent.name != "EndingB_DriftTrash")));
                foreach (var root in scene.GetRootGameObjects())
                foreach (var zone in root.GetComponentsInChildren<ZoneHealth>(true))
                {
                    zone.Init(zone.Settings);
                    var inZone = trash.Count(t => t.Zone == zone.Zone);
                    Assert.AreEqual(zone.TrashRequiredToHeal, inZone, $"{zone.Zone} should hold exactly the trash it needs to heal");
                    var meter = new ZoneHealthMeter(zone.Settings.TrashGain, zone.Settings.PlantGain, zone.TotalPlantSpots);
                    for (var i = 0; i < zone.TotalPlantSpots; i++) meter.PlantCoral();
                    for (var i = 0; i < inZone - 1; i++) meter.RemoveTrash();
                    Assert.IsFalse(meter.IsHealed, $"{zone.Zone} heals before its last piece");
                    meter.RemoveTrash();
                    Assert.IsTrue(meter.IsHealed, $"{zone.Zone} does not heal on its last piece");
                }
            }
            finally
            {
                CloseIfOpened(scene, openedByTest);
            }
        }

        [Test]
        public void StormTrashBringsTheLagoonBackToFullOnTheLastPiece()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ZoneSettings>("Assets/_Game/Reef/Data/SO_ZoneSettings.asset");
            var tuning = AssetDatabase.LoadAssetAtPath<StoryTuning>("Assets/_Game/Story/Data/SO_StoryTuning.asset");
            var meter = new ZoneHealthMeter(settings.TrashGain, settings.PlantGain, 0);
            meter.Restore(1f);
            meter.Add(tuning.RainZone1HealthDrop);
            for (var i = 0; i < 9; i++) meter.RemoveTrash();
            Assert.IsFalse(meter.IsHealed, "The lagoon is full again before the last storm piece");
            meter.RemoveTrash();
            Assert.IsTrue(meter.IsHealed, "The lagoon is not full after the last storm piece");
        }

        [Test]
        public void OuterSeabedIsDecoratedAndKeepsClearOfTrashAndPlantingSpots()
        {
            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                var avoid = new List<Vector3>();
                foreach (var root in scene.GetRootGameObjects())
                {
                    avoid.AddRange(root.GetComponentsInChildren<ReefRescue.TrashBeach.TrashItem>(true).Select(t => t.transform.position));
                    avoid.AddRange(root.GetComponentsInChildren<PlantingSpot>(true).Select(t => t.transform.position));
                }
                foreach (var root in scene.GetRootGameObjects())
                foreach (var zone in root.GetComponentsInChildren<ZoneHealth>(true))
                {
                    var outer = zone.transform.Find("OuterSeabed");
                    Assert.IsNotNull(outer, $"{zone.Zone} has no outer seabed decoration");
                    Assert.Greater(outer.childCount, 100, $"{zone.Zone} outer seabed is too bare");
                    var kinds = new HashSet<string>();
                    foreach (Transform piece in outer)
                    {
                        kinds.Add(piece.name.Substring(0, piece.name.LastIndexOf('_')));
                        foreach (var spot in avoid)
                            Assert.Greater((spot - piece.position).sqrMagnitude, 1.0f, $"{piece.name} sits on a trash item or planting spot");
                    }
                    Assert.GreaterOrEqual(kinds.Count, 6, $"{zone.Zone} outer seabed needs coral, kelp, sea grass and rocks");
                }
            }
            finally
            {
                CloseIfOpened(scene, openedByTest);
            }
        }

        [Test]
        public void SeabedCarriesOnPastTheBoundsUnderTheWater()
        {
            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                var surround = FindInScene(scene, "WorldBackdrop/SeabedSurround");
                Assert.IsNotNull(surround, "The seabed beyond the bounds is missing");
                var mesh = surround.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsNotNull(mesh);
                Assert.LessOrEqual(mesh.bounds.min.x, -250f);
                Assert.GreaterOrEqual(mesh.bounds.max.x, 250f);
                Assert.GreaterOrEqual(mesh.bounds.max.z, 450f);
                Assert.Less(mesh.bounds.max.y, -0.2f, "The surrounding seabed must stay under the water");
                Assert.Greater(surround.transform.Find("SurroundDecor").childCount, 200, "The seabed beyond the bounds should be decorated near the play area");
                foreach (var v in mesh.vertices)
                {
                    var side = Mathf.Abs(v.x) > 74f && Mathf.Abs(v.x) < 80f && v.z > 30f && v.z < 260f;
                    var end = v.z > 318f && v.z < 324f && Mathf.Abs(v.x) < 40f;
                    if (side || end) Assert.Greater(v.y, -5f, $"The sand bank has a gap at {v}, the open sea shows through");
                }
            }
            finally
            {
                CloseIfOpened(scene, openedByTest);
            }
        }

        [Test]
        public void SurroundingSeabedBlendsWithTheFloor()
        {
            var (scene, openedByTest) = OpenMainAdditive();
            try
            {
                foreach (var flank in new[] { "SeabedFlank_West", "SeabedFlank_East" })
                {
                    var go = FindInScene(scene, "WorldBackdrop/CoastalTownAndHills/" + flank);
                    if (go) Assert.IsFalse(go.GetComponent<MeshRenderer>().enabled, flank + " should be hidden so it cannot step against the slopes");
                }
                var surround = FindInScene(scene, "WorldBackdrop/SeabedSurround").GetComponent<MeshRenderer>();
                var slope = FindInScene(scene, "Zone1To2Slope").GetComponent<MeshRenderer>();
                CollectionAssert.AreEqual(slope.sharedMaterials.Select(m => m.name).ToArray(), surround.sharedMaterials.Select(m => m.name).ToArray(), "The surround should use the same sand and caustics as the slopes");
                foreach (var root in scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("HeadlandMountain") || r.name.StartsWith("HorizonIsland"))
                        Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, r.shadowCastingMode, r.name + " casts long shadows over the seabed");
            }
            finally
            {
                CloseIfOpened(scene, openedByTest);
            }
        }

        [Test]
        public void SeabedRampsUpToTheSeaMountainsAndKeepsGameplayClear()
        {
            var (scene, openedByTest) = OpenMainAdditive();
            MeshCollider ground = null;
            try
            {
                Assert.IsNull(FindInScene(scene, "WorldBackdrop/MountainBases"), "The old mountain base walls should be gone");
                var surround = FindInScene(scene, "WorldBackdrop/SeabedSurround");
                var mesh = surround.GetComponent<MeshFilter>().sharedMesh;
                ground = surround.AddComponent<MeshCollider>();
                ground.sharedMesh = mesh;
                Physics.SyncTransforms();
                var vertices = mesh.vertices;
                foreach (var root in scene.GetRootGameObjects())
                {
                    var points = root.GetComponentsInChildren<ReefRescue.TrashBeach.TrashItem>(true).Select(t => t.transform.position)
                        .Concat(root.GetComponentsInChildren<PlantingSpot>(true).Select(t => t.transform.position));
                    foreach (var p in points)
                        if (ground.Raycast(new Ray(new Vector3(p.x, 5f, p.z), Vector3.down), out var hit, 60f))
                            Assert.Less(hit.point.y, p.y + 0.3f, $"The seabed ramp covers something at {p}");
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (!r.sharedMaterial || r.sharedMaterial.name != "M_PelangiMountain" || r.bounds.min.y > 0.5f || r.bounds.max.z < -20f) continue;
                        var b = r.bounds;
                        var top = vertices.Where(v => v.x > b.min.x - 4f && v.x < b.max.x + 4f && v.z > b.min.z - 4f && v.z < b.max.z + 4f).Max(v => v.y);
                        Assert.Greater(top, -1.2f, r.name + " has no seabed ramp reaching up to its foot");
                    }
                }
            }
            finally
            {
                if (ground) Object.DestroyImmediate(ground);
                CloseIfOpened(scene, openedByTest);
            }
        }
    }
}
