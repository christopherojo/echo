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

        /// <summary>Between two different attacks in a row: it slides to a stop if it was running and comes straight at whoever is next.</summary>
        Shift,

        /// <summary>Several attacks in a row are over, and the last left no opening of its own: its spring has run out. Open.</summary>
        Pant,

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

        /// <summary>A rock from above.</summary>
        Rock,

        /// <summary>A boulder from above, as long as a wall.</summary>
        Boulder,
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

        /// <summary>The slope gives way: boulders come down where walls are missing, each somewhere else than the last time.</summary>
        BouldersCalled,

        /// <summary>One of them, or a small rock (index -1), breaks loose above that place, and hits the ground there.</summary>
        RockLoose,
        RockDown,
        SlideSent,

        /// <summary>The Ram stomps on the perch to trigger the downhill avalanche.</summary>
        PerchStomp,

        /// <summary>The first swing of its horns was parried: it is held off, and they come back all the same.</summary>
        Stopped,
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
    /// hooves, whoever stays behind it its hind ones. What it shakes loose falls where it will: rocks that hurt, boulders that
    /// give cover again. At two points of the fight it leaves for the slope and the avalanche crosses the court. Only the
    /// sideways swing of its horns can be parried, and only the way back fells it (N305, N306). Up to five attacks follow one
    /// another without a rest (N351), each run counting as one. Its horns stay true all the same: it runs as often as they
    /// clicked, then something else follows or it rests, never more runs. A parry that fells it, a wall and the avalanche end
    /// such a row.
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

        /// <summary>Whoever stands this near to a boulder's middle line as it lands is under it (m), and half a body more.</summary>
        const float BoulderHalfDepth = 1.1f, BodyRoom = 0.35f;

        readonly RamConfig _config;
        readonly RamCourt _court;
        readonly SnowSlides _slides;
        readonly RockFall _rocks = new RockFall();
        readonly System.Random _chance;
        readonly System.Random _rowChance;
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
        int _same;
        float _speed;
        float _runLeft;
        float _wary;
        readonly BossPatience _near = new BossPatience();
        readonly BossPatience _behind = new BossPatience();
        readonly BossPatience _temper = new BossPatience();
        readonly BossPrey _prey = new BossPrey();
        int _standing;
        float _bouldersIn;
        float _stompBeat;
        bool _doubled;
        bool _landing;
        bool _sliding;
        Vector2 _from;
        Vector2 _to;

        /// <param name="perch">Where on the slope it waits (x, z), and how high above the court that is.</param>
        /// <param name="seed">Where rocks come down depends on it; the scene gives another one for every fight.</param>
        public RamBrain(RamConfig config, RamCourt court, Vector2 perch, float perchHeight, int seed = 5)
        {
            _chance = new System.Random(seed);
            _rowChance = new System.Random(seed ^ 0x351);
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

        /// <summary>How many attacks it does before it rests.</summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>Its last run still carries it on, while it comes round to whoever is next.</summary>
        public bool IsSliding => Phase == RamPhase.Shift && _sliding;

        /// <summary>How long it stands and sways after its last run, and after a row that left no other opening.</summary>
        public float SkidFor => _config.SkidOpen * Chain.OpenShare * (_standing > 2 ? _config.ManyOpen : 1f);

        /// <summary>Whom it is after; -1 for nobody.</summary>
        public int TargetId => _targetId;

        /// <summary>How often it will run this time.</summary>
        public int Runs { get; private set; }

        /// <summary>Set by the owner from what is left of its health.</summary>
        public float HealthLeft { get; set; }

        /// <summary>Set by the owner as the fight begins: two play.</summary>
        public bool Together { get; set; }

        /// <summary>
        /// Set by the owner as the fight begins: how much denser it is than one for four (<see cref="Session.Difficulty.Pressure"/>). Each run then
        /// shakes so many rocks loose near those it is not after.
        /// </summary>
        public int Pressure { get; set; }

        public SnowSlides Slides => _slides;
        public RockFall Rocks => _rocks;
        public IReadOnlyList<RamEvent> Events => _events;
        public int Attacks(RamAttack kind) => _attacks[(int)kind];
        public int Kicks { get; private set; }

        /// <summary>First swings that were parried, for tests and tuning.</summary>
        public int Stops { get; private set; }
        public int Jams { get; private set; }
        public int Avalanches => _done;

        /// <summary>
        /// On open ground, with no slope to climb: no wall stands there at first, boulders fall soon after it has come, and where an avalanche
        /// would begin it goes straight on, with stones coming loose and a boulder for each that is broken.
        /// </summary>
        public bool StaysDown { get; set; }

        /// <summary>A second stamp follows the first.</summary>
        public bool StampsTwice => _doubled;

        /// <summary>Every blow counts, wherever it lands.</summary>
        public bool IsOpen => Phase == RamPhase.Skid && PhaseTime > SkidLeast || Phase == RamPhase.Jam || Phase == RamPhase.Reel || Phase == RamPhase.Pant && PhaseTime > SkidLeast;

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
            for (int wall = 0; StaysDown && wall < _court.Walls; wall++)
            {
                _court.Break(wall);
            }

            _slides.Clear();
            _rocks.Clear();
            _events.Clear();
            _hits.Clear();
            _lastSeen.Clear();
            _going.Clear();
            System.Array.Clear(_attacks, 0, _attacks.Length);
            Position = _court.Middle;
            Heading = 180f;
            Height = 0f;
            HealthLeft = 1f;
            Kicks = Jams = Stops = 0;
            _targetId = -1;
            _cursor = _step = _runsLeft = _done = _sent = _same = 0;
            _speed = _wary = _bouldersIn = _stompBeat = 0f;
            _near.Clear();
            _behind.Clear();
            _temper.Clear();
            _prey.Clear();
            Chain.End();
            Enter(RamPhase.Buried);
        }

        /// <summary>The fight begins with so much of its health: in the form that begins there, and not with what comes at the end of those before it.</summary>
        public void GoOnFrom(float left)
        {
            HealthLeft = left;
            _done = Mathf.Max(0, Stage - 1);
        }

        public void Begin()
        {
            if (Phase == RamPhase.Buried)
            {
                Enter(RamPhase.Rise);
                if (StaysDown)
                {
                    BouldersIn(_config.BoulderWait);
                }
            }
        }

        /// <summary>Its health is gone.</summary>
        public void Fold()
        {
            _slides.Clear();
            _rocks.Clear();
            _speed = 0f;
            Height = 0f;
            Chain.End();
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
        /// <param name="by">Whose blow it was; -1 if nobody knows.</param>
        public void Hurt(float damage, int by = -1)
        {
            if (!IsOpen)
            {
                _temper.Add(by, damage);
            }
        }

        /// <summary>Somebody parried its horns. The first time that only holds it off; on their way back it falls to its knees.</summary>
        public void Parried()
        {
            if (Phase != RamPhase.Sweep)
            {
                return;
            }

            if (PhaseTime < Swings[1].x)
            {
                Stops++;
                _events.Add(new RamEvent(RamEventKind.Stopped, Position));
                return;
            }

            _speed = 0f;
            Chain.End();
            Enter(RamPhase.Reel);
        }

        /// <summary>How soon its whole body or its hooves reach a player there: no parry holds either (N306). -1 for not at all.</summary>
        public float TimeToHeavy(Vector3 player)
        {
            Vector2 at = Flat(player), off = at - Position;
            switch (Phase)
            {
                case RamPhase.Wind:
                    return RunsInto(off, WindTime - PhaseTime, _config.RunSpeed, _court.ToEdge(Position, Forward, _config.EdgeKeep));
                case RamPhase.Wheel when _speed <= 0f:
                    return RunsInto(off, _config.WheelTime - PhaseTime, _config.RunSpeed, _court.ToEdge(Position, Forward, _config.EdgeKeep));
                case RamPhase.Drive:
                    return RunsInto(off, 0f, _config.RunSpeed, _runLeft + BrakeWay);
                case RamPhase.Leave when !_landing && _speed > _config.LeaveSpeed * 0.6f:
                    return RunsInto(off, 0f, _speed, _config.HornReach * 2f);
                case RamPhase.Stamp:
                    return (at - Hooves).magnitude >= _config.StampRadius ? -1f : PhaseTime < FirstStamp ? Before(FirstStamp) : _doubled ? Before(SecondStamp) : -1f;
                case RamPhase.Kick:
                    return IsBehind(at, _config.KickReach, _config.KickAngle) ? Before(KickAt) : -1f;
                case RamPhase.Return:
                    return (at - _to).magnitude < _config.LandRadius ? Before(_config.LeapTime) : -1f;
                default:
                    return -1f;
            }
        }

        float Before(float moment) => moment > PhaseTime ? moment - PhaseTime : -1f;

        /// <summary>When its lowered horns are there, on the line it points along now and with nothing in between.</summary>
        float RunsInto(Vector2 off, float starts, float speed, float far)
        {
            float along = Vector2.Dot(off, Forward), aside = Mathf.Abs(off.x * Forward.y - off.y * Forward.x);
            float gap = Mathf.Max(0f, along - _config.HornReach);
            if (along <= 0f || aside >= _config.RunHalfWidth || gap > far || _court.Ahead(Position, Forward, _config.RunHalfWidth * 0.6f, along, out _) >= 0)
            {
                return -1f;
            }

            return Mathf.Max(0f, starts) + gap / speed;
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
            TickRocks(dt, players);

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
                case RamPhase.Shift:
                    TickShift(dt, players);
                    break;
                case RamPhase.Pant:
                    if (PhaseTime >= SkidFor)
                    {
                        Stalk(players);
                    }

                    break;
                case RamPhase.Skid:
                    Brake(dt, players);
                    if (PhaseTime >= SkidFor)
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
                        Over(players);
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
            _standing = _near.Standing = _behind.Standing = _temper.Standing = BossPrey.Standing(players);
            foreach (BossTarget player in players)
            {
                Vector2 at = Flat(player.Position);
                if (_lastSeen.TryGetValue(player.Id, out Vector2 was))
                {
                    _going.TryGetValue(player.Id, out Vector2 going);
                    _going[player.Id] = Vector2.Lerp(going, Vector2.ClampMagnitude((at - was) / dt, 8f), 1f - Mathf.Exp(-14f * dt));
                }

                _lastSeen[player.Id] = at;
                _near.See(player.Id, player.Alive && (at - Position).magnitude < _config.CloseRange);
                _behind.See(player.Id, player.Alive && IsBehind(at, _config.KickReach * 0.85f, _config.KickAngle * 0.85f));
            }

            bool onGuard = Phase == RamPhase.Stalk || Phase == RamPhase.Wind;
            _near.Tick(dt, onGuard);
            _behind.Tick(dt, onGuard);
        }

        bool IsBehind(Vector2 at, float reach, float angle)
        {
            Vector2 off = at - Position;
            return off.magnitude < reach && Vector2.Angle(-Forward, off) < angle;
        }

        /// <summary>Its hind hooves would reach somebody.</summary>
        bool SomebodyIsBehind(IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive && IsBehind(Flat(player.Position), _config.KickReach, _config.KickAngle))
                {
                    return true;
                }
            }

            return false;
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

        /// <summary>
        /// Everyone living has their turn. Of three or four whoever helps somebody up comes first, then whoever was left alone longest: what it
        /// does after its runs, and where, is no turn of theirs.
        /// </summary>
        void Next(IReadOnlyList<BossTarget> players)
        {
            if (BossPrey.Helps(players, out _targetId))
            {
                _prey.Had(_targetId);
                return;
            }

            if (players.Count > 2)
            {
                _targetId = _prey.LeftAlone(players, Position, out BossTarget next) ? next.Id : -1;
                _prey.Had(_targetId);
                return;
            }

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
            _temper.Clear();
            Chain.End();
            if (_done < Stage && StaysDown)
            {
                _done = Stage;
                Shake(RocksNow, players);
                CallBoulders(players);
            }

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
                Pace(Position + Forward * 3f, _config.WalkSpeed, _config.TurnSpeed, dt);
                return;
            }

            if (Answers(players))
            {
                return;
            }

            Vector2 at = Flat(target.Position);
            Vector2 off = at - Position;
            bool blocked = _wary > 0f && _court.Between(Position, at);
            float least = BossNumbers.Rest(Mathf.Lerp(_config.StalkTime, _config.StalkTimeLate, _config.Stages.Length > 0 ? (float)_done / _config.Stages.Length : 0f));
            float most = BossNumbers.Rest(_config.StalkMost);
            if (PhaseTime >= least)
            {
                bool faces = Vector2.Angle(Forward, off) < 50f;
                if (Attack == RamAttack.Run && !blocked && off.magnitude >= _config.RunLeast || PhaseTime >= most && !blocked)
                {
                    Wind();
                    return;
                }

                if (Attack == RamAttack.Sweep && faces && off.magnitude < _config.SweepReach - 0.6f)
                {
                    Sweep();
                    return;
                }

                if (Attack == RamAttack.Stamp && (at - Hooves).magnitude < _config.StampRadius - 0.3f || PhaseTime >= most + 1.4f)
                {
                    Stamp();
                    return;
                }
            }

            if (Attack == RamAttack.Run && !blocked)
            {
                // Round its target, at the distance it likes to run from.
                Vector2 round = Way(Toward(-off) + 42f * _circling) * _config.RunFrom;
                Pace(_court.Inside(at + round, _config.EdgeKeep), _config.TrotSpeed, _config.TurnSpeed, dt);
            }
            else
            {
                Pace(at, off.magnitude > 3.4f ? _config.TrotSpeed : _config.WalkSpeed, _config.TurnSpeed, dt);
            }
        }

        /// <summary>Trots there, the way its nose points, round whatever stands in between.</summary>
        void Pace(Vector2 to, float speed, float turn, float dt)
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

                Turn(way, turn, dt);
            }

            float straight = Mathf.Clamp01(Vector2.Dot(way, Forward));
            _speed = Mathf.MoveTowards(_speed, speed * Mathf.Lerp(0.35f, 1f, straight), 26f * dt);
            Position = _court.KeepOut(Position + Forward * (_speed * dt), WallRoom, _config.EdgeKeep);
        }

        /// <summary>Whoever stays behind it, beside it, or cuts at it for too long gets an answer.</summary>
        bool Answers(IReadOnlyList<BossTarget> players)
        {
            bool sore = _temper.IsOver(_config.Temper);
            if ((sore || _behind.IsOver(_config.BehindTime)) && SomebodyIsBehind(players))
            {
                Kick();
                return true;
            }

            if (sore || _near.IsOver(_config.CloseTime))
            {
                Stamp();
                return true;
            }

            return false;
        }

        void Kick()
        {
            Kicks++;
            _behind.Clear();
            _temper.Clear();
            _speed = 0f;
            _same = 0;
            Count();
            Enter(RamPhase.Kick);
        }

        // ---- Several attacks in a row (N351) --------------------------------------------------------------------------------

        void Count(RamAttack attack)
        {
            _same = Phase == RamPhase.Shift && attack == Attack ? _same + 1 : 1;
            Attack = attack;
            _attacks[(int)attack]++;
            Count();
        }

        /// <summary>An attack begins: the next of its row, or the first of a new one. What takes the place of runs it was only winding up for belongs to those.</summary>
        void Count()
        {
            if (Phase == RamPhase.Stalk || Phase == RamPhase.Shift)
            {
                Chain.Attack((float)_rowChance.NextDouble());
            }
        }

        /// <summary>Another attack follows the one that is over. A new part of the fight ends every row.</summary>
        bool RowGoesOn()
        {
            if (Chain.GoesOn && _done < Stage)
            {
                Chain.End();
            }

            return Chain.GoesOn;
        }

        /// <summary>An attack is over that leaves no opening of its own: the next one of its row follows, or it rests.</summary>
        void Over(IReadOnlyList<BossTarget> players)
        {
            bool several = Chain.Begun > 1;
            if (RowGoesOn())
            {
                Shift(players);
            }
            else if (several)
            {
                Pant();
            }
            else
            {
                Stalk(players);
            }
        }

        void Shift(IReadOnlyList<BossTarget> players)
        {
            _sliding = _speed > 0f;
            _temper.Clear();
            if (_sliding)
            {
                Nearest(players);
            }
            else
            {
                Next(players);
            }

            Enter(RamPhase.Shift);
            if (!_sliding && _same > 0 && SomebodyIsBehind(players))
            {
                Kick();
            }
        }

        void Pant()
        {
            Chain.End();
            _speed = 0f;
            Enter(RamPhase.Pant);
        }

        /// <summary>
        /// After its runs it goes for whoever is nearest: only its horns and its hooves follow then. Of three or four for whoever of those it can
        /// get to was left alone longest; the same one always ends up nearest otherwise.
        /// </summary>
        void Nearest(IReadOnlyList<BossTarget> players)
        {
            if (_standing > 2 && _prey.LeftAlone(players, Position, out BossTarget next, within: _config.RowSpeed * _config.RowWait * 0.7f))
            {
                _targetId = next.Id;
                _prey.Had(_targetId);
                return;
            }

            float least = float.MaxValue;
            foreach (BossTarget player in players)
            {
                float far = (Flat(player.Position) - Position).magnitude;
                if (player.Alive && far < least)
                {
                    least = far;
                    _targetId = player.Id;
                }
            }
        }

        /// <summary>It comes round to its target and straight at it, only until something fits.</summary>
        void TickShift(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_sliding)
            {
                Brake(dt, players);
                if (Phase != RamPhase.Shift)
                {
                    return; // its horns stick in a wall
                }

                _sliding = _speed > 0f;
            }

            if (!_sliding && (PhaseTime > _config.RowWait || !RowGoesOn()))
            {
                Pant();
                return;
            }

            if (!Find(players, out BossTarget target))
            {
                Next(players);
                return;
            }

            Vector2 at = Flat(target.Position), off = at - Position;
            if (_sliding)
            {
                Turn(off, _config.WheelTurn, dt);
            }
            else if (PhaseTime < Chain.Beat || !Follows(at))
            {
                Pace(at, off.magnitude > 3.4f ? _config.RowSpeed : _config.WalkSpeed, _config.WheelTurn, dt);
            }
        }

        /// <summary>
        /// Goes on with what comes next in its order and fits; with the same as before only if nothing else does, and never a third
        /// time. It never winds up straight after its runs: the clicks have said how many there are.
        /// </summary>
        bool Follows(Vector2 at)
        {
            for (int i = 0; i < Order.Length * 2; i++)
            {
                RamAttack next = Order[(_step + i) % Order.Length];
                bool again = i >= Order.Length, same = _same > 0 && next == Attack;
                if (same != again || again && (_same >= 2 || next == RamAttack.Run) || !Fits(next, at))
                {
                    continue;
                }

                _step += i % Order.Length + 1;
                switch (next)
                {
                    case RamAttack.Run:
                        Wind();
                        break;
                    case RamAttack.Sweep:
                        Sweep();
                        break;
                    default:
                        Stamp();
                        break;
                }

                return true;
            }

            return false;
        }

        /// <summary>It can do that from where it stands, without going anywhere first.</summary>
        bool Fits(RamAttack attack, Vector2 at)
        {
            Vector2 off = at - Position;
            return attack switch
            {
                RamAttack.Run => off.magnitude >= _config.RunLeast && !(_wary > 0f && _court.Between(Position, at)),
                RamAttack.Sweep => off.magnitude < _config.SweepReach - 0.6f && Vector2.Angle(Forward, off) < 50f,
                _ => (at - Hooves).magnitude < _config.StampRadius - 0.3f,
            };
        }

        // ---- Running ----------------------------------------------------------------------------------------------------------

        void Wind()
        {
            Count(RamAttack.Run);
            _speed = 0f;
            Runs = Mathf.Min(_config.MostRuns, 1 + _done + (Together ? 1 : 0) + (_standing > 2 ? 1 : 0));
            if (Chain.Begun > 1)
            {
                // Within a row no more than are left of it, and its horns click no more often either.
                Runs = Mathf.Min(Runs, 1 + Chain.Length - Chain.Begun);
            }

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
            if (_standing > 2)
            {
                Shake(Pressure, players);
            }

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
                if (Chain.GoesOn)
                {
                    Chain.Attack(0f); // each run is one attack of the row
                }

                Next(players);
                Enter(RamPhase.Wheel);
            }
            else if (RowGoesOn())
            {
                Shift(players);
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
            BouldersIn(_config.BoulderWait);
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
            Chain.End();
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
            Count(RamAttack.Stamp);
            _doubled = _done > 0 || Together;
            _near.Clear();
            _temper.Clear();
            _speed = 0f;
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
                Shake(RocksNow, players);

                // The walls near it burst under the blow.
                float breakRange = _config.StampRadius + 3.4f;
                for (int w = 0; w < _court.Walls; w++)
                {
                    if (_court.IsStanding(w) && (_court.Centre(w) - hooves).magnitude <= breakRange + _court.HalfLength(w))
                    {
                        _court.Break(w);
                        _events.Add(new RamEvent(RamEventKind.WallBroken, _court.Centre(w), w));
                        BouldersIn(_config.BoulderWait);
                    }
                }
            }

            if (PhaseTime >= (_doubled ? TwoStampsTime : OneStampTime))
            {
                Over(players);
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
            Count(RamAttack.Sweep);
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
                Over(players);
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
                _stompBeat = 0.85f; // the boulders land first, then it stomps until the snow comes
                Enter(RamPhase.Above);
                CallBoulders(players);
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
            float warning = Mathf.Max(_config.SlideWarning, _config.BoulderFall + 1.4f); // time to reach the lee of what came down
            if (PhaseTime >= 0.7f && (_sent < Mathf.Max(1, _config.Slides[Mathf.Min(_done, _config.Slides.Length - 1)] - (Together ? 0 : _config.FewerAlone)) || _slides.Crossing))
            {
                _stompBeat -= dt;
                if (_stompBeat <= 0f)
                {
                    _stompBeat = 0.62f;
                    _events.Add(new RamEvent(RamEventKind.PerchStomp, _perch));
                    if (!_slides.Crossing && _sent > 0)
                    {
                        Shake(1, players);
                    }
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
                Shake(RocksNow, players);
                BouldersIn(_config.BoulderWait);
                Stalk(players);
            }
        }

        // ---- What comes down from above -----------------------------------------------------------------------------------------

        void BouldersIn(float wait)
        {
            if (_bouldersIn <= 0f)
            {
                _bouldersIn = wait;
            }
        }

        void TickRocks(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_bouldersIn > 0f)
            {
                _bouldersIn -= dt;
                if (_bouldersIn <= 0f && _court.StandingWalls < _court.Walls && Phase != RamPhase.Above && Phase != RamPhase.Leave)
                {
                    CallBoulders(players);
                }
            }

            foreach (RockFall.Rock rock in _rocks.Tick(dt))
            {
                if (rock.IsBoulder)
                {
                    _court.Land(rock.Wall, rock.At, rock.Yaw);
                    foreach (BossTarget player in players)
                    {
                        Vector2 at = Flat(player.Position);
                        if (player.Alive && _court.Off(rock.Wall, at) < BoulderHalfDepth + BodyRoom)
                        {
                            Vector2 off = at - rock.At;
                            _hits.Add(new RamHit(player.Id, RamBlow.Boulder, off.sqrMagnitude > 0.01f ? off.normalized : Vector2.down));
                        }
                    }
                }
                else
                {
                    Crush(players, rock.At, rock.Radius, RamBlow.Rock);
                }

                _events.Add(new RamEvent(RamEventKind.RockDown, rock.At, rock.Wall));
                if (rock.IsBoulder && Height < 1f && _court.Off(rock.Wall, Position) < WallRoom)
                {
                    // It ran under it: the boulder bursts on its back.
                    _court.Break(rock.Wall);
                    _events.Add(new RamEvent(RamEventKind.WallBroken, rock.At, rock.Wall));
                    BouldersIn(_config.BoulderWait);
                }
            }
        }

        /// <summary>One boulder for every wall that is missing, each at a place of its own.</summary>
        void CallBoulders(IReadOnlyList<BossTarget> players)
        {
            _bouldersIn = 0f;
            _events.Add(new RamEvent(RamEventKind.BouldersCalled, _court.Middle));
            float late = 0f;
            for (int wall = 0; wall < _court.Walls; wall++)
            {
                if (_court.IsStanding(wall) || _rocks.Replaces(wall))
                {
                    continue;
                }

                Vector2 at = Place(_config.BoulderFromEdge, _config.BouldersApart, _config.BoulderFromPlayers, players);
                float yaw = Mathf.Lerp(-_config.BoulderTurn, _config.BoulderTurn, (float)_chance.NextDouble());
                _rocks.Drop(at, _court.HalfLength(wall), _config.BoulderFall, late, wall, yaw);
                _events.Add(new RamEvent(RamEventKind.RockLoose, at, wall));
                late += _config.BoulderEvery;
            }
        }

        /// <summary>So many come loose with a stamp; with three or four on their feet one more for each beyond two.</summary>
        int RocksNow => _config.RocksPerStamp + _done + Mathf.Max(0, _standing - 2);

        /// <summary>
        /// Small rocks come loose: every other one near somebody, the rest anywhere. With three or four on their feet there is one near each of
        /// those it is not after: whoever stands apart has something to look out for too.
        /// </summary>
        void Shake(int rocks, IReadOnlyList<BossTarget> players)
        {
            for (int i = 0; i < rocks; i++)
            {
                Vector2 at = _court.Middle;
                for (int tries = 0; tries < 12; tries++)
                {
                    at = (i % 2 == 0 || i < _standing - 1 && _standing > 2) && Someone(players, i, out Vector2 near) ? near + Anywhere(2.8f) : _court.Middle + Anywhere(_court.Radius - 1.6f);
                    at = _court.Inside(at, 1.2f);
                    if (_rocks.IsFree(at, _config.RockRadius))
                    {
                        break;
                    }
                }

                _rocks.Drop(at, _config.RockRadius, _config.RockTime, i * _config.RockEvery);
                _events.Add(new RamEvent(RamEventKind.RockLoose, at, -1));
            }
        }

        /// <summary>Somebody by chance; with three or more on their feet those it is not after in turn.</summary>
        bool Someone(IReadOnlyList<BossTarget> players, int turn, out Vector2 at)
        {
            at = default;
            if (_standing > 2)
            {
                turn %= _standing - 1;
                foreach (BossTarget player in players)
                {
                    if (player.Alive && player.Id != _targetId && turn-- == 0)
                    {
                        at = Flat(player.Position);
                        return true;
                    }
                }
            }

            int from = players.Count > 0 ? _chance.Next(players.Count) : 0;
            for (int i = 0; i < players.Count; i++)
            {
                BossTarget player = players[(from + i) % players.Count];
                if (player.Alive)
                {
                    at = Flat(player.Position);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Evenly spread over a round place.</summary>
        Vector2 Anywhere(float radius) => Way((float)_chance.NextDouble() * 360f) * (radius * Mathf.Sqrt((float)_chance.NextDouble()));

        /// <summary>The roomiest of some chance places: away from the edge, the walls, the players and itself.</summary>
        Vector2 Place(float fromEdge, float apart, float fromPlayers, IReadOnlyList<BossTarget> players)
        {
            Vector2 best = _court.Middle;
            float most = float.MinValue;
            for (int tries = 0; tries < 40; tries++)
            {
                Vector2 at = _court.Middle + Anywhere(_court.Radius - fromEdge);
                float room = Height < 1f ? (at - Position).magnitude - _config.HornReach - 2f : 10f;
                for (int wall = 0; wall < _court.Walls; wall++)
                {
                    room = _court.IsStanding(wall) ? Mathf.Min(room, (at - _court.Centre(wall)).magnitude - apart) : room;
                }

                foreach (RockFall.Rock rock in _rocks.Falling)
                {
                    room = rock.IsBoulder ? Mathf.Min(room, (at - rock.At).magnitude - apart) : room;
                }

                foreach (BossTarget player in players)
                {
                    room = player.Alive ? Mathf.Min(room, (at - Flat(player.Position)).magnitude - fromPlayers) : room;
                }

                if (room > most)
                {
                    most = room;
                    best = at;
                }

                if (room >= 0f)
                {
                    break;
                }
            }

            return best;
        }

        /// <summary>Where it will come down; only while it is in the air.</summary>
        public Vector2 LandsAt => _to;

        /// <summary>Moves the avalanche on. Returns the ids of the players it caught.</summary>
        public IReadOnlyList<int> TickSlides(float dt, IReadOnlyList<BossTarget> players) => _slides.Tick(dt, players);
    }
}
