using System.Collections;
using System.Collections.Generic;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Echo.Tests.PlayMode
{
    /// <summary>Up to four players in a scene, through their devices: player 1 at the keyboard, each of the others with a pad of their own.</summary>
    public abstract class PartyHands : HandsOnTests
    {
        internal readonly List<TestControls> Hands = new List<TestControls>();
        protected readonly List<InputDevice> Devices = new List<InputDevice>();

        protected PlayerController Player(int who) => Party.Players[who];

        /// <summary>Loads a scene, and so many play in it.</summary>
        protected IEnumerator LoadFor(string scene, int players)
        {
            yield return Load(scene);
            Hands.Clear();
            Devices.Clear();
            Hands.Add(Keys);
            Devices.Add(InputSystem.GetDevice<Keyboard>());
            for (int i = 1; i < players; i++)
            {
                yield return OneMore();
            }

            Assert.That(Party.Players.Count, Is.EqualTo(players));
        }

        /// <summary>One more joins, on a pad that nobody plays with.</summary>
        protected IEnumerator OneMore()
        {
            int before = Party.Players.Count;
            var pad = before == 1 ? InputSystem.GetDevice<Gamepad>() : InputSystem.AddDevice<Gamepad>();
            Devices.Add(pad);
            Hands.Add(before == 1 ? Pad : new TestControls(pad));
            yield return Hold(pad, GamepadButton.Start, () => Party.Players.Count > before);
            Assert.That(Party.Players.Count, Is.EqualTo(before + 1), $"Player {before + 1} joins");
        }

        /// <summary>Joining and leaving are held buttons, held by the real clock, which doesn't follow a fixed frame rate.</summary>
        protected static IEnumerator Hold(Gamepad pad, GamepadButton button, System.Func<bool> done, float most = 10f)
        {
            for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup < from + most && !done();)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
                yield return null;
            }

            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
        }

        /// <summary>All of them for a frame.</summary>
        protected IEnumerator AllFrame()
        {
            foreach (TestControls hands in Hands)
            {
                hands.Send();
            }

            yield return null;
        }

        protected IEnumerator AllUntil(System.Func<bool> done, float maxSeconds, string what)
        {
            bool isDone = done();
            for (float t = 0f; t < maxSeconds && !isDone; t += Time.deltaTime)
            {
                yield return AllFrame();
                isDone = done();
            }

            Assert.That(isDone, Is.True, what);
        }

        protected IEnumerator AllFor(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return AllFrame();
            }
        }
    }
}
