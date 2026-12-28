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

        readonly int _player;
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
        readonly InputAction _heal;
        readonly InputAction _stats;

        /// <param name="player">Whose it is: each player's pad has buttons of its own (<see cref="ButtonPlan.ColumnOf"/>).</param>
        public PlayerInputSource(InputActionAsset template, int player)
        {
            _player = player;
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
            _heal = _gameplay.FindAction("Heal", throwIfNotFound: true);
            _stats = _gameplay.FindAction("Stats", throwIfNotFound: true);
            FollowOwnButtons();
            OwnButtons.Changed += FollowOwnButtons;
            SetDevices(Array.Empty<InputDevice>());
        }

        /// <summary>This player's copy of the actions listens to what they have chosen instead of the usual keys.</summary>
        void FollowOwnButtons()
        {
            for (int i = 0; i < _gameplay.bindings.Count; i++)
            {
                InputBinding binding = _gameplay.bindings[i];
                string instead = binding.isComposite ? null : OwnButtons.Current.Instead(binding.path, _player);
                if (instead != null)
                {
                    // Null takes an earlier one back.
                    binding.overridePath = instead == binding.path ? null : instead;
                    _gameplay.ApplyBindingOverride(i, binding);
                }
            }
        }

        /// <summary>While set, the player's stick is held here and their buttons do nothing (travelling between stages).</summary>
        public Vector2? Scripted { get; set; }

        public Vector2 Move => Scripted ?? Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
        public bool JumpPressedThisFrame => PressedThisFrame(_jump);
        public bool JumpHeld => Held(_jump);
        public bool DodgePressedThisFrame => PressedThisFrame(_dodge);
        public bool AttackPressedThisFrame => PressedThisFrame(_attack) && !ClickedElsewhere(_attack);
        public bool HeavyAttackPressedThisFrame => PressedThisFrame(_heavyAttack) && !ClickedElsewhere(_heavyAttack);
        public bool HeavyAttackHeld => Held(_heavyAttack);
        public bool ParryPressedThisFrame => PressedThisFrame(_parry);
        public bool EchoPressedThisFrame => PressedThisFrame(_echo);
        public bool HealPressedThisFrame => PressedThisFrame(_heal);
        public bool HealHeld => Held(_heal);
        public bool StatsPressedThisFrame => PressedThisFrame(_stats);
        public bool StatsHeld => Held(_stats);

        /// <summary>They pressed for the numbers with the very stick they walk with (<see cref="StickClick"/>).</summary>
        public bool StatsOnWalkingStick => _stats.activeControl?.device is Gamepad pad && _stats.activeControl == pad.leftStickButton;

        /// <summary>Esc, or a short tap of Start (holding Start joins player 2 instead).</summary>
        public bool PausePressedThisFrame => Scripted == null && _pause.WasPerformedThisFrame();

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

        bool PressedThisFrame(InputAction action) => Scripted == null && action.WasPressedThisFrame();

        bool Held(InputAction action) => Scripted == null && action.IsPressed();

        /// <summary>A mouse click meant for the UI or a tool (see <see cref="PointerGameplayBlock"/>).</summary>
        static bool ClickedElsewhere(InputAction action) => action.activeControl?.device is Mouse && PointerGameplayBlock.Blocked;

        public void Dispose()
        {
            OwnButtons.Changed -= FollowOwnButtons;
            _gameplay.Disable();
            Object.Destroy(_actions);
        }
    }
}
