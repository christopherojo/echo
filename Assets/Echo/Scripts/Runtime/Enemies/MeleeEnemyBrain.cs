using System;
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
    }

    /// <summary>Engine-independent Lunger behaviour: chase, wait for a turn, telegraphed wind-up, lunge or wide cut, recover.</summary>
    public sealed class MeleeEnemyBrain
    {
        readonly MeleeEnemyConfig _config;
        float _timer;
        MeleeAttack _attack;
        int _attackRepeats;

        const float WaitBand = 0.4f;

        public MeleeEnemyBrain(MeleeEnemyConfig config, Vector2 facing)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Facing = facing.sqrMagnitude > 1e-6f ? facing.normalized : Vector2.up;
            _attack = config.Lunge;
        }

        public MeleeState State { get; private set; } = MeleeState.Idle;
        public bool IsDead => State == MeleeState.Dead;

        /// <summary>The attack it is making, or made last.</summary>
        public MeleeAttackKind Attack { get; private set; } = MeleeAttackKind.Lunge;

        /// <summary>True from the start of a wind-up until the hitbox ends: it holds the turn, and light hits don't stop it.</summary>
        public bool IsAttacking => State == MeleeState.Windup || State == MeleeState.Strike;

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

            switch (State)
            {
                case MeleeState.Dead:
                    return;

                case MeleeState.Stagger:
                    if (_timer >= CurrentStagger)
                    {
                        IsTipped = false;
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
                    Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, turn);
                    if (!senses.MayAttack)
                    {
                        Velocity = WaitVelocity(senses.ToTarget);
                    }
                    else if (senses.ToTarget.magnitude <= _config.AttackRange)
                    {
                        ChooseAttack(senses.ToTarget.magnitude);
                        Enter(MeleeState.Windup);
                    }
                    else
                    {
                        Velocity = senses.ToTarget.normalized * _config.MoveSpeed;
                    }

                    return;

                case MeleeState.Windup:
                    if (senses.HasTarget && _timer < _attack.WindupTime - _attack.WindupLockTime)
                    {
                        Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, turn);
                    }

                    // Gathers itself with a small step back over the first half.
                    Velocity = Facing * -StepSpeed(_config.WindupStepBack, _timer, deltaTime, _attack.WindupTime * 0.5f);
                    if (_timer >= _attack.WindupTime)
                    {
                        Enter(MeleeState.Strike);
                        AttackId++;
                        StrikeLiveThisTick = true;
                        Velocity = Vector2.zero;
                    }

                    return;

                case MeleeState.Strike:
                    StrikeLiveThisTick = true;
                    Velocity = Facing * StepSpeed(_attack.StepDistance, _timer, deltaTime, _attack.StrikeTime);
                    if (_timer >= _attack.StrikeTime)
                    {
                        Enter(MeleeState.Recover);
                    }

                    return;

                case MeleeState.Recover:
                    if (_timer >= _attack.RecoverTime)
                    {
                        Enter(MeleeState.Chase);
                    }

                    return;
            }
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
            if (IsDead || IsTipped)
            {
                return false;
            }

            float opening = State == MeleeState.Recover ? _attack.RecoverTime - _timer
                : State == MeleeState.Stagger ? CurrentStagger - _timer
                : 0f;
            if (interrupts || !_config.ResistLightHits)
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

        /// <summary>Wide cut up close, lunge from further out, but never the same one three times in a row.</summary>
        void ChooseAttack(float distance)
        {
            MeleeAttackKind choice = distance <= _config.CutRange ? MeleeAttackKind.Cut : MeleeAttackKind.Lunge;
            if (choice == Attack && _attackRepeats >= 2)
            {
                choice = choice == MeleeAttackKind.Cut ? MeleeAttackKind.Lunge : MeleeAttackKind.Cut;
            }

            _attackRepeats = choice == Attack ? _attackRepeats + 1 : 1;
            Attack = choice;
            _attack = _config.Attack(choice);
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
