using NUnit.Framework;
using ReefRescue.TrashBeach;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class TrashBeachTests
    {
        TrashType bottle;

        [SetUp]
        public void CreateType() => bottle = ScriptableObject.CreateInstance<TrashType>();

        [TearDown]
        public void DestroyType() => Object.DestroyImmediate(bottle);

        [Test]
        public void BagAcceptsItemsUpToCapacity()
        {
            var bag = new Bag(2);
            Assert.IsTrue(bag.TryAdd(bottle));
            Assert.IsTrue(bag.TryAdd(bottle));
            Assert.IsTrue(bag.IsFull);
            Assert.IsFalse(bag.TryAdd(bottle));
            Assert.AreEqual(2, bag.Count);
        }

        [Test]
        public void BagRejectsMissingType()
        {
            var bag = new Bag(3);
            Assert.IsFalse(bag.TryAdd(null));
            Assert.AreEqual(0, bag.Count);
        }

        [TestCase(0, 1)]
        [TestCase(-4, 1)]
        [TestCase(8, 8)]
        public void BagCapacityIsAtLeastOne(int capacity, int expected) => Assert.AreEqual(expected, new Bag(capacity).Capacity);

        [Test]
        public void BiggerCapacityMakesRoomAgain()
        {
            var bag = new Bag(1);
            bag.TryAdd(bottle);
            bag.SetCapacity(2);
            Assert.IsFalse(bag.IsFull);
            Assert.IsTrue(bag.TryAdd(bottle));
        }

        [Test]
        public void SmallerCapacityKeepsItemsButIsFull()
        {
            var bag = new Bag(3);
            bag.TryAdd(bottle);
            bag.TryAdd(bottle);
            bag.SetCapacity(1);
            Assert.AreEqual(2, bag.Count);
            Assert.IsTrue(bag.IsFull);
        }

        [Test]
        public void TakeAllEmptiesTheBag()
        {
            var bag = new Bag(3);
            bag.TryAdd(bottle);
            bag.TryAdd(bottle);
            var taken = bag.TakeAll();
            Assert.AreEqual(2, taken.Count);
            Assert.AreEqual(0, bag.Count);
        }

        [Test]
        public void PickupNeedsTrashInReachAndInView()
        {
            Assert.IsTrue(TrashCollector.CanReach(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 2f), 2.5f, 30f));
            Assert.IsFalse(TrashCollector.CanReach(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 3f), 2.5f, 30f));
            Assert.IsFalse(TrashCollector.CanReach(Vector3.zero, Vector3.forward, new Vector3(2f, 0f, 0.5f), 2.5f, 30f));
        }

        [Test]
        public void SpilledTrashScattersWithinTheRadius()
        {
            const int count = 6;
            for (var i = 0; i < count; i++)
            {
                var offset = SpillSettings.ScatterOffset(i, count, 1.2f);
                Assert.LessOrEqual(offset.magnitude, 1.2f + 0.0001f);
                Assert.AreEqual(0f, offset.y);
                for (var j = 0; j < i; j++)
                    Assert.Greater(Vector3.Distance(offset, SpillSettings.ScatterOffset(j, count, 1.2f)), 0.1f);
            }
        }

        [Test]
        public void ASingleSpilledItemLandsWhereYouBlackedOut() => Assert.AreEqual(Vector3.zero, SpillSettings.ScatterOffset(0, 1, 1.2f));

        [Test]
        public void EveryCommonTrashTypeCanSpill()
        {
            var spill = UnityEditor.AssetDatabase.LoadAssetAtPath<SpillSettings>("Assets/_Game/TrashBeach/Data/SO_Spill.asset");
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:TrashType", new[] { "Assets/_Game/TrashBeach/Data" }))
            {
                var type = UnityEditor.AssetDatabase.LoadAssetAtPath<TrashType>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                var prefab = spill.PrefabFor(type);
                Assert.IsNotNull(prefab, type.name);
                Assert.AreSame(type, prefab.Type);
            }
        }

        [Test]
        public void NothingSpillsForAMissingType() => Assert.IsNull(ScriptableObject.CreateInstance<SpillSettings>().PrefabFor(null));
    }
}
