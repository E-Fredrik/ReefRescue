using NUnit.Framework;
using ReefRescue.Story;
using ReefRescue.TrashBeach;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class SpeedboatTests
    {
        [TestCase(StoryChapter.Prologue, false, false, false)]
        [TestCase(StoryChapter.Chapter1_FirstDive, false, false, false)]
        [TestCase(StoryChapter.Chapter2_WhereItComesFrom, false, false, true)]
        [TestCase(StoryChapter.Chapter3_TheGhostNet, false, false, true)]
        [TestCase(StoryChapter.Prologue, true, false, true)]
        [TestCase(StoryChapter.Prologue, false, true, true)]
        public void UnlockRequiresLagoonHealedOrChapterTwo(
            StoryChapter chapter,
            bool rainNightDone,
            bool lagoonHealed,
            bool expected)
        {
            Assert.AreEqual(expected, SpeedboatFerry.IsUnlocked(chapter, rainNightDone, lagoonHealed));
        }

        [Test]
        public void EvaluateRouteHitsEndpointsMidpointAndNormalizedTangent()
        {
            var start = new Vector3(16f, 0f, 16.5f);
            var control = new Vector3(19f, 0f, 76f);
            var end = new Vector3(8f, 0f, 136f);

            SpeedboatFerry.EvaluateRoute(start, control, end, 0f, out var p0, out var t0);
            Assert.AreEqual(start.x, p0.x, 1e-4f);
            Assert.AreEqual(start.y, p0.y, 1e-4f);
            Assert.AreEqual(start.z, p0.z, 1e-4f);
            Assert.AreEqual(1f, t0.magnitude, 1e-4f);
            Assert.Greater(Vector3.Dot(t0, (control - start).normalized), 0.99f);

            SpeedboatFerry.EvaluateRoute(start, control, end, 0.5f, out var pMid, out var tMid);
            var expectedMid = 0.25f * start + 0.5f * control + 0.25f * end;
            Assert.AreEqual(expectedMid.x, pMid.x, 1e-4f);
            Assert.AreEqual(expectedMid.y, pMid.y, 1e-4f);
            Assert.AreEqual(expectedMid.z, pMid.z, 1e-4f);
            Assert.AreEqual(1f, tMid.magnitude, 1e-4f);

            SpeedboatFerry.EvaluateRoute(start, control, end, 1f, out var p1, out var t1);
            Assert.AreEqual(end.x, p1.x, 1e-4f);
            Assert.AreEqual(end.y, p1.y, 1e-4f);
            Assert.AreEqual(end.z, p1.z, 1e-4f);
            Assert.AreEqual(1f, t1.magnitude, 1e-4f);
            Assert.Greater(Vector3.Dot(t1, (end - control).normalized), 0.99f);
        }

        [TestCase(true, false, "[E] Ride speedboat to Coral Garden")]
        [TestCase(true, true, "[E] Ride speedboat to Mainland Dock")]
        [TestCase(false, false, "[E] Speedboat locked — Heal Zone 1 Lagoon first")]
        [TestCase(false, true, "[E] Speedboat locked — Heal Zone 1 Lagoon first")]
        public void PromptForMatchesUnlockAndDirection(bool unlocked, bool fromZone2, string expected)
        {
            Assert.AreEqual(expected, SpeedboatFerry.PromptFor(unlocked, fromZone2));
        }
    }
}
