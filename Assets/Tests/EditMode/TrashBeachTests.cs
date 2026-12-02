using System.Linq;
using NUnit.Framework;
using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Reef;
using ReefRescue.TrashBeach;
using UnityEditor;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class TrashBeachTests
    {
        TrashType bottle;

        [SetUp]
        public void CreateType() => bottle = ScriptableObject.CreateInstance<TrashType>();

        [TearDown]
        public void DestroyType()
        {
            if (bottle) Object.DestroyImmediate(bottle);
            ModalUiCoordinator.Clear();
            PromptCoordinator.ClearAll();
            GameEvents.ClearListeners();
        }

        static (UnityEngine.SceneManagement.Scene scene, bool openedByTest) OpenMainSceneAdditive()
        {
            var existing = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main.unity");
            if (existing.IsValid() && existing.isLoaded)
                return (existing, false);
            return (UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/Main.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive), true);
        }

        static void CloseIfOpenedByTest(UnityEngine.SceneManagement.Scene scene, bool openedByTest)
        {
            if (openedByTest && scene.IsValid() && scene.isLoaded)
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
        }

        static GameObject FindInScene(UnityEngine.SceneManagement.Scene scene, string path)
        {
            if (!scene.IsValid() || string.IsNullOrEmpty(path)) return null;
            var parts = path.Split('/');
            foreach (var root in scene.GetRootGameObjects())
            {
                if (parts.Length == 1)
                {
                    if (root.name == parts[0]) return root;
                    foreach (var tf in root.GetComponentsInChildren<Transform>(true))
                        if (tf.name == parts[0] && tf.gameObject.activeInHierarchy) return tf.gameObject;
                    continue;
                }
                if (root.name != parts[0]) continue;
                Transform cur = root.transform;
                for (var i = 1; i < parts.Length && cur != null; i++)
                    cur = cur.Find(parts[i]);
                if (cur) return cur.gameObject;
            }
            return null;
        }

        static System.Collections.Generic.List<T> FindAllInScene<T>(UnityEngine.SceneManagement.Scene scene) where T : Component
        {
            var list = new System.Collections.Generic.List<T>();
            if (!scene.IsValid()) return list;
            foreach (var root in scene.GetRootGameObjects())
                list.AddRange(root.GetComponentsInChildren<T>(true));
            return list;
        }

        static T FindFirstInScene<T>(UnityEngine.SceneManagement.Scene scene) where T : Component
        {
            if (!scene.IsValid()) return null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found) return found;
            }
            return null;
        }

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

        static SortingSettings Sorting =>
            AssetDatabase.LoadAssetAtPath<SortingSettings>("Assets/_Game/TrashBeach/Data/SO_Sorting.asset");

        static TrashType MakeType(BinType bin, int value)
        {
            var type = ScriptableObject.CreateInstance<TrashType>();
            var data = new SerializedObject(type);
            data.FindProperty("bin").enumValueIndex = (int)bin;
            data.FindProperty("value").intValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
            return type;
        }

        [Test]
        public void WalletAddsAndChargesMoney()
        {
            var owner = new GameObject("Wallet");
            try
            {
                var wallet = owner.AddComponent<Wallet>();
                wallet.Add(10);
                Assert.AreEqual(4, wallet.Charge(4));
                Assert.AreEqual(6, wallet.Balance);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void WalletNeverGoesBelowZero()
        {
            var owner = new GameObject("Wallet");
            try
            {
                var wallet = owner.AddComponent<Wallet>();
                wallet.Add(5);
                Assert.AreEqual(5, wallet.Charge(20));
                Assert.AreEqual(0, wallet.Balance);
                Assert.AreEqual(0, wallet.Charge(3));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void WalletIgnoresNegativeAmounts()
        {
            var owner = new GameObject("Wallet");
            try
            {
                var wallet = owner.AddComponent<Wallet>();
                wallet.Add(5);
                wallet.Add(-3);
                Assert.AreEqual(0, wallet.Charge(-2));
                Assert.AreEqual(5, wallet.Balance);
                Assert.IsTrue(wallet.CanAfford(5));
                Assert.IsFalse(wallet.CanAfford(6));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void CorrectBinPaysPricePlusBonus()
        {
            var can = MakeType(BinType.Metal, 6);
            try
            {
                var bag = new Bag(3);
                bag.TryAdd(can);
                var outcome = Sorting.Sort(bag, BinType.Metal);
                Assert.IsTrue(outcome.Correct);
                Assert.AreEqual(6 + Sorting.CorrectBonus, outcome.Pay);
                Assert.AreEqual(0, bag.Count);
            }
            finally
            {
                Object.DestroyImmediate(can);
            }
        }

        [Test]
        public void ClinicSeatCannotBeUsedThroughAWall()
        {
            var seatGo = new GameObject("Seat");
            var wall = new GameObject("Wall");
            try
            {
                seatGo.transform.position = new Vector3(0f, 500f, 0f);
                var seat = seatGo.AddComponent<LifeguardChair>();
                seat.ConfigureCustomSeat(Vector3.zero, Vector3.left, Vector3.left, "Sit", 0.76f, 2.3f, 95f, false, true);
                var eye = seatGo.transform.position + new Vector3(2f, 1f, 0f);
                Physics.SyncTransforms();
                Assert.IsTrue(seat.HasClearView(eye));

                wall.transform.position = seatGo.transform.position + new Vector3(1f, 1f, 0f);
                wall.AddComponent<BoxCollider>().size = new Vector3(0.2f, 4f, 4f);
                Physics.SyncTransforms();
                Assert.IsFalse(seat.HasClearView(eye));
            }
            finally
            {
                Object.DestroyImmediate(seatGo);
                Object.DestroyImmediate(wall);
            }
        }

        [Test]
        public void WrongBinPaysHalfPriceWithoutBonus()
        {
            var can = MakeType(BinType.Metal, 6);
            try
            {
                var bag = new Bag(3);
                bag.TryAdd(can);
                var outcome = Sorting.Sort(bag, BinType.Plastic);
                Assert.IsFalse(outcome.Correct);
                Assert.AreEqual(3, outcome.Pay, "A wrong bin pays half so sorting right is clearly worth it");
                Assert.AreEqual(0, outcome.Bonus);
            }
            finally
            {
                Object.DestroyImmediate(can);
            }
        }

        [Test]
        public void SortingTakesTheFirstItemInTheBag()
        {
            var can = MakeType(BinType.Metal, 6);
            var bottle = MakeType(BinType.Plastic, 5);
            try
            {
                var bag = new Bag(3);
                bag.TryAdd(can);
                bag.TryAdd(bottle);
                Assert.AreSame(can, Sorting.Sort(bag, BinType.Metal).Item);
                Assert.AreSame(bottle, bag.Items[0]);
            }
            finally
            {
                Object.DestroyImmediate(can);
                Object.DestroyImmediate(bottle);
            }
        }

        [Test]
        public void SortingAnEmptyBagDoesNothing()
        {
            var outcome = Sorting.Sort(new Bag(3), BinType.Glass);
            Assert.IsNull(outcome.Item);
            Assert.AreEqual(0, outcome.Pay);
        }

        [Test]
        public void QuickDumpPaysHalfAndEmptiesTheBag()
        {
            var can = MakeType(BinType.Metal, 6);
            var bottle = MakeType(BinType.Plastic, 5);
            try
            {
                var bag = new Bag(3);
                bag.TryAdd(can);
                bag.TryAdd(bottle);
                Assert.AreEqual(5, Sorting.Dump(bag));
                Assert.AreEqual(0, bag.Count);
                Assert.AreEqual(0, Sorting.Dump(bag));
            }
            finally
            {
                Object.DestroyImmediate(can);
                Object.DestroyImmediate(bottle);
            }
        }

        [Test]
        public void EveryBinHasALabelIconAndSourcedFact()
        {
            foreach (BinType bin in System.Enum.GetValues(typeof(BinType)))
            {
                var info = Sorting.Bin(bin);
                Assert.IsNotNull(info, bin.ToString());
                Assert.IsNotEmpty(info.Label);
                Assert.IsNotNull(info.Icon, bin.ToString());
                Assert.IsNotEmpty(info.Fact);
                StringAssert.StartsWith("https://", info.FactSource);
            }
        }

        [Test]
        public void EveryCommonTrashTypeHasAnIcon()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:TrashType", new[] { "Assets/_Game/TrashBeach/Data" }))
            {
                var type = AssetDatabase.LoadAssetAtPath<TrashType>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(type.Icon, type.name);
            }
        }

        [Test]
        public void StationPromptTellsYouWhenTheBagIsEmpty()
        {
            Assert.AreNotEqual(Sorting.Prompt(StationKind.Recycling, false), Sorting.Prompt(StationKind.Recycling, true));
            Assert.AreNotEqual(Sorting.Prompt(StationKind.Recycling, false), Sorting.Prompt(StationKind.Barge, false));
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
        public void NothingSpillsForAMissingType()
        {
            var spill = ScriptableObject.CreateInstance<SpillSettings>();
            try
            {
                Assert.IsNull(spill.PrefabFor(null));
            }
            finally
            {
                Object.DestroyImmediate(spill);
            }
        }

        [Test]
        public void UpgradeCostsRunOutAtMaxLevel()
        {
            var fins = new ShopUpgrade(UpgradeKind.Fins, "Fins", new[] { 1f, 1.2f, 1.4f }, new[] { 70, 150 });
            Assert.AreEqual(2, fins.MaxLevel);
            Assert.AreEqual(70, fins.Cost(0));
            Assert.AreEqual(150, fins.Cost(1));
            Assert.IsTrue(fins.IsMaxed(2));
            Assert.AreEqual(0, fins.Cost(2));
            Assert.AreEqual(1.4f, fins.Value(9));
        }

        [Test]
        public void ArmourStatReadsNotOwnedBeforePurchase()
        {
            var armour = new ShopUpgrade(UpgradeKind.Armor, "Dive armour", new[] { 0f, 60f }, new[] { 100 });
            Assert.AreEqual("Not owned", armour.Stat(0));
            var tank = new ShopUpgrade(UpgradeKind.Tank, "Tank", new[] { 60f, 75f }, new[] { 80 });
            Assert.AreEqual("60", tank.Stat(0));
        }

        [Test]
        public void OldSaveThatOwnsTheNetCutterKeepsIt()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ShopSettings>("Assets/_Game/TrashBeach/Data/SO_Shop.asset");
            var go = new GameObject("NetCutterRestore");
            go.SetActive(false);
            try
            {
                var tools = go.AddComponent<DiverTools>();
                var shop = go.AddComponent<Shop>();
                shop.Init(settings, go.AddComponent<Wallet>());
                shop.AttachPlayerGear(tools, null, null);
                shop.RestoreLevel(UpgradeKind.NetCutter, 0);
                Assert.IsFalse(tools.Has(ToolKind.NetCutter));
                shop.RestoreLevel(UpgradeKind.NetCutter, 1);
                Assert.IsTrue(tools.Has(ToolKind.NetCutter));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void WrongBinResultNamesTheRightBin()
        {
            StringAssert.Contains("PLASTIC", Sorting.WrongDetail("Ghost net", Sorting.Bin(BinType.Plastic).Label));
            Assert.AreNotEqual("Try the other bin", Sorting.WrongTitle);
        }

        [Test]
        public void GhostNetAndFishingLineSortAsPlastic()
        {
            foreach (var name in new[] { "GhostNet", "FishingLine" })
            {
                var type = AssetDatabase.LoadAssetAtPath<TrashType>($"Assets/_Game/TrashBeach/Data/SO_TrashType_{name}.asset");
                Assert.AreEqual(BinType.Plastic, type.Bin, name);
            }
        }

        [Test]
        public void SpeedboatAlwaysOffersAnOpenDestinationOnceUnlocked()
        {
            foreach (var chapter in new[] { ReefRescue.Story.StoryChapter.Chapter2_WhereItComesFrom, ReefRescue.Story.StoryChapter.Chapter3_TheGhostNet })
            {
                var gate = SpeedboatFerry.IsUnlocked(chapter, false, false);
                Assert.IsTrue(gate);
                Assert.IsTrue(SpeedboatSettings.IsDestinationUnlocked(ZoneId.CoralGarden, gate, false));
            }
        }

        [Test]
        public void CounterStoolYieldsWhenThePlayerLooksAtAPerson()
        {
            var eye = new Vector3(0f, 1.6f, 0f);
            var seat = new Vector3(0.3f, 0.8f, 1.6f);
            var person = new Vector3(0f, 1.65f, 3f);
            Assert.IsTrue(LifeguardChair.PersonWinsOverSeat(eye, (person - eye).normalized, seat, person, 6f, 40f, 10f));
            Assert.IsFalse(LifeguardChair.PersonWinsOverSeat(eye, (seat - eye).normalized, seat, person, 6f, 40f, 10f));
            Assert.IsFalse(LifeguardChair.PersonWinsOverSeat(eye, Vector3.forward, seat, new Vector3(0f, 1.65f, 9f), 6f, 40f, 10f));
        }

        [TestCase(0, 100, PurchaseState.Ready)]
        [TestCase(0, 79, PurchaseState.TooPoor)]
        [TestCase(1, 1000, PurchaseState.Maxed)]
        public void ShopCheckSaysWhyABuyIsBlocked(int level, int balance, PurchaseState expected)
        {
            var tank = new ShopUpgrade(UpgradeKind.Tank, "Tank", new[] { 60f, 75f }, new[] { 80 });
            Assert.AreEqual(expected, ShopSettings.Check(tank, level, balance));
        }

        [Test]
        public void ShortfallIsWhatIsMissingAndNeverNegative()
        {
            var tank = new ShopUpgrade(UpgradeKind.Tank, "Tank", new[] { 60f, 75f }, new[] { 80 });
            Assert.AreEqual(15, ShopSettings.Shortfall(tank, 0, 65));
            Assert.AreEqual(0, ShopSettings.Shortfall(tank, 0, 500));
        }

        [Test]
        public void CheckingAnyUpgradeNeverThrows()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ShopSettings>("Assets/_Game/TrashBeach/Data/SO_Shop.asset");
            var go = new GameObject("Shop");
            try
            {
                var shop = go.AddComponent<Shop>();
                shop.Init(settings, go.AddComponent<Wallet>());
                foreach (UpgradeKind kind in System.Enum.GetValues(typeof(UpgradeKind)))
                    Assert.DoesNotThrow(() => shop.Check(kind), kind + " should be safe to check even when the shop does not sell it");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void BuyingChargesTheWalletAndRaisesTheLevelOnlyWhenAffordable()
        {
            var settings = ScriptableObject.CreateInstance<ShopSettings>();
            var go = new GameObject("Shop");
            try
            {
                var wallet = go.AddComponent<Wallet>();
                var shop = go.AddComponent<Shop>();
                shop.Init(settings, wallet);
                var upgraded = 0;
                shop.Upgraded += kind => upgraded++;
                var cost = settings.Upgrade(UpgradeKind.Bag).Cost(0);

                Assert.AreEqual(PurchaseState.TooPoor, shop.TryBuy(UpgradeKind.Bag));
                Assert.AreEqual(0, shop.Level(UpgradeKind.Bag));

                wallet.Add(cost + 5);
                Assert.AreEqual(PurchaseState.Ready, shop.TryBuy(UpgradeKind.Bag));
                Assert.AreEqual(1, shop.Level(UpgradeKind.Bag));
                Assert.AreEqual(5, wallet.Balance);
                Assert.AreEqual(1, upgraded);
                Assert.AreEqual(0, shop.Level(UpgradeKind.Tank));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void DefaultShopStartsAtTheGameBaseValues()
        {
            var settings = ScriptableObject.CreateInstance<ShopSettings>();
            var bag = ScriptableObject.CreateInstance<BagSettings>();
            try
            {
                Assert.AreEqual(bag.StartCapacity, Mathf.RoundToInt(settings.Upgrade(UpgradeKind.Bag).Value(0)));
                Assert.AreEqual(1f, settings.Upgrade(UpgradeKind.Fins).Value(0));
            }
            finally
            {
                Object.DestroyImmediate(settings);
                Object.DestroyImmediate(bag);
            }
        }

        [TestCase(Rarity.Common, 5)]
        [TestCase(Rarity.Uncommon, 15)]
        [TestCase(Rarity.Rare, 40)]
        [TestCase(Rarity.Legendary, 100)]
        public void DiscoveryBonusGrowsWithRarity(Rarity rarity, int expected)
        {
            var settings = ScriptableObject.CreateInstance<TrashLogSettings>();
            try
            {
                Assert.AreEqual(expected, settings.Bonus(rarity));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void FirstDiscoveryPaysOnceAndIsRemembered()
        {
            var settings = ScriptableObject.CreateInstance<TrashLogSettings>();
            var go = new GameObject("Log");
            try
            {
                var wallet = go.AddComponent<Wallet>();
                var log = go.AddComponent<TrashLog>();
                log.Init(settings, wallet);
                var events = 0;
                log.Discovered += (type, bonus) => events++;

                Assert.IsFalse(log.IsFound(bottle));
                Assert.AreEqual(5, log.Record(bottle));
                Assert.AreEqual(0, log.Record(bottle));
                Assert.AreEqual(0, log.Record(null));
                Assert.IsTrue(log.IsFound(bottle));
                Assert.AreEqual(1, log.FoundCount);
                Assert.AreEqual(5, wallet.Balance);
                Assert.AreEqual(1, events);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void FoundSourcesListEachSourceOnceAndOnlyForFoundTrash()
        {
            var go = new GameObject("Log");
            var cup = ScriptableObject.CreateInstance<TrashType>();
            var net = ScriptableObject.CreateInstance<TrashType>();
            try
            {
                var log = go.AddComponent<TrashLog>();
                var so = new SerializedObject(net);
                so.FindProperty("source").enumValueIndex = (int)TrashSource.FishingBoats;
                so.ApplyModifiedPropertiesWithoutUndo();

                CollectionAssert.IsEmpty(log.GetFoundSources());
                log.Record(cup);
                log.Record(bottle);
                CollectionAssert.AreEquivalent(new[] { TrashSource.SarisShack }, log.GetFoundSources());
                log.Record(net);
                CollectionAssert.AreEquivalent(new[] { TrashSource.SarisShack, TrashSource.FishingBoats }, log.GetFoundSources());
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(cup);
                Object.DestroyImmediate(net);
            }
        }

        [Test]
        public void SourceAndRarityNamesAreReadable()
        {
            var settings = ScriptableObject.CreateInstance<TrashLogSettings>();
            try
            {
                Assert.AreEqual("Sari's Shack", settings.SourceName(TrashSource.SarisShack));
                Assert.AreEqual("The storm drain", settings.SourceName(TrashSource.StormDrain));
                Assert.AreEqual("Uncommon", settings.RarityName(Rarity.Uncommon));
                Assert.AreEqual("7 / 15 found", settings.FoundCount(7, 15));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void AllFifteenTrashTypesAreInTrashLogWithIconsSilhouettesAndSources()
        {
            var logSettings = AssetDatabase.LoadAssetAtPath<TrashLogSettings>("Assets/_Game/TrashBeach/Data/SO_TrashLog.asset");
            Assert.IsNotNull(logSettings);
            Assert.AreEqual(15, logSettings.Types.Count);

            var rarities = new System.Collections.Generic.HashSet<Rarity>();
            var sources = new System.Collections.Generic.HashSet<TrashSource>();
            foreach (var guid in AssetDatabase.FindAssets("t:TrashType", new[] { "Assets/_Game/TrashBeach/Data" }))
            {
                var type = AssetDatabase.LoadAssetAtPath<TrashType>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(type);
                Assert.Contains(type, (System.Collections.ICollection)logSettings.Types, type.name);
                Assert.IsNotNull(type.Icon, type.name);
                Assert.IsNotNull(type.Silhouette, type.name);
                Assert.IsNotEmpty(type.DisplayName, type.name);
                Assert.IsNotEmpty(type.SourceNote, type.name);
                rarities.Add(type.Rarity);
                sources.Add(type.Source);
            }
            Assert.AreEqual(4, rarities.Count);
            Assert.AreEqual(4, sources.Count);
        }

        [Test]
        public void LifeguardTowerModelGeneratesSolidColliders()
        {
            var tower = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Models/SM_LifeguardTower.fbx");
            Assert.IsNotNull(tower);
            var colliders = tower.GetComponentsInChildren<Collider>(true);
            Assert.IsNotEmpty(colliders);
            var hasSolid = false;
            foreach (var col in colliders)
                if (col && !col.isTrigger) hasSolid = true;
            Assert.IsTrue(hasSolid);
        }

        [Test]
        public void DockPrefabHasWalkableRampFromSandToDeck()
        {
            var dock = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Prefabs/P_Dock.prefab");
            Assert.IsNotNull(dock);
            var steps = dock.transform.Find("DockSteps");
            Assert.IsNotNull(steps);
            var ramp = steps.Find("RampDeck/DockRampCollider");
            Assert.IsNotNull(ramp);
            var box = ramp.GetComponent<BoxCollider>();
            Assert.IsNotNull(box);
            Assert.IsFalse(box.isTrigger);
            Assert.GreaterOrEqual(box.size.x, 3.9f);

            var slope = Vector3.Angle(ramp.up, Vector3.up);
            Assert.Greater(slope, 5f);
            Assert.LessOrEqual(slope, 25f);

            var invRoot = dock.transform.worldToLocalMatrix;
            var lowEnd = invRoot.MultiplyPoint3x4(ramp.TransformPoint(box.center + new Vector3(0f, box.size.y * 0.5f, -box.size.z * 0.5f)));
            var highEnd = invRoot.MultiplyPoint3x4(ramp.TransformPoint(box.center + new Vector3(0f, box.size.y * 0.5f, box.size.z * 0.5f)));
            Assert.Less(lowEnd.z, -12f);
            Assert.LessOrEqual(lowEnd.y, -0.65f);
            Assert.GreaterOrEqual(highEnd.z, -10.1f);
            Assert.GreaterOrEqual(highEnd.y, -0.05f);

            var dockTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/TrashBeach/Textures/T_TrashBeachSurface_BaseColor.png");
            Assert.IsNotNull(dockTexture);
            var renderers = steps.GetComponentsInChildren<MeshRenderer>(true);
            Assert.IsNotEmpty(renderers);
            foreach (var r in renderers)
            {
                Assert.IsNotNull(r.sharedMaterial, r.name);
                Assert.AreSame(dockTexture, r.sharedMaterial.mainTexture, r.name);
            }
        }

        [Test]
        public void TrashHighlightPulsesAndBrightensWhenFocused()
        {
            for (var i = 0; i < 8; i++)
            {
                var intensity = TrashHighlight.ComputeIntensity(i * 0.45f, i * 1.1f, false);
                Assert.GreaterOrEqual(intensity, 0.45f - 0.0001f);
                Assert.LessOrEqual(intensity, 1.05f + 0.0001f);
            }
            Assert.AreEqual(1.9f, TrashHighlight.ComputeIntensity(0f, 0f, true), 0.0001f);

            var colors = new System.Collections.Generic.HashSet<Color>();
            foreach (Rarity r in System.Enum.GetValues(typeof(Rarity)))
                Assert.IsTrue(colors.Add(TrashHighlight.ColorFor(r)), r.ToString());

            var outlineMat = Resources.Load<Material>("M_TrashOutline");
            Assert.IsNotNull(outlineMat);
            Assert.AreEqual("Reef Rescue/Trash Outline", outlineMat.shader.name);

            var go = new GameObject("TrashHighlightTest");
            try
            {
                var item = go.AddComponent<TrashItem>();
                var highlight = go.AddComponent<TrashHighlight>();
                item.SetFocused(true);
                Assert.IsTrue(highlight.IsFocused);
                item.SetFocused(false);
                Assert.IsFalse(highlight.IsFocused);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AllFifteenTrashPrefabsAreScaledUpForVisibility()
        {
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/TrashBeach/Prefabs" });
            var trashCount = 0;
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!System.IO.Path.GetFileName(path).StartsWith("P_Trash_")) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, path);
                Assert.Greater(prefab.transform.localScale.x, 1.0f, prefab.name);
                trashCount++;
            }
            Assert.AreEqual(15, trashCount);
        }

        [Test]
        public void LifeguardChairResolvesSeatOnTowerAndSitsAndStandsCleanly()
        {
            var towerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Models/SM_LifeguardTower.fbx");
            Assert.IsNotNull(towerPrefab);
            var mf = towerPrefab.GetComponentInChildren<MeshFilter>(true);
            Assert.IsNotNull(mf);
            Assert.IsNotNull(mf.sharedMesh);

            LifeguardChair.ResolveLayout(mf.sharedMesh.bounds, out var seatLocal, out var standLocal, out var forwardLocal, out var stairsSign);
            Assert.Greater(seatLocal.y, 2.8f);
            Assert.Less(seatLocal.y, 3.3f);
            Assert.Less(seatLocal.x * stairsSign, 0f);
            Assert.AreEqual(Vector3.forward, forwardLocal);
            Assert.Greater(standLocal.z, seatLocal.z);

            var towerGo = Object.Instantiate(towerPrefab);
            var playerGo = new GameObject("PlayerChairTest");
            try
            {
                var chair = towerGo.AddComponent<LifeguardChair>();
                var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
                deck.transform.SetParent(towerGo.transform, false);
                deck.transform.position = chair.StandWorldPosition + Vector3.down * 0.08f;
                deck.transform.localScale = new Vector3(4f, 0.16f, 3f);

                var actionsPath = AssetDatabase.GUIDToAssetPath("052faaac586de48259a63d0c4782560b");
                var actionsAsset = AssetDatabase.LoadMainAssetAtPath(actionsPath);
                Assert.IsNotNull(actionsAsset);

                playerGo.SetActive(false);
                var pivot = new GameObject("CameraPivot").transform;
                pivot.SetParent(playerGo.transform, false);
                pivot.localPosition = new Vector3(0f, 1.6f, 0f);
                playerGo.AddComponent<CharacterController>();
                var swim = playerGo.AddComponent<ReefRescue.Player.SwimController>();
                var so = new SerializedObject(swim);
                so.FindProperty("actions").objectReferenceValue = actionsAsset;
                so.FindProperty("cameraPivot").objectReferenceValue = pivot;
                so.ApplyModifiedPropertiesWithoutUndo();
                playerGo.SetActive(true);
                typeof(ReefRescue.Player.SwimController)
                    .GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(swim, null);

                playerGo.transform.position = chair.StandWorldPosition;
                Physics.SyncTransforms();
                Assert.IsTrue(chair.TrySit(swim, pivot));
                Assert.IsTrue(chair.IsOccupied);
                Assert.IsTrue(swim.IsLocked);
                Assert.AreEqual(chair.SeatWorldPosition.y + 0.78f, pivot.position.y, 0.02f);

                chair.StandUp();
                Assert.IsFalse(chair.IsOccupied);
                Assert.IsFalse(swim.IsLocked);
                Assert.AreEqual(chair.StandWorldPosition.x, playerGo.transform.position.x, 0.02f);
                Assert.AreEqual(chair.StandWorldPosition.z, playerGo.transform.position.z, 0.02f);
            }
            finally
            {
                Object.DestroyImmediate(playerGo);
                Object.DestroyImmediate(towerGo);
            }
        }

        [Test]
        public void TrashSoundsGeneratesDistinctClipsForMaterialsAndRarities()
        {
            var pickupClips = new System.Collections.Generic.HashSet<AudioClip>();
            foreach (BinType bin in System.Enum.GetValues(typeof(BinType)))
            {
                var clip = TrashSounds.Pickup(bin);
                Assert.IsNotNull(clip, bin.ToString());
                Assert.Greater(clip.samples, 0, bin.ToString());
                Assert.IsTrue(pickupClips.Add(clip), bin.ToString());
            }

            Assert.IsNotNull(TrashSounds.BagFull);
            Assert.Greater(TrashSounds.BagFull.samples, 0);
            Assert.IsNotNull(TrashSounds.Spill);
            Assert.Greater(TrashSounds.Spill.samples, 0);
            Assert.IsNotNull(TrashSounds.Recover);
            Assert.Greater(TrashSounds.Recover.samples, 0);

            var commonLen = TrashSounds.Discovery(Rarity.Common).length;
            var uncommonLen = TrashSounds.Discovery(Rarity.Uncommon).length;
            var rareLen = TrashSounds.Discovery(Rarity.Rare).length;
            var legendaryLen = TrashSounds.Discovery(Rarity.Legendary).length;
            Assert.Less(commonLen, uncommonLen);
            Assert.Less(uncommonLen, rareLen);
            Assert.Less(rareLen, legendaryLen);
        }

        [Test]
        public void FirstDiscoverySuppressesCollectedToastAndStackedStyleAvoidsOverlap()
        {
            Assert.IsFalse(TrashCollector.ShouldShowCollectedToast(true, false));
            Assert.IsFalse(TrashCollector.ShouldShowCollectedToast(false, true));
            Assert.IsTrue(TrashCollector.ShouldShowCollectedToast(false, false));

            var go = new GameObject("SpillToastTest");
            try
            {
                var toast = go.AddComponent<SpillToast>();
                toast.Show("Soda can collected", "Common · Added to your bag", 2f);
                Assert.IsTrue(toast.IsShowing);
                Assert.IsTrue(toast.ShownThisFrame);
                toast.Hide();
                Assert.IsFalse(toast.IsShowing);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }

            var spillUss = System.IO.File.ReadAllText("Assets/_Game/TrashBeach/UI/SpillToast.uss");
            StringAssert.Contains(".toast.stacked", spillUss);
            StringAssert.Contains("right: 36px;", spillUss);
            StringAssert.Contains("bottom: 320px;", spillUss);

            var logUss = System.IO.File.ReadAllText("Assets/_Game/TrashBeach/UI/TrashLog.uss");
            StringAssert.Contains("right: 36px;", logUss);
            StringAssert.Contains("bottom: 36px;", logUss);
        }

        [Test]
        public void TrashLaysNaturallyAndMenusNeverGetOverriddenByShop()
        {
            Assert.IsTrue(TrashNaturalPose.IsSideRestingType("P_Trash_SodaCan"));
            Assert.IsTrue(TrashNaturalPose.IsSideRestingType("P_Trash_PlasticBottle"));
            Assert.IsFalse(TrashNaturalPose.IsSideRestingType("P_Trash_Tyre"));

            var canRot = TrashNaturalPose.ComputeRestingRotation("P_Trash_SodaCan", Vector3.up, 7);
            Assert.Greater(Vector3.Angle(canRot * Vector3.up, Vector3.up), 65f, "Cylindrical trash should rest on its side");

            ModalUiCoordinator.Clear();
            var closed = false;
            ModalUiCoordinator.Register(new object(), () => closed = true);
            Assert.IsTrue(ModalUiCoordinator.HasOpenModal);
            Assert.IsTrue(ModalUiCoordinator.TryCloseTopModal());
            Assert.IsTrue(closed);
            Assert.IsFalse(ModalUiCoordinator.HasOpenModal);

            var gameUi = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Player/UI/P_GameUI.prefab");
            var shopUi = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Prefabs/P_ShopUI.prefab");
            var menusDoc = gameUi.transform.Find("Menus").GetComponent<UnityEngine.UIElements.UIDocument>();
            var shopDoc = shopUi.GetComponent<UnityEngine.UIElements.UIDocument>();
            Assert.Greater(menusDoc.sortingOrder, shopDoc.sortingOrder, "Main/Pause Menus must sort above Gear Shop UI");
        }

        [Test]
        public void DockFoundationPilingsReachIntoSandWithoutFloating()
        {
            var (scene, openedByTest) = OpenMainSceneAdditive();
            try
            {
                var dock = FindInScene(scene, "P_Dock");
                Assert.IsNotNull(dock, "P_Dock missing in Main scene");
                var foundation = dock.transform.Find("DockFoundation");
                Assert.IsNotNull(foundation, "DockFoundation missing on P_Dock");

                var groundColliders = new System.Collections.Generic.List<Collider>();
                foreach (var path in new[] { "P_Beach", "GreyBox/Zone1_Lagoon/Slope", "P_Seabed_Lagoon" })
                {
                    var go = FindInScene(scene, path);
                    if (!go) continue;
                    foreach (var col in go.GetComponentsInChildren<Collider>(true))
                        groundColliders.Add(col);
                }
                Assert.IsNotEmpty(groundColliders, "Ground colliders missing under dock");

                Physics.SyncTransforms();
                var pilingCount = 0;
                foreach (Transform child in foundation)
                {
                    if (!child.name.StartsWith("Piling_")) continue;
                    pilingCount++;
                    var col = child.GetComponent<Collider>();
                    Assert.IsNotNull(col, $"Piling {child.name} missing Collider");

                    var c = col.bounds.center;
                    var ray = new Ray(new Vector3(c.x, 12f, c.z), Vector3.down);
                    var hitAny = false;
                    var groundY = float.MinValue;
                    foreach (var gc in groundColliders)
                    {
                        if (gc.Raycast(ray, out var hit, 40f) && hit.point.y > groundY)
                        {
                            groundY = hit.point.y;
                            hitAny = true;
                        }
                    }
                    Assert.IsTrue(hitAny, $"Piling {child.name} has no ground below it");
                    Assert.LessOrEqual(col.bounds.min.y, groundY - 0.25f, $"Piling {child.name} bottom floats above ground ({col.bounds.min.y:F2} vs ground {groundY:F2})");
                    Assert.GreaterOrEqual(col.bounds.max.y, dock.transform.position.y - 0.45f, $"Piling {child.name} top fails to meet dock framing");
                }
                Assert.GreaterOrEqual(pilingCount, 6, "DockFoundation must include pilings along both sides");
            }
            finally
            {
                CloseIfOpenedByTest(scene, openedByTest);
            }
        }

        [Test]
        public void GearShopSellsSevenUpgradesWithoutTheNetCutterAndSupportsArmorRepair()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ShopSettings>("Assets/_Game/TrashBeach/Data/SO_Shop.asset");
            var stats = AssetDatabase.LoadAssetAtPath<ReefRescue.Creatures.CreatureStats>("Assets/_Game/Creatures/Data/SO_CreatureStats.asset");
            Assert.IsNotNull(settings);
            Assert.IsNotNull(stats);
            Assert.AreEqual(7, settings.Upgrades.Count);
            Assert.IsNull(settings.Upgrade(UpgradeKind.NetCutter));

            var go = new GameObject("ShopTestGo");
            try
            {
                var wallet = go.AddComponent<Wallet>();
                var armor = go.AddComponent<ReefRescue.Creatures.Armor>();
                armor.Init(stats);
                var shop = go.AddComponent<Shop>();
                shop.Init(settings, wallet);
                shop.AttachPlayerGear(null, armor, null);

                wallet.Add(500);
                Assert.AreEqual(PurchaseState.Ready, shop.TryBuy(UpgradeKind.Armor));
                Assert.IsTrue(armor.IsOwned);
                Assert.IsFalse(shop.NeedsArmorRepair);

                Assert.IsTrue(armor.TryBlock(20f));
                Assert.IsTrue(shop.NeedsArmorRepair);
                Assert.AreEqual(settings.ArmorRepairCost, shop.CurrentCost(UpgradeKind.Armor));

                Assert.AreEqual(PurchaseState.Ready, shop.TryBuy(UpgradeKind.Armor));
                Assert.IsFalse(shop.NeedsArmorRepair);
                Assert.AreEqual(armor.MaxDurability, armor.Durability, 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PelangiPlanPropsTogglesVisibilityAndAllFifteenTrashTypesExistInScene()
        {
            var propA = new GameObject("PropA");
            var host = new GameObject("PropsHost");
            try
            {
                var pelangi = host.AddComponent<PelangiPlanProps>();
                pelangi.SetTargets(new[] { propA }, null);
                pelangi.Show(true);
                Assert.IsTrue(pelangi.IsShown);
                Assert.IsTrue(propA.activeSelf);
                pelangi.Show(false);
                Assert.IsFalse(pelangi.IsShown);
                Assert.IsFalse(propA.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(propA);
            }

            var (scene, openedByTest) = OpenMainSceneAdditive();
            try
            {
                var uniqueTypes = new System.Collections.Generic.HashSet<TrashType>();
                foreach (var item in FindAllInScene<TrashItem>(scene))
                    if (item && item.Type) uniqueTypes.Add(item.Type);
                Assert.GreaterOrEqual(uniqueTypes.Count, 15, "All 15 trash types should be placed across Zones 1-3");
            }
            finally
            {
                CloseIfOpenedByTest(scene, openedByTest);
            }
        }

        [Test]
        public void NoSceneTrashSpawnsOnDockAndAllSceneTrashIsUnderwater()
        {
            var (scene, openedByTest) = OpenMainSceneAdditive();
            try
            {
                var dock = FindInScene(scene, "P_Dock");
                Assert.IsNotNull(dock);
                var rends = dock.GetComponentsInChildren<Renderer>(true);
                var dockBounds = rends[0].bounds;
                for (var i = 1; i < rends.Length; i++) dockBounds.Encapsulate(rends[i].bounds);

                foreach (var item in FindAllInScene<TrashItem>(scene))
                {
                    if (!item) continue;
                    var p = item.transform.position;
                    Assert.LessOrEqual(p.y, -0.25f, $"Trash {item.name} spawned above/at waterline ({p})");
                    var inDockFootprint = p.x >= dockBounds.min.x - 0.5f && p.x <= dockBounds.max.x + 0.5f
                                       && p.z >= dockBounds.min.z - 0.5f && p.z <= dockBounds.max.z + 0.5f;
                    Assert.IsFalse(inDockFootprint, $"Trash {item.name} sits inside P_Dock footprint at {p}");
                }
            }
            finally
            {
                CloseIfOpenedByTest(scene, openedByTest);
            }
        }

        [Test]
        public void SarisShackStoolsAndPokedexTrashIndexWorkCorrectly()
        {
            var shackPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Prefabs/P_SarisShack.prefab");
            Assert.IsNotNull(shackPf);
            var shackGo = Object.Instantiate(shackPf);
            var stools = shackGo.GetComponentsInChildren<LifeguardChair>(true);
            Assert.AreEqual(3, stools.Length);

            var actionsPath = AssetDatabase.GUIDToAssetPath("052faaac586de48259a63d0c4782560b");
            var actionsAsset = AssetDatabase.LoadMainAssetAtPath(actionsPath);
            var playerGo = new GameObject("PlayerStoolTest");
            playerGo.SetActive(false);
            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(playerGo.transform, false);
            pivot.localPosition = new Vector3(0f, 1.6f, 0f);
            playerGo.AddComponent<CharacterController>();
            var swim = playerGo.AddComponent<ReefRescue.Player.SwimController>();
            var so = new SerializedObject(swim);
            so.FindProperty("actions").objectReferenceValue = actionsAsset;
            so.FindProperty("cameraPivot").objectReferenceValue = pivot;
            so.ApplyModifiedPropertiesWithoutUndo();
            playerGo.SetActive(true);
            typeof(ReefRescue.Player.SwimController)
                .GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(swim, null);

            try
            {
                var stool = stools[0];
                StringAssert.Contains("stool", stool.SitPrompt.ToLowerInvariant());
                Assert.IsTrue(stool.IsCounterStool);
                Assert.IsTrue(stool.TrySit(swim, pivot));
                Assert.IsTrue(stool.IsOccupied);
                stool.StandUp();
                Assert.IsFalse(stool.IsOccupied);

                var midPos = LifeguardChair.EvaluateSitTransition(0.5f, Vector3.zero, Vector3.one * 2f, out _);
                Assert.Greater(midPos.x, 0.5f);
            }
            finally
            {
                Object.DestroyImmediate(playerGo);
                Object.DestroyImmediate(shackGo);
            }

            var logGo = new GameObject("TrashLogCountTest");
            try
            {
                var logSettings = AssetDatabase.LoadAssetAtPath<TrashLogSettings>("Assets/_Game/TrashBeach/Data/SO_TrashLog.asset");
                var wallet = logGo.AddComponent<Wallet>();
                var log = logGo.AddComponent<TrashLog>();
                log.Init(logSettings, wallet);
                var changeEvents = 0;
                log.Changed += () => changeEvents++;

                Assert.Greater(log.Record(bottle), 0);
                Assert.AreEqual(0, log.Record(bottle));
                Assert.AreEqual(2, log.GetCollectedCount(bottle));
                Assert.AreEqual(1, log.FoundCount);
                Assert.AreEqual(15, log.TotalCount);
                Assert.GreaterOrEqual(changeEvents, 2);
            }
            finally
            {
                Object.DestroyImmediate(logGo);
            }

            var hudUxml = System.IO.File.ReadAllText("Assets/_Game/Player/UI/GameHud.uxml");
            StringAssert.Contains("trash-index-btn", hudUxml);
            StringAssert.Contains("trash-index-count", hudUxml);

            var menusUxml = System.IO.File.ReadAllText("Assets/_Game/Player/UI/GameMenus.uxml");
            StringAssert.Contains("pause-trash-index", menusUxml);

            var logUxml = System.IO.File.ReadAllText("Assets/_Game/TrashBeach/UI/TrashLog.uxml");
            StringAssert.Contains("filter-all", logUxml);
            StringAssert.Contains("filter-unlocked", logUxml);
            StringAssert.Contains("filter-locked", logUxml);
            StringAssert.Contains("found-progress-fill", logUxml);
        }

        [Test]
        public void ClinicHealCostScalesProportionallyWithMissingHealth()
        {
            Assert.AreEqual(0, Clinic.CalculateHealCost(100f, 100f, 60, 5));
            Assert.AreEqual(5, Clinic.CalculateHealCost(98f, 100f, 60, 5));
            var slight = Clinic.CalculateHealCost(85f, 100f, 60, 5);
            var half = Clinic.CalculateHealCost(50f, 100f, 60, 5);
            var critical = Clinic.CalculateHealCost(10f, 100f, 60, 5);
            Assert.Greater(half, slight);
            Assert.Greater(critical, half);
            Assert.AreEqual(30, half);
            Assert.AreEqual(54, critical);
        }

        [Test]
        public void ClinicTryHealChargesProportionalFeeAndHandlesInsufficientFunds()
        {
            var stats = AssetDatabase.LoadAssetAtPath<PlayerStats>("Assets/_Game/Player/Data/SO_PlayerStats.asset");
            Assert.IsNotNull(stats);
            var go = new GameObject("ClinicHealTest");
            try
            {
                var health = go.AddComponent<PlayerHealth>();
                health.Init(stats);
                var wallet = go.AddComponent<Wallet>();
                var clinic = go.AddComponent<Clinic>();
                clinic.Init(health, wallet, fullCost: 60, minCost: 5);

                Assert.IsFalse(clinic.TryHeal(), "Full health should not charge or heal");

                health.TakeDamage(50f);
                Assert.AreEqual(30, clinic.CurrentCost);

                wallet.SetBalance(10);
                Assert.IsFalse(clinic.TryHeal(), "Insufficient coins must block clinic heal");
                Assert.AreEqual(10, wallet.Balance);
                Assert.Less(health.Current, health.Max);

                wallet.SetBalance(50);
                Assert.IsTrue(clinic.TryHeal(), "Affordable heal should restore full HP");
                Assert.AreEqual(health.Max, health.Current, 0.01f);
                Assert.AreEqual(20, wallet.Balance);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MainSceneHasClinicTreesBoatsCloudsCityAndMountains()
        {
            var (scene, openedByTest) = OpenMainSceneAdditive();
            try
            {
                var clinicGo = FindInScene(scene, "P_Clinic");
                Assert.IsNotNull(clinicGo, "P_Clinic missing in Main.unity");
                var clinicComp = clinicGo.GetComponent<Clinic>();
                Assert.IsNotNull(clinicComp);
                var station = clinicGo.GetComponent<TrashStation>();
                Assert.IsNotNull(station);
                Assert.AreEqual(StationKind.Clinic, station.Kind);
                foreach (var mesh in clinicGo.transform.Find("SM_PelangiClinic").GetComponentsInChildren<MeshFilter>(true))
                    Assert.AreSame(mesh.sharedMesh, mesh.GetComponent<MeshCollider>()?.sharedMesh, mesh.name + " must be solid");
                Assert.IsNotNull(clinicGo.transform.Find("ClinicWorker").GetComponent<Animator>().runtimeAnimatorController);
                Assert.AreEqual(2, clinicGo.GetComponentsInChildren<LifeguardChair>(true).Length);

                var collector = FindFirstInScene<TrashCollector>(scene);
                Assert.IsNotNull(collector);
                var soCollector = new SerializedObject(collector);
                Assert.AreSame(clinicComp, soCollector.FindProperty("clinic").objectReferenceValue, "TrashCollector.clinic must be wired");

                var cloudsRoot = FindInScene(scene, "WorldBackdrop/SkyClouds");
                Assert.IsNotNull(cloudsRoot, "SkyClouds missing");
                Assert.GreaterOrEqual(cloudsRoot.GetComponentsInChildren<CloudDrift>(true).Length, 15);

                var boatsRoot = FindInScene(scene, "WorldBackdrop/Boats");
                Assert.IsNotNull(boatsRoot, "WorldBackdrop/Boats missing");
                Assert.GreaterOrEqual(boatsRoot.transform.childCount, 12);
                var boatMeshes = new System.Collections.Generic.HashSet<string>();
                foreach (var mf in boatsRoot.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh) boatMeshes.Add(mf.sharedMesh.name);
                Assert.IsTrue(boatMeshes.Count >= 6, $"Expected multiple boat/jetski meshes, got {boatMeshes.Count}");

                var townRoot = FindInScene(scene, "WorldBackdrop/CoastalTownAndHills");
                Assert.IsNotNull(townRoot, "CoastalTownAndHills missing");
                var districts = townRoot.transform.Find("TownSkyline/TownDistricts");
                Assert.IsNotNull(districts);
                Assert.GreaterOrEqual(districts.childCount, 5);
                var cityCount = 0;
                foreach (var child in districts.GetComponentsInChildren<Transform>(true))
                    if (child.name.StartsWith("Building_")) cityCount++;
                Assert.GreaterOrEqual(cityCount, 30, "Expected a full town with distinct districts");
                Assert.IsNotNull(districts.Find("CivicSquare/PelangiClockHall"));
                Assert.GreaterOrEqual(townRoot.transform.Find("TownSkyline/TownStreets").childCount, 7);

                var mountainsRoot = FindInScene(scene, "WorldBackdrop/MountainBackdrop");
                Assert.IsNotNull(mountainsRoot, "MountainBackdrop missing");
                var ridgeLandscape = mountainsRoot.transform.Find("RidgeLandscape");
                Assert.IsNotNull(ridgeLandscape);
                Assert.IsNotNull(ridgeLandscape.Find("InlandEscarpment"));
                Assert.IsNotNull(ridgeLandscape.Find("DistantRange"));
                Assert.IsNotNull(ridgeLandscape.Find("WestHeadland"));
                Assert.IsNotNull(ridgeLandscape.Find("EastHeadland"));
                Assert.IsFalse(townRoot.GetComponentsInChildren<Transform>(true)
                    .Any(child => child.name.StartsWith("CityRow")));

                var beachPalms = FindInScene(scene, "BeachDockHut/BeachPalms");
                Assert.IsNotNull(beachPalms, "BeachPalms missing");
                Assert.GreaterOrEqual(beachPalms.transform.childCount, 12, "Expected expanded beach trees");

                var recycling = FindInScene(scene, "P_RecyclingStation");
                Assert.IsNotNull(recycling, "P_RecyclingStation missing");
                Assert.GreaterOrEqual(recycling.transform.position.z, -7.5f, "Recycling bin should be placed closer to the shoreline");

                var cabinetCol = recycling.transform.Find("UnifiedBinCabinet")?.GetComponent<BoxCollider>();
                Assert.IsNotNull(cabinetCol, "UnifiedBinCabinet collider missing");
                Assert.LessOrEqual(cabinetCol.size.x, 4.2f, "Unified recycling bin should be one compact multi-section unit");

                string[] binNames = { "Bin_Plastic", "Bin_Metal", "Bin_Glass", "Bin_Hazardous" };
                for (var i = 0; i < binNames.Length; i++)
                {
                    var sec = recycling.transform.Find(binNames[i]);
                    Assert.IsNotNull(sec, $"{binNames[i]} missing");
                    Assert.IsNotNull(sec.Find("LidPivot"), $"{binNames[i]} LidPivot missing");
                    var lbl = sec.Find("SignLabel_Beach")?.GetComponent("TextMeshPro");
                    Assert.IsNotNull(lbl, $"{binNames[i]} SignLabel_Beach missing");
                    if (i > 0)
                    {
                        var prev = recycling.transform.Find(binNames[i - 1]);
                        Assert.LessOrEqual(Mathf.Abs(sec.localPosition.x - prev.localPosition.x), 1.1f, "Bin sections must sit together in one unit");
                    }
                }
            }
            finally
            {
                CloseIfOpenedByTest(scene, openedByTest);
            }

            var logUss = System.IO.File.ReadAllText("Assets/_Game/TrashBeach/UI/TrashLog.uss");
            StringAssert.Contains(".log-panel > .station-head", logUss);
            StringAssert.Contains("flex-shrink: 0;", logUss);
        }

        [Test]
        public void LifeguardChairOnlySeatsYouFromItsOwnDeck()
        {
            var towerGo = new GameObject("MockTower");
            var deckGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deckGo.transform.SetParent(towerGo.transform, false);
            var chair = towerGo.AddComponent<LifeguardChair>();
            deckGo.transform.position = chair.StandWorldPosition + Vector3.down * 0.08f;
            deckGo.transform.localScale = new Vector3(4f, 0.16f, 3f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(40f, 1f, 40f);
            Physics.SyncTransforms();
            try
            {
                var stand = chair.StandWorldPosition;
                Assert.IsTrue(chair.CanSitFrom(stand), "Standing on the deck should allow sitting");
                Assert.IsFalse(chair.CanSitFrom(new Vector3(stand.x, 0f, stand.z)), "Standing on the sand under the tower must not reach the chair");
                Assert.IsFalse(chair.CanSitFrom(stand + new Vector3(6f, 0f, 0f)), "Standing level with the deck but outside the post must not reach the chair");
                Assert.IsTrue(LifeguardChair.StandsOnSeatFloor(3.1f, 3.14f));
                Assert.IsFalse(LifeguardChair.StandsOnSeatFloor(0.5f, 3.14f));
            }
            finally
            {
                Object.DestroyImmediate(towerGo);
                Object.DestroyImmediate(ground);
            }
        }

        [Test]
        public void RecyclingSignBoardIsSolid()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Prefabs/P_RecyclingStation.prefab");
            var board = prefab.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == "SignBoardBacking");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                Physics.SyncTransforms();
                var liveBoard = instance.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == "SignBoardBacking");
                var centre = liveBoard.bounds.center;
                var solid = instance.GetComponentsInChildren<Collider>(true).Where(c => !c.isTrigger).ToList();
                Assert.IsTrue(solid.Any(c => c.bounds.Contains(centre)), "The sign board above the bins needs a solid collider so the player cannot walk through it");
                Assert.IsTrue(solid.Any(c => c.bounds.Contains(new Vector3(centre.x, liveBoard.bounds.max.y - 0.05f, centre.z))));
                Assert.IsNotNull(board);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void LifeguardChairStandUpWithRoofColliderOverheadStaysOnDeck()
        {
            var towerGo = new GameObject("MockTower");
            var roofGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roofGo.name = "MockRoof";
            roofGo.transform.SetParent(towerGo.transform, false);
            roofGo.transform.position = new Vector3(0f, 4.82f, 0f);
            roofGo.transform.localScale = new Vector3(4.5f, 0.25f, 3.5f);

            var deckGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deckGo.name = "MockDeck";
            deckGo.transform.SetParent(towerGo.transform, false);
            deckGo.transform.position = new Vector3(0f, 2.54f, 0f);
            deckGo.transform.localScale = new Vector3(4.0f, 0.16f, 3.0f);

            var chair = towerGo.AddComponent<LifeguardChair>();
            var actionsPath = AssetDatabase.GUIDToAssetPath("052faaac586de48259a63d0c4782560b");
            var actionsAsset = AssetDatabase.LoadMainAssetAtPath(actionsPath);

            var playerGo = new GameObject("PlayerRoofSnapTest");
            playerGo.SetActive(false);
            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(playerGo.transform, false);
            pivot.localPosition = new Vector3(0f, 1.6f, 0f);
            playerGo.AddComponent<CharacterController>();
            var swim = playerGo.AddComponent<ReefRescue.Player.SwimController>();
            var so = new SerializedObject(swim);
            so.FindProperty("actions").objectReferenceValue = actionsAsset;
            so.FindProperty("cameraPivot").objectReferenceValue = pivot;
            so.ApplyModifiedPropertiesWithoutUndo();
            playerGo.SetActive(true);
            typeof(ReefRescue.Player.SwimController)
                .GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(swim, null);

            playerGo.transform.position = chair.StandWorldPosition;
            Physics.SyncTransforms();
            try
            {
                Assert.IsTrue(chair.TrySit(swim, pivot));
                chair.StandUp();
                Assert.Less(playerGo.transform.position.y, 3.5f, "Exiting lifeguard chair must stay on deck below roof");
                Assert.Greater(playerGo.transform.position.y, 2.4f, "Exiting lifeguard chair must remain on tower deck");
            }
            finally
            {
                Object.DestroyImmediate(playerGo);
                Object.DestroyImmediate(towerGo);
            }
        }

        [Test]
        public void SceneTrashRestsOnTheGround()
        {
            var (scene, openedByTest) = OpenMainSceneAdditive();
            try
            {
                Physics.SyncTransforms();
                var checkedCount = 0;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var item in root.GetComponentsInChildren<TrashItem>(true))
                {
                    var renderers = item.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length == 0) continue;
                    var bounds = renderers[0].bounds;
                    foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                    float? ground = null;
                    var nearest = float.MaxValue;
                    foreach (var hit in Physics.RaycastAll(new Vector3(bounds.center.x, bounds.max.y + 3f, bounds.center.z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider.GetComponentInParent<TrashItem>() || hit.distance >= nearest) continue;
                        nearest = hit.distance;
                        ground = hit.point.y;
                    }
                    if (!ground.HasValue) continue;
                    checkedCount++;
                    Assert.LessOrEqual(bounds.min.y - ground.Value, 0.06f, $"{item.name} at {item.transform.position} floats above the ground");
                }
                Assert.Greater(checkedCount, 40);
            }
            finally
            {
                CloseIfOpenedByTest(scene, openedByTest);
            }
        }

        [Test]
        public void DockBeamsAndBracesAreSolid()
        {
            var dock = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/TrashBeach/Prefabs/P_Dock.prefab");
            var checkedCount = 0;
            foreach (var t in dock.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("TransomBeam_") && !t.name.StartsWith("LowerBrace_") && !t.name.StartsWith("Piling_")) continue;
                checkedCount++;
                var collider = t.GetComponent<Collider>();
                Assert.IsNotNull(collider, t.name + " has no collider");
                Assert.IsFalse(collider.isTrigger, t.name + " is a trigger");
            }
            Assert.Greater(checkedCount, 20);
        }

        [Test]
        public void PickedUpTrashFliesToTheClickedHandAndShrinksAway()
        {
            Assert.Less(TrashPickupFlight.HandOffset(true).x, 0f);
            Assert.Greater(TrashPickupFlight.HandOffset(false).x, 0f);
            Assert.AreEqual(1f, TrashPickupFlight.ShrinkAt(0f), 1e-5f);
            Assert.AreEqual(0f, TrashPickupFlight.ShrinkAt(1f), 1e-5f);
            Assert.Less(TrashPickupFlight.ShrinkAt(0.7f), TrashPickupFlight.ShrinkAt(0.3f));
        }
    }
}
