using System;
using System.Collections;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// What players press on the pages between two stages. On real time: the stage behind stands still. Whole device states,
    /// so a dropped event puts itself right (as <see cref="TestControls"/> does it).
    /// </summary>
    internal static class OnTheWay
    {
        /// <summary>Everybody readies up on the comparison and holds their button through the story and the credits, until <paramref name="there"/>.</summary>
        /// <param name="hands">One device for each player; one that is pulled out presses nothing.</param>
        public static IEnumerator GoOn(Func<bool> there, float maxSeconds, string what, params InputDevice[] hands)
        {
            float end = Time.realtimeSinceStartup + maxSeconds;
            bool down = false;
            while (!there() && Time.realtimeSinceStartup < end)
            {
                down = !down;
                ReadyAll(hands, down);
                yield return null;
            }

            foreach (InputDevice hand in hands)
            {
                Set(hand, false);
            }

            yield return null;
            Assert.That(there(), Is.True, () => $"{what} [{StageTravel.Showing}]");
        }

        static void ReadyAll(InputDevice[] hands, bool down)
        {
            for (int i = 0; i < hands.Length; i++)
            {
                bool asks = StageTravel.Ready != null;
                bool seated = asks && i < StageTravel.Ready.Seats && !StageTravel.Ready.IsReady(i);
                Set(hands[i], asks ? seated && down : StageTravel.Showing == StageTravel.Part.Story || StageTravel.Showing == StageTravel.Part.Credits);
            }
        }

        public static IEnumerator Tap(InputDevice hand)
        {
            for (int i = 0; i < 6; i++)
            {
                Set(hand, i < 3);
                yield return null;
            }
        }

        public static void Set(InputDevice hand, bool down)
        {
            if (hand is Gamepad && hand.added)
            {
                InputSystem.QueueStateEvent(hand, down ? new GamepadState().WithButton(GamepadButton.South) : new GamepadState());
            }
            else if (hand is Keyboard && hand.added)
            {
                InputSystem.QueueStateEvent(hand, down ? new KeyboardState(Key.Space) : new KeyboardState());
            }
        }
    }
}
