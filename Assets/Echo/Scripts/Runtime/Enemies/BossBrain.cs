using System;
using Echo.Bosses;
using UnityEngine;

namespace Echo.Enemies
{
    public enum BossState
    {
        Idle,
        Chase,
        SweepWindup,
        Sweep,
        SlamWindup,
        SlamLeap,
        ChargeWindup,
        Charge,
        Recover,
        Stunned,
        Dead,
    }

    /// <summary>
    /// Engine-independent Bulwark behaviour. Picks a sweep when close, otherwise alternates a leaping slam and a charge.
    /// Absorbs hits with poise; when poise breaks, or a charge hits a wall, it is stunned.
    /// </summary>
    public sealed class BossBrain
    {
        public const float WindupTurnMultiplier = 0.35f;
        public const float SlamLockTime = 0.18f;

        readonly BossConfig _config;
        float _timer;
        float _recoverTime;
        float _poiseRegenTimer;
        float _chargeTravelled;
        bool _slamNext = true;
        bool _summoned;

        public BossBrain(BossConfig config, Vector2 facing)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Facing = facing.sqrMagnitude > 1e-6f ? facing.normalized : Vector2.up;
            Poise = config.Poise;
        }

        public BossState State { get; private set; } = BossState.Idle;
        public bool IsDead => State == BossState.Dead;
        public bool IsStunned => State == BossState.Stunned;
        public bool IsPhaseTwo { get; private set; }
        public float Poise { get; private set; }
        public Vector2 Facing { get; private set; }
        public Vector2 Velocity { get; private set; }

        /// <summary>Increments with every attack, so each player is hit at most once per attack.</summary>
        public int AttackId { get; private set; }

        public bool SweepLiveThisTick { get; private set; }
        public bool ChargeLiveThisTick { get; private set; }

        /// <summary>True on the tick the slam leap starts; <see cref="SlamOffset"/> is where it will land.</summary>
        public bool LeapStartedThisTick { get; private set; }

        /// <summary>True on the tick the slam lands.</summary>
        public bool SlamLandedThisTick { get; private set; }

        /// <summary>World-space (x, z) offset from the take-off point to the landing point.</summary>
        public Vector2 SlamOffset { get; private set; }

        /// <summary>0 to 1 through the leap; 0 when not leaping.</summary>
        public float LeapProgress => State == BossState.SlamLeap ? Mathf.Clamp01(_timer / _config.SlamLeapTime) : 0f;

        /// <summary>True on the tick it should summon helpers (once, when phase two starts).</summary>
        public bool SummonThisTick { get; private set; }

        public bool IsTelegraphing => State == BossState.SweepWindup || State == BossState.SlamWindup || State == BossState.ChargeWindup;

        /// <summary>0 to 1 through the current wind-up; 0 otherwise.</summary>
        public float WindupProgress => IsTelegraphing && CurrentWindup > 0f ? Mathf.Clamp01(_timer / CurrentWindup) : 0f;

        /// <summary>How long the current recovery or stun lasts (s).</summary>
        public float RecoverTime => _recoverTime;

        float WindupScale => IsPhaseTwo ? _config.PhaseTwoWindupMultiplier : 1f;

        /// <summary>Length of the current wind-up (s), shorter in phase two; 0 outside a wind-up.</summary>
        public float CurrentWindup
        {
            get
            {
                switch (State)
                {
                    case BossState.SweepWindup: return _config.SweepWindup * WindupScale;
                    case BossState.SlamWindup: return _config.SlamWindup * WindupScale;
                    case BossState.ChargeWindup: return _config.ChargeWindup * WindupScale;
                    default: return 0f;
                }
            }
        }

        public void Tick(float deltaTime, in EnemySenses senses, float healthFraction)
        {
            SweepLiveThisTick = false;
            ChargeLiveThisTick = false;
            LeapStartedThisTick = false;
            SlamLandedThisTick = false;
            SummonThisTick = false;
            Velocity = Vector2.zero;
            if (IsDead)
            {
                return;
            }

            if (!IsPhaseTwo && healthFraction <= _config.PhaseTwoHealthFraction)
            {
                IsPhaseTwo = true;
                if (!_summoned && _config.PhaseTwoSummons > 0)
                {
                    _summoned = true;
                    SummonThisTick = true;
                }
            }

            _timer += deltaTime;
            RegeneratePoise(deltaTime);
            float turn = _config.TurnSpeed * deltaTime;

            switch (State)
            {
                case BossState.Stunned:
                    if (_timer >= _recoverTime)
                    {
                        Poise = _config.Poise;
                        Enter(BossState.Chase);
                    }

                    break;

                case BossState.Idle:
                case BossState.Chase:
                    if (!senses.HasTarget)
                    {
                        State = BossState.Idle;
                        break;
                    }

                    State = BossState.Chase;
                    Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, turn);
                    if (_timer < BossNumbers.Rest(_config.AttackPause) && senses.ToTarget.magnitude > _config.SweepRange)
                    {
                        Velocity = senses.ToTarget.normalized * _config.MoveSpeed;
                    }
                    else
                    {
                        ChooseAttack(senses);
                    }

                    break;

                case BossState.SweepWindup:
                    TrackDuringWindup(senses, turn * WindupTurnMultiplier, 0.3f);
                    if (_timer >= CurrentWindup)
                    {
                        AttackId++;
                        Enter(BossState.Sweep);
                        SweepLiveThisTick = true;
                    }

                    break;

                case BossState.Sweep:
                    SweepLiveThisTick = true;
                    if (_timer >= _config.SweepActive)
                    {
                        StartRecover(_config.SweepRecover);
                    }

                    break;

                case BossState.SlamWindup:
                    TrackDuringWindup(senses, turn * WindupTurnMultiplier, SlamLockTime);
                    if (_timer >= CurrentWindup)
                    {
                        Vector2 offset = senses.HasTarget ? senses.ToTarget : Facing * _config.SlamMaxDistance * 0.5f;
                        SlamOffset = Vector2.ClampMagnitude(offset, _config.SlamMaxDistance);
                        AttackId++;
                        Enter(BossState.SlamLeap);
                        LeapStartedThisTick = true;
                    }

                    break;

                case BossState.SlamLeap:
                    Velocity = SlamOffset / _config.SlamLeapTime;
                    if (_timer >= _config.SlamLeapTime)
                    {
                        SlamLandedThisTick = true;
                        StartRecover(_config.SlamRecover);
                    }

                    break;

                case BossState.ChargeWindup:
                    TrackDuringWindup(senses, turn * WindupTurnMultiplier, _config.ChargeLockTime);
                    if (_timer >= CurrentWindup)
                    {
                        AttackId++;
                        _chargeTravelled = 0f;
                        Enter(BossState.Charge);
                    }

                    break;

                case BossState.Charge:
                    ChargeLiveThisTick = true;
                    Velocity = Facing * _config.ChargeSpeed;
                    _chargeTravelled += _config.ChargeSpeed * deltaTime;
                    if (_chargeTravelled >= _config.ChargeDistance)
                    {
                        StartRecover(_config.ChargeRecover);
                    }

                    break;

                case BossState.Recover:
                    if (_timer >= _recoverTime)
                    {
                        Enter(BossState.Chase);
                    }

                    break;
            }
        }

        /// <summary>Applies poise damage from a sword hit. Returns true if this broke its guard (it is now stunned).</summary>
        public bool TakePoiseDamage(float amount)
        {
            if (IsDead || IsStunned || amount <= 0f)
            {
                return false;
            }

            _poiseRegenTimer = _config.PoiseRegenDelay;
            Poise = Mathf.Max(0f, Poise - amount);
            if (Poise > 0f)
            {
                return false;
            }

            Stun(_config.StaggerDuration);
            return true;
        }

        /// <summary>Call when a charge runs into a wall or obstacle.</summary>
        public void ChargeBlocked()
        {
            if (State == BossState.Charge)
            {
                Stun(_config.WallStunTime);
            }
        }

        public void Kill()
        {
            Enter(BossState.Dead);
        }

        void ChooseAttack(in EnemySenses senses)
        {
            float distance = senses.ToTarget.magnitude;
            if (distance <= _config.SweepRange)
            {
                Enter(BossState.SweepWindup);
                return;
            }

            bool slam = _slamNext || distance < _config.ChargeMinDistance;
            if (slam && distance > _config.SlamMaxDistance + _config.SweepRange)
            {
                // Too far to land near the target: close in first (or charge if allowed).
                slam = false;
            }

            if (slam)
            {
                _slamNext = false;
                Enter(BossState.SlamWindup);
            }
            else
            {
                _slamNext = true;
                Enter(BossState.ChargeWindup);
            }
        }

        void TrackDuringWindup(in EnemySenses senses, float turn, float lockTime)
        {
            if (senses.HasTarget && _timer < CurrentWindup - lockTime * WindupScale)
            {
                Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, turn);
            }
        }

        void RegeneratePoise(float deltaTime)
        {
            if (IsStunned)
            {
                return;
            }

            if (_poiseRegenTimer > 0f)
            {
                _poiseRegenTimer -= deltaTime;
                return;
            }

            Poise = Mathf.Min(_config.Poise, Poise + _config.PoiseRegenRate * deltaTime);
        }

        void Stun(float duration)
        {
            _recoverTime = duration;
            Enter(BossState.Stunned);
        }

        void StartRecover(float duration)
        {
            _recoverTime = duration;
            Enter(BossState.Recover);
        }

        void Enter(BossState state)
        {
            State = state;
            _timer = 0f;
        }
    }
}
