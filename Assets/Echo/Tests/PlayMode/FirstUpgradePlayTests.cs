using System.Collections;
using Echo.Arena;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Tutorial;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>N323 to N325 in the stage itself: from level 0 to the orchard, the quiet light of a choice, and what each of many foes gives.</summary>
    public class FirstUpgradePlayTests : HandsOnTests
    {
        FirstUpgrade _lesson;
        ProgressionHud _hud;
        ProgressionConfig _config;

        public override void TearDown()
        {
            Difficulty.Level = DifficultyLevel.AsMany;
            JourneyProgression.Clear();
            if (_config != null)
            {
                Object.Destroy(_config);
            }

            base.TearDown();
        }

        /// <param name="glowAfter">How long the first choice may wait before it glows.</param>
        IEnumerator Begin(float glowAfter = 30f)
        {
            _config = Object.Instantiate(ProgressionLink.Load());
            _config.GlowAfter = glowAfter;
            JourneyProgression.Reset(_config);
            yield return Load(SceneNames.Awakening);
            yield return Join();
            _lesson = Object.FindAnyObjectByType<FirstUpgrade>();
            _hud = Object.FindAnyObjectByType<ProgressionHud>();
            Assert.That(_lesson, Is.Not.Null, "Built into the scene.");
        }

        Vector3 Before(float side) => _lesson.Gate.transform.position + new Vector3(side, -1.4f, -3f);

        [UnityTest, Timeout(120000)]
        public IEnumerator TheWayIntoTheOrchard_WaitsUntilBothHaveChosen()
        {
            yield return Begin();
            SharedProgression progress = JourneyProgression.Current;
            Assert.That(progress.Level, Is.Zero, "The journey begins at 0.");
            Assert.That(_lesson.Gate.activeSelf, Is.True);

            Put(One, Before(-1f));
            Put(Two, Before(1f));
            yield return Until(() => progress.Level == 1, 6f, "The gate gives what is missing");
            yield return For(0.5f);
            Assert.That(progress.Memory, Is.Zero, "And no more than that.");
            for (int i = 0; i < 2; i++)
            {
                Assert.That(_hud.IsShowingOfferFor(i), Is.True, $"Player {i + 1}");
                Assert.That(_lesson.SignOf(i).Shown, Is.EqualTo(SignAct.Upgrade), $"Player {i + 1}");
                Assert.That(_hud.GlowOf(i).IsOn, Is.True, $"Player {i + 1}");
                Assert.That(_hud.GlowOf(i).IsStrong, Is.False, "Quiet at first.");
            }

            Keys.Stick = Vector2.up;
            yield return For(1.5f);
            Keys.Stick = Vector2.zero;
            Assert.That(One.transform.position.z, Is.LessThan(_lesson.Gate.transform.position.z), "Nobody gets by.");

            _hud.SetDrawerOpen(0, true);
            yield return Frame();
            yield return Frame();
            Assert.That(_lesson.SignOf(0).Shown, Is.Null, "They have found the button.");
            Assert.That(_hud.PickForPlayer(0, 0), Is.True);
            yield return For(0.5f);
            Assert.That(_lesson.Gate.activeSelf, Is.True, "Their partner still has to.");
            Assert.That(_hud.GlowOf(0).IsOn, Is.False);
            Assert.That(_lesson.SignOf(1).Shown, Is.EqualTo(SignAct.Upgrade));

            Assert.That(_hud.PickForPlayer(1, 2), Is.True);
            yield return For(0.2f);
            Assert.That(_lesson.Gate.activeSelf, Is.False);
            Assert.That(_lesson.State.IsOpen, Is.True);
            yield return WalkTo(Keys, One, _lesson.Gate.transform.position + new Vector3(-1f, -1.4f, 0.6f));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhoeverLetsItWait_SeesItGlow_AndALaterChoiceStaysQuiet()
        {
            yield return Begin(glowAfter: 1f);
            LessonsInTheWay.Clear();
            SharedProgression progress = JourneyProgression.Current;
            progress.AddMemory(progress.MemoryForNextLevel - progress.Memory);
            yield return For(0.5f);
            Assert.That(_hud.IsGlowing(0), Is.False);
            yield return Until(() => _hud.IsGlowing(0) && _hud.GlowOf(0).IsStrong, 2f, "It glows");
            _hud.PickForPlayer(0, 0);
            progress.AddMemory(progress.MemoryForNextLevel);
            yield return For(2f);
            Assert.That(_hud.IsShowingOfferFor(0), Is.True);
            Assert.That(_hud.GlowOf(0).IsOn, Is.True);
            Assert.That(_hud.GlowOf(0).IsStrong, Is.False, "They know how.");
            Assert.That(_hud.GlowOf(1).IsStrong, Is.True, "The other one still hasn't.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator WhereTwiceAsManyCome_EachGivesHalf()
        {
            Difficulty.Level = DifficultyLevel.Impossible;
            yield return Load(SceneNames.Arena);
            Difficulty.Level = DifficultyLevel.Impossible;
            var arena = Object.FindAnyObjectByType<WaveArena>();
            arena.Begin();
            yield return Until(() => arena.Alive.Count > 0, 10f, "They come");
            Wave wave = arena.Config.Waves[0];
            int forTwo = wave.Lungers + wave.Spitters;
            float share = Difficulty.ShareOf(forTwo, forTwo + Difficulty.More(forTwo, 1));
            Assert.That(share, Is.EqualTo(0.5f).Within(0.01f));
            foreach (Enemy foe in arena.Alive)
            {
                Assert.That(foe.MemoryShare, Is.EqualTo(share).Within(0.001f));
            }
        }
    }
}
