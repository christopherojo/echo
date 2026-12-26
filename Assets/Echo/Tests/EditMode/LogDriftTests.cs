using System;
using Echo.Greenwood;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class LogDriftTests
    {
        const float Dt = 1f / 60f, Gap = 9f;

        static LogDrift Pond() => new LogDrift(4, Gap, 2.6f);

        static void Run(LogDrift drift, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                drift.Tick(Dt);
            }
        }

        static float Depth(float depth, int riders, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                depth = LogDrift.Depth(depth, riders, 0.1f, 1.3f, 2f, 0.6f, Dt);
            }

            return depth;
        }

        [Test]
        public void EveryRaftDrifts_AndComesRoundAgain()
        {
            LogDrift drift = Pond();
            float from = drift.Along(0, 1);
            Run(drift, 2f);
            Assert.That(drift.Along(0, 1), Is.EqualTo(from + 5.2f).Within(0.1f));
            Run(drift, 4f * Gap / 2.6f - 2f);
            Assert.That(drift.Along(0, 1), Is.EqualTo(from).Within(0.15f));
        }

        [Test]
        public void EveryOtherLane_IsHalfAGapBehind()
        {
            LogDrift drift = Pond();
            Run(drift, 1.3f);
            float between = Math.Abs(drift.Along(1, 0) - drift.Along(0, 0)) % Gap;
            Assert.That(between, Is.EqualTo(Gap / 2f).Within(1e-3f));
        }

        [Test]
        public void ARaft_CarriesOne_AndGoesDownUnderTwo()
        {
            Assert.That(Depth(0f, 1, 5f), Is.EqualTo(0.1f).Within(1e-4f));
            Assert.That(Depth(0f, 2, 1f), Is.EqualTo(0.65f).Within(0.03f));
            Assert.That(Depth(0f, 2, 2.1f), Is.EqualTo(1.3f).Within(1e-4f));
        }

        [Test]
        public void ARaft_ComesUpAgain_OnceOneOfThemIsOff()
        {
            float deep = Depth(0f, 2, 1f);
            Assert.That(Depth(deep, 1, 1.5f), Is.EqualTo(0.1f).Within(1e-4f));
            Assert.That(Depth(deep, 0, 1.5f), Is.Zero);
        }
    }
}
