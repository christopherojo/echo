using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum RamPhase
    {
        /// <summary>Under the snow in the middle of its court, before anyone has come in.</summary>
        Buried,
        Rise,

        /// <summary>On its feet, on the way to where its next attack begins.</summary>
        Stalk,

        /// <summary>Head down; its horns wind, one click for each run to come.</summary>
        Wind,
        Drive,

        /// <summary>Between two runs in a row: it swings round on its haunches.</summary>
        Wheel,

        /// <summary>Its last run is over; it stands and sways. Open.</summary>
        Skid,

        /// <summary>Its horns are stuck in a wall. Open.</summary>
        Jam,
        Stamp,
        Sweep,
        Kick,

        /// <summary>Parried: on its knees. Open.</summary>
        Reel,

        /// <summary>Out of the court to the north, and up the slope with a leap.</summary>
        Leave,

        /// <summary>On the slope, while the avalanche crosses the court.</summary>
        Above,

        /// <summary>In the air, back down into the court.</summary>
        Return,

        /// <summary>Its spring has run down. It is over.</summary>
        Folded,
    }

    public enum RamAttack
    {
        Run,
        Sweep,
        Stamp,
    }

    public enum RamBlow
    {
        Run,
        Sweep,
        Stamp,
        Kick,
        Landing,

        /// <summary>The stones of a wall it ran into.</summary>
        Stones,
    }

    /// <summary>A player caught by the Ram.</summary>
    public readonly struct RamHit
    {
        public readonly int Id;
        public readonly RamBlow Blow;

        /// <summary>The way it pushes them (x, z).</summary>
        public readonly Vector2 Push;

        public RamHit(int id, RamBlow blow, Vector2 push)
        {
            Id = id;
            Blow = blow;
            Push = push;
        }
    }

    public enum RamEventKind
    {
        /// <summary>Its horns wound one notch.</summary>
        Click,

        /// <summary>A run began.</summary>
        Launch,

        /// <summary>Its fore hooves struck: a ring of snow runs out from there.</summary>
        Hooves,

        /// <summary>It came down from the slope: a ring runs out, and its herd comes after it.</summary>
        Landed,
        WallBroken,

        /// <summary>Every wall/boulder drops afresh from the sky.</summary>
        WallsRaised,
        SlideSent,

        /// <summary>The Ram stomps on the perch to trigger the downhill avalanche.</summary>
        PerchStomp,
    }

    public readonly struct RamEvent
    {
        public readonly RamEventKind Kind;
        public readonly Vector2 At;

        /// <summary>The wall, or the number of the click.</summary>
        public readonly int Index;

        public RamEvent(RamEventKind kind, Vector2 at, int index = 0)
        {
            Kind = kind;
            At = at;
            Index = index;
        }
    }

    /// <summary>
    /// The Clockhorn Ram's timing, movement and decisions, engine-free. It never stands still for long: it circles its target,
    /// then runs as often as its horns clicked, from player to player, and is open after the last run; if a wall is in the way
    /// its horns stick, and it is open for longer. Whoever stays in front of it meets its horns, whoever stays beside it its fore
    /// hooves, whoever stays behind it its hind ones. At two points of the fight it leaves for the slope, the walls stand up
    /// again, and the avalanche crosses the court.
    /// </summary>
    public sealed class RamBrain
    {
        // From the clips of Art/Blender/Claude/ClockhornRam (30 frames a second).
        public const float RiseTime = 96 / 30f;
        const float FirstStamp = 24 / 30f, SecondStamp = 48 / 30f, OneStampTime = 34 / 30f, TwoStampsTime = 66 / 30f;
        const float SweepTime = 64 / 30f, KickAt = 16 / 30f, KickTime = 38 / 30f;
        static readonly Vector2[] Swings = { new Vector2(17 / 30f, 24 / 30f), new Vector2(37 / 30f, 45 / 30f) };

        static readonly RamAttack[] Order = { RamAttack.Run, RamAttack.Stamp, RamAttack.Run, RamAttack.Sweep, RamAttack.Run, RamAttack.Sweep, RamAttack.Stamp };
        const float WallRoom = 2f, SkidLeast = 0.25f;

        readonly RamConfig _config;
        readonly RamCourt _court;
        readonly SnowSlides _slides;
        readonly Vector2 _perch;
        readonly float _perchHeight;
        readonly List<RamHit> _hits = new List<RamHit>();
        readonly List<RamEvent> _events = new List<RamEvent>();
        readonly HashSet<int> _struck = new HashSet<int>();
        readonly Dictionary<int, Vector2> _lastSeen = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> _going = new Dictionary<int, Vector2>();
        readonly int[] _attacks = new int[System.Enum.GetValues(typeof(RamAttack)).Length];

        int _targetId = -1;
        int _cursor;
        int _step;
        int _runsLeft;
        int _done;
        int _sent;
        int _circling = 1;
        float _speed;
        float _runLeft;
        float _wary;
        float _near;
        float _behind;
        float _temper;
        float _pendingRockDrop;
        float _stompBeat;
        bool _doubled;
        bool _landing;
        Vector2 _from;
        Vector2 _to;

        /// <param name="perch">Where on the slope it waits (x, z), and how high above the court that is.</param>
        public RamBrain(RamConfig config, RamCourt court, Vector2 perch, float perchHeight)
        {
            _config = config;
            _court = court;
            _perch = perch;
            _perchHeight = perchHeight;
            _slides = new SnowSlides(config, court);
            Reset();
        }

        public RamPhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>The middle of its body (x, z).</summary>
        public Vector2 Position { get; private set; }

        /// <summary>Above the court's floor.</summary>
        public float Height { get; private set; }

        /// <summary>Degrees; 0 looks north, 90 east.</summary>
        public float Heading { get; private set; }

        public Vector2 Forward => Way(Heading);

        /// <summary>How fast it goes over the ground.</summary>
        public float Speed => _speed;

        /// <summary>What it is about to do, or doing.</summary>
        public RamAttack Attack { get; private set; }

        /// <summary>Whom it is after; -1 for nobody.</summary>
        public int TargetId => _targetId;

        /// <summary>How often it will run this time.</summary>
        public int Runs { get; private set; }

        /// <summary>Set by the owner from what is left of its health.</summary>
        public float HealthLeft { get; set; }

        /// <summary>Set by the owner as the fight begins: two play.</summary>
        public bool Together { get; set; }

        public SnowSlides Slides => _slides;
        public IReadOnlyList<RamEvent> Events => _events;
        public int Attacks(RamAttack kind) => _attacks[(int)kind];
        public int Kicks { get; private set; }
        public int Jams { get; private set; }
        public int Avalanches => _done;

        /// <summary>A second stamp follows the first.</summary>
        public bool StampsTwice => _doubled;

        /// <summary>Every blow counts, wherever it lands.</summary>
        public bool IsOpen => Phase == RamPhase.Skid && PhaseTime > SkidLeast || Phase == RamPhase.Jam || Phase == RamPhase.Reel;

        /// <summary>It is in the court, where it can be struck.</summary>
        public bool IsThere => Phase != RamPhase.Buried && Phase != RamPhase.Rise && Phase != RamPhase.Above && Phase != RamPhase.Folded && Height < 1.2f;

        /// <summary>How many of <see cref="RamConfig.Stages"/> are behind it.</summary>
        public int Stage
        {
            get
            {
                int stage = 0;
                while (stage < _config.Stages.Length && HealthLeft <= _config.Stages[stage])
                {
                    stage++;
                }

                return stage;
            }
        }

        /// <summary>From lowering its head to its first step.</summary>
        public float WindTime => _config.FirstClick + _config.ClickEvery * (Runs - 1) + 0.2f;

        /// <summary>How wide its horns have swung (degrees, to the right of straight ahead); only while they swing.</summary>
        public float SwingAngle
        {
            get
            {
                int swing = Swing;
                float u = swing < 0 ? 0f : Mathf.Clamp01((PhaseTime - Swings[swing].x) / (Swings[swing].y - Swings[swing].x));
                return Mathf.Lerp(_config.SweepAngle, -_config.SweepAngle, swing == 1 ? 1f - u : u);
            }
        }

        /// <summary>The swing under way: 0, 1, or -1 for none.</summary>
        public int Swing => Phase != RamPhase.Sweep ? -1 : PhaseTime >= Swings[0].x && PhaseTime < Swings[0].y ? 0 : PhaseTime >= Swings[1].x && PhaseTime < Swings[1].y ? 1 : -1;

        static Vector2 Way(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        static float Toward(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        Vector2 Hooves => Position + Forward * _config.StampAhead;

        // ---- The owner's calls ----------------------------------------------------------------------------------------------

        /// <summary>Back under the snow, with every wall standing.</summary>
        public void Reset()
        {
            _court.RaiseAll();
            _slides.Clear();
            _events.Clear();
            _hits.Clear();
            _lastSeen.Clear();
            _going.Clear();
            System.Array.Clear(_attacks, 0, _attacks.Length);
            Position = _court.Middle;
            Heading = 180f;
            Height = 0f;
            HealthLeft = 1f;
            Kicks = Jams = 0;
            _targetId = -1;
            _cursor = _step = _runsLeft = _done = _sent = 0;
            _speed = _wary = _near = _behind = _temper = _pendingRockDrop = _stompBeat = 0f;
            Enter(RamPhase.Buried);
        }

        public void Begin()
        {
            if (Phase == RamPhase.Buried)
            {
                Enter(RamPhase.Rise);
            }
        }

        /// <summary>Its health is gone.</summary>
        public void Fold()
        {
            _slides.Clear();
            _speed = 0f;
            Height = 0f;
            Enter(RamPhase.Folded);
        }

        /// <summary>A blow lands on it from this side. Returns the share of its damage that counts: 0 if it only rings.</summary>
        /// <param name="from">From its middle toward whoever strikes (x, z).</param>
        /// <param name="fromAbove">A smash from the air: it glances off the shell on its back.</param>
        public float Share(Vector2 from, bool fromAbove)
        {
            if (!IsThere)
            {
                return 0f;
            }

            if (IsOpen)
            {
                return Phase == RamPhase.Jam ? _config.JamShare : 1f;
            }

            return fromAbove || from.sqrMagnitude > 0.0001f && Vector2.Angle(Forward, from) < _config.FrontAngle ? 0f : _config.FlankShare;
        }

        /// <summary>It lost so much health. On its guard, it puts up with only so much.</summary>
        public void Hurt(float damage)
        {
            if (!IsOpen)
            {
                _temper += damage;
            }
        }

        /// <summary>Somebody parried its horns.</summary>
        public void Parried()
        {
            if (Phase == RamPhase.Sweep)
            {
                _speed = 0f;
                Enter(RamPhase.Reel);
            }
        }

        /// <summary>How soon its horns reach a player there, while it sweeps; -1 for not at all.</summary>
        public float TimeToHorns(Vector3 player)
        {
            if (Phase != RamPhase.Sweep || !InSweep(Flat(player), out float angle))
            {
                return -1f;
            }

            for (int i = 0; i < Swings.Length; i++)
            {
                float share = Mathf.InverseLerp(_config.SweepAngle, -_config.SweepAngle, angle);
                float at = Mathf.Lerp(Swings[i].x, Swings[i].y, i == 1 ? 1f - share : share);
                if (at > PhaseTime)
                {
                    return at - PhaseTime;
                }
            }

            return -1f;
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        /// <summary>Advances it. Returns whom it caught; <see cref="Events"/> says what else happened (both until the next call).</summary>
        public IReadOnlyList<RamHit> Tick(float dt, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _events.Clear();
            PhaseTime += dt;
            if (Phase == RamPhase.Buried || Phase == RamPhase.Folded || dt <= 0f)
            {
                return _hits;
            }

            Watch(dt, players);
            _wary = Mathf.Max(0f, _wary - dt);
            if (_pendingRockDrop > 0f)
            {
                _pendingRockDrop -= dt;
                if (_pendingRockDrop <= 0f)
                {
                    _court.RaiseAll();
                    _events.Add(new RamEvent(RamEventKind.WallsRaised, _court.Middle));
                }
            }

            switch (Phase)
            {
                case RamPhase.Rise:
                    if (PhaseTime >= RiseTime)
                    {
                        Stalk(players);
                    }

                    break;
                case RamPhase.Stalk:
                    TickStalk(dt, players);
                    break;
                case RamPhase.Wind:
                    TickWind(dt, players);
                    break;
                case RamPhase.Drive:
                    TickDrive(dt, players);
                    break;
                case RamPhase.Wheel:
                    Brake(dt, players);
                    if (PhaseTime > 0.12f && PhaseTime < _config.WheelTime - _config.WheelLock)
                    {
                        Turn(Aim(players) - Position, _config.WheelTurn, dt);
                    }

                    if (PhaseTime >= _config.WheelTime)
                    {
                        Launch(players);
                    }

                    break;
                case RamPhase.Skid:
                    Brake(dt, players);
                    if (PhaseTime >= _config.SkidOpen)
                    {
                        Stalk(players);
                    }

                    break;
                case RamPhase.Jam:
                    if (PhaseTime >= _config.JamOpen)
                    {
                        Stalk(players);
                    }

                    break;
                case RamPhase.Reel:
                    if (PhaseTime >= _config.ReelOpen)
                    {
                        Stalk(players);
                    }

                    break;
                case RamPhase.Stamp:
                    TickStamp(dt, players);
                    break;
                case RamPhase.Sweep:
                    TickSweep(dt, players);
                    break;
                case RamPhase.Kick:
                    if (Passed(KickAt, dt))
                    {
                        foreach (BossTarget player in players)
                        {
                            if (player.Alive && IsBehind(Flat(player.Position), _config.KickReach, _config.KickAngle))
                            {
                                _hits.Add(new RamHit(player.Id, RamBlow.Kick, -Forward));
                            }
                        }
                    }

                    if (PhaseTime >= KickTime)
                    {
                        Stalk(players);
                    }

                    break;
                case RamPhase.Leave:
                    TickLeave(dt, players);
                    break;
                case RamPhase.Above:
                    TickAbove(dt, players);
                    break;
                case RamPhase.Return:
                    TickReturn(players);
                    break;
            }

            return _hits;
        }

        bool Passed(float at, float dt) => PhaseTime >= at && PhaseTime - dt < at;

        void Enter(RamPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }

        /// <summary>Where everyone is going, and who has stayed close to it, or behind it, for how long.</summary>
        void Watch(float dt, IReadOnlyList<BossTarget> players)
        {
            bool near = false, behind = false;
            foreach (BossTarget player in players)
            {
                Vector2 at = Flat(player.Position);
                if (_lastSeen.TryGetValue(player.Id, out Vector2 was))
                {
                    _going.TryGetValue(player.Id, out Vector2 going);
                    _going[player.Id] = Vector2.Lerp(going, Vector2.ClampMagnitude((at - was) / dt, 8f), 1f - Mathf.Exp(-14f * dt));
                }

                _lastSeen[player.Id] = at;
                near |= player.Alive && (at - Position).magnitude < _config.CloseRange;
                behind |= player.Alive && IsBehind(at, _config.KickReach * 0.85f, _config.KickAngle * 0.85f);
            }

            bool onGuard = Phase == RamPhase.Stalk || Phase == RamPhase.Wind;
            _near = near && onGuard ? _near + dt : Mathf.Max(0f, _near - dt);
            _behind = behind && onGuard ? _behind + dt : Mathf.Max(0f, _behind - dt);
        }

        bool IsBehind(Vector2 at, float reach, float angle)
        {
            Vector2 off = at - Position;
            return off.magnitude < reach && Vector2.Angle(-Forward, off) < angle;
        }

        bool Find(IReadOnlyList<BossTarget> players, out BossTarget target)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == _targetId && player.Alive)
                {
                    target = player;
                    return true;
                }
            }

            target = default;
            return false;
        }

        /// <summary>Everyone living has their turn.</summary>
        void Next(IReadOnlyList<BossTarget> players)
        {
            _targetId = -1;
            for (int i = 0; i < players.Count; i++)
            {
                int index = (_cursor + i) % players.Count;
                if (players[index].Alive)
                {
                    _targetId = players[index].Id;
                    _cursor = index + 1;
                    return;
                }
            }
        }

        /// <summary>Where its target will be in a moment; straight ahead if there is none.</summary>
        Vector2 Aim(IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, out BossTarget target))
            {
                return Position + Forward * 6f;
            }

            _going.TryGetValue(target.Id, out Vector2 going);
            return Flat(target.Position) + going * (_config.Lead + _config.LeadMore * _done);
        }

        void Turn(Vector2 way, float speed, float dt)
        {
            if (way.sqrMagnitude > 0.01f)
            {
                Heading = Mathf.MoveTowardsAngle(Heading, Toward(way), speed * dt);
            }
        }

        // ---- Between attacks ------------------------------------------------------------------------------------------------

        void Stalk(IReadOnlyList<BossTarget> players)
        {
            _speed = 0f;
            _temper = 0f;
            if (_done < Stage)
            {
                Enter(RamPhase.Leave);
                _landing = false;
                _struck.Clear();
                return;
            }

            Next(players);
            Attack = Order[_step++ % Order.Length];
            _circling = _step % 3 == 0 ? -_circling : _circling;
            Enter(RamPhase.Stalk);
        }

        void TickStalk(float dt, IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, out BossTarget target))
            {
                Next(players);
                Pace(Position + Forward * 3f, _config.WalkSpeed, dt);
                return;
            }

            if (Answers(players))
            {
                return;
            }

            Vector2 at = Flat(target.Position);
            Vector2 off = at - Position;
            bool blocked = _wary > 0f && _court.Between(Position, at);
            float least = Mathf.Lerp(_config.StalkTime, _config.StalkTimeLate, _config.Stages.Length > 0 ? (float)_done / _config.Stages.Length : 0f);
            if (PhaseTime >= least)
            {
                bool faces = Vector2.Angle(Forward, off) < 50f;
                if (Attack == RamAttack.Run && !blocked && off.magnitude >= _config.RunLeast || PhaseTime >= _config.StalkMost && !blocked)
                {
                    Wind();
                    return;
                }

                if (Attack == RamAttack.Sweep && faces && off.magnitude < _config.SweepReach - 0.6f)
                {
                    Sweep();
                    return;
                }

                if (Attack == RamAttack.Stamp && (at - Hooves).magnitude < _config.StampRadius - 0.3f || PhaseTime >= _config.StalkMost + 1.4f)
                {
                    Stamp();
                    return;
                }
            }

            if (Attack == RamAttack.Run && !blocked)
            {
                // Round its target, at the distance it likes to run from.
                Vector2 round = Way(Toward(-off) + 42f * _circling) * _config.RunFrom;
                Pace(_court.Inside(at + round, _config.EdgeKeep), _config.TrotSpeed, dt);
            }
            else
            {
                Pace(at, off.magnitude > 3.4f ? _config.TrotSpeed : _config.WalkSpeed, dt);
            }
        }

        /// <summary>Trots there, the way its nose points, round whatever stands in between.</summary>
        void Pace(Vector2 to, float speed, float dt)
        {
            Vector2 way = to - Position;
            float far = way.magnitude;
            if (far > 0.3f)
            {
                way /= far;
                for (int side = 1; side <= 5 && _court.Ahead(Position, way, WallRoom, Mathf.Min(far, 5f), out _) >= 0; side++)
                {
                    // Try a little to one side, then to the other, then further round.
                    way = Way(Toward((to - Position) / far) + 24f * side * (side % 2 == 0 ? -1f : 1f));
                }

                Turn(way, _config.TurnSpeed, dt);
            }

            float straight = Mathf.Clamp01(Vector2.Dot(way, Forward));
            _speed = Mathf.MoveTowards(_speed, speed * Mathf.Lerp(0.35f, 1f, straight), 26f * dt);
            Position = _court.KeepOut(Position + Forward * (_speed * dt), WallRoom, _config.EdgeKeep);
        }

        /// <summary>Whoever stays behind it, beside it, or cuts at it for too long gets an answer.</summary>
        bool Answers(IReadOnlyList<BossTarget> players)
        {
            bool sore = _temper >= _config.Temper;
            if (sore || _behind >= _config.BehindTime)
            {
                foreach (BossTarget player in players)
                {
                    if (player.Alive && IsBehind(Flat(player.Position), _config.KickReach, _config.KickAngle))
                    {
                        Kicks++;
                        _behind = _temper = _speed = 0f;
                        Enter(RamPhase.Kick);
                        return true;
                    }
                }
            }

            if (sore || _near >= _config.CloseTime)
            {
                Stamp();
                return true;
            }

            return false;
        }

        // ---- Running ----------------------------------------------------------------------------------------------------------

        void Wind()
        {
            Attack = RamAttack.Run;
            _attacks[(int)RamAttack.Run]++;
            _speed = 0f;
            Runs = Mathf.Min(_config.MostRuns, 1 + _done + (Together ? 1 : 0));
            _runsLeft = Runs;
            Enter(RamPhase.Wind);
        }

        void TickWind(float dt, IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, out _))
            {
                Next(players);
            }

            for (int i = 0; i < Runs; i++)
            {
                if (Passed(_config.FirstClick + _config.ClickEvery * i, dt))
                {
                    _events.Add(new RamEvent(RamEventKind.Click, Position, i));
                }
            }

            if (PhaseTime < WindTime - _config.AimLock)
            {
                if (Answers(players))
                {
                    return;
                }

                Turn(Aim(players) - Position, _config.AimTurn, dt);
            }

            if (PhaseTime >= WindTime)
            {
                Launch(players);
            }
        }

        void Launch(IReadOnlyList<BossTarget> players)
        {
            _runsLeft--;
            _struck.Clear();
            _speed = _config.RunSpeed;
            float along = Find(players, out BossTarget target) ? Vector2.Dot(Flat(target.Position) - Position, Forward) : 0f;
            _runLeft = Mathf.Min(Mathf.Max(_config.RunShortest, along + _config.RunBeyond), _court.ToEdge(Position, Forward, _config.EdgeKeep) - BrakeWay);
            _events.Add(new RamEvent(RamEventKind.Launch, Position));
            Enter(RamPhase.Drive);
        }

        float BrakeWay => _config.RunSpeed * _config.BrakeTime * 0.5f;

        void TickDrive(float dt, IReadOnlyList<BossTarget> players)
        {
            if (Go(_config.RunSpeed * dt, players))
            {
                return;
            }

            _runLeft -= _config.RunSpeed * dt;
            if (_runLeft > 0f)
            {
                return;
            }

            if (_runsLeft > 0)
            {
                Next(players);
                Enter(RamPhase.Wheel);
            }
            else
            {
                Enter(RamPhase.Skid);
            }
        }

        /// <summary>It slides to a stop, and still bowls over whoever is there while it is fast.</summary>
        void Brake(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_speed <= 0f)
            {
                return;
            }

            _speed = Mathf.Max(0f, _config.RunSpeed * (1f - PhaseTime / _config.BrakeTime));
            if (_speed > _config.RunSpeed * 0.4f)
            {
                Go(_speed * dt, players);
            }
            else
            {
                Position = _court.KeepOut(Position + Forward * (_speed * dt), WallRoom, _config.EdgeKeep);
            }
        }

        /// <summary>Straight ahead over everyone in its way. Returns whether its horns stuck in a wall.</summary>
        bool Go(float step, IReadOnlyList<BossTarget> players)
        {
            int wall = _court.Ahead(Position, Forward, _config.RunHalfWidth * 0.6f, step + _config.HornReach, out float reached);
            float room = wall >= 0 ? Mathf.Max(0f, reached - _config.HornReach) : step;
            step = Mathf.Min(step, room);
            Vector2 at = Position + Forward * reached;
            Catch(players, step);
            Position = _court.Inside(Position + Forward * step, _config.EdgeKeep);
            if (wall < 0)
            {
                return false;
            }

            _court.Break(wall);
            _events.Add(new RamEvent(RamEventKind.WallBroken, at, wall));
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - at;
                if (player.Alive && off.magnitude < _config.BurstRadius && _struck.Add(player.Id))
                {
                    _hits.Add(new RamHit(player.Id, RamBlow.Stones, Forward));
                }
            }

            Jams++;
            _wary = _config.WaryTime;
            _speed = 0f;
            _runsLeft = 0;
            Enter(RamPhase.Jam);
            return true;
        }

        void Catch(IReadOnlyList<BossTarget> players, float step)
        {
            Vector2 ahead = Forward, right = new Vector2(ahead.y, -ahead.x);
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - Position;
                float along = Vector2.Dot(off, ahead), aside = Vector2.Dot(off, right);
                if (player.Alive && along > -_config.BodyBack * 0.5f && along < _config.HornReach + step && Mathf.Abs(aside) < _config.RunHalfWidth && _struck.Add(player.Id))
                {
                    _hits.Add(new RamHit(player.Id, RamBlow.Run, (ahead + right * (Mathf.Sign(aside) * 0.7f)).normalized));
                }
            }
        }

        // ---- Near it ------------------------------------------------------------------------------------------------------------

        void Stamp()
        {
            Attack = RamAttack.Stamp;
            _attacks[(int)RamAttack.Stamp]++;
            _doubled = _done > 0 || Together;
            _near = _temper = _speed = 0f;
            Enter(RamPhase.Stamp);
        }

        void TickStamp(float dt, IReadOnlyList<BossTarget> players)
        {
            bool rises = PhaseTime < FirstStamp - 0.2f || _doubled && PhaseTime > FirstStamp + 0.25f && PhaseTime < SecondStamp - 0.2f;
            if (rises && Find(players, out BossTarget target))
            {
                Vector2 off = Flat(target.Position) - Position;
                Turn(off, 150f, dt);
                if (off.magnitude > _config.StampAhead + 1f)
                {
                    Position = _court.KeepOut(Position + Forward * (2.6f * dt), WallRoom, _config.EdgeKeep);
                }
            }

            if (Passed(FirstStamp, dt) || _doubled && Passed(SecondStamp, dt))
            {
                Vector2 hooves = Hooves;
                _events.Add(new RamEvent(RamEventKind.Hooves, hooves));
                Crush(players, hooves, _config.StampRadius, RamBlow.Stamp);

                // Stamp shatters nearby cover boulders and calls fresh cover rocks from above.
                float breakRange = _config.StampRadius + 3.4f;
                bool shattered = false;
                for (int w = 0; w < _court.Walls; w++)
                {
                    if (_court.IsStanding(w) && (_court.Centre(w) - hooves).magnitude <= breakRange + _court.HalfLength(w))
                    {
                        if (_court.Break(w))
                        {
                            _events.Add(new RamEvent(RamEventKind.WallBroken, _court.Centre(w), w));
                            shattered = true;
                        }
                    }
                }

                if (shattered && _pendingRockDrop <= 0f)
                {
                    _pendingRockDrop = 1.15f;
                }
            }

            if (PhaseTime >= (_doubled ? TwoStampsTime : OneStampTime))
            {
                Stalk(players);
            }
        }

        void Crush(IReadOnlyList<BossTarget> players, Vector2 at, float radius, RamBlow blow)
        {
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - at;
                if (player.Alive && off.magnitude < radius)
                {
                    _hits.Add(new RamHit(player.Id, blow, off.sqrMagnitude > 0.01f ? off.normalized : Forward));
                }
            }
        }

        void Sweep()
        {
            _attacks[(int)RamAttack.Sweep]++;
            _speed = 0f;
            _struck.Clear();
            Enter(RamPhase.Sweep);
        }

        bool InSweep(Vector2 at, out float angle)
        {
            Vector2 off = at - Position;
            angle = -Vector2.SignedAngle(Forward, off);
            return off.magnitude < _config.SweepReach && Mathf.Abs(angle) <= _config.SweepAngle;
        }

        void TickSweep(float dt, IReadOnlyList<BossTarget> players)
        {
            int swing = Swing;
            if (swing < 0)
            {
                _struck.Clear();
                if (PhaseTime < Swings[1].x && Find(players, out BossTarget target))
                {
                    // It follows a step, so that a step back is not enough.
                    Vector2 off = Flat(target.Position) - Position;
                    Turn(off, 110f, dt);
                    if (off.magnitude > 3f)
                    {
                        Position = _court.KeepOut(Position + Forward * (3f * dt), WallRoom, _config.EdgeKeep);
                    }
                }
            }
            else
            {
                float horns = SwingAngle;
                foreach (BossTarget player in players)
                {
                    if (player.Alive && InSweep(Flat(player.Position), out float angle) && (swing == 0 ? angle >= horns : angle <= horns) && _struck.Add(player.Id))
                    {
                        Vector2 ahead = Forward, right = new Vector2(ahead.y, -ahead.x);
                        _hits.Add(new RamHit(player.Id, RamBlow.Sweep, (ahead * 0.6f + right * (swing == 0 ? -1f : 1f)).normalized));
                    }
                }
            }

            if (PhaseTime >= SweepTime)
            {
                Stalk(players);
            }
        }

        // ---- The avalanche ------------------------------------------------------------------------------------------------------

        void TickLeave(float dt, IReadOnlyList<BossTarget> players)
        {
            if (!_landing)
            {
                Vector2 door = _court.Middle + Vector2.up * (_court.Radius - _config.EdgeKeep);
                Vector2 way = door - Position;
                if (way.magnitude > 0.6f)
                {
                    float before = Vector2.Angle(Forward, way);
                    Turn(way, 420f, dt);
                    _speed = Mathf.MoveTowards(_speed, before < 30f ? _config.LeaveSpeed : 2f, 40f * dt);
                    float step = Mathf.Min(_speed * dt, way.magnitude);
                    if (_speed > _config.LeaveSpeed * 0.6f)
                    {
                        Catch(players, step);
                    }

                    Position = _court.KeepOut(Position + (before < 30f ? way.normalized : Forward) * step, _config.BodyRadius, _config.EdgeKeep);
                    if (PhaseTime < 4f)
                    {
                        return;
                    }
                }

                _landing = true;
                PhaseTime = 0f;
                _from = Position;
                Heading = Toward(_perch - _from);
            }

            Fly(_from, _perch, 0f, _perchHeight);
            if (PhaseTime >= _config.LeapTime)
            {
                Position = _perch;
                Height = _perchHeight;
                Heading = 180f;
                _speed = 0f;
                _sent = 0;
                _stompBeat = 0.85f; // let boulders land first, then stomp rhythmically before avalanche
                _pendingRockDrop = 0f;
                _court.RaiseAll();
                _events.Add(new RamEvent(RamEventKind.WallsRaised, _court.Middle));
                Enter(RamPhase.Above);
            }
        }

        /// <summary>It is off the ground, rather than still on its way to the edge.</summary>
        public bool IsLeaping => Phase == RamPhase.Return || Phase == RamPhase.Leave && _landing;

        void Fly(Vector2 from, Vector2 to, float low, float high)
        {
            float u = Mathf.Clamp01(PhaseTime / _config.LeapTime);
            Position = Vector2.Lerp(from, to, u);
            Height = Mathf.Lerp(low, high, u) + 4f * _config.LeapHeight * u * (1f - u);
        }

        void TickAbove(float dt, IReadOnlyList<BossTarget> players)
        {
            // Boulders fall from the sky first (0..0.9 s); Ram then visibly/audibly stomps while triggering top-to-bottom slides.
            float warning = Mathf.Max(_config.SlideWarning, 2.35f);
            if (PhaseTime >= 0.7f && (_sent < Mathf.Max(1, _config.Slides[Mathf.Min(_done, _config.Slides.Length - 1)] - (Together ? 0 : _config.FewerAlone)) || _slides.Crossing))
            {
                _stompBeat -= dt;
                if (_stompBeat <= 0f)
                {
                    _stompBeat = 0.62f;
                    _events.Add(new RamEvent(RamEventKind.PerchStomp, _perch));
                }
            }

            int slides = Mathf.Max(1, _config.Slides[Mathf.Min(_done, _config.Slides.Length - 1)] - (Together ? 0 : _config.FewerAlone));
            if (_sent < slides && PhaseTime >= warning + _config.SlideEvery * _sent)
            {
                _sent++;
                _slides.Send();
                _events.Add(new RamEvent(RamEventKind.SlideSent, new Vector2(_court.Middle.x, _slides.Start), _sent));
            }

            if (_sent < slides || _slides.Crossing)
            {
                return;
            }

            // Down again, at somebody.
            Next(players);
            _done++;
            _from = Position;
            _to = _court.Inside(Aim(players), _config.EdgeKeep + 1f);
            Heading = Toward(_to - _from);
            Enter(RamPhase.Return);
        }

        void TickReturn(IReadOnlyList<BossTarget> players)
        {
            Fly(_from, _to, _perchHeight, 0f);
            if (PhaseTime >= _config.LeapTime)
            {
                Height = 0f;
                Position = _court.KeepOut(_to, WallRoom, _config.EdgeKeep);
                _events.Add(new RamEvent(RamEventKind.Landed, Position));
                Crush(players, Position, _config.LandRadius, RamBlow.Landing);
                Stalk(players);
            }
        }

        /// <summary>Where it will come down; only while it is in the air.</summary>
        public Vector2 LandsAt => _to;

        /// <summary>Moves the avalanche on. Returns the ids of the players it caught.</summary>
        public IReadOnlyList<int> TickSlides(float dt, IReadOnlyList<BossTarget> players) => _slides.Tick(dt, players);
    }
}
