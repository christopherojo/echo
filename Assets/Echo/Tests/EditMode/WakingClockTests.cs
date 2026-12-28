using Echo.Awakening;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class WakingClockTests
    {
        [TestCase(null, false, 0, 0, true, TestName = "Play pressed in the Awakening")]
        [TestCase("MainMenu", true, 0, 0, true, TestName = "A new journey")]
        [TestCase("Awakening", false, 0, 0, false, TestName = "A restart")]
        [TestCase("Saltcoast", false, 0, 0, false, TestName = "Back from another stage")]
        [TestCase("MainMenu", true, 1, 0, false, TestName = "A journey that has learned something")]
        [TestCase("MainMenu", true, 3, 20, false, TestName = "A journey that goes on")]
        public void OnlyAFreshJourneyBeginsWithIt(string before, bool fromTitle, int level, int memory, bool due)
        {
            Assert.That(Waking.IsDue(before, fromTitle, level, memory), Is.EqualTo(due));
        }

        static WakingClock Clock() => new WakingClock(gather: 4.2f, rise: 1.4f, clear: 5f, hurry: 1f);

        static void Run(WakingClock clock, float seconds)
        {
            for (float t = 0f; t < seconds - 0.001f; t += 0.02f)
            {
                clock.Tick(0.02f);
            }
        }

        [Test]
        public void TheFigureGathers_StandsUp_AndOnlyThenTheFogDrawsBack()
        {
            WakingClock clock = Clock();
            Assert.That(clock.Gathered, Is.Zero, "At first there is only fog.");
            Run(clock, 2.1f);
            Assert.That(clock.Gathered, Is.EqualTo(0.5f).Within(0.02f));
            Assert.That(clock.Rising, Is.False);
            Assert.That(clock.Fog, Is.EqualTo(1f));

            Run(clock, 2.2f);
            Assert.That(clock.Gathered, Is.EqualTo(1f), "Whole after 4.2 s, when the sound has gathered too.");
            Assert.That(clock.Rising, Is.True);
            Assert.That(clock.Holding, Is.True, "Nobody walks before they stand.");

            Run(clock, 1.4f);
            Assert.That(clock.Holding, Is.False);
            Assert.That(clock.Risen, Is.EqualTo(1f));
            Assert.That(clock.Fog, Is.GreaterThan(0.8f), "The fog still lies there as they take their first steps.");
            Run(clock, 2.5f);
            Assert.That(clock.Fog, Is.InRange(0.05f, 0.5f));
            Run(clock, 3f);
            Assert.That(clock.Over, Is.True);
        }

        [Test]
        public void Standing_IsToldOnce()
        {
            WakingClock clock = Clock();
            int stood = 0;
            for (int i = 0; i < 700; i++)
            {
                clock.Tick(0.02f);
                stood += clock.StoodThisTick ? 1 : 0;
            }

            Assert.That(stood, Is.EqualTo(1));
        }

        [Test]
        public void AButton_LetsThemStandAtOnce_AndTheFogHurries()
        {
            WakingClock clock = Clock();
            Run(clock, 1f);
            clock.Skip();
            Assert.That(clock.StoodThisTick, Is.True);
            Assert.That(clock.Holding, Is.False);
            Assert.That(clock.Gathered, Is.EqualTo(1f), "Nobody walks about half made.");
            Run(clock, 1.1f);
            Assert.That(clock.Over, Is.True);

            clock.Skip();
            Assert.That(clock.Over, Is.True, "Another press later changes nothing.");
        }

        [Test]
        public void AFrameAsLongAsAllOfIt_StillEndsStanding()
        {
            WakingClock clock = Clock();
            clock.Tick(60f);
            Assert.That(clock.StoodThisTick, Is.True);
            Assert.That(clock.Holding, Is.False);
            Assert.That(clock.Fog, Is.EqualTo(1f), "The fog draws back from then on, not in the same frame.");
        }
    }
}
