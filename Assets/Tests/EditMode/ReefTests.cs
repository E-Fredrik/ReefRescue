using NUnit.Framework;
using ReefRescue.Reef;
using UnityEditor;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class ReefTests
    {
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
