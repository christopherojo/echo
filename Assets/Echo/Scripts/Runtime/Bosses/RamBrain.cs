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

        /// <summary>Its horns spin like a clock's wheels: it draws everybody in, then lets go with a blast of snow.</summary>
        Gale,

        /// <summary>It strikes twelve (<see cref="RamToll"/>).</summary>
        Toll,

        /// <summary>It bellows, and its echo steps out of it for the first time.</summary>
        Part,

        /// <summary>Parried: on its knees. Open.</summary>
        Reel,

        /// <summary>One opening has cost it enough: it tears itself loose, and is not open any more.</summary>
        Shrug,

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
        Gale,
        Twelve,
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

        /// <summary>The snow its horns let go.</summary>
        Blast,

        /// <summary>While it strikes twelve: its horns, which a parry holds, and its hooves, which none does.</summary>
        TollHorns,
        TollHooves,

        /// <summary>The snow it throws up beside its line, in the last part.</summary>
        Furrow,

        /// <summary>Its echo's run.</summary>
        Echo,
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

        /// <summary>It stomps on its perch, to break the slope loose; the number says the how manieth it is.</summary>
        PerchStomp,

        /// <summary>One of the twelve quick clicks before it strikes twelve.</summary>
        Notch,

        /// <summary>One of the twelve strokes (0 to 11): its horns begin to swing, or its hooves strike.</summary>
        Stroke,

        /// <summary>Its horns begin to spin, and let go.</summary>
        GaleRises,
        Blast,

        /// <summary>Its echo steps out of it for the first time.</summary>
        EchoParted,

        /// <summary>Its echo's horns click once: it is about to run. It runs. It breaks to pieces, on a wall or (index -1) because the ram fell.</summary>
        EchoClick,
        EchoRuns,
        EchoBroke,

        /// <summary>One opening has cost it enough: it tears itself loose.</summary>
        TornLoose,

        /// <summary>The first swing of its horns was parried: it is held off, and they come back all the same.</summary>
        Stopped,
    }

    public readonly struct RamEvent
    {
        public readonly RamEventKind Kind;
        public readonly Vector2 At;

        /// <summary>The wall, or the number of the click, the stomp or the stroke.</summary>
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
    /// Its wind draws everybody in and throws them out again (RamBrain.Gale). From the second part on it strikes twelve
    /// (RamBrain.Toll), and its echo runs with it (RamBrain.Echo); in the last its runs throw snow to both sides
    /// (<see cref="RamFurrow"/>). No opening costs it more than a share of its health, and no part of the fight can be skipped.
    /// </summary>
    public sealed partial class RamBrain
    {
        // From the clips of Art/Blender/Claude/ClockhornRam (30 frames a second).
        public const float RiseTime = 96 / 30f;
        const float FirstStamp = 24 / 30f, SecondStamp = 48 / 30f, OneStampTime = 34 / 30f, TwoStampsTime = 66 / 30f;
        const float SweepTime = 64 / 30f, KickAt = 16 / 30f, KickTime = 38 / 30f;
        static readonly Vector2[] Swings = { new Vector2(17 / 30f, 24 / 30f), new Vector2(37 / 30f, 45 / 30f) };

        // What comes next, in the first part and after it. Plain runs are only one in four of it.
        static readonly RamAttack[] First = { RamAttack.Run, RamAttack.Stamp, RamAttack.Gale, RamAttack.Sweep, RamAttack.Run, RamAttack.Sweep, RamAttack.Stamp, RamAttack.Sweep };
        static readonly RamAttack[] Later = { RamAttack.Run, RamAttack.Sweep, RamAttack.Twelve, RamAttack.Stamp, RamAttack.Run, RamAttack.Gale, RamAttack.Sweep, RamAttack.Stamp };

        /// <summary>It goes for somebody who drinks with one of these, whichever fits first.</summary>
        static readonly RamAttack[] ForDrinkers = { RamAttack.Run, RamAttack.Sweep, RamAttack.Stamp };

        /// <summary>A sweep is held back with its horns drawn out to one side, before the first swing or before the way back (s).</summary>
        const float FirstHold = 16 / 30f, SecondHold = 31 / 30f;

        /// <summary>After its sweep it waits so long for whoever swept past to stay or to leave (s).</summary>
        const float EndingWait = 0.6f;

        /// <summary>So little beyond the mark its health stops until the part that begins there has begun.</summary>
        const float PastMark = 0.001f;

        /// <summary>As it wakes it looks round for them after this share of the time, and faces them so long before it is up (s).</summary>
        const float NoticesAt = 1 / 3f, FacesBefore = 0.35f;
        const float WallRoom = 2f, SkidLeast = 0.25f;

        /// <summary>So many quick stomps announce every avalanche after the first.</summary>
        const int MoreStomps = 3;

        /// <summary>Whoever stands this near to a boulder's middle line as it lands is under it (m), and half a body more.</summary>
        const float BoulderHalfDepth = 1.1f, BodyRoom = 0.35f;

        readonly RamConfig _config;
        readonly RamCourt _court;
        readonly SnowSlides _slides;
        readonly RockFall _rocks = new RockFall();
        readonly System.Random _chance;
        readonly System.Random _rowChance;
        readonly System.Random _trickChance;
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
        readonly RamFurrow _furrow;
        readonly HashSet<int> _drinks = new HashSet<int>();

        /// <summary>What happened between two ticks (somebody struck it): the next one tells it.</summary>
        readonly List<RamEvent> _told = new List<RamEvent>();
        int _thirsty = -1;
        int _standing;
        float _bouldersIn;
        int _stomps;
        float _hang;
        float _hangAt;
        float _lost;
        bool _spent;

        /// <summary>Its order came to the twelve strokes within a row, where they have no place: it begins the next row with them.</summary>
        bool _owesTwelve;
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
            _trickChance = new System.Random(seed ^ 0x411);
            _config = config;
            _court = court;
            _perch = perch;
            _perchHeight = perchHeight;
            _slides = new SnowSlides(config, court);
            _furrow = new RamFurrow(config, court);
            Echo = new RamEcho(config, court);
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

        /// <summary>How long it stands open once its spring has run out: after a row that left no other opening, longer once it has struck twelve.</summary>
        public float PantFor => _spent ? _config.TollOpen * (_standing > 2 ? _config.ManyOpen : 1f) : SkidFor;

        /// <summary>Whom it is after; -1 for nobody.</summary>
        public int TargetId => _targetId;

        /// <summary>How often it will run this time.</summary>
        public int Runs { get; private set; }

        /// <summary>Set by the owner from what is left of its health.</summary>
        public float HealthLeft { get; set; }

        /// <summary>Set by the owner: the height of the court's floor.</summary>
        public float Floor { get; set; }

        /// <summary>Set by the owner as the fight begins: two play.</summary>
        public bool Together { get; set; }

        /// <summary>
        /// Set by the owner as the fight begins: how much denser it is than one for four (<see cref="Session.Difficulty.Pressure"/>). Each run then
        /// shakes so many rocks loose near those it is not after.
        /// </summary>
        public int Pressure { get; set; }

        public SnowSlides Slides => _slides;
        public RockFall Rocks => _rocks;
        public RamFurrow Furrow => _furrow;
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

        /// <summary>Every blow counts, wherever it lands. Not any more once the next part of the fight is due.</summary>
        public bool IsOpen => !IsDue && ((Phase == RamPhase.Skid || Phase == RamPhase.Pant) && PhaseTime > SkidLeast || Phase == RamPhase.Jam || Phase == RamPhase.Reel);

        /// <summary>It is in the court, where it can be struck.</summary>
        public bool IsThere => Phase != RamPhase.Buried && Phase != RamPhase.Rise && Phase != RamPhase.Above && Phase != RamPhase.Folded && Height < 1.2f;

        /// <summary>The next part of the fight begins as soon as it is free.</summary>
        bool IsDue => _done < Stage;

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
        public float SwingAngle => Phase == RamPhase.Toll ? TollAngle : HornsAt(Mathf.Max(0, Swing));

        float HornsAt(int swing)
        {
            float u = Mathf.Clamp01((PhaseTime - Swings[swing].x) / (Swings[swing].y - Swings[swing].x));
            return Mathf.Lerp(_config.SweepAngle, -_config.SweepAngle, swing == 1 ? 1f - u : u);
        }

        /// <summary>
        /// How long the wind-up it is in takes at its usual speed (s), 0 for none: how much of its speed a harder fight may add
        /// (<see cref="BossNumbers.Clock"/>).
        /// </summary>
        public float Tell => Phase switch
        {
            RamPhase.Wind => WindTime,
            RamPhase.Wheel => _config.WheelTime,
            RamPhase.Stamp => FirstStamp,
            RamPhase.Sweep => PhaseTime < Swings[0].y ? Swings[0].x : Swings[1].x - Swings[0].y,
            RamPhase.Kick => KickAt,
            RamPhase.Gale => _config.GaleAt,
            RamPhase.Toll => RamToll.Before(_config, _stroke),
            RamPhase.Return => _config.LeapTime,
            _ => 0f,
        };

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
            _cursor = _step = _runsLeft = _done = _sent = _same = _stomps = 0;
            _speed = _wary = _bouldersIn = 0f;
            _drinks.Clear();
            _told.Clear();
            _thirsty = -1;
            _owesTwelve = false;
            _spent = false;
            _furrow.Clear();
            ForgetGale();
            ForgetToll();
            ForgetEcho();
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
            _furrow.Clear();
            Echo.Break();
            _speed = 0f;
            Height = 0f;
            Chain.End();
            Enter(RamPhase.Folded);
        }

        /// <summary>A blow lands on it from this side. Returns the share of its damage that counts: 0 if it only rings.</summary>
        /// <param name="from">From its middle toward whoever strikes (x, z).</param>
        /// <param name="fromAbove">A smash from the air: it glances off the shell on its back.</param>
        /// <param name="echo">
        /// An echo struck it: its horns turn swords, but not what the pass remembers (N427). That counts from every side and in full,
        /// even while it runs.
        /// </param>
        public float Share(Vector2 from, bool fromAbove, bool echo = false)
        {
            if (!IsThere)
            {
                return 0f;
            }

            if (IsOpen)
            {
                return Phase == RamPhase.Jam ? _config.JamShare : 1f;
            }

            if (echo)
            {
                return 1f;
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

        /// <summary>
        /// So much of its health is left after a blow. An opening ends early once it has cost it enough, or as soon as the next part of
        /// the fight is due: it tears itself loose (N416).
        /// </summary>
        public void Lost(float left)
        {
            bool open = IsOpen;
            _lost += open ? HealthLeft - left : 0f;
            HealthLeft = left;
            if (open && left > 0f && (_lost >= _config.OpeningMost || IsDue))
            {
                TearLoose();
            }
        }

        void TearLoose()
        {
            Chain.End();
            _speed = 0f;
            _told.Add(new RamEvent(RamEventKind.TornLoose, Position));
            Enter(RamPhase.Shrug);
        }

        /// <summary>
        /// How much of a blow gets through, both as a share of its health: nothing beyond the next mark, until what begins there has
        /// begun.
        /// </summary>
        /// <param name="left">What it has before the blow.</param>
        public float Allows(float left, float share)
        {
            if (_done >= _config.Stages.Length)
            {
                return share;
            }

            float room = left - (_config.Stages[_done] - PastMark);
            return room < -PastMark * 0.5f ? share : room < PastMark * 0.5f ? 0f : Mathf.Min(share, room);
        }

        /// <summary>
        /// The players' echoes have left so many splinters on it that it can't hold itself (N427): it goes to its knees, as after a
        /// parry. False while it can't: before it is up, in full run, on the slope or in the air, already open, or about to climb.
        /// </summary>
        public bool GivesWay()
        {
            switch (Phase)
            {
                case RamPhase.Stalk:
                case RamPhase.Wind:
                case RamPhase.Wheel:
                case RamPhase.Shift:
                case RamPhase.Stamp:
                case RamPhase.Sweep:
                case RamPhase.Kick:
                case RamPhase.Gale:
                case RamPhase.Toll:
                    break;
                default:
                    return false;
            }

            if (IsDue || (Phase == RamPhase.Wheel || Phase == RamPhase.Shift && _sliding) && _speed > 0f)
            {
                return false;
            }

            FallToKnees();
            return true;
        }

        void FallToKnees()
        {
            _speed = 0f;
            _runsLeft = 0;
            Chain.End();
            _furrow.End();
            BreakEcho();
            Enter(RamPhase.Reel);
        }

        /// <summary>
        /// Somebody parried its horns. The first time that only holds it off; on their way back it falls to its knees. While it strikes
        /// twelve only the last time they come back does.
        /// </summary>
        public void Parried()
        {
            if (Phase != RamPhase.Sweep && Phase != RamPhase.Toll)
            {
                return;
            }

            if (Phase == RamPhase.Sweep ? PhaseTime < Swings[1].x : _cut < RamToll.Fells)
            {
                Stops++;
                _events.Add(new RamEvent(RamEventKind.Stopped, Position));
                return;
            }

            FallToKnees();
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
                case RamPhase.Gale:
                    return Blasts(at) ? Before(_config.GaleAt) : -1f;
                case RamPhase.Toll:
                    return TimeToTollHooves(at);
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

        /// <summary>How soon its horns reach a player there, while it sweeps or strikes twelve; -1 for not at all.</summary>
        public float TimeToHorns(Vector3 player)
        {
            if (Phase == RamPhase.Toll)
            {
                return TimeToTollHorns(Flat(player));
            }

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
                    return at - PhaseTime + (at > _hangAt ? _hang : 0f);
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
            _events.AddRange(_told);
            _told.Clear();
            PhaseTime += dt;
            if (Phase == RamPhase.Buried || Phase == RamPhase.Folded || dt <= 0f)
            {
                return _hits;
            }

            if (_hang > 0f && PhaseTime > _hangAt)
            {
                // It hangs there with its horns drawn out: whoever rolled at the usual moment has rolled too soon.
                float held = Mathf.Min(_hang, PhaseTime - _hangAt);
                _hang -= held;
                PhaseTime -= held;
            }

            if (IsDue && _speed <= 0f && (Phase == RamPhase.Skid || Phase == RamPhase.Pant || Phase == RamPhase.Jam || Phase == RamPhase.Reel))
            {
                TearLoose(); // no blow counts any more, so it doesn't stand there either
            }

            Watch(dt, players);
            _wary = Mathf.Max(0f, _wary - dt);
            _galeRest = Mathf.Max(0f, _galeRest - dt);
            TickRocks(dt, players);

            switch (Phase)
            {
                case RamPhase.Rise:
                    Notice(dt, players);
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

                    if (PhaseTime >= _config.WheelTime && !(Echo.State == RamEchoState.Runs && Collide(players)))
                    {
                        Launch(players);
                    }

                    break;
                case RamPhase.Shift:
                    TickShift(dt, players);
                    break;
                case RamPhase.Pant:
                    if (PhaseTime >= PantFor)
                    {
                        Stalk(players);
                    }

                    break;
                case RamPhase.Shrug:
                    if (PhaseTime >= _config.ShrugTime)
                    {
                        Stalk(players);
                    }

                    break;
                case RamPhase.Part:
                    TickPart(dt, players);
                    break;
                case RamPhase.Gale:
                    TickGale(dt, players);
                    break;
                case RamPhase.Toll:
                    TickToll(dt, players);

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

            _furrow.Tick(dt, Floor, players, _struck, _hits);
            TickEcho(dt, players);
            return _hits;
        }

        bool Passed(float at, float dt) => PhaseTime >= at && PhaseTime - dt < at;

        void Enter(RamPhase phase)
        {
            Phase = phase;
            PhaseTime = _hang = _lost = 0f;
        }

        /// <summary>It has shaken off half the snow, and sees who is there: it turns to the nearest of them, softly, and faces them once it is up.</summary>
        void Notice(float dt, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < RiseTime * NoticesAt || !Closest(players, out BossTarget who))
            {
                return;
            }

            Vector2 off = Flat(who.Position) - Position;
            float left = Mathf.Max(0.15f, RiseTime - FacesBefore - PhaseTime);
            Turn(off, Mathf.Min(220f, Mathf.Abs(Mathf.DeltaAngle(Heading, Toward(off))) / left), dt);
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
            SeeDrinking(players);
        }

        /// <summary>Of those who begin to drink it goes for about every other one, if it is free before they have finished.</summary>
        void SeeDrinking(IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                if (!player.Alive || !player.Drinking)
                {
                    _drinks.Remove(player.Id);
                    _thirsty = _thirsty == player.Id ? -1 : _thirsty;
                }
                else if (_drinks.Add(player.Id) && _trickChance.NextDouble() < _config.DrinkAnswer)
                {
                    _thirsty = player.Id;
                }
            }
        }

        /// <summary>Somebody drinks where one of its attacks reaches them from here: that comes at once, with all of its warning.</summary>
        bool GoesForDrinker(IReadOnlyList<BossTarget> players)
        {
            if (_thirsty < 0 || EchoIsFirst(players) || !Find(players, _thirsty, out BossTarget who) || (Flat(who.Position) - Position).magnitude > _config.DrinkReach)
            {
                return false;
            }

            foreach (RamAttack with in ForDrinkers)
            {
                bool runsAgain = with == RamAttack.Run && Attack == RamAttack.Run && Phase == RamPhase.Shift;
                if (!runsAgain && Fits(with, Flat(who.Position)))
                {
                    _targetId = who.Id;
                    _thirsty = -1;
                    _prey.Had(_targetId);
                    Do(with);
                    return true;
                }
            }

            return false;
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

        bool Find(IReadOnlyList<BossTarget> players, out BossTarget target) => Find(players, _targetId, out target);

        static bool Find(IReadOnlyList<BossTarget> players, int id, out BossTarget target)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == id && player.Alive)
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

            return Soon(target);
        }

        Vector2 Soon(in BossTarget player)
        {
            _going.TryGetValue(player.Id, out Vector2 going);
            return Flat(player.Position) + going * (_config.Lead + _config.LeadMore * _done);
        }

        void Turn(Vector2 way, float speed, float dt)
        {
            if (way.sqrMagnitude > 0.01f)
            {
                Heading = Mathf.MoveTowardsAngle(Heading, Toward(way), speed * dt);
            }
        }

        // ---- Between attacks ------------------------------------------------------------------------------------------------

        RamAttack[] Order => _done > 0 ? Later : First;

        void Stalk(IReadOnlyList<BossTarget> players)
        {
            _speed = 0f;
            _spent = false;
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
                SendEchoAway();
                Enter(RamPhase.Leave);
                _landing = false;
                _struck.Clear();
                return;
            }

            Next(players);
            if (HasEcho && !_parted)
            {
                Attack = RamAttack.Run;
                Enter(RamPhase.Part);
                return;
            }

            if (_owesTwelve)
            {
                _owesTwelve = false;
                Attack = RamAttack.Twelve;
            }
            else
            {
                do
                {
                    Attack = Order[_step++ % Order.Length];
                }
                while (Attack == RamAttack.Gale && _galeRest > 0f);
            }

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

            if (Answers(players) || GoesForDrinker(players))
            {
                return;
            }

            Vector2 at = Flat(target.Position);
            Vector2 off = at - Position;
            bool blocked = _wary > 0f && _court.Between(Position, at);
            float least = BossNumbers.Rest(Mathf.Lerp(_config.StalkTime, _config.StalkTimeLate, _config.Stages.Length > 0 ? (float)_done / _config.Stages.Length : 0f));
            float most = BossNumbers.Rest(_config.StalkMost);
            if (PhaseTime >= least && !EchoIsFirst(players))
            {
                bool faces = Vector2.Angle(Forward, off) < 50f;
                if (Attack == RamAttack.Gale && (off.magnitude < _config.GaleNear || PhaseTime >= most))
                {
                    Gale();
                    return;
                }

                if (Attack == RamAttack.Twelve && (faces && off.magnitude < _config.TollFrom || PhaseTime >= most))
                {
                    Toll();
                    return;
                }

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
            if (EchoIsFirst(players))
            {
                return false;
            }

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
            if (Phase == RamPhase.Stalk || Phase == RamPhase.Shift || Phase == RamPhase.Part)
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
            if (!_sliding && _same > 0 && SomebodyIsBehind(players) && !EchoIsFirst(players))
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

            if (Closest(players, out BossTarget nearest))
            {
                _targetId = nearest.Id;
            }
        }

        bool Closest(IReadOnlyList<BossTarget> players, out BossTarget nearest)
        {
            nearest = default;
            float least = float.MaxValue;
            foreach (BossTarget player in players)
            {
                float far = (Flat(player.Position) - Position).magnitude;
                if (player.Alive && far < least)
                {
                    least = far;
                    nearest = player;
                }
            }

            return least < float.MaxValue;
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
            else if (PhaseTime < Chain.Beat || EchoIsFirst(players) || !GoesForDrinker(players) && !Follows(at))
            {
                Pace(at, off.magnitude > 3.4f ? _config.RowSpeed : _config.WalkSpeed, _config.WheelTurn, dt);
            }
        }

        /// <summary>
        /// Goes on with what comes next in its order and fits; with the same as before only if nothing else does, and never a third
        /// time. It never winds up straight after its runs: the clicks have said how many there are. What follows its horns is up to
        /// whoever they swept at: its hooves if they stay close, a run if they leave.
        /// </summary>
        bool Follows(Vector2 at)
        {
            if (Attack == RamAttack.Sweep && _same > 0)
            {
                RamAttack ending = Fits(RamAttack.Stamp, at) ? RamAttack.Stamp : RamAttack.Run;
                if (Fits(ending, at))
                {
                    Do(ending);
                    return true;
                }

                if (PhaseTime < EndingWait)
                {
                    return false;
                }
            }

            bool twelve = false;
            for (int i = 0; i < Order.Length * 2; i++)
            {
                RamAttack next = Order[(_step + i) % Order.Length];
                twelve |= next == RamAttack.Twelve;
                bool again = i >= Order.Length, same = _same > 0 && next == Attack;
                if (same != again || again && (_same >= 2 || next == RamAttack.Run) || !Fits(next, at))
                {
                    continue;
                }

                _step += i % Order.Length + 1;
                _owesTwelve |= twelve;
                Do(next);
                return true;
            }

            return false;
        }

        void Do(RamAttack attack)
        {
            switch (attack)
            {
                case RamAttack.Run:
                    Wind();
                    break;
                case RamAttack.Sweep:
                    Sweep();
                    break;
                case RamAttack.Gale:
                    Gale();
                    break;
                case RamAttack.Twelve:
                    Toll();
                    break;
                default:
                    Stamp();
                    break;
            }
        }

        /// <summary>It can do that from where it stands, without going anywhere first. It strikes twelve on its own, never within a row.</summary>
        bool Fits(RamAttack attack, Vector2 at)
        {
            Vector2 off = at - Position;
            return attack switch
            {
                RamAttack.Run => off.magnitude >= _config.RunLeast && !(_wary > 0f && _court.Between(Position, at)),
                RamAttack.Sweep => off.magnitude < _config.SweepReach - 0.6f && Vector2.Angle(Forward, off) < 50f,
                RamAttack.Gale => _galeRest <= 0f && off.magnitude < _config.GaleNear,
                RamAttack.Twelve => false,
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
            _echoCue = EchoMove.Beside;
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

            if (PhaseTime >= WindTime && !(Echo.State == RamEchoState.Runs && Collide(players)))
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
            Remember();
            if (_done > 0 && _done >= _config.Stages.Length)
            {
                _furrow.Begin(Position, Forward);
            }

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

            _furrow.End();
            _echoCue = EchoMove.Back;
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
            _furrow.Grow(step);
            if (wall < 0)
            {
                return false;
            }

            _furrow.End();
            BreakEcho();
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
            _echoCue = EchoMove.Again;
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
                BothHooves(players);
            }

            if (PhaseTime >= (_doubled ? TwoStampsTime : OneStampTime))
            {
                Over(players);
            }
        }

        /// <summary>Both its fore hooves with all its weight: the court shakes, and a ring runs out from there.</summary>
        void BothHooves(IReadOnlyList<BossTarget> players)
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
            if (_done > 0 && _trickChance.NextDouble() < _config.HoldChance * Tricks)
            {
                _hang = _config.HoldTime;
                _hangAt = _trickChance.Next(2) == 0 ? FirstHold : SecondHold;
            }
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
                Cut(players, SwingAngle, back: swing == 1, RamBlow.Sweep);
            }

            if (PhaseTime >= SweepTime)
            {
                Over(players);
            }
        }

        /// <summary>Its horns have come as far as this in their swing (degrees): whoever they have passed is struck.</summary>
        /// <param name="back">They come back, from its left to its right.</param>
        void Cut(IReadOnlyList<BossTarget> players, float horns, bool back, RamBlow blow)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive && InSweep(Flat(player.Position), out float angle) && (back ? angle <= horns : angle >= horns) && _struck.Add(player.Id))
                {
                    Vector2 ahead = Forward, right = new Vector2(ahead.y, -ahead.x);
                    _hits.Add(new RamHit(player.Id, blow, (ahead * 0.6f + right * (back ? 1f : -1f)).normalized));
                }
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
                _sent = _stomps = 0;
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

        /// <summary>So many avalanches cross the court this time.</summary>
        int SlidesNow => Mathf.Max(1, _config.Slides[Mathf.Min(_done, _config.Slides.Length - 1)] - (Together ? 0 : _config.FewerAlone));

        /// <summary>So often it stomps up there until the last of them comes: a long row for the first, three quick ones for each further one.</summary>
        int StompsNow => _config.Stomps + MoreStomps * (SlidesNow - 1);

        /// <summary>When its hooves strike up there for this time (from 0), from when it landed there (s).</summary>
        public float StompAt(int stomp)
        {
            if (stomp >= _config.Stomps)
            {
                int more = stomp - _config.Stomps;
                return SlideAt(1 + more / MoreStomps) - _config.StompToSlide - (MoreStomps - 1 - more % MoreStomps) * _config.StompGapLast;
            }

            float at = _config.StompFirst;
            for (int i = 0; i < stomp; i++)
            {
                at += Mathf.Lerp(_config.StompGap, _config.StompGapLast, i / Mathf.Max(1f, _config.Stomps - 2f));
            }

            return at;
        }

        /// <summary>When the slope breaks for this avalanche (from 0), from when it landed there (s).</summary>
        public float SlideAt(int slide) => StompAt(_config.Stomps - 1) + _config.StompToSlide + _config.SlideEvery * slide;

        /// <summary>From its last stomp to the next one (0 to 1), for whoever draws it; -1 while none is near.</summary>
        public float ToStomp
        {
            get
            {
                if (Phase != RamPhase.Above || _stomps >= StompsNow)
                {
                    return -1f;
                }

                float next = StompAt(_stomps), last = Mathf.Max(next - _config.StompGap, _stomps > 0 ? StompAt(_stomps - 1) : 0f);
                return PhaseTime < last ? -1f : Mathf.Clamp01((PhaseTime - last) / (next - last));
            }
        }

        void TickAbove(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_stomps < StompsNow && PhaseTime >= StompAt(_stomps))
            {
                _events.Add(new RamEvent(RamEventKind.PerchStomp, _perch, _stomps));
                if (_stomps >= _config.Stomps && (_stomps - _config.Stomps) % MoreStomps == 0)
                {
                    Shake(1, players);
                }

                _stomps++;
            }

            int slides = SlidesNow;
            if (_sent < slides && PhaseTime >= SlideAt(_sent))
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
