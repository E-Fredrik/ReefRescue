using NUnit.Framework;
using ReefRescue.Core;
using ReefRescue.Creatures;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class CreatureTests
    {
        const float Tolerance = 1e-4f;

        static ZoneBounds LagoonBox(Quaternion rotation)
        {
            return new ZoneBounds(new Vector3(0f, -5f, 50f), rotation, new Vector3(20f, 6f, 20f), 4f, 1.5f, 0f, 1.5f);
        }

        static ZoneBounds LagoonBox() => LagoonBox(Quaternion.identity);

        static readonly FlockWeights OnlySeparation = new FlockWeights(3f, 1f, 1f, 0f, 0f);
        static readonly FlockWeights OnlyCohesion = new FlockWeights(3f, 0.01f, 0f, 0f, 1f);
        static readonly FlockWeights OnlyAlignment = new FlockWeights(3f, 0.01f, 0f, 1f, 0f);

        [Test]
        public void ZoneContainsItsCentre()
        {
            Assert.IsTrue(LagoonBox().Contains(new Vector3(0f, -5f, 52f)));
        }

        [Test]
        public void ZoneDoesNotContainPointsOutsideTheBox()
        {
            var zone = LagoonBox();
            Assert.IsFalse(zone.Contains(new Vector3(11f, -5f, 50f)));
            Assert.IsFalse(zone.Contains(new Vector3(0f, -9f, 50f)));
            Assert.IsFalse(zone.Contains(new Vector3(0f, -5f, 61f)));
        }

        [Test]
        public void ZoneKeepsTheShoreSideClear()
        {
            var zone = LagoonBox();
            Assert.IsFalse(zone.Contains(new Vector3(0f, -5f, 41f)), "Inside the box but within the shore margin");
            Assert.IsTrue(zone.Contains(new Vector3(0f, -5f, 45f)), "Just past the shore margin");
        }

        [Test]
        public void ZoneKeepsCreaturesBelowTheSurfaceDepth()
        {
            var zone = LagoonBox(Quaternion.identity);
            var tall = new ZoneBounds(new Vector3(0f, -2f, 50f), Quaternion.identity, new Vector3(20f, 6f, 20f), 4f, 1.5f, 0f, 1.5f);
            Assert.AreEqual(-1.5f, zone.CeilingY, Tolerance);
            Assert.IsTrue(tall.Contains(new Vector3(0f, -2f, 50f)));
            Assert.IsFalse(tall.Contains(new Vector3(0f, -1f, 50f)), "Inside the box but less than 1.5 m below the surface");
        }

        [Test]
        public void ClampInsideBringsAFarPointBackIntoTheZone()
        {
            var zone = LagoonBox();
            foreach (var far in new[] { new Vector3(100f, 30f, -100f), new Vector3(-50f, -50f, 200f), new Vector3(0f, -5f, 30f) })
            {
                Assert.IsTrue(zone.Contains(zone.ClampInside(far)), $"Clamped {far}");
            }
        }

        [Test]
        public void SteerInsideIsZeroDeepInsideTheZone()
        {
            Assert.AreEqual(Vector3.zero, LagoonBox().SteerInside(new Vector3(0f, -5f, 52f)));
        }

        [Test]
        public void SteerInsidePointsBackFromEachEdge()
        {
            var zone = LagoonBox();
            Assert.Less(zone.SteerInside(new Vector3(9.5f, -5f, 52f)).x, 0f, "Near the +X wall");
            Assert.Greater(zone.SteerInside(new Vector3(-9.5f, -5f, 52f)).x, 0f, "Near the -X wall");
            Assert.Greater(zone.SteerInside(new Vector3(0f, -7.8f, 52f)).y, 0f, "Near the floor");
            Assert.Less(zone.SteerInside(new Vector3(0f, -5f, 59.5f)).z, 0f, "Near the far wall");
        }

        [Test]
        public void SteerInsidePushesAwayFromTheShore()
        {
            var zone = LagoonBox();
            var steer = zone.SteerInside(new Vector3(0f, -5f, 44.5f));
            Assert.Greater(Vector3.Dot(steer, -zone.ShoreDirection), 0f);
        }

        [Test]
        public void SteerInsidePushesDownNearTheSurface()
        {
            var tall = new ZoneBounds(new Vector3(0f, -2f, 50f), Quaternion.identity, new Vector3(20f, 6f, 20f), 4f, 1.5f, 0f, 1.5f);
            Assert.Less(tall.SteerInside(new Vector3(0f, -2f, 52f)).y, 0f);
        }

        [Test]
        public void RotatedZoneMovesItsShoreSide()
        {
            var zone = LagoonBox(Quaternion.Euler(0f, 90f, 0f));
            Assert.AreEqual(-1f, zone.ShoreDirection.x, Tolerance);
            Assert.IsFalse(zone.Contains(new Vector3(-9f, -5f, 50f)), "West side is now the shore");
            Assert.IsTrue(zone.Contains(new Vector3(9f, -5f, 50f)));
        }

        [Test]
        public void PointAtAlwaysLandsInsideTheZone()
        {
            var zone = LagoonBox(Quaternion.Euler(0f, 30f, 0f));
            for (int u = 0; u <= 4; u++)
            {
                for (int v = 0; v <= 4; v++)
                {
                    for (int w = 0; w <= 4; w++)
                    {
                        var point = zone.PointAt(u / 4f, v / 4f, w / 4f);
                        Assert.IsTrue(zone.Contains(point), $"PointAt({u / 4f}, {v / 4f}, {w / 4f}) = {point}");
                    }
                }
            }
        }

        [Test]
        public void SeparationPushesCloseFishApart()
        {
            var positions = new[] { Vector3.zero, new Vector3(0.2f, 0f, 0f) };
            var velocities = new[] { Vector3.forward, Vector3.forward };
            var steer = SchoolSteering.Flock(0, positions, velocities, OnlySeparation);
            Assert.Less(steer.x, 0f);
        }

        [Test]
        public void CohesionPullsTowardTheGroup()
        {
            var positions = new[] { Vector3.zero, new Vector3(2f, 0f, 0f), new Vector3(2f, 0f, 1f) };
            var velocities = new[] { Vector3.forward, Vector3.forward, Vector3.forward };
            var steer = SchoolSteering.Flock(0, positions, velocities, OnlyCohesion);
            Assert.AreEqual(2f, steer.x, Tolerance);
            Assert.AreEqual(0.5f, steer.z, Tolerance);
        }

        [Test]
        public void AlignmentTurnsTowardNeighbourHeading()
        {
            var positions = new[] { Vector3.zero, new Vector3(1f, 0f, 0f) };
            var velocities = new[] { Vector3.forward, Vector3.right };
            var steer = SchoolSteering.Flock(0, positions, velocities, OnlyAlignment);
            Assert.AreEqual(1f, steer.x, Tolerance);
            Assert.AreEqual(-1f, steer.z, Tolerance);
        }

        [Test]
        public void FishBeyondTheNeighbourRadiusAreIgnored()
        {
            var positions = new[] { Vector3.zero, new Vector3(10f, 0f, 0f) };
            var velocities = new[] { Vector3.forward, Vector3.right };
            var weights = new FlockWeights(3f, 1f, 1f, 1f, 1f);
            Assert.AreEqual(Vector3.zero, SchoolSteering.Flock(0, positions, velocities, weights));
        }

        [Test]
        public void ClampSpeedKeepsFishBetweenMinAndMax()
        {
            Assert.AreEqual(0.4f, SchoolSteering.ClampSpeed(Vector3.forward * 0.1f, 0.4f, 1.1f, Vector3.forward).magnitude, Tolerance);
            Assert.AreEqual(1.1f, SchoolSteering.ClampSpeed(Vector3.forward * 5f, 0.4f, 1.1f, Vector3.forward).magnitude, Tolerance);
            Assert.AreEqual(0.7f, SchoolSteering.ClampSpeed(Vector3.forward * 0.7f, 0.4f, 1.1f, Vector3.forward).magnitude, Tolerance);
        }

        [Test]
        public void ClampSpeedUsesTheFallbackWhenStopped()
        {
            var velocity = SchoolSteering.ClampSpeed(Vector3.zero, 0.4f, 1.1f, Vector3.right * 3f);
            Assert.AreEqual(0.4f, velocity.x, Tolerance);
            Assert.AreEqual(0f, velocity.z, Tolerance);
        }

        [Test]
        public void LimitPitchStopsFishSwimmingStraightUp()
        {
            var limited = SchoolSteering.LimitPitch(new Vector3(0f, 1f, 0.1f), 25f);
            float pitch = Mathf.Atan2(limited.y, new Vector2(limited.x, limited.z).magnitude) * Mathf.Rad2Deg;
            Assert.AreEqual(25f, pitch, 0.01f);
            Assert.AreEqual(new Vector3(0f, 1f, 0.1f).magnitude, limited.magnitude, Tolerance);
        }

        [Test]
        public void LimitPitchLeavesLevelSwimmingAlone()
        {
            var level = new Vector3(0.3f, 0.1f, 0.8f);
            var limited = SchoolSteering.LimitPitch(level, 25f);
            Assert.AreEqual(level.x, limited.x, Tolerance);
            Assert.AreEqual(level.y, limited.y, Tolerance);
            Assert.AreEqual(level.z, limited.z, Tolerance);
        }

        [Test]
        public void WanderStaysWithinUnitRange()
        {
            for (int i = 0; i < 50; i++)
            {
                var wander = SchoolSteering.Wander(i * 3.1f, i * 0.7f, 0.2f);
                Assert.LessOrEqual(Mathf.Abs(wander.x), 1.05f);
                Assert.LessOrEqual(Mathf.Abs(wander.y), 0.35f * 1.05f);
                Assert.LessOrEqual(Mathf.Abs(wander.z), 1.05f);
            }
        }

        [Test]
        public void JellyfishLiftsOnlyWhileTheBellContracts()
        {
            Assert.AreEqual(0f, JellyfishPulse.Lift(0f), Tolerance);
            Assert.AreEqual(1f, JellyfishPulse.Lift(0.125f), Tolerance);
            Assert.AreEqual(0f, JellyfishPulse.Lift(0.25f), Tolerance);
            Assert.AreEqual(0f, JellyfishPulse.Lift(0.6f), Tolerance);
        }

        [Test]
        public void JellyfishLiftRepeatsEveryPulse()
        {
            Assert.AreEqual(JellyfishPulse.Lift(0.1f), JellyfishPulse.Lift(1.1f), Tolerance);
            Assert.AreEqual(JellyfishPulse.Lift(0.1f), JellyfishPulse.Lift(-0.9f), Tolerance);
        }

        [Test]
        public void JellyfishAverageLiftMatchesThePulseCurve()
        {
            const int steps = 10000;
            float sum = 0f;
            for (int i = 0; i < steps; i++)
            {
                sum += JellyfishPulse.Lift((i + 0.5f) / steps);
            }
            Assert.AreEqual(JellyfishPulse.AverageLift, sum / steps, 1e-3f);
        }

        [Test]
        public void DefaultJellyfishSettingsHoverInPlace()
        {
            var settings = ScriptableObject.CreateInstance<JellyfishMovementSettings>();
            float netRise = settings.PulseLift * JellyfishPulse.AverageLift - settings.SinkSpeed;
            Object.DestroyImmediate(settings);
            Assert.AreEqual(0f, netRise, 0.002f);
        }

        [Test]
        public void StingIsReadyBeforeTheFirstStrike()
        {
            Assert.IsTrue(new StingCooldown(1.5f).IsReady(0f));
        }

        [Test]
        public void StingWaitsForTheCooldownBetweenStrikes()
        {
            var cooldown = new StingCooldown(1.5f);
            Assert.IsTrue(cooldown.TryStrike(10f));
            Assert.IsFalse(cooldown.TryStrike(10.5f));
            Assert.IsFalse(cooldown.TryStrike(11.49f));
            Assert.IsTrue(cooldown.TryStrike(11.5f));
        }

        [Test]
        public void StingCooldownReportsTimeRemaining()
        {
            var cooldown = new StingCooldown(1.5f);
            cooldown.TryStrike(2f);
            Assert.AreEqual(1f, cooldown.RemainingAt(2.5f), Tolerance);
            Assert.AreEqual(0f, cooldown.RemainingAt(5f), Tolerance);
        }

        [Test]
        public void StingReachesOnlyWithinItsRadius()
        {
            var centre = new Vector3(0f, 1f, 0f);
            Assert.IsTrue(StingCooldown.InReach(centre, 0.35f, new Vector3(0.3f, 1f, 0f)));
            Assert.IsTrue(StingCooldown.InReach(centre, 0.35f, new Vector3(0f, 1.34f, 0f)));
            Assert.IsFalse(StingCooldown.InReach(centre, 0.35f, new Vector3(0.36f, 1f, 0f)));
        }

        [Test]
        public void ClosestPointOnCapsuleFindsTheSideOfTheBody()
        {
            var closest = StingCooldown.ClosestPointOnCapsule(new Vector3(2f, 1f, 0f), Vector3.zero, new Vector3(0f, 2f, 0f), 0.5f);
            Assert.AreEqual(0.5f, closest.x, Tolerance);
            Assert.AreEqual(1f, closest.y, Tolerance);
        }

        [Test]
        public void ClosestPointOnCapsuleFindsTheRoundedEnds()
        {
            var above = StingCooldown.ClosestPointOnCapsule(new Vector3(0f, 5f, 0f), Vector3.zero, new Vector3(0f, 2f, 0f), 0.5f);
            Assert.AreEqual(2.5f, above.y, Tolerance);
            var inside = new Vector3(0.1f, 1f, 0f);
            Assert.AreEqual(inside, StingCooldown.ClosestPointOnCapsule(inside, Vector3.zero, new Vector3(0f, 2f, 0f), 0.5f));
        }

        [Test]
        public void JellyfishStingsThroughTheCharacterControllerCapsule()
        {
            var playerStats = ScriptableObject.CreateInstance<PlayerStats>();
            playerStats.maxHealth = 100f;
            var player = new GameObject("Player", typeof(CharacterController), typeof(PlayerHealth));
            var capsule = player.GetComponent<CharacterController>();
            capsule.height = 1.8f;
            capsule.radius = 0.3f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            var health = player.GetComponent<PlayerHealth>();
            health.Init(playerStats);
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var jelly = new GameObject("Jellyfish");
            var sting = jelly.AddComponent<JellyfishSting>();
            sting.Init(stats);
            sting.SetTarget(health);

            try
            {
                jelly.transform.position = new Vector3(0.6f, 1.4f, 0f);
                sting.Tick(0f, 0.02f);
                Assert.AreEqual(100f - stats.JellyfishStingDamage, health.Current, Tolerance, "Tentacles 0.3 m from the side of the body");

                jelly.transform.position = new Vector3(1.5f, 1.4f, 0f);
                sting.Tick(10f, 0.02f);
                Assert.AreEqual(100f - stats.JellyfishStingDamage, health.Current, Tolerance, "Tentacles 1.2 m away");
            }
            finally
            {
                Object.DestroyImmediate(jelly);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(stats);
                Object.DestroyImmediate(playerStats);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void JellyfishStingDamagesThePlayerOncePerCooldown()
        {
            var playerStats = ScriptableObject.CreateInstance<PlayerStats>();
            playerStats.maxHealth = 100f;
            var player = new GameObject("Player", typeof(PlayerHealth));
            var health = player.GetComponent<PlayerHealth>();
            health.Init(playerStats);
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var jelly = new GameObject("Jellyfish");
            jelly.transform.position = new Vector3(0f, 0.2f, 0f);
            var sting = jelly.AddComponent<JellyfishSting>();
            sting.Init(stats);
            sting.SetTarget(health);
            int stings = 0;
            sting.Stung += _ => stings++;

            try
            {
                player.transform.position = new Vector3(0.2f, 0f, 0f);
                sting.Tick(0f, 0.02f);
                sting.Tick(0.5f, 0.02f);
                Assert.AreEqual(100f - stats.JellyfishStingDamage, health.Current, Tolerance);
                Assert.AreEqual(1, stings);

                sting.Tick(stats.JellyfishStingCooldownSeconds, 0.02f);
                Assert.AreEqual(100f - 2f * stats.JellyfishStingDamage, health.Current, Tolerance);

                player.transform.position = new Vector3(5f, 0f, 0f);
                sting.Tick(10f, 0.02f);
                Assert.AreEqual(2, stings);
            }
            finally
            {
                Object.DestroyImmediate(jelly);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(stats);
                Object.DestroyImmediate(playerStats);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void JellyfishDoesNotStingAPlayerWhoIsAlreadyDown()
        {
            var playerStats = ScriptableObject.CreateInstance<PlayerStats>();
            playerStats.maxHealth = 5f;
            var player = new GameObject("Player", typeof(PlayerHealth));
            var health = player.GetComponent<PlayerHealth>();
            health.Init(playerStats);
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var jelly = new GameObject("Jellyfish");
            jelly.transform.position = new Vector3(0f, 0.2f, 0f);
            var sting = jelly.AddComponent<JellyfishSting>();
            sting.Init(stats);
            sting.SetTarget(health);
            int stings = 0;
            sting.Stung += _ => stings++;

            try
            {
                sting.Tick(0f, 0.02f);
                Assert.IsTrue(health.IsDown);
                sting.Tick(10f, 0.02f);
                Assert.AreEqual(1, stings);
            }
            finally
            {
                Object.DestroyImmediate(jelly);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(stats);
                Object.DestroyImmediate(playerStats);
                GameEvents.ClearListeners();
            }
        }
    }
}
