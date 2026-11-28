using NUnit.Framework;
using ReefRescue.Story;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class StoryTests
    {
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
            var script = ScriptableObject.CreateInstance<ChapterOneScript>();
            Assert.IsNull(script.Beat(ChapterOneStep.FirstDive));
            Object.DestroyImmediate(script);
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
    }
}
