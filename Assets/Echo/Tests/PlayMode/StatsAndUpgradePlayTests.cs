using System.Collections;
using Echo.Bosses;
using Echo.Combat;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Echo.Tests.PlayMode
{
    /// <summary>The numbers of a stage while it is played, and the page on which both look at their upgrades.</summary>
    public class StatsAndUpgradePlayTests : HandsOnTests
    {
        public override void TearDown()
        {
            BossGround.NotifyFightEnded();
            GamePause.Resume();
            base.TearDown();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator OnlyABlowThatIsTurnedAside_CountsAsAParry()
        {
            yield return Load(SceneNames.Training);
            var blow = new IncomingHit(5f, -One.transform.forward, 0f, parryable: true);
            One.ReceiveHit(blow);
            Assert.That(Party.Stats.For(0).Parries, Is.Zero, "It hit.");
            yield return For(1.5f);
            Assert.That(One.Parry.TryStart(), Is.True);
            One.ReceiveHit(new IncomingHit(5f, -One.transform.forward, 0f, parryable: true));
            Assert.That(Party.Stats.For(0).Parries, Is.EqualTo(1));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheNumbers_DontComeInABossFight_NorWithAShortClickOfTheStick()
        {
            yield return Load(SceneNames.Training);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            BossGround.NotifyFightStarted();
            pause.ToggleStatsOverlay();
            Assert.That(pause.IsStatsOverlayOpen, Is.False, "In a boss fight.");
            BossGround.NotifyFightEnded();
            pause.ToggleStatsOverlay();
            Assert.That(pause.IsStatsOverlayOpen, Is.True);
            BossGround.NotifyFightStarted();
            yield return null;
            yield return null;
            Assert.That(pause.IsStatsOverlayOpen, Is.False, "The fight takes them away.");
            BossGround.NotifyFightEnded();

            yield return Stick(0.1f);
            Assert.That(pause.IsStatsOverlayOpen, Is.False, "Only a click.");
            yield return Stick(0.8f);
            Assert.That(pause.IsStatsOverlayOpen, Is.True, "Held.");
        }

        static IEnumerator Stick(float seconds)
        {
            var pad = InputSystem.GetDevice<Gamepad>();
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.LeftStick));
                yield return null;
            }

            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator BothLookAtTheirUpgrades_EachWithTheirOwnHands()
        {
            Echo.Progression.JourneyProgression.Reset(); // With a choice due, the ring would begin on the first of the three.
            yield return Load(SceneNames.Training);
            yield return Join();
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            ((Button)pause.Stack.Current.Find(UpgradesPanel.Name)).onClick.Invoke();
            yield return Frame();
            var page = pause.Stack.Current.Root.GetComponent<UpgradesPanel>();
            Assert.That(page.Highlighted(0), Is.EqualTo(UpgradeKind.SwordDamage));

            Keys.Stick = Vector2.right;
            yield return Frame();
            yield return Frame();
            Assert.That(page.Highlighted(0), Is.EqualTo(UpgradeKind.MaxHealth));
            Assert.That(page.Highlighted(1), Is.EqualTo(UpgradeKind.SwordDamage), "Not the other's.");
            Pad.Stick = Vector2.down;
            yield return Frame();
            yield return Frame();
            Assert.That(page.Highlighted(1), Is.EqualTo(UpgradeKind.EchoLength), "The row below.");
            Assert.That(page.Highlighted(0), Is.EqualTo(UpgradeKind.MaxHealth));
            Assert.That(pause.Stack.Current.Name, Is.EqualTo(UpgradesPanel.Name), "The menu stays where it is.");

            // The page is still there while the next scene loads, and reads the sticks until then.
            Keys.Stick = Pad.Stick = Vector2.zero;
            yield return Frame();
            yield return Frame();
        }
    }
}
