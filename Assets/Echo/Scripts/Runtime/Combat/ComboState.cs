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

        /// <summary>Heavy while airborne: raise the sword overhead, plunge down and smash on landing.</summary>
        AerialHeavy,

        /// <summary>Heavy out of a roll: the roll turns into a long sword lunge.</summary>
        DashHeavy,
    }

    /// <summary>
    /// Engine-independent sword attacks: the light combo, a heavy attack, an aerial attack, a dash slash out of a
    /// roll, and the heavy versions of the last two (a plunging smash and a rolling lunge). A press inside a swing's chain window (or just before it) continues the combo; a press that is too early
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
        bool _plungeUsed;
        bool _plungeLanded;
        float _plungeTime;
        AttackKind _dashPending;
        float _dashWindowTimer;
        bool _wasRolling;
        bool _charging;
        float _strikeLunge;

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

        /// <summary>A press came before the swing could take one: it did nothing, or it dropped the combo. True for that tick only.</summary>
        public bool TooSoonThisTick { get; private set; }

        /// <summary>
        /// For testing: a blow never has to be waited out. The next press strikes as soon as the last one has struck, whatever it was
        /// and also in the air; no press is too soon, and one can roll, parry or walk at once.
        /// </summary>
        public bool NoWait { get; set; }

        /// <summary>A swing that one more press would carry on.</summary>
        public bool CanGoOn => IsAttacking && !IsFinalStep && !_dropped && _queued == AttackKind.None;

        /// <summary>
        /// How long it still takes until a press does something again (s, at the sword's own speed); 0 when it does. Diving, it stands
        /// still at what there is to wait after the landing.
        /// </summary>
        public float UntilPress
        {
            get
            {
                if (!IsAttacking || _charging || NoWait)
                {
                    return 0f;
                }

                float from = _dropped ? _step.Total + _config.DropStumbleTime
                    : IsFinalStep ? Mathf.Max(_step.ActiveEnd, _step.Total - _config.EarlyPressBuffer)
                    : _config.MashLockout ? _step.ChainWindowOpen - _config.EarlyPressBuffer : 0f;
                return Mathf.Max(0f, from - Elapsed);
            }
        }

        /// <summary>True while a light press during a roll waits for the roll to reach its cancel point.</summary>
        public bool IsDashPending => _dashPending != AttackKind.None;

        /// <summary>The attack a press during a roll is waiting to start (Dash or DashHeavy); None if nothing waits.</summary>
        public AttackKind PendingDashKind => _dashPending;

        /// <summary>True while an aerial heavy is diving toward the ground (between its wind-up and landing).</summary>
        public bool IsPlunging => Kind == AttackKind.AerialHeavy && !_plungeLanded && Elapsed >= _step.Startup;

        /// <summary>How long the current plunge has been diving (s).</summary>
        public float PlungeTime => IsPlunging ? _plungeTime : 0f;

        /// <summary>True only on the tick an aerial heavy hits the ground.</summary>
        public bool LandedThisTick { get; private set; }

        /// <summary>
        /// Vertical speed the character must have this tick (m/s), or null to leave it alone: an aerial heavy hangs
        /// during its wind-up, then dives at <see cref="ComboConfig.PlungeSpeed"/>.
        /// </summary>
        public float? VerticalVelocityOverride
        {
            get
            {
                if (Kind != AttackKind.AerialHeavy || _plungeLanded)
                {
                    return null;
                }

                return Elapsed < _step.Startup ? 0f : -_config.PlungeSpeed;
            }
        }

        /// <summary>
        /// 0 → 1 through the wind-up and strike, then back to 0 through recovery, eased. Drives placeholder body lean.
        /// </summary>
        public float StrikeBlend
        {
            get
            {
                if (!IsAttacking)
                {
                    return 0f;
                }

                if (IsPlunging)
                {
                    return 1f;
                }

                if (Elapsed < _step.ActiveEnd)
                {
                    return Mathf.SmoothStep(0f, 1f, _step.ActiveEnd > 0f ? Elapsed / _step.ActiveEnd : 1f);
                }

                return 1f - Mathf.SmoothStep(0f, 1f, _step.Recovery > 0f ? (Elapsed - _step.ActiveEnd) / _step.Recovery : 1f);
            }
        }

        public AttackStep CurrentStep => _step;

        /// <summary>True while the heavy button is held before a ground heavy swings (rooted, can aim).</summary>
        public bool IsCharging => _charging;

        /// <summary>A heavy from the ground that hasn't swung yet: an echo could still strike its blade.</summary>
        public bool IsWindingHeavy => Kind == AttackKind.Heavy && (_charging || Elapsed < _step.Startup);

        /// <summary>Somebody struck the blade: the heavy is fully charged at once, swings, and goes this much further (m).</summary>
        public void StrikeBlade(float lunge)
        {
            if (!IsWindingHeavy)
            {
                return;
            }

            _strikeLunge = lunge;
            _charging = true;
            Elapsed = 0f;
            ChargeTime = Mathf.Max(ChargeTime, _config.ChargeMaxTime);
        }

        /// <summary>How long the current heavy has been charging, or was charged before it swung (s).</summary>
        public float ChargeTime { get; private set; }

        /// <summary>Charge level reached: 0 (a tap, weak), 1 or 2. Only meaningful for a ground heavy.</summary>
        public int ChargeLevel { get; private set; }

        /// <summary>True only on the tick a charge reaches a new level (for feedback).</summary>
        public bool ChargeLevelUpThisTick { get; private set; }

        /// <summary>True only on the tick a charged heavy is released into its swing.</summary>
        public bool ReleasedThisTick { get; private set; }

        /// <summary>Damage multiplier of the swing whose hitbox was live in the last tick.</summary>
        public float HitboxDamageScale { get; private set; } = 1f;

        /// <summary>Charge level of the swing whose hitbox was live in the last tick (0 for non-heavy or tap).</summary>
        public int HitboxChargeLevel { get; private set; }

        /// <summary>An echo had struck the blade for the blow of <see cref="HitboxLiveThisTick"/>.</summary>
        public bool HitboxStruckByEcho { get; private set; }

        /// <summary>Upward speed to set when an aerial attack starts (m/s).</summary>
        public float AerialLaunchSpeed => _config.AerialLaunchSpeed;

        bool IsFinalStep => Kind == AttackKind.Heavy || Kind == AttackKind.Aerial || Kind == AttackKind.AerialHeavy
            || Kind == AttackKind.DashHeavy || (Kind == AttackKind.Light && StepIndex >= _config.Steps.Length - 1);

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

                if (_charging || Elapsed < _step.Startup || IsPlunging)
                {
                    return AttackPhase.Startup;
                }

                return Elapsed < _step.ActiveEnd ? AttackPhase.Active : AttackPhase.Recovery;
            }
        }

        public bool IsHitboxActive => Phase == AttackPhase.Active;

        /// <summary>True once the hit has landed and a roll or parry may break off the rest of the recovery.</summary>
        public bool CanDefenseCancel => IsAttacking && !_charging && !IsPlunging
            && Phase == AttackPhase.Recovery && (NoWait || Elapsed >= _step.ActiveEnd + _step.DefenseCancelDelay);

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
                if (_step == null || _charging || Elapsed >= _step.ActiveEnd || _step.ActiveEnd <= 0f)
                {
                    return 0f;
                }

                return (_step.LungeDistance + _strikeLunge) / _step.ActiveEnd;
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
                if (Kind == AttackKind.AerialHeavy)
                {
                    return _plungeLanded ? Vector2.zero : _carriedVelocity;
                }

                return Kind == AttackKind.Aerial ? lunge + _carriedVelocity : lunge;
            }
        }

        /// <summary>Multiplier for gravity: an aerial attack hangs in the air until its hitbox ends.</summary>
        public float GravityScale
        {
            get
            {
                if (Kind == AttackKind.Aerial && Elapsed < _step.ActiveEnd)
                {
                    return _config.AerialHangGravityScale;
                }

                // The plunge sets its own vertical speed (see VerticalVelocityOverride).
                return VerticalVelocityOverride.HasValue ? 0f : 1f;
            }
        }

        public void Tick(float deltaTime, in ComboInput input)
        {
            HitboxLiveThisTick = false;
            DroppedThisTick = false;
            TooSoonThisTick = false;
            StartedThisTick = false;
            LandedThisTick = false;
            ChargeLevelUpThisTick = false;
            ReleasedThisTick = false;

            if (input.IsGrounded)
            {
                _aerialUsed = false;
                _plungeUsed = false;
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

            if (_dashPending != AttackKind.None && !IsAttacking
                && (!input.IsRolling || input.RollProgress >= _config.DashRollCancelPoint))
            {
                StartAttack(_dashPending, StepFor(_dashPending), -1, input);
            }
        }

        /// <summary>Stops any attack and forgets the combo, queued presses and pending dash.</summary>
        public void Cancel()
        {
            EndSwing();
            _nextStepIndex = 0;
            _graceTimer = 0f;
            _dashPending = AttackKind.None;
            _dashWindowTimer = 0f;
        }

        AttackStep StepFor(AttackKind kind)
        {
            switch (kind)
            {
                case AttackKind.Heavy: return _config.Heavy;
                case AttackKind.Aerial: return _config.Aerial;
                case AttackKind.Dash: return _config.Dash;
                case AttackKind.AerialHeavy: return _config.AerialHeavy;
                case AttackKind.DashHeavy: return _config.DashHeavy;
                default: return _config.Steps[0];
            }
        }

        void AdvanceSwing(float deltaTime, in ComboInput input)
        {
            if (Kind == AttackKind.AerialHeavy && !_plungeLanded && !AdvancePlunge(deltaTime, input))
            {
                return;
            }

            if (_charging && !AdvanceCharge(deltaTime, input))
            {
                return;
            }

            float previous = Elapsed;
            Elapsed += deltaTime;
            if (previous < _step.ActiveEnd && Elapsed >= _step.Startup)
            {
                HitboxLiveThisTick = true;
                HitboxStep = _step;
                HitboxKind = Kind;
                HitboxStepIndex = StepIndex;
                HitboxSwingId = SwingId;
                HitboxDamageScale = Kind == AttackKind.Heavy ? ChargeDamageScale(ChargeLevel) : 1f;
                HitboxChargeLevel = Kind == AttackKind.Heavy ? ChargeLevel : 0;
                HitboxStruckByEcho = Kind == AttackKind.Heavy && _strikeLunge > 0f;
            }

            if (NoWait && Elapsed >= _step.ActiveEnd && (_queued != AttackKind.None || input.IsGrounded && input.Move.magnitude >= _config.AttackInputDeadzone))
            {
                AttackKind next = _queued;
                EndSwing();
                if (next != AttackKind.None)
                {
                    StrikeAgain(next, input);
                }
            }
            else if (Kind == AttackKind.Aerial && input.IsGrounded && Elapsed >= _step.ActiveEnd)
            {
                // Landing cuts an aerial attack's recovery short.
                EndSwing();
            }
            else if (_queued != AttackKind.None && !IsFinalStep && Elapsed >= _step.ChainWindowOpen)
            {
                StartChained(_queued, input);
            }
            else if (Elapsed >= _step.Total + (_dropped ? _config.DropStumbleTime : 0f))
            {
                AttackKind queued = IsFinalStep ? _queued : AttackKind.None;
                EndSwing();
                if (queued != AttackKind.None)
                {
                    StartFromIdle(queued, input);
                }
            }
            else if (!_dropped && _queued == AttackKind.None && _step.MoveCancelDelay > 0f && input.IsGrounded
                && Phase == AttackPhase.Recovery && Elapsed >= _step.ActiveEnd + _step.MoveCancelDelay
                && input.Move.magnitude >= _config.AttackInputDeadzone)
            {
                // Walking out of late recovery returns control sooner while keeping wind-up and hit impact intact.
                EndSwing();
            }
        }

        /// <summary>
        /// Wind-up, then dive until the ground. Returns true once landed (the smash's hitbox then runs from Startup),
        /// false while still in the air. Ends the attack without a hit if it never lands.
        /// </summary>
        bool AdvancePlunge(float deltaTime, in ComboInput input)
        {
            if (Elapsed < _step.Startup)
            {
                Elapsed = Mathf.Min(Elapsed + deltaTime, _step.Startup);
                return false;
            }

            if (input.IsGrounded)
            {
                _plungeLanded = true;
                LandedThisTick = true;

                // Start the smash exactly at the end of the wind-up so its hitbox goes live this tick.
                Elapsed = _step.Startup - deltaTime;
                return true;
            }

            _plungeTime += deltaTime;
            if (_plungeTime >= _config.PlungeMaxTime)
            {
                EndSwing();
            }

            return false;
        }

        /// <summary>
        /// Holds the heavy at the end of its coil while the button is down, raising the charge level; the stick turns
        /// it. Returns true once released (the swing then runs from the start of its Startup).
        /// </summary>
        bool AdvanceCharge(float deltaTime, in ComboInput input)
        {
            if (input.Move.magnitude >= _config.AttackInputDeadzone)
            {
                AttackDirection = input.Move.normalized;
            }

            if (input.HeavyHeld && ChargeTime < _config.ChargeMaxTime)
            {
                ChargeTime += deltaTime;
                int level = LevelFor(ChargeTime);
                if (level > ChargeLevel)
                {
                    ChargeLevel = level;
                    ChargeLevelUpThisTick = true;
                }

                return false;
            }

            // A blade that was struck is full without having been held.
            if (_strikeLunge > 0f && ChargeLevel < LevelFor(ChargeTime))
            {
                ChargeLevel = LevelFor(ChargeTime);
                ChargeLevelUpThisTick = true;
            }

            _charging = false;
            ReleasedThisTick = true;
            return true;
        }

        int LevelFor(float time)
        {
            int level = 0;
            float[] times = _config.ChargeLevelTimes;
            while (times != null && level < times.Length && time >= times[level])
            {
                level++;
            }

            return level;
        }

        float ChargeDamageScale(int level)
        {
            float[] scale = _config.ChargeDamageScale;
            return scale == null || scale.Length == 0 ? 1f : scale[Mathf.Clamp(level, 0, scale.Length - 1)];
        }

        void HandlePress(AttackKind button, in ComboInput input)
        {
            if (!IsAttacking)
            {
                StartFromIdle(button, input);
                return;
            }

            if (_queued != AttackKind.None)
            {
                return;
            }

            if (NoWait)
            {
                if (_charging || IsPlunging)
                {
                    return;
                }

                if (Elapsed < _step.ActiveEnd)
                {
                    _queued = button;
                    return;
                }

                EndSwing();
                StrikeAgain(button, input);
                return;
            }

            if (_dropped)
            {
                TooSoonThisTick = true;
                return;
            }

            if (IsFinalStep)
            {
                // A press made slightly before a finisher or heavy ends is remembered and starts a fresh swing on finish.
                if (_charging)
                {
                    return;
                }

                if (!IsPlunging && Phase == AttackPhase.Recovery && Elapsed >= _step.Total - _config.EarlyPressBuffer)
                {
                    _queued = button;
                }
                else
                {
                    TooSoonThisTick = true;
                }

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
                DroppedThisTick = TooSoonThisTick = true;
            }
        }

        /// <summary>Without a wait there is always one more, in the air too.</summary>
        void StrikeAgain(AttackKind button, in ComboInput input)
        {
            _aerialUsed = _plungeUsed = false;
            StartFromIdle(button, input);
        }

        void StartFromIdle(AttackKind button, in ComboInput input)
        {
            if (input.IsRolling)
            {
                // A press during a roll waits for the cancel point: light → dash slash, heavy → rolling lunge.
                if (_dashPending == AttackKind.None)
                {
                    _dashPending = button == AttackKind.Heavy ? AttackKind.DashHeavy : AttackKind.Dash;
                }

                return;
            }

            if (!input.IsGrounded)
            {
                if (button == AttackKind.Light && !_aerialUsed)
                {
                    _aerialUsed = true;
                    StartAttack(AttackKind.Aerial, _config.Aerial, -1, input);
                }
                else if (button == AttackKind.Heavy && !_plungeUsed)
                {
                    _plungeUsed = true;
                    StartAttack(AttackKind.AerialHeavy, _config.AerialHeavy, -1, input);
                }

                return;
            }

            if (button == AttackKind.Heavy)
            {
                bool outOfRoll = _dashWindowTimer > 0f;
                StartAttack(outOfRoll ? AttackKind.DashHeavy : AttackKind.Heavy, outOfRoll ? _config.DashHeavy : _config.Heavy, -1, input);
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
            _carriedVelocity = kind == AttackKind.Aerial ? input.HorizontalVelocity * _config.AerialMomentumKeep
                : kind == AttackKind.AerialHeavy ? input.HorizontalVelocity * _config.PlungeMomentumKeep
                : Vector2.zero;
            _plungeLanded = false;
            _plungeTime = 0f;
            _charging = kind == AttackKind.Heavy;
            _strikeLunge = 0f;
            ChargeTime = 0f;
            ChargeLevel = 0;
            Kind = kind;
            _step = step;
            StepIndex = stepIndex;
            Elapsed = 0f;
            SwingId++;
            StartedThisTick = true;
            _queued = AttackKind.None;
            _dropped = false;
            _graceTimer = 0f;
            _dashPending = AttackKind.None;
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
            _plungeLanded = false;
            _plungeTime = 0f;
            _charging = false;
            _strikeLunge = 0f;
        }
    }
}
