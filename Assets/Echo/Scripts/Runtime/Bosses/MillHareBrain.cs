using System.Collections.Generic;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    public enum HarePhase
    {
        /// <summary>Waiting for the fight to start.</summary>
        Dormant,

        /// <summary>The fight begins: it drums on the ground.</summary>
        Rouse,
        Idle,

        /// <summary>A light spring to another spot. It hurts nobody.</summary>
        Hop,

        /// <summary>Crouched for a leap.</summary>
        Tell,
        Leap,
        Recover,
        BackKick,
        Box,

        /// <summary>One slow blow with all its weight behind it, only in its armour: the one to parry.</summary>
        Haymaker,
        Sweep,
        Stones,

        /// <summary>Gathered on the wall round the court.</summary>
        Perch,

        /// <summary>Off the wall, feet first.</summary>
        Dive,

        /// <summary>The dive met nobody: on its belly. Open.</summary>
        Splat,

        /// <summary>Parried, struck by its own stone, or knocked off the wall. Open.</summary>
        Reel,

        /// <summary>Half its health is gone: it bursts out of its armour.</summary>
        Shed,
        Defeated,
    }

    public enum HareLeap
    {
        Big,
        Small,

        /// <summary>Over somebody's head.</summary>
        Vault,

        /// <summary>Onto the wall.</summary>
        Rim,
    }

    public enum HareEventKind
    {
        /// <summary>Touchdown: <see cref="HareEvent.Hits"/> are the players inside the landing circle.</summary>
        Landing,
        Kick,
        Jab,

        /// <summary>The slow blow with all its weight.</summary>
        Haymaker,

        /// <summary>Both fists on the ground.</summary>
        Slam,
        Sweep,
        Dive,

        /// <summary>A volley left its feet.</summary>
        StonesOut,

        /// <summary>A stone met somebody; <see cref="HareEvent.Stone"/> says which.</summary>
        StoneHit,

        /// <summary>A stone burst on the court's wall.</summary>
        StoneBroke,

        /// <summary>A parried stone came back to it.</summary>
        StoneHome,

        /// <summary>Its hind foot struck the ground.</summary>
        Drum,

        /// <summary>The armour flew.</summary>
        Shed,
    }

    public readonly struct HareEvent
    {
        public readonly HareEventKind Kind;
        public readonly Vector3 Centre;

        /// <summary>Ids of the players this resolves against, each once.</summary>
        public readonly IReadOnlyList<int> Hits;
        public readonly int Stone;

        public HareEvent(HareEventKind kind, Vector3 centre, IReadOnlyList<int> hits = null, int stone = -1)
        {
            Kind = kind;
            Centre = centre;
            Hits = hits ?? System.Array.Empty<int>();
            Stone = stone;
        }
    }

    /// <summary>
    /// The Mill Hare's timing and decisions, engine-free. It never stands still for long: it hops round its target, then does a chain
    /// of moves that ends in an opening. It aims where a runner is going, not where they are. It has an answer to whoever walks circles
    /// round it (a low sweep), stays far away (paving stones), stands before it (its fists), stands behind it (its hind feet), or
    /// charges a blow (over their head, and a kick from behind). While it wears its armour one of its chains in two is one slow,
    /// plain blow that asks to be parried and throws it down for long. Of a row of punches only the last one parried does the same: its other
    /// blows a parry stops and no more, and its whole weight (leaps, dives, both fists) no blade stops at all. With half its health gone it bursts out of its armour, is quicker,
    /// chains more leaps and kicks, and dives feet first off the wall round the court. It never does the same chain twice running.
    /// Enough of the players' echoes throw it on its haunches out of nearly anything (N427).
    /// <see cref="Chain"/> says how many attacks come in a row before it is open (N351): every link of a chain of its own that can hurt
    /// counts as one, and while the row isn't over it goes straight into the next chain that fits.
    /// </summary>
    public sealed partial class MillHareBrain
    {
        /// <summary>One link of a chain.</summary>
        enum Step
        {
            Big,
            Small,
            Vault,
            Rim,
            Kick,
            Box,
            Sweep,
            Stones,

            /// <summary>Up close to its target, for the blow that follows. It hurts nobody.</summary>
            Near,
            Haymaker,
        }

        static readonly Step[] Opener = { Step.Big };
        static readonly Step[] OffTheWall = { Step.Rim };

        static readonly Step[] AllItsWeight = { Step.Near, Step.Haymaker };
        static readonly Step[] Fists = { Step.Near, Step.Box };

        static readonly Step[][] Armoured =
        {
            Opener,
            new[] { Step.Small, Step.Big },
            new[] { Step.Small, Step.Box },
            new[] { Step.Big, Step.Kick },
        };

        static readonly Step[][] Bare =
        {
            new[] { Step.Small, Step.Small, Step.Big },
            OffTheWall,
            new[] { Step.Small, Step.Sweep, Step.Big },
            new[] { Step.Rim, Step.Rim },
            new[] { Step.Small, Step.Big, Step.Kick },
            new[] { Step.Vault, Step.Kick },
        };

        /// <summary>What a row goes on with in its armour, and without: as much of it as the row still has room for.</summary>
        static readonly Step[][] ArmouredRow =
        {
            Opener,
            AllItsWeight,
            Fists,
            new[] { Step.Small, Step.Big },
            new[] { Step.Small, Step.Box },
            new[] { Step.Big, Step.Kick },
        };

        static readonly Step[][] BareRow =
        {
            Opener,
            OffTheWall,
            Fists,
            new[] { Step.Small, Step.Big },
            new[] { Step.Small, Step.Sweep },
            new[] { Step.Vault, Step.Kick },
            new[] { Step.Rim, Step.Rim },
            new[] { Step.Small, Step.Big, Step.Kick },
        };

        readonly MillHareConfig _config;
        readonly Vector3 _centre;
        readonly float _floor;
        readonly Vector3 _home;
        readonly Vector3 _homeFacing;
        readonly int _seed;
        readonly List<HareEvent> _events = new List<HareEvent>();
        readonly Queue<Step> _chain = new Queue<Step>();
        readonly HashSet<int> _struck = new HashSet<int>();
        readonly HashSet<int> _volleyHit = new HashSet<int>();
        readonly List<MillHareStone> _stones = new List<MillHareStone>();

        System.Random _random;

        /// <summary>For its rows only: how it fights without them doesn't hang on it.</summary>
        System.Random _rowDice;
        bool _rowDone;
        Step _lastStep;
        int _times;
        string _lastChain;
        int _targetCursor;
        int _hopsLeft;
        int _stoneId;
        int _sweepWay;
        int _sinceHaymaker;
        bool _provoked;
        bool _answered;
        float _perchHurt;
        int _standing;
        Vector3 _from;
        Vector3 _to;
        float _fromHeight;
        float _toHeight;

        /// <summary>Once it is up again it can't be brought down at once: so long at least (s), and how long it has been.</summary>
        const float Recovers = 1.2f;
        float _sinceOpen;

        /// <summary>What was left of its health as it was thrown on its haunches.</summary>
        float _openedAt = 1f;

        /// <summary>Who has a flask at their lips and has been thought about.</summary>
        readonly HashSet<int> _drinks = new HashSet<int>();

        /// <param name="seed">For the order of its chains.</param>
        public MillHareBrain(MillHareConfig config, Vector3 arenaCentre, Vector3 home, Vector3 homeFacing, int seed = 1)
        {
            _config = config;
            _centre = Flat(arenaCentre);
            _floor = arenaCentre.y;
            _home = Flat(home);
            _homeFacing = Flat(homeFacing).normalized;
            _seed = seed;
            Reset();
        }

        public HarePhase Phase { get; private set; }

        /// <summary>Seconds into the current phase, on the clock of its take: a wind-up it hurries runs faster than time.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>How long the current phase lasts; 0 for one without an end.</summary>
        public float PhaseLength { get; private set; }

        /// <summary>0 to 1 through the current phase.</summary>
        public float Share => PhaseLength > 0f ? Mathf.Clamp01(PhaseTime / PhaseLength) : 0f;

        /// <summary>Ground position (Y 0); <see cref="Height"/> is above it.</summary>
        public Vector3 Position { get; private set; }

        public float Height { get; private set; }
        public Vector3 Facing { get; private set; }

        /// <summary>How far a sweep has turned it from <see cref="Facing"/> (degrees).</summary>
        public float Spin { get; private set; }

        /// <summary>The leap it is crouched for, in, or coming out of.</summary>
        public HareLeap Leaping { get; private set; }

        /// <summary>Where the leap or dive under way comes down.</summary>
        public Vector3 LandsAt { get; private set; }

        /// <summary>It has made up its mind where to.</summary>
        public bool TargetLocked { get; private set; }

        /// <summary>Whom it is after; -1 for nobody.</summary>
        public int TargetId { get; private set; } = -1;

        /// <summary>0 to 1; the owner sets it.</summary>
        public float HealthLeft { get; set; }

        /// <summary>
        /// Set by the owner as the fight begins: how much denser it is than one for four (<see cref="Session.Difficulty.Pressure"/>). Against three or
        /// four it then hops about so many times less before it goes on.
        /// </summary>
        public int Pressure { get; set; }

        /// <summary>Its armour is gone.</summary>
        public bool IsBare { get; private set; }

        /// <summary>What it knows about the players.</summary>
        public MillHareWatch Watch { get; } = new MillHareWatch();

        /// <summary>How many attacks come in a row. The owner sets it when the fight begins.</summary>
        public BossChain Chain { get; } = new BossChain();

        public IReadOnlyList<MillHareStone> Flying => _stones;

        public int Leaps { get; private set; }
        public int Vaults { get; private set; }
        public int Kicks { get; private set; }
        public int Boxes { get; private set; }
        public int Haymakers { get; private set; }
        public int Sweeps { get; private set; }
        public int Volleys { get; private set; }
        public int Dives { get; private set; }
        public int Hops { get; private set; }
        public int Reels { get; private set; }

        /// <summary>A blow counts in full now. Never while its row goes on.</summary>
        public bool IsOpen
        {
            get
            {
                if (Chain.GoesOn)
                {
                    return false;
                }

                switch (Phase)
                {
                    case HarePhase.Recover: return Leaping == HareLeap.Big;
                    case HarePhase.BackKick: return PhaseTime >= KickFlop && PhaseTime < KickUp;
                    case HarePhase.Haymaker: return PhaseTime >= HaymakerStuck && PhaseTime < HaymakerUp;
                    case HarePhase.Sweep: return IsDizzy;
                    case HarePhase.Box: return IsBare && PhaseTime >= SlamAt && PhaseTime < SlamUp;
                    case HarePhase.Splat: return PhaseTime < KickUp - KickFlop;
                    case HarePhase.Reel: return true;
                    default: return false;
                }
            }
        }

        /// <summary>Its legs went all the way round and met nobody: it sways where it stands.</summary>
        public bool IsDizzy => Phase == HarePhase.Sweep && PhaseTime >= SweepEnd && _struck.Count == 0 && !Chain.GoesOn;

        /// <summary>The share of a blow's damage that counts.</summary>
        public float DamageShare => IsOpen ? 1f : _config.GuardedShare;

        /// <summary>So much of a blow its health takes now, in shares of the whole: on its haunches it loses only so much.</summary>
        public float Bears(float share) => Phase == HarePhase.Reel ? Mathf.Clamp(HealthLeft - _openedAt + _config.OpenMost, 0f, share) : share;

        /// <summary>Back to the start: dormant at home in its armour, nothing on its way.</summary>
        public void Reset()
        {
            _random = new System.Random(_seed);
            _rowDice = new System.Random(_seed ^ 0x351);
            EndRow();
            _times = 0;
            _chain.Clear();
            _stones.Clear();
            _events.Clear();
            Watch.Clear();
            Position = LandsAt = _from = _to = _home;
            Height = _fromHeight = _toHeight = 0f;
            Facing = _homeFacing;
            Leaping = HareLeap.Big;
            HealthLeft = 1f;
            IsBare = TargetLocked = _provoked = _answered = false;
            Leaps = Vaults = Kicks = Boxes = Haymakers = Sweeps = Volleys = Dives = Hops = Reels = 0;
            TargetId = -1;
            _targetCursor = _hopsLeft = _stoneId = 0;
            _sweepWay = 1;
            _sinceHaymaker = _config.HaymakerEvery; // Right after the first leap, so everyone meets it early.
            _perchHurt = 0f;
            _sinceOpen = Recovers;
            _openedAt = 1f;
            _drinks.Clear();
            _lastChain = null;
            Enter(HarePhase.Dormant);
        }

        /// <summary>Starts the fight (from dormant only).</summary>
        public void Begin()
        {
            if (Phase == HarePhase.Dormant)
            {
                Enter(HarePhase.Rouse, ThumpTime);
            }
        }

        /// <summary>Ends the fight for good: nothing on its way, no more hits.</summary>
        public void Defeat()
        {
            EndRow();
            _chain.Clear();
            _stones.Clear();
            TargetLocked = false;
            Position = ClampToCourt(Position);
            Enter(HarePhase.Defeated);
        }

        /// <summary>
        /// A blow landed on it: it doesn't wait any longer, and enough of them knock it off the wall. Against three or four only whoever it is
        /// after provokes it: with somebody always striking it would never stand still.
        /// </summary>
        /// <param name="damage">Before the guard's share.</param>
        /// <param name="by">Whose blow it was; -1 if nobody knows.</param>
        public void Hurt(float damage, int by = -1)
        {
            _provoked |= _standing < 3 || by < 0 || by == TargetId;
            if (Phase == HarePhase.Perch)
            {
                _perchHurt += damage;
                if (_perchHurt >= _config.PerchTopple * Mathf.Max(1f, _standing * 0.5f))
                {
                    Reel();
                }
            }
        }

        /// <summary>
        /// The players' echoes have worn it down: it is thrown on its haunches, also off the wall. False if that can't be now: high in the air,
        /// while it changes, while it is open anyway, and just after it was.
        /// </summary>
        public bool StrainOpens()
        {
            switch (Phase)
            {
                case HarePhase.Dormant:
                case HarePhase.Rouse:
                case HarePhase.Hop:
                case HarePhase.Leap:
                case HarePhase.Dive:
                case HarePhase.Splat:
                case HarePhase.Reel:
                case HarePhase.Shed:
                case HarePhase.Defeated:
                    return false;
            }

            if (IsOpen || _sinceOpen < Recovers)
            {
                return false;
            }

            Reel(_config.StrainReel);
            return true;
        }

        /// <summary>
        /// Somebody parried its feet or fists. True if that throws it on its haunches: the slow blow does, and the last punch of a row.
        /// Anything else it goes on from.
        /// </summary>
        public bool Parried()
        {
            if (Phase == HarePhase.Haymaker)
            {
                Reel(_config.HaymakerReel);
                return true;
            }

            if (Phase == HarePhase.Box && PhaseTime >= Punches[Punches.Length - 1])
            {
                Reel();
                return true;
            }

            return false;
        }

        /// <summary>Advances by <paramref name="dt"/>; returns what resolved this tick (valid until the next call).</summary>
        public IReadOnlyList<HareEvent> Tick(float dt, IReadOnlyList<BossTarget> players)
        {
            _events.Clear();
            if (Phase == HarePhase.Dormant || Phase == HarePhase.Defeated)
            {
                PhaseTime += dt;
                Height = Mathf.MoveTowards(Height, 0f, 12f * dt);
                return _events;
            }

            _standing = BossPrey.Standing(players);
            bool stands = Phase != HarePhase.Hop && Phase != HarePhase.Leap && Phase != HarePhase.Dive && Phase != HarePhase.Box && Phase != HarePhase.Haymaker;
            Watch.Tick(dt, players, Position, stands, _config.FarDistance);
            TickStones(dt, players);
            if (!IsBare && HealthLeft <= _config.ShedAt && (Phase == HarePhase.Idle || IsOpen))
            {
                Shed();
            }

            _sinceOpen = IsOpen ? 0f : _sinceOpen + dt;
            float before = PhaseTime;
            PhaseTime += dt * Pace;
            switch (Phase)
            {
                case HarePhase.Rouse:
                    Drum(before, ThumpDrums);
                    if (Over)
                    {
                        GoIdle();
                        _hopsLeft = 0;
                    }

                    break;
                case HarePhase.Idle:
                    TickIdle(players);
                    break;
                case HarePhase.Hop:
                    Fly(_config.HopHeight);
                    if (Over && _chain.Count > 0)
                    {
                        Next(players);
                    }
                    else if (Over)
                    {
                        Enter(HarePhase.Idle, Pause);
                    }

                    break;
                case HarePhase.Tell:
                    TickTell(players);
                    break;
                case HarePhase.Leap:
                    Fly(HeightOfLeap);
                    if (Over)
                    {
                        Touchdown(players);
                    }

                    break;
                case HarePhase.BackKick:
                    if (Passes(before, KickAt))
                    {
                        _events.Add(new HareEvent(HareEventKind.Kick, Position, Behind(players)));
                    }

                    NextIfOver(players);
                    break;
                case HarePhase.Box:
                    TickBox(dt, before, players);
                    break;
                case HarePhase.Haymaker:
                    TickHaymaker(dt, before, players);
                    break;
                case HarePhase.Sweep:
                    TickSweep(players);
                    break;
                case HarePhase.Stones:
                    TickThrow(dt, before, players);
                    break;
                case HarePhase.Perch:
                    TickPerch(players);
                    break;
                case HarePhase.Dive:
                    TickDive(players);
                    break;
                case HarePhase.Reel:
                    TickReel(players);
                    break;
                case HarePhase.Shed:
                    TickShed(before, players);
                    break;
                default:
                    NextIfOver(players);
                    break;
            }

            return _events;
        }

        bool Over => PhaseTime >= PhaseLength;
        bool Passes(float before, float moment) => before < moment && PhaseTime >= moment;

        /// <summary>
        /// Its wind-ups run faster without the armour, up to the blow. What comes after keeps its time, but the longer the row was, the slower an
        /// opening goes by; slower too with three or four on their feet, so that the last of them gets there.
        /// </summary>
        float Pace
        {
            get
            {
                bool winds = Phase == HarePhase.BackKick && PhaseTime < KickAt || Phase == HarePhase.Stones && PhaseTime < StonesAt
                    || Phase == HarePhase.Box && PhaseTime < SlamAt || Phase == HarePhase.Sweep && PhaseTime < SweepEnd;
                return IsBare && winds ? _config.BarePace : IsOpen && Phase != HarePhase.Reel ? 1f / (Chain.OpenShare * (_standing > 2 ? _config.ManyOpen : 1f)) : 1f;
            }
        }

        float Pause => BossNumbers.Rest(IsBare ? _config.IdlePauseBare : _config.IdlePause);

        void Enter(HarePhase phase, float length = 0f)
        {
            Phase = phase;
            PhaseTime = 0f;
            PhaseLength = length;
            Spin = 0f;
            _struck.Clear();
        }

        // ---- What next ----------------------------------------------------------------------------------------------------

        void GoIdle()
        {
            EndRow();
            _hopsLeft = Mathf.Max(0, (IsBare ? 1 + _random.Next(2) : 1) - (_standing > 2 ? Pressure : 0));
            _provoked = false;
            TargetLocked = false;
            Enter(HarePhase.Idle, Pause);
        }

        void NextIfOver(IReadOnlyList<BossTarget> players)
        {
            if (Over)
            {
                Next(players);
            }
        }

        /// <summary>
        /// The next link of the chain. After the last it goes on with its row; when that is over it looks for its next target, unless
        /// somebody stands right behind it.
        /// </summary>
        void Next(IReadOnlyList<BossTarget> players)
        {
            Height = 0f;
            if (!IsBare && HealthLeft <= _config.ShedAt)
            {
                Shed();
            }
            else if (_chain.Count > 0)
            {
                Start(_chain.Dequeue(), players);
            }
            else if (Chain.GoesOn)
            {
                GoOn(players);
            }
            else if (Phase == HarePhase.Recover && Leaping == HareLeap.Big && Behind(players).Count > 0)
            {
                EndRow();
                Start(Step.Kick, players);
            }
            else
            {
                GoIdle();
            }
        }

        /// <summary>It wears its armour, and has done enough of its own chains since the last one; its answers don't count.</summary>
        bool HaymakerIsDue => !IsBare && _sinceHaymaker >= _config.HaymakerEvery;

        /// <summary>Its slow blow is not for somebody who is running round it: they would never even see it.</summary>
        bool SeesItComing => Mathf.Abs(Watch.CircleOf(TargetId)) < _config.CircleAngle * 0.4f;

        void TickIdle(IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, TargetId, out _) && !PickTarget(players))
            {
                EndRow();
                return;
            }

            LookAtTarget(players);
            if (Leaps == 0)
            {
                // Every fight opens with the great leap, so everyone sees it once before anything else. It stands alone.
                if (Over)
                {
                    _rowDone = true;
                    Follow(Opener, players);
                }

                return;
            }

            if (Chain.IsRunning)
            {
                if (Over)
                {
                    PressOn(players);
                }

                return;
            }

            if (PhaseTime < 0.08f || Answer(players) || !Over && !_provoked)
            {
                return;
            }

            if (_hopsLeft > 0 && !_provoked)
            {
                _hopsLeft--;
                Hop(players);
                return;
            }

            _answered = false;
            PickTarget(players);
            if (HaymakerIsDue && SeesItComing)
            {
                _sinceHaymaker = 0;
                Follow(AllItsWeight, players);
                return;
            }

            _sinceHaymaker++;
            Step[][] all = IsBare ? Bare : Armoured;
            int pick = _random.Next(all.Length);
            Follow(Name(all[pick]) == _lastChain ? all[(pick + 1) % all.Length] : all[pick], players);
        }

        /// <summary>
        /// Does something about what a player keeps doing. After an answer it does a chain of its own first, or somebody who stays
        /// close could keep it from ever leaping; only for a charged blow it always has time, though not twice running. Of three or four
        /// it looks first at whose turn it is, and an answer is their turn.
        /// </summary>
        bool Answer(IReadOnlyList<BossTarget> players)
        {
            bool many = _standing > 2;
            for (int i = 0; i < players.Count; i++)
            {
                int index = many ? (_targetCursor + i) % players.Count : i;
                BossTarget player = players[index];
                if (player.Alive && AnswerTo(player, players))
                {
                    Watch.Forget(player.Id);
                    _targetCursor = many ? index + 1 : _targetCursor;
                    return true;
                }
            }

            return false;
        }

        bool AnswerTo(BossTarget player, IReadOnlyList<BossTarget> players)
        {
            if (!player.Drinking)
            {
                _drinks.Remove(player.Id);
            }
            else if (_drinks.Add(player.Id) && _rowDice.NextDouble() < _config.DrinkAnswer)
            {
                return Try(player.Id, players, Step.Stones);
            }

            Vector3 offset = Flat(player.Position) - Position;
            float away = offset.magnitude;
            float angle = away > 0.01f ? Vector3.Angle(Facing, offset) : 0f;
            if (Watch.ChargeOf(player.Id) >= _config.ChargeTime && away < _config.ChargeNear)
            {
                _answered = false;
                return Try(player.Id, players, Step.Vault, Step.Kick);
            }

            float circle = Watch.CircleOf(player.Id);
            if (Mathf.Abs(circle) >= _config.CircleAngle)
            {
                // Its legs come round to meet them.
                _sweepWay = circle > 0f ? -1 : 1;
                return away <= _config.SweepRange - 0.2f ? Try(player.Id, players, Step.Sweep) : Try(player.Id, players, Step.Small, Step.Sweep);
            }

            if (Watch.FarOf(player.Id) >= _config.FarTime)
            {
                return Try(player.Id, players, Step.Stones);
            }

            if (away < _config.KickRange - 0.3f && angle > 180f - _config.KickHalfAngle)
            {
                return Try(player.Id, players, Step.Kick);
            }

            // Without its armour it would rather leap, unless they strike at it; and its slow blow goes before its quick ones.
            bool ready = !HaymakerIsDue && (_provoked || Over && !IsBare) && !_lastChain.EndsWith(nameof(Step.Box));
            return ready && away < _config.BoxRange + 0.4f && angle < 70f && Try(player.Id, players, Step.Box);
        }

        bool Try(int id, IReadOnlyList<BossTarget> players, params Step[] chain)
        {
            if (_answered || Name(chain) == _lastChain || Chain.IsRunning && !Fits(chain))
            {
                return false;
            }

            _answered = true;
            TargetId = id;
            Follow(chain, players);
            return true;
        }

        void Follow(Step[] chain, IReadOnlyList<BossTarget> players)
        {
            _lastChain = Name(chain);
            _chain.Clear();
            foreach (Step step in chain)
            {
                _chain.Enqueue(step);
            }

            Start(_chain.Dequeue(), players);
        }

        static string Name(Step[] chain) => string.Join(",", chain);

        void Start(Step step, IReadOnlyList<BossTarget> players)
        {
            // In a chain of leaps the players take turns.
            bool leap = step == Step.Small || step == Step.Big || step == Step.Rim;
            if (leap && Phase != HarePhase.Idle && !PickTarget(players))
            {
                _chain.Clear();
                GoIdle();
                return;
            }

            if (step == Step.Kick && Behind(players, 1.2f).Count == 0)
            {
                // Nobody there any more.
                if (Chain.GoesOn)
                {
                    GoOn(players);
                }
                else
                {
                    GoIdle();
                }

                return;
            }

            TargetLocked = false;
            Count(step);
            switch (step)
            {
                case Step.Big:
                    Crouch(HareLeap.Big, _config.TellDuration, players);
                    break;
                case Step.Small:
                    Crouch(HareLeap.Small, _config.SmallTell, players);
                    break;
                case Step.Vault:
                    Crouch(HareLeap.Vault, _config.SmallTell, players);
                    break;
                case Step.Rim:
                    Crouch(HareLeap.Rim, _config.SmallTell, players);
                    break;
                case Step.Kick:
                    Kicks++;
                    Enter(HarePhase.BackKick, Chain.GoesOn ? KickOn : KickTime);
                    break;
                case Step.Box:
                    Boxes++;
                    LookAtTarget(players);
                    Enter(HarePhase.Box, IsBare ? Chain.GoesOn ? BoxLongOn : BoxLongTime : Chain.GoesOn ? BoxOn : BoxTime);
                    break;
                case Step.Near:
                    ComeNear(players);
                    break;
                case Step.Haymaker:
                    Haymakers++;
                    LookAtTarget(players);
                    Enter(HarePhase.Haymaker, Chain.GoesOn ? HaymakerOn : HaymakerTime);
                    break;
                case Step.Sweep:
                    Sweeps++;
                    Enter(HarePhase.Sweep, Chain.GoesOn ? SweepOn : SweepTime);
                    break;
                case Step.Stones:
                    Volleys++;
                    Enter(HarePhase.Stones, Chain.GoesOn ? StonesOn : StonesTime);
                    break;
            }
        }

        // ---- Attacks in a row ---------------------------------------------------------------------------------------------

        /// <summary>In its armour people learn how it fights, unless they asked for more: rows stay short.</summary>
        int LongestRow => !IsBare && (Difficulty.Level == DifficultyLevel.AsMany || Difficulty.Level == DifficultyLevel.ForTwo) ? _config.RowInArmour : BossChain.Longest;

        /// <summary>Nothing follows any more; the next attack begins a new row.</summary>
        void EndRow()
        {
            Chain.End();
            _rowDone = false;
        }

        /// <summary>
        /// An attack begins: the next of its row, or the first of a new one. The way up to its target is none, and what a chain of its
        /// own still brings after the last attack of a row belongs to that one.
        /// </summary>
        void Count(Step step)
        {
            if (step == Step.Near)
            {
                return;
            }

            _times = step == _lastStep ? _times + 1 : 1;
            _lastStep = step;
            if (_rowDone)
            {
                return;
            }

            Chain.Attack((float)_rowDice.NextDouble());
            if (Chain.Begun >= LongestRow)
            {
                Chain.End();
            }

            _rowDone = !Chain.GoesOn;
        }

        /// <summary>The row isn't over: no rest, only a beat in which it turns to the next of them. Coming down from a leap was that beat already.</summary>
        void GoOn(IReadOnlyList<BossTarget> players)
        {
            bool landed = Phase == HarePhase.Recover;
            PickTarget(players);
            TargetLocked = false;
            Enter(HarePhase.Idle, Chain.Beat);
            if (landed)
            {
                PressOn(players);
            }
        }

        /// <summary>The next attack of the row: an answer to what somebody does, or any chain of its own that fits.</summary>
        void PressOn(IReadOnlyList<BossTarget> players)
        {
            if (Answer(players))
            {
                return;
            }

            _answered = false;
            // A great leap reaches everybody from anywhere.
            Step[] next = Opener;
            int fitting = 0;
            foreach (Step[] one in IsBare ? BareRow : ArmouredRow)
            {
                bool seen = one != AllItsWeight || SeesItComing;
                if (seen && Name(one) != _lastChain && Fits(one) && _rowDice.Next(++fitting) == 0)
                {
                    next = one;
                }
            }

            _sinceHaymaker = next == AllItsWeight ? 0 : _sinceHaymaker + 1;
            Follow(next, players);
        }

        /// <summary>No more attacks than the row still has, none a third time running, and as the last of them one that leaves it open.</summary>
        bool Fits(Step[] chain)
        {
            int left = Mathf.Min(Chain.Length, LongestRow) - Chain.Begun, times = _times;
            Step last = _lastStep;
            foreach (Step step in chain)
            {
                if (step == Step.Near)
                {
                    continue;
                }

                left--;
                times = step == last ? times + 1 : 1;
                last = step;
                if (times > 2)
                {
                    return false;
                }
            }

            return left > 0 || left == 0 && last != Step.Stones && (IsBare || last != Step.Box);
        }

        // ---- Players ------------------------------------------------------------------------------------------------------

        bool PickTarget(IReadOnlyList<BossTarget> players)
        {
            // Of three or four whoever helps somebody up comes first.
            if (BossPrey.Helps(players, out int helper))
            {
                TargetId = helper;
                return true;
            }

            // Take turns between the living players, so neither is ignored in co-op.
            for (int step = 0; step < players.Count; step++)
            {
                int index = (_targetCursor + step) % players.Count;
                if (players[index].Alive)
                {
                    TargetId = players[index].Id;
                    _targetCursor = index + 1;
                    return true;
                }
            }

            TargetId = -1;
            return false;
        }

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

        void LookAtTarget(IReadOnlyList<BossTarget> players)
        {
            if (Find(players, TargetId, out BossTarget target))
            {
                Face(Flat(target.Position) - Position);
            }
        }

        void Face(Vector3 way)
        {
            if (way.sqrMagnitude > 0.01f)
            {
                Facing = way.normalized;
            }
        }

        /// <summary>Keeps a point inside the court.</summary>
        public Vector3 ClampToCourt(Vector3 point) => _centre + Vector3.ClampMagnitude(Flat(point) - _centre, Mathf.Max(0f, _config.ArenaRadius - _config.ArenaMargin));

        /// <summary>Players within kick range inside the rear cone; the flanks and the front are safe.</summary>
        public List<int> Behind(IReadOnlyList<BossTarget> players, float more = 0f) => InCone(players, -Facing, _config.KickRange + more, _config.KickHalfAngle);

        List<int> InCone(IReadOnlyList<BossTarget> players, Vector3 way, float range, float halfAngle)
        {
            var hits = new List<int>();
            foreach (BossTarget player in players)
            {
                Vector3 offset = Flat(player.Position) - Position;
                if (player.Alive && offset.magnitude <= range && (offset.sqrMagnitude < 0.0001f || Vector3.Angle(way, offset) <= halfAngle))
                {
                    hits.Add(player.Id);
                }
            }

            return hits;
        }

        static List<int> Within(IReadOnlyList<BossTarget> players, Vector3 centre, float radius)
        {
            var hits = new List<int>();
            foreach (BossTarget player in players)
            {
                if (player.Alive && (Flat(player.Position) - centre).magnitude <= radius)
                {
                    hits.Add(player.Id);
                }
            }

            return hits;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
