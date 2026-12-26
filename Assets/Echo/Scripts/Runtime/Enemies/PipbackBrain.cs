using System;
using UnityEngine;

namespace Echo.Enemies
{
    public enum PipState
    {
        Idle,
        Trot,
        Curl,
        Egg,
        Uncurl,

        /// <summary>Up on its spring, its works bare.</summary>
        Ready,
        Leap,

        /// <summary>Its point is in the ground.</summary>
        Stuck,
        Rolling,
        Dizzy,
        Dead,

        /// <summary>Shut and side on, it rocks to and fro to get going.</summary>
        Rock,

        /// <summary>It rolls at somebody of its own accord.</summary>
        Bowl,
    }

    /// <summary>The ways it goes for somebody, in this order over and over.</summary>
    public enum PipAttack
    {
        Leap,
        Roll,

        /// <summary>It comes down on its spring and is off again at once.</summary>
        TwoLeaps,
    }

    /// <summary>What a blow does to it.</summary>
    public enum PipBlow
    {
        /// <summary>It gets through to the works.</summary>
        Hurts,

        /// <summary>It rings on the shell.</summary>
        Rings,

        /// <summary>Nothing gets through, but off it rolls.</summary>
        KnocksAway,
    }

    /// <summary>
    /// Engine-independent Pipback: it trots round its target, curls up when a swing comes near, and leaps point first. Closed, nothing
    /// hurts it, but a heavy blow sends it rolling, and afterwards it is dizzy and open. It rolls at people of its own accord too: then a
    /// parry or a heavy blow sends it back.
    /// </summary>
    public sealed class PipbackBrain
    {
        /// <summary>The share of the leap after which its point is out in front.</summary>
        const float PointOut = 0.25f;

        /// <summary>Closing over an opening it is still bare for this share of the time.</summary>
        const float StillBare = 0.5f;

        /// <summary>It aims to come down a little behind its target, but never leaps less than this (m).</summary>
        const float Beyond = 0.4f, ShortestLeap = 1.8f;

        /// <summary>It never rolls longer than this (s), and turns square to its way this fast (degrees per second).</summary>
        const float LongestRoll = 4f, SquareUp = 1300f;

        const float WaitBand = 0.5f;

        readonly PipbackConfig _config;
        float _rest;
        float _bold;
        float _egg;
        float _leap;
        float _speed;
        bool _wasOpen;
        bool _halted;
        bool _leapsAgain;
        Vector2 _aim;

        public PipbackBrain(PipbackConfig config, Vector2 facing)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Facing = facing.sqrMagnitude > 1e-6f ? facing.normalized : Vector2.up;
            _rest = config.RestTime * 0.5f;
        }

        public PipState State { get; private set; } = PipState.Idle;

        /// <summary>Seconds in this state.</summary>
        public float Time { get; private set; }

        public Vector2 Facing { get; private set; }
        public Vector2 Velocity { get; private set; }

        /// <summary>1 or -1: which way it trots round.</summary>
        public float CircleDirection { get; set; } = 1f;

        /// <summary>How long it lies dizzy this time (s).</summary>
        public float DizzyFor { get; private set; }

        /// <summary>It lies on its back.</summary>
        public bool IsOnItsBack { get; private set; }

        /// <summary>Where it rolls (x, z; m/s).</summary>
        public Vector2 Roll { get; private set; }

        /// <summary>What it does next.</summary>
        public PipAttack Next { get; set; } = PipAttack.Leap;

        /// <summary>How long it gets ready this time (s).</summary>
        public float ReadyFor { get; private set; }

        /// <summary>It holds its turn from the moment it gets ready until it has come down, or rolled out.</summary>
        public bool IsAttacking => State == PipState.Ready || State == PipState.Leap || State == PipState.Rock || State == PipState.Bowl;

        /// <summary>Its point would hurt whoever it meets now.</summary>
        public bool PointIsLive => State == PipState.Leap && Time >= _config.LeapTime * PointOut;

        /// <summary>Increments with every leap, and every time it rolls at somebody.</summary>
        public int LeapId { get; private set; }

        /// <summary>Its shells are apart and the works between them bare.</summary>
        public bool IsOpen => State == PipState.Ready || State == PipState.Leap || State == PipState.Stuck || State == PipState.Dizzy
            || State == PipState.Curl && _wasOpen && Time < _config.CurlTime * StillBare;

        /// <summary>Shut tight.</summary>
        public bool IsShut => !IsOpen && (State == PipState.Curl || State == PipState.Egg || State == PipState.Rolling || State == PipState.Rock || State == PipState.Bowl);

        /// <param name="swingNear">Somebody has just begun to swing close to it.</param>
        public void Tick(float deltaTime, in EnemySenses senses, bool swingNear)
        {
            Velocity = Vector2.zero;
            Time += deltaTime;
            _bold -= deltaTime;
            float turn = _config.TurnSpeed * deltaTime;
            switch (State)
            {
                case PipState.Idle:
                case PipState.Trot:
                    if (swingNear && _bold <= 0f)
                    {
                        CurlUp(_config.EggTime, false);
                        return;
                    }

                    if (!senses.HasTarget)
                    {
                        Be(PipState.Idle);
                        return;
                    }

                    Be(PipState.Trot);
                    _rest -= deltaTime;
                    if (senses.MayAttack && _rest <= 0f)
                    {
                        Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, turn);
                        if (senses.ToTarget.magnitude <= (Next == PipAttack.Roll ? _config.BowlRange : _config.LeapRange))
                        {
                            GoFor(senses.ToTarget);
                            return;
                        }

                        Velocity = Facing * _config.MoveSpeed;
                        return;
                    }

                    // It looks where it goes, so while it waits you see it from the side.
                    Vector2 way = Round(senses.ToTarget);
                    Facing = EnemySenses.TurnToward(Facing, way, turn);
                    Velocity = Facing * (senses.ToTarget.magnitude > _config.WaitDistance + 2f ? _config.MoveSpeed : _config.CircleSpeed);
                    return;

                case PipState.Curl:
                    if (Time >= _config.CurlTime)
                    {
                        Enter(PipState.Egg);
                    }

                    return;

                case PipState.Egg:
                    if (Time >= _egg)
                    {
                        Enter(PipState.Uncurl);
                    }

                    return;

                case PipState.Uncurl:
                    if (Time >= _config.UncurlTime)
                    {
                        _bold = _config.BoldTime;
                        Enter(PipState.Trot);
                    }

                    return;

                case PipState.Ready:
                    if (senses.HasTarget && Time < ReadyFor - _config.ReadyLockTime)
                    {
                        // Off again at once, it whips round to whomever it has just flown past.
                        Facing = EnemySenses.TurnToward(Facing, senses.ToTarget, ReadyFor < _config.ReadyTime ? turn * 2.5f : turn);
                        _leap = Mathf.Clamp(senses.ToTarget.magnitude + Beyond, ShortestLeap, _config.LeapDistance);
                    }

                    if (Time >= ReadyFor)
                    {
                        LeapId++;
                        _halted = false;
                        Enter(PipState.Leap);
                    }

                    return;

                case PipState.Leap:
                    // The last tick covers only what is left.
                    float left = _config.LeapTime - (Time - deltaTime);
                    Velocity = _halted || deltaTime <= 0f ? Vector2.zero : Facing * (_leap / _config.LeapTime * Mathf.Clamp01(left / deltaTime));
                    if (Time >= _config.LeapTime)
                    {
                        bool again = _leapsAgain && !_halted && senses.HasTarget;
                        _leapsAgain = false;
                        ReadyFor = _config.SecondReadyTime;
                        Enter(again ? PipState.Ready : PipState.Stuck);
                    }

                    return;

                case PipState.Rock:
                    if (senses.HasTarget && Time < _config.RockTime - _config.ReadyLockTime)
                    {
                        _aim = senses.ToTarget.sqrMagnitude > 1e-6f ? senses.ToTarget.normalized : _aim;
                        Facing = EnemySenses.TurnToward(Facing, SquareTo(_aim), turn * 2f);
                    }

                    if (Time >= _config.RockTime)
                    {
                        LeapId++;
                        _halted = false;
                        _speed = _config.BowlSpeed;
                        Roll = _aim * _speed;
                        Enter(PipState.Bowl);
                    }

                    return;

                case PipState.Bowl:
                    _speed -= _config.BowlSlowing * deltaTime;
                    if (_halted || _speed <= _config.RollEndSpeed || Time >= LongestRoll)
                    {
                        Reel(_config.BowlDizzyTime, false);
                        return;
                    }

                    RollOn(deltaTime);
                    return;

                case PipState.Stuck:
                    if (Time >= _config.StuckTime)
                    {
                        CurlUp(_config.ShortEggTime, true);
                    }

                    return;

                case PipState.Rolling:
                    _speed -= _config.RollSlowing * deltaTime;
                    if (_speed <= _config.RollEndSpeed || Time >= LongestRoll)
                    {
                        Reel(_config.DizzyTime, false);
                        return;
                    }

                    RollOn(deltaTime);
                    return;

                case PipState.Dizzy:
                    if (Time >= DizzyFor)
                    {
                        CurlUp(_config.ShortEggTime, true);
                    }

                    return;
            }
        }

        void GoFor(Vector2 toTarget)
        {
            _leapsAgain = Next == PipAttack.TwoLeaps;
            bool rolls = Next == PipAttack.Roll;
            Next = Next == PipAttack.TwoLeaps ? PipAttack.Leap : Next + 1;
            ReadyFor = _config.ReadyTime;
            _aim = toTarget.sqrMagnitude > 1e-6f ? toTarget.normalized : Facing;
            Enter(rolls ? PipState.Rock : PipState.Ready);
        }

        void RollOn(float deltaTime)
        {
            Roll = Roll.normalized * _speed;
            Velocity = Roll;
            Facing = EnemySenses.TurnToward(Facing, SquareTo(Roll), SquareUp * deltaTime);
        }

        /// <summary>Of the two ways square to that one, the nearer to where it looks.</summary>
        Vector2 SquareTo(Vector2 way)
        {
            var square = new Vector2(-way.y, way.x);
            return Vector2.Dot(square, Facing) >= 0f ? square : -square;
        }

        /// <summary>A blow arrives, and it answers.</summary>
        /// <param name="way">Horizontal direction the blow travels (x, z).</param>
        /// <param name="plunging">From above: it presses the shell into the ground and sends it nowhere.</param>
        public PipBlow Take(Vector2 way, bool heavy, bool plunging)
        {
            bool sendsOff = heavy && !plunging;
            switch (State)
            {
                case PipState.Dead:
                    return PipBlow.Rings;

                case PipState.Rolling:
                    KnockAway(way, Mathf.Min(_config.TopRollSpeed, Mathf.Max(_speed, _config.RollSpeed) + _config.RollSpeedUp));
                    return PipBlow.KnocksAway;

                case PipState.Ready:
                case PipState.Leap:
                    Reel(_config.FallenOverTime, false);
                    return PipBlow.Hurts;

                case PipState.Idle:
                case PipState.Trot:
                case PipState.Uncurl:
                    if (plunging)
                    {
                        // A blow from above it sees in time, however bold it is.
                        CurlUp(_config.EggTime, false);
                        return PipBlow.Rings;
                    }

                    // It didn't see that one coming.
                    if (sendsOff)
                    {
                        KnockAway(way, _config.RollSpeed);
                    }
                    else
                    {
                        CurlUp(_config.EggTime, false);
                    }

                    return PipBlow.Hurts;

                default:
                    if (IsOpen)
                    {
                        return PipBlow.Hurts;
                    }

                    if (!sendsOff)
                    {
                        return PipBlow.Rings;
                    }

                    KnockAway(way, _config.RollSpeed);
                    return PipBlow.KnocksAway;
            }
        }

        /// <summary>It rolls off that way.</summary>
        public void KnockAway(Vector2 way, float speed)
        {
            if (State == PipState.Dead)
            {
                return;
            }

            _speed = speed;
            Roll = (way.sqrMagnitude > 1e-6f ? way.normalized : Facing) * speed;
            IsOnItsBack = false;
            Enter(PipState.Rolling);
        }

        /// <summary>It rolled into something with that face (x, z), a wall or somebody, and comes off it slower.</summary>
        public void Bounce(Vector2 normal, float share)
        {
            if (State != PipState.Rolling && State != PipState.Bowl || normal.sqrMagnitude < 1e-6f || Vector2.Dot(Roll, normal) >= 0f)
            {
                return;
            }

            _speed *= share;
            Roll = Vector2.Reflect(Roll, normal.normalized).normalized * _speed;
        }

        /// <summary>Its leap, or its own roll, ends here: a drop, or a wall.</summary>
        public void Halt() => _halted = true;

        /// <summary>Struck out of the air by a parry.</summary>
        public void Parried() => Reel(_config.OnItsBackTime, true);

        /// <summary>Its shells spring open, and it can't close them for a while.</summary>
        public void Reel(float time, bool onItsBack)
        {
            if (State != PipState.Dead)
            {
                DizzyFor = time;
                IsOnItsBack = onItsBack;
                Enter(PipState.Dizzy);
            }
        }

        public void Kill() => Enter(PipState.Dead);

        void CurlUp(float egg, bool wasOpen)
        {
            _egg = egg;
            _wasOpen = wasOpen;
            _rest = wasOpen ? _config.RestTime : _rest;
            IsOnItsBack = false;
            Enter(PipState.Curl);
        }

        /// <summary>Round its target, drifting to its own distance.</summary>
        Vector2 Round(Vector2 toTarget)
        {
            Vector2 toward = toTarget.normalized;
            float off = Mathf.Clamp((toTarget.magnitude - _config.WaitDistance) / WaitBand, -1f, 1f);
            return new Vector2(-toward.y, toward.x) * (CircleDirection * (1f - 0.7f * Mathf.Abs(off))) + toward * off;
        }

        /// <summary>Goes over without starting its time again.</summary>
        void Be(PipState state)
        {
            if (State != state)
            {
                Enter(state);
            }
        }

        void Enter(PipState state)
        {
            State = state;
            Time = 0f;
        }
    }
}
