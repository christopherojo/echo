using System.Collections.Generic;
using Echo.Menus;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class GameSettingsTests
    {
        [Test]
        public void Volume_StepsByTenAndClamps()
        {
            var settings = new GameSettings { MasterVolume = 90 };
            settings.StepVolume(1);
            Assert.That(settings.MasterVolume, Is.EqualTo(100));
            settings.StepVolume(1);
            Assert.That(settings.MasterVolume, Is.EqualTo(100));
            settings.MasterVolume = 0;
            settings.StepVolume(-1);
            Assert.That(settings.MasterVolume, Is.EqualTo(0));
        }

        [Test]
        public void FrameCap_CyclesThroughOptionsAndWraps()
        {
            var settings = new GameSettings { FrameCap = 0 };
            settings.StepFrameCap(-1);
            Assert.That(settings.FrameCap, Is.EqualTo(240));
            settings.StepFrameCap(1);
            Assert.That(settings.FrameCap, Is.EqualTo(0));
            settings.StepFrameCap(1);
            Assert.That(settings.FrameCap, Is.EqualTo(30));
            Assert.That(GameSettings.FrameCapLabel(0), Is.EqualTo("Unlimited"));
        }

        [Test]
        public void ResolutionOptions_AreDistinctSortedAndIncludeCurrent()
        {
            var available = new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1920, 1080) };

            List<Vector2Int> options = GameSettings.ResolutionOptions(available, new Vector2Int(1600, 900));

            Assert.That(options, Is.EqualTo(new[] { new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080) }));
        }

        [Test]
        public void StepResolution_MovesFromTheNearestOption()
        {
            var options = new List<Vector2Int> { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440) };
            var settings = new GameSettings { Width = 1900, Height = 1000 };

            settings.StepResolution(1, options);

            Assert.That(new Vector2Int(settings.Width, settings.Height), Is.EqualTo(new Vector2Int(2560, 1440)));
            settings.StepResolution(1, options);
            Assert.That(new Vector2Int(settings.Width, settings.Height), Is.EqualTo(new Vector2Int(1280, 720)), "Wraps around.");
        }

        [Test]
        public void Json_RoundTrips()
        {
            var settings = new GameSettings { Fullscreen = false, Width = 1280, Height = 720, VSync = false, FrameCap = 144, MasterVolume = 30, SfxVolume = 80, MusicVolume = 50 };

            GameSettings loaded = GameSettings.FromJson(settings.ToJson());

            Assert.That(loaded.Fullscreen, Is.False);
            Assert.That(loaded.Width, Is.EqualTo(1280));
            Assert.That(loaded.Height, Is.EqualTo(720));
            Assert.That(loaded.VSync, Is.False);
            Assert.That(loaded.FrameCap, Is.EqualTo(144));
            Assert.That(loaded.MasterVolume, Is.EqualTo(30));
            Assert.That(loaded.SfxVolume, Is.EqualTo(80));
            Assert.That(loaded.MusicVolume, Is.EqualTo(50));
        }

        [Test]
        public void FromJson_MissingOrBadValues_FallBackToDefaults()
        {
            Assert.That(GameSettings.FromJson(string.Empty).MasterVolume, Is.EqualTo(new GameSettings().MasterVolume));

            GameSettings fixedUp = GameSettings.FromJson("{\"MasterVolume\":137,\"FrameCap\":75,\"Width\":-5,\"Height\":10}");

            Assert.That(fixedUp.MasterVolume, Is.EqualTo(100));
            Assert.That(fixedUp.FrameCap, Is.EqualTo(0));
            Assert.That(fixedUp.Width, Is.EqualTo(0));
            Assert.That(fixedUp.Height, Is.EqualTo(0));
        }
    }
}
