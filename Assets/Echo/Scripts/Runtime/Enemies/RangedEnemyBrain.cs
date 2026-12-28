using System;
using UnityEngine;

namespace Echo.Enemies
{
    public enum RangedState
    {
        Idle,
        Reposition,
        Aim,
        Recover,
        Stagger,
        Dead,
    }

    /// <summary>Engine-independent Spitter behaviour: keep distance, aim with a tell, fire, recover.</summary>
    public sealed class RangedEnemyBrain
    {
        public const float AimTurnMultiplier = 0.35f;
        public const float StationaryTurnMultiplier = 0.45f;

        readonly RangedEnemyConfig _config;
        float _timer;
        float _staggerDuration;
        float _shotTimer;

        public RangedEnemyBrain(RangedEnemyConfig config, Vector2 facing)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Facing = facing.sqrMagnitude > 1e-6f ? facing.normalized : Vector2.up;
            _shotTimer = config.ShotInterval * 0.5f;
        }

        public RangedState State { get; private set; } = RangedState.Idle;
        public bool IsDead => State == RangedState.Dead;
        public Vector2 Facing { get; private set; }
        public Vector2 Velocity { get; private set; }

        /// <summary>The fight is meant to be denser: it walks this many times faster, and its shots follow each other as much sooner. It aims as long as ever.</summary>
        public float Hurry { get; set; } = 1f;

        /// <summary>True while aiming, for the telegraph.</summary>
        public bool IsTelegraphing => State == RangedState.Aim;

        /// <summary>Seconds since it began aiming; 0 otherwise.</summary>
        public float AimElapsed => State == RangedState.Aim ? _timer : 0f;

        /// <summary>True only on the tick it fires; the shot goes along <see cref="Facing"/>.</summary>
        public bool FiredThisTick { get; private set; }

        public void Tick(float deltaTime, in EnemySenses senses)
        {
            FiredThisTick = false;
            Velocity = Vector2.zero;
            if (IsDead)
            {
                return;
            }

            _timer += deltaTime;
            _shotTimer -= deltaTime * Hurry;
            float turn = _config.TurnSpeed * deltaTime;

            switch (State)
            {
                case RangedState.Stagger:
                    if (_timer >= _staggerDuration)
                    {
                        Enter(RangedState.Reposition);
                    }

                    return;

                case RangedState.Idle:
                case RangedState.Reposition:
                    if (!senses.HasTarget)
                    {
                        State = RangedState.Idle;
                        return;
                    }

                    State = RangedState.Reposition;
                    float distance = senses.ToTarget.magnitude;
                    Vector2 toward = senses.ToTarget.normalized;
                    bool stationary = distance >= _config.PreferredMinDistance && distance <= _config.PreferredMaxDistance;
                    Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, turn * (stationary ? StationaryTurnMultiplier : 1f));
                    if (_shotTimer <= 0f && senses.MayAttack && distance <= _config.PreferredMaxDistance)
                    {
                        Enter(RangedState.Aim);
                    }
                    else if (distance < _config.PreferredMinDistance)
                    {
                        Velocity = -toward * (_config.MoveSpeed * Hurry);
                    }
                    else if (distance > _config.PreferredMaxDistance)
                    {
                        Velocity = toward * (_config.MoveSpeed * Hurry);
                    }

                    return;

                case RangedState.Aim:
                    if (senses.HasTarget && _timer < _config.AimTime - _config.AimLockTime)
                    {
                        Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, turn * AimTurnMultiplier);
                    }

                    if (_timer >= _config.AimTime)
                    {
                        FiredThisTick = true;
                        _shotTimer = _config.ShotInterval;
                        Enter(RangedState.Recover);
                    }

                    return;

                case RangedState.Recover:
                    if (_timer >= _config.RecoverTime)
                    {
                        Enter(RangedState.Reposition);
                    }

                    return;
            }
        }

        /// <summary>Interrupts whatever it was doing, including aiming.</summary>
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
                Enter(RangedState.Stagger);
            }
        }

        public void Kill()
        {
            Enter(RangedState.Dead);
        }

        void Enter(RangedState state)
        {
            State = state;
            _timer = 0f;
        }
    }
}
