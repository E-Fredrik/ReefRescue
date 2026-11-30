using System.Linq;
using NUnit.Framework;
using ReefRescue.Core;
using ReefRescue.Creatures;
using ReefRescue.Player;
using ReefRescue.Townsfolk;
using UnityEngine;
using UnityEngine.SceneManagement;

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

        [Test]
        public void InflateStateStartsDeflated()
        {
            var state = new InflateState();
            Assert.AreEqual(0f, state.Value, Tolerance);
            Assert.IsTrue(state.IsDeflated);
        }

        [Test]
        public void PufferfishPuffsUpQuickly()
        {
            var state = new InflateState();
            state.SetTarget(1f);
            state.Step(0.15f, 0.3f, 2.5f);
            Assert.AreEqual(0.5f, state.Value, Tolerance);
            state.Step(0.15f, 0.3f, 2.5f);
            Assert.IsTrue(state.IsFullyInflated);
        }

        [Test]
        public void PufferfishDeflatesSlowly()
        {
            var state = new InflateState();
            state.Snap(1f);
            state.SetTarget(0f);
            state.Step(1.25f, 0.3f, 2.5f);
            Assert.AreEqual(0.5f, state.Value, Tolerance);
            state.Step(1.25f, 0.3f, 2.5f);
            Assert.IsTrue(state.IsDeflated);
        }

        [Test]
        public void InflateStateNeverOvershoots()
        {
            var state = new InflateState();
            state.SetTarget(1f);
            state.Step(10f, 0.3f, 2.5f);
            Assert.AreEqual(1f, state.Value, Tolerance);
            state.SetTarget(5f);
            Assert.AreEqual(1f, state.Target, Tolerance);
            state.SetTarget(-3f);
            Assert.AreEqual(0f, state.Target, Tolerance);
        }

        [Test]
        public void InflateStateCanTurnAroundHalfway()
        {
            var state = new InflateState();
            state.SetTarget(1f);
            state.Step(0.15f, 0.3f, 2.5f);
            state.SetTarget(0f);
            state.Step(0.25f, 0.3f, 2.5f);
            Assert.AreEqual(0.4f, state.Value, Tolerance);
        }

        [Test]
        public void EasedInflationIsSmoothAtBothEnds()
        {
            var state = new InflateState();
            state.Snap(0.05f);
            Assert.Less(state.Eased, 0.05f);
            state.Snap(0.5f);
            Assert.AreEqual(0.5f, state.Eased, Tolerance);
            state.Snap(0.95f);
            Assert.Greater(state.Eased, 0.95f);
        }

        [Test]
        public void PufferfishInflateDrivesTheInflateShapeKey()
        {
            var mesh = new Mesh();
            mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2 };
            mesh.AddBlendShapeFrame("Inflate", 100f, new[] { Vector3.one, Vector3.one, Vector3.one }, null, null);
            var fish = new GameObject("Pufferfish");
            var skin = fish.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            var puffer = fish.AddComponent<PufferfishInflate>();
            var stats = ScriptableObject.CreateInstance<CreatureStats>();

            try
            {
                puffer.Init(stats);
                Assert.IsTrue(puffer.HasBlendShape);
                Assert.AreEqual(0f, skin.GetBlendShapeWeight(0), Tolerance);

                puffer.SetInflated(true);
                puffer.Tick(stats.PufferfishInflateSeconds);
                Assert.AreEqual(100f, skin.GetBlendShapeWeight(0), 1e-3f);

                puffer.SetInflated(false);
                puffer.Tick(stats.PufferfishDeflateSeconds * 0.5f);
                Assert.AreEqual(50f, skin.GetBlendShapeWeight(0), 1e-3f);

                puffer.Tick(stats.PufferfishDeflateSeconds);
                Assert.AreEqual(0f, skin.GetBlendShapeWeight(0), 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(fish);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(stats);
            }
        }

        [Test]
        public void PufferfishOverridesAShapeKeyWrittenByTheSwimClip()
        {
            var mesh = new Mesh();
            mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2 };
            mesh.AddBlendShapeFrame("Inflate", 100f, new[] { Vector3.one, Vector3.one, Vector3.one }, null, null);
            var fish = new GameObject("Pufferfish");
            var skin = fish.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            var puffer = fish.AddComponent<PufferfishInflate>();
            var stats = ScriptableObject.CreateInstance<CreatureStats>();

            try
            {
                puffer.Init(stats);
                skin.SetBlendShapeWeight(0, 100f);
                puffer.Tick(0f);
                Assert.AreEqual(0f, skin.GetBlendShapeWeight(0), 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(fish);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(stats);
            }
        }

        [Test]
        public void ArmorDoesNothingUntilItIsBought()
        {
            var armor = new ArmorDurability(60f);
            Assert.IsFalse(armor.IsOwned);
            Assert.IsFalse(armor.TryBlock(10f, out _));
        }

        [Test]
        public void ArmorBlocksHitsAndWearsDown()
        {
            var armor = new ArmorDurability(60f);
            armor.Equip();
            Assert.IsTrue(armor.TryBlock(15f, out bool broke));
            Assert.IsFalse(broke);
            Assert.AreEqual(45f, armor.Current, Tolerance);
            Assert.AreEqual(0.75f, armor.Normalized, Tolerance);
        }

        [Test]
        public void ArmorBlocksTheHitThatBreaksIt()
        {
            var armor = new ArmorDurability(20f);
            armor.Equip();
            Assert.IsTrue(armor.TryBlock(15f, out _));
            Assert.IsTrue(armor.TryBlock(15f, out bool broke), "The breaking hit is still blocked");
            Assert.IsTrue(broke);
            Assert.IsTrue(armor.IsBroken);
            Assert.AreEqual(0f, armor.Current, Tolerance);
            Assert.IsFalse(armor.TryBlock(15f, out _), "Broken armor no longer blocks");
        }

        [Test]
        public void BrokenArmorCanBeRepairedOrRebought()
        {
            var armor = new ArmorDurability(20f);
            armor.Equip();
            armor.TryBlock(25f, out _);
            Assert.IsTrue(armor.Repair());
            Assert.IsTrue(armor.IsProtecting);
            Assert.AreEqual(20f, armor.Current, Tolerance);
            armor.TryBlock(25f, out _);
            armor.Equip();
            Assert.AreEqual(20f, armor.Current, Tolerance);
        }

        [Test]
        public void ArmorThatIsNotOwnedCannotBeRepaired()
        {
            var armor = new ArmorDurability(20f);
            Assert.IsFalse(armor.Repair());
            armor.Equip();
            Assert.IsFalse(armor.Repair(), "Already at full durability");
            armor.Remove();
            Assert.IsFalse(armor.IsOwned);
            Assert.IsFalse(armor.TryBlock(5f, out _));
        }

        [Test]
        public void ArmorComponentRaisesBlockedAndBroke()
        {
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var player = new GameObject("Player");
            var armor = player.AddComponent<Armor>();
            int blocked = 0;
            int broke = 0;
            try
            {
                armor.Init(stats);
                armor.Blocked += _ => blocked++;
                armor.Broke += () => broke++;
                armor.Equip();
                for (int i = 0; i < 10 && armor.IsProtecting; i++)
                {
                    armor.TryBlock(stats.PufferfishSpikeDamage);
                }
                Assert.AreEqual(Mathf.CeilToInt(stats.ArmorMaxDurability / stats.PufferfishSpikeDamage), blocked);
                Assert.AreEqual(1, broke);
                Assert.IsTrue(armor.IsBroken);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(stats);
            }
        }

        [Test]
        public void ArmorStopsTheJellyfishSting()
        {
            var playerStats = ScriptableObject.CreateInstance<PlayerStats>();
            playerStats.maxHealth = 100f;
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var player = new GameObject("Player", typeof(PlayerHealth), typeof(Armor));
            var health = player.GetComponent<PlayerHealth>();
            health.Init(playerStats);
            var armor = player.GetComponent<Armor>();
            armor.Init(stats);
            armor.Equip();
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
                Assert.AreEqual(1, stings);
                Assert.AreEqual(100f, health.Current, Tolerance);
                Assert.AreEqual(stats.ArmorMaxDurability - stats.JellyfishStingDamage, armor.Durability, Tolerance);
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
        public void PlayerTargetLetsDamageThroughBrokenArmor()
        {
            var playerStats = ScriptableObject.CreateInstance<PlayerStats>();
            playerStats.maxHealth = 100f;
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var player = new GameObject("Player", typeof(PlayerHealth), typeof(Armor));
            var health = player.GetComponent<PlayerHealth>();
            health.Init(playerStats);
            var armor = player.GetComponent<Armor>();
            armor.Init(stats);
            armor.Equip();
            var target = new PlayerTarget(health);

            try
            {
                Assert.IsFalse(target.Hurt(stats.ArmorMaxDurability), "Blocked by full armor, which breaks");
                Assert.AreEqual(100f, health.Current, Tolerance);
                Assert.IsTrue(armor.IsBroken);
                Assert.IsTrue(target.Hurt(10f));
                Assert.AreEqual(90f, health.Current, Tolerance);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(stats);
                Object.DestroyImmediate(playerStats);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void PuffTriggerStaysPuffedBrieflyAfterThePlayerLeaves()
        {
            var trigger = new PuffTrigger();
            Assert.IsFalse(trigger.ShouldPuff(false, 0f, 1.5f));
            Assert.IsTrue(trigger.ShouldPuff(true, 1f, 1.5f));
            Assert.IsTrue(trigger.ShouldPuff(false, 2f, 1.5f));
            Assert.IsTrue(trigger.ShouldPuff(false, 2.5f, 1.5f));
            Assert.IsFalse(trigger.ShouldPuff(false, 2.6f, 1.5f));
        }

        static GameObject NewPufferfish(CreatureStats stats, out PufferfishInflate inflate, out PufferfishSpikes spikes, out Mesh mesh)
        {
            mesh = new Mesh();
            mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2 };
            mesh.AddBlendShapeFrame("Inflate", 100f, new[] { Vector3.one, Vector3.one, Vector3.one }, null, null);
            var fish = new GameObject("Pufferfish");
            fish.AddComponent<SkinnedMeshRenderer>().sharedMesh = mesh;
            inflate = fish.AddComponent<PufferfishInflate>();
            spikes = fish.AddComponent<PufferfishSpikes>();
            inflate.Init(stats);
            spikes.Init(stats);
            return fish;
        }

        [Test]
        public void PufferfishPuffsUpWhenThePlayerComesClose()
        {
            var playerStats = ScriptableObject.CreateInstance<PlayerStats>();
            playerStats.maxHealth = 100f;
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var player = new GameObject("Player", typeof(PlayerHealth));
            var health = player.GetComponent<PlayerHealth>();
            health.Init(playerStats);
            var fish = NewPufferfish(stats, out var inflate, out var spikes, out var mesh);
            spikes.SetTarget(health);
            int puffs = 0;
            spikes.Puffed += () => puffs++;

            try
            {
                player.transform.position = new Vector3(5f, 0f, 0f);
                spikes.Tick(0f);
                Assert.IsFalse(inflate.IsInflated, "Player far away");

                player.transform.position = new Vector3(1f, 0f, 0f);
                spikes.Tick(1f);
                Assert.IsTrue(inflate.IsInflated, "Player within the puff radius");
                Assert.AreEqual(1, puffs);
                Assert.AreEqual(100f, health.Current, Tolerance, "Too far for the spikes");

                player.transform.position = new Vector3(10f, 0f, 0f);
                spikes.Tick(1f + stats.PufferfishStayPuffedSeconds * 0.5f);
                Assert.IsTrue(inflate.IsInflated, "Stays puffed for a moment");
                spikes.Tick(1f + stats.PufferfishStayPuffedSeconds + 0.1f);
                Assert.IsFalse(inflate.IsInflated, "Lets the air out after the player leaves");
            }
            finally
            {
                Object.DestroyImmediate(fish);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(stats);
                Object.DestroyImmediate(playerStats);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void PufferfishSpikesOnlyHurtOnceItIsPuffedUp()
        {
            var playerStats = ScriptableObject.CreateInstance<PlayerStats>();
            playerStats.maxHealth = 100f;
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var player = new GameObject("Player", typeof(PlayerHealth));
            var health = player.GetComponent<PlayerHealth>();
            health.Init(playerStats);
            var fish = NewPufferfish(stats, out var inflate, out var spikes, out var mesh);
            spikes.SetTarget(health);
            int spiked = 0;
            spikes.Spiked += _ => spiked++;

            try
            {
                player.transform.position = new Vector3(0.1f, 0f, 0f);
                spikes.Tick(0f);
                Assert.AreEqual(100f, health.Current, Tolerance, "Not puffed up yet");

                inflate.Tick(stats.PufferfishInflateSeconds);
                spikes.Tick(0.3f);
                Assert.AreEqual(100f - stats.PufferfishSpikeDamage, health.Current, Tolerance);

                spikes.Tick(0.3f + stats.PufferfishSpikeCooldownSeconds * 0.5f);
                Assert.AreEqual(100f - stats.PufferfishSpikeDamage, health.Current, Tolerance, "Still cooling down");

                spikes.Tick(0.3f + stats.PufferfishSpikeCooldownSeconds);
                Assert.AreEqual(100f - 2f * stats.PufferfishSpikeDamage, health.Current, Tolerance);
                Assert.AreEqual(2, spiked);
            }
            finally
            {
                Object.DestroyImmediate(fish);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(stats);
                Object.DestroyImmediate(playerStats);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void ArmorStopsThePufferfishSpikes()
        {
            var playerStats = ScriptableObject.CreateInstance<PlayerStats>();
            playerStats.maxHealth = 100f;
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var player = new GameObject("Player", typeof(PlayerHealth), typeof(Armor));
            var health = player.GetComponent<PlayerHealth>();
            health.Init(playerStats);
            var armor = player.GetComponent<Armor>();
            armor.Init(stats);
            armor.Equip();
            var fish = NewPufferfish(stats, out var inflate, out var spikes, out var mesh);
            spikes.SetTarget(health);

            try
            {
                player.transform.position = new Vector3(0.1f, 0f, 0f);
                spikes.Tick(0f);
                inflate.Tick(stats.PufferfishInflateSeconds);
                spikes.Tick(0.3f);
                Assert.AreEqual(100f, health.Current, Tolerance);
                Assert.AreEqual(stats.ArmorMaxDurability - stats.PufferfishSpikeDamage, armor.Durability, Tolerance);
            }
            finally
            {
                Object.DestroyImmediate(fish);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(stats);
                Object.DestroyImmediate(playerStats);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void DefaultPufferfishPuffsFasterThanItDeflates()
        {
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            try
            {
                Assert.Less(stats.PufferfishInflateSeconds, stats.PufferfishDeflateSeconds);
                Assert.Greater(stats.PufferfishSwimSpeedWhenInflated, 0f);
                Assert.LessOrEqual(stats.PufferfishSwimSpeedWhenInflated, 1f);
            }
            finally
            {
                Object.DestroyImmediate(stats);
            }
        }

        static Townsperson NewTownsperson(string speaker)
        {
            var go = new GameObject(speaker);
            var person = go.AddComponent<Townsperson>();
            person.Init(speaker);
            return person;
        }

        [Test]
        public void TownspersonStartsIdle()
        {
            var person = NewTownsperson("Test Idle Person");
            try
            {
                Assert.IsFalse(person.IsTalking);
            }
            finally
            {
                Object.DestroyImmediate(person.gameObject);
            }
        }

        [Test]
        public void TalkSwitchesBetweenTalkingAndIdle()
        {
            var person = NewTownsperson("Test Talker");
            var changes = new System.Collections.Generic.List<bool>();
            person.TalkingChanged += changes.Add;
            try
            {
                person.Talk(true);
                Assert.IsTrue(person.IsTalking);
                person.Talk(true);
                person.Talk(false);
                Assert.IsFalse(person.IsTalking);
                CollectionAssert.AreEqual(new[] { true, false }, changes, "Repeated calls do not raise the event again");
            }
            finally
            {
                Object.DestroyImmediate(person.gameObject);
            }
        }

        [Test]
        public void TownspersonIsFoundByTheDialogueSpeakerName()
        {
            var sari = NewTownsperson("Test Bu Sari");
            var darto = NewTownsperson("Test Pak Darto");
            try
            {
                Assert.AreSame(sari, Townsperson.Find("Test Bu Sari"));
                Assert.AreSame(darto, Townsperson.Find("  test pak darto "), "Ignores case and spaces around the name");
                Assert.IsNull(Townsperson.Find("Test Pak Hadi"));
                Assert.IsNull(Townsperson.Find(""));
                Assert.IsNull(Townsperson.Find(null));
            }
            finally
            {
                Object.DestroyImmediate(sari.gameObject);
                Object.DestroyImmediate(darto.gameObject);
            }
        }

        [Test]
        public void OnlyTheSpeakerTalks()
        {
            var sari = NewTownsperson("Test Only Sari");
            var hadi = NewTownsperson("Test Only Hadi");
            try
            {
                hadi.Talk(true);
                Townsperson.TalkOnly("Test Only Sari");
                Assert.IsTrue(sari.IsTalking);
                Assert.IsFalse(hadi.IsTalking);
                Townsperson.StopAll();
                Assert.IsFalse(sari.IsTalking);
            }
            finally
            {
                Object.DestroyImmediate(sari.gameObject);
                Object.DestroyImmediate(hadi.gameObject);
            }
        }

        [Test]
        public void FindSkipsTownsfolkThatWereRemoved()
        {
            var person = NewTownsperson("Test Removed Person");
            Object.DestroyImmediate(person.gameObject);
            Assert.IsNull(Townsperson.Find("Test Removed Person"));
        }

        [Test]
        public void PufferfishRoamsFreelyWithoutAggroingPlayer()
        {
            var home = new Vector3(-10f, -5.5f, 52f);
            var patrol = PufferfishSwim.ComputeSteering(home, home, Vector3.forward, null, 1f, 2.5f, false, 7.5f, 1.05f, 3f, 0.8f, 1.7f);
            Assert.AreEqual(1.05f, patrol.magnitude, 0.001f);

            var playerFar = home + new Vector3(5f, 0f, 0f);
            var far = PufferfishSwim.ComputeSteering(home, home, Vector3.forward, playerFar, 1f, 2.5f, false, 7.5f, 1.05f, 3f, 0.8f, 1.7f);
            Assert.AreEqual(patrol, far, "Pufferfish ignores a player outside its wary radius");

            var playerNear = home + new Vector3(2f, 0f, 0f);
            var near = PufferfishSwim.ComputeSteering(home, home, Vector3.forward, playerNear, 1f, 2.5f, false, 7.5f, 1.05f, 3f, 0.8f, 1.7f);
            Assert.AreEqual(-0.8f, near.x, 0.001f, "Pufferfish backs away slowly instead of swimming into a still player");

            var flee = PufferfishSwim.ComputeSteering(home, home, Vector3.forward, playerNear, 1f, 2.5f, true, 7.5f, 1.05f, 3f, 0.8f, 1.7f);
            Assert.AreEqual(-1.7f, flee.x, 0.001f);

            Assert.Greater(CreatureSounds.PufferPuff.samples, 0);
            Assert.Greater(CreatureSounds.PufferHit.samples, 0);
            Assert.Greater(CreatureSounds.JellyZap.samples, 0);
        }

        [Test]
        public void LeaveThresholdsSpreadAcrossTheThinningRange()
        {
            Assert.AreEqual(0.15f, BloomThinning.LeaveThreshold(0f, 0.15f, 1.15f), Tolerance);
            Assert.AreEqual(0.65f, BloomThinning.LeaveThreshold(0.5f, 0.15f, 1.15f), Tolerance);
            Assert.AreEqual(1.15f, BloomThinning.LeaveThreshold(1f, 0.15f, 1.15f), Tolerance);
            Assert.AreEqual(1.15f, BloomThinning.LeaveThreshold(3f, 0.15f, 1.15f), Tolerance);
        }

        [Test]
        public void JellyfishStayOnlyWhileTheZoneIsBelowTheirThreshold()
        {
            Assert.IsTrue(BloomThinning.StaysAt(0.4f, 0.5f));
            Assert.IsFalse(BloomThinning.StaysAt(0.5f, 0.5f));
            Assert.IsFalse(BloomThinning.StaysAt(0.9f, 0.5f));
        }

        [Test]
        public void SomeJellyfishRemainEvenWhenTheZoneIsHealed()
        {
            Assert.AreEqual(1f, BloomThinning.RemainingFraction(0f, 0.15f, 1.15f), Tolerance);
            Assert.AreEqual(1f, BloomThinning.RemainingFraction(0.15f, 0.15f, 1.15f), Tolerance);
            Assert.AreEqual(0.5f, BloomThinning.RemainingFraction(0.65f, 0.15f, 1.15f), Tolerance);
            Assert.AreEqual(0.15f, BloomThinning.RemainingFraction(1f, 0.15f, 1.15f), Tolerance);
        }

        [Test]
        public void LeaveOrderIsStableAndBetweenZeroAndOne()
        {
            for (int i = 0; i < 40; i++)
            {
                var position = new Vector3(i * 1.7f, -3f + i * 0.3f, 40f + i * 2.9f);
                float order = BloomThinning.LeaveOrderFrom(position);
                Assert.GreaterOrEqual(order, 0f);
                Assert.Less(order, 1f);
                Assert.AreEqual(order, BloomThinning.LeaveOrderFrom(position), 0f);
            }
        }

        static JellyfishThinning NewThinningJellyfish(CreatureStats stats, ZoneId zone, float leaveOrder, out Renderer body)
        {
            var jelly = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body = jelly.GetComponent<Renderer>();
            var thinning = jelly.AddComponent<JellyfishThinning>();
            thinning.SetLeaveOrder(leaveOrder);
            thinning.Init(stats, true, zone);
            return thinning;
        }

        [Test]
        public void JellyfishFadeAwayAsTheirZoneHeals()
        {
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var thinning = NewThinningJellyfish(stats, ZoneId.Lagoon, 0.5f, out var body);
            try
            {
                GameEvents.RaiseZoneHealthChanged(ZoneId.Lagoon, 0.4f);
                Assert.IsTrue(thinning.IsPresent);

                GameEvents.RaiseZoneHealthChanged(ZoneId.Lagoon, 0.7f);
                Assert.IsFalse(thinning.IsPresent);
                thinning.Tick(stats.JellyfishFadeSeconds * 0.5f);
                Assert.IsTrue(body.enabled, "Still fading");
                Assert.Less(thinning.transform.localScale.x, 1f);
                thinning.Tick(stats.JellyfishFadeSeconds);
                Assert.IsFalse(thinning.IsVisible);
                Assert.IsFalse(body.enabled);
            }
            finally
            {
                Object.DestroyImmediate(thinning.gameObject);
                Object.DestroyImmediate(stats);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void JellyfishComeBackWhenTheZoneGetsDirtyAgain()
        {
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var thinning = NewThinningJellyfish(stats, ZoneId.Lagoon, 0.5f, out var body);
            try
            {
                GameEvents.RaiseZoneHealthChanged(ZoneId.Lagoon, 0.9f);
                thinning.Tick(stats.JellyfishFadeSeconds * 2f);
                Assert.IsFalse(body.enabled);

                GameEvents.RaiseZoneHealthChanged(ZoneId.Lagoon, 0.3f);
                Assert.IsTrue(thinning.IsPresent);
                Assert.IsTrue(body.enabled);
                thinning.Tick(stats.JellyfishFadeSeconds * 2f);
                Assert.AreEqual(1f, thinning.Visibility, Tolerance);
                Assert.AreEqual(1f, thinning.transform.localScale.x, Tolerance);
            }
            finally
            {
                Object.DestroyImmediate(thinning.gameObject);
                Object.DestroyImmediate(stats);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void JellyfishIgnoreOtherZonesHealing()
        {
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var thinning = NewThinningJellyfish(stats, ZoneId.Lagoon, 0.1f, out _);
            try
            {
                GameEvents.RaiseZoneHealthChanged(ZoneId.CoralGarden, 1f);
                Assert.IsTrue(thinning.IsPresent);
            }
            finally
            {
                Object.DestroyImmediate(thinning.gameObject);
                Object.DestroyImmediate(stats);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void AHealedZoneKeepsAFewJellyfish()
        {
            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var bloom = new JellyfishThinning[20];
            try
            {
                for (int i = 0; i < bloom.Length; i++)
                {
                    bloom[i] = NewThinningJellyfish(stats, ZoneId.Lagoon, (i + 0.5f) / bloom.Length, out _);
                }
                GameEvents.RaiseZoneHealthChanged(ZoneId.Lagoon, 0.1f);
                Assert.AreEqual(20, bloom.Count(j => j.IsPresent));
                GameEvents.RaiseZoneHealthChanged(ZoneId.Lagoon, 0.65f);
                Assert.AreEqual(10, bloom.Count(j => j.IsPresent));
                GameEvents.RaiseZoneHealthChanged(ZoneId.Lagoon, 1f);
                Assert.AreEqual(3, bloom.Count(j => j.IsPresent));
            }
            finally
            {
                foreach (var jelly in bloom)
                {
                    if (jelly != null)
                    {
                        Object.DestroyImmediate(jelly.gameObject);
                    }
                }
                Object.DestroyImmediate(stats);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void DangerVisionOnlyAnnouncesRealChanges()
        {
            DangerVision.Reset();
            var changes = new System.Collections.Generic.List<bool>();
            DangerVision.Changed += changes.Add;
            try
            {
                DangerVision.Set(true);
                DangerVision.Set(true);
                DangerVision.Set(false);
                CollectionAssert.AreEqual(new[] { true, false }, changes);
            }
            finally
            {
                DangerVision.Reset();
            }
        }

        [Test]
        public void GogglesSwitchDangerVisionOnAndOff()
        {
            DangerVision.Reset();
            var go = new GameObject("Goggles");
            var goggles = go.AddComponent<DangerGoggles>();
            try
            {
                goggles.Equip();
                Assert.IsTrue(goggles.IsEquipped);
                Assert.IsTrue(DangerVision.IsOn);
                goggles.Unequip();
                Assert.IsFalse(DangerVision.IsOn);
            }
            finally
            {
                Object.DestroyImmediate(go);
                DangerVision.Reset();
            }
        }

        [Test]
        public void OutlineMaterialIsAddedOnlyWhileGogglesAreOn()
        {
            DangerVision.Reset();
            var creature = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var body = creature.GetComponent<Renderer>();
            var bodyMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var outlineMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            body.sharedMaterial = bodyMaterial;
            var outline = creature.AddComponent<DangerOutline>();
            try
            {
                outline.Init(outlineMaterial);
                Assert.AreEqual(1, body.sharedMaterials.Length);

                DangerVision.Set(true);
                Assert.IsTrue(outline.IsShown);
                CollectionAssert.AreEqual(new[] { bodyMaterial, outlineMaterial }, body.sharedMaterials);

                DangerVision.Set(false);
                CollectionAssert.AreEqual(new[] { bodyMaterial }, body.sharedMaterials);
            }
            finally
            {
                Object.DestroyImmediate(creature);
                Object.DestroyImmediate(bodyMaterial);
                Object.DestroyImmediate(outlineMaterial);
                DangerVision.Reset();
            }
        }

        [Test]
        public void OutlineShowsStraightAwayIfGogglesAreAlreadyOn()
        {
            DangerVision.Reset();
            DangerVision.Set(true);
            var creature = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var outlineMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            var outline = creature.AddComponent<DangerOutline>();
            try
            {
                outline.Init(outlineMaterial);
                Assert.IsTrue(outline.IsShown);
                Assert.AreEqual(2, creature.GetComponent<Renderer>().sharedMaterials.Length);
            }
            finally
            {
                Object.DestroyImmediate(creature);
                Object.DestroyImmediate(outlineMaterial);
                DangerVision.Reset();
            }
        }

        [Test]
        public void TrappedSeaTurtleRaisesTurtleFreedWhenGhostNetCut()
        {
            GameEvents.ClearListeners();
            var netGo = new GameObject("TestNet");
            var turtleGo = new GameObject("TestTurtle");
            try
            {
                var net = netGo.AddComponent<GhostNet>();
                var turtle = turtleGo.AddComponent<TrappedSeaTurtle>();
                turtle.Init(net);

                var freedEvents = 0;
                GameEvents.TurtleFreed += () => freedEvents++;

                net.Cut();
                Assert.IsTrue(turtle.IsFreed);
                Assert.AreEqual(1, freedEvents);
            }
            finally
            {
                Object.DestroyImmediate(turtleGo);
                Object.DestroyImmediate(netGo);
                GameEvents.ClearListeners();
            }
        }

        [Test]
        public void ArmorSoundsAndDropOffTurtleAndTownsfolkExistInScene()
        {
            Assert.Greater(CreatureSounds.ArmorBlock.samples, 0);
            Assert.Greater(CreatureSounds.ArmorBreak.samples, 0);
            Assert.Greater(CreatureSounds.FishSwimBy.samples, 0);
            Assert.Greater(CreatureSounds.RadioBeep.samples, 0);

            var scenePath = "Assets/Scenes/Main.unity";
            var scene = SceneManager.GetSceneByPath(scenePath);
            var openedByTest = !scene.isLoaded;
            if (openedByTest)
                scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var turtle = roots.SelectMany(r => r.GetComponentsInChildren<TrappedSeaTurtle>(true)).FirstOrDefault();
                Assert.IsNotNull(turtle, "TrappedSeaTurtle missing from Main scene");
                var npcs = roots.SelectMany(r => r.GetComponentsInChildren<ReefRescue.Story.TownsfolkNpc>(true)).ToArray();
                Assert.GreaterOrEqual(npcs.Length, 4, "All 4 TownsfolkNpc interactables should exist in Main scene");
            }
            finally
            {
                if (openedByTest && scene.isLoaded)
                    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void FishSchoolHidesBeforeHealAndCutsceneStateProtectsPlayer()
        {
            Assert.IsFalse(FishSchool.ShouldShowFish(0.5f, false, 0.7f));
            Assert.IsTrue(FishSchool.ShouldShowFish(1f, false, 0.7f));

            var stats = UnityEditor.AssetDatabase.LoadAssetAtPath<PlayerStats>("Assets/_Game/Player/Data/SO_PlayerStats.asset");
            var go = new GameObject("CutsceneSafetyTest");
            try
            {
                var health = go.AddComponent<PlayerHealth>();
                health.Init(stats);
                var target = new PlayerTarget(health);
                Assert.IsTrue(target.IsAvailable);

                CutsceneState.Enter(this);
                Assert.IsFalse(target.IsAvailable);
                var before = health.Current;
                health.TakeDamage(25f);
                Assert.AreEqual(before, health.Current, 0.01f);
            }
            finally
            {
                CutsceneState.Clear();
                Object.DestroyImmediate(go);
            }
        }
    
        [TestCase(0.8f, false, false)]
        [TestCase(0.8f, true, true)]
        [TestCase(0.6f, true, false)]
        [TestCase(1f, false, true)]
        public void FishShowTheSameAfterLoadAsLive(float health, bool healedOnce, bool expected) =>
            Assert.AreEqual(expected, FishSchool.ShouldShowFish(health, healedOnce, 0.7f));

        [Test]
        public void SwimBySoundPicksTheClosestFishInRange()
        {
            var fish = new[] { new Vector3(5f, 0f, 0f), new Vector3(1.5f, 0f, 0f), new Vector3(1f, 0f, 0f) };
            Assert.AreEqual(2, FishSchool.SwimByIndex(fish, Vector3.zero, 2.5f));
            Assert.AreEqual(-1, FishSchool.SwimByIndex(fish, new Vector3(0f, 10f, 0f), 2.5f));
            Assert.AreEqual(-1, FishSchool.SwimByIndex(null, Vector3.zero, 2.5f));
        }

        [Test]
        public void FreedTurtleTurnsUpwardWhenSomethingIsAhead()
        {
            Assert.AreEqual(Vector3.forward, TrappedSeaTurtle.SteerClear(Vector3.forward, 5f, 3f));
            var blocked = TrappedSeaTurtle.SteerClear(Vector3.forward, 0f, 3f);
            Assert.AreEqual(1f, blocked.y, 0.001f);
            var half = TrappedSeaTurtle.SteerClear(Vector3.forward, 1.5f, 3f);
            Assert.Greater(half.y, 0.5f);
            Assert.Greater(half.z, 0.5f);
        }

        [Test]
        public void AimingAtTheNetAreaCountsWithinReach()
        {
            var area = new Bounds(new Vector3(0f, -1f, 2f), new Vector3(2f, 1f, 2f));
            Assert.IsTrue(DiverTools.AimsAt(area, Vector3.zero, new Vector3(0f, -1f, 2f).normalized, 2.5f));
            Assert.IsFalse(DiverTools.AimsAt(area, Vector3.zero, Vector3.back, 2.5f));
            Assert.IsFalse(DiverTools.AimsAt(area, new Vector3(0f, 0f, -5f), Vector3.forward, 2.5f));
            Assert.IsTrue(DiverTools.AimsAt(area, new Vector3(0f, -1f, 2f), Vector3.up, 2.5f));
        }

        [Test]
        public void GhostNetAreaSkipsHiddenMeshes()
        {
            var visible = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var hidden = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                hidden.transform.position = new Vector3(0f, 5f, 0f);
                hidden.GetComponent<Renderer>().enabled = false;
                var renderers = new[] { hidden.GetComponent<Renderer>(), visible.GetComponent<Renderer>() };
                Assert.IsTrue(GhostNet.TryVisibleBounds(renderers, out var area));
                Assert.AreEqual(Vector3.zero, area.center);
                Assert.AreEqual(Vector3.one, area.size);
                Assert.IsFalse(GhostNet.TryVisibleBounds(new[] { hidden.GetComponent<Renderer>() }, out _));
            }
            finally
            {
                Object.DestroyImmediate(visible);
                Object.DestroyImmediate(hidden);
            }
        }

        [Test]
        public void TrappedIvanRestoresAirWithinItsTank()
        {
            var go = new GameObject("IvanAirTest");
            try
            {
                var ivan = go.AddComponent<ReefRescue.Story.TrappedIvan>();
                ivan.RestoreAir(45f);
                Assert.AreEqual(45f, ivan.AirRemaining, Tolerance);
                ivan.RestoreAir(500f);
                Assert.AreEqual(120f, ivan.AirRemaining, Tolerance);
                ivan.RestoreAir(0f);
                Assert.AreEqual(1f, ivan.AirRemaining, Tolerance);
                ivan.AbortAscent();
                Assert.IsTrue(go.activeSelf, "Aborting with no ascent running changes nothing");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PufferfishSwimReadsItsNumbersFromCreatureStats()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Creatures/Prefabs/P_Pufferfish.prefab");
            var swim = new UnityEditor.SerializedObject(prefab.GetComponentInChildren<PufferfishSwim>(true));
            var stats = swim.FindProperty("stats").objectReferenceValue as CreatureStats;
            Assert.IsNotNull(stats);
            Assert.Less(stats.PufferfishBackAwaySpeed, stats.PufferfishPatrolSpeed);
            Assert.Greater(stats.PufferfishWaryRadius, stats.PufferfishPuffRadius);
        }

        [Test]
        public void HealedFishStageOutsideCameraFrustumAndHaveColorVariety()
        {
            var bounds = LagoonBox();
            var reefCenter = new Vector3(0f, -5f, 50f);
            var camPos = new Vector3(0f, -2.5f, 35f);
            for (var school = 0; school < 3; school++)
            {
                var entry = FishSchool.ComputeOffscreenEntryPosition(camPos, Vector3.forward, Vector3.right, reefCenter, bounds, school, 28f);
                Assert.IsFalse(bounds.Contains(entry), $"School {school} entry {entry} must stage outside reef zone bounds");
                Assert.Less(entry.y, -1.0f, $"School {school} entry {entry} must stay underwater");
                Assert.Greater(Vector3.Distance(entry, reefCenter), 20f);
            }

            var clownColors = new System.Collections.Generic.HashSet<Color>();
            var tangColors = new System.Collections.Generic.HashSet<Color>();
            for (var i = 0; i < 6; i++)
            {
                clownColors.Add(FishSchool.ComputeFishTint("P_Fish_Clownfish", 1, i));
                tangColors.Add(FishSchool.ComputeFishTint("P_Fish_BlueTang", 2, i));
            }
            Assert.GreaterOrEqual(clownColors.Count, 3);
            Assert.GreaterOrEqual(tangColors.Count, 3);
        }

        [Test]
        public void CutsceneFishStartInTheBackgroundOfTheView()
        {
            var camPos = new Vector3(0f, -2f, 30f);
            var focus = new Vector3(0f, -8f, 42f);
            for (var school = 0; school < 6; school++)
            {
                var entry = FishSchool.CutsceneEntryPosition(camPos, new Vector3(0f, -0.4f, 1f).normalized, Vector3.right, school, focus);
                var flat = new Vector3(entry.x - camPos.x, 0f, entry.z - camPos.z);
                Assert.Less(Vector3.Angle(Vector3.forward, flat), 25f, "Fish should start inside the camera view");
                Assert.Greater(flat.magnitude, 12f + 9f, "Fish should start beyond the reef focus");
                Assert.Greater(entry.y, focus.y, "Fish should start above the seabed");
            }
        }

        [Test]
        public void PufferfishBodyStaysAboveTheGround()
        {
            Assert.AreEqual(-7.5f, PufferfishSwim.LowestCentreY(-8f, 0.38f, 0.12f), 0.0001f);
            Assert.Greater(PufferfishSwim.LowestCentreY(-8f, 0.6f, 0.12f), PufferfishSwim.LowestCentreY(-8f, 0.38f, 0.12f));
        }
    }
}
