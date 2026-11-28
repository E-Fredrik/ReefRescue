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
    }
}
