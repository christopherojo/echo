using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum FerryPhase
    {
        /// <summary>At the oar at the far end, her back to whoever comes aboard.</summary>
        Waiting,
        Entrance,

        /// <summary>On her feet between two moves.</summary>
        Stalk,
        Chop,
        Butt,
        ButtAgain,
        Scoop,
        Stamp,
        Leap,
        Lance,
        Shove,

        /// <summary>Between the first two stages: strikes the deck, and all lashings burst.</summary>
        Burst,

        /// <summary>On her way to the mast.</summary>
        ToMast,

        /// <summary>Between the last two stages: takes the ballast on her shoulders.</summary>
        TakeYoke,
        Rock,

        /// <summary>Down the deck, with nothing to hold on to.</summary>
        Slide,

        /// <summary>Into a rail or the mast: wide open.</summary>
        Crashed,

        /// <summary>At the edge where a rail was: wide open, but not for as long.</summary>
        Brink,

        /// <summary>Her chop came back at her: wide open.</summary>
        Reel,

        /// <summary>A load took her feet away: wide open.</summary>
        Down,

        /// <summary>The oar between the planks, she hangs on to it.</summary>
        Brace,

        /// <summary>Getting up.</summary>
        Rise,
        Beaten,
    }

    /// <summary>What has just hit somebody.</summary>
    public enum FerryBlow
    {
        Chop,
        Butt,
        Scoop,
        Stamp,
        Leap,
        Lance,
        Body,
        Load,

        /// <summary>A load that she sent.</summary>
        Shoved,

        /// <summary>The lead at the end of the beam, on the side that she throws down.</summary>
        Ballast,

        /// <summary>Her echo comes down.</summary>
        EchoStamp,

        /// <summary>Her echo runs her lane again.</summary>
        EchoLance,
    }

    public readonly struct FerryStrike
    {
        public readonly int Id;
        public readonly FerryBlow Blow;

        /// <summary>Where it sends them.</summary>
        public readonly Vector2 Way;
        public readonly Vector2 From;

        public FerryStrike(int id, FerryBlow blow, Vector2 way, Vector2 from)
        {
            Id = id;
            Blow = blow;
            Way = way;
            From = from;
        }
    }

    /// <summary>What happened in a tick, for eyes and ears.</summary>
    public enum FerryEvent
    {
        /// <summary>A blow of hers comes down.</summary>
        Struck,

        /// <summary>A foot that drives the deck down.</summary>
        Stomped,
        TookOff,
        Landed,
        RunsOff,
        Slips,

        /// <summary>She found her feet again before she got anywhere.</summary>
        Caught,
        Crashed,
        RailBroke,
        Felled,
        Braced,
        LashingsBurst,
        YokeTaken,
        LoadLoose,
        LoadThumps,
        LoadBroke,
        LoadOver,

        /// <summary>The oar is up, and stays there a moment longer.</summary>
        HoldsBack,

        /// <summary>She has had enough of lying open.</summary>
        TearsLoose,

        /// <summary>A copy of her stays where she has just been.</summary>
        EchoComes,
        EchoLanded,
        EchoRuns,
        EchoBroke,
    }

    public readonly struct FerryHappening
    {
        public readonly FerryEvent What;
        public readonly Vector2 At;

        /// <summary>Which load, or which of her echoes, or -1.</summary>
        public readonly int Load;

        public FerryHappening(FerryEvent what, Vector2 at, int load = -1)
        {
            What = what;
            At = at;
            Load = load;
        }
    }

    /// <summary>
    /// The Ferry Warden's fight. She is heavy, and the deck leans to whatever is heavy: as long as her feet are set she holds
    /// herself, but in the middle of a big blow a deck that is too steep takes her down it, into a rail, the mast or a load, and she
    /// is wide open. Engine-free for tests; <see cref="FerryBoat"/> puts her, the lean and the loads together, and the scene side is <see cref="FerryWarden"/>.
    /// </summary>
    public sealed partial class FerryWardenBrain
    {
        // A player's own half width (m), and how long a run or a slide spares whom it has struck (s).
        const float BodyWide = 0.35f, Again = 0.75f;

        // How long a blow that comes down strikes (s), and how high above the deck somebody has to be to be clear of one along it (m).
        const float BlowTime = 0.1f, LowBlow = 0.45f;

        /// <summary>Blows that come from above or across reach no higher than this (m).</summary>
        const float TallBlow = 2.7f;

        /// <summary>A leap this short isn't worth it (m).</summary>
        const float LeapLeast = 4f;

        /// <summary>She steps into a blow for so long before it lands (s), and no nearer to them than this (m).</summary>
        const float StepTime = 0.25f, StepsTo = 1.5f;

        readonly FerryWardenConfig _config;
        readonly FerryDeck _deck;
        readonly FerryLean _lean;
        readonly IReadOnlyList<FerryLoad> _loads;
        readonly Vector2 _post, _front;
        readonly System.Random _dice;
        readonly List<FerryStrike> _strikes;
        readonly List<FerryHappening> _events;
        readonly HashSet<int> _struck = new HashSet<int>();
        readonly Dictionary<int, float> _spared = new Dictionary<int, float>(), _charging = new Dictionary<int, float>(), _stays = new Dictionary<int, float>();
        readonly Dictionary<int, Vector2> _stayed = new Dictionary<int, Vector2>();
        readonly List<FerryPhase> _choice = new List<FerryPhase>();
        readonly List<float> _odds = new List<float>();

        IReadOnlyList<BossTarget> _targets = Array.Empty<BossTarget>();
        FerryPhase _last, _before;
        FerryLoad _toShove;
        Vector2 _from, _to, _bow, _speed;
        float _pause, _slipping, _sinceLance, _sinceRock, _ran, _ranOut, _openFor, _chase, _flat, _step, _stepped, _wary, _caught, _openedAt = 1f;
        int _target = -1, _sideTimes, _lastSide = -1, _leaps, _swing;
        bool _landed, _done, _away, _stopped, _mastCrash, _shows;

        internal FerryWardenBrain(FerryWardenConfig config, FerryDeck deck, FerryLean lean, IReadOnlyList<FerryLoad> loads, Vector2 post, Vector2 front, List<FerryStrike> strikes, List<FerryHappening> events, int seed)
        {
            _config = config;
            _deck = deck;
            _lean = lean;
            _loads = loads;
            _post = post;
            _front = front.normalized;
            _strikes = strikes;
            _events = events;
            _dice = new System.Random(seed);
            _rowDice = new System.Random(seed + 1);
            Reset();
        }

        public FerryPhase Phase { get; private set; }
        public float PhaseTime { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Facing { get; private set; }

        /// <summary>How she walks just now, seen from herself: right, ahead (m/s).</summary>
        public Vector2 Walking { get; private set; }

        /// <summary>How high above the deck she is (m).</summary>
        public float Height { get; private set; }

        /// <summary>What is left of her health (0 to 1). The scene keeps it.</summary>
        public float HealthLeft { get; set; } = 1f;

        /// <summary>0, 1, 2. It changes only between two moves.</summary>
        public int Stage { get; private set; }

        /// <summary>She carries the ferry's ballast.</summary>
        public bool HasYoke { get; private set; }
        public bool Fighting => Phase != FerryPhase.Waiting && Phase != FerryPhase.Entrance && Phase != FerryPhase.Beaten;

        /// <summary>She can do nothing.</summary>
        public bool IsOpen => Phase == FerryPhase.Slide || Phase == FerryPhase.Crashed || Phase == FerryPhase.Brink || Phase == FerryPhase.Reel || Phase == FerryPhase.Down;

        /// <summary>Not wide open, but every blow counts whole: a blow of hers is over, or she is busy with the ferry.</summary>
        public bool IsBare
        {
            get
            {
                switch (Phase)
                {
                    case FerryPhase.Burst:
                    case FerryPhase.TakeYoke:
                    case FerryPhase.ToMast:
                    case FerryPhase.Rock:
                    case FerryPhase.Brace:
                    case FerryPhase.Rise:
                        return true;
                    case FerryPhase.Leap:
                    case FerryPhase.Lance:
                        return _landed || _stopped;
                    case FerryPhase.Stalk:
                        return IsWinded;
                    default:
                        return TryMove(out FerryMove move) && PhaseTime > move.Tell + 0.05f;
                }
            }
        }

        /// <summary>How much of a blow gets through just now.</summary>
        public float Share => IsOpen ? _config.OpenShare : IsBare ? 1f : _config.FirmShare;

        /// <summary>
        /// Her health can't fall below this just now (0 to 1): nobody gets past the burst of the lashings or the taking of the ballast,
        /// however well they strike. Once either is due she gets up at once, so that it holds only for a moment. Neither does one opening cost
        /// her more than its share.
        /// </summary>
        public float Floor
        {
            get
            {
                float stage = Stage < 2 ? Threshold(Stage) - 0.01f : HasYoke ? 0f : Threshold(1) * 0.7f;
                return IsOpen ? Mathf.Max(stage, OpeningEnds) : stage;
            }
        }

        /// <summary>So low this one opening may bring her (0 to 1, or below nought).</summary>
        float OpeningEnds => _openedAt - _config.OpeningCosts;

        /// <summary>How long she stands open this time (s).</summary>
        public float OpenLength => _openFor;

        /// <summary>It was the mast she went into, not a rail.</summary>
        public bool AtMast => Phase == FerryPhase.Crashed && _mastCrash;

        /// <summary>In the air on her way across.</summary>
        public bool Flying => Phase == FerryPhase.Leap && PhaseTime >= _config.Leap.Tell && !_landed;

        /// <summary>Since she came down from her leap, or stopped running (s); -1 before.</summary>
        public float SinceEnd => _landed || _stopped ? PhaseTime - _ranOut : -1f;

        /// <summary>Under way with the oar under her arm.</summary>
        public bool Running => Phase == FerryPhase.Lance && PhaseTime >= _config.Lance.Tell && !_stopped;

        /// <summary>Which swing of rocking the deck it is, and how far into it she is (s).</summary>
        public int Swing => _swing;
        public float SwingTime { get; private set; }

        /// <summary>Whether the deck goes down on her right in this swing.</summary>
        public bool SwingsRight => _swing % 2 == 1;

        /// <summary>She rocks the deck so far that way now (degrees).</summary>
        public Vector2 Push { get; private set; }

        /// <summary>So far she alone would make the deck lean at the very edge (degrees).</summary>
        public float Weight => Phase == FerryPhase.Beaten || Height > 0.02f ? 0f : HasYoke ? _config.Weight(2) : _config.Weight(0);

        /// <summary>Where a leap comes down.</summary>
        public Vector2 LandsAt => _to;
        public FerryMove Move => TryMove(out FerryMove move) ? move : default;

        /// <summary>So many moves she has begun.</summary>
        public int Moves { get; private set; }

        /// <summary>How long the wind-up takes that is running now (s), 0 when none is.</summary>
        public float Tell => TryMove(out FerryMove move) && PhaseTime < move.Tell ? move.Tell + _held : 0f;

        /// <summary>How long until the blow that can be parried now lands (s); very long when there is none.</summary>
        public float TimeToParry
        {
            get
            {
                float left = Move.Tell - PhaseTime;
                return (Phase == FerryPhase.Chop || Phase == FerryPhase.Butt || Phase == FerryPhase.ButtAgain) && left >= 0f && !_stopped ? left + _hold : float.MaxValue;
            }
        }

        /// <summary>How steep the deck may be before she slides on it, as she stands now (degrees).</summary>
        public float Grip
        {
            get
            {
                float unset = _wary > 0f ? _config.GripSet : _config.GripUnset;
                switch (Phase)
                {
                    case FerryPhase.Stamp when _landed && _pair > 2:
                        return PhaseTime < _config.Stamp.UnsetUntil ? Mathf.Max(unset, _config.GripRock) : _config.GripSet;
                    case FerryPhase.Stamp when _landed:
                        return PhaseTime < _config.Stamp.UnsetUntil ? Mathf.Max(unset, _config.GripStamp) : _config.GripSet;
                    case FerryPhase.Leap when _landed:
                        return SinceEnd < _config.Leap.UnsetUntil ? unset : _config.GripSet;
                    case FerryPhase.Lance when PhaseTime >= _config.Lance.Tell:
                        return !_stopped || SinceEnd < _config.Lance.UnsetUntil ? unset : _config.GripSet;
                    case FerryPhase.Rock when _swing >= _config.RockSwings - 1 && _landed:
                        return _config.GripRock;
                    case FerryPhase.ToMast when !HasYoke:
                        return float.MaxValue; // to fetch the ballast she goes with the oar set down at every step
                    case FerryPhase.Stalk:
                        return IsWinded ? unset : _config.GripSet;
                    case FerryPhase.ToMast:
                        return _config.GripSet;
                    case FerryPhase.Chop:
                    case FerryPhase.Scoop:
                    case FerryPhase.Shove:
                        return PhaseTime >= Move.Tell && PhaseTime < Move.UnsetUntil ? unset : _config.GripSet;
                    case FerryPhase.Butt:
                    case FerryPhase.ButtAgain:
                        return _config.GripSet;
                    default:
                        return float.MaxValue;
                }
            }
        }

        bool TryMove(out FerryMove move)
        {
            switch (Phase)
            {
                case FerryPhase.Chop: move = _config.Chop; return true;
                case FerryPhase.Butt: move = _config.Butt; return true;
                case FerryPhase.ButtAgain: move = _config.ButtAgain; return true;
                case FerryPhase.Scoop: move = _config.Scoop; return true;
                case FerryPhase.Stamp: move = _config.Stamp; return true;
                case FerryPhase.Leap: move = _config.Leap; return true;
                case FerryPhase.Lance: move = _config.Lance; return true;
                case FerryPhase.Shove: move = _config.Shove; return true;
                default: move = default; return false;
            }
        }

        // ---- from outside ---------------------------------------------------------------------------------------------------

        public void Reset()
        {
            Position = _post;
            Facing = _front;
            Walking = _speed = _bow = Push = Vector2.zero;
            Height = 0f;
            Stage = 0;
            HasYoke = false;
            HealthLeft = 1f;
            _pause = _slipping = _chase = 0f;
            _patience.Clear();
            _wary = _caught = 0f;
            _sinceLance = 3f;
            _sinceRock = 99f;
            _target = _lastSide = -1;
            _sideTimes = _leaps = 0;
            _last = _before = FerryPhase.Stalk;
            _toShove = null;
            _away = _shows = false;
            _spared.Clear();
            _charging.Clear();
            _stays.Clear();
            _stayed.Clear();
            _meantAt.Clear();
            _drinks.Clear();
            _was.Clear();
            _pace.Clear();
            _answers = -1;
            _pairs = 0;
            _sincePair = 0f;
            Stamper.IsThere = Runner.IsThere = false;
            Chain.End();
            Enter(FerryPhase.Waiting);
        }

        public void Begin()
        {
            if (Phase == FerryPhase.Waiting)
            {
                Enter(FerryPhase.Entrance);
            }
        }

        public void Beat()
        {
            Chain.End();
            Height = 0f;
            Push = Vector2.zero;
            Lose(Stamper);
            Lose(Runner);
            Enter(FerryPhase.Beaten);
        }

        /// <summary>For tests and tuning: this move next, at this player.</summary>
        public void Force(FerryPhase phase, int target = 0)
        {
            _target = target;
            Height = 0f;
            Push = Vector2.zero;
            _wary = 0f;
            _pair = 0;
            Start(phase);
        }

        /// <summary>For tests and tuning: she stands there.</summary>
        public void Place(Vector2 at, Vector2 facing)
        {
            Position = at;
            Facing = facing.normalized;
        }

        /// <summary>Somebody holds a charged blow, for so long already (s); nought when they don't.</summary>
        public void Charging(int id, float seconds) => _charging[id] = seconds;

        /// <summary>She was struck, for so much after her reeds took their share.</summary>
        /// <param name="by">Who it was; -1 if nobody knows.</param>
        public void Hurt(float damage, int by = -1)
        {
            if (!IsOpen && !IsBare)
            {
                _patience.Add(by, damage);
            }
        }

        /// <summary>A blow of hers was parried.</summary>
        /// <returns>Whether that opens her.</returns>
        public bool Parried()
        {
            if (Phase == FerryPhase.Chop && PhaseTime < _config.Chop.Tell + 0.4f)
            {
                Open(FerryPhase.Reel, _config.ReelTime);
                Forget();
                return true;
            }

            if (Phase == FerryPhase.Butt || Phase == FerryPhase.ButtAgain)
            {
                _stopped = true; // only stopped: no second one follows
            }

            return false;
        }

        /// <summary>
        /// The players' echoes have left so much on her that she can't hold herself. Not while she is in the air, runs, gets up, or is busy with
        /// the ferry: then it waits.
        /// </summary>
        /// <returns>Whether that opens her now.</returns>
        public bool Overcome()
        {
            bool busy = Phase == FerryPhase.Burst || Phase == FerryPhase.ToMast || Phase == FerryPhase.TakeYoke || Phase == FerryPhase.Rise;
            if (!Fighting || IsOpen || busy || Running || Flying || Height > 0.05f || Stage < 2 && HealthLeft <= Threshold(Stage))
            {
                return false;
            }

            Push = Vector2.zero;
            Open(FerryPhase.Reel, _config.StrainTime);
            Forget();
            return true;
        }

        /// <summary>
        /// A load ran into her at speed. One that she sees coming while she stands firm she stops with the oar, and sends it back;
        /// but not two in short order.
        /// </summary>
        internal bool Fell(FerryLoad load)
        {
            Vector2 way = load.Velocity;
            if (Phase == FerryPhase.Stalk && !IsWinded && _caught <= 0f && Vector2.Dot(Facing, -way.normalized) > 0.35f)
            {
                _caught = _config.CatchEvery;
                load.Velocity = Vector2.zero;
                Start(FerryPhase.Shove);
                _toShove = load;
                _events.Add(new FerryHappening(FerryEvent.LoadThumps, load.Position, load.Id));
                return false;
            }

            // Rocking the ferry with her echo she stands with both feet planted: what comes sliding stops at her.
            if (!Fighting || IsOpen || _pair > 1 || Height > 0.1f || Phase == FerryPhase.Rise || Phase == FerryPhase.Burst || Phase == FerryPhase.TakeYoke || Phase == FerryPhase.ToMast && !HasYoke)
            {
                return false;
            }

            Facing = way.sqrMagnitude > 0.01f ? -way.normalized : Facing;
            Push = Vector2.zero;
            Open(FerryPhase.Down, _config.DownTime);
            Forget();
            _events.Add(new FerryHappening(FerryEvent.Felled, Position));
            return true;
        }

        /// <summary>How soon a blow that no blade holds reaches a player where they stand now (s); -1 for not at all.</summary>
        public float TimeToHeavy(BossTarget player)
        {
            if (!player.Alive || _struck.Contains(player.Id))
            {
                return -1f;
            }

            Vector2 at = Flat(player);
            float left = Move.Tell - PhaseTime;
            switch (Phase)
            {
                case FerryPhase.Scoop when left >= 0f:
                    return Before(at, _config.ScoopReach.x + StepLeft, _config.ScoopReach.y, _config.ScoopAside) ? left : -1f;
                case FerryPhase.Stamp when !_landed:
                    return Vector2.Distance(at, Position + Facing * StepLeft) <= _config.StampReach + 0.8f ? left : -1f;
                case FerryPhase.Leap when !_landed:
                    Vector2 lands = PhaseTime < Move.Lock && _target == player.Id && !_away ? at : _to;
                    return Vector2.Distance(at, lands) <= _config.LeapReach + 0.8f ? left + _config.LeapTime : -1f;
                case FerryPhase.Lance when !_stopped:
                    float gap = Vector2.Dot(at - Position, Facing) - _config.LanceReach.x;
                    return Before(at, _config.LanceMost, _config.LanceReach.y + 0.3f) ? Mathf.Max(0f, left) + Mathf.Max(0f, gap) / _config.LanceSpeed : -1f;
                case FerryPhase.Shove when left >= 0f && _toShove != null:
                    return Before(at, 14f, 1.2f) ? left + Mathf.Max(0f, Vector2.Distance(at, _toShove.Position) - 1f) / _config.ShoveSpeed : -1f;
                case FerryPhase.Rock when !_landed && _swing < _config.RockSwings:
                    return UnderBallast(at) ? (_swing == 0 ? _config.RockIn : _config.RockSwing) - _config.RockStomp - SwingTime : -1f;
                default:
                    return -1f;
            }
        }

        /// <summary>Whether somebody stands beside her where the lead of this swing comes down.</summary>
        bool UnderBallast(Vector2 at) =>
            Vector2.Distance(at, Position + Right(Facing) * (SwingsRight ? _config.RockLead.x : -_config.RockLead.x) + Facing * _config.RockLead.y) < _config.RockReach;

        // ---- time -----------------------------------------------------------------------------------------------------------

        internal void Tick(float dt, IReadOnlyList<BossTarget> targets)
        {
            _targets = targets;
            _time += dt;
            PhaseTime += dt - HeldBack(dt);
            Walking = Vector2.zero;
            _wary -= dt;
            _caught -= dt;
            _sinceLance += dt;
            _sinceRock += dt;
            _patience.Standing = Standing;
            _patience.Tick(_config.PatienceBack * dt, false);
            Spare(dt);
            Watch(dt);
            Notice(dt);
            Remember(dt);
            switch (Phase)
            {
                case FerryPhase.Waiting:
                case FerryPhase.Beaten:
                    return;
                case FerryPhase.Entrance: Enters(); break;
                case FerryPhase.Stalk: Stalk(dt); break;
                case FerryPhase.Chop: Blow(dt, FerryBlow.Chop, _config.ChopReach, TallBlow); break;
                case FerryPhase.Butt: Blow(dt, FerryBlow.Butt, _config.ButtReach, TallBlow); break;
                case FerryPhase.ButtAgain: Blow(dt, FerryBlow.Butt, _config.ButtReach, TallBlow); break;
                case FerryPhase.Scoop: Scoops(dt); break;
                case FerryPhase.Stamp: Stamps(dt); break;
                case FerryPhase.Leap: Leaps(dt); break;
                case FerryPhase.Lance: Runs(dt); break;
                case FerryPhase.Shove: Shoves(dt); break;
                case FerryPhase.Burst: Bursts(); break;
                case FerryPhase.ToMast: GoesToMast(dt); break;
                case FerryPhase.TakeYoke: TakesYoke(); break;
                case FerryPhase.Rock: Rocks(dt); break;
                case FerryPhase.Slide: Slides(dt); break;
                case FerryPhase.Brace: Holds(); break;
                case FerryPhase.Rise:
                    if (PhaseTime >= _config.RiseTime)
                    {
                        _wary = _config.WaryTime;
                        Rest(0.15f);
                    }

                    break;
                default: // Crashed, Brink, Reel, Down
                    bool enough = PhaseTime > 0.3f && HealthLeft <= OpeningEnds + 0.001f;
                    if (PhaseTime >= _openFor || enough || PhaseTime > 0.6f && Stage < 2 && HealthLeft <= Threshold(Stage))
                    {
                        // Whoever stands round her then doesn't get to go on.
                        _away = enough || Phase != FerryPhase.Reel;
                        if (enough)
                        {
                            _events.Add(new FerryHappening(FerryEvent.TearsLoose, Position));
                        }

                        Enter(_away ? FerryPhase.Rise : FerryPhase.Stalk);
                    }

                    break;
            }

            if (Phase != FerryPhase.Slide)
            {
                Footing(dt);
            }
        }

        /// <summary>Whether the deck takes her with it.</summary>
        void Footing(float dt)
        {
            if (Height > 0.02f || _lean.Steepness < Grip)
            {
                _slipping = 0f;
                return;
            }

            _slipping += dt;
            if (_slipping < _config.SlipAfter)
            {
                return;
            }

            _slipping = 0f;
            Push = Vector2.zero;
            Chain.End();
            int side = SideBelow(Position, _lean.Downhill);
            if (side == _lastSide && _sideTimes >= _config.BracesAfter)
            {
                Facing = -_lean.Downhill;
                Enter(FerryPhase.Brace);
                _events.Add(new FerryHappening(FerryEvent.Braced, Position));
                return;
            }

            _speed = _lean.Downhill * 1.5f;
            Facing = -_lean.Downhill;
            _flat = 0f;
            Enter(FerryPhase.Slide);
            _events.Add(new FerryHappening(FerryEvent.Slips, Position));
        }

        /// <summary>The side of the deck that lies below a place.</summary>
        int SideBelow(Vector2 at, Vector2 way)
        {
            Vector2 probe = at;
            for (int i = 0; i < 80 && _deck.ToEdge(probe) > 0f; i++)
            {
                probe += way * 0.5f;
            }

            _deck.ToEdge(probe, out int side);
            return side;
        }

        void Slides(float dt)
        {
            _speed += _lean.Downhill * (Mathf.Max(0f, _lean.Steepness - 1f) * _config.SlidePull * dt);
            _speed = Vector2.ClampMagnitude(_speed, _config.SlideFastest);
            Vector2 way = _speed.sqrMagnitude > 0.01f ? _speed.normalized : _lean.Downhill;
            Position += _speed * dt;
            Facing = Vector2.Lerp(Facing, -way, 6f * dt).normalized;
            StrikeNear(FerryBlow.Body, _config.BodyRadius + 0.4f, LowBlow + 1f);
            float clear = _deck.MastRadius + _config.BodyRadius;
            if (Position.magnitude < clear && Vector2.Dot(_speed, Position) < 0f)
            {
                Position = _deck.Keep(Position, 0f, _config.BodyRadius);
                Crash(true, _config.CrashTime);
                Forget();
                return;
            }

            foreach (FerryLoad load in _loads)
            {
                if (load.State != FerryLoadState.Gone && Vector2.Distance(load.Position, Position) < _config.BodyRadius + _config.LoadRadius && Vector2.Dot(load.Position - Position, _speed) > 0f)
                {
                    Break(load);
                    Open(FerryPhase.Down, _config.DownTime);
                    Forget();
                    _events.Add(new FerryHappening(FerryEvent.Felled, Position));
                    return;
                }
            }

            if (_deck.ToEdge(Position, out int side) <= _config.BodyRadius + 0.2f)
            {
                Position = _deck.Keep(Position, _config.BodyRadius + 0.15f);
                FerryRail rail = _deck.RailAt(Position, side);
                Facing = -rail.Out;
                _sideTimes = side == _lastSide ? _sideTimes + 1 : 1;
                _lastSide = side;
                if (rail.Broken)
                {
                    Open(FerryPhase.Brink, _config.BrinkTime);
                    _events.Add(new FerryHappening(FerryEvent.Crashed, Position));
                    return;
                }

                Crash(false, _config.CrashTime);
                if (!rail.IsRamp)
                {
                    rail.Broken = true;
                    _events.Add(new FerryHappening(FerryEvent.RailBroke, rail.Middle));
                }

                return;
            }

            _flat = _lean.Steepness < _config.SlideCatch ? _flat + dt : 0f;
            if (_flat > 0.25f)
            {
                _events.Add(new FerryHappening(FerryEvent.Caught, Position));
                Rest(0.4f);
            }
        }

        void Crash(bool mast, float time)
        {
            _mastCrash = mast;
            Open(FerryPhase.Crashed, time);
            _events.Add(new FerryHappening(FerryEvent.Crashed, Position));
        }

        void Open(FerryPhase phase, float time)
        {
            // It ends the row. The longer that was, the longer she is open.
            _openFor = time * Chain.OpenShare;
            Chain.End();
            _leaps = 0;
            _patience.Clear();
            Height = 0f;
            Enter(phase);
        }

        /// <summary>She came down some other way: where she slid before counts no more.</summary>
        void Forget()
        {
            _lastSide = -1;
            _sideTimes = 0;
        }

        void Holds()
        {
            if (PhaseTime >= _config.BraceTime || PhaseTime > 0.6f && _lean.Steepness < _config.GripUnset - 1f)
            {
                // She has learnt it. The next time she trusts her feet again.
                Forget();
                Rest(0.2f);
            }
        }

        // ---- between moves --------------------------------------------------------------------------------------------------

        void Enters()
        {
            Vector2 steps = _config.EntranceSteps;
            Vector2 west = -_front, right = Right(west);
            for (int i = 0; i < 2; i++)
            {
                if (_swing == i && PhaseTime >= (i == 0 ? steps.x : steps.y))
                {
                    _swing++;
                    _lean.Kick((i == 0 ? right : -right) * _config.EntranceKick);
                    _events.Add(new FerryHappening(FerryEvent.Stomped, Position));
                }
            }

            if (PhaseTime >= _config.EntranceTime)
            {
                Facing = west; // the take has turned her round
                Rest(0.3f);
            }
        }

        void Rest(float pause)
        {
            _pause = BossNumbers.Rest(pause);
            _chase = 0f;
            Enter(FerryPhase.Stalk);
        }

        void Stalk(float dt)
        {
            if (Stage < 2 && HealthLeft <= Threshold(Stage))
            {
                Chain.End();
                Stage++;
                _patience.Clear();
                _shows = Stage == 1;
                Enter(FerryPhase.ToMast); // from the middle the deck lies nearly level, and the loads stay where they are
                return;
            }

            if (!TryTarget(out BossTarget target))
            {
                return;
            }

            if (IsWinded)
            {
                GetsBreath(dt);
                return;
            }

            if (AnswersDrink())
            {
                return;
            }

            _pause -= dt;
            _chase += dt;
            if (_patience.IsOver(_config.Patience))
            {
                _patience.Clear();
                Start(FerryPhase.Stamp);
                return;
            }

            if (_toShove != null)
            {
                GoesToLoad(dt, target);
                return;
            }

            Vector2 to = Flat(target) - Position;
            float gap = to.magnitude;
            Turn(to, _config.TurnSpeed, dt);
            if (gap > _config.Near)
            {
                Go(to.normalized, gap > _config.Far || Chain.IsRunning ? _config.HurrySpeed : _config.WalkSpeed, dt);
            }

            if (_pause <= 0f)
            {
                Choose(target, gap);
            }

            if (Phase == FerryPhase.Stalk && _toShove == null && Chain.IsRunning && PhaseTime > _config.RowWaits)
            {
                // Nothing she could go on with.
                Over();
            }
        }

        float Threshold(int stage) => stage < _config.Stages.Length ? _config.Stages[stage] : 0f;

        /// <summary>What next: whatever suits where they are, but not what she did last.</summary>
        void Choose(BossTarget target, float gap)
        {
            FerryLoad loose = Stage > 0 ? LooseLoad(target) : null;
            if (_shows && loose != null)
            {
                // The lashings have just burst: at once one sees what for.
                _shows = _away = false;
                _toShove = loose;
                _chase = 0f;
                return;
            }

            if (PairIsDue)
            {
                StartsPair(target);
                return;
            }

            // Whoever stays put, or holds a charged blow, is run down.
            if (_sinceLance > LanceEvery && TryCamper(out BossTarget camper) && LaneClear(Flat(camper) - Position))
            {
                _target = camper.Id;
                Start(FerryPhase.Lance);
                return;
            }

            if (Stage == 2 && _sinceRock > _config.RockEvery && !Chain.IsRunning)
            {
                Enter(FerryPhase.ToMast);
                return;
            }

            if (_away)
            {
                // Up again after lying there: away over everybody's heads, or down with both feet among them.
                _away = false;
                Start(_dice.NextDouble() < 0.6 ? FerryPhase.Leap : FerryPhase.Stamp, away: true);
                return;
            }

            _choice.Clear();
            _odds.Clear();
            int near = 0;
            foreach (BossTarget one in _targets)
            {
                near += one.Alive && Vector2.Distance(Flat(one), Position) < _config.StampReach + 0.7f ? 1 : 0;
            }

            if (gap <= _config.Near + 0.9f)
            {
                Maybe(FerryPhase.Chop, 3f);
                Maybe(FerryPhase.Butt, 3f);
                Maybe(FerryPhase.Scoop, 2.2f);
                Maybe(FerryPhase.Stamp, near > 1 ? 3.2f : 1.4f);
            }
            else if (gap > _config.Far || _chase > (Chain.IsRunning ? 0.6f : _config.ChaseTime(Stage)))
            {
                if (Cunning && _last == FerryPhase.Leap && gap > _config.Far)
                {
                    // Running from her doesn't help: after a leap comes another one.
                    _last = FerryPhase.Stalk;
                }

                Maybe(FerryPhase.Leap, 3f);
                if (LaneClear(Flat(target) - Position))
                {
                    // Her echo has only what she has run: the longer she hasn't, the sooner she does.
                    Maybe(FerryPhase.Lance, 1.4f * Mathf.Clamp(_sinceLance / (2f * LanceEvery), 1f, 5f));
                }

                if (_chase > _config.ChaseTime(Stage) && gap < 6f)
                {
                    Maybe(FerryPhase.Stamp, 1.2f);
                }
            }

            if (loose != null && (!Chain.IsRunning || Vector2.Distance(Behind(loose, target), Position) < _config.RowGoes))
            {
                Maybe(FerryPhase.Shove, 4f * Tricks);
                _toShove = loose;
            }

            float sum = 0f;
            foreach (float odd in _odds)
            {
                sum += odd;
            }

            if (sum <= 0f)
            {
                _toShove = null;
                return;
            }

            float pick = (float)_dice.NextDouble() * sum;
            int chosen = 0;
            while (chosen < _odds.Count - 1 && pick >= _odds[chosen])
            {
                pick -= _odds[chosen++];
            }

            if (_choice[chosen] == FerryPhase.Shove)
            {
                _chase = 0f;
                return;
            }

            _toShove = null;
            Start(_choice[chosen]);
        }

        void Maybe(FerryPhase move, float odds)
        {
            if (move == _last || move == FerryPhase.Lance && _sinceLance < LanceEvery)
            {
                return;
            }

            _choice.Add(move);
            _odds.Add(move == _before ? odds * 0.4f : odds);
        }

        /// <summary>Behind a loose load, seen from whom it is meant for; and then all her weight against it.</summary>
        void GoesToLoad(float dt, BossTarget target)
        {
            Vector2 way = (Flat(target) - _toShove.Position).normalized, to = Behind(_toShove, target) - Position;
            if (_toShove.State != FerryLoadState.Loose || _chase > 3.2f || _toShove.Velocity.magnitude > 2.5f)
            {
                _toShove = null;
                _pause = 0f;
                return;
            }

            if (to.magnitude > 0.35f)
            {
                Turn(to.magnitude > 1.5f ? to : way, _config.TurnSpeed * 1.6f, dt);
                Go(to.normalized, _config.HurrySpeed, dt);
                return;
            }

            FerryLoad load = _toShove;
            Start(FerryPhase.Shove);
            _toShove = load;
        }

        /// <summary>Where she goes to send a load at somebody: behind it, or on the inner side of one that lies at a rail.</summary>
        Vector2 Behind(FerryLoad load, BossTarget target)
        {
            float off = _config.BodyRadius + _config.LoadRadius + 0.75f;
            Vector2 at = load.Position - (Flat(target) - load.Position).normalized * off;
            return _deck.ToEdge(at) > _config.EdgeSelf ? at : _deck.Keep(load.Position - load.Position.normalized * off, _config.EdgeSelf, _config.BodyRadius);
        }

        /// <summary>One that lies near her, and not too far from between her and them.</summary>
        FerryLoad LooseLoad(BossTarget target)
        {
            FerryLoad best = null;
            float least = _config.ShoveLooks;
            foreach (FerryLoad load in _loads)
            {
                float far = Vector2.Distance(load.Position, Position), on = Vector2.Distance(load.Position, Flat(target));
                if (load.State == FerryLoadState.Loose && load.Velocity.magnitude < 1.5f && far < least && on > 3f && on < 14f)
                {
                    least = far;
                    best = load;
                }
            }

            return best;
        }

        /// <param name="again">It is the end of the same move, not one more.</param>
        void Start(FerryPhase phase, bool away = false, bool again = false)
        {
            Count(phase, again);
            Moves++;
            _before = _last;
            _last = phase;
            _toShove = null;
            _sinceLance = phase == FerryPhase.Lance ? 0f : _sinceLance;
            Enter(phase);
            if (phase == FerryPhase.Chop)
            {
                MayHoldBack();
            }

            _leaps = phase == FerryPhase.Leap && !away ? _leaps : 0;
            _away = away && phase == FerryPhase.Leap;
            if (_away)
            {
                // To the far side of the ferry, whoever is there.
                _to = _deck.Keep(new Vector2(-Position.x, -Position.y) * 0.8f, _config.EdgeSelf, _config.BodyRadius);
                _to = Position + Vector2.ClampMagnitude(_to - Position, _config.LeapMost);
            }
        }

        // ---- moves ----------------------------------------------------------------------------------------------------------

        /// <summary>Turns after whom it is meant for until it is too late for that, and steps into the blow.</summary>
        void Aim(FerryMove move, float dt)
        {
            bool any = TryTarget(out BossTarget target);
            if (PhaseTime < move.Lock && any)
            {
                Vector2 to = Flat(target) - Position;
                if (Phase == FerryPhase.Scoop)
                {
                    // Its blade lies to her right: that has to meet them.
                    to = Turned(to, Mathf.Asin(Mathf.Clamp01(_config.ScoopAside / Mathf.Max(1f, to.magnitude))) * Mathf.Rad2Deg);
                }

                Turn(to, move.TurnSpeed, dt);
            }

            // As far as it takes to reach them, and no further than she can step.
            float from = move.Tell - StepTime;
            if (PhaseTime < from)
            {
                _step = _pair > 0 ? 0f : any ? Mathf.Clamp(Vector2.Dot(Flat(target) - Position, Facing) - StepsTo, 0f, move.Step) : move.Step;
                return;
            }

            float part = Mathf.Clamp01((PhaseTime - from) / StepTime), goes = (part - _stepped) * _step;
            _stepped = part;
            if (goes > 0f)
            {
                Position = _deck.Keep(Position + Facing * goes, _config.EdgeSelf, _config.BodyRadius);
            }
        }

        /// <summary>So far she still steps ahead before this blow lands (m).</summary>
        float StepLeft => _step * (1f - _stepped);

        void Blow(float dt, FerryBlow blow, Vector2 reach, float high)
        {
            FerryMove move = Move;
            Aim(move, dt);
            if (PhaseTime >= move.Tell && PhaseTime < move.Tell + BlowTime && !_stopped)
            {
                Down(blow);
                StrikeBefore(blow, reach, high);
            }

            if (Phase == FerryPhase.Butt && !_stopped && Stage > 0 && !Chain.GoesOn && PhaseTime >= move.Tell + 0.2f && TryTarget(out BossTarget target) && Vector2.Distance(Flat(target), Position) < _config.ButtReach.x + 1.6f)
            {
                Enter(FerryPhase.ButtAgain);
                return;
            }

            if (PhaseTime >= move.Ends)
            {
                Over();
            }
        }

        /// <summary>The first moment of a blow: heard and seen once.</summary>
        void Down(FerryBlow blow)
        {
            if (_done)
            {
                return;
            }

            _done = true;
            float reach = blow == FerryBlow.Chop ? _config.ChopReach.x : blow == FerryBlow.Scoop ? _config.ScoopReach.x : blow == FerryBlow.Butt ? _config.ButtReach.x : 0f;
            _events.Add(new FerryHappening(FerryEvent.Struck, Position + Facing * (reach * 0.8f)));
        }

        void Scoops(float dt)
        {
            FerryMove move = _config.Scoop;
            Aim(move, dt);
            if (PhaseTime >= move.Tell && PhaseTime < move.Tell + 0.16f)
            {
                Down(FerryBlow.Scoop);
                foreach (BossTarget one in _targets)
                {
                    if (one.Alive && one.Position.y < LowBlow && Before(Flat(one), _config.ScoopReach.x, _config.ScoopReach.y, _config.ScoopAside) && _struck.Add(one.Id))
                    {
                        // Over her shoulder, to behind her.
                        _strikes.Add(new FerryStrike(one.Id, FerryBlow.Scoop, -Facing, Position));
                    }
                }

                foreach (FerryLoad load in _loads)
                {
                    if (load.State == FerryLoadState.Loose && Before(load.Position, _config.ScoopReach.x, _config.ScoopReach.y, _config.ScoopAside))
                    {
                        load.Velocity = Facing * 6f;
                        load.Sent = 0.8f;
                    }
                }
            }

            if (PhaseTime >= move.Ends)
            {
                Over();
            }
        }

        void Stamps(float dt)
        {
            FerryMove move = _config.Stamp;
            Aim(move, dt);
            float air = (PhaseTime - _config.StampUp) / Mathf.Max(0.05f, move.Tell - _config.StampUp);
            Height = air > 0f && air < 1f ? 4f * air * (1f - air) : 0f; // the take lifts her; this is for her weight
            if (!_landed && PhaseTime >= move.Tell)
            {
                _landed = true;
                Comes(FerryEvent.Landed, Position, _pair > 1 ? _config.PairKick : _config.StampKick, _config.StampPull);
                StrikeRound(FerryBlow.Stamp, _config.StampReach, Position, _struck);
                PassesOn();
            }

            if (PhaseTime >= move.Ends && !GoesOnTogether())
            {
                Over();
            }
        }

        /// <summary>Down with all her weight, or her echo's: that side of the deck goes down, and what is loose starts towards there.</summary>
        void Comes(FerryEvent what, Vector2 at, float kick, float pull)
        {
            Vector2 out_ = _deck.Outness(at);
            _lean.Kick(Vector2.ClampMagnitude(out_ * 1.3f, 1f) * kick);
            _events.Add(new FerryHappening(what, at));
            foreach (FerryLoad load in _loads)
            {
                if (load.State == FerryLoadState.Loose && pull > 0f)
                {
                    load.Velocity += (at - load.Position).normalized * pull;
                }
            }
        }

        void Leaps(float dt)
        {
            FerryMove move = _config.Leap;
            if (PhaseTime < move.Tell)
            {
                if (!_away && TryTarget(out BossTarget target))
                {
                    if (PhaseTime < move.Lock)
                    {
                        _to = _deck.Keep(Position + Vector2.ClampMagnitude(Flat(target) + Ahead(target.Id) - Position, _config.LeapMost), _config.EdgeSelf, _config.BodyRadius);
                    }
                }

                Turn(_to - Position, move.TurnSpeed, dt);
                _from = Position;
                _bow = RoundMast(_from, _to);
                return;
            }

            if (!_landed)
            {
                if (Height <= 0f)
                {
                    _events.Add(new FerryHappening(FerryEvent.TookOff, Position));
                    if (_pair == 2)
                    {
                        // Only now it counts: whoever has kept her from it sees her try again.
                        _pairs++;
                        _sincePair = 0f;
                        Stamper.Appear(Position, Facing, FerryEcho.NotYet);
                        _events.Add(new FerryHappening(FerryEvent.EchoComes, Position, Stamper.Id));
                    }
                }

                float part = Mathf.Clamp01((PhaseTime - move.Tell) / _config.LeapTime);
                Position = Vector2.Lerp(_from, _to, part) + _bow * (4f * part * (1f - part));
                Height = part < 1f ? Mathf.Max(0.05f, 4f * _config.LeapHeight * part * (1f - part)) : 0f;
                if (part < 1f)
                {
                    return;
                }

                _landed = true;
                _ranOut = PhaseTime;
                Comes(FerryEvent.Landed, Position, _pair == 2 ? _config.PairKick : _config.StampKick * 0.55f, _pair == 2 ? _config.StampPull : 0f);
                StrikeRound(FerryBlow.Leap, _config.LeapReach, Position, _struck);
                PassesOn();
                foreach (FerryLoad load in _loads)
                {
                    if (load.State != FerryLoadState.Gone && Vector2.Distance(load.Position, Position) < _config.BodyRadius + _config.LoadRadius)
                    {
                        Break(load);
                    }
                }
            }

            if (SinceEnd >= move.Ends)
            {
                if (GoesOnTogether())
                {
                    return;
                }

                // From the second stage on she may be off again at once.
                int leaps = _leaps;
                bool again = Stage > 0 && leaps <= Pressure && !_away && !InRow && _dice.NextDouble() < 0.4 * Tricks && Elsewhere(out BossTarget next) > LeapLeast;
                _away = false;
                if (again)
                {
                    Elsewhere(out next);
                    _target = next.Id;
                    Start(FerryPhase.Leap, again: true);
                    _leaps = leaps + 1;
                }
                else
                {
                    _leaps = 0;
                    Over();
                }
            }
        }

        /// <summary>How far aside she has to fly at the middle of her way so that the mast isn't in it.</summary>
        Vector2 RoundMast(Vector2 from, Vector2 to)
        {
            Vector2 way = to - from;
            float length = way.magnitude, clear = _deck.MastRadius + _config.BodyRadius + 0.2f;
            if (length < 0.5f)
            {
                return Vector2.zero;
            }

            way /= length;
            float part = Vector2.Dot(-from, way) / length, aside = Vector2.Dot(from, Right(way));
            if (part <= 0f || part >= 1f || Mathf.Abs(aside) >= clear)
            {
                return Vector2.zero;
            }

            return Right(way) * ((aside >= 0f ? 1f : -1f) * (clear - Mathf.Abs(aside)) / Mathf.Max(0.35f, 4f * part * (1f - part)));
        }

        float Furthest(out BossTarget target)
        {
            float most = 0f;
            target = default;
            foreach (BossTarget one in _targets)
            {
                float far = Vector2.Distance(Flat(one), Position);
                if (one.Alive && far > most)
                {
                    most = far;
                    target = one;
                }
            }

            return most;
        }

        void Runs(float dt)
        {
            FerryMove move = _config.Lance;
            if (PhaseTime < move.Tell)
            {
                if (PhaseTime < move.Lock && TryTarget(out BossTarget target))
                {
                    Turn(PastMast(Flat(target) - Position), move.TurnSpeed, dt);
                }

                return;
            }

            if (!_stopped)
            {
                if (_ran <= 0f)
                {
                    _events.Add(new FerryHappening(FerryEvent.RunsOff, Position));
                    LeavesRunner();
                }

                float goes = _config.LanceSpeed * dt;
                Position += Facing * goes;
                _ran += goes;
                foreach (BossTarget one in _targets)
                {
                    if (one.Alive && one.Position.y < TallBlow - 0.6f && Before(Flat(one), _config.LanceReach.x, _config.LanceReach.y) && _struck.Add(one.Id))
                    {
                        _strikes.Add(new FerryStrike(one.Id, FerryBlow.Lance, Aside(Flat(one) - Position, Facing), Position));
                    }
                }

                foreach (FerryLoad load in _loads)
                {
                    if (load.State != FerryLoadState.Gone && Before(load.Position, _config.LanceReach.x, _config.LanceReach.y + 0.3f))
                    {
                        // She runs right through it.
                        Break(load);
                    }
                }

                // The rail ahead, not the one she runs along.
                bool ends = _deck.ToEdge(Position + Facing * 1.4f) < _config.EdgeSelf;
                if (ends || _ran >= _config.LanceMost)
                {
                    _stopped = true;
                    _ranOut = PhaseTime;
                    _speed = Facing * 6f;
                    Runner.Length = _ran;
                }
            }
            else
            {
                _speed = Vector2.MoveTowards(_speed, Vector2.zero, 16f * dt);
                Position += _speed * dt;
            }

            Position = _deck.Keep(Position, _config.EdgeSelf, _config.BodyRadius);
            if (_stopped && SinceEnd >= move.Ends)
            {
                Over();
            }
        }

        /// <summary>She never runs into the mast by herself: a line that would is turned just past it.</summary>
        Vector2 PastMast(Vector2 way)
        {
            way.Normalize();
            float ahead = Vector2.Dot(-Position, way), clear = _deck.MastRadius + _config.BodyRadius + 0.25f;
            float aside = way.x * -Position.y - way.y * -Position.x;
            if (ahead <= 0f || Mathf.Abs(aside) >= clear || Position.magnitude <= clear)
            {
                return way;
            }

            float to = Mathf.Asin(Mathf.Clamp(clear / Position.magnitude, -1f, 1f)), is_ = Mathf.Asin(Mathf.Clamp(aside / Position.magnitude, -1f, 1f));
            return Turned(way, (is_ - (aside >= 0f ? to : -to)) * Mathf.Rad2Deg);
        }

        bool LaneClear(Vector2 way) => way.magnitude > 3f && Vector2.Angle(PastMast(way), way) < 12f;

        void Shoves(float dt)
        {
            FerryMove move = _config.Shove;
            Aim(move, dt);
            if (!_done && _toShove != null && _toShove.State == FerryLoadState.Loose)
            {
                // The blade is hooked behind it: it comes round her until it lies before her.
                Vector2 off = _toShove.Position - Position;
                float angle = Mathf.MoveTowards(Vector2.SignedAngle(Facing, off), 0f, 420f * dt);
                float far = Mathf.MoveTowards(off.magnitude, _config.BodyRadius + _config.LoadRadius + 0.3f, 5f * dt);
                _toShove.Position = _deck.Keep(Position + (Vector2)(Quaternion.Euler(0f, 0f, angle) * Facing) * far, _config.LoadRadius, _config.LoadRadius);
                _toShove.Velocity = Vector2.zero;
            }

            if (PhaseTime >= move.Tell && !_done)
            {
                Down(FerryBlow.Shoved);
                if (_toShove != null && _toShove.State == FerryLoadState.Loose && Vector2.Distance(_toShove.Position, Position) < 3.4f)
                {
                    _toShove.Velocity = Facing * _config.ShoveSpeed;
                    _toShove.Sent = 1.6f;
                }

                foreach (BossTarget one in _targets)
                {
                    // The oar goes on past the load, along the planks. Whom it catches the load spares.
                    if (one.Alive && one.Position.y < _config.LoadHeight - 0.2f && Before(Flat(one), _config.ShoveReach.x, _config.ShoveReach.y) && _struck.Add(one.Id))
                    {
                        _strikes.Add(new FerryStrike(one.Id, FerryBlow.Shoved, Facing, Position));
                        if (_toShove != null)
                        {
                            _toShove.Spared[one.Id] = Again;
                        }
                    }
                }
            }

            if (PhaseTime >= move.Ends)
            {
                _toShove = null;
                Over();
            }
        }

        void Bursts()
        {
            if (!_done && PhaseTime >= _config.BurstAt)
            {
                _done = true;
                _events.Add(new FerryHappening(FerryEvent.LashingsBurst, Position));
                foreach (FerryLoad load in _loads)
                {
                    if (load.State == FerryLoadState.Lashed)
                    {
                        load.State = FerryLoadState.Loose;
                        _events.Add(new FerryHappening(FerryEvent.LoadLoose, load.Position, load.Id));
                    }
                }
            }

            if (PhaseTime >= _config.BurstTime)
            {
                Rest(0.3f);
            }
        }

        /// <summary>She works at the mast from its southern side, looking out from it.</summary>
        Vector2 ByMast => new Vector2(0f, -(_deck.MastRadius + _config.BodyRadius + 0.25f));

        void GoesToMast(float dt)
        {
            Vector2 to = ByMast - Position;
            if (to.magnitude > 0.3f && PhaseTime < 4.5f)
            {
                // Round the mast rather than through it.
                Vector2 way = to.normalized;
                if (Position.y > 0f && Mathf.Abs(Position.x) < 2f)
                {
                    way = new Vector2(Position.x >= 0f ? 1f : -1f, -0.4f).normalized;
                }

                Turn(way, _config.TurnSpeed * 1.8f, dt);
                Go(way, _config.HurrySpeed, dt);
                return;
            }

            Turn(Vector2.down, 480f, dt);
            if (Vector2.Angle(Facing, Vector2.down) < 4f || PhaseTime > 5.5f)
            {
                Facing = Vector2.down;
                if (HasYoke)
                {
                    _sinceRock = 0f;
                    _before = _last;
                    _last = FerryPhase.Rock;
                    Enter(FerryPhase.Rock);
                }
                else
                {
                    Enter(Stage == 1 ? FerryPhase.Burst : FerryPhase.TakeYoke);
                }
            }
        }

        void TakesYoke()
        {
            if (!HasYoke && PhaseTime >= _config.YokeAt)
            {
                HasYoke = true;
                _events.Add(new FerryHappening(FerryEvent.YokeTaken, Position));
            }

            if (PhaseTime >= _config.YokeTime)
            {
                // Now she shows what it is good for.
                _sinceRock = 0f;
                Enter(FerryPhase.Rock);
            }
        }

        void Rocks(float dt)
        {
            SwingTime += dt;
            bool out_ = _swing >= _config.RockSwings;
            float length = out_ ? _config.RockOut : _swing == 0 ? _config.RockIn : _config.RockSwing;
            Vector2 side = SwingsRight ? Right(Facing) : -Right(Facing);
            if (!out_ && !_landed && SwingTime >= length - _config.RockStomp)
            {
                _landed = true;
                Push = side * _config.RockPush;
                _lean.Kick(side * _config.RockKick);
                foreach (BossTarget one in _targets)
                {
                    if (one.Alive && one.Position.y < _config.RockHigh && UnderBallast(Flat(one)))
                    {
                        _strikes.Add(new FerryStrike(one.Id, FerryBlow.Ballast, side, Position));
                    }
                }

                _events.Add(new FerryHappening(FerryEvent.Stomped, Position + side));
                foreach (FerryLoad load in _loads)
                {
                    if (load.State == FerryLoadState.Loose)
                    {
                        load.Velocity += side * _config.RockThrow;
                    }
                }
            }

            // After the last one it stays down for a moment, and she with it if somebody helps.
            float stays = _swing == _config.RockSwings - 1 ? 0.95f : 0f;
            if (SwingTime < length + stays)
            {
                return;
            }

            if (out_)
            {
                Rest(_config.Pause(Stage));
                return;
            }

            _swing++;
            _landed = false;
            SwingTime = 0f;
            if (_swing >= _config.RockSwings)
            {
                Push = Vector2.zero;
            }
        }

        // ---- hits -----------------------------------------------------------------------------------------------------------

        void StrikeBefore(FerryBlow blow, Vector2 reach, float high)
        {
            foreach (BossTarget one in _targets)
            {
                if (one.Alive && one.Position.y < high && Before(Flat(one), reach.x, reach.y) && _struck.Add(one.Id))
                {
                    _strikes.Add(new FerryStrike(one.Id, blow, Facing, Position));
                }
            }
        }

        void StrikeRound(FerryBlow blow, float reach, Vector2 at, HashSet<int> struck)
        {
            foreach (BossTarget one in _targets)
            {
                Vector2 off = Flat(one) - at;
                if (one.Alive && one.Position.y < LowBlow && off.magnitude < reach + BodyWide && struck.Add(one.Id))
                {
                    _strikes.Add(new FerryStrike(one.Id, blow, off.sqrMagnitude > 0.01f ? off.normalized : Facing, at));
                }
            }
        }

        void StrikeNear(FerryBlow blow, float reach, float high)
        {
            foreach (BossTarget one in _targets)
            {
                Vector2 off = Flat(one) - Position;
                if (one.Alive && one.Position.y < high && off.magnitude < reach && !_spared.ContainsKey(one.Id))
                {
                    _spared[one.Id] = Again;
                    Vector2 aside = Right(_speed.normalized) * (Vector2.Dot(off, Right(_speed.normalized)) >= 0f ? 1f : -1f);
                    _strikes.Add(new FerryStrike(one.Id, blow, aside, Position));
                }
            }
        }

        void Break(FerryLoad load)
        {
            load.State = FerryLoadState.Gone;
            _events.Add(new FerryHappening(FerryEvent.LoadBroke, load.Position, load.Id));
        }

        /// <summary>In a strip straight ahead of her, a player's own width counted in.</summary>
        /// <param name="aside">The middle of the strip lies so far to her right (m).</param>
        bool Before(Vector2 at, float far, float wide, float aside = 0f) => InStrip(at, Position, Facing, far, wide, aside);

        static bool InStrip(Vector2 at, Vector2 from, Vector2 facing, float far, float wide, float aside = 0f)
        {
            Vector2 off = at - from;
            float ahead = Vector2.Dot(off, facing);
            return ahead > -0.5f && ahead < far + BodyWide && Mathf.Abs(Vector2.Dot(off, Right(facing)) - aside) < wide + BodyWide;
        }

        /// <summary>Whoever is run down goes aside, rather than along in front.</summary>
        static Vector2 Aside(Vector2 off, Vector2 facing) => (facing + Right(facing) * (Vector2.Dot(off, Right(facing)) >= 0f ? 0.7f : -0.7f)).normalized;

        // ---- whom, and how --------------------------------------------------------------------------------------------------

        bool TryTarget(out BossTarget target)
        {
            foreach (BossTarget one in _targets)
            {
                if (one.Id == _target && one.Alive)
                {
                    target = one;
                    return true;
                }
            }

            // The nearest, but every third time somebody else.
            target = default;
            float least = float.MaxValue;
            bool any = false, other = _dice.Next(3) == 0;
            if (TryWaiting(other, out target))
            {
                _target = target.Id;
                return true;
            }

            foreach (BossTarget one in _targets)
            {
                float far = Vector2.Distance(Flat(one), Position) * (other ? -1f : 1f);
                if (one.Alive && far < least)
                {
                    least = far;
                    target = one;
                    any = true;
                }
            }

            _target = any ? target.Id : -1;
            return any;
        }

        bool TryCamper(out BossTarget camper)
        {
            bool any = false, several = Standing > 2;
            camper = default;
            foreach (BossTarget one in _targets)
            {
                bool charges = _charging.TryGetValue(one.Id, out float held) && held >= _config.ChargeTime;
                if (one.Alive && (charges || _stays.TryGetValue(one.Id, out float time) && time >= _config.CampTime) && Vector2.Distance(Flat(one), Position) > 3f
                    && (!any || several && Waits(one.Id) > Waits(camper.Id)))
                {
                    camper = one;
                    any = true;
                }
            }

            return any;
        }

        /// <summary>How long everybody has stayed about where they are.</summary>
        void Watch(float dt)
        {
            foreach (BossTarget one in _targets)
            {
                Vector2 at = Flat(one);
                if (!_stayed.TryGetValue(one.Id, out Vector2 where) || Vector2.Distance(where, at) > _config.CampRadius)
                {
                    _stayed[one.Id] = at;
                    _stays[one.Id] = 0f;
                }
                else
                {
                    _stays[one.Id] += dt;
                }
            }
        }

        readonly List<int> _keys = new List<int>();

        void Spare(float dt)
        {
            _keys.Clear();
            _keys.AddRange(_spared.Keys);
            foreach (int key in _keys)
            {
                if ((_spared[key] -= dt) <= 0f)
                {
                    _spared.Remove(key);
                }
            }
        }

        void Go(Vector2 way, float speed, float dt)
        {
            foreach (FerryLoad load in _loads)
            {
                // Round what stands in her way; what is loose she pushes along.
                Vector2 off = load.Position - Position;
                float near = _config.BodyRadius + _config.LoadRadius;
                if (load.State == FerryLoadState.Lashed && off.magnitude < near + 0.5f && Vector2.Dot(off, way) > 0f)
                {
                    float aside = Vector2.Dot(off, Right(way));
                    way = (way + Right(way) * (aside >= 0f ? -1.1f : 1.1f)).normalized;
                }
            }

            Vector2 mast = -Position;
            if (Phase != FerryPhase.ToMast && mast.magnitude < _deck.MastRadius + _config.BodyRadius + 0.6f && Vector2.Dot(mast, way) > 0f)
            {
                way = (way + Right(way) * (Vector2.Dot(mast, Right(way)) >= 0f ? -1.1f : 1.1f)).normalized;
            }

            Position = _deck.Keep(Position + way * (speed * dt), _config.EdgeSelf, _config.BodyRadius);
            foreach (FerryLoad load in _loads)
            {
                Vector2 off = Position - load.Position;
                float inside = _config.BodyRadius + _config.LoadRadius - off.magnitude;
                if (load.State == FerryLoadState.Lashed && inside > 0f)
                {
                    Position += (off.sqrMagnitude > 0.001f ? off.normalized : Right(way)) * inside;
                }
            }

            Walking = new Vector2(Vector2.Dot(way, Right(Facing)), Vector2.Dot(way, Facing)) * speed;
        }

        void Turn(Vector2 to, float speed, float dt)
        {
            if (to.sqrMagnitude < 0.0001f)
            {
                return;
            }

            float angle = Vector2.SignedAngle(Facing, to);
            Facing = Turned(Facing, Mathf.Clamp(angle, -speed * dt, speed * dt)).normalized;
        }

        void Enter(FerryPhase phase)
        {
            bool wasOpen = IsOpen;
            Phase = phase;
            PhaseTime = SwingTime = 0f;
            _landed = _done = _stopped = false;
            _ran = _ranOut = _step = _stepped = _winded = _hold = _held = 0f;
            _pair = phase == FerryPhase.Leap || phase == FerryPhase.Stamp ? _pair : 0;
            if (IsOpen && !wasOpen)
            {
                // Whatever opens her takes her echoes from her too.
                _openedAt = HealthLeft;
                Lose(Stamper);
                Lose(Runner);
            }

            _swing = 0;
            _struck.Clear();
            if (phase == FerryPhase.Stalk)
            {
                // Each time anew whom she goes for.
                _target = -1;
                Push = Vector2.zero;
            }
        }

        static Vector2 Flat(BossTarget target) => new Vector2(target.Position.x, target.Position.z);
        internal static Vector2 Right(Vector2 way) => new Vector2(way.y, -way.x);

        static Vector2 Turned(Vector2 way, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(way.x * c - way.y * s, way.x * s + way.y * c);
        }
    }
}
