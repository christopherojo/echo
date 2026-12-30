using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Echo.Session
{
    /// <summary>What a key or a button of a pad is called, from its input path.</summary>
    public static class ButtonNames
    {
        static readonly Dictionary<string, string> OnPads = new Dictionary<string, string>
        {
            { "<Gamepad>/buttonSouth", "A" },
            { "<Gamepad>/buttonEast", "B" },
            { "<Gamepad>/buttonWest", "X" },
            { "<Gamepad>/buttonNorth", "Y" },
            { "<Gamepad>/leftShoulder", "LB" },
            { "<Gamepad>/rightShoulder", "RB" },
            { "<Gamepad>/leftTrigger", "LT" },
            { "<Gamepad>/rightTrigger", "RT" },
            { "<Gamepad>/leftStickPress", "Press left stick" },
            { "<Gamepad>/rightStickPress", "Press right stick" },
            { "<Gamepad>/dpad/up", "D-pad up" },
            { "<Gamepad>/dpad/down", "D-pad down" },
            { "<Gamepad>/dpad/left", "D-pad left" },
            { "<Gamepad>/dpad/right", "D-pad right" },
            { "<Gamepad>/start", "Start" },
            { "<Gamepad>/select", "Back" },
        };

        /// <summary>What is called something else on a PlayStation pad.</summary>
        static readonly Dictionary<string, string> OnPlayStationPads = new Dictionary<string, string>
        {
            { "<Gamepad>/buttonSouth", "Cross" },
            { "<Gamepad>/buttonEast", "Circle" },
            { "<Gamepad>/buttonWest", "Square" },
            { "<Gamepad>/buttonNorth", "Triangle" },
            { "<Gamepad>/leftShoulder", "L1" },
            { "<Gamepad>/rightShoulder", "R1" },
            { "<Gamepad>/leftTrigger", "L2" },
            { "<Gamepad>/rightTrigger", "R2" },
            { "<Gamepad>/leftStickPress", "L3" },
            { "<Gamepad>/rightStickPress", "R3" },
            { "<Gamepad>/start", "Options" },
            // The older ones say Share.
            { "<Gamepad>/select", "Create / Share" },
        };

        /// <summary>For people: "Left Shift", "RB"; on a PlayStation pad "R1".</summary>
        public static string Of(string path, PadMake make = PadMake.Usual)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            if (make == PadMake.PlayStation && OnPlayStationPads.TryGetValue(path, out string pad) || OnPads.TryGetValue(path, out pad))
            {
                return pad;
            }

            string shown = Shown(path);
            return !string.IsNullOrEmpty(shown) ? shown : InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        /// <summary>
        /// The input system's name for what is printed on the key: a path means the place of a key, and on some keyboards
        /// another letter lies there.
        /// </summary>
        public static string OnTheKey(string path)
        {
            string name = path.Substring(path.IndexOf('/') + 1);
            if (name.Length != 1 || !char.IsLetter(name[0]))
            {
                return name;
            }

            string shown = Shown(path);
            return shown != null && shown.Length == 1 && shown[0] < 128 && char.IsLetter(shown[0]) ? shown.ToLowerInvariant() : name;
        }

        static string Shown(string path) =>
            path.StartsWith("<Keyboard>") && Keyboard.current != null ? InputControlPath.TryFindControl(Keyboard.current, path)?.displayName : null;
    }
}
