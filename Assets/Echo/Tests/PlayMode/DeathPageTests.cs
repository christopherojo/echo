using System.Collections;
using Echo.Combat;
using Echo.Level;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The page when everyone is down, and what "Try again" goes back to.</summary>
    public class DeathPageTests : HandsOnTests
    {
        DeathPage _page;

        public override void TearDown()
        {
            DeathPage.Enabled = false;
            GamePause.Resume();
            JourneyProgression.Clear();
            base.TearDown();
        }

        IEnumerator Begin()
        {
            JourneyProgression.Reset();
            yield return Load("Arena");
            DeathPage.Enabled = true;
            _page = Party.GetComponent<DeathPage>();
            Assert.That(_page, Is.Not.Null);
        }

        static void Down(PlayerController player)
        {
            player.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            Assert.That(player.IsDead, Is.True);
        }

        /// <summary>By the real clock: the game's own stands still behind the page.</summary>
        IEnumerator Really(System.Func<bool> done, float maxSeconds, string what)
        {
            for (float t = 0f; t < maxSeconds && !done(); t += Time.unscaledDeltaTime)
            {
                yield return Frame();
            }

            Assert.That(done(), Is.True, what);
        }

        IEnumerator Press(TestControls hands, Act act)
        {
            hands.Held = act;
            yield return Frame();
            yield return Frame();
            hands.Held = Act.None;
            yield return Frame();
            yield return Frame();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EveryoneDown_ThePageWaits_AndTryAgainTakesNoLevelAndNoUpgradeBack()
        {
            yield return Begin();
            yield return Join();
            SharedProgression progress = JourneyProgression.Current;
            progress.AddMemory(progress.MemoryForNextLevel);
            progress.TryPick(0, 0, out UpgradeKind _);
            PartyReturn.Here.Save();
            progress.AddMemory(progress.MemoryForNextLevel + 5);
            progress.TryPick(0, 0, out UpgradeKind later);
            int level = progress.Level, memory = progress.Memory;

            Down(One);
            yield return For(0.3f);
            Assert.That(_page.IsOpen, Is.False, "One of them still stands.");
            Down(Two);
            yield return Really(() => _page.IsOpen, 4f, "The page comes");
            Assert.That(GamePause.IsPaused, Is.True);
            float end = Time.realtimeSinceStartup + 5f;
            yield return Really(() => Time.realtimeSinceStartup > end, 8f, "Longer than anybody ever took to return");
            Assert.That(One.IsDead && Two.IsDead, Is.True, "Nobody comes back by themselves.");

            yield return Press(Pad, Act.Jump);
            Assert.That(_page.IsOpen, Is.False, "Player 2's pad chose the first: try again.");
            yield return Until(() => !One.IsDead && !Two.IsDead, 1f, "Both are back");
            Assert.That(One.Life.Health.Fraction, Is.EqualTo(1f).Within(0.01f), "What they had when it was saved (N219).");
            Assert.That(progress.Level, Is.EqualTo(level).And.GreaterThan(2), "Levels stay (N239).");
            Assert.That(progress.Memory, Is.GreaterThanOrEqualTo(memory));
            Assert.That(progress.UpgradesFor(0).TotalPicked, Is.EqualTo(2));
            Assert.That(progress.UpgradesFor(0).CountOf(later), Is.GreaterThanOrEqualTo(1), "Chosen after the save, and still theirs.");
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ThePage_OpensTheUpgrades_AndComesBack_ByKeyboard()
        {
            yield return Begin();
            Down(One);
            yield return Really(() => _page.IsOpen, 4f, "The page comes");
            yield return Press(Keys, Act.Light);
            Assert.That(_page.IsOpen && _page.Stack.Depth == 1 && One.IsDead, Is.True, "Whoever still strikes at the foe presses nothing here.");
            float listens = Time.realtimeSinceStartup + DeathPage.Deaf + 0.2f;
            yield return Really(() => Time.realtimeSinceStartup > listens, 4f, "It listens");
            Keys.Stick = Vector2.down;
            yield return Frame();
            yield return Frame();
            Keys.Stick = Vector2.zero;
            yield return Frame();
            yield return Press(Keys, Act.Light);
            Assert.That(_page.Stack.Current.Name, Is.EqualTo(UpgradesPanel.Name));
            Assert.That(_page.Stack.Current.Root.transform.Find("Player 1"), Is.Not.Null);
            yield return Press(Keys, Act.Light);
            Assert.That(_page.Stack.Depth, Is.EqualTo(1), "Back on the page.");
            Assert.That(_page.IsOpen, Is.True);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator WhatTheyDidInThisTry_StartsAnewWithEverySave()
        {
            yield return Begin();
            Party.Stats.RecordDamageDone(0, 40f, defeated: true);
            PartyReturn.Here.Save();
            Party.Stats.RecordDamageDone(0, 25f, defeated: false);
            TryTally tally = PartyReturn.Here.ThisTry(0);
            Assert.That(tally.Dealt, Is.EqualTo(25));
            Assert.That(tally.Beaten, Is.EqualTo(0));
        }
    }
}
