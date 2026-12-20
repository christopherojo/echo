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

    /// <summary>Engine-independent Lunger behaviour: chase, telegraphed wind-up, lunge, recover.</summary>
    public sealed class MeleeEnemyBrain
    {
        readonly MeleeEnemyConfig _config;
        float _timer;
        float _staggerDuration;

        public MeleeEnemyBrain(MeleeEnemyConfig config, Vector2 facing)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Facing = facing.sqrMagnitude > 1e-6f ? facing.normalized : Vector2.up;
        }

        public MeleeState State { get; private set; } = MeleeState.Idle;
        public bool IsDead => State == MeleeState.Dead;

        /// <summary>World-space (x, z) direction it faces.</summary>
        public Vector2 Facing { get; private set; }

        /// <summary>World-space (x, z) velocity it wants this tick (m/s).</summary>
        public Vector2 Velocity { get; private set; }

        /// <summary>True during the wind-up, for the telegraph.</summary>
        public bool IsTelegraphing => State == MeleeState.Windup;

        /// <summary>0 to 1 through the wind-up; 0 otherwise.</summary>
        public float WindupProgress => State == MeleeState.Windup && _config.WindupTime > 0f ? Mathf.Clamp01(_timer / _config.WindupTime) : 0f;

        /// <summary>True on every tick the lunge's hitbox is live.</summary>
        public bool StrikeLiveThisTick { get; private set; }

        /// <summary>Increments with every lunge, so each player is hit at most once per lunge.</summary>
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
                    if (_timer >= _staggerDuration)
                    {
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
                    if (senses.ToTarget.magnitude <= _config.AttackRange)
                    {
                        Enter(MeleeState.Windup);
                    }
                    else
                    {
                        Velocity = senses.ToTarget.normalized * _config.MoveSpeed;
                    }

                    return;

                case MeleeState.Windup:
                    if (senses.HasTarget && _timer < _config.WindupTime - _config.WindupLockTime)
                    {
                        Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, turn);
                    }

                    if (_timer >= _config.WindupTime)
                    {
                        Enter(MeleeState.Strike);
                        AttackId++;
                        StrikeLiveThisTick = true;
                        Velocity = Facing * (_config.StrikeLungeDistance / _config.StrikeTime);
                    }

                    return;

                case MeleeState.Strike:
                    StrikeLiveThisTick = true;
                    Velocity = Facing * (_config.StrikeLungeDistance / _config.StrikeTime);
                    if (_timer >= _config.StrikeTime)
                    {
                        Enter(MeleeState.Recover);
                    }

                    return;

                case MeleeState.Recover:
                    if (_timer >= _config.RecoverTime)
                    {
                        Enter(MeleeState.Chase);
                    }

                    return;
            }
        }

        /// <summary>Interrupts whatever it was doing, including a wind-up or lunge.</summary>
        public void Stagger()
        {
            Stagger(_config.StaggerDuration);
        }

        /// <summary>Interrupts it for <paramref name="duration"/> seconds (longer when its attack was parried).</summary>
        public void Stagger(float duration)
        {
            if (!IsDead)
            {
                _staggerDuration = duration;
                Enter(MeleeState.Stagger);
            }
        }

        public void Kill()
        {
            Enter(MeleeState.Dead);
        }

        void Enter(MeleeState state)
        {
            State = state;
            _timer = 0f;
        }
    }
}
