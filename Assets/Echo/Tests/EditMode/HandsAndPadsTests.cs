using Echo.Session;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Echo.Tests.EditMode
{
    /// <summary>Which buttons are drawn for whom, and what is felt in a pad.</summary>
    public class HandsAndPadsTests : InputTestFixture
    {
        [Test]
        public void TheButtons_FollowWhatWasUsedLast()
        {
            var keys = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            var other = InputSystem.AddDevice<Gamepad>();
            Assert.That(LastInput.OnPad(new InputDevice[] { keys, pad }), Is.False, "Nothing used yet: the keys, if there are any.");
            Assert.That(LastInput.OnPad(new InputDevice[] { pad }), Is.True);
            Assert.That(LastInput.OnPad(null), Is.False);

            LastInput.Note(pad, 5d);
            Assert.That(LastInput.OnPad(new InputDevice[] { keys, pad }), Is.True, "Alone, on the pad, with a keyboard on the table.");
            LastInput.Note(keys, 6d);
            Assert.That(LastInput.OnPad(new InputDevice[] { keys, pad }), Is.False);
            LastInput.Note(other, 7d);
            Assert.That(LastInput.OnPad(new InputDevice[] { keys, pad }), Is.False, "Somebody else's pad.");
            Assert.That(LastInput.Latest(new InputDevice[] { keys, pad, other }), Is.SameAs(other));
        }

        /// <summary>N339.</summary>
        [Test]
        public void WhoeverHasBoth_CanChooseWhichButtonsAreDrawn_AndNobodyElseIsTouchedByIt()
        {
            var keys = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            var other = InputSystem.AddDevice<Gamepad>();
            var both = new InputDevice[] { keys, pad };
            try
            {
                LastInput.Note(keys, 5d);
                LastInput.Hints = ButtonHints.Controller;
                Assert.That(LastInput.OnPad(both), Is.True, "Although a key was the last.");
                Assert.That(LastInput.UsedPad(both), Is.False, "What was really used is still known.");
                Assert.That(LastInput.OnPad(new InputDevice[] { keys }), Is.False, "They have no pad.");

                LastInput.Note(pad, 6d);
                LastInput.Hints = ButtonHints.Keyboard;
                Assert.That(LastInput.OnPad(both), Is.False);
                Assert.That(LastInput.OnPad(new InputDevice[] { other }), Is.True, "The second player has only a pad.");

                LastInput.Hints = ButtonHints.AsUsed;
                Assert.That(LastInput.OnPad(both), Is.True);
            }
            finally
            {
                LastInput.Hints = ButtonHints.AsUsed;
            }
        }

        [Test]
        public void APulse_DiesAway_AndAWeakerOneDoesNotCutItShort()
        {
            var pulse = new RumblePulse();
            Assert.That(pulse.Low, Is.Zero);
            pulse.Play(0.8f, 0.4f, 0.3f);
            Assert.That(pulse.Low, Is.EqualTo(0.8f).Within(0.001f));
            pulse.Play(0.2f, 0.1f, 1f);
            Assert.That(pulse.Low, Is.EqualTo(0.8f).Within(0.001f));
            pulse.Tick(0.2f);
            Assert.That(pulse.Low, Is.GreaterThan(0f).And.LessThan(0.8f));
            pulse.Tick(0.2f);
            Assert.That(pulse.Low + pulse.High, Is.Zero);
            pulse.Play(0.8f, 0.4f, 0.3f);
            pulse.Stop();
            Assert.That(pulse.Low, Is.Zero, "At once, when the game is paused.");
        }
    }
}
