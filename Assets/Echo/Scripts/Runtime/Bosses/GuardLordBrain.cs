using System.Collections.Generic;
using Echo.Enemies;
using UnityEngine;

namespace Echo.Bosses
{
    public enum LordPhase
    {
        /// <summary>Waiting in the middle of her court.</summary>
        Waiting,

        /// <summary>Hook up, turning to the next player.</summary>
        Guard,
        Thrust,
        Sweep,

        /// <summary>Behind the tide ward: nothing hurts her.</summary>
        Ward,

        /// <summary>Reeling: she can do nothing.</summary>
        Open,

        /// <summary>The hook is on the stones. It is over.</summary>
        Disarmed,
    }

    /// <summary>
    /// The Guard-lord's timing and decisions, engine-free. She holds the middle of the court and turns to one player after
    /// another. Near players get the low sweep, further ones the thrust. She commits to a facing and is slow after each. Once half her
    /// resolve is gone she raises the ward, and again every few attacks. The two court bells break it; left alone, it ends.
    /// </summary>
    public sealed class GuardLordBrain
    {
        readonly GuardLordConfig _config;
        readonly Vector2 _position;
        readonly Vector2 _homeFacing;
        readonly float _floor;
        readonly List<int> _struck = new List<int>();
        readonly HashSet<int> _struckThisAttack = new HashSet<int>();
        int _targetId;
        int _cursor;
        int _sameInARow;
        LordPhase _lastAttack;
        int _attacksUntilWard;

        public GuardLordBrain(GuardLordConfig config, Vector3 position, Vector3 facing)
        {
            _config = config;
            _position = Flat(position);
            _floor = position.y;
            _homeFacing = Flat(facing).normalized;
            Reset();
        }

        public LordPhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>Horizontal direction she faces (x, z).</summary>
        public Vector2 Facing { get; private set; }

        /// <summary>How long the current opening lasts (s).</summary>
        public float OpenLength { get; private set; }

        /// <summary>Set by the owner from her resolve.</summary>
        public float ResolveLeft { get; set; }

        public int Thrusts { get; private set; }
        public int Sweeps { get; private set; }
        public int Wards { get; private set; }

        /// <summary>Whom she is turning to or attacking; -1 for nobody.</summary>
        public int TargetId => _targetId;

        /// <summary>Seconds until the thrust lands; 0 when none is coming.</summary>
        public float TimeToThrust => Phase == LordPhase.Thrust ? Mathf.Max(0f, _config.ThrustFrom - PhaseTime) : 0f;

        /// <summary>An attack is on its way but has not landed yet.</summary>
        public bool Warning => Phase == LordPhase.Thrust && PhaseTime < _config.ThrustTo
            || Phase == LordPhase.Sweep && PhaseTime < _config.SweepFrom + _config.SweepLength;

        /// <summary>The hook is moving fast enough to hurt.</summary>
        public bool Striking => Phase == LordPhase.Thrust && PhaseTime >= _config.ThrustLock && PhaseTime <= _config.ThrustTo
            || Phase == LordPhase.Sweep && PhaseTime >= _config.SweepFrom && PhaseTime <= _config.SweepFrom + _config.SweepLength;

        public void Reset()
        {
            Enter(LordPhase.Waiting);
            Facing = _homeFacing;
            ResolveLeft = 1f;
            OpenLength = 0f;
            Thrusts = Sweeps = Wards = 0;
            _targetId = -1;
            _cursor = 0;
            _sameInARow = 0;
            _lastAttack = LordPhase.Waiting;
            _attacksUntilWard = 0;
            _struckThisAttack.Clear();
        }

        public void Begin()
        {
            if (Phase == LordPhase.Waiting)
            {
                Enter(LordPhase.Guard);
            }
        }

        public void Disarm() => Enter(LordPhase.Disarmed);

        /// <summary>Her thrust was parried.</summary>
        public void Parried()
        {
            if (Phase == LordPhase.Thrust)
            {
                Expose(_config.ParryOpenTime);
            }
        }

        /// <summary>Both court bells sound together. True if that broke the ward.</summary>
        public bool RingBells()
        {
            if (Phase != LordPhase.Ward)
            {
                return false;
            }

            Expose(_config.BellOpenTime);
            return true;
        }

        void Expose(float seconds)
        {
            OpenLength = seconds;
            Enter(LordPhase.Open);
        }

        /// <summary>Advances by <paramref name="deltaTime"/>; returns the ids of the players her hook catches now, each once per attack.</summary>
        public IReadOnlyList<int> Tick(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _struck.Clear();
            float before = PhaseTime;
            PhaseTime += deltaTime;
            switch (Phase)
            {
                case LordPhase.Guard:
                    Guard(deltaTime, players);
                    break;

                case LordPhase.Thrust:
                    if (PhaseTime < _config.ThrustLock && Find(players, _targetId, out Vector2 toTarget))
                    {
                        Facing = EnemySenses.TurnToward(Facing, toTarget, _config.ThrustTurnSpeed * deltaTime);
                    }

                    if (PhaseTime >= _config.ThrustFrom && before <= _config.ThrustTo)
                    {
                        Catch(players, InThrust);
                    }

                    End(_config.ThrustTime);
                    break;

                case LordPhase.Sweep:
                    float from = SweepAngle(before);
                    float to = SweepAngle(PhaseTime);
                    if (PhaseTime >= _config.SweepFrom && before <= _config.SweepFrom + _config.SweepLength)
                    {
                        Catch(players, position => InSweep(position, from, to));
                    }

                    End(_config.SweepTime);
                    break;

                case LordPhase.Ward:
                    End(_config.WardTime);
                    break;

                case LordPhase.Open:
                    End(OpenLength);
                    break;
            }

            return _struck;
        }

        void Guard(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (ResolveLeft <= _config.WardAt && _attacksUntilWard <= 0)
            {
                Wards++;
                _attacksUntilWard = _config.WardEvery;
                Enter(LordPhase.Ward);
                return;
            }

            if (_targetId < 0 || !Find(players, _targetId, out Vector2 toTarget) || toTarget.magnitude > _config.NoticeRange)
            {
                PickTarget(players);
            }

            if (!Find(players, _targetId, out toTarget))
            {
                return;
            }

            Facing = EnemySenses.TurnToward(Facing, toTarget, _config.TurnSpeed * deltaTime);
            float pause = ResolveLeft <= 0.5f ? _config.GuardPauseLate : _config.GuardPause;
            if (PhaseTime < pause || toTarget.magnitude > _config.NoticeRange || Vector2.Angle(Facing, toTarget) > _config.Aim)
            {
                return;
            }

            LordPhase attack = toTarget.magnitude <= _config.SweepInside || Within(players, _config.SweepReach) > 1 ? LordPhase.Sweep : LordPhase.Thrust;
            if (attack == _lastAttack && _sameInARow >= _config.SameInARow)
            {
                attack = attack == LordPhase.Sweep ? LordPhase.Thrust : LordPhase.Sweep;
            }

            _sameInARow = attack == _lastAttack ? _sameInARow + 1 : 1;
            _lastAttack = attack;
            _attacksUntilWard--;
            _struckThisAttack.Clear();
            if (attack == LordPhase.Sweep)
            {
                Sweeps++;
            }
            else
            {
                Thrusts++;
            }

            Enter(attack);
        }

        /// <summary>Whether someone standing here is on the line of a thrust the way she faces now.</summary>
        public bool InThrust(Vector3 position)
        {
            Vector2 offset = Flat(position) - _position;
            float ahead = Vector2.Dot(offset, Facing);
            float aside = Mathf.Abs(offset.x * Facing.y - offset.y * Facing.x);
            return ahead >= 0f && ahead <= _config.ThrustReach && aside <= _config.ThrustHalfWidth;
        }

        /// <summary>Whether the hook passes someone standing here on its way between two angles.</summary>
        public bool InSweep(Vector3 position, float fromAngle, float toAngle)
        {
            Vector2 offset = Flat(position) - _position;
            if (offset.magnitude > _config.SweepReach || position.y - _floor >= _config.SweepHeight)
            {
                return false;
            }

            float angle = -Vector2.SignedAngle(Facing, offset); // right is positive
            return angle <= Mathf.Max(fromAngle, toAngle) && angle >= Mathf.Min(fromAngle, toAngle);
        }

        /// <summary>Where the hook is during a sweep, in degrees from straight ahead (right is positive).</summary>
        public float SweepAngle(float phaseTime)
        {
            float frame = Mathf.Clamp((phaseTime - _config.SweepFrom) * _config.SweepRate, 0f, _config.SweepAngles.Length - 1);
            int i = Mathf.Min((int)frame, _config.SweepAngles.Length - 2);
            return Mathf.Lerp(_config.SweepAngles[i], _config.SweepAngles[i + 1], frame - i);
        }

        void Catch(IReadOnlyList<BossTarget> players, System.Func<Vector3, bool> caught)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive && caught(player.Position) && _struckThisAttack.Add(player.Id))
                {
                    _struck.Add(player.Id);
                }
            }
        }

        void End(float length)
        {
            if (PhaseTime >= length)
            {
                _targetId = -1;
                Enter(LordPhase.Guard);
            }
        }

        /// <summary>The next living player in turn, those within reach first, so neither partner is ignored.</summary>
        void PickTarget(IReadOnlyList<BossTarget> players)
        {
            _targetId = -1;
            foreach (float reach in new[] { _config.NoticeRange, float.MaxValue })
            {
                for (int step = 0; step < players.Count; step++)
                {
                    int index = (_cursor + step) % players.Count;
                    if (players[index].Alive && (Flat(players[index].Position) - _position).magnitude <= reach)
                    {
                        _targetId = players[index].Id;
                        _cursor = index + 1;
                        return;
                    }
                }
            }
        }

        bool Find(IReadOnlyList<BossTarget> players, int id, out Vector2 offset)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == id && player.Alive)
                {
                    offset = Flat(player.Position) - _position;
                    return true;
                }
            }

            offset = Vector2.zero;
            return false;
        }

        int Within(IReadOnlyList<BossTarget> players, float reach)
        {
            int count = 0;
            foreach (BossTarget player in players)
            {
                if (player.Alive && (Flat(player.Position) - _position).magnitude <= reach)
                {
                    count++;
                }
            }

            return count;
        }

        void Enter(LordPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    }
}
