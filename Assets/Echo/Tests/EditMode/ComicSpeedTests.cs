using Echo.Menus;
using Echo.Story;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>How fast the comic pages go on is for the players to say.</summary>
    public class ComicSpeedTests
    {
        static StoryClock Clock(float speed) => new StoryClock(new[] { new[] { 2f, 3f }, new[] { 2f } }, 1f, 0.5f) { Speed = speed };

        /// <summary>Seconds until the last panel of the last page has come by itself.</summary>
        static float TimeOf(StoryClock clock)
        {
            float time = 0f;
            while (!clock.AtEnd && time < 100f)
            {
                clock.Tick(0.01f);
                time += 0.01f;
            }

            return time;
        }

        [Test]
        public void EverySpeed_ChangesHowLongPanelsStay_ButNotHowLongAPageIsTurned()
        {
            // Two panels and the full page's moment are 6 s, the turn is 0.5 s.
            Assert.That(TimeOf(Clock(1f)), Is.EqualTo(6.5f).Within(0.1f));
            Assert.That(TimeOf(Clock(2f)), Is.EqualTo(3.5f).Within(0.1f));
            Assert.That(TimeOf(Clock(0.5f)), Is.EqualTo(12.5f).Within(0.1f));
        }

        [Test]
        public void ByHand_NothingGoesOn_UntilSomebodyPresses_AndTheButtonSaysSo()
        {
            StoryClock clock = Clock(0f);
            clock.Tick(1f);
            Assert.That(clock.Waits, Is.False, "The panel still plays.");
            clock.Tick(50f);
            Assert.That(clock.Shown, Is.EqualTo(1));
            Assert.That(clock.Waits, Is.True);
            Assert.That(clock.Next(), Is.True);
            Assert.That(clock.Shown, Is.EqualTo(2));
            clock.Tick(50f);
            Assert.That(clock.Page, Is.EqualTo(0), "Nor does the page turn by itself.");
            clock.Next();
            clock.Tick(0.6f);
            Assert.That(clock.Page, Is.EqualTo(1), "Turned, it goes over.");
            clock.Tick(50f);
            Assert.That(clock.AtEnd, Is.True);
            Assert.That(clock.Waits, Is.False, "At the end everybody is asked anyway.");
        }

        [Test]
        public void TheSetting_GoesFromByHandToVeryFast_IsKept_AndIsUsualForWhoeverHasNoneYet()
        {
            var settings = new GameSettings();
            Assert.That(settings.PageSpeed, Is.EqualTo(1f));
            float before = settings.PageSpeed;
            settings.StepPages(1);
            Assert.That(settings.PageSpeed, Is.GreaterThan(before), "Right is faster.");
            Assert.That(GameSettings.FromJson(settings.ToJson()).PageSpeed, Is.EqualTo(settings.PageSpeed));
            Assert.That(GameSettings.FromJson("{\"MasterVolume\":50}").PageSpeed, Is.EqualTo(1f), "Saved before there was such a setting.");
            for (int i = 0; i < 9; i++)
            {
                settings.StepPages(-1);
            }

            Assert.That(settings.PageSpeed, Is.EqualTo(0f));
            Assert.That(settings.PagesLabel, Is.EqualTo("By hand"));
            settings.Pages = 77;
            settings.Sanitize();
            Assert.That(settings.PageSpeed, Is.GreaterThan(1f));
        }
    }
}
