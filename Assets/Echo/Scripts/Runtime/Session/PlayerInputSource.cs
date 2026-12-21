using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Echo.Session
{
    /// <summary>
    /// One player's private copy of the gameplay actions, restricted to that player's devices.
    /// Gameplay code reads input only through this (see co-op rules in docs/CONVENTIONS.md).
    /// </summary>
    public sealed class PlayerInputSource : IDisposable
    {
        public const string GameplayMap = "Gameplay";

        readonly InputActionAsset _actions;
        readonly InputActionMap _gameplay;
        readonly InputAction _move;
        readonly InputAction _jump;
        readonly InputAction _dodge;
        readonly InputAction _attack;
        readonly InputAction _heavyAttack;
        readonly InputAction _pause;
        readonly InputAction _parry;
        readonly InputAction _echo;

        public PlayerInputSource(InputActionAsset template)
        {
            _actions = Object.Instantiate(template);
            _gameplay = _actions.FindActionMap(GameplayMap, throwIfNotFound: true);
            _move = _gameplay.FindAction("Move", throwIfNotFound: true);
            _jump = _gameplay.FindAction("Jump", throwIfNotFound: true);
            _dodge = _gameplay.FindAction("Dodge", throwIfNotFound: true);
            _attack = _gameplay.FindAction("Attack", throwIfNotFound: true);
            _heavyAttack = _gameplay.FindAction("HeavyAttack", throwIfNotFound: true);
            _pause = _gameplay.FindAction("Pause", throwIfNotFound: true);
            _parry = _gameplay.FindAction("Parry", throwIfNotFound: true);
            _echo = _gameplay.FindAction("Echo", throwIfNotFound: true);
            SetDevices(Array.Empty<InputDevice>());
        }

        public Vector2 Move => Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
        public bool JumpPressedThisFrame => _jump.WasPressedThisFrame();
        public bool JumpHeld => _jump.IsPressed();
        public bool DodgePressedThisFrame => _dodge.WasPressedThisFrame();
        public bool AttackPressedThisFrame => PressedThisFrame(_attack);
        public bool HeavyAttackPressedThisFrame => PressedThisFrame(_heavyAttack);
        public bool HeavyAttackHeld => _heavyAttack.IsPressed();
        public bool ParryPressedThisFrame => _parry.WasPressedThisFrame();
        public bool EchoPressedThisFrame => _echo.WasPressedThisFrame();
        /// <summary>Esc, or a short tap of Start (holding Start joins player 2 instead).</summary>
        public bool PausePressedThisFrame => _pause.WasPerformedThisFrame();

        public IReadOnlyList<InputDevice> Devices { get; private set; } = Array.Empty<InputDevice>();

        public void SetDevices(IReadOnlyList<InputDevice> devices)
        {
            InputDevice[] copy = devices.ToArray();
            Devices = copy;
            _actions.devices = copy;

            // An empty device list must mean "no input", never "all devices".
            if (copy.Length == 0)
            {
                _gameplay.Disable();
            }
            else
            {
                _gameplay.Enable();
            }
        }

        /// <summary>A press, unless it was a mouse click meant for the UI or a tool (see <see cref="PointerGameplayBlock"/>).</summary>
        static bool PressedThisFrame(InputAction action)
        {
            if (!action.WasPressedThisFrame())
            {
                return false;
            }

            return !(action.activeControl?.device is Mouse) || !PointerGameplayBlock.Blocked;
        }

        public void Dispose()
        {
            _gameplay.Disable();
            Object.Destroy(_actions);
        }
    }
}
