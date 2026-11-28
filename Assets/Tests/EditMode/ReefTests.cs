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

        static float AppliedHealth(Renderer renderer)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            return block.GetFloat("_Health");
        }
    }
}
