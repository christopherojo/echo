using System.Collections;
using Echo.Menus;
using Echo.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Story pages in the middle of a stage: it stands still behind them, both have to be ready, and it goes on after them.</summary>
    public class StoryInterludeTests : HandsOnTests
    {
        const string Page = "LastWatch";

        public override void TearDown()
        {
            StoryInterlude.Abandon();
            base.TearDown();
        }

        static IEnumerator UntilReal(System.Func<bool> done, float maxSeconds, string what)
        {
            for (float end = Time.realtimeSinceStartup + maxSeconds; !done() && Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }

            Assert.That(done(), Is.True, what);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheStageWaits_UntilBothAreReady()
        {
            yield return Load(SceneNames.Arena);
            yield return Join();
            var hands = new InputDevice[] { Keyboard.current, Gamepad.current };
            int done = 0;
            StoryInterlude.Tell(Party, Page, () => done++);
            yield return UntilReal(() => Object.FindAnyObjectByType<StoryPagePlayer>() != null, 5f, "The page");
            StoryPagePlayer story = Object.FindAnyObjectByType<StoryPagePlayer>();
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            for (int i = 0; i < 20 && !story.Clock.AtEnd; i++)
            {
                yield return OnTheWay.Tap(hands[i % 2]);
                yield return new WaitForSecondsRealtime(0.1f); // the page comes in first, and is turned in between
            }

            Assert.That(story.Clock.AtEnd, Is.True, "Each press brings the next panel.");
            yield return UntilReal(() => StoryInterlude.Ready != null, 5f, "It asks");
            yield return OnTheWay.Tap(hands[0]);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(done, Is.EqualTo(0), "One is not enough.");
            yield return OnTheWay.Tap(hands[1]);
            yield return UntilReal(() => !StoryInterlude.IsShown, 5f, "It goes");
            Assert.That(done, Is.EqualTo(1));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(One.InputSource.Scripted, Is.Null, "They have their hands back.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WithoutAPage_ItGoesOnAtOnce()
        {
            yield return Load(SceneNames.Arena);
            int done = 0;
            StoryInterlude.Tell(Party, "NoSuchPage", () => done++);
            yield return UntilReal(() => done == 1, 5f, "On");
            yield return null;
            Assert.That(StoryInterlude.IsShown, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }
    }
}
