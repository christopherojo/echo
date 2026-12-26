using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;

namespace Echo.Session
{
    /// <summary>
    /// One player's button for "yes, go on" on the pages between two stages, on their own devices only: the lowest button of a
    /// pad, space, enter, J (<see cref="MenuKeys"/>) or a click; and for "no, not yet": B or K. A press that began before the page doesn't count, for the action wasn't listening then.
    /// </summary>
    public sealed class ConfirmButton : IDisposable
    {
        readonly InputActionMap _map = new InputActionMap("Confirm");
        readonly InputAction _press;
        readonly InputAction _j;
        readonly InputAction _back;
        readonly InputAction _k;
        readonly List<InputDevice> _bound = new List<InputDevice>();
        readonly List<InputDevice> _wanted = new List<InputDevice>();
        bool _following;

        public ConfirmButton()
        {
            _press = _map.AddAction("Press", InputActionType.Button);
            _press.AddBinding("<Gamepad>/buttonSouth");
            _press.AddBinding("<Keyboard>/space");
            _press.AddBinding("<Keyboard>/enter");
            _press.AddBinding("<Mouse>/leftButton");
            _j = _map.AddAction("J", InputActionType.Button, "<Keyboard>/j");
            _back = _map.AddAction("Back", InputActionType.Button, "<Gamepad>/buttonEast");
            _k = _map.AddAction("K", InputActionType.Button, "<Keyboard>/k");
        }

        public bool PressedThisFrame => _press.WasPressedThisFrame() || MenuKeys.JAndK && _j.WasPressedThisFrame();

        public bool Held => _press.IsPressed() || MenuKeys.JAndK && _j.IsPressed();

        /// <summary>They take back what they have said.</summary>
        public bool BackPressedThisFrame => _back.WasPressedThisFrame() || MenuKeys.JAndK && _k.WasPressedThisFrame();

        /// <summary>Whether to draw a pad's button: what they used last, of what they have.</summary>
        public bool OnPad { get; private set; }

        /// <summary>Somebody holds something to press.</summary>
        public bool HasDevice { get; private set; }

        /// <summary>Listens to these devices, or to every device if null (the title screen, before anybody has joined).</summary>
        public void Follow(IReadOnlyList<InputDevice> devices)
        {
            // Always an explicit list: a map left to "any device" was seen to bind to nothing at all. Rebound only when
            // the devices really change, for rebinding forgets a press.
            _wanted.Clear();
            if (devices != null)
            {
                _wanted.AddRange(devices);
            }
            else
            {
                foreach (InputDevice device in InputSystem.devices)
                {
                    _wanted.Add(device);
                }
            }

            if (!_following || !_wanted.SequenceEqual(_bound))
            {
                _following = true;
                _bound.Clear();
                _bound.AddRange(_wanted);
                _map.Disable();
                if (_bound.Count > 0)
                {
                    _map.devices = _bound.ToArray();
                    _map.Enable();
                }
            }

            Look(_bound);
        }

        void Look(IReadOnlyList<InputDevice> devices)
        {
            HasDevice = false;
            for (int i = 0; i < devices.Count; i++)
            {
                HasDevice |= devices[i] is Gamepad || devices[i] is Keyboard;
            }

            OnPad = LastInput.OnPad(devices);
        }

        public void Dispose()
        {
            _map.Disable();
            _map.Dispose();
        }
    }
}
