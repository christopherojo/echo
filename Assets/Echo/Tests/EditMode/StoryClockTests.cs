using Echo.Story;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>When the panels of a story come, and how it is left.</summary>
    public class StoryClockTests
    {
        static StoryClock Clock() => new StoryClock(new[] { new[] { 2f, 3f }, new[] { 2f } }, 1f, 0.5f);

        static void TickFor(StoryClock clock, float seconds)
        {
            for (float t = 0f; t < seconds - 0.05f; t += 0.1f)
            {
                clock.Tick(0.1f);
            }
        }

        [Test]
        public void OnItsOwn_OnePanelAfterTheOther_ThenThePageTurns_AndTheLastStays()
        {
            StoryClock clock = Clock();
            Assert.That(clock.Shown, Is.EqualTo(1));
            TickFor(clock, 1.8f);
            Assert.That(clock.Shown, Is.EqualTo(1), "Still playing.");
            TickFor(clock, 0.4f);
            Assert.That(clock.Shown, Is.EqualTo(2));
            TickFor(clock, 3.7f);
            Assert.That(clock.Turn, Is.EqualTo(0f), "The full page stands a moment.");
            TickFor(clock, 1f);
            Assert.That(clock.Page, Is.EqualTo(1));
            Assert.That(clock.Shown, Is.EqualTo(1));
            Assert.That(clock.AtEnd, Is.True);
            TickFor(clock, 100f);
            Assert.That(clock.AtEnd, Is.True);
            Assert.That(clock.SinceLast, Is.GreaterThan(90f));
        }

        [Test]
        public void APress_BringsTheNextPanel_AndTheNextPage_ButNothingAfterTheEnd()
        {
            StoryClock clock = Clock();
            Assert.That(clock.Next(), Is.True);
            Assert.That(clock.Shown, Is.EqualTo(2));
            Assert.That(clock.Since(1), Is.EqualTo(0f));
            Assert.That(clock.Next(), Is.True);
            Assert.That(clock.Next(), Is.False, "While it turns.");
            TickFor(clock, 0.7f);
            Assert.That(clock.Page, Is.EqualTo(1));
            Assert.That(clock.Next(), Is.False);
        }

        [Test]
        public void Holding_FillsTheRing_LettingGoEmptiesIt_AndAnOldPressDoesNotCount()
        {
            var hold = new HoldToSkip(0.6f);
            for (int i = 0; i < 20; i++)
            {
                Assert.That(hold.Tick(false, true, 0.1f), Is.False, "Held since before.");
            }

            hold.Tick(false, false, 0.1f);
            hold.Tick(true, true, 0.1f);
            hold.Tick(false, true, 0.3f);
            Assert.That(hold.Share, Is.EqualTo(0.4f / 0.6f).Within(0.01f));
            hold.Tick(false, false, 0.1f);
            Assert.That(hold.Share, Is.LessThan(0.4f));
            hold.Tick(true, true, 0.3f);
            Assert.That(hold.Tick(false, true, 0.4f), Is.True);
        }
    }
}
