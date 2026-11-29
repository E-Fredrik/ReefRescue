using NUnit.Framework;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class CoreTests
    {
        [TearDown]
        public void ClearEvents() => GameEvents.ClearListeners();

        [Test]
        public void TrashRemovedReachesListenerWithZone()
        {
            ZoneId? received = null;
            GameEvents.TrashRemoved += zone => received = zone;
            GameEvents.RaiseTrashRemoved(ZoneId.CoralGarden);
            Assert.AreEqual(ZoneId.CoralGarden, received);
        }

        [Test]
        public void ZoneHealthChangedReachesListenerWithValue()
        {
            float received = -1f;
            GameEvents.ZoneHealthChanged += (zone, health) => received = health;
            GameEvents.RaiseZoneHealthChanged(ZoneId.Lagoon, 0.4f);
            Assert.AreEqual(0.4f, received, 0.0001f);
        }

        [TestCase(-0.5f, 0f)]
        [TestCase(1.7f, 1f)]
        public void ZoneHealthIsClampedBetweenZeroAndOne(float raised, float expected)
        {
            float received = -1f;
            GameEvents.ZoneHealthChanged += (zone, health) => received = health;
            GameEvents.RaiseZoneHealthChanged(ZoneId.Lagoon, raised);
            Assert.AreEqual(expected, received, 0.0001f);
        }

        [Test]
        public void ZoneHealedReachesListenerWithZone()
        {
            ZoneId? received = null;
            GameEvents.ZoneHealed += zone => received = zone;
            GameEvents.RaiseZoneHealed(ZoneId.DropOff);
            Assert.AreEqual(ZoneId.DropOff, received);
        }

        [Test]
        public void AllZonesHealedReachesListener()
        {
            var calls = 0;
            GameEvents.AllZonesHealed += () => calls++;
            GameEvents.RaiseAllZonesHealed();
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void PlayerBlackedOutReachesListenerWithPositionAndCause()
        {
            var position = Vector3.zero;
            BlackoutCause? cause = null;
            GameEvents.PlayerBlackedOut += (where, why) => { position = where; cause = why; };
            GameEvents.RaisePlayerBlackedOut(new Vector3(1f, -12f, 3f), BlackoutCause.Health);
            Assert.AreEqual(new Vector3(1f, -12f, 3f), position);
            Assert.AreEqual(BlackoutCause.Health, cause);
        }

        [Test]
        public void PlayerRescuedReachesListener()
        {
            var calls = 0;
            GameEvents.PlayerRescued += () => calls++;
            GameEvents.RaisePlayerRescued();
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void EveryListenerOfAnEventIsCalled()
        {
            var calls = 0;
            GameEvents.TrashRemoved += zone => calls++;
            GameEvents.TrashRemoved += zone => calls++;
            GameEvents.RaiseTrashRemoved(ZoneId.Lagoon);
            Assert.AreEqual(2, calls);
        }

        [Test]
        public void RaisingWithoutListenersDoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                GameEvents.RaiseTrashRemoved(ZoneId.Lagoon);
                GameEvents.RaiseZoneHealthChanged(ZoneId.Lagoon, 0.5f);
                GameEvents.RaiseZoneHealed(ZoneId.Lagoon);
                GameEvents.RaiseAllZonesHealed();
                GameEvents.RaisePlayerBlackedOut(Vector3.zero, BlackoutCause.Oxygen);
                GameEvents.RaisePlayerRescued();
            });
        }

        [Test]
        public void ClearListenersRemovesEveryListener()
        {
            var calls = 0;
            GameEvents.TrashRemoved += zone => calls++;
            GameEvents.PlayerRescued += () => calls++;
            GameEvents.ClearListeners();
            GameEvents.RaiseTrashRemoved(ZoneId.Lagoon);
            GameEvents.RaisePlayerRescued();
            Assert.AreEqual(0, calls);
        }

        [TestCase(BinType.Glass, true)]
        [TestCase(BinType.Hazardous, false)]
        public void TrashSortedReachesListenerWithBinAndResult(BinType bin, bool correct)
        {
            (BinType, bool)? received = null;
            GameEvents.TrashSorted += (b, c) => received = (b, c);
            GameEvents.RaiseTrashSorted(bin, correct);
            Assert.AreEqual((bin, correct), received);
        }

        [TestCase(7, 7)]
        [TestCase(-3, 0)]
        public void TrashDumpedCountIsNeverNegative(int raised, int expected)
        {
            int received = -1;
            GameEvents.TrashDumped += count => received = count;
            GameEvents.RaiseTrashDumped(raised);
            Assert.AreEqual(expected, received);
        }

        [Test]
        public void TurtleFreedReachesListener()
        {
            var calls = 0;
            GameEvents.TurtleFreed += () => calls++;
            GameEvents.RaiseTurtleFreed();
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void ChapterStartedReachesListenerWithChapter()
        {
            int received = -1;
            GameEvents.ChapterStarted += chapter => received = chapter;
            GameEvents.RaiseChapterStarted(2);
            Assert.AreEqual(2, received);
        }

        [TestCase(-10f, 0f)]
        [TestCase(55f, 55f)]
        [TestCase(140f, 100f)]
        public void BeachRatingIsClampedBetweenZeroAndHundred(float raised, float expected)
        {
            float received = -1f;
            GameEvents.BeachRatingChanged += rating => received = rating;
            GameEvents.RaiseBeachRatingChanged(raised);
            Assert.AreEqual(expected, received, 0.0001f);
        }

        [Test]
        public void ClearListenersAlsoClearsStoryEvents()
        {
            var calls = 0;
            GameEvents.TrashSorted += (b, c) => calls++;
            GameEvents.TrashDumped += n => calls++;
            GameEvents.TurtleFreed += () => calls++;
            GameEvents.ChapterStarted += c => calls++;
            GameEvents.BeachRatingChanged += r => calls++;
            GameEvents.ClearListeners();
            GameEvents.RaiseTrashSorted(BinType.Metal, true);
            GameEvents.RaiseTrashDumped(1);
            GameEvents.RaiseTurtleFreed();
            GameEvents.RaiseChapterStarted(1);
            GameEvents.RaiseBeachRatingChanged(50f);
            Assert.AreEqual(0, calls);
        }

        [Test]
        public void MoneyChangedNeverReportsNegativeMoney()
        {
            var received = -1;
            GameEvents.MoneyChanged += money => received = money;
            GameEvents.RaiseMoneyChanged(-5);
            Assert.AreEqual(0, received);
            GameEvents.RaiseMoneyChanged(1250);
            Assert.AreEqual(1250, received);
        }

        [Test]
        public void BagChangedReachesListenerWithCountAndCapacity()
        {
            var received = (count: -1, capacity: -1);
            GameEvents.BagChanged += (count, capacity) => received = (count, capacity);
            GameEvents.RaiseBagChanged(7, 10);
            Assert.AreEqual((7, 10), received);
        }

        [Test]
        public void PromptChangedTurnsNullIntoEmpty()
        {
            string received = null;
            GameEvents.PromptChanged += prompt => received = prompt;
            GameEvents.RaisePromptChanged(null);
            Assert.AreEqual(string.Empty, received);
        }

        [Test]
        public void ObjectiveChangedReachesListenerAndTurnsNullIntoEmpty()
        {
            string received = null;
            GameEvents.ObjectiveChanged += objective => received = objective;
            GameEvents.RaiseObjectiveChanged("Collect lagoon trash");
            Assert.AreEqual("Collect lagoon trash", received);
            GameEvents.RaiseObjectiveChanged(null);
            Assert.AreEqual(string.Empty, received);
        }

        [Test]
        public void ClearListenersAlsoClearsHudEvents()
        {
            var calls = 0;
            GameEvents.MoneyChanged += m => calls++;
            GameEvents.BagChanged += (c, k) => calls++;
            GameEvents.PromptChanged += p => calls++;
            GameEvents.ObjectiveChanged += o => calls++;
            GameEvents.ClearListeners();
            GameEvents.RaiseMoneyChanged(1);
            GameEvents.RaiseBagChanged(1, 2);
            GameEvents.RaisePromptChanged("[E] Pick up");
            GameEvents.RaiseObjectiveChanged("Dive");
            Assert.AreEqual(0, calls);
        }

        [Test]
        public void SaveSystemCreatesSavesListsLoadsAndDeletesSlots()
        {
            var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ReefRescueSaveTest_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var slot = GameSaveSystem.CreateSlot("Test Dive", dir);
                slot.coins = 120;
                slot.tankLevel = 2;
                slot.discoveredTrashNames.Add("SO_TrashType_Cup");
                GameSaveSystem.Save(slot, dir);

                var listed = GameSaveSystem.ListSlots(dir);
                Assert.AreEqual(1, listed.Count);
                Assert.AreEqual("Test Dive", listed[0].slotName);

                var loaded = GameSaveSystem.Load(slot.slotId, dir);
                Assert.IsNotNull(loaded);
                Assert.AreEqual(120, loaded.coins);
                Assert.AreEqual(2, loaded.tankLevel);
                Assert.Contains("SO_TrashType_Cup", loaded.discoveredTrashNames);

                Assert.IsTrue(GameSaveSystem.Delete(slot.slotId, dir));
                Assert.AreEqual(0, GameSaveSystem.ListSlots(dir).Count);
            }
            finally
            {
                if (System.IO.Directory.Exists(dir))
                    System.IO.Directory.Delete(dir, true);
            }
        }

        [Test]
        public void AmbientAudioSynthGeneratesMusicAndAmbienceClips()
        {
            Assert.Greater(AmbientAudioSynth.BeachBgm.samples, 0);
            Assert.Greater(AmbientAudioSynth.UnderwaterBgm.samples, 0);
            Assert.Greater(AmbientAudioSynth.SurfAmbience.samples, 0);
            Assert.Greater(AmbientAudioSynth.UnderwaterAmbience.samples, 0);
        }

        [Test]
        public void AmbientAudioSynthGeneratesAllReefAndEndingClips()
        {
            Assert.Greater(AmbientAudioSynth.HealedReefBgm.samples, 0);
            Assert.Greater(AmbientAudioSynth.WhaleCall.samples, 0);
            Assert.Greater(AmbientAudioSynth.SeagullCall.samples, 0);
            Assert.Greater(AmbientAudioSynth.RainStorm.samples, 0);
            Assert.Greater(AmbientAudioSynth.ZoneHealedSting.samples, 0);
            Assert.Greater(AmbientAudioSynth.EndingAFanfare.samples, 0);
            Assert.Greater(AmbientAudioSynth.EndingBCue.samples, 0);
        }

        [Test]
        public void SaveSystemPersistsFullThreeZoneAndStoryState()
        {
            var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ReefRescueSaveTest_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var slot = GameSaveSystem.CreateSlot("PelangiTest", dir);
                slot.coins = 275;
                slot.hasTorch = true;
                slot.hasNetCutter = true;
                slot.hasArmor = true;
                slot.armorDurability = 42.5f;
                slot.hasDangerGoggles = true;
                slot.zone1Health = 1f;
                slot.zone2Health = 0.75f;
                slot.zone3Health = 0.4f;
                slot.beachRating = 68f;
                slot.storyStep = 4;
                slot.storyChapter = 3;
                slot.rainNightDone = true;
                slot.turtleFreed = true;
                slot.ivanFreed = false;
                slot.endingChoice = 1;
                GameSaveSystem.Save(slot, dir);

                var loaded = GameSaveSystem.Load(slot.slotId, dir);
                Assert.IsNotNull(loaded);
                Assert.AreEqual(275, loaded.coins);
                Assert.IsTrue(loaded.hasTorch);
                Assert.IsTrue(loaded.hasNetCutter);
                Assert.IsTrue(loaded.hasArmor);
                Assert.AreEqual(42.5f, loaded.armorDurability, 0.01f);
                Assert.IsTrue(loaded.hasDangerGoggles);
                Assert.AreEqual(1f, loaded.zone1Health, 0.001f);
                Assert.AreEqual(0.75f, loaded.zone2Health, 0.001f);
                Assert.AreEqual(0.4f, loaded.zone3Health, 0.001f);
                Assert.AreEqual(68f, loaded.beachRating, 0.01f);
                Assert.AreEqual(3, loaded.storyChapter);
                Assert.IsTrue(loaded.rainNightDone);
                Assert.IsTrue(loaded.turtleFreed);
                Assert.IsFalse(loaded.ivanFreed);
                Assert.AreEqual(1, loaded.endingChoice);
            }
            finally
            {
                if (System.IO.Directory.Exists(dir))
                    System.IO.Directory.Delete(dir, true);
            }
        }

        [Test]
        public void SaveSlotsStopAtThreeFiles()
        {
            Assert.IsTrue(SaveSlotRules.CanCreateSlot(0));
            Assert.IsTrue(SaveSlotRules.CanCreateSlot(2));
            Assert.IsFalse(SaveSlotRules.CanCreateSlot(3));
            Assert.IsFalse(SaveSlotRules.CanCreateSlot(4));
        }

        [Test]
        public void NewSaveSlotReusesTheFreedDiveName()
        {
            var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ReefRescueSaveTest_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                Assert.AreEqual("Dive 1", GameSaveSystem.NextDefaultSlotName(dir));
                var first = GameSaveSystem.CreateSlot(GameSaveSystem.NextDefaultSlotName(dir), dir);
                GameSaveSystem.CreateSlot(GameSaveSystem.NextDefaultSlotName(dir), dir);
                GameSaveSystem.CreateSlot(GameSaveSystem.NextDefaultSlotName(dir), dir);
                Assert.IsFalse(SaveSlotRules.CanCreateSlot(GameSaveSystem.ListSlots(dir).Count));

                GameSaveSystem.Delete(first.slotId, dir);
                Assert.IsTrue(SaveSlotRules.CanCreateSlot(GameSaveSystem.ListSlots(dir).Count));
                Assert.AreEqual("Dive 1", GameSaveSystem.NextDefaultSlotName(dir));
            }
            finally
            {
                if (System.IO.Directory.Exists(dir))
                    System.IO.Directory.Delete(dir, true);
            }
        }

        [Test]
        public void SaveSlotSummaryShowsChapterCoinsReefAndRating()
        {
            var slot = new SaveSlotData
            {
                storyChapter = 2,
                coins = 140,
                zone1Health = 1f,
                zone2Health = 0.5f,
                zone3Health = 0f,
                beachRating = 61.6f
            };
            Assert.AreEqual("Chapter 2 · 140 coins · 50% reef · 62 rating", SaveSlotRules.Summary(slot));
            Assert.AreEqual("Prologue", SaveSlotRules.ChapterName(0));
            Assert.AreEqual("Town meeting", SaveSlotRules.ChapterName(4));
            Assert.AreEqual("Ending", SaveSlotRules.ChapterName(5));
        }

        [Test]
        public void SurfaceAutosaveWaitsForTheCooldown()
        {
            Assert.IsTrue(SaveSlotRules.ShouldAutosaveOnSurface(5f, float.NegativeInfinity, 30f));
            Assert.IsFalse(SaveSlotRules.ShouldAutosaveOnSurface(20f, 5f, 30f));
            Assert.IsTrue(SaveSlotRules.ShouldAutosaveOnSurface(35f, 5f, 30f));
        }

        [Test]
        public void ModalUiCoordinatorDeduplicatesReRegisteredOwnersAndPrunesDestroyedObjects()
        {
            ModalUiCoordinator.Clear();
            var closed = new System.Collections.Generic.List<string>();
            var first = new object();
            var second = new object();
            var deadGo = new GameObject("DeadModalOwner");

            try
            {
                ModalUiCoordinator.Register(first, () => closed.Add("first"));
                ModalUiCoordinator.Register(second, () => closed.Add("second"));
                ModalUiCoordinator.Register(first, () => closed.Add("first_v2"));
                Assert.AreEqual(2, ModalUiCoordinator.OpenCount);

                ModalUiCoordinator.Register(deadGo, () => closed.Add("dead"));
                Object.DestroyImmediate(deadGo);
                deadGo = null;

                Assert.AreEqual(2, ModalUiCoordinator.OpenCount);
                Assert.IsTrue(ModalUiCoordinator.HasOpenModal);

                Assert.IsTrue(ModalUiCoordinator.TryCloseTopModal());
                Assert.IsTrue(ModalUiCoordinator.TryCloseTopModal());
                Assert.IsFalse(ModalUiCoordinator.TryCloseTopModal());
                Assert.AreEqual(new[] { "first_v2", "second" }, closed.ToArray());
            }
            finally
            {
                if (deadGo) Object.DestroyImmediate(deadGo);
                ModalUiCoordinator.Clear();
            }
        }

        [Test]
        public void PromptCoordinatorPicksHighestPriorityPrunesDeadAndConsumesInteractOncePerFrame()
        {
            PromptCoordinator.ClearAll();
            var deadOwner = new GameObject("DeadPromptOwner");
            try
            {
                PromptCoordinator.Set(this, PromptCoordinator.PriorityChair, "[E] Sit");
                PromptCoordinator.Set(deadOwner, PromptCoordinator.PriorityOccupied, "[E] Occupied");
                Assert.AreEqual("[E] Occupied", PromptCoordinator.CurrentPrompt);

                Object.DestroyImmediate(deadOwner);
                deadOwner = null;

                PromptCoordinator.Clear(new object());
                Assert.AreEqual("[E] Sit", PromptCoordinator.CurrentPrompt);

                Assert.IsTrue(PromptCoordinator.TryConsumeInteract(42));
                Assert.IsFalse(PromptCoordinator.TryConsumeInteract(42));
                Assert.IsTrue(PromptCoordinator.IsInteractConsumed(42));
                Assert.IsTrue(PromptCoordinator.TryConsumeInteract(43));
            }
            finally
            {
                if (deadOwner) Object.DestroyImmediate(deadOwner);
                PromptCoordinator.ClearAll();
            }
        }

        [Test]
        public void SaveSlotRulesHandlesNullAndClampsOutOfRangeValues()
        {
            Assert.AreEqual(0, SaveSlotRules.ReefPercent(null));
            Assert.AreEqual("Empty dive", SaveSlotRules.Summary(null));

            var extreme = new SaveSlotData
            {
                storyChapter = 99,
                coins = -50,
                zone1Health = 2f,
                zone2Health = 2f,
                zone3Health = 2f,
                beachRating = 250f
            };
            Assert.AreEqual(100, SaveSlotRules.ReefPercent(extreme));
            Assert.AreEqual("Ending · 0 coins · 100% reef · 100 rating", SaveSlotRules.Summary(extreme));
        }

        [Test]
        public void GameSaveSystemRejectsEmptyAndMalformedSlots()
        {
            var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ReefRescueMalformedTest_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                System.IO.Directory.CreateDirectory(dir);
                Assert.IsNull(GameSaveSystem.Load(null, dir));
                Assert.IsNull(GameSaveSystem.Load("   ", dir));
                Assert.IsNull(GameSaveSystem.Load("///", dir));
                Assert.IsFalse(GameSaveSystem.Delete("///", dir));

                System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "bad_id.json"), "{\"slotName\":\"Broken\"}");
                Assert.IsNull(GameSaveSystem.Load("bad_id", dir));

                System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "corrupt.json"), "{not-valid-json");
                Assert.IsNull(GameSaveSystem.Load("corrupt", dir));
            }
            finally
            {
                if (System.IO.Directory.Exists(dir))
                    System.IO.Directory.Delete(dir, true);
            }
        }

        [TestCase(true, "slot", false, false, true)]
        [TestCase(false, "slot", false, false, false)]
        [TestCase(true, "", false, false, false)]
        [TestCase(true, "slot", true, false, false)]
        [TestCase(true, "slot", false, true, false)]
        public void AutosaveWaitsUntilNoCutsceneOrStoryIsPlaying(bool enteredPlay, string slot, bool cutscene, bool story, bool expected) =>
            Assert.AreEqual(expected, GameSessionController.CanAutosave(enteredPlay, slot, cutscene, story));

        [Test]
        public void SpilledTrashHoldsTheZoneBackUntilYouPickItUp()
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var zoneGo = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab"));
            var diver = new GameObject("Diver");
            diver.transform.position = new Vector3(0f, -4f, 30f);
            try
            {
                var zone = zoneGo.GetComponent<ReefRescue.Reef.ZoneHealth>();
                zone.Init(UnityEditor.AssetDatabase.LoadAssetAtPath<ReefRescue.Reef.ZoneSettings>("Assets/_Game/Reef/Data/SO_ZoneSettings.asset"));
                foreach (var spot in zone.Spots) zone.Plant(spot);
                var before = zone.Value;

                var spill = diver.AddComponent<ReefRescue.TrashBeach.TrashSpill>();
                var collector = diver.GetComponent<ReefRescue.TrashBeach.TrashCollector>();
                var soCollector = new UnityEditor.SerializedObject(collector);
                soCollector.FindProperty("settings").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<ReefRescue.TrashBeach.BagSettings>("Assets/_Game/TrashBeach/Data/SO_Bag.asset");
                soCollector.ApplyModifiedPropertiesWithoutUndo();
                var soSpill = new UnityEditor.SerializedObject(spill);
                soSpill.FindProperty("settings").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<ReefRescue.TrashBeach.SpillSettings>("Assets/_Game/TrashBeach/Data/SO_Spill.asset");
                soSpill.ApplyModifiedPropertiesWithoutUndo();
                typeof(ReefRescue.TrashBeach.TrashCollector).GetMethod("Awake", flags).Invoke(collector, null);
                typeof(ReefRescue.TrashBeach.TrashSpill).GetMethod("Awake", flags).Invoke(spill, null);
                spill.RegisterZone(zone);

                var bag = UnityEditor.AssetDatabase.LoadAssetAtPath<ReefRescue.TrashBeach.TrashType>("Assets/_Game/TrashBeach/Data/SO_TrashType_PlasticBag.asset");
                collector.RestoreBagItems(new[] { bag, bag });
                spill.Spill(diver.transform.position);
                Assert.AreEqual(2, spill.SpilledCount);
                Assert.Less(zone.Value, before);
                Assert.AreEqual(before - zone.Value, spill.ZoneHealthHeldBack(ZoneId.Lagoon), 0.0001f);

                var spilledItems = Object.FindObjectsByType<ReefRescue.TrashBeach.TrashItem>(FindObjectsInactive.Include);
                var recover = typeof(ReefRescue.TrashBeach.TrashSpill).GetMethod("OnRecovered", flags);
                foreach (var item in spilledItems)
                {
                    if (!item.IsSpilled) continue;
                    recover.Invoke(spill, new object[] { item });
                    Object.DestroyImmediate(item.gameObject);
                }
                Assert.AreEqual(before, zone.Value, 0.0001f);
                Assert.AreEqual(0f, spill.ZoneHealthHeldBack(ZoneId.Lagoon), 0.0001f);
            }
            finally
            {
                foreach (var item in Object.FindObjectsByType<ReefRescue.TrashBeach.TrashItem>(FindObjectsInactive.Include))
                    if (item.IsSpilled) Object.DestroyImmediate(item.gameObject);
                Object.DestroyImmediate(diver);
                Object.DestroyImmediate(zoneGo);
            }
        }

        static string NewTempDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ReefRescueSaveTest_" + System.Guid.NewGuid().ToString("N"));

        static void RemoveDir(string dir)
        {
            if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
        }

        [Test]
        public void SaveKeepsABackupAndLoadsItWhenTheMainFileIsBroken()
        {
            var dir = NewTempDir();
            try
            {
                var slot = GameSaveSystem.CreateSlot("Backup Dive", dir);
                slot.coins = 10;
                Assert.IsTrue(GameSaveSystem.Save(slot, dir));
                slot.coins = 20;
                Assert.IsTrue(GameSaveSystem.Save(slot, dir));
                var main = System.IO.Path.Combine(dir, slot.slotId + ".json");
                Assert.IsTrue(System.IO.File.Exists(main + ".bak"));
                Assert.IsFalse(System.IO.File.Exists(main + ".tmp"));
                Assert.AreEqual(20, GameSaveSystem.Load(slot.slotId, dir).coins);

                System.IO.File.WriteAllText(main, "{half-written");
                var recovered = GameSaveSystem.Load(slot.slotId, dir);
                Assert.IsNotNull(recovered);
                Assert.AreEqual(10, recovered.coins);
                Assert.AreEqual(1, GameSaveSystem.ListSlots(dir).Count);

                System.IO.File.Delete(main);
                Assert.AreEqual(1, GameSaveSystem.ListSlots(dir).Count);
                Assert.IsTrue(GameSaveSystem.Delete(slot.slotId, dir));
                Assert.AreEqual(0, GameSaveSystem.ListSlots(dir).Count);
            }
            finally
            {
                RemoveDir(dir);
            }
        }

        [Test]
        public void SaveReportsFailureInsteadOfThrowing()
        {
            var dir = NewTempDir();
            try
            {
                System.IO.Directory.CreateDirectory(dir);
                var blocked = System.IO.Path.Combine(dir, "not_a_folder");
                System.IO.File.WriteAllText(blocked, "file in the way");
                var slot = GameSaveSystem.NewSlot("Blocked");
                var saved = true;
                Assert.DoesNotThrow(() => saved = GameSaveSystem.Save(slot, blocked));
                Assert.IsFalse(saved);
                Assert.DoesNotThrow(() => GameSaveSystem.ListSlots(blocked));
                Assert.IsFalse(GameSaveSystem.Delete(slot.slotId, blocked));
            }
            finally
            {
                RemoveDir(dir);
            }
        }

        [Test]
        public void CopiedOrRenamedSaveFileIsItsOwnSlotAndCanBeDeleted()
        {
            var dir = NewTempDir();
            try
            {
                var slot = GameSaveSystem.CreateSlot("Original", dir);
                var main = System.IO.Path.Combine(dir, slot.slotId + ".json");
                System.IO.File.Copy(main, System.IO.Path.Combine(dir, slot.slotId + " - Copy (2).json"));
                System.IO.File.Move(main, System.IO.Path.Combine(dir, "renamed dive.json"));

                var listed = GameSaveSystem.ListSlots(dir);
                Assert.AreEqual(2, listed.Count);
                Assert.AreNotEqual(listed[0].slotId, listed[1].slotId);
                foreach (var entry in listed)
                    Assert.IsTrue(GameSaveSystem.Delete(entry.slotId, dir), entry.slotId);
                Assert.AreEqual(0, GameSaveSystem.ListSlots(dir).Count);
                Assert.AreEqual(0, System.IO.Directory.GetFiles(dir).Length);
            }
            finally
            {
                RemoveDir(dir);
            }
        }

        [Test]
        public void OldSaveWithoutNewFieldsStillLoads()
        {
            var dir = NewTempDir();
            try
            {
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "slot_old.json"),
                    "{\"slotId\":\"slot_old\",\"slotName\":\"Dive 1\",\"coins\":55,\"zone1Health\":0.3,\"discoveredTrashNames\":[\"SO_TrashType_Cup\"]}");
                var loaded = GameSaveSystem.Load("slot_old", dir);
                Assert.IsNotNull(loaded);
                Assert.AreEqual(55, loaded.coins);
                Assert.AreEqual(0f, loaded.playerHealth);
                Assert.AreEqual(0f, loaded.ivanAir);
                Assert.IsEmpty(loaded.spilledTrash);
                Assert.IsEmpty(loaded.discoveredTrashCounts);
                Assert.AreEqual(0.3f, SaveSlotRules.EffectiveZoneHealth(loaded.zone1Health, ZoneId.Lagoon, loaded.spilledTrash), 0.0001f);
            }
            finally
            {
                RemoveDir(dir);
            }
        }

        [Test]
        public void SpilledTrashRoundTripsThroughTheSaveFile()
        {
            var dir = NewTempDir();
            try
            {
                var slot = GameSaveSystem.CreateSlot("Spill", dir);
                slot.zone1Health = 0.7f;
                slot.spilledTrash.Add(new SpilledTrashSave { typeName = "SO_TrashType_Cup", zone = ZoneId.Lagoon, position = new Vector3(1f, -3f, 40f), rotation = Quaternion.Euler(0f, 90f, 0f), zoneHealthTaken = 0.05f });
                slot.spilledTrash.Add(new SpilledTrashSave { typeName = "SO_TrashType_Straw", zone = ZoneId.CoralGarden, position = new Vector3(2f, -6f, 150f), zoneHealthTaken = 0.04f });
                slot.discoveredTrashNames.Add("SO_TrashType_Cup");
                slot.discoveredTrashCounts.Add(7);
                slot.playerHealth = 42f;
                slot.ivanAir = 33f;
                GameSaveSystem.Save(slot, dir);

                var loaded = GameSaveSystem.Load(slot.slotId, dir);
                Assert.AreEqual(2, loaded.spilledTrash.Count);
                Assert.AreEqual("SO_TrashType_Cup", loaded.spilledTrash[0].typeName);
                Assert.AreEqual(ZoneId.CoralGarden, loaded.spilledTrash[1].zone);
                Assert.AreEqual(40f, loaded.spilledTrash[0].position.z, 0.001f);
                Assert.AreEqual(90f, loaded.spilledTrash[0].rotation.eulerAngles.y, 0.01f);
                Assert.AreEqual(7, loaded.discoveredTrashCounts[0]);
                Assert.AreEqual(42f, loaded.playerHealth, 0.001f);
                Assert.AreEqual(33f, loaded.ivanAir, 0.001f);
                Assert.AreEqual(0.75f, SaveSlotRules.EffectiveZoneHealth(loaded.zone1Health, ZoneId.Lagoon, loaded.spilledTrash), 0.0001f);
                Assert.AreEqual(1f, SaveSlotRules.EffectiveZoneHealth(0.98f, ZoneId.CoralGarden, loaded.spilledTrash), 0.0001f);
            }
            finally
            {
                RemoveDir(dir);
            }
        }

        [Test]
        public void TrashLogCountsSurviveALoad()
        {
            var host = new GameObject("Log");
            try
            {
                var log = host.AddComponent<ReefRescue.TrashBeach.TrashLog>();
                var cup = UnityEditor.AssetDatabase.LoadAssetAtPath<ReefRescue.TrashBeach.TrashType>("Assets/_Game/TrashBeach/Data/SO_TrashType_Cup.asset");
                log.RestoreFound(cup, 6);
                Assert.IsTrue(log.IsFound(cup));
                Assert.AreEqual(6, log.GetCollectedCount(cup));
                log.RestoreFound(cup, 0);
                Assert.AreEqual(1, log.GetCollectedCount(cup));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void ContinueSummaryStaysShort()
        {
            var slot = new SaveSlotData { slotName = "Dive 2", storyChapter = 3, coins = 12345, zone1Health = 1f, zone2Health = 0.5f, zone3Health = 0f, beachRating = 40f };
            Assert.AreEqual("Dive 2 · Chapter 3 · 50% reef", SaveSlotRules.ContinueSummary(slot));
        }

        [Test]
        public void SpillRestoredFromASaveHoldsTheZoneBackWithoutFreeHealth()
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var zoneGo = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Reef/Prefabs/P_Zone1_Reef.prefab"));
            var first = new GameObject("Diver");
            var second = new GameObject("Diver After Load");
            first.transform.position = new Vector3(0f, -4f, 30f);
            try
            {
                var zone = zoneGo.GetComponent<ReefRescue.Reef.ZoneHealth>();
                zone.Init(UnityEditor.AssetDatabase.LoadAssetAtPath<ReefRescue.Reef.ZoneSettings>("Assets/_Game/Reef/Data/SO_ZoneSettings.asset"));
                foreach (var spot in zone.Spots) zone.Plant(spot);
                var before = zone.Value;

                ReefRescue.TrashBeach.TrashSpill MakeSpill(GameObject host)
                {
                    var spill = host.AddComponent<ReefRescue.TrashBeach.TrashSpill>();
                    var collector = host.GetComponent<ReefRescue.TrashBeach.TrashCollector>();
                    var soCollector = new UnityEditor.SerializedObject(collector);
                    soCollector.FindProperty("settings").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<ReefRescue.TrashBeach.BagSettings>("Assets/_Game/TrashBeach/Data/SO_Bag.asset");
                    soCollector.ApplyModifiedPropertiesWithoutUndo();
                    var soSpill = new UnityEditor.SerializedObject(spill);
                    soSpill.FindProperty("settings").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<ReefRescue.TrashBeach.SpillSettings>("Assets/_Game/TrashBeach/Data/SO_Spill.asset");
                    soSpill.ApplyModifiedPropertiesWithoutUndo();
                    typeof(ReefRescue.TrashBeach.TrashCollector).GetMethod("Awake", flags).Invoke(collector, null);
                    typeof(ReefRescue.TrashBeach.TrashSpill).GetMethod("Awake", flags).Invoke(spill, null);
                    spill.RegisterZone(zone);
                    return spill;
                }

                var original = MakeSpill(first);
                var bag = UnityEditor.AssetDatabase.LoadAssetAtPath<ReefRescue.TrashBeach.TrashType>("Assets/_Game/TrashBeach/Data/SO_TrashType_PlasticBag.asset");
                first.GetComponent<ReefRescue.TrashBeach.TrashCollector>().RestoreBagItems(new[] { bag, bag });
                original.Spill(first.transform.position);
                var heldBack = original.ZoneHealthHeldBack(ZoneId.Lagoon);
                var afterSpill = zone.Value;
                var saved = original.Snapshot();
                Assert.AreEqual(2, saved.Count);
                foreach (var item in Object.FindObjectsByType<ReefRescue.TrashBeach.TrashItem>(FindObjectsInactive.Include))
                    if (item.IsSpilled) Object.DestroyImmediate(item.gameObject);

                var restored = MakeSpill(second);
                restored.Restore(saved, new System.Collections.Generic.Dictionary<string, ReefRescue.TrashBeach.TrashType> { { bag.name, bag } });
                Assert.AreEqual(2, restored.SpilledCount);
                Assert.AreEqual(afterSpill, zone.Value, 0.0001f, "Loading must not give the held-back health for free");
                Assert.AreEqual(heldBack, restored.ZoneHealthHeldBack(ZoneId.Lagoon), 0.0001f);

                var recover = typeof(ReefRescue.TrashBeach.TrashSpill).GetMethod("OnRecovered", flags);
                foreach (var item in Object.FindObjectsByType<ReefRescue.TrashBeach.TrashItem>(FindObjectsInactive.Include))
                {
                    if (!item.IsSpilled) continue;
                    Assert.AreEqual(saved[0].position.y, item.transform.position.y, 1f);
                    recover.Invoke(restored, new object[] { item });
                    Object.DestroyImmediate(item.gameObject);
                }
                Assert.AreEqual(before, zone.Value, 0.0001f);
            }
            finally
            {
                foreach (var item in Object.FindObjectsByType<ReefRescue.TrashBeach.TrashItem>(FindObjectsInactive.Include))
                    if (item.IsSpilled) Object.DestroyImmediate(item.gameObject);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(zoneGo);
            }
        }
    }
}
