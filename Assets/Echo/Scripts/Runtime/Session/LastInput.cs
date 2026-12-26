using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Echo.Session
{
    /// <summary>
    /// When each device was last really used: a key, a button, a stick pushed far. Not when it last reported, for some pads
    /// report all the time without being touched. Fed by <see cref="LastInputWatch"/>.
    /// </summary>
    public static class LastInput
    {
        static readonly Dictionary<InputDevice, double> When = new Dictionary<InputDevice, double>();

        public static void Note(InputDevice device, double time) => When[device] = time;

        /// <summary>Which of these was used last; null if none has been yet.</summary>
        public static InputDevice Latest(IReadOnlyList<InputDevice> devices)
        {
            InputDevice latest = null;
            double at = 0d;
            for (int i = 0; devices != null && i < devices.Count; i++)
            {
                if (When.TryGetValue(devices[i], out double time) && (latest == null || time > at))
                {
                    latest = devices[i];
                    at = time;
                }
            }

            return latest;
        }

        /// <summary>
        /// Whether to draw a pad's buttons for whoever has these: what they used last. Before anything was used it is the keys
        /// if they have any.
        /// </summary>
        public static bool OnPad(IReadOnlyList<InputDevice> devices)
        {
            InputDevice latest = Latest(devices);
            if (latest != null)
            {
                return latest is Gamepad;
            }

            bool pad = false;
            for (int i = 0; devices != null && i < devices.Count; i++)
            {
                if (devices[i] is Keyboard)
                {
                    return false;
                }

                pad |= devices[i] is Gamepad;
            }

            return pad;
        }
    }
}
