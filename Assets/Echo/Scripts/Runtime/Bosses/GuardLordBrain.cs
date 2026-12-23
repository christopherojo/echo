using System.Collections.Generic;
using Echo.Enemies;
using UnityEngine;

namespace Echo.Bosses
{
    public enum LordPhase
    {
        /// <summary>Waiting in the middle of her court.</summary>
        Waiting,

        /// <summary>On the move between attacks: closing in, circling, backing off.</summary>
        Stalk,
        Lunge,
        Reap,

        /// <summary>The second swing, back the other way.</summary>
        ReapBack,
        Dash,
        Leap,

        /// <summary>One hop out of trouble.</summary>
        Hop,

        /// <summary>Behind the ward the bells feed, sending out rings of water: nothing hurts her.</summary>
        Ward,

        /// <summary>Reeling: she can do nothing.</summary>
        Open,

        /// <summary>The hook is on the stones. It is over.</summary>
        Disarmed,
    }

    /// <summary>
    /// The Guard-lord's timing, footwork and decisions, engine-free. She goes after one player at a time: sweeps when near,
    /// lunges from further off, dashes past or leaps at whoever keeps away. After each she is slow for a moment. Hit too much,
    /// or plunged at twice, she hops away and strikes back. At each stage she leaps to the middle and raises the ward; the
    /// two bells break it, and left alone it sinks.
    /// </summary>
    public sealed class GuardLordBrain
    {
        const float Never = float.MaxValue;

        readonly GuardLordConfig _config;
        readonly Rect _ground;
        readonly Vector2 _home;
        readonly Vector2 _homeFacing;
        readonly float _floor;
        readonly List<int> _struck = new List<int>();
        readonly HashSet<int> _struckThisAttack = new HashSet<int>();
        readonly int[] _attacks = new int[System.Enum.GetValues(typeof(LordPhase)).Length];
        int _targetId;
        int _cursor;
        int _sameInARow;
        LordPhase _lastAttack;
        bool _dashNext;
        float _side = 1f;
        float _travel;
        Vector2 _from;
        Vector2 _to;
        bool _goingHome;
        float _hurt;
        float _sincePlunge;
        bool _wasPlungedAt;
        bool _strikeBack;
        int _warded;
        int _wavesThisWard;

        /// <param name="ground">Where her feet may be (x, z).</param>
        /// <param name="home">The middle of her court: she waits and raises her ward there.</param>
        public GuardLordBrain(GuardLordConfig config, Rect ground, Vector3 home, Vector3 facing)
        {
            _config = config;
            _ground = ground;
            _home = Flat(home);
            _floor = home.y;
            _homeFacing = Flat(facing).normalized;
            Reset();
        }

        public LordPhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>Where she stands (x, z).</summary>
        public Vector2 Position { get; private set; }

        /// <summary>Horizontal direction she faces (x, z).</summary>
        public Vector2 Facing { get; private set; }

        /// <summary>How she walks now: to her right, ahead (m/s).</summary>
        public Vector2 Walking { get; private set; }

        /// <summary>How long the current opening lasts (s).</summary>
        public float OpenLength { get; private set; }

        /// <summary>Set by the owner from her resolve.</summary>
        public float ResolveLeft { get; set; }

        public int Wards { get; private set; }

        /// <summary>Rings of water sent, ever.</summary>
        public int Waves { get; private set; }

        /// <summary>Whom she is after; -1 for nobody.</summary>
        public int TargetId => _targetId;

        /// <summary>Attacks of one kind begun.</summary>
        public int Attacks(LordPhase kind) => _attacks[(int)kind];

        /// <summary>How many of <see cref="GuardLordConfig.Stages"/> are behind her.</summary>
        public int Stage
        {
            get
            {
                int stage = 0;
                while (stage < _config.Stages.Length && ResolveLeft <= _config.Stages[stage])
                {
                    stage++;
                }

                return stage;
            }
        }

        /// <summary>The numbers of the attack she is making.</summary>
        public LordMove Move => TryMove(out LordMove move) ? move : default;

        /// <summary>An attack is on its way or landing: not the recovery after it.</summary>
        public bool Attacking => TryMove(out LordMove move) && PhaseTime <= move.HitTo;

        /// <summary>The hook is moving fast enough to hurt.</summary>
        public bool Striking => TryMove(out LordMove move) && PhaseTime >= move.HitFrom && PhaseTime <= move.HitTo;

        /// <summary>Seconds until the lunge lands; 0 when none is coming.</summary>
        public float TimeToLunge => Phase == LordPhase.Lunge ? Mathf.Max(0f, _config.Lunge.HitFrom - PhaseTime) : 0f;

        /// <summary>Her feet above the court (m).</summary>
        public float Height
        {
            get
            {
                float up = Phase == LordPhase.Leap ? Mathf.InverseLerp(_config.Leap.MoveFrom, _config.Leap.MoveTo, PhaseTime) : 0f;

                // Quick up, a breath at the top, quick down.
                return up <= 0f || up >= 1f ? 0f : _config.LeapHeight * (1f - Mathf.Pow(Mathf.Abs(2f * up - 1f), 2.6f));
            }
        }

        /// <summary>Where the hook comes down in a leap (x, z): follows her target until she is committed.</summary>
        public Vector2 LeapMark => _to + Facing * _config.LeapAhead;

        public void Reset()
        {
            Enter(LordPhase.Waiting);
            Position = _from = _to = _home;
            Facing = _homeFacing;
            Walking = Vector2.zero;
            ResolveLeft = 1f;
            OpenLength = _hurt = _travel = 0f;
            _sincePlunge = Never;
            Wards = Waves = _warded = _wavesThisWard = 0;
            System.Array.Clear(_attacks, 0, _attacks.Length);
            _targetId = -1;
            _cursor = _sameInARow = 0;
            _lastAttack = LordPhase.Waiting;
            _dashNext = _strikeBack = _goingHome = _wasPlungedAt = false;
            _struckThisAttack.Clear();
        }

        public void Begin()
        {
            if (Phase == LordPhase.Waiting)
            {
                Enter(LordPhase.Stalk);
            }
        }

        public void Disarm() => Enter(LordPhase.Disarmed);

        /// <summary>A blow landed on her.</summary>
        public void Hurt(float damage)
        {
            if (Phase != LordPhase.Open)
            {
                _hurt += damage;
            }
        }

        /// <summary>Her lunge was parried.</summary>
        public void Parried()
        {
            if (Phase == LordPhase.Lunge)
            {
                Expose(_config.ParryOpenTime);
            }
        }

        /// <summary>Both bells are silent. True if that broke the ward.</summary>
        public bool SilenceBells()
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
            _hurt = 0f;
            _targetId = -1;
            Enter(LordPhase.Open);
        }

        /// <summary>Advances by <paramref name="deltaTime"/>; returns the ids of the players her hook catches now, each once per attack.</summary>
        public IReadOnlyList<int> Tick(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _struck.Clear();
            Walking = Vector2.zero;
            float before = PhaseTime;
            PhaseTime += deltaTime;
            _hurt = Mathf.Max(0f, _hurt - _config.PatienceBack * deltaTime);
            if (WantsOut(deltaTime, players))
            {
                Hop(players);
                return _struck;
            }

            switch (Phase)
            {
                case LordPhase.Stalk:
                    Stalk(deltaTime, players);
                    break;

                case LordPhase.Lunge:
                case LordPhase.Reap:
                case LordPhase.ReapBack:
                case LordPhase.Dash:
                case LordPhase.Leap:
                    Attack(deltaTime, before, players);
                    break;

                case LordPhase.Hop:
                    if (Find(players, _targetId, out Vector2 toTarget))
                    {
                        Facing = EnemySenses.TurnToward(Facing, toTarget, _config.TurnSpeed * deltaTime);
                    }

                    Position = Vector2.Lerp(_from, _to, Mathf.InverseLerp(_config.HopFrom, _config.HopTo, PhaseTime));
                    if (PhaseTime >= _config.HopLength)
                    {
                        _strikeBack = true;
                        Enter(LordPhase.Stalk);
                    }

                    break;

                case LordPhase.Ward:
                    if (PhaseTime >= _config.WaveFirst + _wavesThisWard * _config.WaveEvery)
                    {
                        _wavesThisWard++;
                        Waves++;
                    }

                    if (PhaseTime >= _config.WardTime)
                    {
                        Enter(LordPhase.Stalk);
                    }

                    break;

                case LordPhase.Open:
                    if (PhaseTime >= OpenLength)
                    {
                        Enter(LordPhase.Stalk);
                    }

                    break;
            }

            return _struck;
        }

        // ---- Between attacks --------------------------------------------------------------------------------------

        /// <summary>She has had enough: too many blows, or a second plunge on its way. Never while committed to an attack.</summary>
        bool WantsOut(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            bool plunged = false;
            foreach (BossTarget player in players)
            {
                plunged |= player.Alive && player.Plunging && (Flat(player.Position) - Position).magnitude < _config.LungeReach + 0.6f;
            }

            bool starts = plunged && !_wasPlungedAt;
            bool again = starts && _sincePlunge <= _config.PlungeMemory;
            _sincePlunge = starts ? 0f : _sincePlunge < Never ? _sincePlunge + deltaTime : Never;
            _wasPlungedAt = plunged;
            bool free = Phase == LordPhase.Stalk || !_goingHome && TryMove(out LordMove move) && PhaseTime > move.HitTo;
            return free && (again || _hurt >= _config.Patience);
        }

        /// <summary>One hop to where there is most room: straight away from them if it can be.</summary>
        void Hop(IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, _targetId, out Vector2 toTarget))
            {
                PickTarget(players);
                Find(players, _targetId, out toTarget);
            }

            Vector2 away = toTarget.sqrMagnitude > 0.01f ? -toTarget.normalized : -Facing;
            Vector2 best = away;
            float most = -1f;
            foreach (float turn in new[] { 0f, 50f, -50f, 95f, -95f })
            {
                Vector2 way = Turned(away, turn);
                float room = Mathf.Min(_config.HopDistance, Room(Position, way)) - Mathf.Abs(turn) * 0.008f;
                if (room > most)
                {
                    most = room;
                    best = way;
                }
            }

            _hurt = 0f;
            _from = Position;
            _to = Kept(Position + best * _config.HopDistance);
            Enter(LordPhase.Hop);
        }

        void Stalk(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (_warded < Stage)
            {
                // To the middle in one leap, and up goes the ward.
                _warded = Stage;
                _goingHome = true;
                Begin(LordPhase.Leap);
                return;
            }

            if (!Find(players, _targetId, out Vector2 toTarget))
            {
                PickTarget(players);
                if (!Find(players, _targetId, out toTarget))
                {
                    return;
                }
            }

            float distance = toTarget.magnitude;
            Facing = EnemySenses.TurnToward(Facing, toTarget, _config.TurnSpeed * deltaTime);
            Walk(distance, deltaTime);
            float pause = _strikeBack ? _config.HopPause : _config.Pauses[Mathf.Min(Stage, _config.Pauses.Length - 1)];
            if (distance > _config.LungeRange)
            {
                pause *= _config.FarPause; // no rest for whoever runs
            }

            if (PhaseTime >= pause && Vector2.Angle(Facing, toTarget) <= _config.Aim)
            {
                Begin(Choose(distance, players));
            }
        }

        void Walk(float distance, float deltaTime)
        {
            float ahead = 0f, aside = 0f;
            if (distance > _config.TooFar)
            {
                ahead = distance > _config.LungeRange ? _config.HurrySpeed : _config.WalkSpeed;
            }
            else if (distance < _config.TooNear)
            {
                ahead = -_config.SideSpeed;
            }
            else
            {
                aside = _side * _config.SideSpeed;
            }

            Vector2 was = Position;
            Position = Kept(Position + (Facing * ahead + Turned(Facing, 90f) * aside) * deltaTime);
            if (aside != 0f && (Position - was).magnitude < _config.SideSpeed * deltaTime * 0.5f)
            {
                _side = -_side; // along the edge: the other way round
            }

            Walking = new Vector2(aside, ahead);
        }

        LordPhase Choose(float distance, IReadOnlyList<BossTarget> players)
        {
            LordPhase far = _dashNext ? LordPhase.Dash : LordPhase.Leap;
            LordPhase attack = distance <= _config.ReapRange || Within(players, _config.ReapReach) > 1 ? LordPhase.Reap
                : distance <= _config.LungeRange ? LordPhase.Lunge : far;
            if (attack == _lastAttack && _sameInARow >= _config.SameInARow)
            {
                attack = attack == LordPhase.Reap ? LordPhase.Lunge : far;
            }

            return attack;
        }

        void Begin(LordPhase attack)
        {
            _sameInARow = attack == _lastAttack ? _sameInARow + 1 : 1;
            _lastAttack = attack;
            _dashNext = attack == LordPhase.Leap || _dashNext && attack != LordPhase.Dash;
            _attacks[(int)attack]++;
            _side = -_side;
            _strikeBack = false;
            _struckThisAttack.Clear();
            _travel = 0f;
            _from = _to = Position;
            Enter(attack);
        }

        // ---- Attacks ----------------------------------------------------------------------------------------------

        void Attack(float deltaTime, float before, IReadOnlyList<BossTarget> players)
        {
            LordMove move = Move;
            if (before < move.Lock)
            {
                TakeAim(move, deltaTime, players);
            }

            float from = Covered(move, before), to = Covered(move, PhaseTime);
            Vector2 was = Position;
            Position = Phase == LordPhase.Leap ? Vector2.Lerp(_from, _to, to) : Kept(Position + Facing * (_travel * (to - from)));
            if (PhaseTime >= move.HitFrom && before <= move.HitTo)
            {
                float start = HookAngle(before), end = HookAngle(PhaseTime);
                Catch(players, position => Phase == LordPhase.Lunge ? InLunge(position)
                    : Phase == LordPhase.Dash ? InDash(position, was)
                    : Phase == LordPhase.Leap ? InLeap(position)
                    : InReap(position, start, end));
            }

            if (Phase == LordPhase.Reap && Stage > 0 && PhaseTime >= _config.ReapAgainAt)
            {
                _attacks[(int)LordPhase.ReapBack]++;
                _struckThisAttack.Clear();
                Enter(LordPhase.ReapBack);
            }
            else if (_goingHome && PhaseTime >= move.HitTo + 0.25f)
            {
                _goingHome = false;
                _wavesThisWard = 0;
                Wards++;
                Enter(LordPhase.Ward);
            }
            else if (PhaseTime >= move.Length)
            {
                _targetId = -1;
                Enter(LordPhase.Stalk);
            }
        }

        /// <summary>Until she is committed she turns after her target, and sets how far she will go.</summary>
        void TakeAim(in LordMove move, float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (_goingHome)
            {
                Vector2 way = _home - _from;
                _to = _home;
                Facing = way.magnitude > 0.5f ? EnemySenses.TurnToward(Facing, way, move.TurnSpeed * deltaTime) : Facing;
                return;
            }

            if (!Find(players, _targetId, out Vector2 toTarget))
            {
                return;
            }

            float distance = toTarget.magnitude;
            Facing = EnemySenses.TurnToward(Facing, toTarget, move.TurnSpeed * deltaTime);
            switch (Phase)
            {
                case LordPhase.Lunge:
                    _travel = Mathf.Clamp(distance - _config.LungeReach + 0.9f, 0f, move.Distance);
                    break;
                case LordPhase.Dash:
                    _travel = Mathf.Min(Mathf.Min(distance + _config.DashPast, move.Distance), Room(Position, Facing));
                    break;
                case LordPhase.Leap:
                    Vector2 way = Position + toTarget - Facing * _config.LeapAhead - _from;
                    _to = Kept(_from + Vector2.ClampMagnitude(way, move.Distance));
                    break;
                default:
                    _travel = Mathf.Clamp(distance - 1.3f, 0f, move.Distance);
                    break;
            }
        }

        /// <summary>How much of its way a move has covered (0 to 1): a step goes off fast and settles.</summary>
        float Covered(in LordMove move, float time)
        {
            float t = Mathf.InverseLerp(move.MoveFrom, move.MoveTo, time);
            return Phase == LordPhase.Leap || Phase == LordPhase.Dash ? t : 1f - (1f - t) * (1f - t);
        }

        bool TryMove(out LordMove move)
        {
            switch (Phase)
            {
                case LordPhase.Lunge: move = _config.Lunge; return true;
                case LordPhase.Reap: move = _config.Reap; return true;
                case LordPhase.ReapBack: move = _config.ReapBack; return true;
                case LordPhase.Dash: move = _config.Dash; return true;
                case LordPhase.Leap: move = _config.Leap; return true;
                default: move = default; return false;
            }
        }

        /// <summary>Whether someone here is on the line of a lunge the way she stands now.</summary>
        public bool InLunge(Vector3 position)
        {
            Vector2 at = Local(position, Position);
            return at.y >= 0f && at.y <= _config.LungeReach && Mathf.Abs(at.x) <= _config.LungeHalfWidth;
        }

        /// <summary>Whether she, or the hook held out to her right, passes someone here on her way from <paramref name="was"/>.</summary>
        public bool InDash(Vector3 position, Vector2 was)
        {
            Vector2 at = Local(position, was);
            float run = (Position - was).magnitude;
            return position.y - _floor < _config.DashHeight && at.y >= -0.3f && at.y <= run + 1.1f && at.x >= -_config.DashLeft && at.x <= _config.DashRight;
        }

        /// <summary>Whether a leap that lands now reaches someone here.</summary>
        public bool InLeap(Vector3 position)
        {
            return position.y - _floor < _config.LeapClear && (Flat(position) - (Position + Facing * _config.LeapAhead)).magnitude <= _config.LeapRadius;
        }

        /// <summary>Whether the hook passes someone here on its way between two angles.</summary>
        public bool InReap(Vector3 position, float fromAngle, float toAngle)
        {
            Vector2 offset = Flat(position) - Position;
            if (offset.magnitude > _config.ReapReach || position.y - _floor >= _config.ReapHeight)
            {
                return false;
            }

            float angle = -Vector2.SignedAngle(Facing, offset); // right is positive
            return angle <= Mathf.Max(fromAngle, toAngle) && angle >= Mathf.Min(fromAngle, toAngle);
        }

        /// <summary>Where the hook is during a sweep, in degrees from straight ahead (right is positive).</summary>
        public float HookAngle(float phaseTime)
        {
            bool back = Phase == LordPhase.ReapBack;
            float[] angles = back ? _config.ReapBackAngles : _config.ReapAngles;
            float frame = (phaseTime - (back ? _config.ReapBack.HitFrom : _config.Reap.HitFrom)) * GuardLordConfig.Rate;
            frame = Mathf.Clamp(frame, 0f, angles.Length - 1);
            int i = Mathf.Min((int)frame, angles.Length - 2);
            return Mathf.Lerp(angles[i], angles[i + 1], frame - i);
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

        // ---- Whom, and where --------------------------------------------------------------------------------------

        /// <summary>The next living player in turn, so neither partner is left in peace.</summary>
        void PickTarget(IReadOnlyList<BossTarget> players)
        {
            _targetId = -1;
            for (int step = 0; step < players.Count; step++)
            {
                int index = (_cursor + step) % players.Count;
                if (players[index].Alive)
                {
                    _targetId = players[index].Id;
                    _cursor = index + 1;
                    return;
                }
            }
        }

        bool Find(IReadOnlyList<BossTarget> players, int id, out Vector2 offset)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == id && player.Alive)
                {
                    offset = Flat(player.Position) - Position;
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
                if (player.Alive && (Flat(player.Position) - Position).magnitude <= reach)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>A place as she sees it from <paramref name="origin"/>: to her right, ahead.</summary>
        Vector2 Local(Vector3 position, Vector2 origin)
        {
            Vector2 offset = Flat(position) - origin;
            return new Vector2(offset.x * Facing.y - offset.y * Facing.x, Vector2.Dot(offset, Facing));
        }

        Vector2 Kept(Vector2 at) => new Vector2(Mathf.Clamp(at.x, _ground.xMin, _ground.xMax), Mathf.Clamp(at.y, _ground.yMin, _ground.yMax));

        /// <summary>How far she can go that way before the edge.</summary>
        float Room(Vector2 at, Vector2 way)
        {
            float x = way.x > 0.001f ? (_ground.xMax - at.x) / way.x : way.x < -0.001f ? (_ground.xMin - at.x) / way.x : Never;
            float y = way.y > 0.001f ? (_ground.yMax - at.y) / way.y : way.y < -0.001f ? (_ground.yMin - at.y) / way.y : Never;
            return Mathf.Max(0f, Mathf.Min(x, y));
        }

        /// <summary>Turned clockwise as seen from above, in degrees.</summary>
        static Vector2 Turned(Vector2 way, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(way.x * Mathf.Cos(r) + way.y * Mathf.Sin(r), way.y * Mathf.Cos(r) - way.x * Mathf.Sin(r));
        }

        void Enter(LordPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    }
}
