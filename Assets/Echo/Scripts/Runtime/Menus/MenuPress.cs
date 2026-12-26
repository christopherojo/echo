using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Echo.Menus
{
    /// <summary>What one player does in a menu, read only from the devices that are theirs.</summary>
    public static class MenuPress
    {
        /// <summary>The devices of everybody who plays in this stage.</summary>
        public static List<IReadOnlyList<InputDevice>> SeatsOf(PlayerJoinManager party)
        {
            var seats = new List<IReadOnlyList<InputDevice>>();
            for (int i = 0; party != null && i < party.Players.Count; i++)
            {
                PlayerController player = party.Players[i];
                if (player != null && player.InputSource != null)
                {
                    seats.Add(player.InputSource.Devices);
                }
            }

            return seats;
        }

        /// <summary>Takes what they are on: Enter, Space, J if the settings say so, or a pad's A and X.</summary>
        public static bool On(IReadOnlyList<InputDevice> devices)
        {
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Keyboard keys && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame
                        || keys.spaceKey.wasPressedThisFrame || MenuKeys.JAndK && keys.jKey.wasPressedThisFrame)
                    || devices[i] is Gamepad pad && (pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Goes back: Esc, K if the settings say so, or a pad's B.</summary>
        public static bool Back(IReadOnlyList<InputDevice> devices)
        {
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Keyboard keys && (keys.escapeKey.wasPressedThisFrame || MenuKeys.JAndK && keys.kKey.wasPressedThisFrame)
                    || devices[i] is Gamepad pad && pad.buttonEast.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Where they push: keys, D-pad and sticks together, x to the right and y up.</summary>
        public static Vector2 Way(IReadOnlyList<InputDevice> devices)
        {
            Vector2 way = Vector2.zero;
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Keyboard keys)
                {
                    way += Way(keys.aKey, keys.dKey, keys.sKey, keys.wKey) + Way(keys.leftArrowKey, keys.rightArrowKey, keys.downArrowKey, keys.upArrowKey);
                }
                else if (devices[i] is Gamepad pad)
                {
                    way += Way(pad.dpad.left, pad.dpad.right, pad.dpad.down, pad.dpad.up) + pad.leftStick.ReadValue() + pad.rightStick.ReadValue();
                }
            }

            return way;
        }

        static Vector2 Way(ButtonControl left, ButtonControl right, ButtonControl down, ButtonControl up) =>
            new Vector2(Held(right) - Held(left), Held(up) - Held(down));

        /// <summary>A tap that is over within one frame counts as well.</summary>
        static float Held(ButtonControl button) => button.isPressed || button.wasPressedThisFrame ? 1f : 0f;
    }
}
