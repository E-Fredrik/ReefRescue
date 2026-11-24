using NUnit.Framework;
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

        static float AppliedHealth(Renderer renderer)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            return block.GetFloat("_Health");
        }
    }
}
