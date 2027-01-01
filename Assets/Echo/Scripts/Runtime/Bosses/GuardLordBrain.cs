using System.Collections.Generic;
using Echo.Enemies;
using UnityEngine;

namespace Echo.Bosses
{
    public enum LordPhase
    {
        /// <summary>Nobody near: she walks her rounds from bell to bell.</summary>
        Waiting,

        /// <summary>Somebody is coming: she goes in through her door.</summary>
        Leaving,

        /// <summary>Behind her shut door.</summary>
        Within,

        /// <summary>The door bursts open and out she comes.</summary>
        Entrance,

        /// <summary>On the move between attacks: closing in, circling, backing off.</summary>
        Stalk,
        Lunge,
        Reap,

        /// <summary>The second swing, back the other way.</summary>
        ReapBack,
        Dash,

        /// <summary>Against two: on her heel, and back past the partner.</summary>
        DashBack,
        Leap,

        /// <summary>The butt of the shaft, straight back at whoever stands behind her.</summary>
        Heel,

        /// <summary>The butt of the shaft, forward at whoever strikes on at her guard.</summary>
        Butt,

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
    /// two bells break it, and left alone it sinks. Against two she rests less, goes from one straight on to the other, dashes
    /// back past the partner, slips out from between them, turns on whoever cuts at her back, and is on her feet again sooner once an opening has cost her enough.
    /// Her water comes faster then, and later her leaps send out a ring too. How many attacks she makes before she is slow for a moment, one or
    /// several, <see cref="BossChain"/> says. How she guards herself is in the other part of this class.
    /// </summary>
    public sealed partial class GuardLordBrain
    {
        const float Never = float.MaxValue;

        /// <summary>If she can't get round to anybody for this long, a row of attacks is over early (s).</summary>
        const float LongestBeat = 1f;

        /// <summary>The blow that brings her to a stage can stop a hair above its mark (share of her resolve).</summary>
        const float Hair = 0.0005f;

        readonly GuardLordConfig _config;
        readonly System.Random _dice;
        readonly Rect _ground;
        readonly Vector2 _home;
        readonly Vector2 _homeFacing;
        readonly float _floor;
        readonly IReadOnlyList<Vector2> _rounds;
        readonly Vector2 _door;
        readonly bool _hasDoor;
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
        int _station;
        float _stood;
        bool _chain;
        bool _splashed;
        bool _hopped;
        bool _dashOut;
        float _openedAt;
        bool _stoodOpen;
        int _lastTarget;
        int _targetInARow;
        readonly Dictionary<int, float> _grudge = new Dictionary<int, float>();

        /// <param name="ground">Where her feet may be (x, z).</param>
        /// <param name="home">The middle of her court: she raises her ward there.</param>
        /// <param name="rounds">Where she stops on her rounds before the duel (x, z); without any she stays at home.</param>
        /// <param name="door">Where she stands behind her door (x, z); without one she never goes in.</param>
        /// <param name="seed">How many attacks come in a row depends on it; the scene gives another one for every duel.</param>
        public GuardLordBrain(GuardLordConfig config, Rect ground, Vector3 home, Vector3 facing, IReadOnlyList<Vector2> rounds = null, Vector2? door = null, int seed = 5)
        {
            _dice = new System.Random(seed);
            _rounds = rounds ?? new Vector2[0];
            _hasDoor = door.HasValue;
            _door = door ?? Flat(home);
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

        /// <summary>Set by the owner: the duel is one for two. Whatever needs two people asks <see cref="Living"/>.</summary>
        public bool Together { get; set; }

        /// <summary>
        /// How many attacks she strings together before she rests (N351). A second swing or the way back of a dash belongs to the first, the
        /// butt of the shaft goes on with a row but begins none, and the leap home to her ward ends it.
        /// </summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>The difficulty has set how long her rows are. Otherwise she leaves out every other rest against two.</summary>
        bool HasRows => Chain.Beat > 0f;

        /// <summary>Where on her rounds she stands now; -1 while she walks.</summary>
        public int Station => Phase == LordPhase.Waiting && _rounds.Count > 0 && _stood > 0f ? _station : -1;

        /// <summary>How long she has stood there (s).</summary>
        public float Stood => _stood;

        /// <summary>The duel is on, from the moment her door bursts open.</summary>
        public bool Dueling => Phase != LordPhase.Waiting && Phase != LordPhase.Leaving && Phase != LordPhase.Within && Phase != LordPhase.Disarmed
            && !(Phase == LordPhase.Entrance && PhaseTime < _config.EntranceWait);

        /// <summary>Behind the door, where nobody sees her.</summary>
        public bool Hidden => Phase == LordPhase.Within || Phase == LordPhase.Entrance && PhaseTime < _config.EntranceWait;

        /// <summary>From one ring of water to the next (0 to 1); before the first it stays 0.</summary>
        public float WaveBeat { get; private set; }

        /// <summary>Rings sent since this ward went up.</summary>
        public int WavesThisWard { get; private set; }

        /// <summary>Set by the owner from her resolve.</summary>
        public float ResolveLeft { get; set; }

        public int Wards { get; private set; }

        /// <summary>Rings of water sent, ever.</summary>
        public int Waves { get; private set; }

        /// <summary>Where the ring sent last began (x, z).</summary>
        public Vector2 WaveFrom { get; private set; }

        /// <summary>She runs past somebody, there or back again.</summary>
        public bool Dashing => Phase == LordPhase.Dash || Phase == LordPhase.DashBack;

        /// <summary>Whom she is after; -1 for nobody.</summary>
        public int TargetId => _targetId;

        /// <summary>Bells hang round her ground and feed a ward. Without them nobody could break one, so she raises none.</summary>
        public bool HasBells { get; set; } = true;

        /// <summary>Attacks of one kind begun.</summary>
        public int Attacks(LordPhase kind) => _attacks[(int)kind];

        /// <summary>How many of <see cref="GuardLordConfig.Stages"/> are behind her. What she regains later doesn't bring one back.</summary>
        public int Stage
        {
            get
            {
                int stage = _warded;
                while (stage < _config.Stages.Length && ResolveLeft <= _config.Stages[stage] + Hair)
                {
                    stage++;
                }

                return stage;
            }
        }

        /// <summary>No blow brings her below this share of her resolve before the ward that waits there: none of them is left out.</summary>
        public float LeastLeft => HasBells && _warded < _config.Stages.Length ? _config.Stages[_warded] : 0f;

        /// <summary>So much of her whole resolve the opening she stands in may cost her.</summary>
        float OpenMost => Together ? Mathf.Min(_config.OpenMost, _config.OpenMostTogether * _roomShare) : _config.OpenMost;

        /// <summary>The numbers of the attack she is making.</summary>
        public LordMove Move => TryMove(out LordMove move) ? move : default;

        /// <summary>An attack is on its way or landing: not the recovery after it.</summary>
        public bool Attacking => TryMove(out LordMove move) && PhaseTime <= move.HitTo;

        /// <summary>
        /// Where in its take her move is now (s): the same as <see cref="PhaseTime"/>, but after a row she is longer over the end of it.
        /// </summary>
        public float TakeTime => TryMove(out LordMove move) && EndsWithIt && PhaseTime > move.HitTo
            ? move.HitTo + (PhaseTime - move.HitTo) / Chain.OpenShare : PhaseTime;

        /// <summary>The hook is moving fast enough to hurt.</summary>
        public bool Striking => TryMove(out LordMove move) && PhaseTime >= move.HitFrom && PhaseTime <= move.HitTo;

        /// <summary>Seconds until the lunge lands; 0 when none is coming.</summary>
        public float TimeToLunge => Phase == LordPhase.Lunge ? Mathf.Max(0f, Move.HitFrom - PhaseTime) : 0f;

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

        /// <param name="within">She waits behind her door instead of walking her rounds.</param>
        public void Reset(bool within = false)
        {
            Enter(within && _hasDoor ? LordPhase.Within : LordPhase.Waiting);
            Position = _from = _to = within && _hasDoor ? _door : _home;
            Facing = _homeFacing;
            Walking = Vector2.zero;
            ResolveLeft = 1f;
            OpenLength = _hurt = _travel = 0f;
            _sincePlunge = Never;
            Wards = Waves = _warded = WavesThisWard = _station = 0;
            WaveBeat = _stood = 0f;
            _chain = _splashed = _hopped = _dashOut = _stoodOpen = false;
            _openedAt = 1f;
            _lastTarget = -1;
            _targetInARow = 0;
            _grudge.Clear();
            WaveFrom = _home;
            System.Array.Clear(_attacks, 0, _attacks.Length);
            _targetId = -1;
            _cursor = _sameInARow = 0;
            _lastAttack = LordPhase.Waiting;
            Chain.End();
            _dashNext = _strikeBack = _goingHome = _wasPlungedAt = false;
            _struckThisAttack.Clear();
            ResetGuard();
        }

        /// <summary>The duel begins: out of her door if she is behind it, else from where she stands.</summary>
        public void Begin()
        {
            _foes.Clear(); // how long they stood there before doesn't count
            if (Phase == LordPhase.Within)
            {
                Facing = (_home - _door).normalized;
                Enter(LordPhase.Entrance);
            }
            else if (Phase == LordPhase.Waiting || Phase == LordPhase.Leaving)
            {
                Position = Kept(Position);
                Enter(LordPhase.Stalk);
            }
        }

        /// <summary>Somebody comes near: she goes in. Nobody left: out again, and on with her rounds.</summary>
        public void Heed(bool somebodyNear)
        {
            if (somebodyNear && _hasDoor && Phase == LordPhase.Waiting)
            {
                Enter(LordPhase.Leaving);
            }
            else if (!somebodyNear && (Phase == LordPhase.Within || Phase == LordPhase.Leaving))
            {
                _stood = 0f;
                Enter(LordPhase.Waiting);
            }
        }

        public void Disarm()
        {
            Chain.End();
            Enter(LordPhase.Disarmed);
        }

        /// <summary>A blow landed on her.</summary>
        /// <param name="by">Whose it was; -1 if nobody knows.</param>
        public void Hurt(float damage, int by = -1)
        {
            if (Phase == LordPhase.Open)
            {
                return; // how much of that she stands goes by what it costs her
            }

            _hurt += damage;
            if (by >= 0)
            {
                _grudge.TryGetValue(by, out float soFar);
                _grudge[by] = soFar + damage;
            }
        }

        /// <summary>A blow of hers was parried. True if that opens her; the quick ones are only stopped, and she goes on.</summary>
        public bool Parried()
        {
            if (!ParryOpens(Phase))
            {
                return false;
            }

            _lungesParried += Phase == LordPhase.Lunge ? 1 : 0;
            Expose(_config.ParryOpenTime);
            return true;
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
            _openedAt = ResolveLeft;
            _stoodOpen = true;
            _hurt = 0f;
            _targetId = -1;
            _roomShare = 1f;
            _answerTo = -1;
            _caught = 0;
            _grudge.Clear();
            Chain.End();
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
            Watch(deltaTime, players);
            if (!HasBells)
            {
                _warded = Stage;
            }

            if (_warded < Stage)
            {
                Chain.End(); // whatever she is in the middle of is the last before her ward
            }

            if (WantsOut(deltaTime, players))
            {
                Hop(players);
                return _struck;
            }

            if (Answer(players))
            {
                return _struck;
            }

            switch (Phase)
            {
                case LordPhase.Waiting:
                    Rounds(deltaTime);
                    break;

                case LordPhase.Leaving:
                    if (GoTo(_door, _config.HurrySpeed, deltaTime))
                    {
                        Enter(LordPhase.Within);
                    }

                    break;

                case LordPhase.Entrance:
                    Position = Vector2.Lerp(_door, _home, Mathf.InverseLerp(_config.EntranceWait, _config.EntranceWait + _config.EntranceRun, PhaseTime));
                    if (PhaseTime >= _config.EntranceWait + _config.EntranceRun + _config.EntranceRest)
                    {
                        Enter(LordPhase.Stalk);
                    }

                    break;

                case LordPhase.Stalk:
                    Stalk(deltaTime, players);
                    break;

                case LordPhase.Lunge:
                case LordPhase.Reap:
                case LordPhase.ReapBack:
                case LordPhase.Dash:
                case LordPhase.DashBack:
                case LordPhase.Leap:
                case LordPhase.Heel:
                case LordPhase.Butt:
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
                    WaveBeat += WavesThisWard == 0 ? 0f : deltaTime / (Together ? _config.TogetherWaveEvery : _config.WaveEvery);
                    if (WavesThisWard == 0 ? PhaseTime >= _config.WaveFirst : WaveBeat >= 1f)
                    {
                        WaveBeat = WavesThisWard == 0 ? 0f : WaveBeat - 1f;
                        WavesThisWard++;
                        Send(Position);
                    }

                    if (PhaseTime >= _config.WardTime)
                    {
                        Enter(LordPhase.Stalk);
                    }

                    break;

                case LordPhase.Open:
                    if (_warded < Stage)
                    {
                        // The next ward waits: she tears herself loose, and is off to raise it.
                        Enter(LordPhase.Stalk);
                    }
                    else if (_openedAt - ResolveLeft >= OpenMost)
                    {
                        // They have done all that one opening allows: up, away from them, and at them again.
                        Hop(players);
                    }
                    else if (PhaseTime >= OpenLength)
                    {
                        Enter(LordPhase.Stalk);
                    }

                    break;
            }

            return _struck;
        }

        void Send(Vector2 from)
        {
            WaveFrom = from;
            Waves++;
        }

        // ---- Before the duel --------------------------------------------------------------------------------------

        void Rounds(float deltaTime)
        {
            if (_rounds.Count == 0)
            {
                return;
            }

            if (_stood <= 0f)
            {
                _stood = GoTo(_rounds[_station], _config.RoundSpeed, deltaTime) ? deltaTime : 0f;
                return;
            }

            // She looks outward from there: at the bell, or down the way people come.
            Facing = EnemySenses.TurnToward(Facing, _rounds[_station] - _home, _config.TurnSpeed * 0.5f * deltaTime);
            _stood += deltaTime;
            if (_stood >= _config.RoundStop)
            {
                _stood = 0f;
                _station = (_station + 1) % _rounds.Count;
            }
        }

        /// <summary>Walks to a place, turning as she goes. True once she is there.</summary>
        bool GoTo(Vector2 place, float speed, float deltaTime)
        {
            Vector2 way = place - Position;
            if (way.magnitude <= speed * deltaTime + 0.02f)
            {
                Position = place;
                return true;
            }

            Facing = EnemySenses.TurnToward(Facing, way, _config.TurnSpeed * deltaTime);
            Position += way.normalized * (speed * deltaTime);
            Walking = new Vector2(0f, speed);
            return false;
        }

        // ---- Between attacks --------------------------------------------------------------------------------------

        /// <summary>She has had enough: too many blows, or a second plunge on its way. Never while committed to an attack.</summary>
        bool WantsOut(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            bool plunged = false;
            foreach (BossTarget player in players)
            {
                plunged |= player.Alive && player.Plunging && (Flat(player.Position) - Position).magnitude < _config.LungeReach + 0.6f * _config.Size;
            }

            bool starts = plunged && !_wasPlungedAt;
            bool again = starts && _sincePlunge <= _config.PlungeMemory;
            _sincePlunge = starts ? 0f : _sincePlunge < Never ? _sincePlunge + deltaTime : Never;
            _wasPlungedAt = plunged;
            bool free = Phase == LordPhase.Stalk || !_goingHome && TryMove(out LordMove move) && PhaseTime > move.HitTo;
            return free && (again || _hurt >= _config.Patience * (Winded ? Chain.OpenShare : 1f));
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
            _hopped = true;
            _dashOut = Together && !_dashOut;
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

            if (_thirsty != _targetId && Find(players, _thirsty, out _))
            {
                Aimed(_thirsty);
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
            bool goesOn = Chain.IsRunning;
            Facing = EnemySenses.TurnToward(Facing, toTarget, (goesOn ? _config.RowTurn : _config.TurnSpeed) * deltaTime);
            Walk(distance, deltaTime);
            float pause = goesOn ? Chain.Beat : Pause(distance);
            if (Together && !_hopped && _lastAttack == LordPhase.Reap && PhaseTime >= pause && Within(players, _config.ReapReach) > 1)
            {
                // Both at her at once: she doesn't stand between them and swing again, she slips out.
                Hop(players);
                return;
            }

            if (PhaseTime >= pause && Vector2.Angle(Facing, toTarget) <= _config.Aim)
            {
                Begin(Choose(distance, players));
            }
            else if (goesOn && PhaseTime >= LongestBeat)
            {
                Chain.End();
                PhaseTime = 0f;
            }
        }

        /// <summary>From the end of an attack, or of a row of them, to the next one (s).</summary>
        float Pause(float distance)
        {
            if (_targetId == _thirsty)
            {
                return _config.HopPause; // no rest for whoever drinks: only her warning
            }

            float pause = _strikeBack ? _config.HopPause : _config.Pauses[Mathf.Min(Stage, _config.Pauses.Length - 1)];
            if (distance > _config.LungeRange)
            {
                pause *= _config.FarPause; // no rest for whoever runs
            }

            if (Together)
            {
                pause *= _config.TogetherPause;
            }

            if (FoeOf(_targetId).Still >= _config.StillAfter)
            {
                pause *= _config.StillPause; // nor for whoever stands and waits
            }

            return BossNumbers.Rest(pause) * Chain.OpenShare;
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
            if (_hopped && _dashOut && Together)
            {
                return LordPhase.Dash; // out from between them, and back through both
            }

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
            if (!_goingHome)
            {
                Chain.Attack((float)_dice.NextDouble());
            }

            _side = -_side;
            _chain = !_chain;
            _strikeBack = _splashed = _hopped = _stoodOpen = false;
            _thirsty = _targetId == _thirsty ? -1 : _thirsty; // one answer for each drink
            if (attack == LordPhase.Lunge)
            {
                MeasureLunge();
            }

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
                    : Phase == LordPhase.Heel || Phase == LordPhase.Butt ? InButt(position)
                    : Dashing ? InDash(position, was)
                    : Phase == LordPhase.Leap ? InLeap(position)
                    : InReap(position, start, end));
            }

            if (Phase == LordPhase.Leap && Together && Stage > 0 && !_goingHome && !_splashed && PhaseTime >= move.HitFrom + _config.LeapWaveAfter)
            {
                _splashed = true;
                Send(LeapMark);
            }

            if (SwingsAgain && PhaseTime >= _config.ReapAgainAt)
            {
                _attacks[(int)LordPhase.ReapBack]++;
                _struckThisAttack.Clear();
                Enter(LordPhase.ReapBack);
            }
            else if (_goingHome && PhaseTime >= move.HitTo + 0.25f)
            {
                _goingHome = false;
                WavesThisWard = 0;
                WaveBeat = 0f;
                Wards++;
                Enter(LordPhase.Ward);
            }
            else if (Phase == LordPhase.Dash && Together && PhaseTime >= move.HitTo + _config.DashBackAfter && Partner(players, out int partner))
            {
                // Round on her heel: the partner thought this one was not for them.
                Aimed(partner);
                _attacks[(int)LordPhase.DashBack]++;
                _struckThisAttack.Clear();
                _travel = 0f;
                _from = _to = Position;
                Enter(LordPhase.DashBack);
            }
            else if (GoesStraightOn && PhaseTime >= move.HitTo + _config.ChainAfter)
            {
                // No rest now: straight on to the partner, or at the same one again.
                _strikeBack = !HasRows;
                Next();
            }
            else if (PhaseTime >= move.Length + (EndsWithIt ? (move.Length - move.HitTo) * (Chain.OpenShare - 1f) : 0f))
            {
                Next();
            }
        }

        /// <summary>Another attack follows this one at once: within a row, or, without rows, after every other one against two.</summary>
        bool GoesStraightOn => !_goingHome && (HasRows ? Chain.GoesOn
            : Together && _chain && Phase != LordPhase.Heel && Phase != LordPhase.Butt && (Phase != LordPhase.DashBack || Stage > 0));

        /// <summary>On to whoever is next. The butt of the shaft was only in between: whoever was next before it still is.</summary>
        void Next()
        {
            _targetId = Phase == LordPhase.Heel || Phase == LordPhase.Butt ? _after : -1;
            Enter(LordPhase.Stalk);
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
            Facing = EnemySenses.TurnToward(Facing, Phase == LordPhase.Heel ? -toTarget : toTarget, move.TurnSpeed * deltaTime);
            switch (Phase)
            {
                case LordPhase.Heel:
                    break; // her feet stay where they are
                case LordPhase.Lunge:
                    _travel = Mathf.Clamp(distance - _config.LungeReach + 0.9f * _config.Size, 0f, move.Distance);
                    break;
                case LordPhase.Dash:
                case LordPhase.DashBack:
                    _travel = Mathf.Min(Mathf.Min(distance + _config.DashPast, move.Distance), Room(Position, Facing));
                    break;
                case LordPhase.Leap:
                    Vector2 way = Position + toTarget - Facing * _config.LeapAhead - _from;
                    _to = Kept(_from + Vector2.ClampMagnitude(way, move.Distance));
                    break;
                default:
                    _travel = Mathf.Clamp(distance - 1.3f * _config.Size, 0f, move.Distance);
                    break;
            }
        }

        /// <summary>How much of its way a move has covered (0 to 1): a step goes off fast and settles.</summary>
        float Covered(in LordMove move, float time)
        {
            float t = Mathf.InverseLerp(move.MoveFrom, move.MoveTo, time);
            return Phase == LordPhase.Leap || Dashing ? t : 1f - (1f - t) * (1f - t);
        }

        bool TryMove(out LordMove move)
        {
            switch (Phase)
            {
                case LordPhase.Lunge: move = Held(_config.Lunge, _hold); return true;
                case LordPhase.Heel: move = _config.Heel; return true;
                case LordPhase.Butt: move = _config.Butt; return true;
                case LordPhase.Reap: move = _config.Reap; return true;
                case LordPhase.ReapBack: move = _config.ReapBack; return true;
                case LordPhase.Dash: move = _config.Dash; return true;
                case LordPhase.DashBack: move = _config.DashBack; return true;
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
            return position.y - _floor < _config.DashHeight && at.y >= -0.3f * _config.Size && at.y <= run + BeforeHer && at.x >= -_config.DashLeft && at.x <= _config.DashRight;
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

        /// <summary>
        /// The next living player in turn, so neither partner is left in peace. Of two, whoever has just cut at her most comes
        /// first, but no more than twice running. While only one of them fights, that one seldom has her back. Of three or four it is
        /// whoever she has left alone longest, and her grudge has to wait once that is too long.
        /// </summary>
        void PickTarget(IReadOnlyList<BossTarget> players)
        {
            _targetId = -1;
            float worst = _config.Grudge;
            int angry = -1, lonely = Living > 2 ? LeftLongest(players, false) : -1;
            bool overdue = lonely >= 0 && FoeOf(players[lonely].Id).LeftAlone >= _config.LeftAlone;
            for (int i = 0; Together && !overdue && i < players.Count; i++)
            {
                if (players[i].Alive && _grudge.TryGetValue(players[i].Id, out float done) && done >= worst && (players[i].Id != _lastTarget || _targetInARow < 2))
                {
                    worst = done;
                    angry = i;
                }
            }

            _grudge.Clear();
            if (angry < 0 && lonely >= 0)
            {
                int fighting = LeftLongest(players, true);
                bool idle = fighting >= 0 && FoeOf(players[lonely].Id).SinceStruck > _config.IdleAfter;
                angry = idle && ++_overlooked % 4 != 0 ? fighting : lonely;
            }

            if (angry >= 0)
            {
                Aimed(players[angry].Id);
                _cursor = angry + 1;
                return;
            }

            for (int step = 0; step < players.Count; step++)
            {
                int index = (_cursor + step) % players.Count;
                if (players[index].Alive && !Overlooks(players[index].Id, players))
                {
                    Aimed(players[index].Id);
                    _cursor = index + 1;
                    return;
                }
            }
        }

        void Aimed(int id)
        {
            _targetInARow = id == _lastTarget ? _targetInARow + 1 : 1;
            _targetId = _lastTarget = id;
        }

        /// <summary>Somebody else who still stands: of several whoever she has left alone longest.</summary>
        bool Partner(IReadOnlyList<BossTarget> players, out int id)
        {
            id = -1;
            foreach (BossTarget player in players)
            {
                if (player.Alive && player.Id != _targetId && (id < 0 || LeftLonger(player.Id, id)))
                {
                    id = player.Id;
                }
            }

            return id >= 0;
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
