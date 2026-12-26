using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Session
{
    /// <summary>In menus and on pages that wait for a press J goes on and K goes back, as A and B do on a pad, unless the settings say no.</summary>
    public static class MenuKeys
    {
        static int _choosingUntil = -1;

        /// <summary>What the settings say.</summary>
        public static bool JAndK { get; set; } = true;

        /// <summary>Somebody is choosing a button for something: until the frame after it, a press means only that.</summary>
        public static bool Choosing => Time.frameCount <= _choosingUntil;

        public static void KeepChoosing() => _choosingUntil = Time.frameCount + 1;

        public static bool OnPressedThisFrame => JAndK && !Choosing && Pressed(Key.J);

        public static bool BackPressedThisFrame => JAndK && !Choosing && Pressed(Key.K);

        static bool Pressed(Key key)
        {
            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                if (InputSystem.devices[i] is Keyboard keys && keys[key].wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
