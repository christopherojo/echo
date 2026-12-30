using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XInput;

namespace Echo.Session
{
    /// <summary>
    /// One pad that is there twice. Some programs (Steam, DS4Windows) give a PlayStation pad the face of an Xbox pad as well, and a
    /// pad can hang on a cable and in the air at once. Both would be heard, and whoever steps in with one of them would still move
    /// player 1 with the other. Two people never press the same buttons at the same moment for long; what always does is one pad
    /// (<see cref="AreOne"/>). <see cref="LastInputWatch"/> looks, and sends the second one away.
    /// </summary>
    public sealed class PadTwins
    {
        /// <summary>So often the buttons have to have changed alike (a press and its release are two), and so many different ones.</summary>
        const int Changes = 8, Buttons = 3;

        /// <summary>One may be so long behind the other (s): two frames.</summary>
        const float Behind = 0.035f;

        /// <summary>So far from each other their sticks may stand: what stands between bends them a little.</summary>
        const float StickApart = 0.35f;

        uint _agreed;
        uint _pressed;
        int _changes;
        float _apart;

        public bool AreOne => _changes >= Changes && Count(_pressed) >= Buttons;

        /// <summary>Once a frame: what is held on each of them, a bit for a button (<see cref="Held"/>), and how far their sticks are from each other.</summary>
        public void Look(uint first, uint second, float sticks, float deltaTime)
        {
            if (first == second && sticks <= StickApart)
            {
                _apart = 0f;
                _changes += first != _agreed ? 1 : 0;
                _agreed = first;
                _pressed |= first;
                return;
            }

            _apart += deltaTime;
            if (_apart > Behind)
            {
                _changes = 0;
                _pressed = 0;
            }
        }

        public void Look(Gamepad first, Gamepad second, float deltaTime) =>
            Look(Held(first), Held(second), Vector2.Distance(first.leftStick.ReadValue(), second.leftStick.ReadValue()), deltaTime);

        /// <summary>Whether the second could be the first once more; the first is the one that stays.</summary>
        public static bool CouldBe(Gamepad first, Gamepad second) => first != null && second != null && first != second && PadInHand.MakeOf(first) == PadMake.PlayStation
            && (second is XInputController || PadInHand.MakeOf(second) == PadMake.PlayStation && first.deviceId < second.deviceId);

        /// <summary>
        /// Somebody has pressed something with this: the pad it really is, as far as one can tell from a single press. The
        /// PlayStation pad on which exactly the same is held, or else itself.
        /// </summary>
        public static InputDevice Really(InputDevice device)
        {
            if (device is XInputController pad && Held(pad) != 0)
            {
                foreach (Gamepad other in Gamepad.all)
                {
                    if (CouldBe(other, pad) && Held(other) == Held(pad))
                    {
                        return other;
                    }
                }
            }

            return device;
        }

        /// <summary>The triggers are not among them: how far one has to be pulled is different for each.</summary>
        static uint Held(Gamepad pad)
        {
            uint held = 0;
            void Add(int bit, bool isPressed) => held |= isPressed ? 1u << bit : 0u;
            Add(0, pad.buttonSouth.isPressed);
            Add(1, pad.buttonEast.isPressed);
            Add(2, pad.buttonWest.isPressed);
            Add(3, pad.buttonNorth.isPressed);
            Add(4, pad.leftShoulder.isPressed);
            Add(5, pad.rightShoulder.isPressed);
            Add(6, pad.leftStickButton.isPressed);
            Add(7, pad.rightStickButton.isPressed);
            Add(8, pad.dpad.up.isPressed);
            Add(9, pad.dpad.down.isPressed);
            Add(10, pad.dpad.left.isPressed);
            Add(11, pad.dpad.right.isPressed);
            Add(12, pad.startButton.isPressed);
            Add(13, pad.selectButton.isPressed);
            return held;
        }

        static int Count(uint bits)
        {
            int count = 0;
            for (; bits != 0; bits &= bits - 1)
            {
                count++;
            }

            return count;
        }
    }
}
