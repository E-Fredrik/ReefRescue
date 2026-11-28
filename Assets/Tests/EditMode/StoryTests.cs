using NUnit.Framework;
using ReefRescue.Core;
using ReefRescue.Creatures;
using ReefRescue.Reef;
using ReefRescue.Story;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class StoryTests
    {
        [TearDown]
        public void TearDown()
        {
            DialogueBox.ResetStatics();
            PromptCoordinator.ClearAll();
            CutsceneState.Clear();
            GameEvents.ClearListeners();
        }
        [Test]
        public void TyperRevealsCharactersOverTime()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin("Hello reef");
            typer.Tick(0.35f);
            Assert.AreEqual("Hel", typer.VisibleText);
            Assert.IsFalse(typer.IsComplete);
        }

        [Test]
        public void TyperNeverShowsMoreThanTheLine()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin("Hi");
            typer.Tick(5f);
            Assert.AreEqual("Hi", typer.VisibleText);
            Assert.IsTrue(typer.IsComplete);
        }

        [Test]
        public void FinishShowsTheWholeLineAtOnce()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin("You'll earn it down there.");
            typer.Finish();
            Assert.AreEqual("You'll earn it down there.", typer.VisibleText);
        }

        [Test]
        public void BeginRestartsFromNothing()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin("First line");
            typer.Finish();
            typer.Begin("Second");
            Assert.AreEqual(string.Empty, typer.VisibleText);
        }

        [Test]
        public void EmptyOrMissingTextIsCompleteRightAway()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin(null);
            Assert.IsTrue(typer.IsComplete);
            Assert.AreEqual(string.Empty, typer.VisibleText);
        }

        [Test]
        public void NegativeTimeDoesNotRewind()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin("Hello");
            typer.Tick(0.2f);
            typer.Tick(-1f);
            Assert.AreEqual("He", typer.VisibleText);
        }

        [Test]
        public void NothingCountsBeforeThePrologue()
        {
            var progress = new ChapterOneProgress();
            Assert.IsFalse(progress.Reach(ChapterOneStep.FirstDive));
            Assert.IsFalse(progress.Has(ChapterOneStep.FirstDive));
            Assert.IsTrue(progress.Reach(ChapterOneStep.Prologue));
            Assert.IsTrue(progress.Reach(ChapterOneStep.FirstDive));
        }

        [Test]
        public void EachLessonPlaysOnlyOnce()
        {
            var progress = new ChapterOneProgress();
            progress.Reach(ChapterOneStep.Prologue);
            Assert.IsTrue(progress.Reach(ChapterOneStep.BagFull));
            Assert.IsFalse(progress.Reach(ChapterOneStep.BagFull));
            Assert.IsFalse(progress.Reach(ChapterOneStep.Prologue));
        }

        [Test]
        public void FurthestStepNeverMovesBack()
        {
            var progress = new ChapterOneProgress();
            progress.Reach(ChapterOneStep.Prologue);
            progress.Reach(ChapterOneStep.FirstSort);
            progress.Reach(ChapterOneStep.AtBins);
            Assert.AreEqual(ChapterOneStep.FirstSort, progress.Furthest);
            progress.Reach(ChapterOneStep.LagoonHealed);
            Assert.AreEqual(ChapterOneStep.LagoonHealed, progress.Furthest);
        }

        [TestCase(3, false, 4f, 6f, true)]
        [TestCase(0, false, 4f, 6f, false)]
        [TestCase(3, true, 4f, 6f, false)]
        [TestCase(3, false, 9f, 6f, false)]
        public void ReachingTheBinsNeedsTrashAndDryFeet(int bag, bool underwater, float distance, float radius, bool expected) =>
            Assert.AreEqual(expected, ChapterOneProgress.IsAtBins(bag, underwater, distance, radius));

        [Test]
        public void ScriptFindsTheBeatForAStep()
        {
            var emptyScript = ScriptableObject.CreateInstance<ChapterOneScript>();
            Assert.IsNull(emptyScript.Beat(ChapterOneStep.FirstDive));
            Object.DestroyImmediate(emptyScript);

            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<ChapterOneScript>("Assets/_Game/Story/Data/SO_ChapterOne.asset");
            Assert.IsNotNull(asset);
            var beat = asset.Beat(ChapterOneStep.FirstDive);
            Assert.IsNotNull(beat);
            Assert.AreEqual(ChapterOneStep.FirstDive, beat.step);
        }

        [Test]
        public void TutorialProgressesThroughCoreGameplaySteps()
        {
            Assert.AreEqual(TutorialStage.CollectTrash, TutorialGuide.EvaluateStageAdvance(TutorialStage.HeadToWater, true, 0, false, false, false));
            Assert.AreEqual(TutorialStage.SortAtBins, TutorialGuide.EvaluateStageAdvance(TutorialStage.CollectTrash, true, 1, false, false, false));
            Assert.AreEqual(TutorialStage.CheckShop, TutorialGuide.EvaluateStageAdvance(TutorialStage.SortAtBins, false, 0, true, false, false));
            Assert.AreEqual(TutorialStage.PlantCoral, TutorialGuide.EvaluateStageAdvance(TutorialStage.CheckShop, false, 0, true, true, false));
            Assert.AreEqual(TutorialStage.Completed, TutorialGuide.EvaluateStageAdvance(TutorialStage.PlantCoral, true, 0, true, true, true));
        }

        [Test]
        public void BeachRatingRisesOnSortHealTurtleAndDropsOnDumpAndRain()
        {
            ReefRescue.Core.GameEvents.ClearListeners();
            var go = new GameObject("RatingTest");
            try
            {
                var rating = go.AddComponent<BeachRating>();
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(BeachRating).GetMethod("Awake", flags)?.Invoke(rating, null);
                typeof(BeachRating).GetMethod("OnEnable", flags)?.Invoke(rating, null);

                ReefRescue.Core.GameEvents.RaiseTrashSorted(ReefRescue.Core.BinType.Plastic, true);
                ReefRescue.Core.GameEvents.RaiseZoneHealed(ReefRescue.Core.ZoneId.Lagoon);
                ReefRescue.Core.GameEvents.RaiseTurtleFreed();
                Assert.AreEqual(33f, rating.Value, 0.01f);

                ReefRescue.Core.GameEvents.RaiseTrashDumped(2);
                rating.ApplyRainSetback();
                Assert.AreEqual(17f, rating.Value, 0.01f);

                typeof(BeachRating).GetMethod("OnDisable", flags)?.Invoke(rating, null);
            }
            finally
            {
                Object.DestroyImmediate(go);
                ReefRescue.Core.GameEvents.ClearListeners();
            }
        }

        [Test]
        public void PelangiPlanRequiresSixtyRatingAndIvanAirTicksUnderwater()
        {
            var meter = new BeachRatingMeter(59f);
            Assert.IsFalse(meter.CanFundPelangiPlan(60f));
            meter.Add(1f);
            Assert.IsTrue(meter.CanFundPelangiPlan(60f));

            var ivanGo = new GameObject("TestTrappedIvan");
            try
            {
                var ivan = ivanGo.AddComponent<TrappedIvan>();
                var depleted = false;
                ivan.AirDepleted += () => depleted = true;
                ivan.Activate(30f);
                ivan.TickAir(10f, false);
                Assert.AreEqual(30f, ivan.AirRemaining, 0.01f);
                ivan.TickAir(30f, true);
                Assert.IsTrue(depleted);
            }
            finally
            {
                Object.DestroyImmediate(ivanGo);
            }
        }

        [Test]
        public void DialogueClosingCooldownPreventsLoopAndPauseMenuHintDoesNotOverlap()
        {
            DialogueBox.MarkClosedForTest();
            Assert.IsTrue(DialogueBox.WasJustClosed);

            var uiUss = System.IO.File.ReadAllText("Assets/_Game/Player/UI/Ui.uss");
            StringAssert.Contains("#pause-menu .menu-item", uiUss);
            StringAssert.Contains("position: relative;", uiUss);
        }

        [Test]
        public void TutorialWarmupNeedsRealLookWalkJumpAndSprint()
        {
            Assert.AreEqual(TutorialStage.LookAround, TutorialGuide.EvaluateWarmupAdvance(TutorialStage.LookAround, 40f, 0f, false, 0f, 90f, 4f, 1.5f));
            Assert.AreEqual(TutorialStage.Walk, TutorialGuide.EvaluateWarmupAdvance(TutorialStage.LookAround, 95f, 0f, false, 0f, 90f, 4f, 1.5f));
            Assert.AreEqual(TutorialStage.Walk, TutorialGuide.EvaluateWarmupAdvance(TutorialStage.Walk, 0f, 3.5f, false, 0f, 90f, 4f, 1.5f));
            Assert.AreEqual(TutorialStage.Jump, TutorialGuide.EvaluateWarmupAdvance(TutorialStage.Walk, 0f, 4f, false, 0f, 90f, 4f, 1.5f));
            Assert.AreEqual(TutorialStage.Jump, TutorialGuide.EvaluateWarmupAdvance(TutorialStage.Jump, 200f, 10f, false, 5f, 90f, 4f, 1.5f));
            Assert.AreEqual(TutorialStage.Sprint, TutorialGuide.EvaluateWarmupAdvance(TutorialStage.Jump, 0f, 0f, true, 0f, 90f, 4f, 1.5f));
            Assert.AreEqual(TutorialStage.Sprint, TutorialGuide.EvaluateWarmupAdvance(TutorialStage.Sprint, 0f, 0f, false, 1f, 90f, 4f, 1.5f));
            Assert.AreEqual(TutorialStage.HeadToWater, TutorialGuide.EvaluateWarmupAdvance(TutorialStage.Sprint, 0f, 0f, false, 1.5f, 90f, 4f, 1.5f));
            Assert.AreEqual(TutorialStage.HeadToWater, TutorialGuide.EvaluateWarmupAdvance(TutorialStage.HeadToWater, 999f, 999f, true, 999f, 90f, 4f, 1.5f));
        }

        [Test]
        public void TutorialWarmupEndsWhenThePlayerIsAlreadyUnderwater()
        {
            Assert.AreEqual(TutorialStage.CollectTrash, TutorialGuide.EvaluateStageAdvance(TutorialStage.Walk, true, 0, false, false, false));
            Assert.AreEqual(TutorialStage.Walk, TutorialGuide.EvaluateStageAdvance(TutorialStage.Walk, false, 0, false, false, false));
        }

        [Test]
        public void TutorialStageSurvivesSaveAndLoad()
        {
            var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ReefRescueTutorialSave_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var slot = GameSaveSystem.CreateSlot("Tutorial", dir);
                slot.tutorialStageName = TutorialStage.Sprint.ToString();
                slot.tutorialStep = (int)TutorialStage.Sprint;
                GameSaveSystem.Save(slot, dir);
                var loaded = GameSaveSystem.Load(slot.slotId, dir);
                Assert.AreEqual(TutorialStage.Sprint, TutorialGuide.StageFromSave(loaded.tutorialStageName, loaded.tutorialStep, loaded.tutorialDone));

                loaded.tutorialDone = true;
                GameSaveSystem.Save(loaded, dir);
                var skipped = GameSaveSystem.Load(slot.slotId, dir);
                Assert.AreEqual(TutorialStage.Completed, TutorialGuide.StageFromSave(skipped.tutorialStageName, skipped.tutorialStep, skipped.tutorialDone));
            }
            finally
            {
                if (System.IO.Directory.Exists(dir))
                    System.IO.Directory.Delete(dir, true);
            }
        }

        [Test]
        public void OlderSavesKeepTheirTutorialPlace()
        {
            Assert.AreEqual(TutorialStage.LookAround, TutorialGuide.StageFromSave(null, 0, false));
            Assert.AreEqual(TutorialStage.CollectTrash, TutorialGuide.StageFromSave(null, 2, false));
            Assert.AreEqual(TutorialStage.PlantCoral, TutorialGuide.StageFromSave("", 5, false));
            Assert.AreEqual(TutorialStage.Completed, TutorialGuide.StageFromSave(null, 99, false));
            Assert.AreEqual(TutorialStage.CollectTrash, TutorialGuide.StageFromSave("NotAStage", 2, false));
            Assert.AreEqual(TutorialStage.Completed, TutorialGuide.StageFromSave("Walk", 1, true));
        }

        [Test]
        public void StoryCutsceneCameraBuildsOpeningAndZone2TourShots()
        {
            var opening = StoryCutsceneCamera.BuildOpeningTourShots();
            Assert.IsNotNull(opening);
            Assert.AreEqual(4, opening.Length);
            for (var i = 0; i < opening.Length; i++)
            {
                Assert.Greater(opening[i].duration, 0f);
                Assert.IsFalse(string.IsNullOrWhiteSpace(opening[i].caption));
            }

            var zone2 = StoryCutsceneCamera.BuildZone2PreviewShots();
            Assert.IsNotNull(zone2);
            Assert.AreEqual(2, zone2.Length);
            for (var i = 0; i < zone2.Length; i++)
            {
                Assert.Greater(zone2[i].duration, 0f);
                Assert.IsFalse(string.IsNullOrWhiteSpace(zone2[i].caption));
            }
        }

        [Test]
        public void ArmorDurabilityRestoreSetsStateWithoutEvents()
        {
            var durability = new ArmorDurability(80f);
            durability.Restore(true, 45f);
            Assert.IsTrue(durability.IsOwned);
            Assert.AreEqual(45f, durability.Current, 0.01f);
            Assert.IsTrue(durability.IsProtecting);

            durability.Restore(true, 999f);
            Assert.AreEqual(80f, durability.Current, 0.01f);

            durability.Restore(false, 50f);
            Assert.IsFalse(durability.IsOwned);
            Assert.AreEqual(0f, durability.Current, 0.01f);

            var stats = ScriptableObject.CreateInstance<CreatureStats>();
            var go = new GameObject("ArmorRestoreTest");
            try
            {
                var armor = go.AddComponent<Armor>();
                armor.Init(stats);
                var blockedRaised = false;
                var brokeRaised = false;
                armor.Blocked += _ => blockedRaised = true;
                armor.Broke += () => brokeRaised = true;

                armor.RestoreDurability(true, 25f);
                Assert.IsTrue(armor.IsOwned);
                Assert.AreEqual(25f, armor.Durability, 0.01f);
                Assert.IsFalse(blockedRaised);
                Assert.IsFalse(brokeRaised);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(stats);
            }
        }

        [Test]
        public void ZoneOneCanRehealAfterRainNightSetback()
        {
            var meter = new ZoneHealthMeter(trashGain: 0.05f, plantGain: 0.1f, plantingSpots: 3);
            for (var i = 0; i < 14; i++) meter.RemoveTrash();
            for (var i = 0; i < 3; i++) meter.PlantCoral();
            Assert.IsTrue(meter.IsHealed);

            meter.Add(-0.25f);
            Assert.AreEqual(0.75f, meter.Value, 0.001f);
            Assert.IsFalse(meter.IsHealed);

            for (var i = 0; i < 5; i++) meter.RemoveTrash();
            Assert.IsTrue(meter.IsHealed);
            Assert.AreEqual(1f, meter.Value, 0.001f);
        }
    }
}
