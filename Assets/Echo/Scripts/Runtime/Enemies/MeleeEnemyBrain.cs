using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.Enemies
{
    public enum MeleeState
    {
        Idle,
        Chase,
        Windup,
        Strike,
        Recover,
        Stagger,
        Dead,

        /// <summary>Braced under a blow it has caught on its weapon.</summary>
        Catch,

        /// <summary>Running along under the ground.</summary>
        Under,
    }

    /// <summary>Engine-independent Lunger behaviour: chase, wait for a turn, telegraphed wind-up, lunge or wide cut, recover.</summary>
    public sealed class MeleeEnemyBrain
    {
        public const float WindupTurnMultiplier = 0.35f;
        public const float StationaryTurnMultiplier = 0.45f;
        const float CatchTurnEaseTime = 0.35f;

        /// <summary>It begins to wind up only with them this far off its front, or less (degrees).</summary>
        const float FacesWithin = 45f;

        readonly MeleeEnemyConfig _config;
        float _timer;
        float _catchEaseTimer;
        MeleeAttack _attack;
        int _attackRepeats;
        float _rest;
        bool _slides;
        int _runs;

        const float WaitBand = 0.4f;
        bool _hasSomebody;

        /// <summary>Underground, it stops this far from whoever it is after (m).</summary>
        const float Beside = 0.95f;
        bool _heaves;

        /// <summary>The share of a recovery in which it slides on or steps back.</summary>
        const float SlideShare = 0.5f;

        public MeleeEnemyBrain(MeleeEnemyConfig config, Vector2 facing)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Facing = facing.sqrMagnitude > 1e-6f ? facing.normalized : Vector2.up;
            _attack = config.Lunge;
            _rest = config.RestTime * 0.5f;
        }

        public MeleeState State { get; private set; } = MeleeState.Idle;
        public bool IsDead => State == MeleeState.Dead;

        /// <summary>The attack it is making, or made last.</summary>
        public MeleeAttackKind Attack { get; private set; } = MeleeAttackKind.Lunge;

        /// <summary>True from the start of a wind-up until the hitbox ends: it holds the turn, and light hits don't stop it.</summary>
        public bool IsAttacking => State == MeleeState.Windup || State == MeleeState.Strike || State == MeleeState.Under;

        /// <summary>It is under the ground, and nothing reaches it.</summary>
        public bool IsUnder => State == MeleeState.Under;

        /// <summary>The ground heaves where it is about to come up.</summary>
        public bool IsHeaving => IsUnder && _heaves;

        /// <summary>A bell has stirred it up: this many times its walking speed, and it rests as much less.</summary>
        public float Haste { get; set; } = 1f;

        /// <summary>The fight is meant to be denser: it walks this many times faster and rests as much less. What it winds up takes as long as ever.</summary>
        public float Hurry { get; set; } = 1f;

        /// <summary>None of the others is left to ring for.</summary>
        public bool IsAlone { get; set; }

        /// <summary>It is running at you with its horns down.</summary>
        public bool IsCharging => State == MeleeState.Strike && _config.Charges && Attack == MeleeAttackKind.Lunge;

        /// <summary>What it holds is flying out on its chain.</summary>
        public bool IsCasting => State == MeleeState.Strike && _config.Casts && Attack == MeleeAttackKind.Lunge;

        /// <summary>0 to 1 through the time the hitbox is live; 0 otherwise.</summary>
        public float StrikeProgress => State == MeleeState.Strike ? Mathf.Clamp01(_timer / _attack.StrikeTime) : 0f;

        /// <summary>How long the current wind-up is, or the last one was (s).</summary>
        public float CurrentWindup => _attack.WindupTime;

        /// <summary>This is the quick cut for somebody its hook has pulled in.</summary>
        public bool IsFollowingUp { get; private set; }

        /// <summary>It may run this many times more in a row than its config says.</summary>
        public int ExtraRuns { get; set; }

        /// <summary>Its charge ended against something solid.</summary>
        public bool IsDazed { get; private set; }

        /// <summary>How long the current stagger lasts in all (s).</summary>
        public float CurrentStagger { get; private set; }

        /// <summary>It has a shell and lies on its back.</summary>
        public bool IsTipped { get; private set; }

        /// <summary>Seconds of the current stagger that have passed, and that are left.</summary>
        public float StaggerTime => State == MeleeState.Stagger ? _timer : 0f;
        public float StaggerLeft => State == MeleeState.Stagger ? Mathf.Max(0f, CurrentStagger - _timer) : 0f;

        /// <summary>1 or -1: which way it circles while waiting.</summary>
        public float CircleDirection { get; set; } = 1f;

        /// <summary>World-space (x, z) direction it faces.</summary>
        public Vector2 Facing { get; private set; }

        /// <summary>World-space (x, z) velocity it wants this tick (m/s).</summary>
        public Vector2 Velocity { get; private set; }

        /// <summary>True during the wind-up, for the telegraph.</summary>
        public bool IsTelegraphing => State == MeleeState.Windup;

        /// <summary>0 to 1 through the wind-up; 0 otherwise.</summary>
        public float WindupProgress => State == MeleeState.Windup && _attack.WindupTime > 0f ? Mathf.Clamp01(_timer / _attack.WindupTime) : 0f;

        /// <summary>True on every tick the attack's hitbox is live.</summary>
        public bool StrikeLiveThisTick { get; private set; }

        /// <summary>Increments with every attack, so each player is hit at most once per attack.</summary>
        public int AttackId { get; private set; }

        public void Tick(float deltaTime, in EnemySenses senses)
        {
            StrikeLiveThisTick = false;
            Velocity = Vector2.zero;
            _timer += deltaTime;
            float turn = _config.TurnSpeed * deltaTime;
            if (_catchEaseTimer > 0f && State != MeleeState.Catch)
            {
                _catchEaseTimer = Mathf.Max(0f, _catchEaseTimer - deltaTime);
                float ease = 1f - _catchEaseTimer / CatchTurnEaseTime;
                turn *= Mathf.Lerp(0.15f, 1f, Mathf.SmoothStep(0f, 1f, ease));
            }

            switch (State)
            {
                case MeleeState.Dead:
                    return;

                case MeleeState.Stagger:
                    if (_timer >= CurrentStagger)
                    {
                        IsTipped = false;
                        IsDazed = false;
                        Enter(MeleeState.Chase);
                    }

                    return;

                case MeleeState.Idle:
                case MeleeState.Chase:
                    if (!senses.HasTarget)
                    {
                        State = MeleeState.Idle;
                        return;
                    }

                    State = MeleeState.Chase;
                    _rest -= deltaTime * (Haste > 1f ? Haste * 2f : 1f) * Hurry;
                    // Someone inside its cut's range is dealt with at once, rested or not.
                    float distance = senses.ToTarget.magnitude;
                    bool waits = !senses.MayAttack || _rest > 0f && !InCut(distance);
                    if (_config.Digs)
                    {
                        // Rooted: it turns gently, and strikes at whatever is in reach of it, above the ground or under it.
                        Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, turn * StationaryTurnMultiplier);
                        if (!waits && distance <= _config.AttackRange)
                        {
                            ChooseAttack(distance);
                            Enter(MeleeState.Windup);
                        }

                        return;
                    }

                    if (_config.Tolls && IsAlone)
                    {
                        waits = false;
                    }

                    if (waits && _config.Charges)
                    {
                        Facing = EnemySenses.TurnToward(Facing, Roam(senses.ToTarget), turn);
                        Velocity = Facing * _config.CircleSpeed;
                        return;
                    }

                    float chaseTurn = waits ? turn * StationaryTurnMultiplier : turn;
                    Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, chaseTurn);
                    if (waits)
                    {
                        Velocity = WaitVelocity(senses.ToTarget);
                    }
                    else if (distance <= (_config.Tolls && IsAlone ? _config.CutRange : _config.AttackRange))
                    {
                        // It hardly turns once it winds up, so it comes round to them first: else it would strike past somebody who stands still.
                        if (_config.Drops || distance < 0.5f || Vector2.Angle(Facing, senses.ToTarget) <= FacesWithin)
                        {
                            ChooseAttack(distance);
                            Enter(MeleeState.Windup);
                        }
                    }
                    else
                    {
                        Velocity = senses.ToTarget.normalized * _config.MoveSpeed;
                    }

                    Velocity *= Haste * Hurry;
                    return;

                case MeleeState.Windup:
                    if (senses.HasTarget && _timer < _attack.WindupTime - _attack.WindupLockTime)
                    {
                        Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, turn * Mathf.Min(WindupTurnMultiplier, _config.WindupTurn));
                    }

                    // Gathers itself with a small step back over the first half.
                    Velocity = Facing * -StepSpeed(_config.WindupStepBack, _timer, deltaTime, _attack.WindupTime * 0.5f);
                    if (_config.Drops)
                    {
                        // It stays over them until the last moment.
                        bool follows = senses.HasTarget && _timer < _attack.WindupTime - _attack.WindupLockTime && deltaTime > 0f;
                        Velocity = follows ? Vector2.ClampMagnitude(senses.ToTarget / deltaTime, _config.MoveSpeed * Haste) : Vector2.zero;
                    }

                    if (_timer >= _attack.WindupTime)
                    {
                        Velocity = Vector2.zero;
                        if (_config.Digs && Attack == MeleeAttackKind.Lunge)
                        {
                            _heaves = false;
                            Enter(MeleeState.Under);
                            return;
                        }

                        Hit();
                    }

                    return;

                case MeleeState.Under:
                    if (_heaves)
                    {
                        if (_timer >= _config.HeaveTime)
                        {
                            Hit();
                        }

                        return;
                    }

                    if (!senses.HasTarget || senses.ToTarget.magnitude <= Beside || _timer >= _config.DigTime)
                    {
                        _heaves = true;
                        _timer = 0f;
                        return;
                    }

                    Facing = senses.ToTarget.normalized;
                    Velocity = Vector2.ClampMagnitude(senses.ToTarget / Mathf.Max(deltaTime, 1e-4f), _config.DigSpeed * Haste);
                    return;

                case MeleeState.Strike:
                    StrikeLiveThisTick = true;
                    Velocity = IsCasting ? Vector2.zero
                        : Facing * (IsCharging ? RunSpeed(deltaTime) : StepSpeed(_attack.StepDistance, _timer, deltaTime, _attack.StrikeTime));
                    if (_timer >= _attack.StrikeTime)
                    {
                        if (_hasSomebody)
                        {
                            FollowUp();
                            return;
                        }

                        if (IsCharging && senses.HasTarget && _runs < _config.ChargeRuns + ExtraRuns)
                        {
                            _runs++;
                            _attack.WindupTime = _config.NextRunWindupTime;
                            _attack.WindupLockTime = Mathf.Min(_attack.WindupLockTime, _config.NextRunWindupTime * 0.5f);
                            Enter(MeleeState.Windup);
                            return;
                        }

                        _slides = true;
                        Enter(MeleeState.Recover);
                    }

                    return;

                case MeleeState.Recover:
                    Velocity = _slides ? Facing * StepSpeed(_attack.RecoverStep, _timer, deltaTime, _attack.RecoverTime * SlideShare) : Vector2.zero;
                    if (_timer >= _attack.RecoverTime)
                    {
                        Enter(MeleeState.Chase);
                    }

                    return;

                case MeleeState.Catch:
                    if (_timer >= _config.CatchTime)
                    {
                        _catchEaseTimer = CatchTurnEaseTime;
                        Enter(MeleeState.Chase);
                    }

                    return;
            }
        }

        /// <summary>Its hook has hold of somebody: they get its cut as soon as they are there.</summary>
        public void Hooked() => _hasSomebody = State == MeleeState.Strike && _config.FollowUpTime > 0f;

        void FollowUp()
        {
            _hasSomebody = false;
            IsFollowingUp = true;
            Attack = MeleeAttackKind.Cut;
            _attackRepeats = 1;
            _attack = _config.Cut;
            _attack.WindupTime = _config.FollowUpTime;
            _attack.WindupLockTime = Mathf.Min(_attack.WindupLockTime, _config.FollowUpTime * 0.5f);
            Enter(MeleeState.Windup);
        }

        /// <summary>The blow starts, whatever led up to it.</summary>
        void Hit()
        {
            Enter(MeleeState.Strike);
            AttackId++;
            StrikeLiveThisTick = true;
        }

        /// <summary>The even speed of a charge; its last tick covers only what is left of the distance.</summary>
        float RunSpeed(float deltaTime)
        {
            float left = _attack.StrikeTime - (_timer - deltaTime);
            return deltaTime <= 0f ? 0f : _attack.StepDistance / _attack.StrikeTime * Mathf.Clamp01(left / deltaTime);
        }

        /// <summary>
        /// Speed this tick of a step that bursts off the mark and slows into its end, covering exactly
        /// <paramref name="distance"/> over <paramref name="duration"/> whatever the frame rate.
        /// </summary>
        static float StepSpeed(float distance, float elapsed, float deltaTime, float duration)
        {
            if (deltaTime <= 0f || duration <= 0f)
            {
                return 0f;
            }

            return distance * (StepProgress(elapsed / duration) - StepProgress((elapsed - deltaTime) / duration)) / deltaTime;
        }

        static float StepProgress(float t)
        {
            float left = 1f - Mathf.Clamp01(t);
            return 1f - left * left * left;
        }

        /// <summary>
        /// A sword hit. One that <paramref name="interrupts"/> (heavy or combo finisher) always staggers it. A light hit
        /// can't stop an attack; otherwise it only makes it flinch briefly. No hit ever shortens an opening it is already in.
        /// </summary>
        /// <returns>True if the hit staggered it or made it flinch.</returns>
        public bool TakeHit(bool interrupts)
        {
            if (IsDead || IsTipped || IsUnder)
            {
                return false;
            }

            if (IsDazed)
            {
                // Already as open as it gets; a blow neither lengthens nor shortens it.
                return interrupts;
            }

            float opening = State == MeleeState.Recover ? _attack.RecoverTime - _timer
                : State == MeleeState.Stagger ? CurrentStagger - _timer
                : 0f;
            // One that is just digging itself in can be cut loose.
            bool digsIn = _config.Digs && State == MeleeState.Windup && Attack == MeleeAttackKind.Lunge;
            if (interrupts || digsIn || !_config.ResistLightHits)
            {
                Stagger(Mathf.Max(_config.StaggerDuration, opening));
                return true;
            }

            if (IsAttacking || opening > _config.LightFlinchDuration)
            {
                return false;
            }

            Stagger(_config.LightFlinchDuration);
            return true;
        }

        /// <summary>Interrupts it for <paramref name="duration"/> seconds (longer when its attack was parried).</summary>
        public void Stagger(float duration)
        {
            if (!IsDead && !IsTipped)
            {
                CurrentStagger = duration;
                Enter(MeleeState.Stagger);
            }
        }

        /// <summary>Its charge ran into something solid: a long opening.</summary>
        public void ChargeBlocked()
        {
            if (IsCharging)
            {
                IsDazed = true;
                CurrentStagger = _config.WallDazeTime;
                Enter(MeleeState.Stagger);
            }
        }

        /// <summary>It stops where it is: a charge that has struck someone, or anything that would take it over a drop.</summary>
        public void StopShort()
        {
            _slides = false;
            if (IsUnder && !_heaves)
            {
                _heaves = true;
                _timer = 0f;
            }

            if (IsCharging)
            {
                Enter(MeleeState.Recover);
            }
        }

        /// <summary>Whether a blow from there ends on its lowered horns or its raised weapon, and does nothing.</summary>
        /// <param name="blow">Horizontal direction the blow travels (x, z).</param>
        /// <param name="plunging">A smash from the air.</param>
        public bool Stops(Vector2 blow, bool plunging)
        {
            bool ready = State == MeleeState.Idle || State == MeleeState.Chase || State == MeleeState.Windup || State == MeleeState.Catch;
            return (IsCharging || plunging && ready && _config.CatchTime > 0f) && FacingGuard.Stops(Facing, blow, _config.GuardCover);
        }

        /// <summary>It takes a smash on its weapon, drops whatever it was winding up, and may strike back straight after.</summary>
        public void Catch()
        {
            _rest = 0f;
            Enter(MeleeState.Catch);
        }

        /// <summary>Throws a shelled one onto its back, whatever it was doing. Not while it already lies there.</summary>
        public void Tip()
        {
            if (!IsDead && !IsTipped)
            {
                IsTipped = true;
                CurrentStagger = _config.TippedTime;
                Enter(MeleeState.Stagger);
            }
        }

        public void Kill()
        {
            Enter(MeleeState.Dead);
        }

        /// <summary>It has a cut, and somebody is near enough for it.</summary>
        bool InCut(float distance) => _config.CutRange > 0f && distance <= _config.CutRange;

        /// <summary>Wide cut up close, lunge from further out, but never the same one too often in a row.</summary>
        void ChooseAttack(float distance)
        {
            MeleeAttackKind choice = InCut(distance) ? MeleeAttackKind.Cut : MeleeAttackKind.Lunge;
            // One that stands rooted can't bring its cut to somebody further off.
            bool may = !_config.Digs || choice == MeleeAttackKind.Cut;
            if (may && choice == Attack && _config.SameAttackLimit > 0 && _attackRepeats >= _config.SameAttackLimit)
            {
                choice = choice == MeleeAttackKind.Cut ? MeleeAttackKind.Lunge : MeleeAttackKind.Cut;
            }

            _attackRepeats = choice == Attack ? _attackRepeats + 1 : 1;
            Attack = choice;
            _attack = _config.Attack(choice);
            _runs = 1;
            _hasSomebody = IsFollowingUp = false;
            _rest = _config.RestTime;
        }

        /// <summary>The way an animal goes that keeps its eye on you: round you, drifting to its waiting distance.</summary>
        Vector2 Roam(Vector2 toTarget)
        {
            Vector2 toward = toTarget.normalized;
            float off = Mathf.Clamp(toTarget.magnitude - _config.WaitDistance, -1f, 1f);
            return new Vector2(-toward.y, toward.x) * (CircleDirection * (1f - 0.7f * Mathf.Abs(off))) + toward * off;
        }

        /// <summary>Closes to the waiting distance, backs off if too close, and circles there.</summary>
        Vector2 WaitVelocity(Vector2 toTarget)
        {
            float distance = toTarget.magnitude;
            Vector2 toward = toTarget.normalized;
            if (distance > _config.WaitDistance + WaitBand)
            {
                return toward * _config.MoveSpeed;
            }

            if (distance < _config.WaitDistance - WaitBand)
            {
                return -toward * _config.CircleSpeed;
            }

            return new Vector2(-toward.y, toward.x) * (CircleDirection * _config.CircleSpeed);
        }

        void Enter(MeleeState state)
        {
            State = state;
            _timer = 0f;
        }
    }
}
