using System;
using UnityEngine;

namespace Echo.Combat
{
    public enum AttackPhase
    {
        None,
        Startup,
        Active,
        Recovery,
    }

    public enum AttackKind
    {
        None,

        /// <summary>A swing of the light combo (<see cref="ComboState.StepIndex"/> says which).</summary>
        Light,
        Heavy,
        Aerial,

        /// <summary>Attack out of a roll.</summary>
        Dash,
    }

    /// <summary>
    /// Engine-independent sword attacks: the light combo, a heavy attack, an aerial attack and a dash slash out of a
    /// roll. A press inside a swing's chain window (or just before it) continues the combo; a press that is too early
    /// drops it when <see cref="ComboConfig.MashLockout"/> is on.
    /// </summary>
    public sealed class ComboState
    {
        static readonly Vector2 DefaultFacing = Vector2.up;

        readonly ComboConfig _config;
        AttackStep _step;
        Vector2 _carriedVelocity;
        int _nextStepIndex;
        float _graceTimer;
        AttackKind _queued;
        bool _dropped;
        bool _aerialUsed;
        bool _dashPending;
        float _dashWindowTimer;
        bool _wasRolling;

        public ComboState(ComboConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            if (_config.Steps == null || _config.Steps.Length == 0)
            {
                throw new ArgumentException("Combo config needs at least one step.", nameof(config));
            }
        }

        public bool IsAttacking => Kind != AttackKind.None;
        public AttackKind Kind { get; private set; }

        /// <summary>Index of the current light-combo swing (0-based); -1 for other attacks or when not attacking.</summary>
        public int StepIndex { get; private set; } = -1;

        /// <summary>Time since the current swing started (s).</summary>
        public float Elapsed { get; private set; }

        /// <summary>Increments every time a swing starts. Lets callers hit each target once per swing.</summary>
        public int SwingId { get; private set; }

        /// <summary>True only on the tick a swing started.</summary>
        public bool StartedThisTick { get; private set; }

        /// <summary>World-space (x, z) direction of the current or most recent swing.</summary>
        public Vector2 AttackDirection { get; private set; } = DefaultFacing;

        /// <summary>True if an early press has dropped the combo; the current swing will be the last.</summary>
        public bool IsDropped => _dropped;

        /// <summary>True only on the tick an early press dropped the combo (for feedback).</summary>
        public bool DroppedThisTick { get; private set; }

        /// <summary>True while a light press during a roll waits for the roll to reach its cancel point.</summary>
        public bool IsDashPending => _dashPending;

        public AttackStep CurrentStep => _step;

        /// <summary>Upward speed to set when an aerial attack starts (m/s).</summary>
        public float AerialLaunchSpeed => _config.AerialLaunchSpeed;

        bool IsFinalStep => Kind == AttackKind.Heavy || Kind == AttackKind.Aerial
            || (Kind == AttackKind.Light && StepIndex >= _config.Steps.Length - 1);

        /// <summary>The light swing that follows the current attack in a combo.</summary>
        int NextLightIndex => Kind == AttackKind.Dash ? Mathf.Min(1, _config.Steps.Length - 1) : StepIndex + 1;

        public AttackPhase Phase
        {
            get
            {
                if (!IsAttacking)
                {
                    return AttackPhase.None;
                }

                if (Elapsed < _step.Startup)
                {
                    return AttackPhase.Startup;
                }

                return Elapsed < _step.ActiveEnd ? AttackPhase.Active : AttackPhase.Recovery;
            }
        }

        public bool IsHitboxActive => Phase == AttackPhase.Active;

        /// <summary>
        /// True if a swing's active window overlapped the last tick, even if the tick was long enough to skip over it.
        /// Hit detection should use this rather than <see cref="IsHitboxActive"/> so no swing can miss at low frame rates.
        /// </summary>
        public bool HitboxLiveThisTick { get; private set; }

        /// <summary>The swing whose hitbox was live in the last tick (valid when <see cref="HitboxLiveThisTick"/>).</summary>
        public AttackStep HitboxStep { get; private set; }

        public AttackKind HitboxKind { get; private set; }
        public int HitboxStepIndex { get; private set; } = -1;
        public int HitboxSwingId { get; private set; }

        /// <summary>Forward speed of the current swing's lunge (m/s); 0 during recovery or when idle.</summary>
        public float LungeSpeed
        {
            get
            {
                if (_step == null || Elapsed >= _step.ActiveEnd || _step.ActiveEnd <= 0f)
                {
                    return 0f;
                }

                return _step.LungeDistance / _step.ActiveEnd;
            }
        }

        /// <summary>World-space (x, z) velocity the character should move at while attacking (m/s).</summary>
        public Vector2 HorizontalVelocity
        {
            get
            {
                if (!IsAttacking)
                {
                    return Vector2.zero;
                }

                Vector2 lunge = AttackDirection * LungeSpeed;
                return Kind == AttackKind.Aerial ? lunge + _carriedVelocity : lunge;
            }
        }

        /// <summary>Multiplier for gravity: an aerial attack hangs in the air until its hitbox ends.</summary>
        public float GravityScale => Kind == AttackKind.Aerial && Elapsed < _step.ActiveEnd ? _config.AerialHangGravityScale : 1f;

        public void Tick(float deltaTime, in ComboInput input)
        {
            HitboxLiveThisTick = false;
            DroppedThisTick = false;
            StartedThisTick = false;

            if (input.IsGrounded)
            {
                _aerialUsed = false;
            }

            // A light press shortly after a roll ends also counts as attacking out of it.
            if (_wasRolling && !input.IsRolling)
            {
                _dashWindowTimer = _config.DashWindowAfterRoll;
            }
            else
            {
                _dashWindowTimer -= deltaTime;
            }

            _wasRolling = input.IsRolling;

            if (IsAttacking)
            {
                AdvanceSwing(deltaTime, input);
            }
            else if (_graceTimer > 0f)
            {
                _graceTimer -= deltaTime;
                if (_graceTimer <= 0f)
                {
                    _nextStepIndex = 0;
                }
            }

            if (input.LightPressed)
            {
                HandlePress(AttackKind.Light, input);
            }
            else if (input.HeavyPressed)
            {
                HandlePress(AttackKind.Heavy, input);
            }

            if (_dashPending && !IsAttacking && (!input.IsRolling || input.RollProgress >= _config.DashRollCancelPoint))
            {
                StartAttack(AttackKind.Dash, _config.Dash, -1, input);
            }
        }

        /// <summary>Stops any attack and forgets the combo, queued presses and pending dash.</summary>
        public void Cancel()
        {
            EndSwing();
            _nextStepIndex = 0;
            _graceTimer = 0f;
            _dashPending = false;
            _dashWindowTimer = 0f;
        }

        void AdvanceSwing(float deltaTime, in ComboInput input)
        {
            float previous = Elapsed;
            Elapsed += deltaTime;
            if (previous < _step.ActiveEnd && Elapsed >= _step.Startup)
            {
                HitboxLiveThisTick = true;
                HitboxStep = _step;
                HitboxKind = Kind;
                HitboxStepIndex = StepIndex;
                HitboxSwingId = SwingId;
            }

            if (Kind == AttackKind.Aerial && input.IsGrounded && Elapsed >= _step.ActiveEnd)
            {
                // Landing cuts an aerial attack's recovery short.
                EndSwing();
            }
            else if (_queued != AttackKind.None && Elapsed >= _step.ChainWindowOpen)
            {
                StartChained(_queued, input);
            }
            else if (Elapsed >= _step.Total + (_dropped ? _config.DropStumbleTime : 0f))
            {
                EndSwing();
            }
        }

        void HandlePress(AttackKind button, in ComboInput input)
        {
            if (!IsAttacking)
            {
                StartFromIdle(button, input);
                return;
            }

            if (IsFinalStep || _dropped || _queued != AttackKind.None)
            {
                return;
            }

            float windowOpen = _step.ChainWindowOpen;
            if (Elapsed >= windowOpen)
            {
                StartChained(button, input);
            }
            else if (Elapsed >= windowOpen - _config.EarlyPressBuffer || !_config.MashLockout)
            {
                _queued = button;
            }
            else
            {
                _dropped = true;
                DroppedThisTick = true;
            }
        }

        void StartFromIdle(AttackKind button, in ComboInput input)
        {
            if (input.IsRolling)
            {
                // Heavy attacks cannot come out of a roll; a light press becomes a dash slash at the cancel point.
                _dashPending |= button == AttackKind.Light;
                return;
            }

            if (!input.IsGrounded)
            {
                if (button == AttackKind.Light && !_aerialUsed)
                {
                    _aerialUsed = true;
                    StartAttack(AttackKind.Aerial, _config.Aerial, -1, input);
                }

                return;
            }

            if (button == AttackKind.Heavy)
            {
                StartAttack(AttackKind.Heavy, _config.Heavy, -1, input);
            }
            else if (_dashWindowTimer > 0f)
            {
                StartAttack(AttackKind.Dash, _config.Dash, -1, input);
            }
            else
            {
                int index = _graceTimer > 0f ? _nextStepIndex : 0;
                StartAttack(AttackKind.Light, _config.Steps[index], index, input);
            }
        }

        void StartChained(AttackKind button, in ComboInput input)
        {
            if (button == AttackKind.Heavy)
            {
                StartAttack(AttackKind.Heavy, _config.Heavy, -1, input);
            }
            else
            {
                int index = NextLightIndex;
                StartAttack(AttackKind.Light, _config.Steps[index], index, input);
            }
        }

        void StartAttack(AttackKind kind, AttackStep step, int stepIndex, in ComboInput input)
        {
            Vector2 direction = input.Move.magnitude >= _config.AttackInputDeadzone ? input.Move : input.Facing;
            AttackDirection = direction.sqrMagnitude > 1e-6f ? direction.normalized : DefaultFacing;
            _carriedVelocity = kind == AttackKind.Aerial ? input.HorizontalVelocity * _config.AerialMomentumKeep : Vector2.zero;
            Kind = kind;
            _step = step;
            StepIndex = stepIndex;
            Elapsed = 0f;
            SwingId++;
            StartedThisTick = true;
            _queued = AttackKind.None;
            _dropped = false;
            _graceTimer = 0f;
            _dashPending = false;
            _dashWindowTimer = 0f;
        }

        void EndSwing()
        {
            bool canContinue = !_dropped && !IsFinalStep;
            _nextStepIndex = canContinue ? NextLightIndex : 0;
            _graceTimer = canContinue ? _config.ComboResetGrace : 0f;
            Kind = AttackKind.None;
            _step = null;
            StepIndex = -1;
            Elapsed = 0f;
            _queued = AttackKind.None;
            _dropped = false;
        }
    }
}
