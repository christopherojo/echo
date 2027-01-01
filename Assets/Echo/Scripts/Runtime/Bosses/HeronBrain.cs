using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum HeronPhase
    {
        /// <summary>It isn't there: the court lies still, and it is somewhere in the sky.</summary>
        Asleep,

        /// <summary>It comes: its shadow goes round the court once, high up, and then it dives.</summary>
        Arrive,

        /// <summary>It has landed: its wings fly open, the lanterns go out, it calls, and folds them.</summary>
        Rise,

        /// <summary>On its feet, round its target.</summary>
        Stalk,

        /// <summary>A round of strikes with its bill, at one player after the other.</summary>
        Spear,

        /// <summary>The bill comes out of the floor by itself.</summary>
        Withdraw,

        /// <summary>The bill sits fast in the floor.</summary>
        Stuck,

        /// <summary>Both wings come down on whoever stands under it.</summary>
        Buffet,
        TakeOff,

        /// <summary>Round to where its next pass begins, or to where it lands.</summary>
        Fly,

        /// <summary>Across the court, one wing low over the water.</summary>
        Skim,

        /// <summary>Its wing caught nobody in the whole flight: it has landed off balance, and slides and sways.</summary>
        Reel,
        Land,
        Folded,
    }

    public enum HeronAttack
    {
        Spear,
        Skim,
        Buffet,

        /// <summary>Every lantern is out: it strikes from the dark, several times running.</summary>
        Dark,
    }

    public enum HeronBlow
    {
        Spear,
        Wing,
        Buffet,

        /// <summary>Its echo did it, where the bill was before.</summary>
        Repeat,
    }

    public readonly struct HeronHit
    {
        public readonly int Id;
        public readonly HeronBlow Blow;
        public readonly Vector2 Push;

        public HeronHit(int id, HeronBlow blow, Vector2 push)
        {
            Id = id;
            Blow = blow;
            Push = push;
        }
    }

    public enum HeronEventKind
    {
        /// <summary>Its bill met the floor there.</summary>
        Struck,

        /// <summary>Somebody parried that, or left it to the last moment. Index: how often this round.</summary>
        Answered,

        /// <summary>The bill sits fast.</summary>
        Stuck,
        Buffeted,
        LeftGround,

        /// <summary>It is down over the court with one wing at the water.</summary>
        WingDown,

        /// <summary>Its wing put out that lantern (index).</summary>
        PutOut,

        /// <summary>A spark of its crown lit that lantern again (index).</summary>
        Rekindled,
        Touched,

        /// <summary>Its echo struck there.</summary>
        Repeated,

        /// <summary>It draws back for its next strike. Index: which of the round.</summary>
        Draws,

        /// <summary>Its echo draws back to strike there.</summary>
        Stirred,

        /// <summary>It lands off balance.</summary>
        Stumbles,

        /// <summary>A planted echo shines there, and its next strike goes to that; and then it has struck it.</summary>
        Lured,
        Fooled,

        /// <summary>As it comes: it dives, it is down in the water, and it calls.</summary>
        Dives,
        Alighted,
        Called,

        /// <summary>It has lost enough for one opening, and tears its bill out of the floor.</summary>
        Tears,
    }

    public readonly struct HeronEvent
    {
        public readonly HeronEventKind Kind;
        public readonly Vector2 At;
        public readonly int Index;

        public HeronEvent(HeronEventKind kind, Vector2 at, int index = 0)
        {
            Kind = kind;
            At = at;
            Index = index;
        }
    }

    /// <summary>Where its bill will strike: the water trembles there, seen only while it can't be seen itself.</summary>
    public sealed class HeronMark
    {
        /// <summary>Whom it follows.</summary>
        public int Target;
        public Vector2 At;

        /// <summary>Seconds until the strike, and how many there were at first.</summary>
        public float Left, Whole;

        /// <summary>It stands still now.</summary>
        public bool Locked;

        /// <summary>Whoever it was meant for was there when it stopped.</summary>
        public bool Close;

        /// <summary>It follows the light of a planted echo, and nobody.</summary>
        public bool Bait;
    }

    /// <summary>A strike of its echo: where the bill comes down, where the echo stands for it, and which way it looks.</summary>
    public sealed class HeronRepeat
    {
        public Vector2 At, Stand;
        public float Heading;

        /// <summary>Seconds until the strike, and how many there were at first.</summary>
        public float Left, Whole;
    }

    /// <summary>
    /// The Lantern Heron's timing, movement and decisions, engine-free. It aims its bill at a player, and there it comes down: whoever
    /// runs is left alone, but only whoever stands and answers it, the last strike of a round above all, makes the bill sit fast in the
    /// floor. Its wing puts out the court's lanterns, one pass after another, and no parry holds it: over it, or out of its way. If it
    /// catches nobody, it lands off balance. With none left it strikes from the dark, until its bill has been
    /// held once or the lanterns catch again by themselves. Later its echo strikes too, but never where light lies. In the dark a
    /// player's planted echo is a light: it strikes at that, and sticks.
    /// Often it strings several attacks together before it rests (N351). Until the last of them only a parry holds its bill, and it lands
    /// on both feet. What it does in the dark stands alone.
    /// With three or four who stand nobody looks on: later its echo goes for another of them while its bill goes for one, and for whoever
    /// is at its head while that sits fast. Whoever brings the party's lantern there guards them.
    /// With enough of the players' echoes on it its legs give way: its bill falls into the floor by itself and sits fast (N427).
    /// </summary>
    public sealed class HeronBrain
    {
        // From the clips of Art/Blender/Claude/LanternHeron (30 frames a second).
        public const float RiseTime = 90 / 30f, WithdrawTime = 14 / 30f, BuffetTime = 38 / 30f, TakeOffTime = 28 / 30f, LandTime = 28 / 30f;
        const float BuffetAt = 18 / 30f, LiftsAt = 17 / 30f, TouchesAt = 13 / 30f;

        /// <summary>In the middle of a row it doesn't fold its wings at leisure: after its blow, or its feet's touch, it only takes so long (s).</summary>
        const float Hurries = 0.3f;

        /// <summary>In a row its wings are for whoever is so much inside their reach (m).</summary>
        const float WellUnder = 1f;

        /// <summary>The bill is still on its way out for this long at the end (s).</summary>
        const float Freeing = 0.45f;

        /// <summary>The ring its wings beat out of the water runs outward for so long (s) and bites so far behind its crest (m), and a player is so wide from their middle (m).</summary>
        public const float GustTime = 0.3f;
        const float GustDeep = 0.4f, BodyHalf = 0.3f;

        /// <summary>When its legs give way its bill is in the floor after so long, so far inside the court (s, m). Once it is up again it stands at least so long (s).</summary>
        const float FallsFor = 0.4f, FallsInside = 2f, Recovers = 1.2f;

        /// <summary>A blow leaves it so little over the mark where its next part begins that it has passed it (share).</summary>
        const float Hair = 0.001f;

        static readonly HeronAttack[] Order = { HeronAttack.Spear, HeronAttack.Skim, HeronAttack.Spear, HeronAttack.Spear, HeronAttack.Skim };

        /// <summary>So far away an echo's light may be for each second more that it draws back (m/s).</summary>
        const float HopSpeed = 45f;

        /// <summary>A pass begins and ends this far outside the court, and it is down after this far (m).</summary>
        const float Beyond = 4f, Descent = 6f;

        /// <summary>Half the depth of its wing (m), and how high its wing still bites (m).</summary>
        const float WingDeep = 1.05f, Low = 0.8f;
        const int Headings = 16, Samples = 24;

        /// <summary>Its wings fly open as it wakes, and then the lanterns go out one after the other (s).</summary>
        public const float WakesAt = 44 / 30f;
        const float WakeEvery = 0.25f;

        /// <summary>It has landed on its feet already: from here on it only draws itself up and opens its wings (s into that clip).</summary>
        public const float OpensFrom = 32 / 30f;

        /// <summary>Round the court it keeps this far from the middle, and it comes in from out there (m).</summary>
        const float CirclesAt = 8.5f, ComesFrom = 26f;

        readonly HeronConfig _config;
        readonly RamCourt _court;
        readonly Vector2[] _lanterns;
        readonly bool[] _burning;
        readonly List<HeronHit> _hits = new List<HeronHit>();
        readonly List<HeronEvent> _events = new List<HeronEvent>();

        /// <summary>What parries set off between two ticks.</summary>
        readonly List<HeronEvent> _between = new List<HeronEvent>();
        readonly List<HeronMark> _marks = new List<HeronMark>();
        readonly List<HeronRepeat> _repeats = new List<HeronRepeat>();
        readonly HashSet<int> _struck = new HashSet<int>();
        readonly int[] _attacks = new int[System.Enum.GetValues(typeof(HeronAttack)).Length];

        int _targetId = -1;
        int _cursor;
        int _step;
        int _circling = 1;

        /// <summary>From which side of whoever it strikes at the next echo comes. And who had the last one because they were helping somebody up (-1: nobody).</summary>
        int _echoSide = 1;
        int _helped = -1;
        int _passes;
        float _speed;

        /// <summary>What it puts up with: somebody under it (s), and blows on its stilts.</summary>
        readonly BossPatience _under = new BossPatience(), _temper = new BossPatience();
        float _since;
        float _sinceWater;
        bool _buffeted;
        bool _answered;
        bool _lands;
        bool _down;

        /// <summary>So many its wing has caught in this flight.</summary>
        int _caught;
        float _dark;
        int _returns;
        float _returnIn;
        Vector2 _lampAt;
        float _lampReach;
        readonly EchoBait _bait = new EchoBait();
        bool _fooled;

        /// <summary>Echoes have brought it down: this strike is only its fall. It tears itself loose. What was left of its health as it opened, and how long ago it was open last (s).</summary>
        bool _falls, _torn;
        float _openedAt = 1f, _sinceOpen;

        /// <summary>Who has a flask at their lips and has been thought about, and whom it wants for it (-1: nobody).</summary>
        readonly HashSet<int> _drinks = new HashSet<int>();
        int _drinker = -1;

        /// <summary>No circling, and no show once it is down. And so many lanterns still have to go out for it.</summary>
        bool _brief;
        int _toBlow;

        /// <summary>How many really play, and how long the wind-up of this strike was as it began (s).</summary>
        int _here = 1;
        float _tell;

        /// <summary>So many of them stand, and at whom its echo struck how long ago. And whom it might strike at now, for a moment's use.</summary>
        int _standing;
        readonly BossPrey _prey = new BossPrey();
        readonly List<BossTarget> _free = new List<BossTarget>();

        /// <summary>For its rows. And which part of the fight it is in, what it did last, and so many times running in this row.</summary>
        readonly System.Random _dice;
        int _stage;
        HeronAttack _last;
        int _alike;

        // The way it flies: from a, leaving along u, to b, arriving along v.
        Vector2 _a, _u, _b, _v;
        float _length;
        float _flown;
        Vector2 _passWay;

        /// <param name="seed">What it draws its rows from.</param>
        public HeronBrain(HeronConfig config, RamCourt court, IReadOnlyList<Vector2> lanterns, int seed = 1)
        {
            _config = config;
            _dice = new System.Random(seed);
            _court = court;
            _lanterns = new Vector2[lanterns.Count];
            _burning = new bool[lanterns.Count];
            for (int i = 0; i < lanterns.Count; i++)
            {
                _lanterns[i] = lanterns[i];
            }

            Reset();
        }

        /// <summary>How many attacks follow one another before it rests. The owner sets it as the fight begins.</summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>Another attack of its row follows at once. None does with every lantern out: that is for the dark.</summary>
        bool GoesOn => Chain.GoesOn && (Burning > 0 || _lanterns.Length == 0);

        public HeronPhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>The middle of its body (x, z), and how high its feet are over the floor.</summary>
        public Vector2 Position { get; private set; }
        public float Height { get; private set; }

        /// <summary>Degrees; 0 looks north, 90 east.</summary>
        public float Heading { get; private set; }
        public Vector2 Forward => Way(Heading);
        public float Speed => _speed;
        public HeronAttack Attack { get; private set; }
        public int TargetId => _targetId;

        /// <summary>Set by the owner from what is left of its health.</summary>
        public float HealthLeft { get; set; }

        /// <summary>
        /// Set by the owner as the fight begins: it is a fight for two. That may be so for one alone, too: whatever asks for a second pair
        /// of hands looks at who is really there.
        /// </summary>
        public bool Together { get; set; }
        public IReadOnlyList<HeronEvent> Events => _events;
        public int Attacks(HeronAttack kind) => _attacks[(int)kind];

        /// <summary>The strikes still to come in this round, the next one first.</summary>
        public IReadOnlyList<HeronMark> Marks => _marks;
        public IReadOnlyList<HeronRepeat> Repeats => _repeats;

        /// <summary>Which strike of the round this is, how long since it began to draw back for it, and since the last one fell (-1: none yet).</summary>
        public int Strike { get; private set; }
        public float StrikeTime { get; private set; }
        public float SinceStrike => _since;

        /// <summary>How long the wind-up it is in now takes at its usual speed (s); 0 while it winds up for nothing.</summary>
        public float Tell => Phase == HeronPhase.Spear && _since < 0f && !_falls ? _tell : Phase == HeronPhase.Buffet && PhaseTime < BuffetAt ? BuffetAt : 0f;

        /// <summary>The last strike was parried: its head flies up.</summary>
        public bool Recoils { get; private set; }

        /// <summary>Answers this round, and how many hold its bill.</summary>
        public int Answers { get; private set; }
        public int AnswersNeeded { get; private set; } = 1;

        /// <summary>How long its bill sits fast this time, and how often it has done so for long.</summary>
        public float StuckFor { get; private set; }
        public int Catches { get; private set; }

        /// <summary>How long it takes to find its feet this time.</summary>
        public float ReelFor { get; private set; }

        /// <summary>Where a planted echo of the players shines now, set by the owner before each step; null: nowhere.</summary>
        public Vector2? EchoLight { get; set; }

        /// <summary>How often it has struck at one instead of a player.</summary>
        public int Lures => _bait.Taken;

        /// <summary>The wing that is low: 1 its right, -1 its left.</summary>
        public int LowWing { get; private set; } = 1;

        /// <summary>It turns so fast in the air (degrees a second, to its right).</summary>
        public float Banks { get; private set; }

        /// <summary>Its bill sits fast: every blow counts.</summary>
        public bool IsOpen => Phase == HeronPhase.Stuck && !_torn && PhaseTime < StuckFor - Freeing;

        /// <summary>
        /// So much of a blow its health takes now, in shares of the whole: no part of the fight is skipped, and one opening costs only so much.
        /// </summary>
        public float Bears(float share)
        {
            float least = _stage < _config.Stages.Length ? _config.Stages[_stage] - Hair : 0f;
            if (Phase == HeronPhase.Stuck)
            {
                least = Mathf.Max(least, _openedAt - _config.OpenMost);
            }

            return Mathf.Clamp(HealthLeft - least, 0f, share);
        }

        /// <summary>It is on its way down, or has just landed: nothing strikes it, and it strikes nobody.</summary>
        public bool Arrives { get; private set; }

        /// <summary>While it comes: 0 until it dives, 1 as it is over the court.</summary>
        public float Dive => Phase != HeronPhase.Arrive ? 0f : Mathf.Clamp01((PhaseTime - _config.ArriveCircle) / Mathf.Max(0.01f, _config.ArriveDive));

        /// <summary>It is up, and can be struck.</summary>
        public bool IsThere => !Arrives && Phase != HeronPhase.Asleep && Phase != HeronPhase.Folded;
        public bool IsFlying => Phase == HeronPhase.Fly || Phase == HeronPhase.Skim || Height > 0.4f;

        /// <summary>How many of <see cref="HeronConfig.Stages"/> are behind it.</summary>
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

        public int Burning
        {
            get
            {
                int count = 0;
                foreach (bool burns in _burning)
                {
                    count += burns ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>With every lantern out: how near they are to catching again by themselves (0 to 1).</summary>
        public float Returning => _returns > 0 ? 1f : Mathf.Clamp01(_dark / DarkLasts);
        float DarkLasts => Mathf.Max(0.01f, Together && _here > 1 ? _config.DarkLasts : _config.DarkLastsAlone);

        static Vector2 Way(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        static float Toward(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        static Vector2 Right(Vector2 way) => new Vector2(way.y, -way.x);

        // ---- The owner's calls ----------------------------------------------------------------------------------------------

        /// <summary>Gone again, and everything as before the fight.</summary>
        public void Reset()
        {
            _events.Clear();
            _between.Clear();
            _hits.Clear();
            _struck.Clear();
            _marks.Clear();
            _repeats.Clear();
            System.Array.Clear(_attacks, 0, _attacks.Length);
            System.Array.Fill(_burning, true);
            Position = _court.Middle;
            Heading = 180f;
            HealthLeft = 1f;
            Height = Banks = 0f;
            Answers = Catches = Strike = 0;
            Recoils = _buffeted = _answered = _lands = _down = Arrives = _brief = false;
            _toBlow = _caught = 0;
            _targetId = -1;
            _cursor = _step = _passes = 0;
            _speed = 0f;
            _under.Clear();
            _temper.Clear();
            _prey.Clear();
            _dark = _returnIn = _lampReach = 0f;
            _returns = 0;
            _since = -1f;
            _passWay = Vector2.zero;
            _bait.Reset();
            _fooled = _falls = _torn = false;
            _openedAt = 1f;
            _sinceOpen = Recovers;
            _drinks.Clear();
            _drinker = -1;
            EchoLight = null;
            ReelFor = _config.ReelTime;
            _stage = _alike = 0;
            Chain.End();
            Enter(HeronPhase.Asleep);
        }

        /// <summary>It comes down out of the sky.</summary>
        /// <param name="brief">They have seen it before: straight down, and the fight is on.</param>
        public void Begin(bool brief = false)
        {
            if (Phase != HeronPhase.Asleep)
            {
                return;
            }

            Enter(HeronPhase.Arrive);
            Arrives = true;
            _brief = brief;
            _toBlow = _config.WakeBlows;
            Height = _config.ArriveHigh;
            Position = _court.Middle + Way(0f) * (brief ? CirclesAt : ComesFrom);
            if (brief)
            {
                StartDive();
            }
        }

        /// <summary>Somebody has seen enough: whatever is left of its entrance is cut short.</summary>
        public void Hurry()
        {
            if (!Arrives || _brief)
            {
                return;
            }

            _brief = true;
            if (Phase == HeronPhase.Arrive && Dive <= 0f)
            {
                StartDive();
            }
        }

        void StartDive()
        {
            PhaseTime = Mathf.Max(PhaseTime, _config.ArriveCircle);
            _a = Position;
            _between.Add(new HeronEvent(HeronEventKind.Dives, _court.Middle));
        }

        /// <summary>Its health is gone.</summary>
        public void Fold()
        {
            _marks.Clear();
            _repeats.Clear();
            _speed = Height = Banks = 0f;
            Position = _court.Inside(Position, _config.EdgeKeep + 3f);
            Arrives = _falls = _torn = false;
            Chain.End();
            Enter(HeronPhase.Folded);
        }

        /// <summary>
        /// The players' echoes have worn it down: whatever it was at on its feet, its legs give way and its bill falls into the floor, where
        /// it sits fast. False if that can't be now: in the air, while its bill is stuck or on its way out, and just after it was.
        /// </summary>
        public bool StrainOpens()
        {
            bool beats = Phase == HeronPhase.Buffet && (PhaseTime < BuffetAt || PhaseTime > BuffetAt + GustTime);
            if (Arrives || _falls || _sinceOpen < Recovers || Phase != HeronPhase.Stalk && Phase != HeronPhase.Spear && !beats)
            {
                return false;
            }

            Chain.End();
            _falls = true;
            if (Phase == HeronPhase.Spear)
            {
                // The strike it is in is its last: the bill comes down at once, or is down already.
                _marks.RemoveRange(_since < 0f ? 1 : 0, _marks.Count - (_since < 0f ? 1 : 0));
                foreach (HeronMark mark in _marks)
                {
                    mark.Locked = true;
                    mark.Left = Mathf.Min(mark.Left, FallsFor);
                }

                return true;
            }

            _marks.Clear();
            _marks.Add(new HeronMark { Target = -1, At = _court.Inside(Position + Forward * _config.Reach, FallsInside), Left = FallsFor, Whole = FallsFor, Locked = true });
            Answers = Strike = 0;
            StrikeTime = _speed = 0f;
            _since = -1f;
            Recoils = _fooled = false;
            Enter(HeronPhase.Spear);
            return true;
        }

        /// <summary>One of the players' echoes has broken its echo: that strike never comes.</summary>
        public void Broken(HeronRepeat echo) => _repeats.Remove(echo);

        /// <summary>Whether that lantern burns: players light them again.</summary>
        public void Lit(int lantern, bool burns) => _burning[lantern] = burns;

        /// <summary>Where the party's own lantern is, and how far round it the water keeps quiet (m; 0: it is out).</summary>
        public void Carried(Vector2 at, float reach)
        {
            _lampAt = at;
            _lampReach = reach;
        }

        /// <summary>The light of a lantern lies there, one of the court's or the party's own. With all of the court's burning it lies everywhere.</summary>
        public bool IsLit(Vector2 at)
        {
            if ((_lampAt - at).magnitude < _lampReach || Burning == _lanterns.Length)
            {
                return true;
            }

            for (int i = 0; i < _lanterns.Length; i++)
            {
                if (_burning[i] && (_lanterns[i] - at).magnitude < _config.LampReach)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The share of a blow's damage that counts: 0 if it only rings.</summary>
        /// <param name="fromAbove">A smash from the air: it glances off its stilts.</param>
        public float Share(bool fromAbove) => !IsThere || IsFlying ? 0f : IsOpen ? _config.StuckShare : fromAbove ? 0f : Phase == HeronPhase.Reel ? _config.ReelShare : _config.LegShare;

        /// <summary>It lost so much health. On its feet, it puts up with only so much; with three or more who stand, with so much from each.</summary>
        /// <param name="by">Whose blow it was; -1 if nobody knows.</param>
        public void Hurt(float damage, int by = -1)
        {
            if (Phase == HeronPhase.Stalk)
            {
                _temper.Add(by, damage);
            }
        }

        /// <summary>Somebody parried its bill, or rolled through under it.</summary>
        public void Answer(bool parried)
        {
            if (Phase == HeronPhase.Spear && _since >= 0f && _since < _config.SpearHold && !_answered)
            {
                _answered = true;
                Recoils = parried;
                Answers++;
                _between.Add(new HeronEvent(HeronEventKind.Answered, Position + Forward * _config.Reach, Answers));
            }
        }

        /// <summary>How soon its low wing reaches a player there, also while it still flies to where the pass begins; -1 for not at all.</summary>
        public float TimeToWing(Vector3 player)
        {
            bool comes = Phase == HeronPhase.Fly && !_lands;
            if (Phase != HeronPhase.Skim && !comes || player.y - Floor >= _config.WingHeight)
            {
                return -1f;
            }

            Vector2 off = Flat(player) - _b;
            float left = (Vector2.Dot(off, _passWay) - WingDeep - (comes ? 0f : _flown)) / Mathf.Max(0.1f, _config.SkimSpeed)
                         + (comes ? (1f - _flown) * Mathf.Max(1f, _length) / Mathf.Max(0.1f, _config.FlySpeed) : 0f);
            return left > 0f && UnderWing(Vector2.Dot(off, Right(_passWay)) * LowWing) ? left : -1f;
        }

        /// <summary>How soon what both its wings beat out of the water is at a player near its feet; -1 for not at all.</summary>
        public float TimeToBuffet(Vector3 player)
        {
            float far = (Flat(player) - Position).magnitude - BodyHalf;
            if (Phase != HeronPhase.Buffet || far > _config.BuffetReach + 0.5f)
            {
                return -1f;
            }

            float left = BuffetAt + GustTime * (1f - Mathf.Sqrt(1f - Mathf.InverseLerp(1f, _config.BuffetReach, far))) - PhaseTime;
            return left > 0f ? left : -1f;
        }

        /// <summary>How far out that ring is so long after they came down (m).</summary>
        public float GustReach(float since)
        {
            float left = 1f - Mathf.Clamp01(since / GustTime);
            return Mathf.Lerp(1f, _config.BuffetReach, 1f - left * left);
        }

        /// <summary>How soon its bill reaches a player there; -1 for not at all.</summary>
        public float TimeToBlow(Vector3 player) =>
            Phase == HeronPhase.Spear && !_falls && _marks.Count > 0 && _marks[0].Left > 0f && (Flat(player) - _marks[0].At).magnitude < _config.SpearRadius + 0.3f ? _marks[0].Left : -1f;

        // ---- Time -----------------------------------------------------------------------------------------------------------

        /// <summary>Advances it. Returns whom it caught; <see cref="Events"/> says what else happened (both until the next call).</summary>
        public IReadOnlyList<HeronHit> Tick(float dt, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _events.Clear();
            _events.AddRange(_between);
            _between.Clear();
            PhaseTime += dt;
            _here = players.Count;
            _standing = _under.Standing = _temper.Standing = BossPrey.Standing(players);
            if (Phase == HeronPhase.Asleep || Phase == HeronPhase.Folded || dt <= 0f)
            {
                return _hits;
            }

            _sinceOpen = Phase == HeronPhase.Stuck ? 0f : _sinceOpen + dt;
            if (Stage != _stage && Phase != HeronPhase.Stuck)
            {
                // A new part of the fight: the row it was in is over, and if it was between two attacks of it, it rests now.
                _stage = Stage;
                bool between = Chain.IsRunning && Phase == HeronPhase.Stalk;
                Chain.End();
                if (between)
                {
                    Stalk(players);
                }
            }

            Watch(dt, players);
            MindTheFlasks(players);
            TickDark(dt);
            MindTheEcho(dt, players);
            TickRepeats(dt, players);
            Rain(dt, players);
            switch (Phase)
            {
                case HeronPhase.Arrive:
                    TickArrive(dt);
                    break;
                case HeronPhase.Rise:
                    if (Passed(WakesAt, dt))
                    {
                        _events.Add(new HeronEvent(HeronEventKind.Called, Position));
                    }

                    if (PhaseTime >= WakesAt + WakeEvery * (_config.WakeBlows - _toBlow))
                    {
                        BlowOne();
                    }

                    if (PhaseTime >= RiseTime || _brief)
                    {
                        Settle(players);
                    }

                    break;
                case HeronPhase.Stalk:
                    TickStalk(dt, players);
                    break;
                case HeronPhase.Spear:
                    TickSpear(dt, players);
                    break;
                case HeronPhase.Withdraw:
                    if (PhaseTime >= WithdrawTime)
                    {
                        Stalk(players);
                    }

                    break;
                case HeronPhase.Stuck:
                    if (!_torn && PhaseTime < StuckFor - _config.FreedWarning && (Stage != _stage || HealthLeft < _openedAt - _config.OpenMost + Hair))
                    {
                        // Enough for one opening.
                        _torn = true;
                        StuckFor = PhaseTime + _config.FreedWarning;
                        _events.Add(new HeronEvent(HeronEventKind.Tears, Position + Forward * _config.Reach));
                    }

                    if (Stage >= 1 && Passed(StuckFor - _config.FreedWarning, dt))
                    {
                        // As it comes free, its echo strikes there once more.
                        Stir(Position + Forward * _config.Reach, _config.FreedWarning, Heading);
                    }

                    if (PhaseTime >= StuckFor)
                    {
                        Stalk(players);
                    }

                    break;
                case HeronPhase.Buffet:
                    TickBuffet(dt, players);
                    break;
                case HeronPhase.TakeOff:
                    TickTakeOff(dt, players);
                    break;
                case HeronPhase.Fly:
                    TickFly(dt, players);
                    break;
                case HeronPhase.Skim:
                    TickSkim(dt, players);
                    break;
                case HeronPhase.Reel:
                    TickReel(dt, players);
                    break;
                case HeronPhase.Land:
                    Height = _config.FlyHeight * Mathf.Clamp01(1f - PhaseTime / TouchesAt);
                    if (Passed(TouchesAt, dt))
                    {
                        _events.Add(new HeronEvent(Arrives ? HeronEventKind.Alighted : HeronEventKind.Touched, Position));
                        if (!Arrives && _caught <= Spare && !GoesOn)
                        {
                            Height = 0f;
                            ReelFor = _config.ReelTime * Chain.OpenShare;
                            _events.Add(new HeronEvent(HeronEventKind.Stumbles, Position));
                            Enter(HeronPhase.Reel);
                            break;
                        }
                    }

                    if (PhaseTime >= (GoesOn ? TouchesAt + Hurries : LandTime))
                    {
                        if (Arrives && !_brief)
                        {
                            Enter(HeronPhase.Rise);
                            PhaseTime = OpensFrom;
                        }
                        else
                        {
                            Settle(players);
                        }
                    }

                    break;
            }

            return _hits;
        }

        bool Passed(float at, float dt) => PhaseTime >= at && PhaseTime - dt < at;

        void Enter(HeronPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }

        /// <summary>Once round, so high that only its shadow is seen, and then down to the middle.</summary>
        void TickArrive(float dt)
        {
            float round = Mathf.Max(0.01f, _config.ArriveCircle);
            if (PhaseTime < round)
            {
                float u = PhaseTime / round;
                Vector2 was = Position;
                Position = _court.Middle + Way(360f * u) * Mathf.Lerp(ComesFrom, CirclesAt, Mathf.SmoothStep(0f, 1f, u * 3.5f));
                Heading = Toward(Position - was);
                return;
            }

            if (PhaseTime - dt < round && !_brief)
            {
                StartDive();
            }

            float dive = Dive;
            Turn(_court.Middle - _a, 420f, dt);
            Position = Vector2.Lerp(_a, _court.Middle, Mathf.SmoothStep(0f, 1f, dive));
            Height = Mathf.Lerp(_config.ArriveHigh, _config.FlyHeight, Mathf.Sin(dive * Mathf.PI * 0.5f));
            if (dive >= 1f)
            {
                Enter(HeronPhase.Land);
            }
        }

        /// <summary>It has come: whatever lanterns it still wanted out go out, and the fight is on.</summary>
        void Settle(IReadOnlyList<BossTarget> players)
        {
            while (_toBlow > 0)
            {
                BlowOne();
            }

            Arrives = false;
            Stalk(players);
        }

        void BlowOne()
        {
            int lantern = _toBlow > 0 ? System.Array.LastIndexOf(_burning, true) : -1;
            _toBlow = Mathf.Max(0, _toBlow - 1);
            if (lantern >= 0)
            {
                Blow(lantern);
            }
        }

        /// <summary>With three or more who stand so many of them may fail, where one of two may not.</summary>
        int Spare => _standing > 2 ? _config.SpareMany : 0;

        /// <summary>For how long somebody has stayed under it.</summary>
        void Watch(float dt, IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                _under.See(player.Id, player.Alive && (Flat(player.Position) - Position).magnitude < _config.UnderRange);
            }

            _under.Tick(dt, Phase == HeronPhase.Stalk);
        }

        /// <summary>Whoever puts a flask to their lips may have its bill come for them, as soon as it is free to. Once they are done it is forgotten.</summary>
        void MindTheFlasks(IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                if (!player.Alive || !player.Drinking)
                {
                    _drinks.Remove(player.Id);
                    _drinker = _drinker == player.Id ? -1 : _drinker;
                }
                else if (_drinks.Add(player.Id) && _dice.NextDouble() < _config.DrinkAnswer)
                {
                    _drinker = player.Id;
                }
            }
        }

        /// <summary>
        /// In the dark the light of a planted echo is all it sees: the next strike it can still turn goes there, and then the round is over.
        /// </summary>
        void MindTheEcho(float dt, IReadOnlyList<BossTarget> players)
        {
            _bait.Tick(dt);
            if (Attack != HeronAttack.Dark || Burning > 0 || !_bait.Tempts || !EchoLight.HasValue)
            {
                return;
            }

            if (Phase == HeronPhase.Stalk && Find(players, _targetId, out _))
            {
                _speed = 0f;
                Commence(HeronAttack.Dark);
                Spear(players);
            }

            int next = Phase == HeronPhase.Spear ? _marks.FindIndex(mark => !mark.Locked) : -1;
            if (next < 0)
            {
                return;
            }

            _bait.Take(_config.BaitRest, _config.BaitRestMore);
            _marks.RemoveRange(next + 1, _marks.Count - next - 1);
            HeronMark at = _marks[next];
            at.Bait = true;
            at.Target = -1;
            at.At = InCourt(EchoLight.Value);
            float far = (at.At - Position - Forward * _config.Reach).magnitude;
            at.Left = Mathf.Max(at.Left, _config.BaitWindup + far / HopSpeed);
            at.Whole = Mathf.Max(at.Whole, at.Left);
            _events.Add(new HeronEvent(HeronEventKind.Lured, at.At));
        }

        /// <summary>The lanterns don't stay out: after a while they catch again, one after the other.</summary>
        void TickDark(float dt)
        {
            if (_returns > 0)
            {
                _returnIn -= dt;
                if (_returnIn <= 0f)
                {
                    _returns--;
                    _returnIn = _config.ReturnEvery;
                    Kindle(System.Array.IndexOf(_burning, false));
                }

                return;
            }

            _dark = Burning == 0 && _lanterns.Length > 0 && !Arrives ? _dark + dt : 0f;
            if (_dark >= DarkLasts)
            {
                _dark = _returnIn = 0f;
                _returns = _lanterns.Length;
            }
        }

        void Kindle(int lantern)
        {
            if (lantern >= 0)
            {
                _burning[lantern] = true;
                _dark = 0f;
                _events.Add(new HeronEvent(HeronEventKind.Rekindled, _lanterns[lantern], lantern));
            }
        }

        void Blow(int lantern)
        {
            _burning[lantern] = false;
            _events.Add(new HeronEvent(HeronEventKind.PutOut, _lanterns[lantern], lantern));
        }

        /// <summary>Its echo draws back for a strike there. Where light lies there is none.</summary>
        void Stir(Vector2 at, float left, float heading)
        {
            if (!IsLit(at))
            {
                _repeats.Add(new HeronRepeat { At = at, Stand = at - Way(heading) * _config.Reach, Heading = heading, Left = left, Whole = left });
                _events.Add(new HeronEvent(HeronEventKind.Stirred, at));
            }
        }

        void TickRepeats(float dt, IReadOnlyList<BossTarget> players)
        {
            for (int i = _repeats.Count - 1; i >= 0; i--)
            {
                HeronRepeat repeat = _repeats[i];
                if (IsLit(repeat.At))
                {
                    // Somebody has brought light: it is gone.
                    _repeats.RemoveAt(i);
                    continue;
                }

                repeat.Left -= dt;
                if (repeat.Left > 0f)
                {
                    continue;
                }

                _repeats.RemoveAt(i);
                _events.Add(new HeronEvent(HeronEventKind.Repeated, repeat.At));
                foreach (BossTarget player in players)
                {
                    Vector2 off = Flat(player.Position) - repeat.At;
                    if (player.Alive && off.magnitude < _config.RepeatRadius && player.Position.y - Floor < _config.RepeatHeight)
                    {
                        _hits.Add(new HeronHit(player.Id, HeronBlow.Repeat, off.sqrMagnitude > 0.01f ? off.normalized : Forward));
                    }
                }
            }
        }

        /// <summary>
        /// Its echo strikes where they stand: after its first stage at everybody while it is in the air, and always at whoever is left
        /// while their partner is down. Of three or four who are left only at as many as are down, in turn. With three or more it also strikes
        /// at one after the other while its bill sits fast, after its first stage. Light keeps it off.
        /// </summary>
        void Rain(float dt, IReadOnlyList<BossTarget> players)
        {
            int fallen = players.Count - _standing;
            bool flies = Stage >= 1 && (Phase == HeronPhase.Fly || Phase == HeronPhase.Skim), hunts = _standing > 0 && fallen > 0 && !Arrives;
            bool harries = Stage >= 1 && _standing > 2 && Phase == HeronPhase.Stuck && PhaseTime < StuckFor - _config.FreedWarning;
            if (!hunts && !flies && !harries)
            {
                return;
            }

            _sinceWater += dt;
            if (_sinceWater < _config.WaterEvery)
            {
                return;
            }

            _sinceWater = 0f;
            int at = flies ? _standing : Mathf.Min(_standing, Mathf.Max(1, fallen));
            if (at == _standing)
            {
                foreach (BossTarget player in players)
                {
                    if (player.Alive)
                    {
                        StirAt(player);
                    }
                }

                return;
            }

            // Whoever helps somebody up has it after them first, as the one who is left of two has; then whoever was left alone longest.
            _free.Clear();
            _free.AddRange(players);
            if (BossPrey.Helps(players, out int helper) && helper != _helped && Find(players, helper, out BossTarget helps))
            {
                at--;
                _helped = helper;
                StirAt(helps);
            }
            else
            {
                _helped = -1;
            }

            Vector2 from = Phase == HeronPhase.Stuck ? Position + Forward * _config.Reach : Position;
            for (; at > 0 && _prey.LeftAlone(_free, from, out BossTarget next); at--)
            {
                StirAt(next);
            }
        }

        /// <summary>Its echo comes at them from one side or the other, and they are the last it would go for next.</summary>
        void StirAt(in BossTarget player)
        {
            int id = player.Id;
            Vector2 at = InCourt(Flat(player.Position)), out_ = at - _court.Middle;
            _echoSide = -_echoSide;
            _prey.Had(id);
            _free.RemoveAll(one => one.Id == id);
            Stir(at, _config.RepeatDelay, Toward(at, (out_.magnitude > 2f ? Toward(out_) : Heading) + 30f * _echoSide));
        }

        /// <summary>
        /// With three or more, all of them standing: at every other strike of its bill its echo goes for somebody else, for whom neither this
        /// strike nor the next one is meant. After its first stage, and never where light lies.
        /// </summary>
        void StirBeside(IReadOnlyList<BossTarget> players)
        {
            if (Stage < 1 || _standing < 3 || _standing < players.Count || Strike % 2 != 0 || _marks[0].Bait || _repeats.Count >= HeronEchoes.Most)
            {
                return;
            }

            _free.Clear();
            foreach (BossTarget player in players)
            {
                if (player.Id != _marks[0].Target && (_marks.Count < 2 || player.Id != _marks[1].Target))
                {
                    _free.Add(player);
                }
            }

            if (_prey.LeftAlone(_free, Position, out BossTarget other))
            {
                StirAt(other);
            }
        }

        /// <summary>The height of the court's floor, set by the owner.</summary>
        public float Floor { get; set; }

        bool Find(IReadOnlyList<BossTarget> players, int id, out BossTarget target)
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
            _speed = Height = Banks = 0f;
            _temper.Clear();
            _marks.Clear();
            Recoils = false;
            Next(players);
            if (!GoesOn || _targetId < 0)
            {
                Chain.End();
            }

            if (Chain.IsRunning)
            {
                Attack = ChooseNext(players);
            }
            else
            {
                Attack = Burning == 0 && _lanterns.Length > 0 ? HeronAttack.Dark : Order[_step++ % Order.Length];
                _circling = _step % 2 == 0 ? -_circling : _circling;
            }

            Position = _court.Inside(Position, _config.EdgeKeep);
            Enter(HeronPhase.Stalk);
        }

        /// <summary>What comes next in its row: its wings if somebody is well under them, its bill, or off across the court. Never three alike, nor two flights running.</summary>
        HeronAttack ChooseNext(IReadOnlyList<BossTarget> players)
        {
            bool under = false;
            foreach (BossTarget player in players)
            {
                under |= player.Alive && (Flat(player.Position) - Position).magnitude < _config.BuffetReach - WellUnder;
            }

            float Weight(HeronAttack attack, float usual) => attack != _last ? usual : _alike > 1 || attack == HeronAttack.Skim ? 0f : usual * 0.5f;
            float beats = under ? Weight(HeronAttack.Buffet, _config.RowBuffet) : 0f, flies = Weight(HeronAttack.Skim, _config.RowSkim);
            float lot = (float)_dice.NextDouble() * (beats + flies + Weight(HeronAttack.Spear, _config.RowSpear));
            return lot < beats ? HeronAttack.Buffet : lot < beats + flies ? HeronAttack.Skim : HeronAttack.Spear;
        }

        /// <summary>An attack begins: the next one of a row, or the first of a new one.</summary>
        void Commence(HeronAttack attack)
        {
            _alike = Chain.IsRunning && attack == _last ? _alike + 1 : 1;
            _last = attack;
            _attacks[(int)attack]++;
            Chain.Attack((float)_dice.NextDouble());
            if (attack == HeronAttack.Dark)
            {
                Chain.End();
            }
        }

        void TickStalk(float dt, IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, _targetId, out BossTarget target))
            {
                Next(players);
                Pace(Position + Forward * 3f, dt);
                return;
            }

            if (_drinker >= 0)
            {
                _targetId = _drinker;
                _drinker = -1;
                _buffeted = false;
                Attack = Attack == HeronAttack.Dark ? HeronAttack.Dark : HeronAttack.Spear;
                Commence(Attack);
                Spear(players);
                return;
            }

            // Whoever stays under it meets its wings, but not twice running: then its next attack comes first.
            bool follows = Chain.IsRunning;
            if (!follows && (_under.IsOver(_config.UnderTime) && !_buffeted || _temper.IsOver(_config.Temper)))
            {
                Buffet();
                return;
            }

            float share = _config.Stages.Length > 0 ? (float)Stage / _config.Stages.Length : 0f;
            if (PhaseTime >= (follows ? Chain.Beat : BossNumbers.Rest(Mathf.Lerp(_config.StalkTime, _config.StalkTimeLate, share)) * Chain.OpenShare))
            {
                if (Attack == HeronAttack.Buffet)
                {
                    Buffet();
                    return;
                }

                _buffeted = false;
                Commence(Attack);
                if (Attack == HeronAttack.Skim)
                {
                    // One that follows another attack of a row is over after one pass.
                    _passes = Chain.Begun > 1 ? 1 : (Together ? _config.PassesTogether : _config.Passes) + (Stage >= 2 ? 1 : 0);
                    _sinceWater = 0f;
                    PlanPass(players);
                    Enter(HeronPhase.TakeOff);
                }
                else
                {
                    Spear(players);
                }

                return;
            }

            Vector2 at = Flat(target.Position), off = at - Position;
            if (follows)
            {
                // Straight at whom the next one is for.
                Pace(_court.Inside(at, _config.EdgeKeep), dt);
                return;
            }

            Pace(_court.Inside(at + Way(Toward(-off) + 42f * _circling) * _config.Round, _config.EdgeKeep), dt);
        }

        /// <summary>Walks there, the way its breast points.</summary>
        void Pace(Vector2 to, float dt)
        {
            Vector2 way = to - Position;
            if (way.magnitude > 0.3f)
            {
                Turn(way, _config.TurnSpeed, dt);
            }

            float straight = Mathf.Clamp01(Vector2.Dot(way.normalized, Forward));
            _speed = Mathf.MoveTowards(_speed, _config.WalkSpeed * Mathf.Lerp(0.35f, 1f, straight), 14f * dt);
            Position = _court.Inside(Position + Forward * (_speed * dt), _config.EdgeKeep);
        }

        void Buffet()
        {
            _buffeted = true;
            _speed = 0f;
            _under.Clear();
            _temper.Clear();
            Commence(HeronAttack.Buffet);
            Enter(HeronPhase.Buffet);
        }

        void TickBuffet(float dt, IReadOnlyList<BossTarget> players)
        {
            if (Passed(BuffetAt, dt))
            {
                _events.Add(new HeronEvent(HeronEventKind.Buffeted, Position));
                _struck.Clear();
            }

            float since = PhaseTime - BuffetAt, was = since - dt;
            if (since >= 0f && was < GustTime)
            {
                // The ring catches each of them as it comes by, and nobody it has left behind.
                float outer = GustReach(since) + BodyHalf, inner = was < 0f ? 0f : GustReach(was) - GustDeep;
                foreach (BossTarget player in players)
                {
                    Vector2 off = Flat(player.Position) - Position;
                    float far = off.magnitude;
                    if (player.Alive && far < outer && far >= inner && player.Position.y - Floor < _config.BuffetHeight && _struck.Add(player.Id))
                    {
                        _hits.Add(new HeronHit(player.Id, HeronBlow.Buffet, off.sqrMagnitude > 0.01f ? off.normalized : Forward));
                    }
                }
            }

            if (PhaseTime >= (GoesOn ? BuffetAt + Mathf.Max(Hurries, GustTime) : BuffetTime))
            {
                Stalk(players);
            }
        }

        // ---- The bill ----------------------------------------------------------------------------------------------------------

        /// <summary>
        /// A round of strikes, one at everybody who lives, beginning with its target. More of them later on, and in the dark; none more if it
        /// follows another attack of a row, and at no more than two of them, but then all of them have to be answered.
        /// </summary>
        void Spear(IReadOnlyList<BossTarget> players)
        {
            bool dark = Attack == HeronAttack.Dark;
            var living = new List<BossTarget>();
            int first = 0;
            foreach (BossTarget player in players)
            {
                if (player.Alive)
                {
                    first = player.Id == _targetId ? living.Count : first;
                    living.Add(player);
                }
            }

            bool follows = Chain.Begun > 1;
            int count = dark ? (Together ? _config.DarkStrikes : _config.DarkStrikesAlone) : follows ? Mathf.Min(living.Count, _config.RowStrikes) : living.Count + (Together ? _config.ExtraStrikes + _config.MoreStrikes * Stage : _config.MoreStrikesAlone * Stage);
            float quicker = Mathf.Pow(_config.SpearQuicker, Stage);
            float windup = (dark ? _config.DarkWindup + 0.3f : _config.SpearWindup) * quicker, next = (dark ? _config.DarkWindup : _config.SpearNext) * quicker;
            _marks.Clear();
            float late = 0f;
            for (int i = 0; i < count; i++)
            {
                if (Stage >= 1 && !dark && late <= 0f && _dice.NextDouble() < _config.SpearHeld)
                {
                    // For this one it hangs back with its neck drawn: whoever answers out of habit answers too soon.
                    late = _config.SpearHeldFor;
                }

                BossTarget who = living[(first + i) % living.Count];
                float left = windup + (_config.SpearHold + next) * i + late;
                _marks.Add(new HeronMark { Target = who.Id, At = InCourt(Flat(who.Position)), Left = left, Whole = left });
            }

            if (follows && count < living.Count)
            {
                // Whoever this round leaves out comes first in the next one.
                int last = _marks[count - 1].Target;
                for (int i = 0; i < players.Count; i++)
                {
                    _cursor = players[i].Id == last ? i + 1 : _cursor;
                }
            }

            // One alone, or the last one standing, has to give all the answers.
            AnswersNeeded = Mathf.Clamp(dark ? (Together && living.Count > 1 ? _config.DarkAnswers : _config.DarkAnswersAlone) : follows ? count : count - _config.Misses - Spare, 1, count);
            Answers = Strike = 0;
            StrikeTime = 0f;
            _speed = 0f;
            _since = -1f;
            Recoils = _fooled = false;
            _tell = _marks[0].Left;
            Enter(HeronPhase.Spear);
            _events.Add(new HeronEvent(HeronEventKind.Draws, _marks[0].At, Strike));
            StirBeside(players);
        }

        Vector2 InCourt(Vector2 at) => _court.Inside(at, 0.4f);

        void TickSpear(float dt, IReadOnlyList<BossTarget> players)
        {
            foreach (HeronMark mark in _marks)
            {
                mark.Left -= dt;
                Follow(mark, dt, players);
            }

            if (_since >= 0f)
            {
                // The bill is in the floor.
                _since += dt;
                if (_since < _config.SpearHold)
                {
                    return;
                }

                _since = -1f;
                if (_marks.Count == 0)
                {
                    EndRound();
                    return;
                }

                Strike++;
                StrikeTime = 0f;
                _tell = _marks[0].Left;
                _events.Add(new HeronEvent(HeronEventKind.Draws, _marks[0].At, Strike));
                StirBeside(players);
            }

            StrikeTime += dt;
            HeronMark now = _marks[0];
            Stand(now, dt);
            if (now.Left <= 0f)
            {
                Down(now, players);
            }
        }

        /// <summary>Its aim goes after whoever it is meant for, slower than they run, until it stands.</summary>
        void Follow(HeronMark mark, float dt, IReadOnlyList<BossTarget> players)
        {
            if (mark.Locked)
            {
                return;
            }

            bool there = Find(players, mark.Target, out BossTarget target);
            if (mark.Bait)
            {
                // Where it went out it still strikes.
                mark.At = InCourt(EchoLight ?? mark.At);
            }
            else if (there)
            {
                mark.At = InCourt(Vector2.MoveTowards(mark.At, Flat(target.Position), _config.LightSpeed * dt));
            }

            if (mark.Left <= _config.LightStands)
            {
                mark.Locked = true;
                mark.Close = there && (Flat(target.Position) - mark.At).magnitude < _config.CloseRadius;
            }
        }

        /// <summary>The heading nearest to the one it likes from which its bill reaches that place while it stands inside the court.</summary>
        float Toward(Vector2 at, float liked)
        {
            float heading = liked;
            for (int i = 0; i < 24; i++)
            {
                heading = liked + 15f * ((i + 1) / 2) * (i % 2 == 0 ? 1 : -1);
                if ((at - Way(heading) * _config.Reach - _court.Middle).magnitude < _court.Radius - _config.EdgeKeep)
                {
                    break;
                }
            }

            return heading;
        }

        /// <summary>It hops to where its bill reaches its mark, wherever that leaves it inside the court.</summary>
        void Stand(HeronMark mark, float dt)
        {
            Vector2 way = mark.At - Position;
            Vector2 stand = mark.At - Way(Toward(mark.At, way.sqrMagnitude > 0.04f ? Toward(way) : Heading)) * _config.Reach;

            float left = Mathf.Max(dt, mark.Left - 0.1f);
            Vector2 step = (stand - Position) * Mathf.Clamp01(1.7f * dt / left);
            _speed = step.magnitude / dt;
            Position = _court.Inside(Position + step, _config.EdgeKeep);
            way = mark.At - Position;
            if (way.sqrMagnitude > 0.04f)
            {
                Heading = Mathf.LerpAngle(Heading, Toward(way), mark.Left <= 0.1f ? 1f : Mathf.Clamp01(2.4f * dt / left));
            }
        }

        void Down(HeronMark mark, IReadOnlyList<BossTarget> players)
        {
            _marks.RemoveAt(0);
            _since = 0f;
            _speed = 0f;
            _answered = false;
            Recoils = false;

            // The bill is as long as it is: it stands where that takes it to its mark.
            Position = _court.Inside(mark.At - Forward * _config.Reach, 0f);
            _events.Add(new HeronEvent(HeronEventKind.Struck, mark.At, Strike));
            if (_falls)
            {
                // It didn't mean anybody.
                return;
            }

            bool caught = false;
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - mark.At;
                if (player.Alive && off.magnitude < _config.SpearRadius && player.Position.y - Floor < _config.SpearHeight)
                {
                    caught |= player.Id == mark.Target;
                    _hits.Add(new HeronHit(player.Id, HeronBlow.Spear, off.sqrMagnitude > 0.04f ? off.normalized : Forward));
                }
            }

            if (mark.Close && !caught && Find(players, mark.Target, out _))
            {
                Answer(parried: false);
            }

            if (mark.Bait)
            {
                _fooled = true;
                _events.Add(new HeronEvent(HeronEventKind.Fooled, mark.At));
            }
            else if (Stage >= 1)
            {
                Stir(mark.At, _config.RepeatDelay, Heading);
            }
        }

        void EndRound()
        {
            // It is the last strike that holds it, on top of all the others; in the dark any of them will do. Or the weight of the players' echoes.
            bool enough = Answers >= AnswersNeeded, held = _falls || enough && (_answered || Attack == HeronAttack.Dark);
            if (GoesOn && !_fooled && !(held && Recoils))
            {
                // In the middle of a row only a parry holds it: whoever just got out of its way has the next one coming.
                Enter(HeronPhase.Withdraw);
                return;
            }

            Chain.End();
            if (held && Attack == HeronAttack.Dark)
            {
                Rekindle();
            }

            if (held || enough || _answered || _fooled)
            {
                Catches += held ? 1 : 0;
                StuckFor = _falls ? _config.StrainStuck : (held ? _config.StuckTime : _fooled ? _config.BaitStuck : _config.StuckBriefly) * Chain.OpenShare;
                _falls = _torn = false;
                _openedAt = HealthLeft;
                _events.Add(new HeronEvent(HeronEventKind.Stuck, Position + Forward * _config.Reach, held || _fooled ? 1 : 0));
                Enter(HeronPhase.Stuck);
            }
            else
            {
                Enter(HeronPhase.Withdraw);
            }
        }

        /// <summary>Its bill sits fast, and the blow shakes a spark from its crown into the nearest lantern.</summary>
        void Rekindle()
        {
            Vector2 bill = Position + Forward * _config.Reach;
            int nearest = -1;
            for (int i = 0; i < _lanterns.Length; i++)
            {
                if (!_burning[i] && (nearest < 0 || (_lanterns[i] - bill).sqrMagnitude < (_lanterns[nearest] - bill).sqrMagnitude))
                {
                    nearest = i;
                }
            }

            if (Burning == 0)
            {
                Kindle(nearest);
            }
        }

        // ---- In the air --------------------------------------------------------------------------------------------------------

        /// <summary>
        /// Chooses the next way across the court: past somebody, with its low wing over them, and over a lantern that burns.
        /// </summary>
        void PlanPass(IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, _targetId, out BossTarget target))
            {
                Next(players);
                Find(players, _targetId, out target);
            }

            Vector2 at = Flat(target.Position) - _court.Middle;
            float best = float.MinValue, half = _court.Radius + Beyond, middle = (_config.WingFrom + _config.WingTo) * 0.5f;
            for (int i = 0; i < Headings * 2; i++)
            {
                Vector2 way = Way(360f / Headings * (i / 2)), right = Right(way);
                int side = i % 2 == 0 ? 1 : -1;
                float line = Vector2.Dot(at, right) - side * middle;
                if (Mathf.Abs(line) > _court.Radius * 0.75f)
                {
                    continue;
                }

                float along = Mathf.Sqrt(half * half - line * line);
                Vector2 from = _court.Middle + right * line - way * along;
                int lanterns = 0, more = 0;
                for (int l = 0; l < _lanterns.Length; l++)
                {
                    lanterns += _burning[l] && UnderWing((Vector2.Dot(_lanterns[l] - _court.Middle, right) - line) * side) ? 1 : 0;
                }

                foreach (BossTarget player in players)
                {
                    more += player.Alive && player.Id != _targetId && UnderWing((Vector2.Dot(Flat(player.Position) - _court.Middle, right) - line) * side) ? 1 : 0;
                }

                float score = (lanterns == 1 ? 3f : lanterns > 1 ? 1.5f : 0f) + more - (from - Position).magnitude * 0.05f - Vector2.Angle(Forward, from - Position) * 0.004f
                              - (Vector2.Dot(way, _passWay) > 0.9f ? 1.5f : 0f);
                if (score > best)
                {
                    best = score;
                    LowWing = side;
                    _passWay = way;
                    _b = from;
                }
            }

            _v = _passWay;
        }

        bool UnderWing(float beside) => beside > _config.WingFrom && beside < _config.WingTo;

        /// <summary>Lays its way through the air from where it is to where the plan says.</summary>
        void FlyOn()
        {
            _a = Position;
            _u = Forward;
            float far = (_b - _a).magnitude;
            _u *= Mathf.Max(6f, far);
            _v = _v.normalized * Mathf.Max(6f, far);
            _length = 0f;
            Vector2 last = _a;
            for (int i = 1; i <= Samples; i++)
            {
                Vector2 now = Curve((float)i / Samples);
                _length += (now - last).magnitude;
                last = now;
            }

            _flown = 0f;
            Enter(HeronPhase.Fly);
        }

        Vector2 Curve(float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return _a * (2f * t3 - 3f * t2 + 1f) + _u * (t3 - 2f * t2 + t) + _b * (-2f * t3 + 3f * t2) + _v * (t3 - t2);
        }

        void TickTakeOff(float dt, IReadOnlyList<BossTarget> players)
        {
            if (Passed(LiftsAt, dt))
            {
                _events.Add(new HeronEvent(HeronEventKind.LeftGround, Position));
            }

            if (PhaseTime < LiftsAt)
            {
                Turn(_b - Position, _config.TurnSpeed * 1.2f, dt);
                return;
            }

            float up = Mathf.Clamp01((PhaseTime - LiftsAt) / (TakeOffTime - LiftsAt));
            Height = _config.FlyHeight * Mathf.SmoothStep(0f, 1f, up);
            _speed = _config.FlySpeed * up;
            Position += Forward * (_speed * dt);
            if (PhaseTime >= TakeOffTime)
            {
                _lands = false;
                _caught = 0;
                FlyOn();
            }
        }

        void TickFly(float dt, IReadOnlyList<BossTarget> players)
        {
            Height = _config.FlyHeight;
            _speed = _config.FlySpeed;
            _flown += _speed * dt / Mathf.Max(1f, _length);
            Vector2 was = Position, now = Curve(Mathf.Min(1f, _flown));
            Go(was, now, dt);
            if (_flown < 1f)
            {
                return;
            }

            if (_lands)
            {
                Banks = 0f;
                _speed = 0f;
                Enter(HeronPhase.Land);
                return;
            }

            Heading = Toward(_passWay);
            Banks = 0f;
            _struck.Clear();
            _down = false;
            _flown = 0f;
            Enter(HeronPhase.Skim);
        }

        void Go(Vector2 was, Vector2 now, float dt)
        {
            Position = now;
            if ((now - was).sqrMagnitude > 0.0001f)
            {
                float heading = Toward(now - was);
                Banks = Mathf.Lerp(Banks, Mathf.DeltaAngle(Heading, heading) / dt, 1f - Mathf.Exp(-8f * dt));
                Heading = heading;
            }
        }

        void TickSkim(float dt, IReadOnlyList<BossTarget> players)
        {
            Vector2 way = _passWay, right = Right(way);
            float line = Vector2.Dot(_b - _court.Middle, right), half = _court.Radius + Beyond, whole = 2f * Mathf.Sqrt(half * half - line * line);
            float was = _flown;
            _speed = _config.SkimSpeed;
            _flown += _speed * dt;
            Position = _b + way * _flown;
            Height = _config.FlyHeight * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Min(_flown, whole - _flown) / Descent));
            if (Height < Low)
            {
                if (!_down)
                {
                    _down = true;
                    _events.Add(new HeronEvent(HeronEventKind.WingDown, Position, LowWing));
                }

                Sweep(was, right, players);
            }

            if (_flown < whole)
            {
                return;
            }

            _passes--;
            Next(players);
            _lands = _passes <= 0 || _targetId < 0;
            if (_lands)
            {
                // Down again some way in front of somebody.
                Vector2 to = Find(players, _targetId, out BossTarget target) ? Flat(target.Position) : _court.Middle;
                Vector2 from = to - Position;
                _b = _court.Inside(to - from.normalized * _config.Reach, _config.EdgeKeep + 2f);
                _v = to - _b;
                _v = _v.sqrMagnitude > 0.01f ? _v : Forward;
            }
            else
            {
                PlanPass(players);
            }

            FlyOn();
        }

        /// <summary>It slides on over the wet floor and has to find its balance.</summary>
        void TickReel(float dt, IReadOnlyList<BossTarget> players)
        {
            float left = Mathf.Clamp01(1f - PhaseTime / Mathf.Max(0.01f, _config.ReelTime));
            _speed = _config.ReelSlide * left * left;
            Position = _court.Inside(Position + Forward * (_speed * dt), _config.EdgeKeep);
            if (PhaseTime >= ReelFor)
            {
                Stalk(players);
            }
        }

        /// <summary>What its low wing went over since the last frame.</summary>
        void Sweep(float was, Vector2 right, IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - _b;
                float along = Vector2.Dot(off, _passWay);
                if (player.Alive && along > was - WingDeep && along < _flown + WingDeep && UnderWing(Vector2.Dot(off, right) * LowWing) && player.Position.y - Floor < _config.WingHeight && _struck.Add(player.Id))
                {
                    _caught++;
                    _hits.Add(new HeronHit(player.Id, HeronBlow.Wing, _passWay));
                }
            }

            for (int i = 0; i < _lanterns.Length; i++)
            {
                Vector2 off = _lanterns[i] - _b;
                float along = Vector2.Dot(off, _passWay);
                if (_burning[i] && along > was && along <= _flown && UnderWing(Vector2.Dot(off, right) * LowWing))
                {
                    Blow(i);
                }
            }
        }
    }
}
