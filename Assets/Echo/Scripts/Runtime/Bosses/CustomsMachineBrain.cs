using System.Collections.Generic;
using Echo.Enemies;
using UnityEngine;

namespace Echo.Bosses
{
    public enum MachinePhase
    {
        /// <summary>Slumped where it stood, until somebody walks in.</summary>
        Asleep,
        Waking,

        /// <summary>Behind its shield, turning to the nearest player.</summary>
        Guarding,

        /// <summary>Drawing back, shoving, recovering. It faces one way throughout.</summary>
        Bashing,

        /// <summary>Its shield is out of the way.</summary>
        Open,
        Down,
    }

    /// <summary>
    /// The customs machine's timing and decisions, engine-free. It never leaves its spot: it turns its shield to one player,
    /// slower than they can run round it, and shoves whoever stands close in front. It stays on that player while they are
    /// near, so a partner can go round. Ringing the bell on its back, parrying the shove or breaking the shield leaves it
    /// open for a while; then it turns to whoever is nearest.
    /// </summary>
    public sealed class CustomsMachineBrain
    {
        public const float RatchetStepDegrees = 22f;
        public const float RatchetPauseSeconds = 0.18f;
        const float RatchetEngageAngle = 1f;

        readonly CustomsMachineConfig _config;
        readonly float _turnSpeed;
        readonly Vector2 _position;
        readonly Vector2 _homeFacing;
        readonly List<int> _struck = new List<int>();
        bool _landed;
        float _bellRest;
        int _targetId;
        float _ratchetPauseTimer;
        float _ratchetRemaining;
        float _ratchetBurstDuration;
        float _ratchetBurstSpeed;

        /// <param name="turnSpeed">Degrees per second behind the shield.</param>
        public CustomsMachineBrain(CustomsMachineConfig config, float turnSpeed, Vector3 position, Vector3 facing)
        {
            _config = config;
            _turnSpeed = turnSpeed;
            _position = Flat(position);
            _homeFacing = Flat(facing).normalized;
            Reset();
        }

        public MachinePhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>Horizontal direction the shield faces (x, z).</summary>
        public Vector2 Facing { get; private set; }

        /// <summary>How long the current opening lasts (s).</summary>
        public float OpenLength { get; private set; }

        public int Bashes { get; private set; }

        /// <summary>Whom its shield follows; -1 for nobody yet.</summary>
        public int TargetId => _targetId;

        /// <summary>True on the tick a mechanical ratchet-step turn burst begins.</summary>
        public bool RatchetStepStartedThisTick { get; private set; }

        /// <summary>Total ratchet-step turns started since the last reset.</summary>
        public int RatchetSteps { get; private set; }

        /// <summary>Yaw sign (+1 right, -1 left) of the current or most recent ratchet step.</summary>
        public float RatchetDirection { get; private set; }

        /// <summary>True while locked between ratchet steps while turning toward a target.</summary>
        public bool IsRatchetPaused { get; private set; }

        /// <summary>Seconds until the shove lands; 0 when none is coming.</summary>
        public float TimeToBash => Phase == MachinePhase.Bashing && !_landed ? _config.BashHitTime - PhaseTime : 0f;

        public void Reset()
        {
            Enter(MachinePhase.Asleep);
            Facing = _homeFacing;
            OpenLength = 0f;
            Bashes = 0;
            RatchetSteps = 0;
            RatchetStepStartedThisTick = false;
            RatchetDirection = 0f;
            IsRatchetPaused = false;
            _landed = false;
            _bellRest = 0f;
            _targetId = -1;
            _ratchetPauseTimer = 0f;
            _ratchetRemaining = 0f;
        }

        public void Wake()
        {
            if (Phase == MachinePhase.Asleep)
            {
                Enter(MachinePhase.Waking);
            }
        }

        public void Defeat() => Enter(MachinePhase.Down);

        /// <summary>Leaves it open for this long. A bash in progress is dropped.</summary>
        public void Expose(float seconds)
        {
            if (Phase == MachinePhase.Asleep || Phase == MachinePhase.Down)
            {
                return;
            }

            OpenLength = seconds;
            Enter(MachinePhase.Open);
        }

        /// <summary>A blow got past the shield and rang the bell. True if that opens it.</summary>
        public bool RingBell()
        {
            if (Phase == MachinePhase.Open || Phase == MachinePhase.Down || Phase == MachinePhase.Asleep || _bellRest > 0f)
            {
                return false;
            }

            Expose(_config.BellOpenTime);
            _bellRest = _config.BellRest;
            return true;
        }

        /// <summary>Advances by <paramref name="deltaTime"/>; returns the ids of the players its shove catches now.</summary>
        public IReadOnlyList<int> Tick(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _struck.Clear();
            RatchetStepStartedThisTick = false;
            PhaseTime += deltaTime;
            switch (Phase)
            {
                case MachinePhase.Waking:
                    if (PhaseTime >= _config.WakeTime)
                    {
                        Enter(MachinePhase.Guarding);
                    }

                    break;

                case MachinePhase.Guarding:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    if (!Target(players, out Vector2 toPlayer))
                    {
                        _ratchetRemaining = 0f;
                        _ratchetPauseTimer = 0f;
                        IsRatchetPaused = false;
                        break;
                    }

                    TickRatchetTurn(toPlayer, deltaTime);
                    if (PhaseTime >= _config.BashPause && toPlayer.magnitude <= _config.BashRange
                        && Vector2.Angle(Facing, toPlayer) <= _config.BashAim)
                    {
                        _landed = false;
                        Bashes++;
                        Enter(MachinePhase.Bashing);
                    }

                    break;

                case MachinePhase.Bashing:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    if (!_landed && PhaseTime >= _config.BashHitTime)
                    {
                        _landed = true;
                        foreach (BossTarget player in players)
                        {
                            if (player.Alive && InBash(player.Position))
                            {
                                _struck.Add(player.Id);
                            }
                        }
                    }

                    if (PhaseTime >= _config.BashTime)
                    {
                        Enter(MachinePhase.Guarding);
                    }

                    break;

                case MachinePhase.Open:
                    if (PhaseTime >= OpenLength)
                    {
                        _targetId = -1;
                        Enter(MachinePhase.Guarding);
                    }

                    break;
            }

            return _struck;
        }

        /// <summary>Whether someone standing here is caught by a shove the way it faces now.</summary>
        public bool InBash(Vector3 position)
        {
            Vector2 offset = Flat(position) - _position;
            float ahead = Vector2.Dot(offset, Facing);
            float aside = Mathf.Abs(offset.x * Facing.y - offset.y * Facing.x);
            return ahead >= 0f && ahead <= _config.BashReach && aside <= _config.BashHalfWidth;
        }

        /// <summary>The player it is on while they live and are near, or else the nearest. False if nobody is left.</summary>
        bool Target(IReadOnlyList<BossTarget> players, out Vector2 toPlayer)
        {
            toPlayer = Vector2.zero;
            float best = float.MaxValue;
            int nearest = -1;
            foreach (BossTarget player in players)
            {
                Vector2 offset = Flat(player.Position) - _position;
                if (!player.Alive)
                {
                    continue;
                }

                if (player.Id == _targetId && offset.magnitude <= _config.KeepRange)
                {
                    toPlayer = offset;
                    return true;
                }

                if (offset.magnitude < best)
                {
                    best = offset.magnitude;
                    toPlayer = offset;
                    nearest = player.Id;
                }
            }

            _targetId = nearest;
            return nearest >= 0;
        }

        /// <summary>
        /// Mechanical ratchet-step turning: locks in place for <see cref="RatchetPauseSeconds"/>, then clanks
        /// <see cref="RatchetStepDegrees"/> in a short burst whose average rate never exceeds the shield turn speed.
        /// </summary>
        void TickRatchetTurn(Vector2 toPlayer, float deltaTime)
        {
            if (_turnSpeed <= 0f || toPlayer.sqrMagnitude < 1e-6f)
            {
                IsRatchetPaused = false;
                return;
            }

            // Carry overflow across sub-steps so pause + burst cadence stays exact at any frame rate.
            float cycle = RatchetStepDegrees / _turnSpeed;
            _ratchetBurstDuration = Mathf.Max(0.04f, cycle - RatchetPauseSeconds);
            _ratchetBurstSpeed = RatchetStepDegrees / _ratchetBurstDuration;
            float left = Mathf.Max(0f, deltaTime);
            while (left > 1e-6f)
            {
                float angle = Vector2.Angle(Facing, toPlayer);
                if (_ratchetRemaining > 0f)
                {
                    IsRatchetPaused = false;
                    float burstTime = Mathf.Min(left, _ratchetRemaining / _ratchetBurstSpeed);
                    float step = Mathf.Min(_ratchetRemaining, _ratchetBurstSpeed * burstTime);
                    Facing = EnemySenses.TurnToward(Facing, toPlayer, step);
                    _ratchetRemaining -= step;
                    left -= burstTime;
                    if (_ratchetRemaining <= 1e-3f || Vector2.Angle(Facing, toPlayer) <= 0.05f)
                    {
                        _ratchetRemaining = 0f;
                        _ratchetPauseTimer = RatchetPauseSeconds;
                        IsRatchetPaused = true;
                    }

                    continue;
                }

                if (angle < RatchetEngageAngle)
                {
                    IsRatchetPaused = false;
                    _ratchetPauseTimer = Mathf.Min(_ratchetPauseTimer, RatchetPauseSeconds);
                    break;
                }

                if (_ratchetPauseTimer > 0f)
                {
                    IsRatchetPaused = true;
                    float wait = Mathf.Min(left, _ratchetPauseTimer);
                    _ratchetPauseTimer -= wait;
                    left -= wait;
                    if (_ratchetPauseTimer > 1e-5f)
                    {
                        break;
                    }

                    _ratchetPauseTimer = 0f;
                }

                _ratchetRemaining = Mathf.Min(RatchetStepDegrees, angle);
                float cross = Facing.x * toPlayer.y - Facing.y * toPlayer.x;
                RatchetDirection = cross <= 0f ? 1f : -1f;
                RatchetStepStartedThisTick = true;
                RatchetSteps++;
                IsRatchetPaused = false;
            }
        }

        void Enter(MachinePhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
            _ratchetRemaining = 0f;
            _ratchetPauseTimer = phase == MachinePhase.Guarding ? RatchetPauseSeconds : 0f;
            IsRatchetPaused = phase == MachinePhase.Guarding;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    }
}
