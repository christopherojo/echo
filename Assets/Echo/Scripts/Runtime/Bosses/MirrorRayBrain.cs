using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum RayPhase
    {
        /// <summary>Circling over its pool before anyone has come in.</summary>
        Waiting,

        /// <summary>Overhead, on its way to where its next attack begins.</summary>
        Glide,

        /// <summary>Between two attacks of a row: low over the water it comes round to whom the next one is for.</summary>
        Turn,

        /// <summary>Low and slow, turning after its target: a rake or a skip is coming.</summary>
        Aim,

        /// <summary>A <see cref="RayFlight"/> under way.</summary>
        Strike,
        Dive,

        /// <summary>Only its shadow shows, following its target.</summary>
        Under,

        /// <summary>The water swells where it will come out.</summary>
        Swell,

        /// <summary>So deep that nothing shows of it, for as long as it likes.</summary>
        Deep,

        /// <summary>Out of the water and up, before it chooses where it falls.</summary>
        Leap,

        /// <summary>Low on the water with a relay open, or both.</summary>
        Drift,

        /// <summary>Its tail swings round behind it.</summary>
        Lash,

        /// <summary>It slaps the water with both wings and is off: once both relays have given all they could, or for whoever still stands at its flanks.</summary>
        Slap,

        /// <summary>It lies on the water. It is over.</summary>
        Settled,
    }

    /// <summary>Where it comes down out of a leap.</summary>
    public enum RayAim
    {
        /// <summary>Where somebody is about to be: whoever rolls on without looking rolls into it.</summary>
        Ahead,

        /// <summary>Where they are.</summary>
        Here,

        /// <summary>Somewhere else round them.</summary>
        Aside,
    }

    /// <summary>A player caught by the Ray, or by its reflection.</summary>
    public readonly struct RayHit
    {
        public readonly int Id;
        public readonly RayBlow Blow;
        public readonly bool ByEcho;

        /// <summary>The way it pushes them (x, z).</summary>
        public readonly Vector2 Push;

        public RayHit(int id, RayBlow blow, bool byEcho, Vector2 push)
        {
            Id = id;
            Blow = blow;
            ByEcho = byEcho;
            Push = push;
        }
    }

    /// <summary>
    /// Water it has just sent out: a ring from where its whole body came down, or one straight front from a wing (N407).
    /// </summary>
    public readonly struct RaySplash
    {
        /// <summary>The middle of the ring, or of the front as it sets off.</summary>
        public readonly Vector2 At;

        /// <summary>The way the front runs; none: a ring.</summary>
        public readonly Vector2 Way;

        /// <summary>A ring from a landing; otherwise from a skip's touch, which runs out sooner.</summary>
        public readonly bool Big;

        /// <summary>A front from where a wing dipped for a rake; otherwise from the slap of one, or from its reflection's, which runs out sooner.</summary>
        public readonly bool Dip;

        public bool IsFront => Way != Vector2.zero;

        RaySplash(Vector2 at, Vector2 way, bool big, bool dip)
        {
            At = at;
            Way = way;
            Big = big;
            Dip = dip;
        }

        public static RaySplash Ring(Vector2 at, bool big) => new RaySplash(at, Vector2.zero, big, dip: false);
        public static RaySplash Front(Vector2 at, Vector2 way, bool dip) => new RaySplash(at, way, big: false, dip);
    }

    /// <summary>
    /// The Mirror Ray's timing, flight and decisions, engine-free. It is always on the move: it glides overhead to where an attack
    /// can begin, turns after one player, and strikes along a line that is fixed a moment before. Where a wing dips for a
    /// rake a wave runs on along its way: clear the wing first, then its wave. Each strike leaves it low on the water with a relay open on the side it used, or both. Whoever keeps to the pool's edge is charged across it; whoever
    /// lingers behind it meets its tail, and whoever does at its flanks, or has emptied its relays, a wave from the slap of each wing. Whoever
    /// drinks where it can get at them may have it come for them (N416). A salt shelf is no refuge: it
    /// skips over those. Sometimes it goes so deep that nothing shows of it, leaps out and falls on a place it chooses only up there.
    /// Often it strings several attacks together before it lies there, and then for longer (N351): its tail belongs to those too, for
    /// whoever is behind it, and the deep only ever ends such a row.
    /// From its second part on its reflection repeats the last attack from the other side. The waves of a player's own echo draw it
    /// away from the players, and break its reflection. One parry of its wing only takes the blow away; not the first one brings it down.
    /// With three or four who stand nobody looks on: both relays open every time, so that there is room for all of them, its wings and its
    /// skips go for two at once, and while it lies there its tail comes round once behind it. Whoever meets that first guards those who strike.
    /// </summary>
    public sealed class MirrorRayBrain
    {
        public const int Left = 0, Right = 1;
        const float EdgeShare = 0.76f, HomeShare = 0.55f;
        const float DriftSpeed = 1.5f, AimSpeed = 1.8f, AimTurn = 300f;

        static readonly RayAttack[] Order = { RayAttack.Rake, RayAttack.Plunge, RayAttack.Rake, RayAttack.Skip, RayAttack.Breach, RayAttack.Rake, RayAttack.Plunge, RayAttack.Skip };

        /// <summary>
        /// As its tail draws back, and as it swings, its rear goes the same way (degrees a second): so it comes round to the flanks, where the
        /// others strike.
        /// </summary>
        const float RearWinds = 30f, RearSwings = 120f;

        /// <summary>The swing of its tail is followed in steps no larger than this (degrees).</summary>
        const float TailStep = 4f;

        /// <summary>A wing whose blow was only stopped springs up for so long (s).</summary>
        const float JoltTime = 0.3f;

        /// <summary>Its raised wing while it holds a rake back (degrees).</summary>
        const float HeldWing = 68f;

        /// <summary>A tail that was stopped springs back so far (degrees).</summary>
        const float TailSprings = 50f;

        /// <summary>Its tail, among the attacks of a row; the others go by their <see cref="RayAttack"/>.</summary>
        const int TailKind = -1;

        /// <summary>From nearer than this to its middle nobody is met by its tail once it has its back to them (m).</summary>
        const float TailNear = 3f;

        /// <summary>It comes for whoever drinks from no farther away than this (m).</summary>
        const float DrinkFar = 15f;

        /// <summary>As it makes room it stays within this share of the pool, and slows down over the last bit (m).</summary>
        const float RoomShare = 0.92f, RoomSpare = 0.3f;

        readonly MirrorRayConfig _config;
        readonly PoolShape _pool;
        readonly float _floor;
        readonly System.Random _random;

        /// <summary>For its rows, so that the lots of its plunges stay what they are.</summary>
        readonly System.Random _rowLots;
        readonly List<RayHit> _hits = new List<RayHit>();
        readonly List<RaySplash> _splashes = new List<RaySplash>();
        readonly HashSet<int> _struck = new HashSet<int>();
        readonly HashSet<int> _struckByEcho = new HashSet<int>();
        readonly Dictionary<int, float> _atEdge = new Dictionary<int, float>();
        readonly Dictionary<int, Vector2> _lastSeen = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> _going = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Footing> _footing = new Dictionary<int, Footing>();
        readonly BossPrey _prey = new BossPrey();
        readonly List<BossTarget> _low = new List<BossTarget>();
        readonly HashSet<int> _drinking = new HashSet<int>();
        readonly float[] _open = new float[2];
        readonly float[] _room = new float[2];
        readonly int[] _attacks = new int[System.Enum.GetValues(typeof(RayAttack)).Length];

        RayPose _pose;
        RayAttack _plan;
        RayAttack _last;
        int _targetId;
        int _cursor;
        int _side = 1;
        int _touched;
        float _dipLeft;
        bool _second;
        bool _lashed;
        bool _met;
        bool _parried;
        int _shaken;
        float _jolt;
        float _diveFrom;
        float _deep;
        float _lastDeep = 0.5f;
        float _heapLeft;
        bool _heapBig;
        bool _slapped;
        Vector2? _lure;
        bool _deaf;
        float _speed;
        float _driftLength;
        float _glideLeast;

        /// <summary>It has made up its mind to come for this one, who drinks; -1 for nobody.</summary>
        int _thirsty = -1;

        /// <summary>So much longer than usual it holds its wing before this rake (s).</summary>
        float _held;

        /// <summary>Which part of the fight it is in. And of its row: what it did last (-1: its tail), so many times running, whether the one now is its tail, and whether the deep comes at its end.</summary>
        int _stage;
        int _kind;
        int _alike;
        bool _tails;
        bool _deepLast;

        /// <summary>So many stand now. And with three or more: over whom its skip goes on its way to its target (-1: nobody); the last attack was for somebody at the edge; its tail comes round in this opening, and began to so far into it (s; -1: it doesn't now).</summary>
        int _standing;
        int _through = -1;
        bool _charged;
        bool _sweeps;
        float _sweepFrom = -1f;

        /// <summary>A sword has stopped its tail: where that was, and when (s of <see cref="TailTime"/>; -1: nobody has).</summary>
        float _tailMetAt;
        float _tailMetTime = -1f;

        RayFlight _echo;
        RayAttack _echoAttack;
        int _echoTarget;
        int _echoSide;
        float _echoTime = -1f;
        float _echoDistance;
        Vector2 _echoFrom;
        float _echoHeading;
        bool _echoLanded;
        int _echoTouched;

        /// <param name="floor">The height players stand at in the pool.</param>
        /// <param name="seed">What it draws its lots from: how long it stays down, and where it falls.</param>
        public MirrorRayBrain(MirrorRayConfig config, PoolShape pool, float floor, int seed = 1)
        {
            _config = config;
            _pool = pool;
            _floor = floor;
            _random = new System.Random(seed);
            _rowLots = new System.Random(seed ^ 0x2F6E2B1);
            Reset();
        }

        /// <summary>How many attacks follow one another before it lies on the water. The owner sets it as the fight begins.</summary>
        public BossChain Chain { get; } = new BossChain();

        public RayPhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        public RayPose Pose => _pose;

        /// <summary>What it is about to do, or doing.</summary>
        public RayAttack Attack => _plan;

        /// <summary>The strike under way; null between strikes.</summary>
        public RayFlight Flight { get; private set; }

        /// <summary>Whom it is after; -1 for nobody.</summary>
        public int TargetId => _targetId;

        /// <summary>Set by the owner from what its relays still hold.</summary>
        public float ChargeLeft { get; set; }

        /// <summary>
        /// Set by the owner as the fight begins: it is one for two. Its rhythm goes by that alone; whatever is for a partner looks for
        /// one among those who stand, so one alone can win it as well.
        /// </summary>
        public bool Together { get; set; }

        /// <summary>The usual length of the wind-up that is running now (s); 0 when none is.</summary>
        public float Tell => Phase == RayPhase.Aim ? AimLength : Phase == RayPhase.Swell ? _config.SwellTime
            : Phase == RayPhase.Leap ? _config.PlungeUp + _config.PlungeFalls : Phase == RayPhase.Strike && Flight.Attack == RayAttack.Plunge ? _config.PlungeFalls
            : TailTime >= 0f && TailTime < _config.LashTell ? _config.LashTell : Phase == RayPhase.Slap && PhaseTime < _config.SlapTell ? _config.SlapTell : 0f;

        /// <summary>Attacks of one kind begun.</summary>
        public int Attacks(RayAttack kind) => _attacks[(int)kind];
        public int Lashes { get; private set; }
        public int Slaps { get; private set; }

        /// <summary>It goes for the waves of a player's echo, not for a player.</summary>
        public bool IsLured => _lure.HasValue;

        /// <summary>Times it did, and reflections those waves have broken.</summary>
        public int Lures { get; private set; }
        public int Broken { get; private set; }
        public int Echoes { get; private set; }

        /// <summary>Openings so far.</summary>
        public int Openings { get; private set; }

        /// <summary>How often a parry has brought it down, and whether its wing was parried since then: the next one will.</summary>
        public int Crashes { get; private set; }
        public bool IsShaken => _shaken > 0;

        /// <summary>How it chose the place of its last plunge.</summary>
        public RayAim Aimed { get; private set; }

        /// <summary>It has just come down there out of a plunge; null at every other moment.</summary>
        public Vector2? Crashed { get; private set; }

        /// <summary>Where the water heaps up round it after that, and how far: 0 to 1; 0 as well once the ring is off.</summary>
        public Vector2 HeapAt { get; private set; }
        public float HeapRise => _heapLeft > 0f ? 1f - _heapLeft / Mathf.Max(0.01f, _config.PlungeHeap) : 0f;

        public IReadOnlyList<RaySplash> Splashes => _splashes;
        public bool IsOpen(int side) => _open[side] > 0f && _room[side] > 0f;

        /// <summary>The low wing of a rake: 1 right, -1 left.</summary>
        public int Side => _side;

        /// <summary>Where its wing went in last, which way that flew, and how far the water there has heaped up: 0 to 1; 0 as well once the wave is off.</summary>
        public Vector2 DipAt { get; private set; }
        public Vector2 DipWay { get; private set; }
        public float DipRise => _dipLeft > 0f ? 1f - _dipLeft / _config.DipRise : 0f;

        /// <summary>It is down among the players, so that they cannot walk through it.</summary>
        public bool IsLow => Phase == RayPhase.Drift || Phase == RayPhase.Lash || Phase == RayPhase.Slap || Phase == RayPhase.Aim || Phase == RayPhase.Turn;

        /// <summary>Where it comes down when its charge is spent; its piece of the crown rises there (PT-29).</summary>
        public Vector2 SettledAt { get; private set; }
        RayPose _fallFrom;

        /// <summary>Seconds since its tail began to draw back, in a phase of its own or while it lies open; -1 when it doesn't.</summary>
        public float TailTime => Phase == RayPhase.Lash ? PhaseTime : Phase == RayPhase.Drift && _sweepFrom >= 0f ? PhaseTime - _sweepFrom : -1f;

        /// <summary>Its swing has begun: 0 to 1; -1 when it doesn't swing.</summary>
        public float LashShare => TailTime >= _config.LashTell ? Mathf.Min(1f, (TailTime - _config.LashTell) / _config.LashTime) : -1f;

        /// <summary>A sword has stopped this swing of its tail: it catches nobody any more.</summary>
        public bool TailMet => _tailMetTime >= 0f;

        /// <summary>How many of <see cref="MirrorRayConfig.Stages"/> are behind it.</summary>
        public int Stage
        {
            get
            {
                int stage = 0;
                while (stage < _config.Stages.Length && ChargeLeft <= _config.Stages[stage])
                {
                    stage++;
                }

                return stage;
            }
        }

        // ---- The reflection, as others see it -------------------------------------------------------------------------

        /// <summary>It is up, or coming up.</summary>
        public bool EchoUp => _echoTime >= 0f;

        /// <summary>It has yet to strike, or is striking.</summary>
        public bool EchoStrikes => EchoUp && !_echoLanded;

        /// <summary>The flight it is on; null while it still rises.</summary>
        public RayFlight EchoFlight => _echo;
        public RayAttack EchoAttack => _echoAttack;

        /// <summary>Whom it is for; -1 while it isn't there.</summary>
        public int EchoTargetId => EchoUp ? _echoTarget : -1;
        public RayPose EchoPose { get; private set; }

        /// <summary>0 not there, 1 at its clearest.</summary>
        public float EchoShown { get; private set; }

        /// <summary>Where a breach of it will come up.</summary>
        public Vector2 EchoFrom => _echoFrom;

        /// <summary>How far its coming has got: 0 to 1.</summary>
        public float EchoRise => _echoTime < 0f ? 0f : Mathf.Clamp01(_echoTime / _config.EchoTell);

        /// <summary>Never in its first part, whatever the numbers say (N308).</summary>
        bool EchoWanted => Stage > 0 && ChargeLeft <= (Together ? _config.EchoFromTogether : _config.EchoFrom);
        bool EchoTogether => Together && ChargeLeft <= _config.TogetherFrom;

        // ---- What the owner tells it --------------------------------------------------------------------------------------

        public void Begin()
        {
            _glideLeast = _config.GlideTime + 0.4f;
            Plan(null);
            Enter(RayPhase.Glide);
        }

        /// <summary>Everybody is down: it goes back to its circles.</summary>
        public void Reset()
        {
            Vector2 at = _pool.Centre + new Vector2(0f, _pool.Radii.y * HomeShare);
            _pose = new RayPose { Position = at, Heading = 90f, Height = _config.GlideHeight };
            _speed = _config.GlideSpeed * 0.6f;
            Flight = null;
            _targetId = -1;
            _cursor = 0;
            _second = _lashed = _met = _parried = _slapped = _deaf = false;
            _thirsty = -1;
            _drinking.Clear();
            _held = 0f;
            _shaken = 0;
            _dipLeft = _heapLeft = _jolt = 0f;
            Crashed = null;
            _lure = null;
            _footing.Clear();
            _atEdge.Clear();
            _lastSeen.Clear();
            _going.Clear();
            _prey.Clear();
            _open[0] = _open[1] = 0f;
            _tails = _deepLast = _charged = _sweeps = false;
            _sweepFrom = _tailMetTime = -1f;
            Chain.End();
            ChargeLeft = 1f;
            StopEcho();
            Enter(RayPhase.Waiting);
        }

        /// <summary>Its charge is spent: it drops onto the water, slides out and lies there (N119: then it bursts).</summary>
        public void Settle()
        {
            SettledAt = _pool.Keep(_pose.Position, 0.85f);
            Flight = null;
            _lure = null;
            _dipLeft = _heapLeft = _jolt = 0f;
            _shaken = 0;
            Crashed = null;
            Chain.End();
            StopEcho();
            _open[0] = _open[1] = 0f;
            _fallFrom = _pose;
            Enter(RayPhase.Settled);
        }

        /// <summary>A blow on an open relay. False if its lid is shut.</summary>
        public bool HurtRelay(int side, float damage)
        {
            if (!IsOpen(side))
            {
                return false;
            }

            _room[side] -= damage;
            return true;
        }

        /// <summary>
        /// The low wing has met a sword at the right moment. That takes the blow away and shakes it; once it has been shaken often enough,
        /// it comes down where it is, with both relays open, and that ends its row. One rake counts once, however many parry it.
        /// </summary>
        public void Parried()
        {
            if (Phase != RayPhase.Strike || Flight.Attack != RayAttack.Rake || _met)
            {
                return;
            }

            _met = true;
            _shaken++;
            if (_shaken < _config.ParriesToCrash)
            {
                _jolt = JoltTime;
                return;
            }

            _shaken = 0;
            Crashes++;
            Chain.End();
            _parried = true;
            _dipLeft = 0f;
        }

        /// <summary>The same for its reflection, which breaks.</summary>
        public void EchoParried() => StopEcho();

        /// <summary>One of the players' echoes, or the water one of them stirred, has got to its reflection. False if that isn't there, or has struck already.</summary>
        public bool BreakEcho()
        {
            if (!EchoStrikes)
            {
                return false;
            }

            Broken++;
            StopEcho();
            return true;
        }

        /// <summary>
        /// Echoes have worn it down (N427): it drops onto the water where it is, both relays open, and its reflection goes with it. False while
        /// it can't: under the water or on its way out of it and down, while it lies there anyway, and as it has just torn itself loose from that.
        /// </summary>
        public bool StrainOpens()
        {
            bool can = Phase switch
            {
                RayPhase.Glide => PhaseTime >= _glideLeast,
                RayPhase.Turn => true,
                RayPhase.Aim => true,
                RayPhase.Strike => Flight.Attack == RayAttack.Rake || Flight.Attack == RayAttack.Skip,
                RayPhase.Lash => _kind == TailKind,
                _ => false,
            };
            if (!can)
            {
                return false;
            }

            StopEcho();
            Chain.End();
            _shaken = 0;
            _dipLeft = _jolt = 0f;
            _speed = 4f;
            _parried = true;
            BeginDrift(_config.CrashOpen, left: true, right: true, Together ? 1f : _config.StrainRoomAlone);
            return true;
        }

        /// <summary>
        /// Its tail has met a sword. That takes the blow away from whoever holds it. With three or more who stand it stops the tail as well:
        /// it gets to nobody who stands farther along its way.
        /// </summary>
        public void TailParried()
        {
            if (_standing < 3 || LashShare < 0f || TailMet)
            {
                return;
            }

            _tailMetAt = TailAngle;
            _tailMetTime = TailTime;
        }

        /// <summary>
        /// A wave of a player's echo has run out this far from where the echo stirred the water. It breaks the reflection if it
        /// gets to it. And it draws the Ray itself, which hunts whatever stirs the water: it goes down there and comes up under
        /// nobody. It doesn't fall for that twice running.
        /// </summary>
        public void Stirred(Vector2 at, float radius)
        {
            if ((EchoPose.Position - at).magnitude <= radius)
            {
                BreakEcho();
            }

            if (_deaf || Phase != RayPhase.Glide && Phase != RayPhase.Dive && Phase != RayPhase.Under && Phase != RayPhase.Deep)
            {
                return;
            }

            if (!_lure.HasValue)
            {
                Lures++;
            }

            // Where the water was stirred last.
            _lure = _pool.Keep(at, 0.85f);
            if (Phase != RayPhase.Deep)
            {
                _plan = RayAttack.Breach;
            }
        }

        /// <summary>Seconds until the wing of a coming rake reaches this player; -1 if it won't.</summary>
        public float TimeToWing(Vector3 player)
        {
            if (Phase == RayPhase.Strike)
            {
                float at = Flight.WingReaches(player);
                return at < 0f || at < PhaseTime ? -1f : at - PhaseTime;
            }

            float left = AimLength - PhaseTime;
            if (Phase != RayPhase.Aim || _plan != RayAttack.Rake || left > _config.AimLock)
            {
                return -1f;
            }

            float reaches = RayFlight.Rake(_config, _pose.Position, _pose.Heading, _side, RakeDistance(new Vector2(player.x, player.z))).WingReaches(player);
            return reaches < 0f ? -1f : reaches + left;
        }

        /// <summary>The same for its reflection.</summary>
        public float EchoTimeToWing(Vector3 player)
        {
            float left = _config.EchoTell - _echoTime;
            if (!EchoUp || _echoAttack != RayAttack.Rake || left > _config.AimLock)
            {
                return -1f;
            }

            float reaches = (_echo ?? Reflected()).WingReaches(player);
            return reaches < 0f || reaches + left < 0f ? -1f : reaches + left;
        }

        /// <summary>Seconds until its body itself strikes this player, which no parry holds: skipping, bursting out, coming down; -1 if it won't.</summary>
        public float TimeToBody(Vector3 player)
        {
            if (Phase == RayPhase.Strike)
            {
                return InTime(Flight.BodyReaches(player), PhaseTime);
            }

            if (Phase == RayPhase.Swell)
            {
                return (Flat(player) - _pose.Position).magnitude < _config.BurstRadius + 0.8f ? Mathf.Max(0.001f, _config.SwellTime - PhaseTime) : -1f;
            }

            float left = AimLength - PhaseTime;
            return Phase == RayPhase.Aim && _plan == RayAttack.Skip && left <= _config.AimLock
                ? InTime(RayFlight.Skip(_config, _pose.Position, _pose.Heading, SkipDistance(_pose.Position, _pose.Heading, Flat(player))).BodyReaches(player), -left) : -1f;
        }

        /// <summary>The same for its reflection.</summary>
        public float EchoTimeToBody(Vector3 player)
        {
            float left = _config.EchoTell - _echoTime;
            if (!EchoUp || left > _config.AimLock)
            {
                return -1f;
            }

            RayFlight flight = _echo ?? Reflected();
            if (flight.Attack == RayAttack.Breach && left > 0f)
            {
                return (Flat(player) - flight.From).magnitude < _config.BurstRadius + 0.8f ? left : -1f;
            }

            return InTime(flight.BodyReaches(player), -left);
        }

        static float InTime(float reaches, float now) => reaches < 0f || reaches <= now ? -1f : reaches - now;

        /// <summary>Seconds until its tail reaches this player; -1 if it won't.</summary>
        public float TimeToTail(Vector3 player)
        {
            if (TailTime < 0f || TailTime >= _config.LashTell + _config.LashTime || TailMet)
            {
                return -1f;
            }

            float wait = Mathf.Max(0f, _config.LashTell - TailTime);
            float meets = TailMeets(Flat(player), _side, wait, Mathf.Max(0f, TailTime - _config.LashTell), Phase == RayPhase.Lash);
            return meets < 0f ? -1f : Mathf.Max(0.001f, wait + meets);
        }

        /// <summary>Seconds of its swing until its tail touches somebody who stays there; -1 if it doesn't.</summary>
        /// <param name="side">The way it swings: 1 to its right.</param>
        /// <param name="wait">It still draws back for so long first (s).</param>
        /// <param name="from">So far into its swing it is already (s).</param>
        /// <param name="alone">Its body turns with it; not while it lies open.</param>
        float TailMeets(Vector2 place, int side, float wait, float from, bool alone)
        {
            RayPose pose = _pose;
            float heading = pose.Heading + (alone ? side * RearWinds * wait : 0f), angle = SwingAngle(alone);
            int steps = Mathf.CeilToInt(2f * angle / TailStep);
            for (int i = 0; i <= steps; i++)
            {
                // The smooth step of its swing the other way round: when it is so far.
                float share = (float)i / steps, t = _config.LashTime * (0.5f - Mathf.Sin(Mathf.Asin(1f - 2f * share) / 3f));
                if (t < from)
                {
                    continue;
                }

                pose.Heading = heading - (alone ? side * RearSwings * (t - from) : 0f);
                if (RayTail.Away(pose.Seen(place), side * Mathf.Lerp(-angle, angle, share)) <= _config.LashWide)
                {
                    return t - from;
                }
            }

            return -1f;
        }

        /// <summary>How far to either side its tail swings: farther while it lies open, as its body doesn't turn with it then.</summary>
        float SwingAngle(bool alone) => alone ? _config.LashAngle : _config.SweepAngle;

        float AimLength => _plan == RayAttack.Skip ? _config.SkipTell : _second ? _config.SecondTell : _config.RakeTell + _held;

        /// <summary>It holds its wing up longer than anyone who counts would think (N416): the wing goes higher still.</summary>
        bool Holds => _held > 0f && _plan == RayAttack.Rake && !_second && PhaseTime > _config.RakeTell - _config.AimLock;

        // ---- Time ---------------------------------------------------------------------------------------------------------

        /// <summary>Moves on. Returns who was caught now.</summary>
        public IReadOnlyList<RayHit> Tick(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _splashes.Clear();
            Crashed = null;
            if (deltaTime <= 0f)
            {
                return _hits;
            }

            if (Stage != _stage)
            {
                // A new part of the fight: the row it was in is over.
                _stage = Stage;
                Chain.End();
            }

            Watch(deltaTime, players);
            float before = PhaseTime;
            PhaseTime += deltaTime;
            for (int side = 0; side < 2; side++)
            {
                _open[side] = Mathf.Max(0f, _open[side] - deltaTime);
            }

            switch (Phase)
            {
                case RayPhase.Waiting:
                    // Round and round over the far half.
                    Hold(deltaTime, 0f, 6f, 4f, 0f, 0f);
                    Fly(deltaTime, Ahead(_pool.Centre + new Vector2(0f, 1.5f), 55f), _config.GlideSpeed * 0.55f, _config.TurnSpeed, _config.GlideHeight);
                    break;

                case RayPhase.Glide:
                    Glide(deltaTime, players);
                    break;

                case RayPhase.Turn:
                    Turn(deltaTime, players);
                    break;

                case RayPhase.Aim:
                    Aim(deltaTime, players);
                    break;

                case RayPhase.Strike:
                    Strike(before, players);
                    break;

                case RayPhase.Dive:
                    float u = Mathf.Clamp01(PhaseTime / _config.DiveTime);
                    _pose.Position = _pool.Keep(_pose.Position + _pose.Forward * (_config.GlideSpeed * 0.8f * deltaTime), 0.92f);
                    _pose.Pitch = -58f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.1f));
                    _pose.Height = Mathf.Lerp(_diveFrom, -2f, u * u);
                    Hold(deltaTime, -34f, -24f, 9f, 0f, -12f);
                    if (u >= 1f)
                    {
                        _deep = _plan == RayAttack.Plunge ? StaysDown() : 0f;
                        Enter(_plan == RayAttack.Plunge ? RayPhase.Deep : RayPhase.Under);
                    }

                    break;

                case RayPhase.Deep:
                    Deep(deltaTime, players);
                    break;

                case RayPhase.Leap:
                    _pose = RayFlight.Leap(_config, _pose.Position, _pose.Heading, PhaseTime / _config.PlungeUp);
                    if (PhaseTime >= _config.PlungeUp)
                    {
                        Launch(RayFlight.Plunge(_config, _pose.Position, ChoosePlace(players), _pose.Heading));
                    }

                    break;

                case RayPhase.Under:
                    Follow(deltaTime, players);
                    break;

                case RayPhase.Swell:
                    Hold(deltaTime, -10f, 0f, 6f, 0f, 0f);
                    if (PhaseTime >= _config.SwellTime)
                    {
                        Launch(RayFlight.Breach(_config, _pose.Position, _pose.Heading));
                    }

                    break;

                case RayPhase.Drift:
                    Drift(deltaTime, players);
                    break;

                case RayPhase.Lash:
                    Lash(before, deltaTime, players);
                    break;

                case RayPhase.Slap:
                    Slap(deltaTime, players);
                    break;

                case RayPhase.Settled:
                    // Down on its nose, faster and faster, and flat onto the water; there it rocks a little and its wings sink.
                    float fall = Mathf.Clamp01(PhaseTime / _config.FallTime), after = Mathf.Max(0f, PhaseTime - _config.FallTime);
                    _pose.Position = Vector2.Lerp(_fallFrom.Position, SettledAt, Mathf.SmoothStep(0f, 1f, fall));
                    _pose.Height = Mathf.Lerp(_fallFrom.Height, 0.05f, fall * fall) + 0.16f * Mathf.Exp(-2.4f * after) * Mathf.Sin(after * 8f);
                    _pose.Roll = Mathf.Lerp(_fallFrom.Roll, 0f, fall);
                    _pose.Pitch = Mathf.Lerp(_fallFrom.Pitch, 0f, fall) - Mathf.Clamp(_fallFrom.Height * 8f, 0f, 22f) * Mathf.Sin(fall * Mathf.PI);
                    if (fall < 1f)
                    {
                        Hold(deltaTime, 38f, 16f, 9f, 0f, 24f); // the air lifts its wings as it falls
                    }
                    else
                    {
                        Hold(deltaTime, -3f, -8f, 6f, 0f, -4f);
                    }

                    break;
            }

            Dip(deltaTime);
            Heap(deltaTime);
            TickEcho(deltaTime, players);
            return _hits;
        }

        /// <summary>Where everybody goes, and how long each has kept to the edge.</summary>
        void Watch(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _standing = BossPrey.Standing(players);
            foreach (BossTarget player in players)
            {
                Vector2 at = Flat(player.Position);
                if (_lastSeen.TryGetValue(player.Id, out Vector2 last))
                {
                    Vector2 now = (at - last) / deltaTime;
                    _going.TryGetValue(player.Id, out Vector2 going);
                    _going[player.Id] = Vector2.Lerp(going, now.magnitude > 20f ? Vector2.zero : now, 1f - Mathf.Exp(-10f * deltaTime));
                }

                _lastSeen[player.Id] = at;
                if (!_footing.TryGetValue(player.Id, out Footing footing))
                {
                    _footing[player.Id] = footing = new Footing();
                }

                footing.Tick(deltaTime, player.Position.y - _floor);
                if (!player.Drinking || !player.Alive)
                {
                    _drinking.Remove(player.Id);
                    _thirsty = _thirsty == player.Id ? -1 : _thirsty;
                }
                else if (_drinking.Add(player.Id) && RowLot() < _config.DrinkAnswer)
                {
                    _thirsty = player.Id;
                }

                _atEdge.TryGetValue(player.Id, out float edge);
                _atEdge[player.Id] = !player.Alive ? 0f : _pool.Share(at) > EdgeShare ? edge + deltaTime : Mathf.Max(0f, edge - 2f * deltaTime);
            }
        }

        /// <summary>What someone stands on: nothing but the water, or one of the salt shelves.</summary>
        sealed class Footing
        {
            // Feet that stay level for so long stand on something (s), which is a shelf if it is between these heights (m).
            // Longer than anyone hangs at the top of a jump.
            const float Settled = 0.25f, Low = 0.4f, High = 1.05f;

            float _feet;
            float _level;

            /// <summary>How high it is. Kept through a jump, until they land again.</summary>
            public float Height { get; private set; }

            public void Tick(float deltaTime, float feet)
            {
                _level = Mathf.Abs(feet - _feet) < 0.6f * deltaTime ? _level + deltaTime : 0f;
                _feet = feet;
                if (_level >= Settled)
                {
                    Height = feet > Low && feet < High ? feet : 0f;
                }
            }
        }

        float Footed(int player) => _footing.TryGetValue(player, out Footing footing) ? footing.Height : 0f;

        // ---- Between attacks ----------------------------------------------------------------------------------------------

        void Glide(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, _targetId, out BossTarget target))
            {
                Plan(players);
                if (_lure.HasValue)
                {
                    _plan = RayAttack.Breach;
                }

                if (!Find(players, _targetId, out target))
                {
                    Hold(deltaTime, 0f, 6f, 4f, 0f, 0f);
                    Fly(deltaTime, Ahead(_pool.Centre, 55f), _config.GlideSpeed, _config.TurnSpeed, _config.GlideHeight);
                    return;
                }
            }

            // Its wing would pass under somebody up on a shelf. It leaps over those instead, and through whoever is on them.
            if (_plan == RayAttack.Rake && Footed(_targetId) > 0f)
            {
                _plan = RayAttack.Skip;
            }

            Vector2 to = _lure ?? Flat(target.Position);
            float away = (to - _pose.Position).magnitude;
            Vector2 goal = to;
            bool there = away < 5.5f;
            bool dives = _plan == RayAttack.Breach || _plan == RayAttack.Plunge;
            if (!dives)
            {
                // From across the pool, so that it has room to come from.
                Vector2 off = _pool.Centre - to;
                goal = _pool.Rim(off.sqrMagnitude > 4f ? off : -_pose.Forward, _plan == RayAttack.Skip ? 0.95f : 0.8f);
                goal = _plan == RayAttack.Skip && ThroughAnother(players, to, out Vector2 behind) ? behind : goal;
                there = (goal - _pose.Position).magnitude < 4f || _plan == RayAttack.Rake && away > 9f && away < 15f && _pool.Share(_pose.Position) < 1f;
            }

            Hold(deltaTime, 0f, 6f, 4f, 0f, 0f);
            Fly(deltaTime, goal, _config.GlideSpeed, _config.TurnSpeed, _config.GlideHeight);
            bool mayStrike = !EchoUp || EchoTogether && _echo != null;
            if (mayStrike && !_lure.HasValue && Find(players, _thirsty, out BossTarget drinker) && Comes(drinker))
            {
                _targetId = drinker.Id;
                _prey.Had(_targetId);
                _thirsty = -1;
                _plan = Footed(_targetId) > 0f ? RayAttack.Skip : RayAttack.Rake;
                Commence(Flat(drinker.Position), players);
                return;
            }

            if (mayStrike && (there && PhaseTime >= _glideLeast || PhaseTime >= Mathf.Max(BossNumbers.Rest(_config.GlideMost), _glideLeast)))
            {
                Commence(to, players);
            }
        }

        /// <summary>From where it is it has room for a run at them, and not too far to go.</summary>
        bool Comes(in BossTarget player)
        {
            float away = (Flat(player.Position) - _pose.Position).magnitude;
            return away >= _config.RowRoom && away <= DrinkFar;
        }

        /// <summary>With three or more who stand: the place at the rim from which a skip at one of them goes over another first. False if there is no room for a run there.</summary>
        bool ThroughAnother(IReadOnlyList<BossTarget> players, Vector2 to, out Vector2 behind)
        {
            behind = to;
            if (_standing < 3 || _lure.HasValue)
            {
                return false;
            }

            float farthest = _config.ThroughRoom;
            int through = _through;
            foreach (BossTarget player in players)
            {
                // Once it has chosen one it stays with them, or it would turn to and fro.
                Vector2 way = Flat(player.Position) - to;
                if (!player.Alive || player.Id == _targetId || _through >= 0 && player.Id != _through || way.magnitude < _config.SkipHalfWidth)
                {
                    continue;
                }

                // Both of them well ahead of where it sets off.
                float room = _pool.Exit(to, way.normalized, 0.95f);
                if (room > farthest && room - way.magnitude > _config.ThroughRoom * 0.5f)
                {
                    farthest = room;
                    through = player.Id;
                    behind = to + way.normalized * room;
                }
            }

            _through = through;
            return behind != to;
        }

        /// <summary>An attack begins: the next one of a row, or the first of a new one. The deep waits until the row's end.</summary>
        void Commence(Vector2 to, IReadOnlyList<BossTarget> players)
        {
            bool within = Chain.IsRunning;
            Chain.Attack(RowLot());
            _deepLast &= within;
            if (_plan == RayAttack.Plunge && Chain.GoesOn)
            {
                _plan = RayAttack.Breach;
                _deepLast = true;
            }

            int kind = _tails ? TailKind : (int)_plan;
            _alike = within && kind == _kind ? _alike + 1 : 1;
            _kind = kind;
            if (_tails)
            {
                Swing();
                return;
            }

            // Later on some of its rakes hang back a moment: whoever has only counted along jumps too early.
            _held = _plan == RayAttack.Rake && Stage > 0 && RowLot() < _config.RakeHeld ? _config.RakeHold : 0f;
            Enter(_plan == RayAttack.Breach || _plan == RayAttack.Plunge ? RayPhase.Dive : RayPhase.Aim);
            if (Phase == RayPhase.Aim)
            {
                ChooseSide(to, players);
            }
        }

        /// <summary>
        /// The next attack and whom it is for. Everybody is gone after in turn; one who keeps to the edge first, but of three or more somebody
        /// is nearly always there, so not twice running.
        /// </summary>
        void Plan(IReadOnlyList<BossTarget> players)
        {
            _second = false;
            _parried = false;
            _through = -1;
            if (players == null)
            {
                _targetId = -1;
                return;
            }

            _targetId = Next(players, _targetId);
            int camper = -1;
            float longest = _config.CampTime;
            int under = 0, alive = 0;
            foreach (BossTarget player in players)
            {
                if (!player.Alive)
                {
                    continue;
                }

                alive++;
                under += (Flat(player.Position) - _pose.Position).magnitude < 4.5f ? 1 : 0;
                if (_atEdge.TryGetValue(player.Id, out float edge) && edge >= longest)
                {
                    longest = edge;
                    camper = player.Id;
                }
            }

            if (alive == 0)
            {
                return;
            }

            _plan = Order[_cursor % Order.Length];
            _charged = camper >= 0 && !(_charged && alive > 2);
            if (_charged)
            {
                _targetId = camper;
                _atEdge[camper] = 0f;
                _plan = RayAttack.Skip;
            }
            else
            {
                _cursor++;
                if (under * 3 >= alive * 2 && _last != RayAttack.Breach && _last != RayAttack.Plunge && _plan == RayAttack.Rake)
                {
                    _plan = RayAttack.Breach;
                }
            }

            _prey.Had(_targetId);
        }

        // ---- Several attacks in a row (N351) ----------------------------------------------------------------------------------

        float RowLot() => (float)_rowLots.NextDouble();

        /// <summary>Against two or more it never comes only once: what is usually a single attack is two in a row (N416).</summary>
        /// <param name="usual">How often a row has one, two, three, ... attacks.</param>
        public static float[] NeverOnce(float[] usual)
        {
            var rows = (float[])usual.Clone();
            if (rows.Length > 1)
            {
                rows[1] += rows[0];
                rows[0] = 0f;
            }

            return rows;
        }

        /// <summary>An attack is over. If its row isn't, it comes round at once to whom the next one is for; otherwise it is to lie down: false.</summary>
        bool GoesOn(IReadOnlyList<BossTarget> players)
        {
            if (!Chain.GoesOn)
            {
                return false;
            }

            // Whoever has lured it with their echo has earned their opening.
            if (_lure.HasValue || !Find(players, _thirsty >= 0 ? _thirsty : Next(players, _targetId), out BossTarget target) || !ChooseNext(target))
            {
                Chain.End();
                return false;
            }

            _targetId = target.Id;
            _thirsty = -1;
            _prey.Had(_targetId);
            _second = false;
            Flight = null;
            Enter(RayPhase.Turn);
            return true;
        }

        /// <summary>What comes next in the row: whatever fits from where it lies, never the same three times running. False if nothing does.</summary>
        bool ChooseNext(in BossTarget target)
        {
            _tails = false;
            if (_deepLast && Chain.Begun + 1 >= Chain.Length)
            {
                _plan = RayAttack.Plunge;
                return true;
            }

            Vector2 off = _pose.Position - Flat(target.Position);
            float away = off.magnitude + Mathf.Min(_pool.Exit(_pose.Position, off.normalized, RoomShare), _config.GlideSpeed * _config.RowMost * 0.7f);
            bool room = away >= _config.RowRoom;
            float Weight(RayAttack attack, float usual) => (int)attack != _kind ? usual : _alike > 1 ? 0f : usual * 0.5f;
            float tail = _kind != TailKind && off.magnitude > TailNear && off.magnitude < RayTail.Root + RayTail.Length - 1f ? _config.RowTail : 0f;
            float rake = room && Footed(target.Id) <= 0f ? Weight(RayAttack.Rake, _config.RowRake) : 0f;
            float skip = room ? Weight(RayAttack.Skip, _config.RowSkip) : 0f;
            float breach = Weight(RayAttack.Breach, _config.RowBreach);
            float all = tail + rake + skip + breach, lot = RowLot() * all;
            if (lot < tail)
            {
                _tails = true;
            }
            else
            {
                _plan = lot < tail + rake ? RayAttack.Rake : lot < tail + rake + skip ? RayAttack.Skip : RayAttack.Breach;
            }

            return all > 0f;
        }

        /// <summary>
        /// It is off the water again and turns to whom the next attack is for, or its back on them if that is its tail. Too near for a run,
        /// it slides back from them first.
        /// </summary>
        void Turn(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (!Chain.GoesOn || !Find(players, _targetId, out BossTarget target) && !Anybody(players, out target))
            {
                LieDown();
                return;
            }

            _targetId = target.Id;
            _speed = 0f;
            Vector2 to = Flat(target.Position), off = _pose.Position - to, away = off.sqrMagnitude > 0.01f ? off.normalized : -_pose.Forward;
            _pose.Heading = Mathf.MoveTowardsAngle(_pose.Heading, RayPose.HeadingOf(_tails ? away : -away), AimTurn * deltaTime);
            _pose.Height = Mathf.Lerp(_pose.Height, 0.9f, 1f - Mathf.Exp(-7f * deltaTime));
            Level(deltaTime, 120f);
            Hold(deltaTime, 26f, 6f, 7f, 0f, 10f);
            bool runs = !_tails && (_plan == RayAttack.Rake || _plan == RayAttack.Skip);
            float lacks = runs ? _config.RowRoom - off.magnitude : 0f;
            if (runs)
            {
                float slides = Mathf.Min(_config.GlideSpeed, Mathf.Max(0f, lacks + RoomSpare) * 8f) * Mathf.Clamp01(PhaseTime / 0.15f);
                Vector2 back = _pose.Position + away * (slides * deltaTime);
                _pose.Position = _pool.Share(back) <= Mathf.Max(RoomShare, _pool.Share(_pose.Position)) ? back : _pose.Position;
            }

            if (PhaseTime >= Chain.Beat && lacks <= 0f && (!_tails || SomeoneBehind(players, alone: true)))
            {
                _plan = runs && Footed(_targetId) > 0f ? RayAttack.Skip : _plan;
                Commence(to, players);
                return;
            }

            if (PhaseTime < _config.RowMost)
            {
                return;
            }

            if (_kind == (int)RayAttack.Breach && _alike > 1)
            {
                LieDown();
                return;
            }

            // They kept up with it, or are behind it no more: down it goes, which it can from anywhere.
            _tails = false;
            _plan = RayAttack.Breach;
            Commence(to, players);
        }

        /// <summary>The row ends without a strike of its own to rest from: both its relays lie open.</summary>
        void LieDown()
        {
            Chain.End();
            BeginDrift(_config.RakeOpen, left: true, right: true);
        }

        // ---- Rake and skip ------------------------------------------------------------------------------------------------

        /// <summary>The side on which its body keeps nearer the middle of the pool. With three or more who stand: the one on which it goes for more of them.</summary>
        void ChooseSide(Vector2 target, IReadOnlyList<BossTarget> players)
        {
            Vector2 way = (target - _pose.Position).normalized;
            var right = new Vector2(way.y, -way.x);
            if (_standing > 2 && _plan == RayAttack.Rake)
            {
                int more = InTheWay(players, target, way, right) - InTheWay(players, target, way, -right);
                if (more != 0)
                {
                    _side = more > 0 ? 1 : -1;
                    return;
                }
            }

            float left = _pool.Share(target + right * _config.RakeAim), other = _pool.Share(target - right * _config.RakeAim);
            _side = Mathf.Abs(left - other) < 0.12f ? -_side : other < left ? 1 : -1;
        }

        /// <summary>How many others a rake at one of them sweeps over, body and wing.</summary>
        /// <param name="wing">To the side of its low wing.</param>
        int InTheWay(IReadOnlyList<BossTarget> players, Vector2 target, Vector2 way, Vector2 wing)
        {
            int count = 0;
            float far = (target - _pose.Position).magnitude + _config.RakeBeyond;
            foreach (BossTarget player in players)
            {
                Vector2 at = Flat(player.Position);
                float ahead = Vector2.Dot(at - _pose.Position, way), aside = Vector2.Dot(at - target, wing) + _config.RakeAim;
                count += player.Alive && player.Id != _targetId && ahead > 1f && ahead < far && aside > -_config.BodyRadius && aside < _config.RakeReach ? 1 : 0;
            }

            return count;
        }

        void Aim(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            bool skip = _plan == RayAttack.Skip;
            float left = AimLength - PhaseTime;
            Vector2 mark = _pose.Position + _pose.Forward * 9f;
            if (Find(players, _targetId, out BossTarget target))
            {
                mark = Flat(target.Position);
                if (left > _config.AimLock)
                {
                    float wanted = skip ? RayPose.HeadingOf(mark - _pose.Position) : RayFlight.RakeHeading(_config, _pose.Position, mark, _side);
                    _pose.Heading = Mathf.MoveTowardsAngle(_pose.Heading, wanted, AimTurn * deltaTime);
                }
            }

            _speed = Mathf.MoveTowards(_speed, _second ? 0.4f : AimSpeed, 26f * deltaTime);
            _pose.Position = _pool.Keep(_pose.Position + _pose.Forward * (_speed * deltaTime), 1.12f);
            float rate = 1f - Mathf.Exp(-7f * deltaTime);
            _pose.Height = Mathf.Lerp(_pose.Height, skip ? RayFlight.SkipHeight : 0.9f, rate);
            _pose.Pitch = Mathf.Lerp(_pose.Pitch, skip ? 12f : 4f, rate);
            _pose.Roll = Mathf.Lerp(_pose.Roll, skip ? 0f : -_side * 16f, rate);
            if (skip)
            {
                Hold(deltaTime, RayFlight.FoldedWing, -26f, 7f, 0f, 16f);
            }
            else
            {
                float up = Holds ? HeldWing : RayFlight.RaisedWing;
                Wings(deltaTime, 7f, _side > 0 ? -6f : up, _side > 0 ? up : -6f, 12f, 12f);
                _pose.TailUp = Mathf.Lerp(_pose.TailUp, Holds ? 24f : 8f, rate);
            }

            if (left <= 0f)
            {
                Launch(skip ? RayFlight.Skip(_config, _pose.Position, _pose.Heading, SkipDistance(_pose.Position, _pose.Heading, mark))
                    : RayFlight.Rake(_config, _pose.Position, _pose.Heading, _side, RakeDistance(mark)));
            }
        }

        /// <summary>A little past the target, but never so far that its relays lie beyond anyone's reach.</summary>
        float RakeDistance(Vector2 mark) => RakeDistance(_pose.Position, _pose.Heading, mark);

        float RakeDistance(Vector2 from, float heading, Vector2 mark)
        {
            Vector2 way = RayPose.Way(heading);
            float past = Mathf.Max(4f, Vector2.Dot(mark - from, way));
            return Mathf.Max(past + 1.2f, Mathf.Min(past + _config.RakeBeyond, _pool.Exit(from, way, 0.8f)));
        }

        float SkipDistance(Vector2 from, float heading, Vector2 mark)
        {
            Vector2 way = RayPose.Way(heading);
            return Mathf.Max(Vector2.Dot(mark - from, way) + 1f, _pool.Exit(from, way, 0.86f));
        }

        void Launch(RayFlight flight)
        {
            Flight = flight;
            _struck.Clear();
            _met = false;
            _touched = 0;
            _last = flight.Attack;
            _attacks[(int)flight.Attack]++;
            Enter(RayPhase.Strike);

            // Its reflection repeats only the last attack of a row.
            if (EchoTogether && !_second && !Chain.GoesOn)
            {
                RaiseEcho();
            }
        }

        /// <summary>The water heaps up where the wing went in, and then the wave runs out, whatever it does itself by now.</summary>
        void Dip(float deltaTime)
        {
            if (_dipLeft <= 0f)
            {
                return;
            }

            _dipLeft -= deltaTime;
            if (_dipLeft <= 0f)
            {
                _splashes.Add(RaySplash.Front(DipAt, DipWay, dip: true));
            }
        }

        void Strike(float before, IReadOnlyList<BossTarget> players)
        {
            RayPose was = _pose;
            _pose = Flight.Pose(PhaseTime);
            _pose.Tail = Mathf.Lerp(was.Tail, 0f, 0.2f);
            Catch(Flight, before, PhaseTime, players, _struck, byEcho: false);
            if (Flight.Attack == RayAttack.Rake && !_parried && before < _config.DipTime && PhaseTime >= _config.DipTime)
            {
                DipAt = _pool.Keep(_pose.Position + _pose.Right * (_side * _config.RakeAim), 0.97f);
                DipWay = _pose.Forward;
                _dipLeft = _config.DipRise;
            }

            if (_jolt > 0f)
            {
                // The wing that was parried springs up, and it sways; then it flies on as if nothing had been.
                float up = Mathf.Sin(Mathf.PI * Mathf.Clamp01(_jolt / JoltTime));
                _pose.WingL += _side < 0 ? 38f * up : 0f;
                _pose.WingR += _side > 0 ? 38f * up : 0f;
                _pose.Roll -= _side * 13f * up;
                _jolt -= PhaseTime - before;
            }

            int touches = Flight.TouchesBy(PhaseTime);
            for (; _touched < touches; _touched++)
            {
                _splashes.Add(RaySplash.Ring(_pose.Position + _pose.Forward * 0.5f, big: false));
            }

            if (_parried)
            {
                _speed = 5f;
                BeginDrift(_config.CrashOpen, left: true, right: true);
                return;
            }

            if (PhaseTime < Flight.Length)
            {
                return;
            }

            switch (Flight.Attack)
            {
                case RayAttack.Rake:
                    _speed = DriftSpeed;
                    if (GoesOn(players))
                    {
                        return;
                    }

                    if (Stage > 0 && !_second && _alike < 2 && Chain.Begun < BossChain.Longest && _attacks[(int)RayAttack.Rake] % 2 == 0 && Find(players, _targetId, out _))
                    {
                        // Round at once, and back with the other wing: with two of them, for the one who thought it was over.
                        _second = true;
                        _targetId = Another(players, onTheWater: true);
                        _side = -_side;
                        Flight = null;
                        Enter(RayPhase.Aim);
                        return;
                    }

                    // One relay has room for two of them: with more who stand the other one opens as well, and both take less.
                    bool both = _second || Chain.Begun > 1, room = _standing > 2;
                    BeginDrift(_config.RakeOpen, left: both || room || _side < 0, right: both || room || _side > 0, room && !both ? _config.RakeRoomMany : 1f);
                    break;

                case RayAttack.Breach:
                    // Its great ring runs only from where it stays, as after a plunge.
                    Vector2 end = Flight.End;
                    _speed = 0f;
                    bool goesOn = GoesOn(players);
                    _splashes.Add(RaySplash.Ring(end, big: !goesOn));
                    if (!goesOn)
                    {
                        BeginDrift(_lure.HasValue ? _config.LureOpen : _config.BreachOpen, left: true, right: true);
                    }

                    break;

                case RayAttack.Plunge:
                    ComeDown(players);
                    break;

                case RayAttack.Skip:
                    _speed = 0f;
                    if (!GoesOn(players))
                    {
                        BeginDrift(_config.SkipOpen, left: true, right: true);
                    }

                    break;
            }
        }

        void Catch(RayFlight flight, float before, float now, IReadOnlyList<BossTarget> players, HashSet<int> struck, bool byEcho)
        {
            foreach (BossTarget player in players)
            {
                if (!player.Alive || struck.Contains(player.Id) || !flight.Catches(before, now, player.Position, _floor, out RayBlow blow))
                {
                    continue;
                }

                struck.Add(player.Id);
                RayPose pose = flight.Pose(now);
                Vector2 off = Flat(player.Position) - pose.Position;
                Vector2 aside = pose.Right * Mathf.Sign(Vector2.Dot(off, pose.Right));
                Vector2 push = blow == RayBlow.Burst ? Flat(player.Position) - flight.From : blow == RayBlow.Landing ? Flat(player.Position) - flight.End
                    : blow == RayBlow.Wing ? pose.Forward : pose.Forward * 0.5f + aside;
                _hits.Add(new RayHit(player.Id, blow, byEcho, push.sqrMagnitude > 0.01f ? push.normalized : pose.Forward));
            }
        }

        // ---- Breach -------------------------------------------------------------------------------------------------------

        void Follow(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _pose.Height = -2f;
            _pose.Pitch = _pose.Roll = 0f;
            Hold(deltaTime, 4f, 0f, 6f, 0f, 0f);
            bool close = false;
            if (Find(players, _targetId, out BossTarget target))
            {
                _going.TryGetValue(target.Id, out Vector2 going);
                Vector2 to = (_lure ?? _pool.Keep(Flat(target.Position) + going * _config.UnderLead, 0.9f)) - _pose.Position;
                close = to.magnitude < 0.9f;
                if (to.sqrMagnitude > 0.05f)
                {
                    _pose.Heading += Mathf.Clamp(Mathf.DeltaAngle(_pose.Heading, RayPose.HeadingOf(to)), -260f * deltaTime, 260f * deltaTime);
                    _pose.Position += Vector2.ClampMagnitude(to, _config.UnderSpeed * deltaTime);
                }
            }

            if (close && PhaseTime >= _config.UnderLeast || PhaseTime >= _config.UnderMost)
            {
                // It falls on toward the middle, so that it never ends out of reach.
                Vector2 ahead = _pose.Position + _pose.Forward * (_config.BreachDistance + 2.5f);
                if (_pool.Share(ahead) > 0.9f)
                {
                    _pose.Heading = RayPose.HeadingOf(_pool.Centre - _pose.Position);
                }

                Enter(RayPhase.Swell);
            }
        }

        // ---- Plunge -------------------------------------------------------------------------------------------------------

        float Draw() => (float)_random.NextDouble();

        /// <summary>How long nothing shows of it this time: never about as long as the last time, so that nobody can count it.</summary>
        float StaysDown()
        {
            _lastDeep = Mathf.Repeat(_lastDeep + 0.3f + 0.4f * Draw(), 1f);
            return Mathf.Lerp(_config.PlungeDeep.x, _config.PlungeDeep.y, _lastDeep);
        }

        void Deep(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            // It is gone; it still glides on for a moment, for whoever sees its shadow sink.
            _pose.Height = Mathf.MoveTowards(_pose.Height, -4f, 5f * deltaTime);
            _pose.Pitch = _pose.Roll = 0f;
            _pose.Position = _pool.Keep(_pose.Position + _pose.Forward * (_config.GlideSpeed * 0.6f * Mathf.Clamp01(1f - PhaseTime * 2.5f) * deltaTime), 0.92f);

            // Its reflection strikes first, and then it comes itself.
            if (PhaseTime < _deep || EchoUp)
            {
                return;
            }

            Vector2 to = _lure ?? (Find(players, _targetId, out BossTarget target) || Anybody(players, out target) ? Flat(target.Position) : _pool.Centre);
            _pose.Position = ComesFrom(to, players);
            _pose.Heading = RayPose.HeadingOf(to - _pose.Position);
            Enter(RayPhase.Leap);
        }

        /// <summary>A place to burst out at, some way from whom it is after and with nobody standing there.</summary>
        Vector2 ComesFrom(Vector2 to, IReadOnlyList<BossTarget> players)
        {
            const int ways = 12;
            float turn = Draw() * 360f, best = float.MinValue;
            Vector2 from = _pool.Centre;
            for (int i = 0; i < ways; i++)
            {
                Vector2 at = _pool.Keep(to + RayPose.Way(turn + i * 360f / ways) * _config.PlungeFrom, 0.88f);
                float free = (at - to).magnitude + 0.8f * Draw();
                foreach (BossTarget player in players)
                {
                    free = player.Alive ? Mathf.Min(free, (at - Flat(player.Position)).magnitude + 0.8f * Draw()) : free;
                }

                if (free > best)
                {
                    best = free;
                    from = at;
                }
            }

            return from;
        }

        /// <summary>At the top of its leap: where somebody will be, where they are, or somewhere else round them.</summary>
        Vector2 ChoosePlace(IReadOnlyList<BossTarget> players)
        {
            if (_lure.HasValue)
            {
                return _lure.Value;
            }

            if (!Find(players, _targetId, out BossTarget target) && !Anybody(players, out target))
            {
                return _pool.Centre;
            }

            float Weight(RayAim aim, float usual) => usual * (Aimed == aim ? 0.5f : 1f);
            float ahead = Weight(RayAim.Ahead, _config.PlungeAhead), here = Weight(RayAim.Here, _config.PlungeHere), aside = Weight(RayAim.Aside, _config.PlungeAside);
            float lot = Draw() * (ahead + here + aside);
            Aimed = lot < ahead ? RayAim.Ahead : lot < ahead + here ? RayAim.Here : RayAim.Aside;

            Vector2 at = Flat(target.Position), way = Vector2.zero;
            _going.TryGetValue(target.Id, out Vector2 going);
            if (Aimed == RayAim.Ahead)
            {
                // Whoever stands still will most likely roll away from it.
                way = going.magnitude > 1.5f ? going * _config.PlungeLead : (at - _pose.Position).normalized * _config.PlungeStep;
            }
            else if (Aimed == RayAim.Aside)
            {
                way = RayPose.Way(Draw() * 360f) * Mathf.Lerp(_config.PlungeOff.x, _config.PlungeOff.y, Draw());
            }

            return _pool.Keep(at + way, 0.86f);
        }

        /// <summary>It lands. The water heaps up round it, and only then its ring runs out. Later on it often goes down again at once.</summary>
        void ComeDown(IReadOnlyList<BossTarget> players)
        {
            Vector2 at = Flight.End;
            float share = _config.PlungeAgain.Length > 0 ? _config.PlungeAgain[Mathf.Min(Stage, _config.PlungeAgain.Length - 1)] : 0f;
            bool again = !_second && !_lure.HasValue && Chain.Begun < BossChain.Longest && Draw() < share && Anybody(players, out _);
            Crashed = HeapAt = at;
            _heapLeft = Mathf.Max(0.001f, _config.PlungeHeap);
            _heapBig = !again;
            _speed = 0f;
            if (!again)
            {
                BeginDrift(_lure.HasValue ? _config.LureOpen : _config.BreachOpen, left: true, right: true);
                return;
            }

            _second = true;
            _targetId = Another(players);
            Flight = null;
            Enter(RayPhase.Dive);
        }

        void Heap(float deltaTime)
        {
            if (_heapLeft <= 0f)
            {
                return;
            }

            _heapLeft -= deltaTime;
            if (_heapLeft <= 0f)
            {
                _splashes.Add(RaySplash.Ring(HeapAt, big: _heapBig));
            }
        }

        // ---- Openings -----------------------------------------------------------------------------------------------------

        /// <summary>
        /// It lies on the water. The longer the row before that was, the longer, and the more a relay takes until its lid falls shut; and the
        /// more who strike it, by as much as its charge grows with them.
        /// </summary>
        /// <param name="share">Of what a relay usually takes.</param>
        void BeginDrift(float open, bool left, bool right, float share = 1f)
        {
            open *= Chain.OpenShare;
            float room = (Together ? _config.RelayRoomTogether * (1f + BossNumbers.MoreForEach * Mathf.Max(0, _standing - 2)) : _config.RelayRoom) * Chain.OpenShare * share;
            _tails = _deepLast = false;

            // Whoever has parried it down or lured it has earned their opening, and its tail never comes twice running.
            _sweeps = _standing > 2 && !_parried && !_lure.HasValue && _kind != TailKind;
            _sweepFrom = _tailMetTime = -1f;
            _open[Left] = left ? open : 0f;
            _open[Right] = right ? open : 0f;
            _room[Left] = _room[Right] = room;
            _driftLength = open;
            Openings++;
            _deaf = _lure.HasValue;
            _lure = null;
            bool echo = !_parried && EchoWanted && !EchoUp;
            _parried = false;
            Flight = null;
            Enter(RayPhase.Drift);
            if (echo && !EchoTogether)
            {
                RaiseEcho();
            }
        }

        void Drift(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            // Slowly on, turning toward the middle.
            float turn = Mathf.DeltaAngle(_pose.Heading, RayPose.HeadingOf(_pool.Centre - _pose.Position));
            if (_pool.Share(_pose.Position) > 0.35f && TailTime < 0f)
            {
                _pose.Heading += Mathf.Clamp(turn, -32f * deltaTime, 32f * deltaTime);
            }

            _speed = Mathf.MoveTowards(_speed, TailTime >= 0f || _pool.Share(_pose.Position + _pose.Forward * 3f) > 0.95f ? 0f : DriftSpeed, 7f * deltaTime);
            _pose.Position += _pose.Forward * (_speed * deltaTime);
            _pose.Height = Mathf.Lerp(_pose.Height, 0.06f + 0.05f * Mathf.Sin(PhaseTime * 3f), 1f - Mathf.Exp(-8f * deltaTime));
            float tail = _pose.Tail;
            Hold(deltaTime, 13f, -6f, 6f, 0f, 2f);
            Level(deltaTime, 120f);
            bool open = IsOpen(Left) || IsOpen(Right);
            if (Sweep(deltaTime, tail, players) || PhaseTime < _driftLength && (open || PhaseTime < 0.55f))
            {
                return;
            }

            _open[0] = _open[1] = 0f;

            // Its tail answers those who linger: not when both have done all they could, and not twice running. Then its wings do.
            bool spent = PhaseTime < _driftLength;
            if (!_lashed && !spent && SomeoneBehind(players, alone: true))
            {
                Swing();
                return;
            }

            _lashed = false;
            if (spent ? Together || Stage >= _config.Stages.Length : (Together || Stage > 0) && SomeoneBeside(players))
            {
                Slaps++;
                _slapped = false;
                Enter(RayPhase.Slap);
                return;
            }

            Rise(players);
        }

        /// <summary>Both wings go up, and down flat on the water: a wave runs out from under each, to its left and to its right, and it is off.</summary>
        void Slap(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            bool down = PhaseTime >= _config.SlapTell;
            _pose.Height = Mathf.Lerp(_pose.Height, down ? 0f : 0.35f, 1f - Mathf.Exp(-9f * deltaTime));
            _pose.Pitch = Mathf.Lerp(_pose.Pitch, down ? 0f : 9f, 1f - Mathf.Exp(-9f * deltaTime));
            Hold(deltaTime, down ? -18f : 62f, down ? -9f : 20f, down ? 30f : 8f, 0f, down ? 2f : 14f);
            if (down && !_slapped)
            {
                _slapped = true;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 way = _pose.Right * side;
                    _splashes.Add(RaySplash.Front(_pose.Position - _pose.Forward * _config.SlapBack + way * _config.BodyRadius, way, dip: false));
                }
            }

            if (PhaseTime >= _config.SlapTell + _config.SlapRest)
            {
                Rise(players);
            }
        }

        /// <summary>Somebody stands where a wave from one of its wings would pass.</summary>
        bool SomeoneBeside(IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                Vector2 seen = _pose.Seen(Flat(player.Position));
                if (player.Alive && Mathf.Abs(seen.y + _config.SlapBack) < _config.SlapHalf && Mathf.Abs(seen.x) < _config.RippleReach)
                {
                    return true;
                }
            }

            return false;
        }

        void Rise(IReadOnlyList<BossTarget> players)
        {
            _glideLeast = BossNumbers.Rest(Mathf.Lerp(_config.GlideTimeLate, _config.GlideTime, ChargeLeft));
            Plan(players);
            Enter(RayPhase.Glide);
        }

        // ---- The tail -----------------------------------------------------------------------------------------------------

        void Swing()
        {
            DrawTailBack();
            Enter(RayPhase.Lash);
        }

        void DrawTailBack()
        {
            _lashed = true;
            Lashes++;
            _struck.Clear();
            _side = -_side;
            _tailMetTime = -1f;
        }

        /// <summary>
        /// With three or more who stand: once in an opening its tail comes round behind it, from one side to the other, while its relays are
        /// open. Never while its reflection is about, which is enough to look out for. True while it does.
        /// </summary>
        /// <param name="was">Where its tail was a moment ago (degrees).</param>
        bool Sweep(float deltaTime, float was, IReadOnlyList<BossTarget> players)
        {
            float takes = _config.LashTell + _config.LashTime;
            if (_sweeps && PhaseTime >= _config.SweepAfter && PhaseTime + takes <= _driftLength && !EchoUp && SomeoneBehind(players, alone: false))
            {
                _sweeps = false;
                DrawTailBack();
                _sweepFrom = PhaseTime;
            }

            if (TailTime < 0f)
            {
                return false;
            }

            if (HoldTail(TailTime - deltaTime, deltaTime, players))
            {
                CatchWithTail(was, _pose.Heading, players);
            }

            if (TailTime < takes)
            {
                return true;
            }

            _sweepFrom = -1f;
            return false;
        }

        /// <summary>Its tail would meet somebody if it began to draw back now and they stayed where they are.</summary>
        /// <param name="alone">In a phase of its own; otherwise while it lies open.</param>
        bool SomeoneBehind(IReadOnlyList<BossTarget> players, bool alone)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive && TailMeets(Flat(player.Position), -_side, _config.LashTell, 0f, alone) >= 0f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Somebody within reach of its tail stands on a shelf: it swings that much higher.</summary>
        bool SomeoneUp(IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive && Footed(player.Id) > 0f && FromRoot(player.Position).magnitude <= RayTail.Length + _config.LashWide)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Where somebody is from the root of its tail: to its right, ahead (m).</summary>
        Vector2 FromRoot(Vector3 place) => _pose.Seen(Flat(place)) + new Vector2(0f, RayTail.Root);

        /// <summary>Which way that is: degrees from straight behind, positive to its right.</summary>
        float Behind(Vector3 place)
        {
            Vector2 off = FromRoot(place);
            return Mathf.Atan2(off.x, -off.y) * Mathf.Rad2Deg;
        }

        /// <summary>Where the tail points (degrees from straight behind, to its right): drawn back, then through to the other side.</summary>
        public float TailAngle => TailTime < 0f ? 0f
            : TailMet ? Mathf.Lerp(_tailMetAt, _tailMetAt - _side * TailSprings, Mathf.SmoothStep(0f, 1f, (TailTime - _tailMetTime) / JoltTime))
            : LashShare >= 0f ? _side * SwingAngle(Phase == RayPhase.Lash) * Mathf.Lerp(-1f, 1f, Mathf.SmoothStep(0f, 1f, LashShare))
            : -_side * SwingAngle(Phase == RayPhase.Lash) * Mathf.SmoothStep(0f, 1f, TailTime / (_config.LashTell * 0.8f));

        void Lash(float before, float deltaTime, IReadOnlyList<BossTarget> players)
        {
            float was = _pose.Tail, wasHeading = _pose.Heading, rest = _config.LashTell + _config.LashTime;
            bool swinging = HoldTail(before, deltaTime, players);

            // Its whole body winds up with it, and its rear then swings the way its tail does.
            _pose.Heading += _side * (swinging ? -RearSwings : PhaseTime < _config.LashTell ? RearWinds : 0f) * deltaTime;
            _pose.Height = Mathf.Lerp(_pose.Height, 0.25f, 1f - Mathf.Exp(-8f * deltaTime));
            Wings(deltaTime, 6f, 16f, 16f, -4f, -4f);
            if (swinging)
            {
                CatchWithTail(was, wasHeading, players);
            }

            if (_tails)
            {
                // One attack of a row: on to the next, or it lies down.
                if (PhaseTime >= rest && !GoesOn(players))
                {
                    LieDown();
                }

                return;
            }

            if (PhaseTime >= rest + _config.LashRest)
            {
                Rise(players);
            }
        }

        /// <summary>Its tail goes where it is by now. True while it swings.</summary>
        /// <param name="before">What <see cref="TailTime"/> was a moment ago.</param>
        bool HoldTail(float before, float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _pose.Tail = TailAngle;
            bool swinging = LashShare >= 0f && before <= _config.LashTell + _config.LashTime && !TailMet;
            bool over = SomeoneUp(players);
            _pose.TailUp = Mathf.Lerp(_pose.TailUp, swinging ? (over ? 9f : 0f) : TailTime < _config.LashTell ? 20f : 4f, 1f - Mathf.Exp(-12f * deltaTime));
            return swinging;
        }

        /// <summary>Whoever it has touched on its way since a moment ago, all along its line and nowhere else (N406).</summary>
        /// <param name="was">Where it was then (degrees), and where its body pointed.</param>
        void CatchWithTail(float was, float wasHeading, IReadOnlyList<BossTarget> players)
        {
            int first = _hits.Count;
            foreach (BossTarget player in players)
            {
                if (player.Alive && player.Position.y - _floor - Footed(player.Id) < _config.LashHeight && Touched(Flat(player.Position), was, wasHeading) && _struck.Add(player.Id))
                {
                    float at = Behind(player.Position);
                    Vector2 out_ = (Flat(player.Position) - _pose.Position).normalized;
                    Vector2 along = new Vector2(-out_.y, out_.x) * _side;

                    // Of three or more whoever stands first on its way comes first: their sword stops it for the others.
                    int place = _standing > 2 ? first : _hits.Count;
                    while (place < _hits.Count && _side * Behind(At(_lastSeen[_hits[place].Id])) <= _side * at)
                    {
                        place++;
                    }

                    _hits.Insert(place, new RayHit(player.Id, RayBlow.Tail, false, (out_ + along).normalized));
                }
            }
        }

        /// <summary>Its tail has gone over this place since it was there.</summary>
        bool Touched(Vector2 place, float was, float wasHeading)
        {
            RayPose pose = _pose;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(_pose.Tail - was) / TailStep));
            for (int i = 0; i <= steps; i++)
            {
                float share = (float)i / steps;
                pose.Heading = Mathf.LerpAngle(wasHeading, _pose.Heading, share);
                if (RayTail.Away(pose.Seen(place), Mathf.Lerp(was, _pose.Tail, share)) <= _config.LashWide)
                {
                    return true;
                }
            }

            return false;
        }

        // ---- Its reflection -----------------------------------------------------------------------------------------------

        void RaiseEcho()
        {
            if (!EchoWanted || EchoUp)
            {
                return;
            }

            // Out of the deep only the Ray itself comes: its reflection comes up under somebody instead.
            _echoAttack = _last == RayAttack.Plunge ? RayAttack.Breach : _last;
            _echoTarget = _targetId;
            _echoSide = -_side;
            _echo = null;
            _echoTime = 0f;
            _echoLanded = false;
            _echoTouched = 0;
            _echoDistance = 0f;
            _struckByEcho.Clear();
            _echoFrom = _pool.Centre;
            EchoPose = new RayPose { Position = _echoFrom };
            Echoes++;
        }

        void StopEcho()
        {
            _echo = null;
            _echoTime = -1f;
            EchoShown = 0f;
        }

        void TickEcho(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (!EchoUp || Phase == RayPhase.Settled)
            {
                return;
            }

            float before = _echoTime;
            _echoTime += deltaTime;
            float tell = _config.EchoTell;
            if (_echo != null)
            {
                float t = _echoTime - tell;
                EchoPose = _echo.Pose(t);
                if (t <= _echo.Length + deltaTime)
                {
                    Catch(_echo, before - tell, t, players, _struckByEcho, byEcho: true);
                }

                // It stirs the water as the Ray does: at every touch of a skip, where it lands, and where its wing comes to rest.
                for (int touches = _echo.TouchesBy(t); _echoTouched < touches; _echoTouched++)
                {
                    _splashes.Add(RaySplash.Ring(EchoPose.Position + EchoPose.Forward * 0.5f, big: false));
                }

                if (t >= _echo.Length && !_echoLanded)
                {
                    _echoLanded = true;
                    if (_echo.Attack == RayAttack.Breach)
                    {
                        _splashes.Add(RaySplash.Ring(_echo.End, big: true));
                    }
                    else if (_echo.Attack == RayAttack.Rake)
                    {
                        _splashes.Add(RaySplash.Front(_echo.End + EchoPose.Right * (_echo.Side * _config.RakeAim), EchoPose.Forward, dip: false));
                    }
                }

                EchoShown = Mathf.Clamp01(1f - (t - _echo.Length) / 0.35f);
                if (t >= _echo.Length + 0.35f)
                {
                    StopEcho();
                }

                return;
            }

            if (before <= 0f)
            {
                // For another one, if there is one; from the side the Ray itself is not on.
                _echoTarget = Another(players);
            }

            if (!Find(players, _echoTarget, out BossTarget target) && !Anybody(players, out target))
            {
                StopEcho();
                return;
            }

            Vector2 mark = Flat(target.Position);
            bool aims = _echoTime < tell - _config.AimLock;
            float u = Mathf.Clamp01(_echoTime / tell);
            if (before <= 0f)
            {
                if (_echoAttack == RayAttack.Rake && Footed(target.Id) > 0f)
                {
                    _echoAttack = RayAttack.Skip;
                }

                Vector2 away = mark - _pose.Position;
                away = away.sqrMagnitude > 1f ? away.normalized : -_pose.Forward;
                _echoFrom = _echoAttack == RayAttack.Breach ? _pool.Keep(mark + away * 4f, 0.85f)
                    : _echoAttack == RayAttack.Skip ? _pool.Rim(mark + away * 20f - _pool.Centre, 0.95f) : _pool.Keep(mark + away * 11f, 0.95f);
                if (_echoAttack != RayAttack.Breach && (_echoFrom - mark).magnitude < 7f)
                {
                    // No room on that side: from across the pool.
                    _echoFrom = _pool.Rim(_pool.Centre - mark, 0.9f);
                }
            }

            if (aims)
            {
                if (_echoAttack == RayAttack.Breach)
                {
                    _echoFrom += Vector2.ClampMagnitude(_pool.Keep(mark, 0.9f) - _echoFrom, _config.UnderSpeed * deltaTime);
                    _echoHeading = RayPose.HeadingOf(_pool.Centre + new Vector2(0.01f, 0f) - _echoFrom);
                }
                else
                {
                    _echoHeading = _echoAttack == RayAttack.Skip ? RayPose.HeadingOf(mark - _echoFrom) : RayFlight.RakeHeading(_config, _echoFrom, mark, _echoSide);
                    _echoDistance = _echoAttack == RayAttack.Skip ? SkipDistance(_echoFrom, _echoHeading, mark) : RakeDistance(_echoFrom, _echoHeading, mark);
                }
            }

            // Up out of the mirror, already held as it will strike.
            RayFlight coming = Reflected();
            RayPose pose = coming.Pose(0f);
            if (_echoAttack != RayAttack.Breach)
            {
                pose.Height = Mathf.Lerp(-2.4f, pose.Height, Mathf.SmoothStep(0f, 1f, u * 1.7f));
            }

            EchoPose = pose;
            EchoShown = _echoAttack == RayAttack.Breach ? 0f : Mathf.Clamp01(u * 2.2f);
            if (_echoTime >= tell)
            {
                _echo = coming;
                _echoTime = tell;
                EchoShown = 1f;
            }
        }

        RayFlight Reflected() => _echoAttack == RayAttack.Breach ? RayFlight.Breach(_config, _echoFrom, _echoHeading)
            : _echoAttack == RayAttack.Skip ? RayFlight.Skip(_config, _echoFrom, _echoHeading, _echoDistance) : RayFlight.Rake(_config, _echoFrom, _echoHeading, _echoSide, _echoDistance);

        // ---- Flying -------------------------------------------------------------------------------------------------------

        /// <summary>Toward a spot as far as its turning lets it, leaning into the turn.</summary>
        void Fly(float deltaTime, Vector2 goal, float speed, float turnSpeed, float height)
        {
            Vector2 to = goal - _pose.Position;
            float off = to.sqrMagnitude > 0.04f ? Mathf.DeltaAngle(_pose.Heading, RayPose.HeadingOf(to)) : 0f;
            float turn = Mathf.Clamp(off * 3f, -turnSpeed, turnSpeed);
            _pose.Heading = Mathf.Repeat(_pose.Heading + turn * deltaTime, 360f);
            _speed = Mathf.MoveTowards(_speed, speed, 14f * deltaTime);
            _pose.Position += _pose.Forward * (_speed * deltaTime);
            float rate = 1f - Mathf.Exp(-4f * deltaTime);
            _pose.Roll = Mathf.Lerp(_pose.Roll, turn / Mathf.Max(1f, turnSpeed) * 30f, rate);
            float climb = height - _pose.Height;
            _pose.Height += climb * (1f - Mathf.Exp(-3.2f * deltaTime));
            _pose.Pitch = Mathf.Lerp(_pose.Pitch, Mathf.Clamp(climb * 14f, -22f, 22f), rate);
        }

        /// <summary>A spot ahead on a circle round a middle.</summary>
        Vector2 Ahead(Vector2 middle, float degrees)
        {
            Vector2 off = _pose.Position - middle;
            float at = RayPose.HeadingOf(off) + degrees;
            Vector2 way = RayPose.Way(at);
            return middle + new Vector2(way.x * _pool.Radii.x, way.y * _pool.Radii.y) * HomeShare;
        }

        /// <summary>Both wings, and the tail, eased toward how they are to be held.</summary>
        void Hold(float deltaTime, float wing, float curl, float quick, float tail, float tailUp)
        {
            Wings(deltaTime, quick, wing, wing, curl, curl);
            float rate = 1f - Mathf.Exp(-quick * deltaTime);
            _pose.Tail = Mathf.Lerp(_pose.Tail, tail, rate);
            _pose.TailUp = Mathf.Lerp(_pose.TailUp, tailUp, rate);
        }

        void Wings(float deltaTime, float quick, float left, float right, float curlLeft, float curlRight)
        {
            float rate = 1f - Mathf.Exp(-quick * deltaTime);
            _pose.WingL = Mathf.Lerp(_pose.WingL, left, rate);
            _pose.WingR = Mathf.Lerp(_pose.WingR, right, rate);
            _pose.CurlL = Mathf.Lerp(_pose.CurlL, curlLeft, rate);
            _pose.CurlR = Mathf.Lerp(_pose.CurlR, curlRight, rate);
        }

        void Level(float deltaTime, float quick)
        {
            _pose.Pitch = Mathf.MoveTowards(_pose.Pitch, 0f, quick * deltaTime);
            _pose.Roll = Mathf.MoveTowards(_pose.Roll, 0f, quick * deltaTime);
        }

        void Enter(RayPhase phase)
        {
            _diveFrom = _pose.Height;
            Phase = phase;
            PhaseTime = 0f;
        }

        /// <summary>
        /// Two are gone after in turn: the other one, or the same again if there is no other; -1 for nobody. Of three or four whoever was left
        /// alone longest; but every other time whoever helps somebody up, as the one who is left of two has it after them while they do.
        /// </summary>
        int Next(IReadOnlyList<BossTarget> players, int before)
        {
            if (players.Count > 2)
            {
                return BossPrey.Helps(players, out int helper) && helper != before ? helper : _prey.LeftAlone(players, _pose.Position, out BossTarget longest) ? longest.Id : -1;
            }

            int next = -1;
            foreach (BossTarget player in players)
            {
                next = player.Alive && (next < 0 || next == before) ? player.Id : next;
            }

            return next;
        }

        /// <summary>
        /// At the same time as the one it is after, or right behind them: another one, and the same again if there is no other. Of several
        /// whoever helps somebody up, or else whoever was left alone longest.
        /// </summary>
        /// <param name="onTheWater">Nobody who stands on a shelf: its wing would pass under them.</param>
        int Another(IReadOnlyList<BossTarget> players, bool onTheWater = false)
        {
            _low.Clear();
            foreach (BossTarget player in players)
            {
                if (!onTheWater || Footed(player.Id) <= 0f)
                {
                    _low.Add(player);
                }
            }

            int other = BossPrey.Helps(players, out int helper) && helper != _targetId && _low.Exists(one => one.Id == helper) ? helper
                : _prey.LeftAlone(_low, _pose.Position, out BossTarget longest, _targetId) ? longest.Id : _targetId;
            _prey.Had(other);
            return other;
        }

        /// <summary>Whoever it was after is gone: somebody who still stands. False if nobody does.</summary>
        bool Anybody(IReadOnlyList<BossTarget> players, out BossTarget found) => players.Count > 2 ? _prey.LeftAlone(players, _pose.Position, out found) : Any(players, out found);

        static bool Find(IReadOnlyList<BossTarget> players, int id, out BossTarget found)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == id && player.Alive)
                {
                    found = player;
                    return true;
                }
            }

            found = default;
            return false;
        }

        static bool Any(IReadOnlyList<BossTarget> players, out BossTarget found)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive)
                {
                    found = player;
                    return true;
                }
            }

            found = default;
            return false;
        }

        static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);
        static Vector3 At(Vector2 at) => new Vector3(at.x, 0f, at.y);
    }
}
