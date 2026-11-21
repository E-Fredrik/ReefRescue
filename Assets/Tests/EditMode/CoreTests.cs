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
    }
}
