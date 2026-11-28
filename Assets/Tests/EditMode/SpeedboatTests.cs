using ReefRescue.Core;
using NUnit.Framework;
using ReefRescue.Story;
using ReefRescue.TrashBeach;
using UnityEditor;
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
        [TestCase(false, false, "[E] Speedboat locked: heal Zone 1 Lagoon first")]
        [TestCase(false, true, "[E] Speedboat locked: heal Zone 1 Lagoon first")]
        public void PromptForMatchesUnlockAndDirection(bool unlocked, bool fromZone2, string expected)
        {
            var settings = ScriptableObject.CreateInstance<SpeedboatSettings>();
            try
            {
                Assert.AreEqual(expected, settings.PromptFor(unlocked, fromZone2));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void RouteEndpointsAndControlComeFromSettings()
        {
            var settings = ScriptableObject.CreateInstance<SpeedboatSettings>();
            var mainland = new GameObject("Mainland");
            try
            {
                var so = new SerializedObject(settings);
                so.FindProperty("routeControl").vector3Value = new Vector3(1f, 2f, 3f);
                so.FindProperty("mainlandDock").vector3Value = new Vector3(-4f, 0f, -4f);
                so.FindProperty("zone2Anchor").vector3Value = new Vector3(40f, 0f, 90f);
                so.ApplyModifiedPropertiesWithoutUndo();

                settings.Route(false, null, null, out var start, out var control, out var end);
                Assert.AreEqual(new Vector3(-4f, 0f, -4f), start);
                Assert.AreEqual(new Vector3(1f, 2f, 3f), control);
                Assert.AreEqual(new Vector3(40f, 0f, 90f), end);

                SpeedboatFerry.EvaluateRoute(start, control, end, 0.5f, out var mid, out _);
                var expectedMid = 0.25f * start + 0.5f * control + 0.25f * end;
                Assert.Less(Vector3.Distance(expectedMid, mid), 1e-4f);

                mainland.transform.position = new Vector3(7f, 1f, 7f);
                settings.Route(true, mainland.transform, null, out var backStart, out _, out var backEnd);
                Assert.AreEqual(new Vector3(40f, 0f, 90f), backStart);
                Assert.AreEqual(new Vector3(7f, 1f, 7f), backEnd);
            }
            finally
            {
                Object.DestroyImmediate(mainland);
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void ArrivalPoseAndBoatMotionComeFromSettings()
        {
            var settings = ScriptableObject.CreateInstance<SpeedboatSettings>();
            try
            {
                var so = new SerializedObject(settings);
                so.FindProperty("mainlandDisembark").vector3Value = new Vector3(3f, 1f, 3f);
                so.FindProperty("mainlandArrivalYaw").floatValue = 90f;
                so.FindProperty("bobHeight").floatValue = 0f;
                so.FindProperty("rollDegrees").floatValue = 0f;
                so.FindProperty("pitchDegrees").floatValue = 0f;
                so.FindProperty("noseUpDegrees").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();

                Assert.AreEqual(new Vector3(3f, 1f, 3f), settings.ArrivalPosition(true, null));
                Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), settings.ArrivalRotation(true)), 0.01f);
                Assert.AreEqual(0f, settings.BobOffset(1.3f), 1e-6f);
                Assert.Less(Quaternion.Angle(Quaternion.identity, settings.Tilt(1.3f)), 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void SpeedboatAssetMatchesTheTunedDefaults()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SpeedboatSettings>("Assets/_Game/TrashBeach/Data/SO_Speedboat.asset");
            var defaults = ScriptableObject.CreateInstance<SpeedboatSettings>();
            try
            {
                Assert.IsNotNull(asset);
                var expected = new SerializedObject(defaults).GetIterator();
                var actual = new SerializedObject(asset);
                var compared = 0;
                for (var more = expected.NextVisible(true); more; more = expected.NextVisible(false))
                {
                    if (expected.name == "m_Script") continue;
                    var property = actual.FindProperty(expected.propertyPath);
                    Assert.IsNotNull(property, expected.propertyPath);
                    Assert.IsTrue(SerializedProperty.DataEquals(expected, property), expected.propertyPath);
                    compared++;
                }
                Assert.Greater(compared, 20);
            }
            finally
            {
                Object.DestroyImmediate(defaults);
            }
        }

        [TestCase(ZoneId.Lagoon, false, false, true)]
        [TestCase(ZoneId.CoralGarden, false, false, false)]
        [TestCase(ZoneId.CoralGarden, true, false, true)]
        [TestCase(ZoneId.DropOff, true, false, false)]
        [TestCase(ZoneId.DropOff, true, true, true)]
        public void SpeedboatDestinationsUnlockZoneByZone(ZoneId zone, bool lagoonHealed, bool gardenHealed, bool expected) =>
            Assert.AreEqual(expected, SpeedboatSettings.IsDestinationUnlocked(zone, lagoonHealed, gardenHealed));

        [Test]
        public void ZoneThreeRouteBendsAwayFromTheStraightLine()
        {
            var settings = ScriptableObject.CreateInstance<SpeedboatSettings>();
            var start = new Vector3(8f, 0f, 136f);
            var end = new Vector3(8f, 0f, 214f);
            var control = settings.RouteControl(ZoneId.CoralGarden, ZoneId.DropOff, start, end);
            Assert.AreEqual(175f, control.z, 0.001f);
            Assert.Greater(Mathf.Abs(control.x - 8f), 5f);
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void EveryZoneHasItsOwnTitleAndCaption()
        {
            var settings = ScriptableObject.CreateInstance<SpeedboatSettings>();
            Assert.AreNotEqual(settings.TitleFor(ZoneId.CoralGarden), settings.TitleFor(ZoneId.DropOff));
            Assert.AreNotEqual(settings.CaptionFor(ZoneId.Lagoon), settings.CaptionFor(ZoneId.DropOff));
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void ShopSellsTheTrashScannerForOneHundredFifty()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ShopSettings>("Assets/_Game/TrashBeach/Data/SO_Shop.asset");
            var scanner = asset.Upgrade(UpgradeKind.TrashScanner);
            Assert.IsNotNull(scanner);
            Assert.AreEqual(150, scanner.Cost(0));
            Assert.IsNotNull(scanner.Icon);
        }
    }
}
