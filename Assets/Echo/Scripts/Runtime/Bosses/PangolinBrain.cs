using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum PangolinPhase
    {
        /// <summary>Rolled up in the middle of its court.</summary>
        Asleep,
        Rise,

        /// <summary>On its feet, round its target.</summary>
        Stalk,
        Rake,

        /// <summary>Its tail goes round once, low.</summary>
        Whip,
        Throw,

        /// <summary>It rolls itself up.</summary>
        Curl,

        /// <summary>From edge to edge, a ball.</summary>
        Roll,

        /// <summary>It has had enough of rolling and sits dazed; if its row isn't over, it only unrolls.</summary>
        Uncurl,

        /// <summary>Burst open by being sent back too often: it lies on its back.</summary>
        Back,

        /// <summary>Its claws were parried, it was struck too hard while its blades grew, or a row of attacks has left it out of breath.</summary>
        Reel,

        /// <summary>Braced, away from everybody: its broken blades grow again, one after another.</summary>
        Regrow,

        /// <summary>It rears up, and echoes of it step out of it to its sides.</summary>
        Split,
        Folded,
    }

    public enum PangolinAttack
    {
        Roll,
        Throw,
        Rake,
        Whip,
    }

    /// <summary>What it makes of one of its rolls.</summary>
    public enum PangolinTrick
    {
        /// <summary>Straight at somebody, on to the edge.</summary>
        None,

        /// <summary>It stops short, spins on the spot, and then it comes.</summary>
        Feint,

        /// <summary>It goes past, or is sent aside, spins round, and comes again from there.</summary>
        Again,

        /// <summary>It leaps and comes down on somebody, spins there, and comes for the next.</summary>
        Leap,

        /// <summary>It runs round the court along the edge, spins, and comes.</summary>
        Round,
    }

    public enum PangolinBlow
    {
        Roll,

        /// <summary>It came down on somebody.</summary>
        Land,
        Rake,
        Whip,
        Blade,

        /// <summary>An echo of it as a ball; the number of the ball is in <see cref="PangolinHit.Blade"/>.</summary>
        Echo,
        EchoBlade,
    }

    public readonly struct PangolinHit
    {
        public readonly int Id;
        public readonly PangolinBlow Blow;
        public readonly Vector2 Push;

        /// <summary>The blade or the echo, if it was one.</summary>
        public readonly int Blade;

        public PangolinHit(int id, PangolinBlow blow, Vector2 push, int blade = -1)
        {
            Id = id;
            Blow = blow;
            Push = push;
            Blade = blade;
        }
    }

    public enum PangolinEventKind
    {
        /// <summary>The ball sets off, or comes off the edge.</summary>
        Launch,

        /// <summary>It struck the edge and digs in.</summary>
        Bounce,

        /// <summary>It brakes, to spin on the spot.</summary>
        Brakes,

        /// <summary>It comes on after spinning.</summary>
        Springs,
        Leaps,
        Lands,

        /// <summary>Somebody sent it aside or back; the number says how often by now.</summary>
        Returned,
        Cracked,

        /// <summary>It rolled through the metal and burns.</summary>
        Alight,

        /// <summary>A burning patch it leaves behind.</summary>
        Trail,
        Thrown,
        BladeLanded,
        BladeBroken,

        /// <summary>One has grown again; the number says how many are still missing.</summary>
        BladeGrown,

        /// <summary>It was struck so hard that no more grow.</summary>
        GrowthStopped,

        /// <summary>A thread of metal falls into the middle, then all of it, then it stops.</summary>
        PourWarns,
        PourRuns,
        PourEnds,

        /// <summary>It has lost so much in one opening that it tears itself loose.</summary>
        TornLoose,

        /// <summary>Echoes step out of it; the number says how many.</summary>
        StepsOut,

        /// <summary>A violet ball gathers, sets off, goes to pieces; the number says which.</summary>
        EchoForms,
        EchoSetsOff,
        EchoBroken,

        /// <summary>The pieces of one fly at it, and strike it.</summary>
        PiecesFly,
        PiecesStrike,

        /// <summary>Blades it threw before stand there again, violet, and rattle.</summary>
        EchoBlades,
    }

    public readonly struct PangolinEvent
    {
        public readonly PangolinEventKind Kind;
        public readonly Vector2 At;
        public readonly int Index;

        public PangolinEvent(PangolinEventKind kind, Vector2 at, int index = 0)
        {
            Kind = kind;
            At = at;
            Index = index;
        }
    }

    /// <summary>
    /// The Kiln Pangolin's timing, movement and decisions, engine-free. Rolled up it goes from edge to edge at one player after
    /// another, and its coat turns every blow. A parry sends it aside, a heavy blow from the ground back, and it goes on all the
    /// same; only the last roll of a go, if enough of those before were struck back, or a way through the falling metal bursts it open.
    /// Hurt, it no longer comes at one beat: it stops short and spins, comes again from behind, or leaps, which no parry holds.
    /// On its feet it rakes whoever is in front of it, whips whoever is beside or behind it, and
    /// throws the blades from its back, which come home through the party. Every blade that is broken leaves its coat thinner, until
    /// it gets away for a moment and grows them again; who follows it there and strikes hard enough stops that and fells it.
    /// Later the furnace pours into the middle of the court, and the ball that has rolled through that burns.
    /// Several of its attacks may follow each other in a row, each aimed anew and with its whole warning; the rest comes after the last (N351).
    /// From its first stage on echoes of it roll with it (PangolinBrain.Echoes.cs), and it answers what players do too often (PangolinBrain.Answers.cs).
    /// </summary>
    public sealed partial class PangolinBrain
    {
        // From the clips of Art/Blender/Claude/KilnPangolin (30 frames a second).
        public const float RiseTime = 94 / 30f, CurlTime = 21 / 30f, WhipTime = 54 / 30f, ThrowTime = 48 / 30f, RakeTime = 64 / 30f;
        const float ThrowAt = 27 / 30f, LockRake = 0.12f;
        static readonly Vector2[] Swipes = { new Vector2(18 / 30f, 24 / 30f), new Vector2(40 / 30f, 46 / 30f) };

        /// <summary>
        /// Either paw as the clip shows it: so long after its blow has begun (s) the edge that leads is so far from straight ahead, on its own side
        /// (degrees). There it stays: neither of them ever comes over to the other side.
        /// </summary>
        static readonly Vector2[] PawComes = { new Vector2(0.07f, 30f), new Vector2(0.1f, 21f), new Vector2(0.133f, 12f), new Vector2(0.167f, 5f) };

        /// <summary>Nearer in than its claws (m), as far as its elbow, its arm is broader by so much (degrees for each metre).</summary>
        const float PawTip = 3f, PawElbow = 2.2f, PawWidens = 20f;

        /// <summary>While it still turns to its target, whoever is so much beside the way of a paw is warned of it as well (degrees).</summary>
        const float StillTurns = 17f;

        /// <summary>
        /// Its tail as the clip shows it, while it moves fast enough to hurt: when (s), how far round its tip is from straight behind it (degrees,
        /// with the clock), and by how much the rest of it, bent, runs ahead of the tip (degrees for each metre further in).
        /// </summary>
        static readonly Vector3[] TailTurn =
        {
            new Vector3(22 / 30f, -13f, -9.5f), new Vector3(23 / 30f, -4f, -8f), new Vector3(24 / 30f, 13f, -2f), new Vector3(25 / 30f, 39f, 8f), new Vector3(37 / 30f, 294f, 8.2f),
            new Vector3(38 / 30f, 324f, 6f), new Vector3(39 / 30f, 345f, 4f), new Vector3(41 / 30f, 364f, 2.6f),
        };

        /// <summary>It bends from here inwards (m), as far as its root.</summary>
        const float TailBends = 5f, TailRoot = 2.4f;

        /// <summary>So far out (m) it covers so many degrees to either side of its middle, for each metre further in so many more, and at its very tip this few.</summary>
        const float TailSlim = 4.7f, SlimHalf = 4f, Widens = 7.8f, TipHalf = 1.5f;

        static readonly PangolinAttack[] Order =
        {
            PangolinAttack.Roll, PangolinAttack.Rake, PangolinAttack.Throw, PangolinAttack.Roll, PangolinAttack.Throw, PangolinAttack.Rake,
        };

        /// <summary>After it was sent back nothing sends it back again for so long (s).</summary>
        const float Grace = 0.32f;

        /// <summary>Slower than this a rolling ball hurts nobody (m/s), and it slows by so much at the end (m/s²).</summary>
        const float Gentle = 5f, Slows = 15f;

        /// <summary>How far a player's middle may be from the ball's skin and still be struck (m).</summary>
        const float Touch = 0.4f;
        const float BallHeight = 3f, Rebound = 0.75f, SlideTime = 0.4f;

        /// <summary>On the spot it turns to its target this fast (degrees a second).</summary>
        const float SpinTurn = 900f;

        /// <summary>Of its time in the air it rises for this share, and then it falls. It leads a walking target by so much of it.</summary>
        const float LeapRise = 0.6f, LeapLead = 0.8f;

        /// <summary>A paw that is held back stays up this long before it would come down (s of the clip).</summary>
        const float HeldBefore = 4 / 30f;

        /// <summary>For one more blow the left paw is pulled back to here in the clip (s), so many times as fast as it came.</summary>
        const float PullsTo = 35 / 30f, PullSpeed = 2f;

        /// <summary>Its claws never push it nearer to its target than this (m).</summary>
        const float RakeNearest = 2.6f;

        readonly PangolinConfig _config;
        readonly RamCourt _court;
        readonly System.Random _chance;

        /// <summary>Only for how long its rows are: its tricks come as they would without them.</summary>
        readonly System.Random _rowChance;
        readonly PangolinBlades _blades;
        readonly List<PangolinHit> _hits = new List<PangolinHit>();
        readonly List<PangolinEvent> _events = new List<PangolinEvent>();

        /// <summary>What swords and parries set off between two ticks.</summary>
        readonly List<PangolinEvent> _between = new List<PangolinEvent>();
        readonly HashSet<int> _struck = new HashSet<int>();
        readonly Dictionary<int, Vector2> _lastSeen = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> _going = new Dictionary<int, Vector2>();
        readonly List<Vector2> _aims = new List<Vector2>();
        readonly int[] _attacks = new int[System.Enum.GetValues(typeof(PangolinAttack)).Length];

        int _targetId = -1;
        int _cursor;
        int _step;
        int _legs;
        int _swipe;
        int _throwsLeft;
        int _circling = 1;
        float _speed;
        float _dig;

        /// <summary>What is left of its spinning on the spot, and how long that or the digging in takes in all.</summary>
        float _spin;
        float _wait;

        /// <summary>What is left of its way through the air.</summary>
        float _air, _airWhole;
        Vector2 _leapsFrom, _leapsTo;
        PangolinTrick _trick, _lastTrick;
        int _pace, _spinPick;
        bool _brakes;

        /// <summary>A player struck it, and it hasn't touched the edge since; so far it has gone since then, or since it went past (m).</summary>
        bool _sent;
        float _since;

        /// <summary>Struck back, it is on its way through the metal.</summary>
        bool _dipped;
        float _grace;
        readonly BossPatience _beside = new BossPatience();
        readonly BossPatience _temper = new BossPatience();
        int _standing;
        float _alight;
        float _sinceTrail;
        float _pourTime;
        bool _settles;
        float _bare;
        float _grows;
        float _growHurt;

        /// <summary>It is on its way to where it can grow its blades.</summary>
        bool _retreats;

        /// <summary>It has whipped, and not yet done anything else.</summary>
        bool _whipped;

        /// <summary>On its feet between two attacks of a row.</summary>
        bool _follows;

        /// <summary>So many attacks the row has had by now, or the last one had; what it did last, how often running, and whether it has rolled in it.</summary>
        int _inRow;
        PangolinAttack _did;
        int _same;
        bool _rolled;

        /// <summary>The stage it was in at the last step.</summary>
        int _stage;

        /// <param name="seed">Which tricks it picks, and when.</param>
        public PangolinBrain(PangolinConfig config, RamCourt court, int seed = 1)
        {
            _config = config;
            _chance = new System.Random(seed);
            _rowChance = new System.Random(seed ^ 0x2f6e);
            _court = court;
            _blades = new PangolinBlades(config, court);
            _mix = new System.Random(seed ^ 0x51c3);
            _echoes = new PangolinEchoes(config.BallRadius + Touch);
            _echoBlades = new PangolinBlades(config, court);
            Reset();
        }

        public PangolinPhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>The middle of its body (x, z).</summary>
        public Vector2 Position { get; private set; }

        /// <summary>Degrees; 0 looks north, 90 east.</summary>
        public float Heading { get; private set; }
        public Vector2 Forward => Way(Heading);

        /// <summary>How fast it goes over the ground.</summary>
        public float Speed => _speed;

        /// <summary>What it is about to do, or doing.</summary>
        public PangolinAttack Attack { get; private set; }

        /// <summary>Whom it is after; -1 for nobody.</summary>
        public int TargetId => _targetId;

        /// <summary>Set by the owner from what is left of its health.</summary>
        public float HealthLeft { get; set; }

        /// <summary>Set by the owner as the fight begins: two play.</summary>
        public bool Together { get; set; }

        /// <summary>
        /// Set by the owner as the fight begins: how much denser it is than one for four (<see cref="Session.Difficulty.Pressure"/>). Three or four
        /// then have its blades twice running from the start.
        /// </summary>
        public int Pressure { get; set; }
        public PangolinBlades Blades => _blades;

        /// <summary>How many attacks it strings together before it rests.</summary>
        public BossChain Chain { get; } = new BossChain();
        public IReadOnlyList<PangolinEvent> Events => _events;
        public int Attacks(PangolinAttack kind) => _attacks[(int)kind];

        /// <summary>How often it has been struck back in this go, and how often it takes, the last roll included.</summary>
        public int Returns { get; private set; }
        public int ReturnsNeeded => Together ? _config.Returns : _config.ReturnsAlone;

        /// <summary>How often it has burst open.</summary>
        public int Cracks { get; private set; }

        /// <summary>It turns on the spot: dug in at the edge, or after it stopped or came down.</summary>
        public bool Digs => Phase == PangolinPhase.Roll && (_dig > 0f || _spin > 0f);

        /// <summary>That, away from the edge.</summary>
        public bool Spins => Phase == PangolinPhase.Roll && _spin > 0f;

        /// <summary>It has leapt, and where it comes down.</summary>
        public bool IsInAir => Phase == PangolinPhase.Roll && _air > 0f;
        public Vector2 Landing => _leapsTo;

        /// <summary>How high it is (m), and how much of its leap is behind it (0 to 1).</summary>
        public float Height => IsInAir ? _config.LeapHeight * Arc(Leapt) : 0f;
        public float Leapt => IsInAir ? 1f - _air / _airWhole : 0f;

        /// <summary>What it still has in mind for the roll under way.</summary>
        public PangolinTrick Trick => _trick;

        /// <summary>The last roll of this go is coming, with nothing more behind it.</summary>
        public bool IsLast => Phase == PangolinPhase.Roll && _legs == 0 && _trick == PangolinTrick.None && !_settles && !IsInAir;

        /// <summary>Whoever strikes it back now bursts it open.</summary>
        public bool IsReady => IsLast && Returns + 1 >= ReturnsNeeded;
        public bool IsAlight => _alight > 0f;

        /// <summary>The metal runs into the middle now; a thin thread of it shows where, before.</summary>
        public bool Pours { get; private set; }
        public bool PourWarns { get; private set; }
        public Vector2 Middle => _court.Middle;

        /// <summary>Where the metal falls, or is about to.</summary>
        public Vector2 PourAt { get; private set; }

        /// <summary>How many blades its coat lacks.</summary>
        public int Missing => _blades.Broken + _blades.Out;

        /// <summary>With so many blades gone it is bare: with three or four against it as many more as it throws more.</summary>
        public int ToBare { get; private set; }

        /// <summary>What a blow on its coat counts for.</summary>
        public float Coat => Mathf.Lerp(_config.CoatShare, _config.BareShare, (float)Missing / ToBare);

        /// <summary>Its row goes on after the last roll: it only gets back on its feet, and isn't open.</summary>
        public bool Unrolls { get; private set; }

        /// <summary>How long it sits there, dazed or on its haunches (s).</summary>
        public float SitsFor { get; private set; }

        /// <summary>Every blow counts, wherever it lands.</summary>
        public bool IsOpen => !_torn && (Phase == PangolinPhase.Reel || Phase == PangolinPhase.Uncurl && !Unrolls || Phase == PangolinPhase.Back && PhaseTime < LiesFor - 0.5f);

        /// <summary>How long it lies on its back (s): less with each stage, like every one of its openings.</summary>
        public float LiesFor => _config.BackOpen * Shorter;
        float Shorter => Mathf.Max(0.4f, 1f - _config.OpenLess * Stage);

        /// <summary>It is up, and can be struck.</summary>
        public bool IsThere => Phase != PangolinPhase.Asleep && Phase != PangolinPhase.Rise && Phase != PangolinPhase.Folded;

        /// <summary>How many of <see cref="PangolinConfig.Stages"/> are behind it.</summary>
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

        /// <summary>The paw under way: 0 its right, 1 its left, -1 for none.</summary>
        public int Swipe => Phase != PangolinPhase.Rake || _pulls ? -1 : Within(Swipes[0]) ? 0 : Within(Swipes[1]) ? 1 : -1;
        bool Within(Vector2 span) => _claw >= span.x && _claw < span.y;

        /// <summary>Where the clip of its claws is (s): it stops while a paw is held back, and runs back for one more blow.</summary>
        public float ClawTime => Phase == PangolinPhase.Rake ? _claw : 0f;

        /// <summary>A paw is up and stays there longer than one is used to.</summary>
        public bool HoldsBack => Phase == PangolinPhase.Rake && _hold > 0f && _claw >= HeldAt;

        /// <summary>The way its tail points while it whips round (degrees).</summary>
        public float TailHeading => TailHeadingAt(_config.TailReach * 0.7f);

        /// <summary>The same so far out along it (m): it is bent.</summary>
        public float TailHeadingAt(float away) => Heading + 180f + TailMiddle(TailAt(PhaseTime), away);
        public bool TailBites => Phase == PangolinPhase.Whip && PhaseTime >= TailTurn[0].x && PhaseTime <= TailTurn[TailTurn.Length - 1].x;

        static Vector2 Way(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        static float Toward(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        float Rolls => (Together ? _config.RollSpeed : _config.RollSpeedAlone) + _config.RollFaster * Stage;

        /// <summary>How fast it sets off: never as before, and faster each time it was struck back.</summary>
        float SetsOff => Mathf.Min(Rolls * (_config.Paces.Length > 0 ? _config.Paces[_pace] : 1f) * Mathf.Pow(_config.ReturnFaster, Returns), _config.FastestRoll);

        /// <summary>Up quickly, over slowly, and down fast.</summary>
        static float Arc(float t) => t < LeapRise ? 1f - (1f - t / LeapRise) * (1f - t / LeapRise) : 1f - (t - LeapRise) * (t - LeapRise) / ((1f - LeapRise) * (1f - LeapRise));

        // ---- The owner's calls ----------------------------------------------------------------------------------------------

        /// <summary>Asleep in the middle again, with every blade in place.</summary>
        public void Reset()
        {
            _blades.Clear();
            _events.Clear();
            _between.Clear();
            _hits.Clear();
            _struck.Clear();
            _lastSeen.Clear();
            _going.Clear();
            System.Array.Clear(_attacks, 0, _attacks.Length);
            Position = _court.Middle;
            Heading = 180f;
            HealthLeft = 1f;
            Returns = Cracks = 0;
            ToBare = _config.BladesToBare;
            PourAt = _court.Middle;
            Pours = PourWarns = _settles = _whipped = _retreats = _brakes = _sent = _dipped = false;
            Chain.End();
            Unrolls = _follows = _rolled = false;
            _inRow = _same = _stage = 0;
            _trick = _lastTrick = PangolinTrick.None;
            _pace = _spinPick = 0;
            _targetId = -1;
            _cursor = _step = _legs = _throwsLeft = 0;
            _speed = _dig = _spin = _wait = _air = _since = _grace = _alight = _sinceTrail = _pourTime = _bare = _grows = _growHurt = 0f;
            _beside.Clear();
            _temper.Clear();
            ForgetClaws();
            ForgetEchoes();
            ForgetAnswers();
            Enter(PangolinPhase.Asleep);
        }

        public void Begin()
        {
            if (Phase == PangolinPhase.Asleep)
            {
                _stage = Stage;
                _splits = Clever && Stage > 0;
                Enter(PangolinPhase.Rise);
            }
        }

        /// <summary>Its health is gone.</summary>
        public void Fold()
        {
            Chain.End();
            _blades.Clear();
            _echoes.Clear();
            _echoBlades.Clear();
            _pieces = 0f;
            _speed = _alight = 0f;
            Pours = PourWarns = false;
            Position = _court.Inside(Position, _config.EdgeKeep);
            Enter(PangolinPhase.Folded);
        }

        /// <summary>The share of a blow's damage that counts: 0 if it only rings.</summary>
        /// <param name="fromAbove">A smash from the air: it glances off the coat on its back.</param>
        public float Share(bool fromAbove)
        {
            if (!IsThere || Phase == PangolinPhase.Roll || Phase == PangolinPhase.Curl)
            {
                return 0f;
            }

            if (IsOpen)
            {
                return Phase == PangolinPhase.Back ? _config.BackShare : 1f;
            }

            return fromAbove ? 0f : Coat;
        }

        /// <summary>It lost so much health. On its guard, it puts up with only so much.</summary>
        /// <param name="by">Whose blow it was; -1 if nobody knows.</param>
        public void Hurt(float damage, int by = -1)
        {
            if (Phase == PangolinPhase.Regrow)
            {
                _growHurt += damage;
                if (_growHurt >= (Together ? _config.RegrowStop * Mathf.Max(1f, _standing * 0.5f) : _config.RegrowStopAlone))
                {
                    StopGrowing();
                    SitBack(_config.ReelOpen);
                }
            }
            else if (!IsOpen)
            {
                _temper.Add(by, damage);
            }
        }

        void StopGrowing()
        {
            _bare = _config.BareTime - _config.RegrowAgain;
            _between.Add(new PangolinEvent(PangolinEventKind.GrowthStopped, Position, _blades.Broken));
        }

        /// <summary>Somebody parried its claws. Every one but the last is only stopped, and the next comes; the last one fells it. Returns whether it did.</summary>
        public bool Parried()
        {
            if (Phase != PangolinPhase.Rake || _claw < Swipes[1].x || _more > 0 || _pulls)
            {
                return false;
            }

            Chain.End();
            SitBack(_config.ReelOpen);
            return true;
        }

        /// <summary>On its haunches, open for so long; less with each stage.</summary>
        void SitBack(float seconds)
        {
            LoseEchoes();
            _speed = 0f;
            SitsFor = seconds * Shorter;
            Enter(PangolinPhase.Reel);
        }

        /// <summary>A parry turns the ball aside, to the side the player looks at. Returns whether it goes.</summary>
        /// <param name="facing">The way the player looks.</param>
        public bool TurnAside(Vector2 facing)
        {
            Vector2 back = -Forward;
            float off = facing.sqrMagnitude > 0.0001f ? Mathf.DeltaAngle(Toward(back), Toward(facing)) : 0f;
            float side = Mathf.Abs(off) > 1f ? Mathf.Sign(off) : _circling;
            return SendBack(Way(Toward(back) + side * Mathf.Clamp(Mathf.Abs(off), _config.AsideLeast, _config.AsideMost)));
        }

        /// <summary>Somebody strikes the ball back, just this way. Returns whether it goes: not while it spins on the spot or is in the air.</summary>
        public bool SendBack(Vector2 way)
        {
            if (Phase != PangolinPhase.Roll || Digs || IsInAir || _grace > 0f || _settles || way.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            bool bursts = IsReady;
            Returns++;
            _grace = Grace;
            _struck.Clear();
            Heading = Toward(way);
            if (bursts)
            {
                Burst(_between);
                return true;
            }

            Remember();
            _leg = new PangolinPath(Position);
            _speed = Mathf.Min(_speed * _config.ReturnFaster, _config.FastestRoll);
            _sent = true;
            _brakes = _dipped = false;
            _since = 0f;
            if (_trick != PangolinTrick.Again)
            {
                _trick = PangolinTrick.None;
            }

            _between.Add(new PangolinEvent(PangolinEventKind.Returned, Position, Returns));
            return true;
        }

        void Burst(List<PangolinEvent> events)
        {
            Cracks++;
            Chain.End();
            LoseEchoes();
            Remember();
            _alight = 0f;
            _speed = 8f;
            events.Add(new PangolinEvent(PangolinEventKind.Cracked, Position, Returns));
            Enter(PangolinPhase.Back);
        }

        /// <summary>A sword struck a blade that stands in the floor.</summary>
        public bool StrikeBlade(int index, float damage)
        {
            Vector2 at = _blades.At(index);
            bool broke = _blades.Strike(index, damage);
            if (broke)
            {
                _between.Add(new PangolinEvent(PangolinEventKind.BladeBroken, at, index));
            }

            return broke;
        }

        /// <summary>Somebody parried a blade in the air: it goes to pieces.</summary>
        public void BreakBlade(int index)
        {
            Vector2 at = _blades.At(index);
            if (_blades.Break(index))
            {
                _between.Add(new PangolinEvent(PangolinEventKind.BladeBroken, at, index));
            }
        }

        /// <summary>How soon its claws, or it as a ball, reach a player there; -1 for not at all.</summary>
        public float TimeToBlow(Vector3 player)
        {
            Vector2 off = Flat(player) - Position;
            if (Phase == PangolinPhase.Rake)
            {
                return TimeToClaw(off);
            }

            if (Phase == PangolinPhase.Roll && _trick == PangolinTrick.Round)
            {
                float touches = _runs.Meets(Flat(player), _config.BallRadius + Touch, _along);
                return touches < 0f || _dig <= 0f && touches <= _along ? -1f : Mathf.Max(0.001f, Mathf.Max(0f, _dig) + (touches - _along) / RunsRound);
            }

            bool curls = Phase == PangolinPhase.Curl, waits = curls || Digs;
            if (waits ? IsLinedUp : Phase == PangolinPhase.Roll && !IsInAir && _speed > Gentle)
            {
                float along = Vector2.Dot(off, Forward), aside = Mathf.Abs(off.x * Forward.y - off.y * Forward.x), wide = _config.BallRadius + Touch;
                float gap = aside < wide ? along - Mathf.Sqrt(wide * wide - aside * aside) : float.PositiveInfinity;
                if (along > 0f && aside < wide && (waits || gap > 0f) && gap <= Reach(waits ? SetsOff : _speed))
                {
                    if (_settles)
                    {
                        return (_speed - Mathf.Sqrt(_speed * _speed - 2f * Slows * gap)) / Slows;
                    }

                    float wait = curls ? CurlTime - PhaseTime + _lingers : Mathf.Max(0f, Mathf.Max(_dig, _spin));
                    return Mathf.Max(0.001f, wait + Mathf.Max(0f, gap) / (waits ? SetsOff : _speed));
                }
            }

            return -1f;
        }

        /// <summary>On the spot, it has turned to whom it will come for; on the way there it points at others too.</summary>
        bool IsLinedUp => _lastSeen.TryGetValue(_targetId, out Vector2 at) && Vector2.Angle(Forward, at - Position) < 12f;

        /// <summary>How far it rolls before it stops short, leaps or, at the end, is too slow to hurt (m); without end if it does none of it.</summary>
        float Reach(float speed)
        {
            if (_pounces)
            {
                // It doesn't come over the floor at all.
                return float.NegativeInfinity;
            }

            if (_settles)
            {
                return (speed * speed - Gentle * Gentle) / (2f * Slows);
            }

            float stops = speed * speed / (2f * _config.Brakes);
            if (_brakes)
            {
                return stops;
            }

            if (_trick != PangolinTrick.Feint && _trick != PangolinTrick.Leap || !_lastSeen.TryGetValue(_targetId, out Vector2 at))
            {
                return float.PositiveInfinity;
            }

            float along = Vector2.Dot(at - Position, Forward);
            return along <= 0f ? float.PositiveInfinity : _trick == PangolinTrick.Feint ? Mathf.Min(Mathf.Max(stops, along - _config.FeintNear), Room(along)) : Mathf.Max(0f, along - _config.LeapFrom);
        }

        /// <summary>How far it may go towards somebody that far away and still stop in front of them (m).</summary>
        float Room(float away) => away - _config.BallRadius - Touch - 1f;

        /// <summary>How soon it comes down on a player there, or its tail comes round to them: blows that no parry holds. -1 for not at all.</summary>
        public float TimeToHeavy(Vector3 player)
        {
            Vector2 at = Flat(player);
            if (IsInAir)
            {
                return (at - _leapsTo).magnitude < _config.LeapReach + 0.6f ? _air : -1f;
            }

            Vector2 off = at - Position;
            if (Phase != PangolinPhase.Whip || off.magnitude > _config.TailReach + 0.4f)
            {
                return -1f;
            }

            float away = off.magnitude, needs = OnTailWay(off) - TailHalf(away);
            for (int i = 1; i < TailTurn.Length; i++)
            {
                float reaches = TailMiddle(TailTurn[i], away);
                if (needs <= reaches)
                {
                    float comes = Mathf.Lerp(TailTurn[i - 1].x, TailTurn[i].x, Mathf.InverseLerp(TailMiddle(TailTurn[i - 1], away), reaches, needs));
                    return comes > PhaseTime ? comes - PhaseTime : -1f;
                }
            }

            return -1f;
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        /// <summary>Advances it. Returns whom it caught; <see cref="Events"/> says what else happened (both until the next call).</summary>
        public IReadOnlyList<PangolinHit> Tick(float dt, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _events.Clear();
            _events.AddRange(_between);
            _between.Clear();
            PhaseTime += dt;
            if (Phase == PangolinPhase.Asleep || Phase == PangolinPhase.Folded || dt <= 0f)
            {
                return _hits;
            }

            if (_stage != Stage)
            {
                // Something new begins: its row is over with the attack under way.
                _stage = Stage;
                Chain.End();
                _splits = Clever;
            }

            _party = players;
            Watch(dt, players);
            Notice(dt, players);
            _grace = Mathf.Max(0f, _grace - dt);
            _alight = Mathf.Max(0f, _alight - dt);
            _bare = _blades.Broken > 0 ? _bare + dt : 0f;
            TickBlades(dt, players);
            TickPour(dt);
            switch (Phase)
            {
                case PangolinPhase.Rise:
                    TurnToFirst(dt, players);
                    if (PhaseTime >= RiseTime)
                    {
                        Stalk(players);
                    }

                    break;
                case PangolinPhase.Stalk:
                    TickStalk(dt, players);
                    break;
                case PangolinPhase.Rake:
                    TickRake(dt, players);
                    break;
                case PangolinPhase.Whip:
                    TickWhip(dt, players);
                    break;
                case PangolinPhase.Throw:
                    TickThrow(dt, players);
                    break;
                case PangolinPhase.Curl:
                    Turn(Aim(players) - Position, _config.TurnSpeed * 2f, dt);
                    if (PhaseTime >= CurlTime)
                    {
                        Roll(players);
                    }

                    break;
                case PangolinPhase.Roll:
                    TickRoll(dt, players);
                    break;
                case PangolinPhase.Uncurl when Unrolls:
                    TickUnroll(dt, players);
                    break;
                case PangolinPhase.Uncurl:
                    if (PhaseTime >= SitsFor)
                    {
                        Stalk(players);
                    }

                    break;
                case PangolinPhase.Back:
                    // It slides a little, spinning.
                    _speed = Mathf.Max(0f, 8f * (1f - PhaseTime / SlideTime));
                    Vector2 slides = Position + Forward * (_speed * dt);
                    Position = Vector2.MoveTowards(slides, _court.Inside(slides, _config.EdgeKeep), 9f * dt);
                    if (PhaseTime >= LiesFor)
                    {
                        Stalk(players);
                    }

                    break;
                case PangolinPhase.Reel:
                    if (PhaseTime >= SitsFor)
                    {
                        Stalk(players);
                    }

                    break;
                case PangolinPhase.Regrow:
                    TickRegrow(dt, players);
                    break;
                case PangolinPhase.Split:
                    TickSplit(dt, players);
                    break;
            }

            TickEchoes(dt, players);
            return _hits;
        }

        /// <summary>The one short warning it gives (s): how long it turns on the spot before it rolls again; 0 otherwise.</summary>
        public float Tell => Digs ? _wait : 0f;

        bool Passed(float at, float dt) => PhaseTime >= at && PhaseTime - dt < at;

        void Enter(PangolinPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
            _torn = false;
            _opened = 0f;
        }

        /// <summary>Where everyone is going, and for how long somebody has stayed at its side or behind it.</summary>
        void Watch(float dt, IReadOnlyList<BossTarget> players)
        {
            _standing = _beside.Standing = _temper.Standing = BossPrey.Standing(players);
            ToBare = players.Count > 2 ? Mathf.RoundToInt((float)_config.BladesToBare * Mathf.Max(_config.Blades, _config.BladesEach * players.Count) / _config.Blades) : _config.BladesToBare;
            foreach (BossTarget player in players)
            {
                Vector2 at = Flat(player.Position);
                if (_lastSeen.TryGetValue(player.Id, out Vector2 was))
                {
                    _going.TryGetValue(player.Id, out Vector2 going);
                    _going[player.Id] = Vector2.Lerp(going, Vector2.ClampMagnitude((at - was) / dt, 8f), 1f - Mathf.Exp(-14f * dt));
                }

                _lastSeen[player.Id] = at;
                _beside.See(player.Id, player.Alive && IsBeside(at));
            }

            _beside.Tick(dt, Phase == PangolinPhase.Stalk);
        }

        bool IsBeside(Vector2 at)
        {
            Vector2 off = at - Position;
            return off.magnitude < _config.CloseRange && Vector2.Angle(Forward, off) > 60f;
        }

        bool AnyBeside(IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive && IsBeside(Flat(player.Position)))
                {
                    return true;
                }
            }

            return false;
        }

        void TickBlades(float dt, IReadOnlyList<BossTarget> players)
        {
            foreach (BladeHit hit in _blades.Tick(dt, Position, players))
            {
                _hits.Add(new PangolinHit(hit.Id, PangolinBlow.Blade, hit.Push, hit.Blade));
            }

            foreach (int landed in _blades.Landed)
            {
                _events.Add(new PangolinEvent(PangolinEventKind.BladeLanded, _blades.At(landed), landed));
                _landed.Add(_blades.At(landed));
            }
        }

        /// <summary>From its first stage on the furnace pours into the middle, over and over; from its last on where the party is, and the thread shows where.</summary>
        void TickPour(float dt)
        {
            if (Stage < 1)
            {
                return;
            }

            _pourTime += dt;
            if (Pours && _pourTime >= _config.PourTime)
            {
                Pours = false;
                _pourTime = -_config.PourRest;
                _events.Add(new PangolinEvent(PangolinEventKind.PourEnds, PourAt));
            }
            else if (!Pours && !PourWarns && _pourTime >= 0f)
            {
                PourWarns = true;
                _pourTime = 0f;
                PourAt = _court.Middle;
                _events.Add(new PangolinEvent(PangolinEventKind.PourWarns, PourAt));
            }
            else if (PourWarns && _pourTime >= _config.PourWarning)
            {
                PourWarns = false;
                Pours = true;
                _pourTime = 0f;
                _events.Add(new PangolinEvent(PangolinEventKind.PourRuns, PourAt));
            }
            else if (PourWarns && Clever && Stage > 1 && _pourTime < _config.PourWarning * _config.PourFollows)
            {
                FollowWithPour(dt);
            }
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

        /// <summary>With three or four on their feet the last of them has a way to come: its short openings last longer.</summary>
        float ForMany => _standing > 2 ? _config.ManyOpen : 1f;

        /// <summary>Everyone living has their turn; of three or four whoever helps somebody up comes first.</summary>
        void Next(IReadOnlyList<BossTarget> players)
        {
            if (BossPrey.Helps(players, out _targetId))
            {
                return;
            }

            if (_thirsty >= 0 && IsUp(players, _thirsty))
            {
                _targetId = _thirsty;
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
            return Flat(target.Position) + going * _config.Lead;
        }

        void Turn(Vector2 way, float speed, float dt)
        {
            if (way.sqrMagnitude > 0.01f)
            {
                Heading = Mathf.MoveTowardsAngle(Heading, Toward(way), speed * dt);
            }
        }

        // ---- On its feet ------------------------------------------------------------------------------------------------------

        void Stalk(IReadOnlyList<BossTarget> players)
        {
            _speed = 0f;
            _temper.Clear();
            _follows = false;
            Next(players);
            bool rages = Rages();
            _retreats = !rages && _blades.Broken > 0 && _bare >= _config.BareTime;
            Attack = rages ? PangolinAttack.Rake : Order[_step++ % Order.Length];
            _circling = _step % 2 == 0 ? -_circling : _circling;
            Position = _court.Inside(Position, _config.EdgeKeep);
            Enter(PangolinPhase.Stalk);
        }

        void TickStalk(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_splits)
            {
                Split();
                return;
            }

            if (_angry)
            {
                _angry = false;
                Answer(players);
                return;
            }

            if (AnswersDrink(players))
            {
                return;
            }

            if (_follows)
            {
                TickFollow(dt, players);
                return;
            }

            if (!Find(players, out BossTarget target))
            {
                Next(players);
                Pace(Position + Forward * 3f, _config.WalkSpeed, dt);
                return;
            }

            // Whoever stays at its side meets its tail, but not twice running: then its next attack comes first.
            if (_beside.IsOver(_config.CloseTime) && !_whipped || _temper.IsOver(_config.Temper))
            {
                Answer(players);
                return;
            }

            if (_retreats)
            {
                Retreat(dt, players);
                return;
            }

            Vector2 at = Flat(target.Position), off = at - Position;
            float rest = Mathf.Lerp(_config.StalkTime, _config.StalkTimeLate, _config.Stages.Length > 0 ? (float)Stage / _config.Stages.Length : 0f);
            if (PhaseTime >= BossNumbers.Rest(IsWild ? rest * _config.WildRest : rest))
            {
                switch (Attack)
                {
                    case PangolinAttack.Rake when Clever && off.magnitude > _config.FarFrom && Reaches(off.magnitude):
                        return;
                    case PangolinAttack.Roll:
                    case PangolinAttack.Rake when PhaseTime >= _config.StalkMost:
                        Curl();
                        return;
                    case PangolinAttack.Throw when _blades.Out > 0:
                        // Its last ones aren't home yet.
                        Curl();
                        return;
                    case PangolinAttack.Throw:
                        Throw();
                        return;
                    case PangolinAttack.Rake when IsBeforeIt(off):
                        Rake();
                        return;
                }
            }

            if (Attack == PangolinAttack.Rake)
            {
                Pace(at, _config.ChaseSpeed * Fury, dt);
            }
            else
            {
                Pace(_court.Inside(at + Way(Toward(-off) + 40f * _circling) * _config.Round, _config.EdgeKeep), _config.WalkSpeed, dt);
            }
        }

        // ---- One attack after another ---------------------------------------------------------------------------------------------

        /// <summary>An attack really begins: the next of its row, or the first of a new one.</summary>
        void Begins(PangolinAttack kind)
        {
            bool goesOn = Chain.IsRunning;
            _inRow = goesOn ? _inRow + 1 : 1;
            _same = goesOn && kind == _did ? _same + 1 : 1;
            _rolled = kind == PangolinAttack.Roll || goesOn && _rolled;
            _did = Attack = kind;
            _whipped = kind == PangolinAttack.Whip;
            _attacks[(int)kind]++;
            Chain.Attack((float)_rowChance.NextDouble());
        }

        /// <summary>An attack on its feet is over: on to the next of its row, or it rests. More than one of them leave it out of breath.</summary>
        void Done(IReadOnlyList<BossTarget> players)
        {
            if (Chain.GoesOn)
            {
                Next(players);
                Follow(players);
            }
            else if (_inRow > 1)
            {
                SitBack(_config.WindedOpen * Chain.OpenShare * ForMany);
            }
            else
            {
                Stalk(players);
            }
        }

        /// <summary>The next of its order that fits here. If nothing does, its row is over.</summary>
        void Follow(IReadOnlyList<BossTarget> players)
        {
            _speed = 0f;
            Position = _court.Inside(Position, _config.EdgeKeep);
            for (int i = 0; i < Order.Length; i++)
            {
                Attack = i == 0 && Rages() ? PangolinAttack.Rake : Order[_step++ % Order.Length];
                if (Fits(Attack))
                {
                    _follows = true;
                    Enter(PangolinPhase.Stalk);
                    return;
                }
            }

            Chain.End();
            Done(players);
        }

        /// <summary>It rolls once in a row, throws only what it has on its back, and does nothing three times running.</summary>
        bool Fits(PangolinAttack next) => next switch
        {
            PangolinAttack.Roll => !_rolled,
            PangolinAttack.Throw => _blades.Out == 0,
            _ => next != _did || _same < 2,
        };

        /// <summary>
        /// Between two attacks of a row it turns to its next target and closes in. Whoever is beside it by then gets its tail, and whoever stays
        /// out of reach of its claws what needs no way.
        /// </summary>
        void TickFollow(float dt, IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, out BossTarget target))
            {
                Next(players);
            }

            if (!Chain.GoesOn || !Find(players, out target))
            {
                Chain.End();
                Done(players);
                return;
            }

            Vector2 at = Flat(target.Position), off = at - Position;
            bool claws = Attack == PangolinAttack.Rake, tooFar = claws && !IsBeforeIt(off);
            if (PhaseTime < Chain.Beat || tooFar && PhaseTime < Chain.Beat + _config.RowChase && (_whipped || !AnyBeside(players)))
            {
                Pace(at, tooFar ? _config.ChaseSpeed * Fury : _config.WalkSpeed, dt);
            }
            else if (!_whipped && AnyBeside(players))
            {
                Whip();
            }
            else if (claws && !tooFar)
            {
                Rake();
            }
            else if (Attack != PangolinAttack.Roll && _blades.Out == 0)
            {
                Throw();
            }
            else if (!_rolled)
            {
                Curl();
            }
            else
            {
                Chain.End();
                Done(players);
            }
        }

        /// <summary>With more to come it unrolls quickly and turns to its next target.</summary>
        void TickUnroll(float dt, IReadOnlyList<BossTarget> players)
        {
            Turn(Aim(players) - Position, _config.TurnSpeed, dt);
            if (PhaseTime < _config.UnrollTime)
            {
                return;
            }

            if (Chain.GoesOn)
            {
                Follow(players);
            }
            else
            {
                // Its row ended meanwhile: it sits there as long as it would have.
                SitBack(_config.UncurlOpen * Chain.OpenShare * ForMany);
            }
        }

        // ---- Its blades grow again ----------------------------------------------------------------------------------------------

        /// <summary>Away from whoever is nearest, and along the edge where there is no more room.</summary>
        void Retreat(float dt, IReadOnlyList<BossTarget> players)
        {
            Vector2 away = Forward;
            float nearest = float.PositiveInfinity;
            foreach (BossTarget player in players)
            {
                Vector2 off = Position - Flat(player.Position);
                if (player.Alive && off.magnitude < nearest)
                {
                    nearest = off.magnitude;
                    away = off.sqrMagnitude > 0.01f ? off.normalized : Forward;
                }
            }

            if (nearest > _config.RegrowRoom || PhaseTime >= _config.RegrowWalk)
            {
                _retreats = false;
                _grows = _growHurt = _speed = 0f;
                Enter(PangolinPhase.Regrow);
                return;
            }

            Vector2 to = _court.Inside(Position + away * 6f, _config.EdgeKeep);
            if ((to - Position).magnitude < 2f)
            {
                to = _court.Inside(Position + new Vector2(away.y, -away.x) * (6f * _circling), _config.EdgeKeep);
            }

            Pace(to, _config.ChaseSpeed, dt);
        }

        /// <summary>How much of the next blade has grown, 0 to 1.</summary>
        public float Grown => Phase == PangolinPhase.Regrow ? Mathf.Clamp01(_grows) : 0f;

        void TickRegrow(float dt, IReadOnlyList<BossTarget> players)
        {
            Turn(Aim(players) - Position, _config.TurnSpeed * 0.6f, dt);
            if (PhaseTime < _config.RegrowBrace)
            {
                return;
            }

            // However many are missing, it has all of them back in time.
            float left = Mathf.Max(0.01f, _config.RegrowBrace + _config.RegrowMost - PhaseTime);
            _grows += dt / Mathf.Min(_config.RegrowEach, left / Mathf.Max(1, _blades.Broken));
            while (_grows >= 1f && _blades.Broken > 0)
            {
                _grows -= 1f;
                _blades.Regrow();
                _events.Add(new PangolinEvent(PangolinEventKind.BladeGrown, Position, _blades.Broken));
            }

            if (_blades.Broken > 0)
            {
                return;
            }

            // Whole again, it goes for whoever came near; otherwise on with what it was about to do.
            _bare = _grows = 0f;
            if (!_whipped && Near(players, _config.TailReach))
            {
                Answer(players);
                return;
            }

            _temper.Clear();
            Enter(PangolinPhase.Stalk);
        }

        bool Near(IReadOnlyList<BossTarget> players, float reach)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive && (Flat(player.Position) - Position).magnitude < reach)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Walks there, the way its nose points.</summary>
        void Pace(Vector2 to, float speed, float dt)
        {
            Vector2 way = to - Position;
            if (way.magnitude > 0.3f)
            {
                Turn(way, _config.TurnSpeed * Fury, dt);
            }

            float straight = Mathf.Clamp01(Vector2.Dot(way.normalized, Forward));
            _speed = Mathf.MoveTowards(_speed, speed * Mathf.Lerp(0.4f, 1f, straight), 22f * dt);
            Position = _court.Inside(Position + Forward * (_speed * dt), _config.EdgeKeep);
        }

        /// <summary>It has had enough: its tail for whoever is near, but not twice running; otherwise it rolls itself up.</summary>
        void Answer(IReadOnlyList<BossTarget> players)
        {
            _temper.Clear();
            if (!_whipped && Near(players, _config.TailReach))
            {
                Whip();
                return;
            }

            _beside.Clear();
            Curl();
        }

        void Whip()
        {
            Begins(PangolinAttack.Whip);
            _beside.Clear();
            _speed = 0f;
            _struck.Clear();
            Enter(PangolinPhase.Whip);
        }

        /// <summary>Its target stands where its claws reach them once it has come a step nearer.</summary>
        bool IsBeforeIt(Vector2 off) => off.magnitude < _config.RakeReach + _config.RakeFrom && Vector2.Angle(Forward, off) < 45f;

        void Rake()
        {
            Begins(PangolinAttack.Rake);
            _speed = 0f;
            _swipe = -1;
            ForgetClaws();
            PlanRake();
            Enter(PangolinPhase.Rake);
        }

        /// <summary>When a paw gets to somebody there (s of the clip); -1 if it doesn't. Each comes from its own side, as far as straight ahead.</summary>
        /// <param name="paw">0 its right, 1 its left.</param>
        /// <param name="more">It comes so much nearer until then (m).</param>
        /// <param name="wider">So much beside its way counts too (degrees).</param>
        float Claws(int paw, Vector2 off, float more = 0f, float wider = 0f)
        {
            float away = off.magnitude, side = Mathf.DeltaAngle(Heading, Toward(off)) * (paw == 0 ? 1f : -1f);
            float near = side + Touch / Mathf.Max(away, 1f) * Mathf.Rad2Deg, round = _config.RakeAngle + PawWidens * (PawTip - Mathf.Clamp(away, PawElbow, PawTip));
            Vector2 last = PawComes[PawComes.Length - 1];
            if (away >= _config.RakeReach + more || side >= round + wider || near < last.y - wider)
            {
                return -1f;
            }

            for (int i = 1; i < PawComes.Length; i++)
            {
                if (near >= PawComes[i].y)
                {
                    return Swipes[paw].x + Mathf.Lerp(PawComes[i - 1].x, PawComes[i].x, Mathf.InverseLerp(PawComes[i - 1].y, PawComes[i].y, near));
                }
            }

            return Swipes[paw].x + last.x;
        }

        /// <summary>Where the clip stops while the paw is held back.</summary>
        float HeldAt => Swipes[_heldPaw].x - HeldBefore;

        /// <summary>How soon a paw reaches somebody there; -1 for not at all.</summary>
        float TimeToClaw(Vector2 off)
        {
            // Once it has come all the way, the left one may come again.
            bool again = _pulls || _more > 0 && _claw >= Swipes[1].x + PawComes[PawComes.Length - 1].x;
            for (int paw = again ? 1 : 0; paw < 2; paw++)
            {
                float from = Swipes[paw].x - LockRake, lunges = _config.RakeLunge * (Swipes[paw].y - (again ? from : Mathf.Max(_claw, from)));
                float comes = Claws(paw, off, 0.4f + lunges, again || _claw < from ? StillTurns : 0f);
                if (comes < 0f)
                {
                    continue;
                }

                if (again)
                {
                    comes += (_pulls ? 0f : Swipes[1].y - _claw) + ((_pulls ? _claw : Swipes[1].y) - PullsTo) / PullSpeed - PullsTo;
                }
                else
                {
                    comes += (_hold > 0f && _heldPaw <= paw ? _hold : 0f) - _claw;
                }

                if (comes > 0f)
                {
                    return comes;
                }
            }

            return -1f;
        }

        /// <summary>The clip goes on, stops with the paw up, or runs back for one more blow.</summary>
        void StepClaw(float dt)
        {
            if (_pulls)
            {
                _claw = Mathf.Max(PullsTo, _claw - PullSpeed * dt);
                _pulls = _claw > PullsTo;
            }
            else if (_hold > 0f && _claw + dt >= HeldAt)
            {
                _claw = HeldAt;
                _hold -= dt;
            }
            else
            {
                _claw += dt;
                if (_more > 0 && _claw >= Swipes[1].y)
                {
                    _more--;
                    _pulls = true;
                }
            }
        }

        void TickRake(float dt, IReadOnlyList<BossTarget> players)
        {
            StepClaw(dt);
            int swipe = Swipe;
            if (swipe != _swipe)
            {
                _swipe = swipe;
                _struck.Clear();
                if (swipe >= 0)
                {
                    LearnSide();
                }
            }

            int paw = swipe >= 0 ? swipe : _pulls || _claw >= Swipes[0].x ? 1 : 0;
            bool found = Find(players, out BossTarget target);
            if (swipe < 0 && (_pulls || _claw < Swipes[paw].x - LockRake))
            {
                if (found)
                {
                    // It follows a step, so that a step back is not enough.
                    Vector2 off = Flat(target.Position) - Position;
                    Turn(off, 130f * Fury, dt);
                    if (off.magnitude > _config.RakeReach - 0.4f)
                    {
                        Position = _court.Inside(Position + Forward * (_config.RakeStep * Fury * dt), _config.EdgeKeep);
                    }
                }
            }
            else if (_claw < Swipes[paw].y && (!found || (Flat(target.Position) - Position).magnitude > RakeNearest))
            {
                // Its weight goes into the blow, and its whole body with it.
                Position = _court.Inside(Position + Forward * (_config.RakeLunge * dt), _config.EdgeKeep);
            }

            if (swipe >= 0)
            {
                foreach (BossTarget player in players)
                {
                    Vector2 off = Flat(player.Position) - Position;
                    float comes = Claws(swipe, off);
                    if (player.Alive && comes >= 0f && _claw >= comes && player.Position.y < _blades.Floor + _config.RakeHeight && _struck.Add(player.Id))
                    {
                        _hits.Add(new PangolinHit(player.Id, PangolinBlow.Rake, off.sqrMagnitude > 0.01f ? off.normalized : Forward));
                    }
                }
            }

            if (_lashes && !_pulls && _more == 0 && _claw >= LashAt)
            {
                Lash();
            }
            else if (_claw >= RakeTime)
            {
                Done(players);
            }
        }

        static Vector3 TailAt(float time)
        {
            for (int i = 1; i < TailTurn.Length; i++)
            {
                if (time < TailTurn[i].x)
                {
                    return Vector3.Lerp(TailTurn[i - 1], TailTurn[i], Mathf.InverseLerp(TailTurn[i - 1].x, TailTurn[i].x, time));
                }
            }

            return TailTurn[TailTurn.Length - 1];
        }

        /// <summary>How far round the middle of its tail is, so far out along it (degrees from straight behind it).</summary>
        static float TailMiddle(Vector3 tail, float away) => tail.y + tail.z * Mathf.Max(0f, TailBends - Mathf.Max(away, TailRoot));

        /// <summary>From there to either side it is this broad (degrees).</summary>
        static float TailBroad(float away) => Mathf.Max(TipHalf, SlimHalf + Widens * (TailSlim - Mathf.Max(away, TailRoot)));

        /// <summary>The same with half a player.</summary>
        static float TailHalf(float away) => TailBroad(away) + Touch / Mathf.Max(away, 1f) * Mathf.Rad2Deg;

        /// <summary>Where somebody stands on its way round: it begins at the front edge of the tail at rest and is once round long, so that it comes past everybody once.</summary>
        float OnTailWay(Vector2 off)
        {
            float edge = TailMiddle(TailTurn[0], off.magnitude) + TailBroad(off.magnitude);
            return edge + Mathf.Repeat(Toward(off) - Heading - 180f - edge, 360f);
        }

        void TickWhip(float dt, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime > TailTurn[0].x && PhaseTime - dt < TailTurn[TailTurn.Length - 1].x)
            {
                Vector3 from = TailAt(PhaseTime - dt), to = TailAt(PhaseTime);
                foreach (BossTarget player in players)
                {
                    Vector2 off = Flat(player.Position) - Position;
                    float away = off.magnitude;
                    if (!player.Alive || away > _config.TailReach || player.Position.y > _blades.Floor + _config.TailHeight)
                    {
                        continue;
                    }

                    // Whoever its front edge has reached by now, and its rear edge hadn't left before.
                    float at = OnTailWay(off), half = TailHalf(away);
                    if (at <= TailMiddle(to, away) + half && at >= TailMiddle(from, away) - half && _struck.Add(player.Id))
                    {
                        Vector2 along = new Vector2(off.y, -off.x).normalized;
                        _hits.Add(new PangolinHit(player.Id, PangolinBlow.Whip, (off.normalized + along).normalized));
                    }
                }
            }

            if (PhaseTime >= WhipTime)
            {
                Done(players);
            }
        }

        // ---- Its blades ---------------------------------------------------------------------------------------------------------

        void Throw()
        {
            Begins(PangolinAttack.Throw);
            EchoesThrown();
            _throwsLeft = Together && Stage > 0 || Stage > 1 || _standing > 2 && Pressure > 0 ? 2 : 1;
            _speed = 0f;
            Enter(PangolinPhase.Throw);
        }

        void TickThrow(float dt, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < ThrowAt - 0.2f)
            {
                Turn(Aim(players) - Position, _config.TurnSpeed, dt);
            }

            if (Passed(ThrowAt, dt))
            {
                _throwsLeft--;
                _aims.Clear();
                foreach (BossTarget player in players)
                {
                    if (player.Alive)
                    {
                        _aims.Add(Flat(player.Position));
                    }
                }

                if (_aims.Count > 0)
                {
                    int blades = Together ? _config.Blades : _config.BladesAlone;
                    _blades.Throw(Position + Forward * 1.2f, _aims, _aims.Count > 2 ? Mathf.Max(blades, _config.BladesEach * _aims.Count) : blades);
                    _events.Add(new PangolinEvent(PangolinEventKind.Thrown, Position));
                    if (_throwsLeft == 0)
                    {
                        // Not in between: they would come home into the next throw.
                        StandEchoBlades();
                    }
                }
            }

            if (PhaseTime < ThrowTime)
            {
                return;
            }

            if (_throwsLeft > 0)
            {
                Next(players);
                Enter(PangolinPhase.Throw);
            }
            else
            {
                Done(players);
            }
        }

        // ---- Rolled up ------------------------------------------------------------------------------------------------------------

        /// <param name="pounces">Only to leap at its target from where it is: no roll before that, and one behind it.</param>
        void Curl(bool pounces = false)
        {
            Begins(PangolinAttack.Roll);
            _settles = false;
            _pounces = pounces;
            _speed = _dig = _spin = _air = 0f;
            Returns = 0;
            _legs = (Together ? _config.Rolls : _config.RollsAlone) + _config.MoreRolls * Stage;
            _lingers = 0f;
            if (pounces)
            {
                _pair = PangolinPair.None;
                _legs = 1;
                Plan();
                _trick = _lastTrick = PangolinTrick.Leap;
            }
            else
            {
                PickPair();
                Plan();
                _lingers = Accompany(CurlTime) - CurlTime;
            }

            Enter(PangolinPhase.Curl);
        }

        void Roll(IReadOnlyList<BossTarget> players)
        {
            Enter(PangolinPhase.Roll);
            _doubles = 0;
            if (_pounces)
            {
                _pounces = false;
                if (Find(players, out BossTarget target))
                {
                    LeapAt(target, _config.PounceReach);
                    return;
                }

                _trick = PangolinTrick.None;
            }

            if (_lingers > 0f)
            {
                // Rolled up already, it waits for its echo.
                _dig = _wait = _lingers;
                return;
            }

            SetOff(players, PangolinEventKind.Launch);
        }

        /// <summary>Its next roll: how quick, and with what trick. Known before it sets off, so that its sign doesn't lie.</summary>
        void Plan()
        {
            _legs--;
            _brakes = _sent = _dipped = false;
            _since = 0f;
            _pace = Other(_pace, _config.Paces.Length);
            float feint = Share(PangolinTrick.Feint, _config.FeintShare), again = Share(PangolinTrick.Again, _config.AgainShare), leap = Share(PangolinTrick.Leap, _config.LeapShare);
            float all = feint + again + leap;
            // The last one is never a plain roll, once it has any tricks.
            float at = (float)_chance.NextDouble() * (_legs == 0 ? all : Mathf.Max(1f, all));
            _lastTrick = _trick = WithEchoes(at < feint ? PangolinTrick.Feint : at < feint + again ? PangolinTrick.Again : at < all ? PangolinTrick.Leap : PangolinTrick.None);
        }

        /// <summary>None for the trick it did last.</summary>
        float Share(PangolinTrick trick, float[] shares) => trick == _lastTrick || shares.Length == 0 ? 0f : shares[Mathf.Min(Stage, shares.Length - 1)];

        /// <summary>One of so many, but not the one it was.</summary>
        int Other(int was, int count) => count < 2 ? 0 : (was + 1 + _chance.Next(count - 1)) % count;

        void SetOff(IReadOnlyList<BossTarget> players, PangolinEventKind how)
        {
            _dig = _spin = 0f;
            _speed = SetsOff;
            _struck.Clear();
            if (_trick == PangolinTrick.Round)
            {
                _speed = RunsRound;
                Heading = Toward(_runs.Way(0f));
                _events.Add(new PangolinEvent(how, Position));
                return;
            }

            _leg = new PangolinPath(Position);
            Vector2 way = Aim(players) - Position;
            if (way.sqrMagnitude > 0.01f)
            {
                Heading = Toward(way);
            }

            if (_trick == PangolinTrick.Feint)
            {
                // From close by it only starts at them.
                _speed = Mathf.Min(_speed, Mathf.Sqrt(2f * _config.Brakes * Mathf.Max(0f, Room(way.magnitude))));
            }

            _events.Add(new PangolinEvent(how, Position));
        }

        /// <summary>It turns on the spot, and then it comes with nothing more in mind.</summary>
        void Spin(float seconds)
        {
            Remember();
            _trick = PangolinTrick.None;
            _brakes = _sent = _dipped = false;
            _speed = 0f;
            _spin = _wait = seconds;
        }

        /// <summary>It stops short, or behind its target, or leaps. Returns whether it is done with rolling for now.</summary>
        bool TickTrick(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_brakes)
            {
                _speed = Mathf.Max(0f, _speed - _config.Brakes * dt);
                if (_speed > 0.5f)
                {
                    return false;
                }

                _spinPick = Other(_spinPick, _config.SpinTimes.Length);
                Spin(_config.SpinTimes.Length > 0 ? _config.SpinTimes[_spinPick] : 0.5f);
                if (!Find(players, out _))
                {
                    Next(players);
                }

                return true;
            }

            if (_trick == PangolinTrick.None || !Find(players, out BossTarget target))
            {
                return false;
            }

            float along = Vector2.Dot(Flat(target.Position) - Position, Forward);
            switch (_trick)
            {
                case PangolinTrick.Feint when along > 0f && along < _config.FeintNear + _speed * _speed / (2f * _config.Brakes):
                    Brake();
                    break;
                case PangolinTrick.Again when _sent || along < 0f:
                    _since += _speed * dt;
                    if (_since >= _config.AgainAfter && !_dipped)
                    {
                        Brake();
                    }

                    break;
                case PangolinTrick.Leap when along > 0f && along < _config.LeapFrom:
                    LeapAt(target, _config.LeapFrom * 1.5f);
                    return true;
            }

            return false;
        }

        /// <summary>From further away than usual it stays in the air a little longer.</summary>
        void LeapAt(BossTarget target, float farthest)
        {
            Remember();
            _airWhole = _config.LeapTime * Mathf.Lerp(1f, _config.PounceLonger, Mathf.InverseLerp(_config.LeapFrom, _config.PounceReach, (Flat(target.Position) - Position).magnitude));
            _going.TryGetValue(target.Id, out Vector2 going);
            _leapsFrom = Position;
            _leapsTo = _court.Inside(Position + Vector2.ClampMagnitude(Flat(target.Position) + going * (_airWhole * LeapLead) - Position, farthest), _config.BallRadius);
            _air = _airWhole;
            _trick = PangolinTrick.None;
            _events.Add(new PangolinEvent(PangolinEventKind.Leaps, Position));
        }

        void Brake()
        {
            _brakes = true;
            _events.Add(new PangolinEvent(PangolinEventKind.Brakes, Position));
        }

        void TickLeap(float dt, IReadOnlyList<BossTarget> players)
        {
            _air -= dt;
            Position = Vector2.Lerp(_leapsFrom, _leapsTo, 1f - Mathf.Max(0f, _air) / _airWhole);
            if (_air > 0f)
            {
                return;
            }

            _air = 0f;
            _events.Add(new PangolinEvent(PangolinEventKind.Lands, Position));
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - Position;
                if (player.Alive && off.magnitude < _config.LeapReach && player.Position.y < _blades.Floor + BallHeight)
                {
                    _hits.Add(new PangolinHit(player.Id, PangolinBlow.Land, off.sqrMagnitude > 0.01f ? off.normalized : Forward));
                }
            }

            Splash();
            Next(players);
            Spin(_config.LeapRest);
        }

        void TickRoll(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_dig > 0f)
            {
                _dig -= dt;
                Turn(_trick == PangolinTrick.Round ? _runs.Way(0f) : Aim(players) - Position, SpinTurn, dt);
                if (_dig <= 0f)
                {
                    SetOff(players, PangolinEventKind.Launch);
                }

                return;
            }

            if (_spin > 0f)
            {
                _spin -= dt;
                Turn(Aim(players) - Position, SpinTurn, dt);
                if (_spin <= 0f)
                {
                    SetOff(players, PangolinEventKind.Springs);
                }

                return;
            }

            if (_air > 0f)
            {
                TickLeap(dt, players);
                return;
            }

            if (_trick == PangolinTrick.Round)
            {
                TickRound(dt, players);
                return;
            }

            if (_settles)
            {
                _speed = Mathf.Max(0f, _speed - Slows * dt);
                if (_speed <= 1f)
                {
                    _speed = _alight = 0f;
                    Position = _court.Inside(Position, _config.EdgeKeep);
                    Unrolls = Chain.GoesOn;
                    SitsFor = _config.UncurlOpen * Chain.OpenShare * ForMany * Shorter;
                    Enter(PangolinPhase.Uncurl);
                    return;
                }
            }
            else if (TickTrick(dt, players))
            {
                return;
            }
            else if (!_sent && !_brakes && Find(players, out _))
            {
                Vector2 way = Aim(players) - Position;
                if (Vector2.Dot(way, Forward) > 3f)
                {
                    Turn(way, _config.Swerve, dt);
                }
            }

            float room = _court.ToEdge(Position, Forward, _config.BallRadius);
            float step = Mathf.Min(room, _speed * dt);
            // Just struck back, it hurts nobody: a partner could not have seen that coming.
            if (_speed > Gentle && _grace <= 0f)
            {
                Bowl(players, step);
            }

            Position += Forward * step;
            _leg?.Add(Position);
            if (Burn(step) || step < room)
            {
                return;
            }

            Remember();
            _events.Add(new PangolinEvent(PangolinEventKind.Bounce, Position));
            Next(players);
            if (_legs > 0 && !_settles)
            {
                Plan();
                _dig = _wait = Accompany(_trick == PangolinTrick.Round ? _config.RoundDig : _legs == 0 ? _config.LastDigTime : _config.DigTime);
                return;
            }

            // Enough: it comes off the edge once more and runs down toward the middle.
            _settles = true;
            _trick = PangolinTrick.None;
            _brakes = _sent = _dipped = false;
            _struck.Clear();
            _speed = Mathf.Min(_speed, Rolls) * Rebound;
            Heading = Toward(_court.Middle - Position);
        }

        void Bowl(IReadOnlyList<BossTarget> players, float step)
        {
            Vector2 ahead = Forward, right = new Vector2(ahead.y, -ahead.x);
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - Position;
                float along = Mathf.Clamp(Vector2.Dot(off, ahead), 0f, step);
                if (player.Alive && player.Position.y < _blades.Floor + BallHeight && (off - ahead * along).magnitude < _config.BallRadius + Touch && Vector2.Dot(off, ahead) > 0f
                    && _struck.Add(player.Id))
                {
                    _hits.Add(new PangolinHit(player.Id, PangolinBlow.Roll, (ahead + right * (Mathf.Sign(Vector2.Dot(off, right)) * 0.7f)).normalized));
                }
            }
        }

        /// <summary>Through the metal it catches fire; burning, it leaves a trail. Struck through it, it comes out on the far side and bursts: then true.</summary>
        bool Burn(float step)
        {
            bool metal = Pours && (Position - PourAt).magnitude < _config.PourRadius;
            if (metal)
            {
                if (_alight <= 0f)
                {
                    _events.Add(new PangolinEvent(PangolinEventKind.Alight, Position));
                    _sinceTrail = 0f;
                }

                _alight = _config.AlightTime;
                _dipped |= _sent;
                return false;
            }

            if (_dipped)
            {
                Burst(_events);
                return true;
            }

            _sinceTrail += step;
            if (_alight > 0f && _sinceTrail >= _config.TrailSpacing)
            {
                _sinceTrail = 0f;
                _events.Add(new PangolinEvent(PangolinEventKind.Trail, Position));
            }

            return false;
        }
    }
}
