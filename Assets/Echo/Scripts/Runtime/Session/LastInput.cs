using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Echo.Session
{
    /// <summary>Which buttons are drawn for whoever has the keys and a pad.</summary>
    public enum ButtonHints
    {
        AsUsed,
        Controller,
        Keyboard,
    }

    /// <summary>
    /// When each device was last really used: a key, a button, a stick pushed far. Not when it last reported, for some pads
    /// report all the time without being touched. Fed by <see cref="LastInputWatch"/>.
    /// </summary>
    public static class LastInput
    {
        static readonly Dictionary<InputDevice, double> When = new Dictionary<InputDevice, double>();

        static InputDevice _lastPad;
        static double _lastPadAt;

        /// <summary>As the settings say.</summary>
        public static ButtonHints Hints { get; set; }

        /// <summary>What the pad looks like that anybody used last: for a hint that is for everybody.</summary>
        public static PadMake LastMake => PadInHand.MakeOf(_lastPad);

        public static void Note(InputDevice device, double time)
        {
            When[device] = time;
            // At the very same moment: a PlayStation pad and what a program makes of it (PadTwins).
            if (device is Gamepad && (time != _lastPadAt || LastMake == PadMake.Usual))
            {
                _lastPad = device;
                _lastPadAt = time;
            }
        }

        /// <summary>As if it had never been used.</summary>
        public static void Forget(InputDevice device)
        {
            When.Remove(device);
            if (_lastPad == device)
            {
                _lastPad = null;
            }
        }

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

        /// <summary>The pad among these that was used last, or the first one if none has been; null if there is none.</summary>
        public static Gamepad PadOf(IReadOnlyList<InputDevice> devices)
        {
            Gamepad found = null;
            double at = 0d;
            for (int i = 0; devices != null && i < devices.Count; i++)
            {
                if (!(devices[i] is Gamepad pad))
                {
                    continue;
                }

                double time = When.TryGetValue(pad, out double used) ? used : double.MinValue;
                bool isBoth = time == at && time > double.MinValue && PadTwins.CouldBe(pad, found);
                if (found == null || time > at || isBoth)
                {
                    found = pad;
                    at = time;
                }
            }

            return found;
        }

        /// <summary>Whether to draw a pad's buttons for whoever has these (<see cref="OnPad"/>), and which: those of their own pad.</summary>
        public static PadInHand InHand(IReadOnlyList<InputDevice> devices) => new PadInHand(OnPad(devices), PadInHand.MakeOf(PadOf(devices)));

        /// <summary>
        /// Whether to draw a pad's buttons for whoever has these: what they have chosen (<see cref="Hints"/>), if they have both
        /// to choose from, or what they used last.
        /// </summary>
        public static bool OnPad(IReadOnlyList<InputDevice> devices)
        {
            return Hints != ButtonHints.AsUsed && HasBoth(devices) ? Hints == ButtonHints.Controller : UsedPad(devices);
        }

        static bool HasBoth(IReadOnlyList<InputDevice> devices)
        {
            bool keys = false, pad = false;
            for (int i = 0; devices != null && i < devices.Count; i++)
            {
                keys |= devices[i] is Keyboard;
                pad |= devices[i] is Gamepad;
            }

            return keys && pad;
        }

        /// <summary>Whether whoever has these used a pad last. Before anything was used it is the keys if they have any.</summary>
        public static bool UsedPad(IReadOnlyList<InputDevice> devices)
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
