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
        public IEnumerator TheNumbers_DontComeInABossFight_NorWithAStickPressedIn()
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

            // Whoever runs hard presses the stick in, for as long as they run (N336).
            var pad = InputSystem.GetDevice<Gamepad>();
            for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.up }.WithButton(GamepadButton.LeftStick));
                yield return null;
                Assert.That(pause.IsStatsOverlayOpen, Is.False, "Pressed in while running.");
            }

            Assert.That(pad.leftStickButton.isPressed, Is.True, "The pad really had it pressed.");
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
            Assert.That(pause.IsStatsOverlayOpen, Is.False, "And let go.");

            // Clicked for itself it brings them, and any click takes them away, running or not.
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.LeftStick));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
            Assert.That(pause.IsStatsOverlayOpen, Is.True, "A click of its own.");
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.up }.WithButton(GamepadButton.LeftStick));
            yield return null;
            yield return null;
            Assert.That(pause.IsStatsOverlayOpen, Is.False, "Away at once.");
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
            Assert.That(pause.IsStatsOverlayOpen, Is.False);
        }

        /// <summary>N337: on a button of their own it comes at once, and the old one does nothing any more.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator TheNumbers_ComeWithTheButtonThatWasChosen()
        {
            yield return Load(SceneNames.Training);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            var pad = InputSystem.GetDevice<Gamepad>();
            SettingsService.Change(settings =>
            {
                ButtonPlan plan = settings.Buttons;
                plan.Set(ButtonPlan.Pad, GameButton.Stats, "<Gamepad>/rightStickPress");
                settings.Buttons = plan;
            });
            try
            {
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.LeftStick));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
                yield return null;
                Assert.That(pause.IsStatsOverlayOpen, Is.False, "The left stick is nobody's now.");
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.up }.WithButton(GamepadButton.RightStick));
                yield return null;
                yield return null;
                Assert.That(pause.IsStatsOverlayOpen, Is.True, "Also while running.");
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
            }
            finally
            {
                SettingsService.Set(new GameSettings());
            }
        }

        /// <summary>N338: the cross chooses upgrades and moves nobody.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator TheCross_MovesNobody()
        {
            yield return Load(SceneNames.Training);
            var pad = InputSystem.GetDevice<Gamepad>();
            foreach (GamepadButton way in new[] { GamepadButton.DpadUp, GamepadButton.DpadRight, GamepadButton.DpadDown, GamepadButton.DpadLeft })
            {
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(way));
                yield return null;
                yield return null;
                Assert.That(One.InputSource.Move, Is.EqualTo(Vector2.zero), way.ToString());
            }

            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.up });
            yield return null;
            yield return null;
            Assert.That(One.InputSource.Move.y, Is.GreaterThan(0.9f), "The stick does.");
            InputSystem.QueueStateEvent(pad, new GamepadState());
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
