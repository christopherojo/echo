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
        public void ALayer_IsThereFromTheStart_OrComesInItsPartOfThePanel()
        {
            Assert.That(new StoryPageConfig.Layer().Come(0f), Is.EqualTo(1f), "Without a time of its own.");
            var layer = new StoryPageConfig.Layer { When = new UnityEngine.Vector2(0.2f, 0.6f) };
            Assert.That(layer.Come(0.1f), Is.EqualTo(0f));
            Assert.That(layer.Come(0.4f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(layer.Come(0.6f), Is.EqualTo(1f));
            Assert.That(layer.Come(3f), Is.EqualTo(1f), "It stays.");
            var atOnce = new StoryPageConfig.Layer { When = new UnityEngine.Vector2(0f, 0.1f) };
            Assert.That(atOnce.Come(0f), Is.EqualTo(0f));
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

        [Test]
        public void TheStoryIsLeft_OnlyWhenBothHoldAtTheSameTime()
        {
            var skip = new SkipTogether(2, 0.6f);
            skip.Tick(0, true, true, 0.7f);
            skip.Tick(1, false, false, 0.7f);
            Assert.That(skip.Share(0), Is.EqualTo(1f), "One sees that the other wants to.");
            Assert.That(skip.Agreed(_ => true), Is.False);

            skip.Tick(0, false, false, 0.1f);
            Assert.That(skip.Share(0), Is.LessThan(1f), "Let go, it empties at once.");
            skip.Tick(1, true, true, 0.7f);
            Assert.That(skip.Agreed(_ => true), Is.False, "One after the other isn't together.");
            skip.Tick(0, true, true, 0.7f);
            Assert.That(skip.Agreed(_ => true), Is.True);
        }

        [Test]
        public void TheStory_WaitsForNobodyWhoHasNothingToPress()
        {
            var skip = new SkipTogether(2, 0.6f);
            Assert.That(skip.Agreed(_ => false), Is.False);
            skip.Tick(0, true, true, 0.7f);
            Assert.That(skip.Agreed(seat => seat == 0), Is.True, "The other's pad is gone.");
            var alone = new SkipTogether(1, 0.6f);
            alone.Tick(0, true, true, 0.7f);
            Assert.That(alone.Agreed(_ => true), Is.True);
        }
    }
}
