using System.Collections.Generic;
using NUnit.Framework;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Tests
{
    public class AudioSettingsTests
    {
        sealed class FakeAudioPrefsStore : IAudioPrefsStore
        {
            public readonly Dictionary<string, float> Values = new Dictionary<string, float>();
            public int SaveCount;

            public bool HasKey(string key) => Values.ContainsKey(key);
            public float GetFloat(string key, float defaultValue) => Values.TryGetValue(key, out var v) ? v : defaultValue;
            public void SetFloat(string key, float value) => Values[key] = value;
            public void Save() => SaveCount++;
        }

        FakeAudioPrefsStore store;

        [SetUp]
        public void SetUp()
        {
            store = new FakeAudioPrefsStore();
            GameAudioSettings.SetStoreForTest(store);
        }

        [TearDown]
        public void TearDown()
        {
            GameAudioSettings.SetStoreForTest(null);
        }

        [Test]
        public void DefaultsAreAllOneWhenStoreIsEmpty()
        {
            GameAudioSettings.Initialize();
            Assert.AreEqual(1f, GameAudioSettings.MasterVolume, 0.0001f);
            Assert.AreEqual(1f, GameAudioSettings.MusicVolume, 0.0001f);
            Assert.AreEqual(1f, GameAudioSettings.SfxVolume, 0.0001f);
        }

        [Test]
        public void VolumesClampToZeroAndOne()
        {
            GameAudioSettings.Initialize();
            GameAudioSettings.SetMaster(-0.5f);
            GameAudioSettings.SetMusic(1.75f);
            GameAudioSettings.SetSfx(2.3f);

            Assert.AreEqual(0f, GameAudioSettings.MasterVolume, 0.0001f);
            Assert.AreEqual(1f, GameAudioSettings.MusicVolume, 0.0001f);
            Assert.AreEqual(1f, GameAudioSettings.SfxVolume, 0.0001f);

            GameAudioSettings.SetSfx(-1f);
            Assert.AreEqual(0f, GameAudioSettings.SfxVolume, 0.0001f);
        }

        [Test]
        public void SaveAndInitializeRoundTripsPersistedValues()
        {
            GameAudioSettings.Initialize();
            GameAudioSettings.SetMaster(0.45f);
            GameAudioSettings.SetMusic(0.6f);
            GameAudioSettings.SetSfx(0.25f);
            GameAudioSettings.Save();

            Assert.AreEqual(1, store.SaveCount);
            Assert.AreEqual(0.45f, store.Values[GameAudioSettings.MasterKey], 0.0001f);
            Assert.AreEqual(0.6f, store.Values[GameAudioSettings.MusicKey], 0.0001f);
            Assert.AreEqual(0.25f, store.Values[GameAudioSettings.SfxKey], 0.0001f);

            GameAudioSettings.SetStoreForTest(store);
            GameAudioSettings.Initialize();
            Assert.AreEqual(0.45f, GameAudioSettings.MasterVolume, 0.0001f);
            Assert.AreEqual(0.6f, GameAudioSettings.MusicVolume, 0.0001f);
            Assert.AreEqual(0.25f, GameAudioSettings.SfxVolume, 0.0001f);
        }

        [Test]
        public void SliderChangesReachTheStoreWithoutAnExplicitSave()
        {
            GameAudioSettings.Initialize();
            GameAudioSettings.SetMaster(0.3f);
            GameAudioSettings.SetMusic(0.4f);
            GameAudioSettings.SetSfx(0.5f);

            Assert.AreEqual(0, store.SaveCount);
            Assert.AreEqual(0.3f, store.Values[GameAudioSettings.MasterKey], 0.0001f);
            Assert.AreEqual(0.4f, store.Values[GameAudioSettings.MusicKey], 0.0001f);
            Assert.AreEqual(0.5f, store.Values[GameAudioSettings.SfxKey], 0.0001f);

            GameAudioSettings.SetStoreForTest(store);
            Assert.AreEqual(0.3f, GameAudioSettings.MasterVolume, 0.0001f);
            Assert.AreEqual(0.4f, GameAudioSettings.MusicVolume, 0.0001f);
            Assert.AreEqual(0.5f, GameAudioSettings.SfxVolume, 0.0001f);
        }

        [Test]
        public void ScaleMusicAndScaleSfxMultiplyClampedBaseVolume()
        {
            GameAudioSettings.Initialize();
            GameAudioSettings.SetMusic(0.5f);
            GameAudioSettings.SetSfx(0.4f);

            Assert.AreEqual(0.25f, GameAudioSettings.ScaleMusic(0.5f), 0.0001f);
            Assert.AreEqual(0.5f, GameAudioSettings.ScaleMusic(2f), 0.0001f);
            Assert.AreEqual(0f, GameAudioSettings.ScaleMusic(-0.2f), 0.0001f);

            Assert.AreEqual(0.3f, GameAudioSettings.ScaleSfx(0.75f), 0.0001f);
            Assert.AreEqual(0.4f, GameAudioSettings.ScaleSfx(), 0.0001f);
        }

        [Test]
        public void ResetDefaultsRestoresOnesAndSavesAndRaisesChanged()
        {
            GameAudioSettings.Initialize();
            GameAudioSettings.SetMaster(0.2f);
            GameAudioSettings.SetMusic(0.3f);
            GameAudioSettings.SetSfx(0.4f);

            var changedCount = 0;
            void OnChanged() => changedCount++;
            GameAudioSettings.Changed += OnChanged;
            try
            {
                GameAudioSettings.ResetDefaults(persist: true);
                Assert.AreEqual(1f, GameAudioSettings.MasterVolume, 0.0001f);
                Assert.AreEqual(1f, GameAudioSettings.MusicVolume, 0.0001f);
                Assert.AreEqual(1f, GameAudioSettings.SfxVolume, 0.0001f);
                Assert.AreEqual(1, store.SaveCount);
                Assert.AreEqual(1, changedCount);
            }
            finally
            {
                GameAudioSettings.Changed -= OnChanged;
            }
        }

        [Test]
        public void ChangedEventFiresOnlyWhenValueActuallyChanges()
        {
            GameAudioSettings.Initialize();
            var calls = 0;
            void OnChanged() => calls++;
            GameAudioSettings.Changed += OnChanged;
            try
            {
                GameAudioSettings.SetMaster(1f);
                Assert.AreEqual(0, calls);
                GameAudioSettings.SetMaster(0.8f);
                GameAudioSettings.SetMusic(0.7f);
                GameAudioSettings.SetSfx(0.6f);
                Assert.AreEqual(3, calls);
            }
            finally
            {
                GameAudioSettings.Changed -= OnChanged;
            }
        }

        [Test]
        public void AmbientAudioSynthLoopingClipsHaveSmoothWrapSeamsAndSpeedboatClip()
        {
            AudioClip[] loopingClips =
            {
                AmbientAudioSynth.BeachBgm,
                AmbientAudioSynth.UnderwaterBgm,
                AmbientAudioSynth.SurfAmbience,
                AmbientAudioSynth.UnderwaterAmbience,
                AmbientAudioSynth.HealedReefBgm,
                AmbientAudioSynth.RainStorm,
                AmbientAudioSynth.SpeedboatEngine
            };

            foreach (var clip in loopingClips)
            {
                Assert.IsNotNull(clip);
                Assert.Greater(clip.samples, 0);
                var wrapDelta = AmbientAudioSynth.SampleDeltaAtWrap(clip);
                Assert.LessOrEqual(wrapDelta, 0.06f, $"{clip.name} wrap discontinuity too high: {wrapDelta}");
            }
        }

        [Test]
        public void EachActionHasItsOwnSound()
        {
            var clips = new[]
            {
                ReefRescue.Player.UiSounds.Click, ReefRescue.Player.UiSounds.Open, ReefRescue.Player.UiSounds.Blip,
                ReefRescue.Player.UiSounds.Hover, ReefRescue.Player.UiSounds.Select, ReefRescue.Player.UiSounds.Close,
                ReefRescue.Player.UiSounds.ShopOpen, ReefRescue.Player.UiSounds.StationOpen, ReefRescue.Player.UiSounds.LogOpen,
                ReefRescue.Player.UiSounds.HelpOpen, ReefRescue.Player.UiSounds.BoatPanelOpen, ReefRescue.Player.UiSounds.DialogueOpen,
                ReefRescue.Player.UiSounds.MapOpen, ReefRescue.Player.UiSounds.MapClose, ReefRescue.Player.UiSounds.Objective,
                ReefRescue.Player.UiSounds.TutorialStep, ReefRescue.Player.UiSounds.TourNext, ReefRescue.Player.UiSounds.Chapter,
                ReefRescue.Player.UiSounds.CaptionNext, ReefRescue.Player.PlayerSounds.LowOxygen,
                ReefRescue.TrashBeach.BeachSounds.Purchase, ReefRescue.TrashBeach.BeachSounds.CantAfford,
                ReefRescue.TrashBeach.BeachSounds.ClinicGreeting, ReefRescue.TrashBeach.BeachSounds.ClinicHeal,
                ReefRescue.TrashBeach.BeachSounds.SpeedboatLocked, ReefRescue.TrashBeach.BeachSounds.QuickDump,
                ReefRescue.TrashBeach.BeachSounds.ChairSit, ReefRescue.TrashBeach.BeachSounds.ChairStand,
                ReefRescue.TrashBeach.SortingSounds.Chime, ReefRescue.TrashBeach.SortingSounds.Coin, ReefRescue.TrashBeach.SortingSounds.Buzz
            };
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var clip in clips)
            {
                Assert.IsNotNull(clip);
                Assert.Greater(clip.length, 0.02f, clip.name);
                Assert.IsTrue(names.Add(clip.name), clip.name + " is used twice");
            }
            foreach (var file in System.IO.Directory.GetFiles("Assets/_Game/TrashBeach/Scripts", "*.cs"))
            {
                var code = System.IO.File.ReadAllText(file);
                if (file.EndsWith("StationPanel.cs") || file.EndsWith("SortingSounds.cs") || file.EndsWith("TrashLogPanel.cs")) continue;
                StringAssert.DoesNotContain("SortingSounds.Buzz", code, file);
                StringAssert.DoesNotContain("SortingSounds.Chime", code, file);
            }
        }
    }
}
