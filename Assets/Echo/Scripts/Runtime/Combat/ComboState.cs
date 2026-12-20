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

    /// <summary>
    /// Engine-independent light-attack combo. A press inside a swing's chain window (or just before it) continues the
    /// combo; a press that is too early drops it when <see cref="ComboConfig.MashLockout"/> is on.
    /// </summary>
    public sealed class ComboState
    {
        static readonly Vector2 DefaultFacing = Vector2.up;

        readonly ComboConfig _config;
        int _nextStepIndex;
        float _graceTimer;
        bool _queued;
        bool _dropped;

        public ComboState(ComboConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            if (_config.Steps == null || _config.Steps.Length == 0)
            {
                throw new ArgumentException("Combo config needs at least one step.", nameof(config));
            }
        }

        public bool IsAttacking { get; private set; }

        /// <summary>Index of the current swing (0-based); -1 when not attacking.</summary>
        public int StepIndex { get; private set; } = -1;

        /// <summary>Time since the current swing started (s).</summary>
        public float Elapsed { get; private set; }

        /// <summary>Increments every time a swing starts. Lets callers hit each target once per swing.</summary>
        public int SwingId { get; private set; }

        /// <summary>World-space (x, z) direction of the current or most recent swing.</summary>
        public Vector2 AttackDirection { get; private set; } = DefaultFacing;

        /// <summary>True if an early press has dropped the combo; the current swing will be the last.</summary>
        public bool IsDropped => _dropped;

        /// <summary>True only on the tick an early press dropped the combo (for feedback).</summary>
        public bool DroppedThisTick { get; private set; }

        public AttackStep CurrentStep => IsAttacking ? _config.Steps[StepIndex] : null;
        bool IsFinalStep => StepIndex >= _config.Steps.Length - 1;

        public AttackPhase Phase
        {
            get
            {
                if (!IsAttacking)
                {
                    return AttackPhase.None;
                }

                AttackStep step = CurrentStep;
                if (Elapsed < step.Startup)
                {
                    return AttackPhase.Startup;
                }

                return Elapsed < step.ActiveEnd ? AttackPhase.Active : AttackPhase.Recovery;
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

        public int HitboxStepIndex { get; private set; } = -1;
        public int HitboxSwingId { get; private set; }

        /// <summary>Forward speed of the current swing's lunge (m/s); 0 during recovery or when idle.</summary>
        public float LungeSpeed
        {
            get
            {
                AttackStep step = CurrentStep;
                if (step == null || Elapsed >= step.ActiveEnd || step.ActiveEnd <= 0f)
                {
                    return 0f;
                }

                return step.LungeDistance / step.ActiveEnd;
            }
        }

        /// <param name="deltaTime">Seconds since the last tick.</param>
        /// <param name="attackPressed">Attack was pressed this frame.</param>
        /// <param name="canStart">Whether a new combo may start now (e.g. grounded and not rolling).</param>
        /// <param name="move">World-space (x, z) stick direction, used to aim a swing as it starts.</param>
        /// <param name="facing">World-space (x, z) facing, used when the stick is near neutral.</param>
        public void Tick(float deltaTime, bool attackPressed, bool canStart, Vector2 move, Vector2 facing)
        {
            HitboxLiveThisTick = false;
            DroppedThisTick = false;
            if (IsAttacking)
            {
                float previous = Elapsed;
                Elapsed += deltaTime;
                AttackStep step = CurrentStep;
                if (previous < step.ActiveEnd && Elapsed >= step.Startup)
                {
                    HitboxLiveThisTick = true;
                    HitboxStep = step;
                    HitboxStepIndex = StepIndex;
                    HitboxSwingId = SwingId;
                }

                if (_queued && Elapsed >= step.ChainWindowOpen)
                {
                    StartStep(StepIndex + 1, move, facing);
                }
                else if (Elapsed >= step.Total + (_dropped ? _config.DropStumbleTime : 0f))
                {
                    EndSwing();
                }
            }
            else if (_graceTimer > 0f)
            {
                _graceTimer -= deltaTime;
                if (_graceTimer <= 0f)
                {
                    _nextStepIndex = 0;
                }
            }

            if (attackPressed)
            {
                HandlePress(canStart, move, facing);
            }
        }

        void HandlePress(bool canStart, Vector2 move, Vector2 facing)
        {
            if (!IsAttacking)
            {
                if (canStart)
                {
                    StartStep(_graceTimer > 0f ? _nextStepIndex : 0, move, facing);
                }

                return;
            }

            if (IsFinalStep || _dropped || _queued)
            {
                return;
            }

            float windowOpen = CurrentStep.ChainWindowOpen;
            if (Elapsed >= windowOpen)
            {
                StartStep(StepIndex + 1, move, facing);
            }
            else if (Elapsed >= windowOpen - _config.EarlyPressBuffer || !_config.MashLockout)
            {
                _queued = true;
            }
            else
            {
                _dropped = true;
                DroppedThisTick = true;
            }
        }

        void StartStep(int index, Vector2 move, Vector2 facing)
        {
            Vector2 direction = move.magnitude >= _config.AttackInputDeadzone ? move : facing;
            AttackDirection = direction.sqrMagnitude > 1e-6f ? direction.normalized : DefaultFacing;
            IsAttacking = true;
            StepIndex = index;
            Elapsed = 0f;
            SwingId++;
            _queued = false;
            _dropped = false;
            _graceTimer = 0f;
        }

        void EndSwing()
        {
            bool canContinue = !_dropped && !IsFinalStep;
            _nextStepIndex = canContinue ? StepIndex + 1 : 0;
            _graceTimer = canContinue ? _config.ComboResetGrace : 0f;
            IsAttacking = false;
            StepIndex = -1;
            Elapsed = 0f;
            _queued = false;
            _dropped = false;
        }
    }
}
