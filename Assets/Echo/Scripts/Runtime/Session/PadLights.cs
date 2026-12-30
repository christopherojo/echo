using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace Echo.Session
{
    /// <summary>
    /// The light on every PlayStation pad: the colour of the cloak of whoever plays with it, and a faint blue while nobody does.
    /// A pad takes one order at a time and loses what comes in between, so everything is said a few times. While it shakes
    /// (<see cref="Rumble"/>) nothing is said, and after that once more: with the shaking the light of some goes out as well.
    /// </summary>
    public sealed class PadLights
    {
        public static readonly Color Nobodys = new Color(0f, 0f, 0.25f);

        const int Times = 3;

        /// <summary>From one time to the next, and from the end of a shake to the first (s).</summary>
        const float Between = 0.12f, Settle = 0.03f;

        sealed class Light
        {
            public Color? Colour;
            public bool Shook;
            public int Left;
            public float Wait;
        }

        readonly Dictionary<DualShockGamepad, Light> _lights = new Dictionary<DualShockGamepad, Light>();

        /// <summary>Once a frame, after everything that shakes a pad.</summary>
        /// <param name="seats">The devices of each who plays.</param>
        /// <param name="shakes">Whether the pad of whoever sits there shakes now; null: nobody's does.</param>
        public void Tick(IReadOnlyList<IReadOnlyList<InputDevice>> seats, Func<int, bool> shakes, float deltaTime)
        {
            int here = 0;
            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                if (InputSystem.devices[i] is DualShockGamepad pad)
                {
                    here++;
                    int player = PlaysWith(seats, pad);
                    Show(pad, player < 0 ? Nobodys : OnALamp(CloakColours.For(player)), player >= 0 && shakes != null && shakes(player), deltaTime);
                }
            }

            if (_lights.Count > here)
            {
                // Pulled out: when it comes back its light is as it was made.
                foreach (DualShockGamepad gone in _lights.Keys.Where(pad => !pad.added).ToList())
                {
                    _lights.Remove(gone);
                }
            }
        }

        /// <summary>Who plays with it now, or -1: it may lie on the table while its owner has the keys, or another pad.</summary>
        public static int PlaysWith(IReadOnlyList<IReadOnlyList<InputDevice>> seats, Gamepad pad)
        {
            for (int i = 0; i < seats.Count; i++)
            {
                if ((LastInput.Latest(seats[i]) ?? LastInput.PadOf(seats[i])) == pad)
                {
                    return i;
                }
            }

            return -1;
        }

        void Show(DualShockGamepad pad, Color colour, bool shakes, float deltaTime)
        {
            if (!_lights.TryGetValue(pad, out Light light))
            {
                _lights[pad] = light = new Light();
            }

            bool stopped = light.Shook && !shakes;
            light.Shook = shakes;
            light.Wait -= deltaTime;
            if (stopped || light.Colour != colour)
            {
                light.Colour = colour;
                light.Left = Times;
                light.Wait = stopped ? Settle : 0f;
            }

            if (!shakes && light.Left > 0 && light.Wait <= 0f)
            {
                light.Left--;
                light.Wait = Between;
                Send(pad, colour);
            }
        }

        /// <summary>The game ends: nobody plays with any of them.</summary>
        public void Rest()
        {
            foreach (DualShockGamepad pad in _lights.Keys)
            {
                if (pad.added)
                {
                    Send(pad, Nobodys);
                }
            }

            _lights.Clear();
        }

        /// <summary>With it goes that nothing shakes: should the end of a shake have been lost, this is where it stops.</summary>
        static void Send(DualShockGamepad pad, Color colour)
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (pad is DualShock4GamepadHID four)
            {
                four.SetMotorSpeedsAndLightBarColor(0f, 0f, colour);
                return;
            }
#endif
            // The later ones always send both.
            pad.SetLightBarColor(colour);
        }

        /// <summary>A lamp makes a colour paler than cloth does: most of the white in it is taken out, and it stays as bright.</summary>
        public static Color OnALamp(Color cloth)
        {
            float high = Mathf.Max(cloth.r, cloth.g, cloth.b), white = 0.8f * Mathf.Min(cloth.r, cloth.g, cloth.b);
            float more = high / Mathf.Max(0.01f, high - white);
            return new Color((cloth.r - white) * more, (cloth.g - white) * more, (cloth.b - white) * more);
        }
    }
}
