using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>The drum's time: it goes on evenly whatever the frame rate, and knows its own holes and doubles.</summary>
    public class BeatClockTests
    {
        static readonly float[] Even = { 0f, 1f, 2f, 3f }, Missing = { 0f, 1f, 3f }, Double = { 0f, 1f, 2f, 3f, 3.5f };

        static List<double> Listen(BeatClock clock, float seconds, float dt)
        {
            var heard = new List<double>();
            for (int i = 0; i < (int)System.Math.Round(seconds / dt); i++)
            {
                clock.Tick(dt);
                heard.AddRange(clock.Struck);
            }

            return heard;
        }

        [TestCase(1f / 30f)]
        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        [TestCase(0.9f)]
        public void EveryStrokeFallsOnce_WhateverTheFrameRate(float dt)
        {
            var clock = new BeatClock();
            clock.Start(Double, 0.5f);
            List<double> heard = Listen(clock, 4.5f, dt);
            Assert.That(heard.Take(10), Is.EqualTo(new[] { 0d, 1d, 2d, 3d, 3.5d, 4d, 5d, 6d, 7d, 7.5d }).Within(0.0001d));
            Assert.That(heard.Distinct().Count(), Is.EqualTo(heard.Count));
        }

        [Test]
        public void ItDoesNotDrift()
        {
            var clock = new BeatClock();
            clock.Start(Even, 0.8f);
            Listen(clock, 80f, 1f / 60f);
            Assert.That(clock.Beats, Is.EqualTo(100d).Within(0.01d), "After a hundred beats it is still with a player's foot.");
        }

        [Test]
        public void TheMissingBeatIsSilent_AndNotTight()
        {
            var clock = new BeatClock();
            clock.Start(Missing, 0.8f);
            Assert.That(Listen(clock, 3.1f, 1f / 60f), Is.EqualTo(new[] { 0d, 1d, 3d }).Within(0.0001d));
            clock.Start(Missing, 0.8f);
            Listen(clock, 1.6f, 1f / 60f);
            Assert.That(clock.Beats, Is.EqualTo(2d).Within(0.03d));
            Assert.That(clock.IsTight(0.1f), Is.False);
            Assert.That(clock.IsStroke(2d), Is.False);
            Assert.That(clock.IsStroke(3d), Is.True);
        }

        [Test]
        public void ItCountsUpToItsFirstStroke_InSilence()
        {
            var clock = new BeatClock();
            clock.Start(Even, 0.5f, -2d);
            Assert.That(Listen(clock, 0.9f, 1f / 60f), Is.Empty);
            Assert.That(clock.IsTight(0.12f), Is.True, "The first stroke is just about to fall.");
            Assert.That(Listen(clock, 0.2f, 1f / 60f), Is.EqualTo(new[] { 0d }).Within(0.0001d));
        }

        [Test]
        public void ASkinIsTight_JustBeforeAndJustAfterAStroke()
        {
            var clock = new BeatClock();
            clock.Start(Even, 0.8f);
            int tight = 0, frames = 480;
            for (int i = 0; i < frames; i++)
            {
                clock.Tick(1f / 120f);
                tight += clock.IsTight(0.1f) ? 1 : 0;
            }

            Assert.That(tight / (float)frames, Is.EqualTo(0.25f).Within(0.02f), "A tenth of a second to either side of a beat of 0.8.");
        }

        [Test]
        public void Stopped_ItIsSilent()
        {
            var clock = new BeatClock();
            clock.Start(Even, 0.5f);
            Listen(clock, 1.2f, 1f / 60f);
            clock.Stop();
            Assert.That(Listen(clock, 3f, 1f / 60f), Is.Empty);
            Assert.That(clock.IsTight(9f), Is.False);
        }
    }
}
