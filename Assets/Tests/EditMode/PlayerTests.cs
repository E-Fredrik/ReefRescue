using System.Linq;
using NUnit.Framework;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEditor;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class PlayerTests
    {
        GameObject player;

        PlayerStats stats;

        [SetUp]
        public void SetUp()
        {
            stats = ScriptableObject.CreateInstance<PlayerStats>();
            stats.oxygenCapacity = 10f;
            stats.oxygenDrainPerSecond = 1f;
            stats.oxygenRefillPerSecond = 5f;
            stats.maxHealth = 100f;
        }

        [TearDown]
        public void TearDown()
        {
            if (player) Object.DestroyImmediate(player);
            Object.DestroyImmediate(stats);
            ModalUiCoordinator.Clear();
            PromptCoordinator.ClearAll();
            GameEvents.ClearListeners();
        }

        OxygenTank NewTank()
        {
            player = new GameObject("Player", typeof(OxygenTank), typeof(PlayerHealth));
            var tank = player.GetComponent<OxygenTank>();
            tank.Init(stats);
            player.GetComponent<PlayerHealth>().Init(stats);
            return tank;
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

        [Test]
        public void OxygenDrainsUnderwater()
        {
            var tank = NewTank();
            tank.Tick(3f, true);
            Assert.AreEqual(7f, tank.Current, 1e-4f);
        }

        [Test]
        public void SprintingUnderwaterDrainsOxygenFaster()
        {
            stats.sprintOxygenDrainMultiplier = 2f;
            var tank = NewTank();
            tank.Tick(2f, true, true);
            Assert.AreEqual(6f, tank.Current, 1e-4f);
            tank.Tick(1f, true);
            Assert.AreEqual(5f, tank.Current, 1e-4f);
        }

        [Test]
        public void SprintingAtTheSurfaceStillRefillsOxygen()
        {
            stats.sprintOxygenDrainMultiplier = 2f;
            var tank = NewTank();
            tank.Tick(4f, true);
            tank.Tick(0.5f, false, true);
            Assert.AreEqual(8.5f, tank.Current, 1e-4f);
        }

        [Test]
        public void DefaultStaminaLetsYouSprintOnLandForTenSeconds()
        {
            var defaults = ScriptableObject.CreateInstance<PlayerStats>();
            var stamina = defaults.maxStamina;
            var delay = 0f;
            var exhausted = false;
            Assert.IsTrue(SwimController.StepStamina(ref stamina, defaults.maxStamina, true, true, false, 9.9f, ref delay, ref exhausted,
                defaults.landSprintDrain, defaults.swimSprintDrain, defaults.staminaRegen, defaults.staminaRegenDelay, defaults.exhaustedRecoverFraction));
            Assert.IsFalse(SwimController.StepStamina(ref stamina, defaults.maxStamina, true, true, false, 0.2f, ref delay, ref exhausted,
                defaults.landSprintDrain, defaults.swimSprintDrain, defaults.staminaRegen, defaults.staminaRegenDelay, defaults.exhaustedRecoverFraction));
            Assert.IsTrue(exhausted);
            Object.DestroyImmediate(defaults);
        }

        [Test]
        public void OxygenRefillsAtTheSurfaceUpToCapacity()
        {
            var tank = NewTank();
            tank.Tick(6f, true);
            tank.Tick(0.5f, false);
            Assert.AreEqual(6.5f, tank.Current, 1e-4f);
            tank.Tick(10f, false);
            Assert.AreEqual(10f, tank.Current, 1e-4f);
        }

        [Test]
        public void OxygenReportsEmptyOnlyOnTheTickItRunsOut()
        {
            var tank = NewTank();
            Assert.IsFalse(tank.Tick(9f, true));
            Assert.IsTrue(tank.Tick(5f, true));
            Assert.AreEqual(0f, tank.Current);
            Assert.IsFalse(tank.Tick(1f, true));
        }

        [Test]
        public void BiggerTankAddsTheExtraOxygen()
        {
            var tank = NewTank();
            tank.Tick(4f, true);
            tank.SetCapacity(20f);
            Assert.AreEqual(20f, tank.Capacity);
            Assert.AreEqual(16f, tank.Current, 1e-4f);
        }

        [Test]
        public void SmallerTankClampsCurrent()
        {
            var tank = NewTank();
            tank.SetCapacity(4f);
            Assert.AreEqual(4f, tank.Current, 1e-4f);
            tank.SetCapacity(-5f);
            Assert.AreEqual(1f, tank.Capacity);
        }

        [Test]
        public void RescueRefillsOxygenAndHealth()
        {
            var tank = NewTank();
            var health = player.GetComponent<PlayerHealth>();
            tank.Tick(10f, true);
            health.TakeDamage(100f);
            tank.Refill();
            health.RestoreFull();
            Assert.AreEqual(10f, tank.Current);
            Assert.AreEqual(100f, health.Current);
        }

        [Test]
        public void DamageLowersHealthAndRaisesDamaged()
        {
            NewTank();
            var health = player.GetComponent<PlayerHealth>();
            float received = 0f;
            health.Damaged += amount => received = amount;
            health.TakeDamage(30f);
            Assert.AreEqual(70f, health.Current);
            Assert.AreEqual(30f, received);
        }

        [TestCase(0f)]
        [TestCase(-10f)]
        public void ZeroOrNegativeDamageIsIgnored(float amount)
        {
            NewTank();
            var health = player.GetComponent<PlayerHealth>();
            health.TakeDamage(amount);
            Assert.AreEqual(100f, health.Current);
        }

        [Test]
        public void HealthAtZeroRaisesBlackoutOnceWithHealthCause()
        {
            NewTank();
            var health = player.GetComponent<PlayerHealth>();
            var causes = new System.Collections.Generic.List<BlackoutCause>();
            GameEvents.PlayerBlackedOut += (position, cause) => causes.Add(cause);
            health.TakeDamage(80f);
            health.TakeDamage(80f);
            health.TakeDamage(80f);
            Assert.AreEqual(0f, health.Current);
            CollectionAssert.AreEqual(new[] { BlackoutCause.Health }, causes);
        }

        [Test]
        public void HealIsCappedAndDoesNothingWhenDown()
        {
            NewTank();
            var health = player.GetComponent<PlayerHealth>();
            health.TakeDamage(50f);
            health.Heal(500f);
            Assert.AreEqual(100f, health.Current);
            health.TakeDamage(100f);
            health.Heal(20f);
            Assert.AreEqual(0f, health.Current);
        }

        [TestCase(1f, 0.25f, 0f)]
        [TestCase(0.25f, 0.25f, 0f)]
        [TestCase(0.125f, 0.25f, 0.5f)]
        [TestCase(0f, 0.25f, 1f)]
        [TestCase(0f, 0f, 0f)]
        public void LowOxygenEffectGrowsBelowTheThreshold(float oxygen, float threshold, float expected)
        {
            Assert.AreEqual(expected, PlayerFeedback.LowOxygenAmount(oxygen, threshold), 1e-4f);
        }

        [Test]
        public void SwimStaysLockedUntilEveryLockIsReleased()
        {
            player = new GameObject("Player", typeof(CharacterController), typeof(SwimController));
            var swim = player.GetComponent<SwimController>();
            var menu = new object();
            var dialogue = new object();
            swim.SetLocked(menu, true);
            swim.SetLocked(dialogue, true);
            swim.SetLocked(menu, false);
            Assert.IsTrue(swim.IsLocked);
            Assert.IsTrue(swim.enabled, "A lock only takes the controls away; the body keeps simulating");
            swim.SetLocked(dialogue, false);
            Assert.IsFalse(swim.IsLocked);
        }

        [Test]
        public void ReleasingAnUnknownLockKeepsSwimEnabled()
        {
            player = new GameObject("Player", typeof(CharacterController), typeof(SwimController));
            var swim = player.GetComponent<SwimController>();
            swim.SetLocked(new object(), false);
            Assert.IsTrue(swim.enabled);
            Assert.IsFalse(swim.IsLocked);
        }

        [TestCase(0.5f, 50f)]
        [TestCase(-1f, 0f)]
        [TestCase(2f, 100f)]
        public void HudFillIsAClampedPercent(float normalized, float expected)
        {
            Assert.AreEqual(expected, GameHud.FillPercent(normalized), 1e-4f);
        }

        [TestCase(0, "0")]
        [TestCase(1250, "1,250")]
        [TestCase(-3, "0")]
        public void HudMoneyUsesThousandsSeparators(int amount, string expected)
        {
            Assert.AreEqual(expected, GameHud.MoneyText(amount));
        }

        [TestCase(0f, ZoneId.Lagoon)]
        [TestCase(108f, ZoneId.Lagoon)]
        [TestCase(108.5f, ZoneId.CoralGarden)]
        [TestCase(191.9f, ZoneId.CoralGarden)]
        [TestCase(192f, ZoneId.DropOff)]
        public void CleanSeaBarFollowsTheZoneThePlayerIsIn(float z, ZoneId expected)
        {
            Assert.AreEqual(expected, GameHud.ZoneAt(z));
        }

        [TestCase(ZoneId.Lagoon, "ZONE 1 · LAGOON")]
        [TestCase(ZoneId.CoralGarden, "ZONE 2 · CORAL GARDEN")]
        [TestCase(ZoneId.DropOff, "ZONE 3 · DROP-OFF")]
        public void CleanSeaBarNamesTheZone(ZoneId zone, string expected)
        {
            Assert.AreEqual(expected, GameHud.ZoneTitle(zone));
        }

        [TestCase(0f, "0% clean")]
        [TestCase(0.456f, "46% clean")]
        [TestCase(1.4f, "100% clean")]
        public void CleanSeaBarShowsAClampedPercent(float normalized, string expected)
        {
            Assert.AreEqual(expected, GameHud.CleanlinessText(normalized));
        }

        [Test]
        public void HealthIsLowOnlyBelowTheStatsThreshold()
        {
            stats.lowHealthFraction = 0.3f;
            NewTank();
            var health = player.GetComponent<PlayerHealth>();
            Assert.IsFalse(health.IsLow);
            health.TakeDamage(69f);
            Assert.IsFalse(health.IsLow);
            health.TakeDamage(2f);
            Assert.IsTrue(health.IsLow);
            health.Heal(50f);
            Assert.IsFalse(health.IsLow);
            health.TakeDamage(100f);
            Assert.IsFalse(health.IsLow);
        }

        [TestCase(false, false, "Low oxygen")]
        [TestCase(false, true, "Low health")]
        [TestCase(true, true, "DROWNING!")]
        [TestCase(true, false, "DROWNING!")]
        public void HudWarningPutsDrowningFirstThenLowHealth(bool drowning, bool lowHealth, string expectedTitle)
        {
            Assert.AreEqual(expectedTitle, GameHud.WarningText(drowning, lowHealth).title);
        }

        [Test]
        public void ArmFlinchJoltsThenSettles()
        {
            Assert.AreEqual(0f, DiverArms.FlinchAmount(0f));
            Assert.AreEqual(0f, DiverArms.FlinchAmount(1f));
            Assert.AreEqual(1f, DiverArms.FlinchAmount(0.25f), 1e-4f);
            Assert.Greater(DiverArms.FlinchAmount(0.25f), DiverArms.FlinchAmount(0.8f));
            Assert.Greater(DiverArms.FlinchAmount(0.8f), 0f);
        }

        [Test]
        public void HudBagShowsCountOverCapacity()
        {
            Assert.AreEqual("7/10", GameHud.BagText(7, 10));
        }

        [TestCase(10, 10, true)]
        [TestCase(11, 10, true)]
        [TestCase(9, 10, false)]
        [TestCase(0, 0, false)]
        public void HudBagIsFullOnlyAtCapacity(int count, int capacity, bool expected)
        {
            Assert.AreEqual(expected, GameHud.IsBagFull(count, capacity));
        }

        [TestCase(38, "38/100")]
        [TestCase(-5, "0/100")]
        [TestCase(140, "100/100")]
        public void HudRatingShowsOutOfHundred(int rating, string expected)
        {
            Assert.AreEqual(expected, GameHud.RatingText(rating));
        }

        [Test]
        public void HudCountUpReachesTargetWithoutOvershoot()
        {
            var shown = 0f;
            for (var i = 0; i < 200; i++) shown = GameHud.CountTowards(shown, 320, 1f / 60f, 0.5f);
            Assert.AreEqual(320f, shown, 1e-3f);
            Assert.Greater(GameHud.CountTowards(0f, 320, 1f / 60f, 0.5f), 0f);
            Assert.Less(GameHud.CountTowards(0f, 320, 1f / 60f, 0.5f), 320f);
            Assert.AreEqual(270f, GameHud.CountTowards(320f, 270, 1f / 60f, 0f));
        }

        [TestCase("[E] Pick up", "E", "Pick up")]
        [TestCase("  [Esc]  Close ", "Esc", "Close")]
        [TestCase("Swim up", "", "Swim up")]
        [TestCase("[] Odd", "", "[] Odd")]
        [TestCase("", "", "")]
        [TestCase(null, "", "")]
        public void HudPromptSplitsKeyFromText(string prompt, string key, string text)
        {
            var split = GameHud.SplitPrompt(prompt);
            Assert.AreEqual(key, split.key);
            Assert.AreEqual(text, split.text);
        }

        [Test]
        public void UiToneIsQuietAndFadesOut()
        {
            var samples = UiSounds.ToneSamples(0.1f, 660f, 740f, 0.03f);
            Assert.AreEqual(2205, samples.Length);
            foreach (var sample in samples) Assert.LessOrEqual(Mathf.Abs(sample), 0.35f);
            Assert.Less(Mathf.Abs(samples[samples.Length - 1]), 0.02f);
        }

        [Test]
        public void IvanCannotRespondToBlackoutsWhileTrapped()
        {
            var ivanObject = new GameObject("Ivan");
            try
            {
                var ivan = ivanObject.AddComponent<ReefRescue.Story.TrappedIvan>();
                Assert.IsTrue(ivan.IsAvailableForRescue);

                ivan.Activate(30f);

                Assert.IsFalse(ivan.IsAvailableForRescue);
                ivan.TickAir(30f, true);
                Assert.IsFalse(ivan.IsAvailableForRescue, "Running out of air does not free Ivan.");

                ivan.RestoreState(false, true);

                Assert.IsTrue(ivan.IsAvailableForRescue);
            }
            finally
            {
                Object.DestroyImmediate(ivanObject);
            }
        }

        [Test]
        public void RescueFeeIsHigherForHealthThanOxygen()
        {
            var settings = ScriptableObject.CreateInstance<RescueSettings>();
            Assert.AreEqual(50, settings.FeeFor(BlackoutCause.Oxygen));
            Assert.AreEqual(80, settings.FeeFor(BlackoutCause.Health));
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void RescueFeeNeverTakesMoreThanHalfTheCoins()
        {
            Assert.AreEqual(9, RescueSettings.CappedFee(50, 19, 0.5f));
            Assert.AreEqual(50, RescueSettings.CappedFee(50, 300, 0.5f));
            Assert.AreEqual(0, RescueSettings.CappedFee(50, 0, 0.5f));
            var settings = AssetDatabase.LoadAssetAtPath<RescueSettings>("Assets/_Game/Player/Data/SO_Rescue.asset");
            Assert.AreEqual(10, settings.FeeFor(BlackoutCause.Oxygen, 20));
        }

        [Test]
        public void FirstRescueIsALessonThenLinesFollowTheCause()
        {
            var settings = ScriptableObject.CreateInstance<RescueSettings>();
            var lesson = ScriptableObject.CreateInstance<ReefRescue.Story.DialogueLine>();
            var air = ScriptableObject.CreateInstance<ReefRescue.Story.DialogueLine>();
            var hurt = ScriptableObject.CreateInstance<ReefRescue.Story.DialogueLine>();
            settings.firstRescueLines = new[] { lesson };
            settings.oxygenLines = new[] { air };
            settings.healthLines = new[] { hurt };
            Assert.AreSame(lesson, settings.LinesFor(BlackoutCause.Health, true)[0]);
            Assert.AreSame(air, settings.LinesFor(BlackoutCause.Oxygen, false)[0]);
            Assert.AreSame(hurt, settings.LinesFor(BlackoutCause.Health, false)[0]);
            settings.firstRescueLines = new ReefRescue.Story.DialogueLine[0];
            Assert.AreSame(air, settings.LinesFor(BlackoutCause.Oxygen, true)[0]);
            foreach (var asset in new Object[] { settings, lesson, air, hurt }) Object.DestroyImmediate(asset);
        }

        [TestCase(50, "\u221250")]
        [TestCase(0, "Free")]
        public void RescueCardShowsTheChargedFee(int charged, string expected)
        {
            Assert.AreEqual(expected, RescueCard.FeeText(charged));
        }

        [TestCase(0, "")]
        [TestCase(1, "You can collect the spilled item on the seabed.")]
        [TestCase(7, "You can collect the 7 spilled items on the seabed.")]
        public void RescueCardExplainsTheSpill(int spilled, string expected)
        {
            Assert.AreEqual(expected, RescueCard.SpillText(spilled));
        }

        [Test]
        public void TowFacesTheShoreOnTheFlat()
        {
            var facing = LifeguardRescue.TowFacing(new Vector3(0f, -5f, 20f), new Vector3(0f, 1f, -10f));
            var forward = facing * Vector3.forward;
            Assert.AreEqual(0f, forward.y, 1e-4f);
            Assert.AreEqual(-1f, forward.z, 1e-4f);
            Assert.AreEqual(Quaternion.identity, LifeguardRescue.TowFacing(Vector3.one, Vector3.one));
        }

        [Test]
        public void RescueSoundsJoinPartsInOrder()
        {
            var joined = RescueSounds.Join(new[] { 1f, 2f }, new[] { 3f });
            CollectionAssert.AreEqual(new[] { 1f, 2f, 3f }, joined);
            Assert.Greater(RescueSounds.Whistle.samples, 0);
        }

        [Test]
        public void SpendingAirLowersOxygenAndBlacksOutOnlyWhenItHitsZero()
        {
            var tank = NewTank();
            var blackouts = 0;
            GameEvents.PlayerBlackedOut += (where, cause) => blackouts++;
            Assert.IsFalse(tank.Spend(4f));
            Assert.AreEqual(stats.oxygenCapacity - 4f, tank.Current, 1e-4f);
            Assert.IsFalse(tank.Spend(-5f));
            Assert.IsTrue(tank.Spend(1000f));
            Assert.AreEqual(0f, tank.Current);
            Assert.IsFalse(tank.Spend(5f));
            Assert.AreEqual(1, blackouts);
        }

        [Test]
        public void CuttingFillsOverTheCutTimeAndNeverOvershoots()
        {
            Assert.AreEqual(0.5f, DiverTools.StepCut(0f, 0.75f, 1.5f), 1e-4f);
            Assert.AreEqual(1f, DiverTools.StepCut(0.9f, 1f, 1.5f));
            Assert.AreEqual(1f, DiverTools.StepCut(0f, 0.01f, 0f));
            Assert.AreEqual("Cutting the net 60%", DiverTools.CuttingText("Cutting the net", 0.6f));
        }

        [TestCase(0f, 0f, 2f, true)]
        [TestCase(0f, 0f, 3f, false)]
        [TestCase(2f, 0f, 1f, false)]
        [TestCase(0f, 0f, -1f, false)]
        public void NetMustBeCloseAndInFrontToCut(float x, float y, float z, bool expected)
        {
            Assert.AreEqual(expected, DiverTools.InReach(Vector3.zero, Vector3.forward, new Vector3(x, y, z), 2.5f, 30f));
        }

        [Test]
        public void GhostNetIsFreedOnceAndLeavesTheActiveList()
        {
            var net = new GameObject("Net").AddComponent<GhostNet>();
            var freed = 0;
            net.Freed += () => freed++;
            net.Cut();
            net.Cut();
            Assert.AreEqual(1, freed);
            Assert.IsTrue(net.IsCut);
            Assert.IsFalse(((System.Collections.Generic.List<GhostNet>)GhostNet.Active).Contains(net));
            Object.DestroyImmediate(net.gameObject);
        }

        [Test]
        public void ToolsAreOwnedOnlyAfterTheyAreGiven()
        {
            var go = new GameObject("Tools");
            go.SetActive(false);
            var tools = go.AddComponent<DiverTools>();
            var changes = 0;
            tools.Changed += () => changes++;
            Assert.IsFalse(tools.Has(ToolKind.Torch));
            tools.SetTorch(true);
            Assert.IsFalse(tools.TorchOn);
            tools.Give(ToolKind.Torch);
            tools.Give(ToolKind.Torch);
            Assert.IsTrue(tools.Has(ToolKind.Torch));
            Assert.IsFalse(tools.Has(ToolKind.NetCutter));
            Assert.AreEqual(1, changes);
            tools.SetTorch(true);
            Assert.IsTrue(tools.TorchOn);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void ToolModelsFollowTheirHandsAndTheSpotlightStartsAtTheTorchLens()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Player/Player.prefab");
            Assert.IsNotNull(prefab);

            var tools = new SerializedObject(prefab.GetComponent<DiverTools>());
            var torch = (GameObject)tools.FindProperty("torchModel").objectReferenceValue;
            var cutter = (GameObject)tools.FindProperty("cutterModel").objectReferenceValue;
            var light = (Light)tools.FindProperty("torchLight").objectReferenceValue;

            Assert.AreEqual("Hand.L", torch.transform.parent.name);
            Assert.AreEqual("Hand.R", cutter.transform.parent.name);
            Assert.AreEqual(torch.transform, light.transform.parent);
            Assert.That(light.transform.localPosition.y, Is.GreaterThan(0.176f));
            Assert.That(Vector3.Dot(light.transform.forward, torch.transform.up), Is.GreaterThan(0.999f));
            Assert.IsFalse(light.enabled);
        }

        [Test]
        public void CutterSoundsAreShortAudibleTransients()
        {
            foreach (var clip in new[] { ToolSounds.Snip, ToolSounds.Freed })
            {
                Assert.That(clip.length, Is.InRange(0.1f, 0.3f));
                var samples = new float[clip.samples];
                Assert.IsTrue(clip.GetData(samples, 0));
                var peak = 0f;
                foreach (var sample in samples)
                    peak = Mathf.Max(peak, Mathf.Abs(sample));
                Assert.That(peak, Is.InRange(0.025f, 0.95f));
                Assert.That(Mathf.Abs(samples[^1]), Is.LessThan(0.001f));
            }
        }

        [Test]
        public void StaminaDrainsExhaustsAndRecoversAfterDelay()
        {
            var stamina = 100f;
            var delay = 0f;
            var exhausted = false;

            Assert.IsTrue(SwimController.StepStamina(ref stamina, 100f, true, true, false, 2f, ref delay, ref exhausted, 25f, 20f, 18f, 0.5f, 0.2f));
            Assert.AreEqual(50f, stamina, 1e-4f);
            Assert.IsFalse(exhausted);

            Assert.IsFalse(SwimController.StepStamina(ref stamina, 100f, true, true, false, 2.5f, ref delay, ref exhausted, 25f, 20f, 18f, 0.5f, 0.2f));
            Assert.AreEqual(0f, stamina, 1e-4f);
            Assert.IsTrue(exhausted);

            SwimController.StepStamina(ref stamina, 100f, false, false, false, 0.5f, ref delay, ref exhausted, 25f, 20f, 18f, 0.5f, 0.2f);
            Assert.AreEqual(0f, stamina, 1e-4f);

            SwimController.StepStamina(ref stamina, 100f, false, false, false, 2.0f, ref delay, ref exhausted, 25f, 20f, 18f, 0.5f, 0.2f);
            Assert.GreaterOrEqual(stamina, 20f);
            Assert.IsFalse(exhausted);
        }

        [Test]
        public void JumpAndSwimVelocityPhysicsBehaveSmoothly()
        {
            Assert.AreEqual(5.4f, SwimController.ComputeJumpSpeed(true, 0f, true, -1f, 5.4f), 1e-4f);
            Assert.AreEqual(5.4f, SwimController.ComputeJumpSpeed(false, 0.1f, true, -1f, 5.4f), 1e-4f);
            Assert.AreEqual(-1f, SwimController.ComputeJumpSpeed(false, 0f, true, -1f, 5.4f), 1e-4f);

            var glided = SwimController.StepSwimVelocity(Vector3.forward * 3f, Vector3.zero, 7f, 2.4f, 0.5f);
            Assert.Greater(glided.z, 0.1f);
            Assert.Less(glided.z, 3f);

            Assert.Greater(PlayerSounds.Hurt.samples, 0);
            Assert.Greater(PlayerSounds.SandStep.samples, 0);
            Assert.Greater(PlayerSounds.WoodStep.samples, 0);
            Assert.Greater(PlayerSounds.DiveSplash.samples, 0);
            Assert.Greater(PlayerSounds.SurfaceBreach.samples, 0);
        }

        [Test]
        public void WorldBoundaryPushesPlayerInsideBuoyPerimeter()
        {
            var bounds = new Bounds(new Vector3(0f, 0f, 22f), new Vector3(76f, 60f, 120f));
            Assert.AreEqual(Vector3.zero, WorldBoundary.ComputeBoundaryPush(new Vector3(0f, 0f, 20f), bounds, 4.5f));
            Assert.Less(WorldBoundary.ComputeBoundaryPush(new Vector3(37f, 0f, 20f), bounds, 4.5f).x, 0f);
            Assert.Greater(WorldBoundary.ComputeBoundaryPush(new Vector3(-37f, 0f, 20f), bounds, 4.5f).x, 0f);
            Assert.Less(WorldBoundary.ComputeBoundaryPush(new Vector3(0f, 0f, 81f), bounds, 4.5f).z, 0f);
        }

        [Test]
        public void CrouchBoundaryPromptsAndChecklistFormattingWorkCorrectly()
        {
            Assert.IsTrue(SwimController.ComputeCrouchState(false, true, false, true));
            Assert.IsTrue(SwimController.ComputeCrouchState(false, false, true, false));
            Assert.IsFalse(SwimController.ComputeCrouchState(false, false, true, true));
            Assert.IsFalse(SwimController.ComputeCrouchState(true, true, true, false));

            Assert.IsTrue(SwimController.ShouldFireWaterSplash(0f));
            Assert.IsFalse(SwimController.ShouldFireWaterSplash(0.5f));

            Assert.AreEqual("The ocean needs you, please head back", WorldBoundary.BoundaryPrompt(false));
            Assert.AreEqual("Strong currents ahead. Please stay inside the buoys", WorldBoundary.BoundaryPrompt(true));

            var unfinished = GameHud.FormatChecklistText("Collect trash", 4, 10, out var c1);
            Assert.IsFalse(c1);
            Assert.AreEqual("Collect trash (4/10)", unfinished);

            var done = GameHud.FormatChecklistText("Plant coral", 6, 6, out var c2);
            Assert.IsTrue(c2);
            Assert.AreEqual("<s>Plant coral (6/6)</s>", done);
        }

        [Test]
        public void PlayerArmsOffscreenAndRescueBoatPrefabAreConfigured()
        {
            var playerPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Player/Player.prefab");
            Assert.IsNotNull(playerPrefab);
            var cam = playerPrefab.GetComponentInChildren<Camera>(true);
            Assert.IsNotNull(cam);
            Assert.LessOrEqual(cam.nearClipPlane, 0.02f);
            foreach (var smr in playerPrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                Assert.IsTrue(smr.updateWhenOffscreen, $"{smr.name} should keep rendering at all angles");

            var towPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Player/Prefabs/P_RescueTow.prefab");
            Assert.IsNotNull(towPrefab);
            Assert.IsNotNull(towPrefab.transform.Find("Rig/RescueBoat"), "RescueBoat missing on P_RescueTow");
            Assert.IsNotNull(towPrefab.transform.Find("Rig/TowRope"), "TowRope missing on P_RescueTow");
            Assert.IsNotNull(towPrefab.transform.Find("Rig/Ivan"), "Ivan missing on P_RescueTow");
        }

        [Test]
        public void JumpArcHasHigherPeakWithLessHoverAndPrefabValuesMatch()
        {
            const float gravity = -24f;
            const float jumpSpeed = 9.0f;
            const float fallMult = 1.25f;
            const float dt = 1f / 120f;

            Assert.Greater(Mathf.Abs(SwimController.StepFallSpeed(false, -1f, gravity, fallMult, dt) - (-1f)),
                Mathf.Abs(SwimController.StepFallSpeed(false, 1f, gravity, fallMult, dt) - 1f),
                "Falling should accelerate faster than rising");

            var y = 0f;
            var maxY = 0f;
            var velY = jumpSpeed;
            var airTime = 0f;
            for (var i = 0; i < 300; i++)
            {
                y += velY * dt;
                airTime += dt;
                if (y > maxY) maxY = y;
                velY = SwimController.StepFallSpeed(false, velY, gravity, fallMult, dt);
                if (y <= 0f && i > 0) break;
            }
            Assert.Greater(maxY, 1.60f);
            Assert.Less(airTime, 0.78f);

            var playerPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Player/Player.prefab");
            var swim = playerPrefab.GetComponent<SwimController>();
            var so = new UnityEditor.SerializedObject(swim);
            Assert.LessOrEqual(so.FindProperty("gravity").floatValue, -20f);
            Assert.GreaterOrEqual(so.FindProperty("jumpSpeed").floatValue, 8.5f);

            var cam = playerPrefab.GetComponentInChildren<Camera>(true);
            var urpCam = cam.GetComponent("UniversalAdditionalCameraData");
            Assert.IsNotNull(urpCam);
            var soCam = new UnityEditor.SerializedObject(urpCam);
            Assert.AreEqual(1, soCam.FindProperty("m_RequiresDepthTextureOption").intValue);
        }

        [Test]
        public void DiverArmsGrabAnimationClenchesAndBlendIsSmooth()
        {
            DiverArms.EvaluateGrab(0.20f, out var reachPos, out _, out var openCurl, out _, out _);
            Assert.Greater(reachPos.z, 0.08f);
            Assert.Less(openCurl, 0f, "Fingers should open while reaching out");

            DiverArms.EvaluateGrab(0.50f, out _, out _, out var gripCurl, out var thumbCurl, out _);
            Assert.GreaterOrEqual(gripCurl, 0.9f, "Fingers must clench at grasp peak");
            Assert.GreaterOrEqual(thumbCurl, 0.9f, "Thumb must clench at grasp peak");

            DiverArms.EvaluateGrab(0.72f, out var pullPos, out _, out var holdCurl, out _, out _);
            Assert.Less(pullPos.z, 0.08f, "Arm should pull clenched hand back toward body");
            Assert.GreaterOrEqual(holdCurl, 0.9f, "Fist stays clenched during pullback");

            DiverArms.EvaluateGrab(1.0f, out var endPos, out var endEuler, out var endCurl, out var endThumb, out var endBrace);
            Assert.AreEqual(0f, endPos.magnitude, 1e-4f);
            Assert.AreEqual(0f, endEuler.magnitude, 1e-4f);
            Assert.AreEqual(0f, endCurl, 1e-4f);
            Assert.AreEqual(0f, endThumb, 1e-4f);
            Assert.AreEqual(0f, endBrace, 1e-4f);

            var stepped = DiverArms.StepBlend(1f, 0f, 6.0f, 1f / 60f);
            Assert.Greater(stepped, 0.8f);
            Assert.Less(stepped, 0.99f);

            var uiUss = System.IO.File.ReadAllText("Assets/_Game/Player/UI/Ui.uss");
            Assert.IsTrue(uiUss.Contains("flex-shrink: 1;") && uiUss.Contains("white-space: normal;"));
            Assert.IsTrue(uiUss.Contains("overflow: hidden;"));
        }

        [Test]
        public void DiverArmsSurfaceSwimAndSeatedPosesBehaveNaturally()
        {
            Assert.IsTrue(DiverArms.IsSurfaceSwimming(true, false));
            Assert.IsFalse(DiverArms.IsSurfaceSwimming(true, true));
            Assert.IsFalse(DiverArms.IsSurfaceSwimming(false, false));

            Assert.IsFalse(DiverArms.IsStrokingUnderwater(true, false, Vector2.up),
                "Underwater swim clip must not run on water surface");
            Assert.IsTrue(DiverArms.IsStrokingUnderwater(true, true, Vector2.up));

            DiverArms.EvaluateSurfaceSwim(0.5f, true, 1f,
                out var surfRoot, out var surfEuler, out var surfL, out var surfR, out _, out _);
            Assert.Less(surfRoot.y, -0.10f, "Surface swim drops hands down to waterline");
            Assert.Greater(surfEuler.x, 10f);
            Assert.Less(Mathf.Sign(surfL.z) * Mathf.Sign(surfR.z), 0f, "Moving on surface alternates arm strokes");

            DiverArms.EvaluateSeatedPose(0f, false,
                out var chairRoot, out _, out var chairL, out var chairR, out _, out _, out var chairCurl);
            DiverArms.EvaluateSeatedPose(0f, true,
                out var stoolRoot, out _, out var stoolL, out var stoolR, out _, out _, out var stoolCurl);
            Assert.Greater(chairCurl, 0.1f);
            Assert.Greater(stoolCurl, 0.1f);
            Assert.Greater(stoolRoot.z, chairRoot.z, "Counter stool posture reaches farther forward than lounge chair");
            Assert.Greater(stoolL.z, chairL.z);
            Assert.Greater(stoolR.z, chairR.z);
        }

        static readonly System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

        static GameObject Slab(string name, float topY, int layer = 0)
        {
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = name;
            slab.layer = layer;
            slab.transform.localScale = new Vector3(8f, 0.2f, 8f);
            slab.transform.position = new Vector3(0f, topY - 0.1f, 0f);
            return slab;
        }

        SwimController MakeLivePlayer(Vector3 position)
        {
            player = new GameObject("Player", typeof(CharacterController), typeof(SwimController));
            player.transform.position = position;
            var capsule = player.GetComponent<CharacterController>();
            capsule.height = 1.8f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            var swim = player.GetComponent<SwimController>();
            var so = new UnityEditor.SerializedObject(swim);
            so.FindProperty("stats").objectReferenceValue = stats;
            so.FindProperty("waterSurfaceY").floatValue = -20f;
            so.ApplyModifiedPropertiesWithoutUndo();
            typeof(SwimController).GetMethod("Awake", Private).Invoke(swim, null);
            Physics.SyncTransforms();
            return swim;
        }

        [Test]
        public void GroundSnapLandsOnTheNearestFloorBelowTheFeetNeverTheRoofOrAProp()
        {
            var floor = Slab("Sand", 0f);
            var deck = Slab("TowerDeck", 2.6f);
            var roof = Slab("TowerRoof", 4.9f);
            var ivan = Slab("IvanCollider", 2.9f, 1);
            try
            {
                var swim = MakeLivePlayer(new Vector3(0f, 2.64f, 0f));
                swim.ForceGroundSnap();
                Assert.AreEqual(2.61f, player.transform.position.y, 0.02f);
            }
            finally
            {
                foreach (var go in new[] { floor, deck, roof, ivan }) Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ALockedPlayerStillFallsToTheSand()
        {
            var floor = Slab("Sand", 0f);
            try
            {
                var swim = MakeLivePlayer(new Vector3(0f, 3f, 0f));
                swim.SetLocked(new object(), true);
                var step = typeof(SwimController).GetMethod("Step", Private);
                for (var i = 0; i < 120; i++)
                {
                    step.Invoke(swim, new object[] { 1f / 60f });
                    Physics.SyncTransforms();
                }
                Assert.Less(player.transform.position.y, 0.2f, "Gravity keeps running while a cutscene holds the controls");
                Assert.Greater(player.transform.position.y, -0.2f);
                Assert.AreEqual(Vector2.zero, swim.MoveInput);
            }
            finally
            {
                Object.DestroyImmediate(floor);
            }
        }

        [TestCase(-1.0f, true)]
        [TestCase(-0.3f, true)]
        [TestCase(-1.2f, false)]
        public void WetSandCountsAsGroundUntilTheSwimDepth(float feetY, bool canStand) =>
            Assert.AreEqual(canStand, SwimController.CanStandAt(feetY, 0.9f, 0f));

        [Test]
        public void WhileIvanIsTangledSomeoneElseFishesYouOut()
        {
            var settings = UnityEditor.AssetDatabase.LoadAssetAtPath<RescueSettings>("Assets/_Game/Player/Data/SO_Rescue.asset");
            var climax = settings.LinesFor(BlackoutCause.Oxygen, true, true);
            Assert.Greater(climax.Count, 0);
            foreach (var line in climax) Assert.AreNotEqual("Ivan", line.speaker, "Tangled Ivan cannot tow you in");
            Assert.AreSame(settings.firstRescueLines[0], settings.LinesFor(BlackoutCause.Oxygen, true, false)[0]);

            var ivanGo = new GameObject("TrappedIvan");
            try
            {
                var ivan = ivanGo.AddComponent<ReefRescue.Story.TrappedIvan>();
                Assert.IsFalse(LifeguardRescue.IsMentorTrapped(ivan));
                ivan.Activate(60f);
                Assert.IsTrue(LifeguardRescue.IsMentorTrapped(ivan));
                ivan.RestoreState(false, true);
                Assert.IsFalse(LifeguardRescue.IsMentorTrapped(ivan));
                Assert.IsFalse(LifeguardRescue.IsMentorTrapped(null));
            }
            finally
            {
                Object.DestroyImmediate(ivanGo);
            }
        }

        [Test]
        public void DiverArmsAntiSpamPreventsMidReachRestartAndQueuesSingleFollowUp()
        {
            var queued = false;
            Assert.IsTrue(DiverArms.TryTriggerGrab(false, 0f, 0.44f, 0f, ref queued));
            Assert.IsFalse(queued);

            Assert.IsFalse(DiverArms.TryTriggerGrab(true, 0.10f, 0.44f, 0f, ref queued),
                "Clicking early during reach must never restart");
            Assert.IsFalse(queued, "Early click must not queue a follow-up grab");

            Assert.IsFalse(DiverArms.TryTriggerGrab(true, 0.30f, 0.44f, 0f, ref queued));
            Assert.IsTrue(queued, "Click past 55% duration queues one follow-up grab");

            Assert.IsFalse(DiverArms.TryTriggerGrab(true, 0.38f, 0.44f, 0f, ref queued));
            Assert.IsTrue(queued, "Additional spam clicks keep at most one queued grab");

            queued = false;
            Assert.IsFalse(DiverArms.TryTriggerGrab(false, 0f, 0.44f, 0.05f, ref queued));
            Assert.IsTrue(queued, "Click during post-grab cooldown queues follow-up instead of firing immediately");
        }

        [Test]
        public void DiverArmsClampOffsetAndEvaluateGrabStayWithinSafeBounds()
        {
            var clamped = DiverArms.ClampArmOffset(new Vector3(-0.5f, 0.5f, 0.5f));
            Assert.AreEqual(-0.10f, clamped.x, 1e-4f);
            Assert.AreEqual(0.06f, clamped.y, 1e-4f);
            Assert.AreEqual(DiverArms.MaxArmForwardZ, clamped.z, 1e-4f);

            var minClamped = DiverArms.ClampArmOffset(new Vector3(0.5f, -0.5f, -0.5f));
            Assert.AreEqual(0.10f, minClamped.x, 1e-4f);
            Assert.AreEqual(-0.08f, minClamped.y, 1e-4f);
            Assert.AreEqual(-0.07f, minClamped.z, 1e-4f);

            for (var t = 0f; t <= 1.0001f; t += 0.02f)
            {
                DiverArms.EvaluateGrab(t, out var armOff, out _, out _, out _, out _);
                Assert.LessOrEqual(armOff.z, DiverArms.MaxArmForwardZ + 1e-5f,
                    $"EvaluateGrab({t:F2}) exceeded MaxArmForwardZ");
                Assert.AreEqual(DiverArms.ClampArmOffset(armOff), armOff);
            }
        }

        sealed class ArmsRig : System.IDisposable
        {
            public readonly DiverArms Arms;
            readonly GameObject root;
            readonly Animator animator;
            readonly Transform cam;
            readonly Transform rightElbow;
            readonly Transform rightHand;
            readonly Transform leftHand;

            public ArmsRig()
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Player/Player.prefab");
                root = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab);
                Arms = root.GetComponentInChildren<DiverArms>(true);
                var armsTf = root.transform.Find("CameraPivot/SK_DiverArms");
                animator = armsTf.GetComponent<Animator>();
                cam = root.GetComponentInChildren<Camera>(true).transform;
                var bones = armsTf.GetComponentsInChildren<Transform>(true);
                rightElbow = bones.First(b => b.name == "Forearm.R");
                rightHand = bones.First(b => b.name == "Hand.R");
                leftHand = bones.First(b => b.name == "Hand.L");
                animator.Rebind();
            }

            public void Step(float dt)
            {
                animator.Update(dt);
                Arms.Tick(dt);
            }

            public Vector3 RightElbow => cam.InverseTransformPoint(rightElbow.position);
            public Vector3 RightHand => cam.InverseTransformPoint(rightHand.position);
            public Vector3 LeftHand => cam.InverseTransformPoint(leftHand.position);
            public float RightHandScale => rightHand.localScale.x;

            public void Dispose() => Object.DestroyImmediate(root);
        }

        [Test]
        public void DiverArmsSpammedGrabsStayAttachedAndNeverOutreachOneGrab()
        {
            const float dt = 1f / 60f;
            var singlePeak = 0f;
            using (var control = new ArmsRig())
            using (var single = new ArmsRig())
            {
                for (var f = 0; f < 90; f++)
                {
                    if (f == 5) single.Arms.PlayGrab();
                    control.Step(dt);
                    single.Step(dt);
                    singlePeak = Mathf.Max(singlePeak, (single.RightHand - control.RightHand).magnitude);
                }
            }

            using var calm = new ArmsRig();
            using var spam = new ArmsRig();
            var maxHand = 0f;
            var maxForward = 0f;
            var maxElbow = 0f;
            for (var f = 0; f < 180; f++)
            {
                if (f < 120 && f % 4 == 0) spam.Arms.PlayGrab();
                calm.Step(dt);
                spam.Step(dt);
                maxHand = Mathf.Max(maxHand, (spam.RightHand - calm.RightHand).magnitude);
                maxForward = Mathf.Max(maxForward, spam.RightHand.z - calm.RightHand.z);
                maxElbow = Mathf.Max(maxElbow, (spam.RightElbow - calm.RightElbow).magnitude);
            }
            var settled = (spam.RightHand - calm.RightHand).magnitude;
            Debug.Log($"ARMS-SPAM singlePeak={singlePeak:F4} spamMaxHand={maxHand:F4} spamMaxForward={maxForward:F4} elbowDrift={maxElbow:F4} settled={settled:F5}");

            Assert.Less(maxElbow, 0.002f, "The arm must stay attached at the elbow while grabbing");
            Assert.LessOrEqual(maxHand, singlePeak + 0.002f, "30 rapid grabs must never reach further than one grab");
            Assert.Less(settled, 0.001f, "The hand must return to rest once the grabs stop");
        }

        [Test]
        public void DiverArmsHoldTheirPoseExactlyWhilePausedAndResumeSmoothly()
        {
            const float dt = 1f / 60f;
            using var rig = new ArmsRig();
            var previous = Vector3.zero;
            for (var f = 0; f < 40; f++)
            {
                if (f == 30) rig.Arms.PlayGrab();
                previous = rig.RightHand;
                rig.Step(dt);
            }
            var lastMove = (rig.RightHand - previous).magnitude;
            var right = rig.RightHand;
            var left = rig.LeftHand;
            var scale = rig.RightHandScale;

            var maxPauseMove = 0f;
            for (var f = 0; f < 30; f++)
            {
                rig.Step(0f);
                maxPauseMove = Mathf.Max(maxPauseMove, (rig.RightHand - right).magnitude, (rig.LeftHand - left).magnitude);
            }
            var pausedScale = rig.RightHandScale;
            rig.Step(dt);
            var resumeJump = (rig.RightHand - right).magnitude;
            Debug.Log($"ARMS-PAUSE pauseMove={maxPauseMove:F5} scale={scale:F3}->{pausedScale:F3} resumeJump={resumeJump:F4} lastMove={lastMove:F4}");

            Assert.Less(maxPauseMove, 0.0001f, "Hands must not move while paused");
            Assert.AreEqual(scale, pausedScale, 0.0001f, "Hand size must not change while paused");
            Assert.LessOrEqual(resumeJump, lastMove * 2f + 0.001f, "Resuming must continue the motion without a snap");
        }

        [Test]
        public void StickLookTurnsTheSameAngleEachSecondAtAnyFrameRate()
        {
            var stick = new Vector2(1f, 0f);
            var slow = Vector2.zero;
            for (var i = 0; i < 30; i++) slow += SwimController.LookDelta(stick, false, 0.1f, 150f, 1f / 30f);
            var fast = Vector2.zero;
            for (var i = 0; i < 144; i++) fast += SwimController.LookDelta(stick, false, 0.1f, 150f, 1f / 144f);
            Assert.AreEqual(150f, slow.x, 0.01f);
            Assert.AreEqual(150f, fast.x, 0.01f);
        }

        [Test]
        public void MouseLookIgnoresFrameTime()
        {
            var delta = new Vector2(20f, -10f);
            foreach (var dt in new[] { 1f / 30f, 1f / 144f })
            {
                var look = SwimController.LookDelta(delta, true, 0.1f, 150f, dt);
                Assert.AreEqual(2f, look.x, 0.0001f);
                Assert.AreEqual(-1f, look.y, 0.0001f);
            }
        }

        [TestCase(false, false, true, true)]
        [TestCase(false, true, true, false)]
        [TestCase(false, true, false, true)]
        [TestCase(true, false, false, false)]
        public void OxygenPausesWhileLockedUnderwaterButRefillsOnLand(bool cutscene, bool locked, bool underwater, bool expected) =>
            Assert.AreEqual(expected, OxygenTank.ShouldTick(cutscene, locked, underwater));

        [Test]
        public void SavedHealthComesBackAndOldSavesLoadFull()
        {
            NewTank();
            var health = player.GetComponent<PlayerHealth>();
            health.RestoreSaved(40f);
            Assert.AreEqual(40f, health.Current, 0.001f);
            health.RestoreSaved(0f);
            Assert.AreEqual(100f, health.Current, 0.001f);
            health.RestoreSaved(500f);
            Assert.AreEqual(100f, health.Current, 0.001f);
        }

        [Test]
        public void TutorialChipNeverOverlapsTheHudColumns()
        {
            var screen = new Vector2(1920f, 1080f);
            var chip = new Vector2(70f, 24f);
            var left = new Rect(32f, 32f, 360f, 640f);
            var right = new Rect(1528f, 32f, 360f, 520f);
            var columns = new[] { left, right };
            var pinned = new[]
            {
                new Vector2(35f, 40f), new Vector2(35f, 540f), new Vector2(200f, 300f),
                new Vector2(1885f, 40f), new Vector2(1885f, 400f), new Vector2(1700f, 200f),
                new Vector2(960f, 20f), new Vector2(35f, 1060f)
            };
            foreach (var start in pinned)
            {
                var placed = GameHud.KeepChipClear(start, chip, columns, screen, 8f);
                var rect = new Rect(placed - chip * 0.5f, chip);
                Assert.IsFalse(rect.Overlaps(left), $"Chip from {start} overlaps the left column");
                Assert.IsFalse(rect.Overlaps(right), $"Chip from {start} overlaps the right column");
                Assert.IsTrue(rect.xMin >= 0f && rect.xMax <= screen.x && rect.yMin >= 0f && rect.yMax <= screen.y, $"Chip from {start} left the screen");
            }
            Assert.AreEqual(new Vector2(960f, 540f), GameHud.KeepChipClear(new Vector2(960f, 540f), chip, columns, screen, 8f));
        }

        [TestCase(1920f, 1080f, 760f)]
        [TestCase(2715f, 763f, 523f)]
        [TestCase(800f, 400f, 240f)]
        public void BigMapShrinksToFitShortScreens(float width, float height, float expected) =>
            Assert.AreEqual(expected, WorldMap.BigMapSize(width, height, 176f, 32f, 240f, 760f), 0.01f);

        [Test]
        public void MinimapUsesSquareStyleInsteadOfCircle()
        {
            var uss = System.IO.File.ReadAllText("Assets/_Game/Player/UI/Ui.uss");
            Assert.IsFalse(uss.Contains("border-radius: 106px"), "Minimap must not use circular border-radius");
            Assert.IsTrue(uss.Contains("width: 236px;"), "Minimap card should be square");
            Assert.IsTrue(uss.Contains("border-radius: 8px;"), "Minimap should use subtle square corner radius");
        }

        [Test]
        public void LookingUpAtSurfaceStaysCalmlyOnSurfaceUntilDeliberateDive()
        {
            Assert.IsFalse(SwimController.WantsDiveFromSurface(false, -65f, 1f), "Looking up and pressing W must keep player on surface");
            Assert.IsTrue(SwimController.WantsDiveFromSurface(true, -65f, 0f), "Crouch/Dive key dives intentionally");
            Assert.IsTrue(SwimController.WantsDiveFromSurface(false, 35f, 1f), "Looking steeply down + forward dives intentionally");

            Assert.IsFalse(SwimController.CanExitWaterToGround(true, -8.0f, 1.8f, 0f), "Deep seabed must never exit swimming into walking gravity");
            Assert.IsTrue(SwimController.CanExitWaterToGround(true, -0.5f, 1.8f, 0f), "Shallow shore/ledge allows exiting water onto feet");

            var velAtSurface = SwimController.ComputeSurfaceVerticalVelocity(-0.12f, -0.18f, 1.5f, 5.5f, false, 2.5f);
            Assert.LessOrEqual(velAtSurface, 0f, "Looking up at surface never launches diver out of water");

            var velDive = SwimController.ComputeSurfaceVerticalVelocity(-0.18f, -0.18f, 0f, 5.5f, true, -2.0f);
            Assert.Less(velDive, 0f, "Deliberate dive accelerates cleanly underwater");

            var off = Vector3.zero;
            var euler = new Vector3(17f, 0f, 0f);
            DiverArms.ApplySurfaceLookUpCompensation(-55f, 1f, ref off, ref euler);
            Assert.Greater(euler.x, 25f, "Looking up pitches surface arms down toward waterline");
            Assert.Less(off.y, -0.05f);
        }

        [Test]
        public void UnderwaterOceanFloorNeverPlaysLandFootsteps()
        {
            Assert.AreEqual(
                GameAudioManager.MovementSoundKind.UnderwaterSwim,
                GameAudioManager.ResolveMovementSoundKind(isSwimming: true, isUnderwater: true, isGrounded: true, isMoving: true, feetY: -8f, waterSurfaceY: 0f));
            Assert.AreEqual(
                GameAudioManager.MovementSoundKind.SurfaceSwim,
                GameAudioManager.ResolveMovementSoundKind(isSwimming: true, isUnderwater: false, isGrounded: false, isMoving: true, feetY: -1.1f, waterSurfaceY: 0f));
            Assert.AreEqual(
                GameAudioManager.MovementSoundKind.WaterWade,
                GameAudioManager.ResolveMovementSoundKind(isSwimming: false, isUnderwater: false, isGrounded: true, isMoving: true, feetY: -0.4f, waterSurfaceY: 0f));
            Assert.AreEqual(
                GameAudioManager.MovementSoundKind.LandStep,
                GameAudioManager.ResolveMovementSoundKind(isSwimming: false, isUnderwater: false, isGrounded: true, isMoving: true, feetY: 0.5f, waterSurfaceY: 0f));

            Assert.IsNotNull(PlayerSounds.SwimStroke);
            Assert.IsNotNull(PlayerSounds.SurfaceStroke);
            Assert.IsNotNull(PlayerSounds.WaterWade);
        }

        [Test]
        public void HudGuideCardSitsBesideTheHighlightedCardAndStaysOnScreen()
        {
            var screen = new Vector2(1920f, 1080f);
            var card = new Vector2(460f, 220f);
            var left = GameHud.TourCardPosition(new Rect(20f, 20f, 380f, 200f), card, screen, 26f);
            Assert.AreEqual(426f, left.x, 0.01f);
            var right = GameHud.TourCardPosition(new Rect(1500f, 400f, 380f, 120f), card, screen, 26f);
            Assert.AreEqual(1500f - 26f - 460f, right.x, 0.01f);
            var bottom = GameHud.TourCardPosition(new Rect(400f, 800f, 1120f, 200f), card, screen, 26f);
            Assert.LessOrEqual(bottom.y + card.y, 800f);
            Assert.GreaterOrEqual(bottom.x, 26f);
            var centred = GameHud.TourCardPosition(null, card, screen, 26f);
            Assert.AreEqual((screen.x - card.x) * 0.5f, centred.x, 0.01f);
        }

        [Test]
        public void HelpBookHasContentAndWrapsAround()
        {
            Assert.AreEqual(2, HelpBookContent.Wrap(-1, 3));
            Assert.AreEqual(0, HelpBookContent.Wrap(3, 3));
            Assert.AreEqual(0, HelpBookContent.Wrap(5, 0));
            var content = UnityEditor.AssetDatabase.LoadAssetAtPath<HelpBookContent>("Assets/_Game/Player/Data/SO_HelpBook.asset");
            Assert.IsNotNull(content);
            Assert.GreaterOrEqual(content.Categories.Count, 6);
            foreach (var category in content.Categories)
            {
                Assert.IsNotEmpty(category.name);
                Assert.IsNotEmpty(category.entries);
                foreach (var entry in category.entries)
                {
                    Assert.IsNotEmpty(entry.title);
                    Assert.IsNotEmpty(entry.body);
                }
            }
        }

        [Test]
        public void HelpBookDoesNotSpoilTheStory()
        {
            var content = UnityEditor.AssetDatabase.LoadAssetAtPath<HelpBookContent>("Assets/_Game/Player/Data/SO_HelpBook.asset");
            var spoilers = new[] { "turtle", "ivan", "ghost net", "meeting", "drop-off", "coral garden", "speedboat", "ending", "chapter 2", "chapter 3", "storm" };
            foreach (var category in content.Categories)
            foreach (var entry in category.entries)
            {
                var text = (category.name + " " + entry.title + " " + entry.body + " " + entry.keys).ToLowerInvariant();
                foreach (var word in spoilers)
                    Assert.IsFalse(text.Contains(word), $"{entry.title} mentions {word}");
            }
        }

        [Test]
        public void LeftHandGrabMirrorsTheRightAndTheCutterComesFromThePocket()
        {
            DiverArms.EvaluateGrab(0.4f, out var arm, out var hand, out _, out _, out _);
            var mirroredArm = DiverArms.MirrorArmOffset(arm);
            var mirroredHand = DiverArms.MirrorHandEuler(hand);
            Assert.AreEqual(-arm.x, mirroredArm.x, 1e-5f);
            Assert.AreEqual(arm.y, mirroredArm.y, 1e-5f);
            Assert.AreEqual(-hand.y, mirroredHand.y, 1e-5f);
            Assert.IsFalse(DiverArms.CutterShown(0.2f));
            Assert.IsTrue(DiverArms.CutterShown(0.6f));
            Assert.Less(DiverArms.CutterArmOffset(0.45f).y, -0.05f, "The hand dips to the pocket before the cutter shows");
            Assert.AreEqual(Vector3.zero, DiverArms.CutterArmOffset(0f));
        }

        [Test]
        public void DrowningDarkensSlowlyWithoutBlinkingAndClearsWhenSurfacing()
        {
            var amount = 0f;
            var previous = 0f;
            for (var frame = 0; frame < 120; frame++)
            {
                amount = PlayerFeedback.StepDrowning(amount, 1f, 0.35f, 1.6f, 1f / 60f);
                Assert.GreaterOrEqual(amount, previous, "The drowning darkness should only deepen, never blink");
                previous = amount;
            }
            Assert.Less(amount, 0.75f, "Darkening should be gradual over a couple of seconds");
            Assert.Greater(amount, 0.6f);
            for (var frame = 0; frame < 60; frame++) amount = PlayerFeedback.StepDrowning(amount, 0f, 0.35f, 1.6f, 1f / 60f);
            Assert.AreEqual(0f, amount, 1e-4f, "Surfacing clears the red within a second");
            var light = GameHud.DrownOverlayColor(0.1f);
            var dark = GameHud.DrownOverlayColor(1f);
            Assert.Less(dark.r + dark.g + dark.b, light.r + light.g + light.b);
            Assert.Greater(dark.r, dark.g * 4f, "The darkest shade stays red");
        }
    }
}
