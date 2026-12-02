using NUnit.Framework;
using ReefRescue.Core;
using ReefRescue.Creatures;
using ReefRescue.Reef;
using ReefRescue.Player;
using ReefRescue.Story;
using ReefRescue.TrashBeach;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class StoryTests
    {
        [Test]
        public void TutorialTargetInsideViewportKeepsItsProjectedPosition()
        {
            var point = TutorialGuide.ProjectIndicator(new Vector3(0.22f, 0.73f, 4f), out var offscreen);
            Assert.That(offscreen, Is.False);
            Assert.That(point, Is.EqualTo(new Vector2(0.22f, 0.73f)));
        }

        [TestCase(2f, 0.5f, 1f, 0.94f, 0.5f)]
        [TestCase(2f, 0.5f, -1f, 0.06f, 0.5f)]
        [TestCase(0.5f, 3f, 1f, 0.5f, 0.93f)]
        [TestCase(0.5f, 0.5f, -1f, 0.5f, 0.07f)]
        public void OffscreenTutorialTargetPinsToTheCorrectEdge(float x, float y, float depth, float expectedX, float expectedY)
        {
            var point = TutorialGuide.ProjectIndicator(new Vector3(x, y, depth), out var offscreen);
            Assert.That(offscreen, Is.True);
            Assert.That(point.x, Is.EqualTo(expectedX).Within(0.001f));
            Assert.That(point.y, Is.EqualTo(expectedY).Within(0.001f));
        }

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
            Assert.AreEqual(TutorialStage.OpenMap, TutorialGuide.EvaluateWarmupAdvance(TutorialStage.Sprint, 0f, 0f, false, 1.5f, 90f, 4f, 1.5f));
            Assert.AreEqual(TutorialStage.OpenMap, TutorialGuide.EvaluateWarmupAdvance(TutorialStage.OpenMap, 999f, 999f, true, 999f, 90f, 4f, 1.5f));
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
                slot.pendingStoryTransition = (int)StoryStep.MorningCard;
                GameSaveSystem.Save(slot, dir);
                var loaded = GameSaveSystem.Load(slot.slotId, dir);
                Assert.AreEqual((int)StoryStep.MorningCard, loaded.pendingStoryTransition);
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
        public void ShippedTuningHoldsTheOpeningTourAndZone2PreviewShots()
        {
            var tuning = UnityEditor.AssetDatabase.LoadAssetAtPath<StoryTuning>("Assets/_Game/Story/Data/SO_StoryTuning.asset");
            Assert.GreaterOrEqual(tuning.OpeningTourShots.Length, 4);
            Assert.GreaterOrEqual(tuning.Zone2PreviewShots.Length, 2);
            foreach (var shot in tuning.OpeningTourShots)
            {
                Assert.Greater(shot.duration, 0f);
                Assert.IsFalse(string.IsNullOrWhiteSpace(shot.caption));
            }
            var lagoonShots = 0;
            foreach (var shot in tuning.OpeningTourShots)
                if (shot.endPos.y < 0f && shot.endLook.z > 0f && shot.endLook.z < 108f) lagoonShots++;
            Assert.GreaterOrEqual(lagoonShots, 1, "The opening tour dives into the dirty lagoon");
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

        static readonly System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

        sealed class StoryRig : System.IDisposable
        {
            public readonly GameObject Root = new GameObject("StoryRig");
            public readonly GameObject PlayerGo = new GameObject("Player", typeof(CharacterController), typeof(SwimController));
            public readonly GameObject DrainTrash = new GameObject("DrainSetbackTrash");
            public readonly StoryTuning Tuning = ScriptableObject.CreateInstance<StoryTuning>();
            public readonly StoryScript Script = UnityEditor.AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/_Game/Story/Data/SO_StoryScript.asset");
            public readonly StoryManager Story;
            public readonly SwimController Swim;
            public readonly System.Collections.Generic.List<StoryStep> Steps = new System.Collections.Generic.List<StoryStep>();

            public StoryRig()
            {
                Swim = PlayerGo.GetComponent<SwimController>();
                Story = Root.AddComponent<StoryManager>();
                var so = new UnityEditor.SerializedObject(Story);
                so.FindProperty("tuning").objectReferenceValue = Tuning;
                so.FindProperty("script").objectReferenceValue = Script;
                so.FindProperty("swim").objectReferenceValue = Swim;
                so.FindProperty("drainSetbackTrashRoot").objectReferenceValue = DrainTrash;
                so.ApplyModifiedPropertiesWithoutUndo();
                DrainTrash.SetActive(false);
                Story.StepStarted += Steps.Add;
                Story.RestoreStoryState((int)StoryChapter.Chapter1_FirstDive, false, false, false, 0);
            }

            public System.Collections.IEnumerator Routine(string name) =>
                (System.Collections.IEnumerator)typeof(StoryManager).GetMethod(name, Private).Invoke(Story, null);

            public void Dispose()
            {
                Object.DestroyImmediate(Root);
                Object.DestroyImmediate(PlayerGo);
                Object.DestroyImmediate(DrainTrash);
                Object.DestroyImmediate(Tuning);
            }
        }

        static int Pump(System.Collections.IEnumerator routine, int stopAtTick = int.MaxValue, System.Action onTick = null)
        {
            var stack = new System.Collections.Generic.Stack<System.Collections.IEnumerator>();
            stack.Push(routine);
            var ticks = 0;
            while (stack.Count > 0 && ticks < stopAtTick)
            {
                var top = stack.Peek();
                if (!top.MoveNext())
                {
                    stack.Pop();
                    continue;
                }
                if (top.Current is System.Collections.IEnumerator nested)
                {
                    stack.Push(nested);
                    continue;
                }
                ticks++;
                onTick?.Invoke();
                Assert.Less(ticks, 10000, "Story routine never finished");
            }
            return ticks;
        }

        [Test]
        public void RainNightHealsThenTalksThenRainsThenPreviewsThenHandsControlBack()
        {
            using (var rig = new StoryRig())
            {
                Pump(rig.Routine("RainNightRoutine"), onTick: () =>
                {
                    Assert.IsTrue(rig.Swim.IsLocked);
                    Assert.IsTrue(CutsceneState.IsActive);
                    Assert.IsTrue(rig.Story.IsSequenceRunning);
                });
                CollectionAssert.AreEqual(new[]
                {
                    StoryStep.HealAnimation, StoryStep.HealedRadioLines, StoryStep.RainCard,
                    StoryStep.MorningCard, StoryStep.Chapter2Lines, StoryStep.Zone2Preview
                }, rig.Steps);
                Assert.IsFalse(rig.Swim.IsLocked);
                Assert.IsFalse(CutsceneState.IsActive);
                Assert.IsFalse(rig.Story.IsSequenceRunning);
                Assert.AreEqual(StoryChapter.Chapter2_WhereItComesFrom, rig.Story.CurrentChapter);
                Assert.IsTrue(rig.Story.RainNightDone);
                Assert.IsTrue(rig.DrainTrash.activeSelf);
            }
        }

        [Test]
        public void SavingWhileTheRainNightPlaysNeverRecordsTheRainAsDone()
        {
            using (var rig = new StoryRig())
            {
                Pump(rig.Routine("RainNightRoutine"), stopAtTick: 1);
                Assert.AreEqual(StoryStep.RainCard, rig.Story.CurrentStep);
                Assert.IsFalse(rig.Story.RainNightDone);
                Assert.AreEqual(StoryChapter.Chapter1_FirstDive, rig.Story.CurrentChapter);
                Assert.IsFalse(GameSessionController.CanAutosave(true, "slot", CutsceneState.IsActive, rig.Story.IsSequenceRunning));
            }
        }

        [Test]
        public void QuittingBeforeTheStormLeavesChapterOneReadyToReplay()
        {
            using (var rig = new StoryRig())
            {
                Pump(rig.Routine("RainNightRoutine"), stopAtTick: 1);
                rig.Story.AbortActiveSequencesForMenu();
                Assert.AreEqual(StoryChapter.Chapter1_FirstDive, rig.Story.CurrentChapter);
                Assert.IsFalse(rig.Story.RainNightDone);
                Assert.IsFalse(rig.DrainTrash.activeSelf);
                Assert.IsFalse(rig.Swim.IsLocked);
                Assert.IsFalse(CutsceneState.IsActive);
                Assert.IsFalse(rig.Story.IsSequenceRunning);
                Assert.IsTrue(GameSessionController.CanAutosave(true, "slot", CutsceneState.IsActive, rig.Story.IsSequenceRunning));
            }
        }

        [Test]
        public void QuittingAfterTheStormKeepsTheWholeSetback()
        {
            using (var rig = new StoryRig())
            {
                Pump(rig.Routine("RainNightRoutine"), stopAtTick: 2);
                Assert.AreEqual(StoryStep.MorningCard, rig.Story.CurrentStep);
                Assert.AreEqual(StoryStep.MorningCard, rig.Story.PendingTransition);
                rig.Story.AbortActiveSequencesForMenu();
                Assert.AreEqual(StoryChapter.Chapter2_WhereItComesFrom, rig.Story.CurrentChapter);
                Assert.IsTrue(rig.Story.RainNightDone);
                Assert.IsTrue(rig.DrainTrash.activeSelf);
                Assert.IsFalse(rig.Swim.IsLocked);
                Assert.IsFalse(CutsceneState.IsActive);
            }
        }

        [Test]
        public void SavedMorningResumesChapterTwoWithoutRepeatingTheRain()
        {
            using (var rig = new StoryRig())
            {
                rig.Story.RestoreStoryState((int)StoryChapter.Chapter2_WhereItComesFrom, true, false, false, 0,
                    pendingTransition: StoryStep.MorningCard);

                Pump(rig.Routine("RainNightRoutine"));

                CollectionAssert.AreEqual(new[] { StoryStep.MorningCard, StoryStep.Chapter2Lines, StoryStep.Zone2Preview }, rig.Steps);
                Assert.AreEqual(StoryStep.None, rig.Story.PendingTransition);
                Assert.AreEqual(StoryChapter.Chapter2_WhereItComesFrom, rig.Story.CurrentChapter);
            }
        }

        [Test]
        public void EverySequenceLocksThePlayerWithItsOwnKey()
        {
            using (var rig = new StoryRig())
            {
                var ending = new object();
                rig.Swim.SetLocked(ending, true);
                Pump(rig.Routine("RainNightRoutine"));
                Assert.IsTrue(rig.Swim.IsLocked, "A story sequence must not release a lock it does not own");
                rig.Swim.SetLocked(ending, false);
                Assert.IsFalse(rig.Swim.IsLocked);
            }
        }

        [Test]
        public void ChaptersNeverGoBackwards()
        {
            foreach (StoryChapter current in System.Enum.GetValues(typeof(StoryChapter)))
                for (var mask = 0; mask < 16; mask++)
                    Assert.GreaterOrEqual(StoryManager.EvaluateNextChapter(current, (mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, (mask & 8) != 0), current);

            Assert.AreEqual(StoryChapter.Prologue, StoryManager.EvaluateNextChapter(StoryChapter.Prologue, true, true, true, true));
            Assert.AreEqual(StoryChapter.Chapter1_FirstDive, StoryManager.EvaluateNextChapter(StoryChapter.Chapter1_FirstDive, false, true, false, false),
                "Healing the Coral Garden first waits for the rain night");
            Assert.AreEqual(StoryChapter.Chapter3_TheGhostNet, StoryManager.EvaluateNextChapter(StoryChapter.Chapter2_WhereItComesFrom, false, true, false, false));
            Assert.AreEqual(StoryChapter.Chapter3_TheGhostNet, StoryManager.EvaluateNextChapter(StoryChapter.Chapter3_TheGhostNet, true, true, true, false),
                "The meeting waits until Ivan is free");
            Assert.AreEqual(StoryChapter.TownMeetingReady, StoryManager.EvaluateNextChapter(StoryChapter.Chapter3_TheGhostNet, true, true, true, true));
            Assert.AreEqual(StoryChapter.Chapter2_WhereItComesFrom, StoryManager.RestoredChapter(1, true));
            Assert.AreEqual(StoryChapter.Chapter3_TheGhostNet, StoryManager.RestoredChapter(3, false));

            using (var rig = new StoryRig())
            {
                rig.Story.RestoreStoryState((int)StoryChapter.Chapter3_TheGhostNet, false, false, false, 0);
                var restarted = 0;
                GameEvents.ChapterStarted += _ => restarted++;
                typeof(StoryManager).GetMethod("ApplyRainNightOutcome", Private).Invoke(rig.Story, null);
                Assert.AreEqual(StoryChapter.Chapter3_TheGhostNet, rig.Story.CurrentChapter);
                Assert.AreEqual(0, restarted, "A late rain night never replays chapter 2");
            }
        }

        [Test]
        public void TownsfolkWarmUpWithTheBeachRatingInEveryChapter()
        {
            var script = UnityEditor.AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/_Game/Story/Data/SO_StoryScript.asset");
            string Say(string who, StoryChapter chapter, float rating, int ending = 0, bool turtle = false) =>
                TownsfolkLine.Pick(script.TownsfolkLines, who, chapter, rating, ending, turtle);

            foreach (var chapter in new[] { StoryChapter.Chapter1_FirstDive, StoryChapter.Chapter2_WhereItComesFrom, StoryChapter.Chapter3_TheGhostNet })
            {
                var sari = new System.Collections.Generic.HashSet<string> { Say("Bu Sari", chapter, 10f), Say("Bu Sari", chapter, 40f), Say("Bu Sari", chapter, 80f) };
                Assert.AreEqual(3, sari.Count, chapter.ToString());
                var hadi = new System.Collections.Generic.HashSet<string> { Say("Pak Hadi", chapter, 10f), Say("Pak Hadi", chapter, 40f), Say("Pak Hadi", chapter, 80f) };
                Assert.AreEqual(3, hadi.Count, chapter.ToString());
                Assert.AreNotEqual(Say("Pak Darto", chapter, 10f), Say("Pak Darto", chapter, 80f), chapter.ToString());
            }
            Assert.AreNotEqual(Say("Bu Sari", StoryChapter.Chapter1_FirstDive, 10f), Say("Bu Sari", StoryChapter.Chapter2_WhereItComesFrom, 10f));
            StringAssert.Contains("42/100", Say("Pak Hadi", StoryChapter.Chapter1_FirstDive, 42f));
            StringAssert.Contains("71/100", Say("Ivan", StoryChapter.Chapter1_FirstDive, 71f));
            Assert.AreNotEqual(Say("Pak Darto", StoryChapter.Chapter2_WhereItComesFrom, 10f), Say("Pak Darto", StoryChapter.Chapter2_WhereItComesFrom, 10f, turtle: true));
            Assert.AreNotEqual(Say("Bu Sari", StoryChapter.EndingComplete, 90f, 1), Say("Bu Sari", StoryChapter.EndingComplete, 90f, 2));
            Assert.IsNull(Say("Nobody", StoryChapter.Chapter1_FirstDive, 50f));
        }

        [Test]
        public void TheTownMeetingShowsOneEvidenceLinePerSourceFound()
        {
            var script = UnityEditor.AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/_Game/Story/Data/SO_StoryScript.asset");
            var found = script.EvidenceLines(new[] { TrashSource.StormDrain, TrashSource.SarisShack, TrashSource.FishingBoats }, true);
            Assert.AreEqual(4, found.Count);
            StringAssert.Contains("Sari's Shack", found[0].text);
            StringAssert.Contains("storm drain", found[1].text);
            StringAssert.Contains("nets", found[2].text);
            StringAssert.Contains("turtle", found[3].text);
            var none = script.EvidenceLines(new TrashSource[0], false);
            Assert.AreEqual(1, none.Count);
            StringAssert.Contains("empty", none[0].text);
        }

        [TestCase(0, 150)]
        [TestCase(200, 150)]
        [TestCase(1000, 600)]
        public void ThePelangiPlanCostsMostOfYourSavings(int balance, int expected) =>
            Assert.AreEqual(expected, StoryTuning.PlanCost(150, 0.6f, balance));

        [Test]
        public void ChapterTwoStoryLinesAreNarratedByTheRightPeople()
        {
            var script = UnityEditor.AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/_Game/Story/Data/SO_StoryScript.asset");
            foreach (var line in script.SariChapter2Lines) Assert.AreEqual("Bu Sari", line.speaker);
            foreach (var line in script.DartoChapter2Lines) Assert.AreEqual("Pak Darto", line.speaker);
            foreach (var line in script.Chapter3RadioLines) StringAssert.Contains("Radio", line.speaker);
            Assert.IsTrue(System.Array.Exists(script.Chapter2IvanLines, line => line.text.Contains("{rating}")));
            Assert.IsTrue(System.Array.Exists(script.Chapter3RadioLines, line => line.text.Contains("{rating}")));
            var chapterOne = UnityEditor.AssetDatabase.LoadAssetAtPath<ChapterOneScript>("Assets/_Game/Story/Data/SO_ChapterOne.asset");
            foreach (var line in chapterOne.Beat(ChapterOneStep.LagoonHealed).lines) StringAssert.Contains("Radio", line.speaker);
            foreach (var line in chapterOne.Beat(ChapterOneStep.Prologue).lines)
                if (line.speaker == "Pelangi Bay") Assert.IsNull(line.portrait, "The narrator never wears Ivan's face");
        }

        [Test]
        public void AfterIvanIsFreeTheGuidePointsAtTheFirstZoneStillBelowFull()
        {
            Assert.AreEqual(ZoneId.DropOff, StoryManager.NextZoneToHeal(false, false, false));
            Assert.AreEqual(ZoneId.Lagoon, StoryManager.NextZoneToHeal(true, false, true), "A lagoon left dirty after the rain is never skipped");
            Assert.AreEqual(ZoneId.CoralGarden, StoryManager.NextZoneToHeal(true, true, false));
            Assert.IsNull(StoryManager.NextZoneToHeal(true, true, true));
            Assert.AreEqual("Shallow Lagoon", StoryManager.ZoneName(ZoneId.Lagoon));

            var script = UnityEditor.AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/_Game/Story/Data/SO_StoryScript.asset");
            StringAssert.Contains("{zone}", script.HealZoneObjective);
            var ivan = TownsfolkLine.Pick(script.TownsfolkLines, "Ivan", StoryChapter.Chapter3_TheGhostNet, 10f, 0, false);
            StringAssert.Contains("{zone}", ivan);
        }

        [Test]
        public void TheStoryGivesTheNetCutterFromChapterThreeOnAndNeverAsksYouToBuyIt()
        {
            using (var rig = new StoryRig())
            {
                var tools = rig.PlayerGo.AddComponent<DiverTools>();
                var so = new UnityEditor.SerializedObject(rig.Story);
                so.FindProperty("diverTools").objectReferenceValue = tools;
                so.ApplyModifiedPropertiesWithoutUndo();

                rig.Story.RestoreStoryState((int)StoryChapter.Chapter2_WhereItComesFrom, true, false, false, 0);
                Assert.IsFalse(tools.Has(ToolKind.NetCutter), "No cutter before the ghost net, so the turtle waits for chapter 3");

                typeof(StoryManager).GetMethod("ApplyChapter3Outcome", Private).Invoke(rig.Story, null);
                Assert.IsTrue(tools.Has(ToolKind.NetCutter));

                var oldSave = rig.PlayerGo.AddComponent<DiverTools>();
                so.FindProperty("diverTools").objectReferenceValue = oldSave;
                so.ApplyModifiedPropertiesWithoutUndo();
                rig.Story.RestoreStoryState((int)StoryChapter.TownMeetingReady, true, false, true, 0);
                Assert.IsTrue(oldSave.Has(ToolKind.NetCutter), "An old save past chapter 3 gets the cutter on load");
            }

            var script = UnityEditor.AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/_Game/Story/Data/SO_StoryScript.asset");
            StringAssert.DoesNotContain("Net Cutter", script.Chapter3Objective);
            Assert.IsTrue(System.Array.Exists(script.Chapter3RadioLines, line => line.text.Contains("net cutter")), "Ivan says where the cutter came from");
            foreach (var line in script.Chapter3RadioLines) StringAssert.DoesNotContain("Grab the", line.text);
        }

        [Test]
        public void TownsfolkReactWhileIvanIsTrapped()
        {
            var script = UnityEditor.AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/_Game/Story/Data/SO_StoryScript.asset");
            foreach (var who in new[] { "Pak Hadi", "Bu Sari", "Pak Darto" })
            {
                var trapped = TownsfolkLine.Pick(script.TownsfolkLines, who, StoryChapter.Chapter3_TheGhostNet, 50f, 0, false, true);
                StringAssert.Contains("Ivan", trapped, who);
                Assert.AreNotEqual(trapped, TownsfolkLine.Pick(script.TownsfolkLines, who, StoryChapter.Chapter3_TheGhostNet, 50f, 0, false), who);
            }
        }

        [Test]
        public void IvansThanksSurviveAReloadDuringHisAscent()
        {
            using (var rig = new StoryRig())
            {
                rig.Story.RestoreStoryState((int)StoryChapter.Chapter3_TheGhostNet, true, false, true, 0, true, true, StoryStep.IvanFreedLines);
                Assert.AreEqual(StoryStep.IvanFreedLines, rig.Story.PendingTransition);
                Pump(rig.Routine("IvanFreedRoutine"));
                CollectionAssert.Contains(rig.Steps, StoryStep.IvanFreedLines);
                Assert.AreEqual(StoryStep.None, rig.Story.PendingTransition);
                Assert.IsFalse(rig.Story.IsSequenceRunning);
            }
        }

        [Test]
        public void CardLettersPopPastFullSizeThenSettle()
        {
            Assert.AreEqual(0f, StoryOverlaysUi.LetterPopScale(0f));
            Assert.Greater(StoryOverlaysUi.LetterPopScale(0.4f), 1.5f);
            Assert.AreEqual(1f, StoryOverlaysUi.LetterPopScale(1f));
            var previous = 0f;
            for (var u = 0.02f; u < 0.4f; u += 0.02f)
            {
                var size = StoryOverlaysUi.LetterPopScale(u);
                Assert.Greater(size, previous);
                previous = size;
            }
        }

        [Test]
        public void PlayerStaysOnTheBeachUntilTheShopAndOutOfZonesNotYetUnlocked()
        {
            Assert.AreEqual(StoryAccessGate.Gate.Shop, StoryAccessGate.ActiveGate(TutorialStage.CheckShop, false, false, false));
            Assert.AreEqual(StoryAccessGate.Gate.Lagoon, StoryAccessGate.ActiveGate(TutorialStage.SortAtBins, false, false, false));
            Assert.AreEqual(StoryAccessGate.Gate.Lagoon, StoryAccessGate.ActiveGate(TutorialStage.Completed, false, false, false));
            Assert.AreEqual(StoryAccessGate.Gate.Talk, StoryAccessGate.ActiveGate(TutorialStage.Completed, false, false, true));
            Assert.AreEqual(StoryAccessGate.Gate.Garden, StoryAccessGate.ActiveGate(TutorialStage.Completed, true, false, false));
            Assert.AreEqual(StoryAccessGate.Gate.None, StoryAccessGate.ActiveGate(TutorialStage.Completed, true, true, false));
            Assert.AreEqual(0f, StoryAccessGate.PushBack(80f, 86f, 3f));
            Assert.Less(StoryAccessGate.PushBack(85f, 86f, 3f), 0f);
            Assert.AreEqual(-1f, StoryAccessGate.PushBack(90f, 86f, 3f));
            Assert.AreEqual(0f, StoryAccessGate.PushBack(500f, float.PositiveInfinity, 3f));
        }

        [Test]
        public void NewGamesStartWithTheHudGuideAndShotsCanBeFinishedEarly()
        {
            var go = new GameObject("Guide");
            try
            {
                Assert.AreEqual(TutorialStage.HudTour, go.AddComponent<TutorialGuide>().Stage);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            Assert.AreEqual(TutorialStage.LookAround, TutorialGuide.StageFromSave(null, 0, false));
            Assert.AreEqual(0f, StoryCutsceneCamera.ShotProgress(0f, 3f));
            Assert.AreEqual(1f, StoryCutsceneCamera.ShotProgress(3f, 3f));
            Assert.AreEqual(1f, StoryCutsceneCamera.ShotProgress(9f, 3f));
            Assert.Less(StoryCutsceneCamera.ShotProgress(0.3f, 3f), 0.03f, "Shots ease in gently instead of lurching");
            Assert.AreEqual(1f, StoryCutsceneCamera.RushRate(3f, 3f, 0.6f));
            Assert.AreEqual(5f, StoryCutsceneCamera.RushRate(0f, 3f, 0.6f), 1e-4f, "Pressing continue finishes the move in a fraction of a second instead of snapping");
        }

        [Test]
        public void BrandingUsesTheLogoTitleCardAndFredokaEverywhere()
        {
            StringAssert.Contains("menu-logo", System.IO.File.ReadAllText("Assets/_Game/Player/UI/GameMenus.uxml"));
            StringAssert.Contains("ending-title", System.IO.File.ReadAllText("Assets/_Game/Story/UI/StoryOverlays.uxml"));
            var uss = System.IO.File.ReadAllText("Assets/_Game/Player/UI/Ui.uss");
            StringAssert.DoesNotContain("Nunito", uss, "Every UI text uses Fredoka");
            Assert.IsNotNull(UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Core/Branding/ReefRescueLogo.png"));
            Assert.IsNotNull(UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Core/Branding/ReefRescueTitleCard.png"));
        }

        [Test]
        public void TownTalksCutAwayToWhatTheSpeakerIsTalkingAbout()
        {
            foreach (var name in new[] { "Chapter2_Sari_01", "Chapter2_Sari_02", "Chapter2_Darto_01", "Chapter2_Darto_02", "Chapter2_Darto_03", "Meeting_Hadi_01",
                         "Meeting_Evidence_Cups", "Meeting_Evidence_Drain", "Meeting_Evidence_Nets", "Meeting_Evidence_Turtle", "Meeting_Evidence_Tourists", "Meeting_Darto", "Meeting_Darto_Turtle" })
            {
                var line = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueLine>($"Assets/_Game/Story/Data/SO_DialogueLine_{name}.asset");
                Assert.IsNotNull(line, name);
                Assert.IsTrue(line.cutaway, name + " should cut to what is being talked about");
                Assert.GreaterOrEqual(line.cutawayShot.duration, 4f, name);
                Assert.Less(Vector3.Distance(line.cutawayShot.startPos, line.cutawayShot.endPos), 3f, name + " should drift slowly, not fly");
                Assert.Greater(Vector3.Distance(line.cutawayShot.endPos, line.cutawayShot.endLook), 0.6f, name);
            }
            Assert.IsFalse(UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueLine>("Assets/_Game/Story/Data/SO_DialogueLine_Chapter2_Sari_03.asset").cutaway, "Promises stay on the speaker's face");
        }

        [Test]
        public void CinematicCameraDissolvesOnBigJumpsAndFramesSpeakersFromOneSide()
        {
            Assert.IsTrue(ReefRescue.Core.CinematicMotion.NeedsDissolve(new Vector3(0f, -5f, 0f), new Vector3(0f, 3f, 2f), 12f), "Crossing the water surface should dissolve");
            Assert.IsTrue(ReefRescue.Core.CinematicMotion.NeedsDissolve(Vector3.up, Vector3.up + Vector3.forward * 30f, 12f));
            Assert.IsFalse(ReefRescue.Core.CinematicMotion.NeedsDissolve(Vector3.up, Vector3.up + Vector3.forward * 4f, 12f));
            Assert.AreEqual(0f, ReefRescue.Core.CinematicMotion.Ease(0f));
            Assert.AreEqual(1f, ReefRescue.Core.CinematicMotion.Ease(1f));
            Assert.AreEqual(0.5f, ReefRescue.Core.CinematicMotion.Ease(0.5f), 1e-4f);
            var head = new Vector3(0f, 1.7f, 0f);
            var listener = new Vector3(0f, 1.6f, 5f);
            var right = ReefRescue.Core.CinematicMotion.SpeakerFraming(head, listener, 1f, 28f, 1.7f, out var lookRight);
            var left = ReefRescue.Core.CinematicMotion.SpeakerFraming(head, listener, -1f, 28f, 1.7f, out _);
            Assert.Greater(right.z, head.z, "The camera stays on the listener's side of the speaker");
            Assert.Less(right.x * left.x, 0f, "The two sides mirror each other across the line of action");
            Assert.AreEqual(1.7f, Vector3.Distance(new Vector3(right.x, head.y, right.z), head), 0.05f);
            Assert.Less(lookRight.y, head.y, "Framing leaves headroom by aiming just below the eyes");
        }

        [Test]
        public void EachZoneOpensOnlyAfterTheStoryBeforeItIsFinished()
        {
            foreach (var chapter in new[] { StoryChapter.Prologue, StoryChapter.Chapter1_FirstDive })
            {
                Assert.IsTrue(StoryManager.IsZoneOpen(ZoneId.Lagoon, chapter, false, false));
                Assert.IsFalse(StoryManager.IsZoneOpen(ZoneId.CoralGarden, chapter, true, true));
                Assert.IsFalse(StoryManager.IsZoneOpen(ZoneId.DropOff, chapter, true, true));
            }
            Assert.IsFalse(StoryManager.IsZoneOpen(ZoneId.CoralGarden, StoryChapter.Chapter2_WhereItComesFrom, false, false), "Garden waits for both town talks");
            Assert.IsFalse(StoryManager.IsZoneOpen(ZoneId.CoralGarden, StoryChapter.Chapter2_WhereItComesFrom, true, false));
            Assert.IsFalse(StoryManager.IsZoneOpen(ZoneId.CoralGarden, StoryChapter.Chapter2_WhereItComesFrom, false, true));
            Assert.IsTrue(StoryManager.IsZoneOpen(ZoneId.CoralGarden, StoryChapter.Chapter2_WhereItComesFrom, true, true));
            Assert.IsFalse(StoryManager.IsZoneOpen(ZoneId.DropOff, StoryChapter.Chapter2_WhereItComesFrom, true, true), "Drop-off waits for chapter 3");
            Assert.IsTrue(StoryManager.IsZoneOpen(ZoneId.DropOff, StoryChapter.Chapter3_TheGhostNet, false, false));
            Assert.IsTrue(StoryManager.IsZoneOpen(ZoneId.CoralGarden, StoryChapter.TownMeetingReady, false, false));
        }

        [Test]
        public void CoralGardenWaitsUntilTheStormTrashIsCleared()
        {
            Assert.IsFalse(StoryManager.IsZoneOpen(ZoneId.CoralGarden, StoryChapter.Chapter2_WhereItComesFrom, true, true, 3));
            Assert.IsTrue(StoryManager.IsZoneOpen(ZoneId.CoralGarden, StoryChapter.Chapter2_WhereItComesFrom, true, true, 0));
            Assert.IsTrue(StoryManager.IsZoneOpen(ZoneId.CoralGarden, StoryChapter.Chapter3_TheGhostNet, true, true, 3));
            Assert.AreEqual(StoryAccessGate.Gate.Storm, StoryAccessGate.ActiveGate(TutorialStage.Completed, false, false, false, true));
            Assert.AreEqual(StoryAccessGate.Gate.Talk, StoryAccessGate.ActiveGate(TutorialStage.Completed, false, false, true, true));
        }
    }
}
