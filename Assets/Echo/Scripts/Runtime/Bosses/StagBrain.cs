using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum StagPhase
    {
        /// <summary>Asleep in its court; it might be a mossed log with dead boughs.</summary>
        Asleep,
        Rise,

        /// <summary>On its feet, on the way to where its next attack begins.</summary>
        Stalk,

        /// <summary>A fore hoof scrapes and its rack comes down.</summary>
        Scrape,
        Run,

        /// <summary>Between two runs in a row.</summary>
        Turn,

        /// <summary>Between two different attacks in a row: it slides to a stop if it was running and comes round to whoever is next.</summary>
        Shift,

        /// <summary>Several attacks in a row are over, and the last left no opening of its own: it has to get its breath back. Open.</summary>
        Pant,

        /// <summary>It missed; it stands and blows. Open.</summary>
        Brake,

        /// <summary>Its rack is caught in a post. Open for long.</summary>
        Snag,
        Rake,
        Slam,
        Stomp,
        Leap,

        /// <summary>On its feet again; after the last leap in a row it is open.</summary>
        Land,
        Toss,
        Kick,

        /// <summary>Parried. Open.</summary>
        Reel,

        /// <summary>On its way to the middle.</summary>
        Gather,

        /// <summary>All its bells ring and the wood comes down.</summary>
        Peal,

        /// <summary>It bows. It is over.</summary>
        Kneel,

        /// <summary>Its rack goes into the earth and comes up again, and thorns close round somebody.</summary>
        Snare,
    }

    public enum StagAttack
    {
        Run,
        Rake,
        Slam,
        Stomp,
        Leap,

        /// <summary>A swing of its rack that rips the earth open: thorns run after somebody far off.</summary>
        Sow,
        Snare,
    }

    public enum StagBlow
    {
        Run,
        Echo,
        Rake,
        Slam,
        Bough,
        Root,
        Landing,
        Toss,
        Kick,
        Thorn,

        /// <summary>The rack of its echo, which swings once more.</summary>
        EchoRake,
    }

    /// <summary>A player caught by the stag or by the wood.</summary>
    public readonly struct StagHit
    {
        public readonly int Id;
        public readonly StagBlow Blow;

        /// <summary>The way it pushes them (x, z).</summary>
        public readonly Vector2 Push;

        /// <summary>Which of its echoes swung there, for <see cref="StagBlow.EchoRake"/>; -1 otherwise.</summary>
        public readonly int Echo;

        public StagHit(int id, StagBlow blow, Vector2 push, int echo = -1)
        {
            Id = id;
            Blow = blow;
            Push = push;
            Echo = echo;
        }
    }

    public enum StagEventKind
    {
        /// <summary>A hoof scraped or struck: the index says how hard (0 a scrape, 1 one hoof, 2 both).</summary>
        Hoof,
        Launch,

        /// <summary>Its rack went into a post, and later tore it out.</summary>
        Snagged,
        PostTorn,
        Leapt,
        Landed,

        /// <summary>All its bells at once: the number of the peal's wave.</summary>
        Rang,

        /// <summary>Every post stands again.</summary>
        PostsRaised,

        /// <summary>The peal is over.</summary>
        Pealed,

        /// <summary>It has heard a planted echo's sword there and goes for it; and later it has run through that place.</summary>
        Lured,
        Fooled,

        /// <summary>The first swing of its rack was parried: it is held off, and the second comes all the same.</summary>
        Stopped,

        /// <summary>A furrow of thorns sets off there; its rack is in the earth; and it comes up again.</summary>
        Sown,
        Dug,
        Heaved,

        /// <summary>One of its echoes stands there from now on, to run together with it.</summary>
        Parted,
    }

    public readonly struct StagEvent
    {
        public readonly StagEventKind Kind;
        public readonly Vector2 At;
        public readonly int Index;

        public StagEvent(StagEventKind kind, Vector2 at, int index = 0)
        {
            Kind = kind;
            At = at;
            Index = index;
        }
    }

    /// <summary>
    /// The Belfry Stag's timing, movement and decisions, engine-free. It is hardly ever still: it trots round its target, runs at
    /// it with lowered rack, leaps after whoever is far off, and calls the wood down on both players at once. Its line is fixed
    /// before it starts, so that a post can be put in its way: then it is open for long, otherwise only for a moment after each
    /// last run or leap. Whoever plunges at it from the air meets its rising rack. Twice in the fight it rings its bells: the wood
    /// comes down in strips, the posts stand again, and from then on an echo runs each of its runs once more, and one move goes
    /// straight into the next. Only the swing of its rack can be parried, and only the last one in a row opens it (N305, N311).
    /// The earth obeys it too (N409): thorns run after whoever is far off, close round somebody, or stand where it ran (<see cref="StagThorns"/>).
    /// Up to five attacks follow one another without a rest (N351): each run and each leap is one of them. A parry that opens it, a
    /// post, an echo's sword and its peals end such a row.
    /// </summary>
    public sealed partial class StagBrain
    {
        // From the clips of Art/Blender/Claude/BelfryStag (30 frames a second).
        public const float RiseTime = 98 / 30f, LeapUp = 10 / 30f, SlamAt = 32 / 30f, SnagFree = 97 / 120f;

        /// <summary>It lies toward the way in.</summary>
        public const float RestHeading = 122f;

        const float SlamTime = 52 / 30f, StompTime = 54 / 30f, TossFrom = 11 / 30f, TossTo = 17 / 30f, TossTime = 36 / 30f, KickAt = 16 / 30f, KickTime = 38 / 30f;
        const float RakeTime = 54 / 30f, RakeTwiceTime = 76 / 30f, DigsAt = 33 / 30f, LandLeast = 0.45f, PealFirst = 0.7f;
        static readonly float[] Scrapes = { 9 / 36f, 19 / 36f };
        static readonly float[] Stomps = { 20 / 30f, 38 / 30f };

        static readonly StagAttack[] Order =
        {
            StagAttack.Run, StagAttack.Stomp, StagAttack.Sow, StagAttack.Leap, StagAttack.Run, StagAttack.Rake, StagAttack.Snare, StagAttack.Run, StagAttack.Slam,
            StagAttack.Sow, StagAttack.Run, StagAttack.Rake, StagAttack.Stomp, StagAttack.Snare, StagAttack.Run, StagAttack.Leap, StagAttack.Slam,
        };

        const float PostRoom = 1.1f, BrakeLeast = 0.2f, LandsAhead = 0.6f;

        /// <summary>A post catches it when it stands so near to the middle of its line (share of its rack's half width): the beams, not the tips.</summary>
        const float CaughtBy = 0.55f;

        /// <summary>A blow can leave its health a hair above the mark.</summary>
        const float Hair = 0.0005f;

        readonly StagConfig _config;
        readonly StagCourt _court;
        readonly StagWood _wood;
        readonly StagThorns _thorns;
        readonly List<StagHit> _woodHits = new List<StagHit>();
        readonly List<StagHit> _hits = new List<StagHit>();
        readonly List<StagEvent> _events = new List<StagEvent>();
        readonly HashSet<int> _struck = new HashSet<int>();
        readonly Dictionary<int, Vector2> _lastSeen = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> _going = new Dictionary<int, Vector2>();
        readonly int[] _attacks = new int[System.Enum.GetValues(typeof(StagAttack)).Length];

        int _targetId = -1;
        int _cursor;
        int _step;
        int _left;
        int _done;
        int _waves;
        int _rain;
        int _circling = 1;
        int _snaggedOn = -1;
        int _same;
        float _speed;
        float _runLeft;
        float _wary;
        readonly BossPatience _near = new BossPatience();
        readonly BossPatience _behind = new BossPatience();
        readonly BossPatience _temper = new BossPatience();
        int _standing;
        float _tossRest;
        float _kickRest;
        float _rainNext;
        float _ambientBranchTimer;
        System.Random _rng = new System.Random();
        bool _twice;
        bool _digs;
        bool _dug;
        float _holds;
        bool _loose;
        float _openTaken;
        bool _parts;
        bool _back;
        bool _turnsBack;
        bool _turnedBack;
        bool _ranOn;
        bool _last;
        readonly EchoBait _bait = new EchoBait();
        Vector2 _rangAt;
        float _rang;
        bool _through;
        bool _slides;
        Vector2 _from;
        Vector2 _to;

        public StagBrain(StagConfig config, StagCourt court)
        {
            _config = config;
            _court = court;
            _wood = new StagWood(config, court);
            _thorns = new StagThorns(config, court);
            Reset();
        }

        public StagPhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>The middle of its body (x, z).</summary>
        public Vector2 Position { get; private set; }

        /// <summary>Above the court's floor.</summary>
        public float Height { get; private set; }

        /// <summary>Degrees; 0 looks north, 90 east.</summary>
        public float Heading { get; private set; }
        public Vector2 Forward => Way(Heading);
        public float Speed => _speed;
        public StagAttack Attack { get; private set; }

        /// <summary>How many attacks it does before it rests.</summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>Its last run of a row still carries it on, while it comes round to whoever is next.</summary>
        public bool IsSliding => Phase == StagPhase.Shift && _slides;

        /// <summary>Whom it is after; -1 for nobody.</summary>
        public int TargetId => _targetId;

        /// <summary>Set by the owner from what is left of its health.</summary>
        public float HealthLeft { get; set; }

        /// <summary>Set by the owner as the fight begins: two play.</summary>
        public bool Together { get; set; }

        /// <summary>Set by the owner as the fight begins: how much denser it is than one for four (<see cref="Session.Difficulty.Pressure"/>).</summary>
        public int Pressure { get; set; }

        /// <summary>The boughs, the roots and the echoes.</summary>
        public StagWood Wood => _wood;
        public StagThorns Thorns => _thorns;
        public IReadOnlyList<StagEvent> Events => _events;
        public int Attacks(StagAttack kind) => _attacks[(int)kind];
        public int Snags { get; private set; }
        public int Kicks { get; private set; }
        public int Tosses { get; private set; }
        public int Peals => _done;

        /// <summary>This run goes to a planted echo, and how often one has fooled it.</summary>
        public bool IsLured { get; private set; }
        public int Lures => _bait.Taken;

        /// <summary>How long it stands open after this run, braking or with its rack in a post, or after a row of attacks.</summary>
        public float OpenFor { get; private set; }

        /// <summary>How long it scrapes, swings round between two runs, and needs to get up after its last leap: quicker from peal to peal.</summary>
        public float ScrapeFor => Mathf.Lerp(_config.ScrapeTime, _config.ScrapeTimeLate, Form);
        public float TurnFor => _back ? _config.BackTime : Mathf.Lerp(_config.TurnTime, _config.TurnTimeLate, Form);
        public float LandFor => Mathf.Lerp(_config.LandOpen, _config.LandOpenLate, Form) * Chain.OpenShare * ForMany;

        /// <summary>How long it stands and blows, the longer the more attacks there were in its row.</summary>
        float BlowFor => Mathf.Lerp(_config.BrakeOpen, _config.BrakeOpenLate, Form) * Chain.OpenShare * ForMany;

        /// <summary>With three or four on their feet the last of them has a way to come.</summary>
        float ForMany => _standing > 2 ? _config.ManyOpen : 1f;

        /// <summary>0 before its first peal, 1 after the last.</summary>
        float Form => _config.Stages.Length > 0 ? Mathf.Clamp01((float)_done / _config.Stages.Length) : 0f;

        /// <summary>What it does only in a fight, not when single attacks are looked at.</summary>
        bool HasTricks => _done > 0 && !BossChain.Singly;

        /// <summary>It goes from one thing straight into the next by now. In a row of attacks the row says what follows.</summary>
        bool Chains => Chain.Length < 2 && _done >= Stage && _done >= (Together ? _config.ChainsFrom : _config.ChainsFromAlone);

        /// <summary>First swings that were parried, for tests and tuning, and runs it added to a row.</summary>
        public int Stops { get; private set; }
        public int RunsBack { get; private set; }

        /// <summary>Its rack comes back again after the first swing, or goes into the earth then.</summary>
        public bool RakesTwice => _twice;

        /// <summary>So far it is into the clip of its rake: held back, its rack stays drawn at its side for a while.</summary>
        public float RakeClock => PhaseTime < StagSwing.Drawn ? PhaseTime : Mathf.Max(StagSwing.Drawn, PhaseTime - _holds);

        /// <summary>For so long this rake is held back (s).</summary>
        public float Holds => _holds;

        /// <summary>Where it will come down; only while it leaps.</summary>
        public Vector2 LandsAt => _to;

        /// <summary>It is off the ground.</summary>
        public bool IsLeaping => Phase == StagPhase.Leap && PhaseTime > LeapUp;

        /// <summary>Fast or high up: hardly a sword gets at it, but an echo does that is there already.</summary>
        public bool IsBeyondSwords => Phase == StagPhase.Run || IsLeaping;

        /// <summary>It tears itself loose out of an opening that has cost it enough.</summary>
        public bool IsTearingLoose => _loose;

        /// <summary>Every blow counts, wherever it lands.</summary>
        public bool IsOpen => !_loose && (Phase == StagPhase.Brake && PhaseTime > BrakeLeast || Phase == StagPhase.Snag || Phase == StagPhase.Reel || Phase == StagPhase.Pant && PhaseTime > BrakeLeast || Phase == StagPhase.Land && _last && PhaseTime > BrakeLeast);

        /// <summary>It is where a sword reaches it.</summary>
        public bool IsThere => Phase != StagPhase.Asleep && Phase != StagPhase.Rise && Phase != StagPhase.Kneel && Height < 1.2f;

        /// <summary>How many of <see cref="StagConfig.Stages"/> are behind it.</summary>
        public int Stage
        {
            get
            {
                int stage = 0;
                while (stage < _config.Stages.Length && HealthLeft <= _config.Stages[stage] + Hair)
                {
                    stage++;
                }

                return stage;
            }
        }

        /// <summary>The swing under way: 0, 1, or -1 for none.</summary>
        public int Swing => Phase != StagPhase.Rake ? -1 : StagSwing.At(RakeClock, SwingsNow);
        int SwingsNow => _twice && !_digs ? 2 : 1;

        /// <summary>How far the edge of its rack that goes first has swung (degrees, to the right of straight ahead); only while it swings.</summary>
        public float SwingAngle => _config.RakeAngle * (Swing < 0 ? 1f : StagSwing.Edge(Swing, RakeClock));

        static Vector2 Way(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        static float Toward(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        static int Of(int[] each, int stage) => each.Length == 0 ? 1 : each[Mathf.Min(stage, each.Length - 1)];
        Vector2 Hooves => Position + Forward * _config.SlamAhead;

        // ---- The owner's calls ----------------------------------------------------------------------------------------------

        /// <summary>Asleep again, with every post standing.</summary>
        public void Reset()
        {
            _court.RaiseAll();
            _wood.Clear();
            _thorns.Clear();
            _events.Clear();
            _hits.Clear();
            _struck.Clear();
            _lastSeen.Clear();
            _going.Clear();
            System.Array.Clear(_attacks, 0, _attacks.Length);
            Position = _court.Middle;
            Heading = RestHeading;
            Height = 0f;
            HealthLeft = 1f;
            Snags = Kicks = Tosses = Stops = RunsBack = 0;
            _back = _turnsBack = false;
            _turnedBack = _ranOn = _dug = true;
            ForgetEchoes();
            _minded = -1;
            _drinking.Clear();
            _targetId = _snaggedOn = -1;
            _cursor = _step = _left = _done = _waves = _rain = _same = 0;
            _speed = _wary = _tossRest = _kickRest = 0f;
            _near.Clear();
            _behind.Clear();
            _temper.Clear();
            _ambientBranchTimer = 2.6f;
            _bait.Reset();
            _rang = 0f;
            IsLured = false;
            Chain.End();
            OpenFor = _config.BrakeOpen;
            Enter(StagPhase.Asleep);
        }

        /// <summary>The fight begins with so much of its health: in the form that begins there, and not with what comes at the end of those before it.</summary>
        public void GoOnFrom(float left)
        {
            HealthLeft = left;
            _done = Mathf.Max(0, Stage - 1);
        }

        public void Begin()
        {
            if (Phase == StagPhase.Asleep)
            {
                Enter(StagPhase.Rise);
            }
        }

        /// <summary>Its health is gone: it kneels.</summary>
        public void Kneel()
        {
            _wood.Clear();
            _thorns.Wither();
            _rain = 0;
            _speed = 0f;
            Height = 0f;
            Chain.End();
            Enter(StagPhase.Kneel);
        }

        /// <summary>A blow lands on it from this side. Returns the share of its damage that counts: 0 if it only rings.</summary>
        /// <param name="from">From its middle toward whoever strikes (x, z).</param>
        /// <param name="fromAbove">A smash from the air: it glances off its rack and its back.</param>
        /// <param name="echo">An echo of a player strikes: its rack doesn't hold that one off, and it gets at it where no sword does (N427).</param>
        public float Share(Vector2 from, bool fromAbove, bool echo = false)
        {
            if (echo && IsBeyondSwords)
            {
                return _config.EchoMeetsShare;
            }

            if (!IsThere)
            {
                return 0f;
            }

            float angle = from.sqrMagnitude > 0.0001f ? Vector2.Angle(Forward, from) : 0f;
            bool flank = Mathf.Abs(angle - 90f) <= _config.FlankAngle;
            if (IsOpen)
            {
                return Phase == StagPhase.Snag ? flank && !fromAbove ? _config.SnagFlankShare : _config.SnagShare : 1f;
            }

            float share = fromAbove ? 0f : angle < _config.FrontAngle ? _config.FrontShare : flank ? _config.FlankShare : _config.ElsewhereShare;
            return echo ? Mathf.Max(share, _config.EchoShare) : share;
        }

        /// <summary>
        /// A blow would take this much of its whole health (share): so much of it really does. No blow goes beyond the mark where its next part begins, until it rings its bells for
        /// that, and one opening costs it only so much. Then it tears itself loose.
        /// </summary>
        public float Bears(float share)
        {
            int next = _done + (Phase == StagPhase.Peal ? 1 : 0);
            float most = Mathf.Max(0f, HealthLeft - (next < _config.Stages.Length ? _config.Stages[next] : 0f));
            bool open = IsOpen;
            most = open ? Mathf.Clamp(_config.OpenMost - _openTaken, 0f, most) : most;
            float takes = Mathf.Clamp(share, 0f, most);
            if (open)
            {
                _openTaken += takes;
                _loose = takes >= most - Hair && takes < HealthLeft;
            }

            return takes;
        }

        /// <summary>Whether it can be made to stand open from outside just now: on its feet, not fast, not in the air, not about to ring its bells, and not open already.</summary>
        public bool CanYield
        {
            get
            {
                if (IsOpen || _loose || _done < Stage)
                {
                    return false;
                }

                switch (Phase)
                {
                    case StagPhase.Turn:
                        return _speed <= 0f;
                    case StagPhase.Shift:
                        return !_slides;
                    case StagPhase.Stalk:
                    case StagPhase.Scrape:
                    case StagPhase.Rake:
                    case StagPhase.Slam:
                    case StagPhase.Stomp:
                    case StagPhase.Snare:
                    case StagPhase.Toss:
                    case StagPhase.Kick:
                    case StagPhase.Land:
                        return true;
                    default:
                        return false;
                }
            }
        }

        /// <summary>Echoes have worn it down (<see cref="EchoStrain"/>): it reels as after a parry. False if it can't just now.</summary>
        public bool Yield()
        {
            if (!CanYield)
            {
                return false;
            }

            Reel();
            return true;
        }

        void Reel()
        {
            _speed = 0f;
            Chain.End();
            _wood.BreakAll();
            Enter(StagPhase.Reel);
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

        /// <summary>Somebody parried its rack. With another swing to come that only held it off; the last one opens it.</summary>
        public void Parried()
        {
            if (Phase != StagPhase.Rake)
            {
                return;
            }

            if (_twice && RakeClock < StagSwing.From(1))
            {
                Stops++;
                _events.Add(new StagEvent(StagEventKind.Stopped, Position));
                return;
            }

            Reel();
        }

        /// <summary>A planted echo's sword rang there. Its bells ring with it: it goes for that as soon as it can.</summary>
        /// <returns>Whether it listens to it at all.</returns>
        public bool Heard(Vector2 at)
        {
            if (!_bait.Tempts || (at - Position).magnitude < _config.BaitLeast)
            {
                return false;
            }

            _rangAt = at;
            _rang = _config.BaitHeard;
            return true;
        }

        /// <summary>How soon its rack reaches a player there, while it rakes; -1 for not at all.</summary>
        public float TimeToRack(Vector3 player)
        {
            if (Phase != StagPhase.Rake || !InRake(Flat(player), out float angle))
            {
                return -1f;
            }

            for (int i = 0; i < SwingsNow; i++)
            {
                float at = StagSwing.When(i, angle / _config.RakeAngle) + _holds;
                if (at > PhaseTime)
                {
                    return at - PhaseTime;
                }
            }

            return -1f;
        }

        /// <summary>How soon its whole body, its hooves or its rising rack reach a player there: no parry holds any of those (N306). -1 for not at all.</summary>
        public float TimeToHeavy(Vector3 player)
        {
            Vector2 at = Flat(player), off = at - Position;
            switch (Phase)
            {
                case StagPhase.Scrape:
                    return RunsInto(off, ScrapeFor - PhaseTime, _config.RunSpeed, RunLength);
                case StagPhase.Turn when _speed <= 0f:
                    return RunsInto(off, TurnFor - PhaseTime, _config.RunSpeed, RunLength);
                case StagPhase.Run:
                    return RunsInto(off, 0f, _config.RunSpeed, _runLeft);
                case StagPhase.Gather when _speed > _config.GatherSpeed * 0.6f:
                    return RunsInto(off, 0f, _speed, (_court.Middle - Position).magnitude);
                case StagPhase.Slam:
                    return (at - Hooves).magnitude < _config.SlamRadius ? Before(SlamAt) : -1f;
                case StagPhase.Leap when IsLeaping:
                    return (at - _to - Forward * LandsAhead).magnitude < _config.LandRadius ? Before(LeapUp + _config.LeapTime) : -1f;
                case StagPhase.Toss:
                    return IsOverItsRack(at) ? Before(TossFrom) : -1f;
                case StagPhase.Snare:
                    return IsOverItsRack(at) ? Before(SnareUp) : -1f;
                case StagPhase.Kick:
                    return IsBehind(at, _config.KickReach, _config.KickAngle) ? Before(KickAt) : -1f;
                default:
                    return -1f;
            }
        }

        float Before(float moment) => moment > PhaseTime ? moment - PhaseTime : -1f;

        /// <summary>When its lowered rack is there, on the line it points along now and with nothing in between.</summary>
        float RunsInto(Vector2 off, float starts, float speed, float far)
        {
            float along = Vector2.Dot(off, Forward), aside = Mathf.Abs(off.x * Forward.y - off.y * Forward.x);
            float gap = Mathf.Max(0f, along - _config.RunReach);
            if (along <= 0f || aside >= _config.RunHalfWidth || gap > far || _court.Ahead(Position, Forward, _config.RunHalfWidth * CaughtBy, along, out _) >= 0)
            {
                return -1f;
            }

            return Mathf.Max(0f, starts) + gap / speed;
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        /// <summary>Moves the boughs, the roots, the thorns and the echoes on. Returns whom they caught.</summary>
        public IReadOnlyList<StagHit> TickWood(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_rain > 0)
            {
                _rainNext -= dt;
                if (_rainNext <= 0f)
                {
                    Rain(players);
                }
            }

            // Escalating falling branches as HP drops lower during active combat.
            if (IsThere && Phase != StagPhase.Peal && HealthLeft < 0.72f)
            {
                _ambientBranchTimer -= dt;
                if (_ambientBranchTimer <= 0f)
                {
                    float danger = Mathf.Clamp01((0.72f - HealthLeft) / 0.72f);
                    int drops = 1 + Mathf.FloorToInt(danger * 2.5f);
                    for (int i = 0; i < drops; i++)
                    {
                        float angle = (float)(_rng.NextDouble() * Mathf.PI * 2.0);
                        float rad = Mathf.Sqrt((float)_rng.NextDouble()) * (_court.Radius - 1.5f);
                        _wood.Drop(_court.Middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * rad, i * 0.14f);
                    }

                    _ambientBranchTimer = Mathf.Lerp(3.2f, 1.05f, danger);
                }
            }

            KeepApart(players);
            _woodHits.Clear();
            _woodHits.AddRange(_wood.Tick(dt, players));
            _woodHits.AddRange(_thorns.Tick(dt, players, IsThere ? Position : (Vector2?)null));
            return _woodHits;
        }

        /// <summary>Advances it. Returns whom it caught; <see cref="Events"/> says what else happened (both until the next call).</summary>
        public IReadOnlyList<StagHit> Tick(float dt, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _events.Clear();
            if (Phase != StagPhase.Asleep && Phase != StagPhase.Kneel && dt > 0f)
            {
                Watch(dt, players);
            }

            dt *= _loose ? _config.LooseSpeed : 1f;
            PhaseTime += dt;
            if (Phase == StagPhase.Asleep || Phase == StagPhase.Kneel || dt <= 0f)
            {
                return _hits;
            }

            _wary = Mathf.Max(0f, _wary - dt);
            _tossRest = Mathf.Max(0f, _tossRest - dt);
            _kickRest = Mathf.Max(0f, _kickRest - dt);
            _rang = Mathf.Max(0f, _rang - dt);
            _bait.Tick(dt);
            switch (Phase)
            {
                case StagPhase.Rise:
                    Notice(dt, players);
                    After(RiseTime, players);
                    break;
                case StagPhase.Stalk:
                    TickStalk(dt, players);
                    break;
                case StagPhase.Scrape:
                    TickScrape(dt, players, ScrapeFor);
                    break;
                case StagPhase.Turn:
                    Brake(dt, players);
                    if (Phase == StagPhase.Turn)
                    {
                        TickScrape(dt, players, TurnFor);
                    }

                    break;
                case StagPhase.Shift:
                    TickShift(dt, players);
                    break;
                case StagPhase.Pant:
                    After(OpenFor, players);
                    break;
                case StagPhase.Run:
                    TickRun(dt, players);
                    break;
                case StagPhase.Brake:
                    Brake(dt, players);
                    After(OpenFor, players);
                    break;
                case StagPhase.Snag:
                    if (Passed(OpenFor * SnagFree, dt))
                    {
                        _court.Tear(_snaggedOn);
                        _events.Add(new StagEvent(StagEventKind.PostTorn, _court.Post(_snaggedOn), _snaggedOn));
                    }

                    After(OpenFor, players);
                    break;
                case StagPhase.Rake:
                    TickRake(dt, players);
                    break;
                case StagPhase.Slam:
                    TickSlam(dt, players);
                    break;
                case StagPhase.Stomp:
                    TickStomp(dt, players);
                    break;
                case StagPhase.Leap:
                    TickLeap(dt, players);
                    break;
                case StagPhase.Land:
                    TickLand(players);
                    break;
                case StagPhase.Toss:
                    if (PhaseTime < TossFrom)
                    {
                        Turn(Aim(players, 0f) - Position, 420f, dt);
                    }
                    else if (PhaseTime - dt < TossTo)
                    {
                        Heave(players);
                    }

                    Over(TossTime, players);
                    break;
                case StagPhase.Kick:
                    if (Passed(KickAt, dt))
                    {
                        foreach (BossTarget player in players)
                        {
                            if (player.Alive && IsBehind(Flat(player.Position), _config.KickReach, _config.KickAngle))
                            {
                                _hits.Add(new StagHit(player.Id, StagBlow.Kick, -Forward));
                            }
                        }
                    }

                    Over(KickTime, players);
                    break;
                case StagPhase.Snare:
                    TickSnare(dt, players);
                    break;
                case StagPhase.Reel:
                    After(_config.ReelOpen, players);
                    break;
                case StagPhase.Gather:
                    TickGather(dt, players);
                    break;
                case StagPhase.Peal:
                    TickPeal(dt, players);
                    break;
            }

            return _hits;
        }

        /// <summary>How long the short wind-up it is in takes (s). 0 otherwise.</summary>
        public float Tell => Phase switch
        {
            StagPhase.Toss when PhaseTime < TossFrom => TossFrom,
            StagPhase.Leap when PhaseTime < LeapUp => LeapUp,
            StagPhase.Kick when PhaseTime < KickAt => KickAt,
            StagPhase.Rake when PhaseTime < StagSwing.From(0) + _holds => StagSwing.From(0) + _holds,
            _ => 0f,
        };

        bool Passed(float at, float dt) => PhaseTime >= at && PhaseTime - dt < at;

        void After(float time, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime >= time)
            {
                Stalk(players);
            }
        }

        /// <summary>The end of an attack that leaves no opening of its own: the next one of its row follows, or it rests.</summary>
        void Over(float time, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < time)
            {
                return;
            }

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

        void Enter(StagPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
            _loose = false;
            _openTaken = 0f;
        }

        /// <summary>Getting up, it has seen them: its body comes round to whoever is nearest, slowly at first, and at the end it faces them.</summary>
        void Notice(float dt, IReadOnlyList<BossTarget> players)
        {
            const float From = RiseTime / 3f;
            float nearest = float.MaxValue;
            Vector2 way = default;
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - Position;
                if (player.Alive && off.sqrMagnitude < nearest)
                {
                    nearest = off.sqrMagnitude;
                    way = off;
                }
            }

            if (PhaseTime <= From || way.sqrMagnitude < 0.01f)
            {
                return;
            }

            // As much of what is left as a soft start and a soft end leave for this moment.
            float u = Mathf.Clamp01((PhaseTime - From) / (RiseTime - From)), left = (1f - u) * (1f + 2f * u);
            float share = left > 0.001f ? Mathf.Clamp01(6f * u / left * dt / (RiseTime - From)) : 1f;
            Heading += Mathf.DeltaAngle(Heading, Toward(way)) * share;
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
                Mind(player, (at - Position).magnitude);
            }

            bool onGuard = Phase == StagPhase.Stalk || Phase == StagPhase.Scrape;
            _near.Tick(dt, onGuard);
            _behind.Tick(dt, onGuard);
        }

        bool IsBehind(Vector2 at, float reach, float angle)
        {
            Vector2 off = at - Position;
            return off.magnitude < reach && Vector2.Angle(-Forward, off) < angle && Mathf.Abs(off.x * Forward.y - off.y * Forward.x) < _config.KickHalfWidth;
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

        /// <summary>Everyone living has their turn; of three or four whoever helps somebody up comes first.</summary>
        void Next(IReadOnlyList<BossTarget> players)
        {
            if (BossPrey.Helps(players, out _targetId))
            {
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

        /// <summary>With three or more against it: whoever lives and is not its target, those whose turn comes next first.</summary>
        bool Another(IReadOnlyList<BossTarget> players, int place, out BossTarget other)
        {
            for (int i = 0; players.Count > 2 && i < players.Count; i++)
            {
                other = players[(_cursor + i) % players.Count];
                if (other.Alive && other.Id != _targetId && place-- == 0)
                {
                    return true;
                }
            }

            other = default;
            return false;
        }

        /// <summary>Where a player will be so much later.</summary>
        Vector2 Then(BossTarget player, float later)
        {
            _going.TryGetValue(player.Id, out Vector2 going);
            return Flat(player.Position) + going * later;
        }

        /// <summary>Where its target will be; straight ahead if there is none.</summary>
        Vector2 Aim(IReadOnlyList<BossTarget> players, float later) => Find(players, out BossTarget target) ? Then(target, later) : Position + Forward * 6f;

        float Lead => _config.Lead + _config.LeadMore * _done;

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
            Height = 0f;
            IsLured = false;
            Chain.End();
            if (_done < Stage)
            {
                _struck.Clear();
                _thorns.Wither();
                Enter(StagPhase.Gather);
                return;
            }

            Next(players);
            while (Order[_step % Order.Length] == StagAttack.Snare && _done < _config.SnareFrom)
            {
                _step++;
            }

            Attack = _together ? StagAttack.Run : Order[_step % Order.Length];
            _circling = _step % 3 == 1 ? -1 : 1;
            Enter(StagPhase.Stalk);
        }

        void TickStalk(float dt, IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, out BossTarget target))
            {
                Next(players);
                Pace(Position + Forward * 3f, _config.WalkSpeed, _config.TurnSpeed, dt);
                return;
            }

            if (GoesForAnEcho() || Answers(players))
            {
                return;
            }

            Vector2 at = Flat(target.Position);
            Vector2 off = at - Position;
            float far = off.magnitude;
            if (Attacks(players, at, off, far))
            {
                // Only now: an answer to somebody in between does not take the place of what it was about to do. The run together with its echo comes on top.
                _step += _together ? 0 : 1;
                _together = false;
                return;
            }

            if (Attack == StagAttack.Run || Attack == StagAttack.Leap || Attack == StagAttack.Sow)
            {
                // Round its target, at the distance it likes to run from.
                Vector2 round = Way(Toward(-off) + 48f * _circling) * _config.RunFrom;
                Pace(_court.Inside(at + round, _config.EdgeKeep), _config.TrotSpeed, _config.TurnSpeed, dt);
            }
            else
            {
                Pace(at, far > 3.4f ? _config.TrotSpeed : _config.WalkSpeed, _config.TurnSpeed, dt);
            }
        }

        /// <summary>Begins what is next in its order as soon as it stands right for it, or something like it once it has gone about for long enough.</summary>
        bool Attacks(IReadOnlyList<BossTarget> players, Vector2 at, Vector2 off, float far)
        {
            if (PhaseTime < BossNumbers.Rest(Mathf.Lerp(_config.StalkTime, _config.StalkTimeLate, Form)))
            {
                return false;
            }

            bool blocked = _wary > 0f && _court.Between(Position, at, _config.RunHalfWidth);
            bool faces = Vector2.Angle(Forward, off) < 50f;
            bool late = PhaseTime >= BossNumbers.Rest(_config.StalkMost);
            switch (Attack)
            {
                case StagAttack.Run when !blocked && (far >= _config.RunLeast || late):
                    Scrape(players);
                    return true;
                case StagAttack.Rake when faces && far < _config.RakeReach - 0.4f:
                    Rake();
                    return true;
                case StagAttack.Stomp when faces:
                    Stomp();
                    return true;
                case StagAttack.Sow when far >= _config.SowLeast:
                    Sow();
                    return true;
                case StagAttack.Snare:
                    Snare();
                    return true;
                case StagAttack.Slam when faces || late:
                case StagAttack.Stomp when late:
                    Slam();
                    return true;
                case StagAttack.Leap when far > 4f || late:
                case StagAttack.Rake when late:
                case StagAttack.Run when late:
                case StagAttack.Sow when late:
                    Leap();
                    return true;
                default:
                    return false;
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
                float straightThere = Toward(way);
                for (int side = 1; side <= 6 && _court.Ahead(Position, way, PostRoom, Mathf.Min(far, 5f), out _) >= 0; side++)
                {
                    // Try a little to one side, then to the other, then further round.
                    way = Way(straightThere + 14f * side * (side % 2 == 0 ? -1f : 1f));
                }

                Turn(way, turn, dt);
            }

            float straight = Mathf.Clamp01(Vector2.Dot(way, Forward));
            _speed = Mathf.MoveTowards(_speed, speed * Mathf.Lerp(0.35f, 1f, straight), 28f * dt);
            Position = _court.KeepOut(Position + Forward * (_speed * dt), PostRoom, _config.EdgeKeep);
        }

        /// <summary>Whoever plunges at it or stays behind it gets an answer, and between attacks also whoever stays close or cuts at it for too long.</summary>
        bool Answers(IReadOnlyList<BossTarget> players)
        {
            if (_tossRest <= 0f)
            {
                foreach (BossTarget player in players)
                {
                    if (player.Alive && player.Plunging && (Flat(player.Position) - Position).magnitude < _config.TossReach)
                    {
                        Toss(player);
                        return true;
                    }
                }
            }

            bool sore = _temper.IsOver(_config.Temper);
            if ((sore || _behind.IsOver(_config.BehindTime) && _kickRest <= 0f) && SomebodyIsBehind(players))
            {
                Kick();
                return true;
            }

            if (Phase != StagPhase.Stalk)
            {
                return false;
            }

            if (StrikesADrinker(players))
            {
                return true;
            }

            if (!sore && !_near.IsOver(_config.CloseTime))
            {
                return false;
            }

            // Before it, its rack; beside it, its hooves, and thorns all along its sides. Of several before it whoever it has had enough of.
            int before = -1, enough = sore ? _temper.Who : _near.Who;
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - Position;
                if (player.Alive && off.magnitude < _config.RakeReach && Vector2.Angle(Forward, off) < 70f)
                {
                    before = before < 0 || player.Id == enough ? player.Id : before;
                }
            }

            if (before >= 0)
            {
                _targetId = before;
                Rake();
                _step += Attack == Order[_step % Order.Length] ? 1 : 0;
                return true;
            }

            Slam();
            _guards = true;
            _step += Attack == Order[_step % Order.Length] ? 1 : 0;
            return true;
        }

        void Kick()
        {
            Kicks++;
            _kickRest = _config.KickRest;
            _behind.Clear();
            _temper.Clear();
            _speed = 0f;
            _same = 0;
            Count();
            Enter(StagPhase.Kick);
        }

        /// <summary>By chance, but never twice running.</summary>
        bool Surprises(ref bool last) => ByChance(ref last, _config.ChainChance);

        bool ByChance(ref bool last, float chance)
        {
            last = !last && _rng.NextDouble() < chance;
            return last;
        }

        void Begin(StagAttack attack, StagPhase phase)
        {
            _back = _turnsBack = _guards = false;
            _same = Phase == StagPhase.Shift && attack == Attack ? _same + 1 : 1;
            Attack = attack;
            _attacks[(int)attack]++;
            _near.Clear();
            _temper.Clear();
            _speed = 0f;
            _struck.Clear();
            Count();
            Enter(phase);
        }

        // ---- Several attacks in a row (N351) --------------------------------------------------------------------------------

        /// <summary>
        /// An attack begins: the next of its row, or the first of a new one. What takes the place of a run it was only scraping for,
        /// and what follows straight out of a swing, belongs to that one.
        /// </summary>
        void Count()
        {
            if (Phase == StagPhase.Stalk || Phase == StagPhase.Shift)
            {
                Chain.Attack((float)_rng.NextDouble());
            }
        }

        /// <summary>One more run or leap of those it does one after another by itself: in a row it is one more attack.</summary>
        void CountOn()
        {
            _same++;
            if (Chain.GoesOn)
            {
                Chain.Attack(0f);
            }
        }

        /// <summary>How many runs or leaps it does one after another; within a row no more than are left of it.</summary>
        int OneAfterAnother(int usual) => Chain.Begun < 2 ? usual : Mathf.Min(usual, 1 + Chain.Length - Chain.Begun);

        /// <summary>Another attack follows the one that is over. A new part of the fight ends every row.</summary>
        bool RowGoesOn()
        {
            if (Chain.GoesOn && _done < Stage)
            {
                Chain.End();
            }

            return Chain.GoesOn;
        }

        void Shift(IReadOnlyList<BossTarget> players)
        {
            Next(players);
            _slides = _speed > 0f;
            Enter(StagPhase.Shift);
            if (!_slides && _kickRest <= 0f && SomebodyIsBehind(players))
            {
                Kick();
            }
        }

        void Pant()
        {
            Chain.End();
            _speed = 0f;
            OpenFor = BlowFor;
            Enter(StagPhase.Pant);
        }

        /// <summary>It comes round to its target and closes in, only until something fits.</summary>
        void TickShift(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_slides)
            {
                Brake(dt, players);
                if (Phase != StagPhase.Shift)
                {
                    return; // a post has caught it
                }

                _slides = _speed > 0f;
            }

            if (!_slides)
            {
                if (GoesForAnEcho())
                {
                    return;
                }

                if (PhaseTime > _config.RowWait || !RowGoesOn())
                {
                    Pant();
                    return;
                }

                if (StrikesADrinker(players))
                {
                    return;
                }
            }

            if (!Find(players, out BossTarget target))
            {
                Next(players);
                return;
            }

            Vector2 at = Flat(target.Position), off = at - Position;
            if (_slides)
            {
                Turn(off, _config.RowTurn, dt);
            }
            else if (PhaseTime < Chain.Beat || !Follows(players, at))
            {
                Pace(at, off.magnitude > 3.4f ? _config.TrotSpeed : _config.WalkSpeed, _config.RowTurn, dt);
            }
        }

        /// <summary>Goes on with what comes next in its order and fits; with the same as before only if nothing else does, and never a third time.</summary>
        bool Follows(IReadOnlyList<BossTarget> players, Vector2 at)
        {
            for (int i = 0; i < Order.Length * 2; i++)
            {
                StagAttack next = Order[(_step + i) % Order.Length];
                bool again = i >= Order.Length, same = _same > 0 && next == Attack;
                if (same != again || again && _same >= 2 || !Fits(next, at))
                {
                    continue;
                }

                _step += i % Order.Length + 1;
                switch (next)
                {
                    case StagAttack.Run:
                        Scrape(players);
                        break;
                    case StagAttack.Rake:
                        Rake();
                        break;
                    case StagAttack.Slam:
                        Slam();
                        break;
                    case StagAttack.Stomp:
                        Stomp();
                        break;
                    case StagAttack.Sow:
                        Sow();
                        break;
                    case StagAttack.Snare:
                        Snare();
                        break;
                    default:
                        Leap();
                        break;
                }

                return true;
            }

            return false;
        }

        /// <summary>It can do that from where it stands, without going anywhere first.</summary>
        bool Fits(StagAttack attack, Vector2 at)
        {
            Vector2 off = at - Position;
            float far = off.magnitude;
            bool faces = Vector2.Angle(Forward, off) < 50f;
            return attack switch
            {
                StagAttack.Run => far >= _config.RunLeast && !(_wary > 0f && _court.Between(Position, at, _config.RunHalfWidth)),
                StagAttack.Rake => faces && far < _config.RakeReach - 0.4f,
                StagAttack.Slam => faces && far < _config.SlamAhead + _config.SlamRadius,
                StagAttack.Stomp => faces,
                StagAttack.Sow => far >= _config.SowLeast,
                StagAttack.Snare => _done >= _config.SnareFrom && far > _config.SnareRadius,
                _ => far > 4f,
            };
        }

        // ---- Running ----------------------------------------------------------------------------------------------------------

        void Scrape(IReadOnlyList<BossTarget> players)
        {
            Begin(StagAttack.Run, StagPhase.Scrape);
            _left = OneAfterAnother(Of(Together ? _config.Runs : _config.RunsAlone, _done));
            _parts = true;
            _turnsBack = Chains && Surprises(ref _turnedBack);
            Pair(players);
        }

        /// <summary>One it has just heard, whatever it was about to do, also within a row: that is over then. Its eyes would mind a post in between; its ears don't.</summary>
        bool GoesForAnEcho()
        {
            if (IsLured || _rang <= 0f || (_rangAt - Position).magnitude < _config.BaitLeast)
            {
                return false;
            }

            _bait.Take(_config.BaitRest, _config.BaitRestMore);
            _rang = 0f;
            _left = 1;
            Begin(StagAttack.Run, StagPhase.Scrape);
            Chain.End();
            IsLured = true;
            _through = false;
            _events.Add(new StagEvent(StagEventKind.Lured, _rangAt));
            return true;
        }

        void TickScrape(float dt, IReadOnlyList<BossTarget> players, float time)
        {
            if (!Find(players, out _))
            {
                Next(players);
            }

            foreach (float scrape in Scrapes)
            {
                if (Phase == StagPhase.Scrape && Passed(scrape * time, dt))
                {
                    _events.Add(new StagEvent(StagEventKind.Hoof, Hooves));
                }
            }

            if (PhaseTime < time - _config.AimLock)
            {
                if (_speed <= 0f && GoesForAnEcho() || Phase == StagPhase.Scrape && Answers(players))
                {
                    return;
                }

                // Quick enough to come right round, however short the time is.
                float least = 190f / Mathf.Max(0.1f, time - _config.AimLock);
                Turn((IsLured ? _rangAt : Aim(players, Lead + _config.AimLock * 0.5f)) - Position, Mathf.Max(least, Phase == StagPhase.Turn ? _config.AimTurn * 1.7f : _config.AimTurn), dt);
            }

            if (PhaseTime >= time)
            {
                Launch(players);
            }
        }

        void Launch(IReadOnlyList<BossTarget> players)
        {
            _left--;
            _back = false;
            _struck.Clear();
            _speed = _config.RunSpeed;
            _runLeft = RunLength;
            _events.Add(new StagEvent(StagEventKind.Launch, Position));
            _leaves = _left <= 0 && !_turnsBack && !IsLured && Of(_config.Hedges, _done) > 0;
            if (_leaves)
            {
                _thorns.Plant(Of(_config.Hedges, _done));
            }

            Remember(players);

            // Against three and four one echo parts from it with its first run, for somebody who thinks it is not about them; with more pressure with every run.
            if ((_parts || Pressure > 0) && !IsLured && Another(players, 0, out BossTarget other))
            {
                _parts = false;
                _wood.Part(Position, (Flat(other.Position) - Position).normalized, other.Id);
            }

            Enter(StagPhase.Run);
        }

        float BrakeWay => _config.RunSpeed * _config.BrakeTime * 0.5f;

        /// <summary>How far it would run now with its rack down: past whomever it is for, but it has to come to a stop inside the court.</summary>
        float RunLength
        {
            get
            {
                Vector2 to = IsLured ? _rangAt : _lastSeen.TryGetValue(_targetId, out Vector2 seen) ? seen : Position;
                return Mathf.Min(Mathf.Max(_config.RunShortest, Vector2.Dot(to - Position, Forward) + _config.RunBeyond), _court.ToEdge(Position, Forward, _config.EdgeKeep) - BrakeWay);
            }
        }

        void TickRun(float dt, IReadOnlyList<BossTarget> players)
        {
            if (Go(_config.RunSpeed * dt, players))
            {
                return;
            }

            RunThroughEcho();
            _runLeft -= _config.RunSpeed * dt;
            if (_runLeft > 0f)
            {
                return;
            }

            if (_left <= 0 && _turnsBack)
            {
                // It only looked like the last one.
                RunsBack++;
                _turnsBack = false;
                _back = true;
                _left = 1;
            }

            if (_left > 0)
            {
                CountOn();
                Next(players);
                Enter(StagPhase.Turn);
            }
            else if (RowGoesOn())
            {
                Shift(players);
            }
            else
            {
                OpenFor = IsLured ? _config.BaitOpen : BlowFor;
                Enter(StagPhase.Brake);
            }
        }

        void RunThroughEcho()
        {
            if (IsLured && !_through && Vector2.Dot(_rangAt - Position, Forward) < _config.RackReach)
            {
                _through = true;
                _events.Add(new StagEvent(StagEventKind.Fooled, _rangAt));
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
                Position = _court.KeepOut(Position + Forward * (_speed * dt), PostRoom, _config.EdgeKeep);
            }

            RunThroughEcho();
        }

        /// <summary>Straight ahead over everyone in its way. Returns whether a post has caught its rack.</summary>
        bool Go(float step, IReadOnlyList<BossTarget> players)
        {
            int post = _court.Ahead(Position, Forward, _config.RunHalfWidth * CaughtBy, step + _config.RackReach, out float reached);
            step = post >= 0 ? Mathf.Min(step, Mathf.Max(0f, reached - _config.RackReach)) : step;
            bool slides = Phase != StagPhase.Run;
            float reach = step + (slides ? _config.SlideReach : _config.RunReach), width = slides ? _config.SlideHalfWidth : _config.RunHalfWidth;
            _thorns.Trample(Position, Forward, width, reach);
            Catch(players, reach, width);
            Position = _court.Inside(Position + Forward * step, _config.EdgeKeep);
            if (_leaves && !slides)
            {
                _thorns.Trail(Position - Forward * _config.BodyBack, Forward, step);
            }

            if (post < 0)
            {
                return false;
            }

            Snags++;
            _snaggedOn = post;
            OpenFor = IsLured ? _config.BaitSnag : _config.SnagOpen;
            _wary = _config.WaryTime + OpenFor;
            _speed = 0f;
            _left = 0;
            Chain.End();
            _events.Add(new StagEvent(StagEventKind.Snagged, _court.Post(post), post));
            Enter(StagPhase.Snag);
            return true;
        }

        /// <summary>Whoever is so near before it and to its sides. Behind a standing post nothing reaches them.</summary>
        void Catch(IReadOnlyList<BossTarget> players, float reach, float halfWidth)
        {
            Vector2 ahead = Forward, right = new Vector2(ahead.y, -ahead.x);
            _court.Ahead(Position, ahead, _config.RunHalfWidth * CaughtBy, reach, out reach);
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - Position;
                float along = Vector2.Dot(off, ahead), aside = Vector2.Dot(off, right);
                if (player.Alive && along > -_config.BodyBack * 0.5f && along < reach && Mathf.Abs(aside) < halfWidth && _struck.Add(player.Id))
                {
                    _hits.Add(new StagHit(player.Id, StagBlow.Run, (ahead + right * (Mathf.Sign(aside) * 0.7f)).normalized));
                }
            }
        }

        // ---- Near it ------------------------------------------------------------------------------------------------------------

        void Rake()
        {
            Begin(StagAttack.Rake, StagPhase.Rake);
            _twice = _done > 0 || Together;
            _digs = HasTricks && _done >= _config.SnareFrom && ByChance(ref _dug, _config.DigChance);
            _holds = HasTricks && _rng.NextDouble() < _config.HoldChance ? _config.HoldTime : 0f;
        }

        bool InRake(Vector2 at, out float angle)
        {
            Vector2 off = at - Position;
            angle = -Vector2.SignedAngle(Forward, off);
            return off.magnitude < _config.RakeReach && Mathf.Abs(angle) <= _config.RakeAngle;
        }

        void TickRake(float dt, IReadOnlyList<BossTarget> players)
        {
            int swing = Swing;
            bool sows = Attack == StagAttack.Sow, held = _holds > 0f && PhaseTime >= StagSwing.Drawn && PhaseTime < StagSwing.Drawn + _holds;
            if (swing < 0)
            {
                _struck.Clear();
                if (RakeClock < StagSwing.From(SwingsNow - 1) && Find(players, out BossTarget target))
                {
                    // It comes on, so that a step back is not enough. Held back it waits for that step.
                    Vector2 off = Flat(target.Position) - Position;
                    Turn(off, sows ? 260f : 130f, dt);
                    if (off.magnitude > 3.2f && !sows && !held)
                    {
                        Position = _court.KeepOut(Position + Forward * (_config.RakeStep * dt), PostRoom, _config.EdgeKeep);
                    }
                }
            }
            else
            {
                foreach (BossTarget player in players)
                {
                    if (player.Alive && InRake(Flat(player.Position), out float angle) && StagSwing.Reaches(swing, RakeClock, angle / _config.RakeAngle) && _struck.Add(player.Id))
                    {
                        Vector2 ahead = Forward, right = new Vector2(ahead.y, -ahead.x);
                        _hits.Add(new StagHit(player.Id, StagBlow.Rake, (ahead * 0.6f + right * (swing == 0 ? -1f : 1f)).normalized));
                    }
                }
            }

            if (sows)
            {
                Rip(dt, players);
            }

            if (_digs && RakeClock >= DigsAt)
            {
                Snare();
                return;
            }

            if (Passed(StagSwing.To(SwingsNow - 1) + _holds, dt))
            {
                RememberRake();
            }

            float time = (_twice ? RakeTwiceTime : RakeTime) + _holds;
            if (PhaseTime >= time && !GoesOn(players))
            {
                Over(time, players);
            }
        }

        /// <summary>Nobody has parried its last swing: its hind hooves for whoever slipped behind it, and near the end sometimes a run.</summary>
        bool GoesOn(IReadOnlyList<BossTarget> players)
        {
            if (!Chains)
            {
                return false;
            }

            if (SomebodyIsBehind(players))
            {
                Kick();
                return true;
            }

            if (_done < _config.Stages.Length || !Surprises(ref _ranOn))
            {
                return false;
            }

            _left = 1;
            RunsBack++;
            Begin(StagAttack.Run, StagPhase.Turn);
            _back = true;
            return true;
        }

        void Toss(BossTarget player)
        {
            Tosses++;
            _targetId = player.Id;
            _tossRest = _config.TossRest + TossTime;
            _speed = 0f;
            _same = 0;
            _struck.Clear();
            Count();
            Enter(StagPhase.Toss);
        }

        void Slam() => Begin(StagAttack.Slam, StagPhase.Slam);
        void Stomp() => Begin(StagAttack.Stomp, StagPhase.Stomp);

        void TickSlam(float dt, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < SlamAt - (_guards ? _config.GuardWarning : 0.25f))
            {
                Turn(Aim(players, 0f) - Position, 150f, dt);
            }

            if (_guards && Passed(SlamAt - _config.GuardWarning, dt))
            {
                _thorns.Surround(Position, Heading);
            }

            if (Passed(SlamAt, dt))
            {
                _events.Add(new StagEvent(StagEventKind.Hoof, Hooves, 2));
                Crush(players, Hooves, _config.SlamRadius, StagBlow.Slam);
                int hpBonus = HealthLeft <= 0.25f ? 3 : HealthLeft <= 0.5f ? 2 : HealthLeft <= 0.75f ? 1 : 0;
                _rain = Of(_config.Boughs, _done) + hpBonus;
                _rainNext = 0.1f;
            }

            Over(SlamTime, players);
        }

        /// <summary>A bough for everybody with slight organic scatter, escalating at lower HP.</summary>
        void Rain(IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive)
                {
                    Vector2 jitter = new Vector2((float)(_rng.NextDouble() * 2.0 - 1.0), (float)(_rng.NextDouble() * 2.0 - 1.0)) * 1.4f;
                    _wood.Drop(Then(player, _rain % 2 == 0 ? 0f : _config.FallTime * 0.7f) + jitter);
                }
            }

            _rain--;
            float faster = Mathf.Lerp(1f, 0.58f, 1f - Mathf.Clamp01(HealthLeft));
            _rainNext += _config.BoughEvery * faster;
        }

        void Crush(IReadOnlyList<BossTarget> players, Vector2 at, float radius, StagBlow blow)
        {
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - at;
                if (player.Alive && off.magnitude < radius && _struck.Add(player.Id))
                {
                    _hits.Add(new StagHit(player.Id, blow, off.sqrMagnitude > 0.01f ? off.normalized : Forward));
                }
            }
        }

        void TickStomp(float dt, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < Stomps[0] - 0.12f || PhaseTime > Stomps[0] + 0.1f && PhaseTime < Stomps[1] - 0.12f)
            {
                Turn(Aim(players, Lead) - Position, 240f, dt);
            }

            for (int i = 0; i < Stomps.Length; i++)
            {
                if (!Passed(Stomps[i], dt))
                {
                    continue;
                }

                var right = new Vector2(Forward.y, -Forward.x);
                Vector2 hoof = Position + Forward * _config.SlamAhead + right * (i == 0 ? 0.45f : -0.45f);
                _events.Add(new StagEvent(StagEventKind.Hoof, hoof, 1));
                Vector2 way = Aim(players, Lead) - hoof;
                way = way.sqrMagnitude > 0.5f && Vector2.Angle(way, Forward) < 100f ? way.normalized : Forward;
                int sides = _done > 0 ? 1 : 0;
                for (int side = -sides; side <= sides; side++)
                {
                    _wood.Split(hoof, Way(Toward(way) + _config.RootFan * side));
                }

                // Three or four: the same hoof is for one more of them, wherever they stand.
                for (int more = 0; more <= Pressure && more < 2 && Another(players, more, out BossTarget other); more++)
                {
                    _wood.Split(hoof, (Then(other, Lead) - hoof).normalized);
                }

                // The other hoof is for the other player.
                Next(players);
            }

            Over(StompTime, players);
        }

        // ---- Leaping ------------------------------------------------------------------------------------------------------------

        void Leap()
        {
            Begin(StagAttack.Leap, StagPhase.Leap);
            _left = OneAfterAnother(_done > 0 ? 2 : 1);
        }

        void TickLeap(float dt, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < LeapUp)
            {
                Turn(Aim(players, 0f) - Position, 520f, dt);
                return;
            }

            if (Passed(LeapUp, dt))
            {
                _from = Position;
                _to = _court.KeepOut(Aim(players, _config.LeapTime * (0.35f + 0.2f * _done)), _config.BodyFront, _config.EdgeKeep);
                Heading = (_to - _from).sqrMagnitude > 0.2f ? Toward(_to - _from) : Heading;
                _events.Add(new StagEvent(StagEventKind.Leapt, _from));
            }

            float u = Mathf.Clamp01((PhaseTime - LeapUp) / _config.LeapTime);
            Position = Vector2.Lerp(_from, _to, u);
            Height = 4f * _config.LeapHeight * u * (1f - u);
            if (u < 1f)
            {
                return;
            }

            Height = 0f;
            _left--;
            _struck.Clear();
            _last = _left <= 0 && !RowGoesOn();
            _events.Add(new StagEvent(StagEventKind.Landed, Position));
            Crush(players, Position + Forward * LandsAhead, _config.LandRadius, StagBlow.Landing);
            Enter(StagPhase.Land);
        }

        void TickLand(IReadOnlyList<BossTarget> players)
        {
            if (_last)
            {
                After(LandFor, players);
            }
            else if (PhaseTime >= LandLeast)
            {
                if (_left > 0)
                {
                    CountOn();
                    Next(players);
                    Enter(StagPhase.Leap);
                }
                else if (RowGoesOn())
                {
                    Shift(players);
                }
                else
                {
                    // A new part has begun meanwhile: this was the last after all.
                    _last = true;
                }
            }
        }

        // ---- The peal -------------------------------------------------------------------------------------------------------------

        void TickGather(float dt, IReadOnlyList<BossTarget> players)
        {
            Vector2 way = _court.Middle - Position;
            if (way.magnitude > 0.5f && PhaseTime < 4f)
            {
                float off = Vector2.Angle(Forward, way);
                Turn(way, 460f, dt);
                _speed = Mathf.MoveTowards(_speed, off < 30f ? _config.GatherSpeed : 2f, 40f * dt);
                float step = Mathf.Min(_speed * dt, way.magnitude);
                if (_speed > _config.GatherSpeed * 0.6f)
                {
                    Catch(players, step + _config.RunReach, _config.RunHalfWidth);
                }

                Position = _court.KeepOut(Position + (off < 30f ? way.normalized : Forward) * step, PostRoom, _config.EdgeKeep);
                return;
            }

            _speed = 0f;
            _waves = 0;
            _court.RaiseAll();
            _events.Add(new StagEvent(StagEventKind.PostsRaised, _court.Middle));
            Enter(StagPhase.Peal);
        }

        void TickPeal(float dt, IReadOnlyList<BossTarget> players)
        {
            Heading = Mathf.MoveTowardsAngle(Heading, 180f, 200f * dt);
            int waves = Of(_config.Waves, _done);
            if (_waves < waves && PhaseTime >= PealFirst + _config.WaveEvery * _waves)
            {
                _events.Add(new StagEvent(StagEventKind.Rang, _court.Middle, _waves));
                Wave(_waves++);
            }

            if (_waves >= waves && PhaseTime >= PealFirst + _config.WaveEvery * waves)
            {
                _done++;
                _turnedBack = _ranOn = _dug = true; // the first of each kind is as it was
                _events.Add(new StagEvent(StagEventKind.Pealed, _court.Middle, _done));
                StepOut(players);
                Stalk(players);
            }
        }

        /// <summary>Boughs in organically randomized angle strips across the court, growing denser as HP drops.</summary>
        void Wave(int wave)
        {
            float baseAngle = (float)(_rng.NextDouble() * Mathf.PI);
            Vector2 axis = new Vector2(Mathf.Cos(baseAngle), Mathf.Sin(baseAngle));
            Vector2 perp = new Vector2(-axis.y, axis.x);
            float shift = ((float)_rng.NextDouble() - 0.5f) * 0.9f + (wave % 2 == 0 ? 0.5f : 0f);
            float reach = _court.Radius - 0.6f;
            float stripEvery = Mathf.Max(2.2f, _config.StripEvery * Mathf.Lerp(0.8f, 1.0f, Mathf.Clamp01(HealthLeft)));
            int most = Mathf.CeilToInt(reach / stripEvery) + 1;
            for (int strip = -most; strip <= most; strip++)
            {
                float across = (strip + shift) * stripEvery;
                float half = reach * reach - across * across;
                if (half <= 0f)
                {
                    continue;
                }

                half = Mathf.Sqrt(half);
                int count = Mathf.Max(1, Mathf.RoundToInt(half * 2f / _config.StripStep));
                for (int i = 0; i < count; i++)
                {
                    float along = Mathf.Lerp(-half, half, (i + 0.5f) / count) + (float)(_rng.NextDouble() - 0.5) * 0.85f;
                    float jitterAcross = (float)(_rng.NextDouble() - 0.5) * 0.65f;
                    Vector2 off = axis * along + perp * (across + jitterAcross);
                    _wood.Drop(_court.Middle + off, 0.05f * (i % 3) + (float)_rng.NextDouble() * 0.08f);
                }
            }
        }
    }
}
