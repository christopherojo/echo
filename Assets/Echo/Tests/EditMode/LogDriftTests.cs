using System;
using Echo.Greenwood;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class LogDriftTests
    {
        const float Dt = 1f / 60f, Gap = 9f, Rest = 3f;

        static LogDrift Pond() => new LogDrift(4, Gap, Rest, 2.6f, 2.4f);

        static void Run(LogDrift drift, float seconds, bool held)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                drift.Tick(Dt, held, 1f);
            }
        }

        [Test]
        public void Free_EveryRaftDrifts_AndComesRoundAgain()
        {
            LogDrift drift = Pond();
            float from = drift.Along(0, 1);
            Run(drift, 4f * Gap / 2.6f, held: false);
            Assert.That(drift.IsStill, Is.False);
            Assert.That(drift.Speed, Is.EqualTo(2.6f).Within(1e-3f));
            Assert.That(drift.Along(0, 1), Is.EqualTo(from).Within(0.1f));
        }

        [Test]
        public void EveryOtherLane_IsHalfAGapBehind()
        {
            LogDrift drift = Pond();
            Run(drift, 1.3f, held: false);
            float between = Math.Abs(drift.Along(1, 0) - drift.Along(0, 0)) % Gap;
            Assert.That(between, Is.EqualTo(Gap / 2f).Within(1e-3f));
        }

        [Test]
        public void Held_ItAlwaysComesToLieAtARestingPlace()
        {
            for (float before = 0.1f; before < 7f; before += 0.37f)
            {
                LogDrift drift = Pond();
                Run(drift, before, held: false);
                float travel = drift.Travel;
                Run(drift, 4f, held: true);
                Assert.That(drift.IsStill, Is.True, $"after {before} s");
                Assert.That(drift.Travel, Is.GreaterThanOrEqualTo(travel));
                float past = (drift.Travel - Rest) % (Gap / 2f);
                Assert.That(Math.Min(Math.Abs(past), Gap / 2f - Math.Abs(past)), Is.LessThan(2e-3f));
                float lies = drift.Travel;
                Run(drift, 1f, held: true);
                Assert.That(drift.Travel, Is.EqualTo(lies));
            }
        }

        [Test]
        public void LetGo_ItHoldsALittleLonger_ThenGathersWay()
        {
            LogDrift drift = Pond();
            Run(drift, 4f, held: true);
            Run(drift, 0.9f, held: false);
            Assert.That(drift.IsHeld && drift.IsStill, Is.True);
            Run(drift, 0.3f, held: false);
            Assert.That(drift.IsHeld || drift.IsStill, Is.False);
            Assert.That(drift.Speed, Is.GreaterThan(0f).And.LessThan(1f));
            Run(drift, 2f, held: false);
            Assert.That(drift.Speed, Is.EqualTo(2.6f).Within(1e-3f));
        }
    }
}
