using NUnit.Framework;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class PlayerTests
    {
        GameObject player;

        [TearDown]
        public void TearDown()
        {
            if (player) Object.DestroyImmediate(player);
        }

        [Test]
        public void SpeedMultiplierStartsAtOne()
        {
            player = new GameObject("Player", typeof(SwimController));
            Assert.AreEqual(1f, player.GetComponent<SwimController>().SpeedMultiplier);
        }

        [TestCase(1.5f, 1.5f)]
        [TestCase(0f, 0f)]
        [TestCase(-2f, 0f)]
        public void SetSpeedMultiplierNeverGoesBelowZero(float given, float expected)
        {
            player = new GameObject("Player", typeof(SwimController));
            var swim = player.GetComponent<SwimController>();
            swim.SetSpeedMultiplier(given);
            Assert.AreEqual(expected, swim.SpeedMultiplier);
        }

        [TestCase(-0.1f, true)]
        [TestCase(0f, false)]
        [TestCase(2f, false)]
        public void BelowSurfaceOnlyUnderTheWaterLine(float y, bool expected)
        {
            Assert.AreEqual(expected, SwimController.IsBelowSurface(y, 0f));
        }

        [Test]
        public void ForwardInputMovesAlongFacing()
        {
            var velocity = SwimController.PlanarVelocity(Quaternion.Euler(0f, 90f, 0f), Vector2.up, 3f);
            Assert.AreEqual(3f, velocity.x, 1e-4f);
            Assert.AreEqual(0f, velocity.z, 1e-4f);
        }

        [Test]
        public void DiagonalInputIsNotFaster()
        {
            var velocity = SwimController.PlanarVelocity(Quaternion.identity, new Vector2(1f, 1f), 3f);
            Assert.AreEqual(3f, velocity.magnitude, 1e-4f);
        }

        [Test]
        public void PlanarVelocityStaysLevel()
        {
            var velocity = SwimController.PlanarVelocity(Quaternion.Euler(-60f, 0f, 0f), Vector2.up, 3f);
            Assert.AreEqual(0f, velocity.y, 1e-4f);
        }

        [Test]
        public void NoInputMeansNoMovement()
        {
            Assert.AreEqual(Vector3.zero, SwimController.PlanarVelocity(Quaternion.identity, Vector2.zero, 3f));
        }

        [TestCase(true, 0f, 1f, true)]
        [TestCase(true, 0f, 0f, false)]
        [TestCase(false, 0f, 1f, false)]
        [TestCase(true, 0.05f, 0.05f, false)]
        public void ArmsStrokeOnlyWhenSwimmingAndMoving(bool swimming, float x, float y, bool expected)
        {
            Assert.AreEqual(expected, DiverArms.IsStroking(swimming, new Vector2(x, y)));
        }
    }
}
