using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum WrightPhase
    {
        /// <summary>At the bridgehead, with the great cable over its shoulders.</summary>
        Waiting,
        Entrance,

        /// <summary>On its feet between two moves.</summary>
        Stalk,
        Cast,
        CastAgain,
        Round,
        Ripple,
        Zip,
        Haul,
        Cuff,
        CuffBack,
        Shove,

        /// <summary>Between two stages.</summary>
        Gather,

        /// <summary>Parried: it reels, wide open.</summary>
        Reel,

        /// <summary>Tied to a pin it can't pull out, wide open.</summary>
        Nailed,
        Beaten,

        /// <summary>Hauls itself up between its cables.</summary>
        Hoist,

        /// <summary>Hangs up there between two moves, where no blade reaches it.</summary>
        Hang,
        Swing,
        Drop,
        Low,

        /// <summary>Nothing holds it any more, or it comes down by itself.</summary>
        Fall,

        /// <summary>Brought down, wide open.</summary>
        Fallen,

        /// <summary>Its echo holds the other end of its line, and both run round.</summary>
        Span,
    }

    /// <summary>What has just hit somebody.</summary>
    public enum WrightBlow
    {
        Pin,
        Line,
        Body,
        Ripple,
        Dragged,
        Cuff,
        Shove,

        /// <summary>The hook, thrown down from above.</summary>
        Hook,
    }

    public readonly struct WrightStrike
    {
        public readonly int Id;
        public readonly WrightBlow Blow;

        /// <summary>Where it sends them.</summary>
        public readonly Vector2 Way;
        public readonly Vector2 From;

        /// <summary>The pin that did it, or -1.</summary>
        public readonly int Pin;

        /// <summary>It was its echo's.</summary>
        public readonly bool ByEcho;

        public WrightStrike(int id, WrightBlow blow, Vector2 way, Vector2 from, int pin = -1, bool byEcho = false)
        {
            ByEcho = byEcho;
            Id = id;
            Blow = blow;
            Way = way;
            From = from;
            Pin = pin;
        }
    }

    /// <summary>What happened in a tick, for eyes and ears.</summary>
    public enum WrightEvent
    {
        Thrown,
        Stuck,
        Notch,
        Nailed,
        Torn,
        Home,
        RippleSent,
        RippleBurst,
        TurnedBack,
        Struck,

        /// <summary>It is up.</summary>
        Hoisted,

        /// <summary>One of its cables' ends has a grip again.</summary>
        Gripped,

        /// <summary>It begins to swing.</summary>
        Swung,

        /// <summary>The cables come down to knee height.</summary>
        Lowered,

        /// <summary>It hits the ground.</summary>
        Landed,

        /// <summary>Its echo has the pin.</summary>
        Caught,

        /// <summary>Its echo throws.</summary>
        EchoThrown,

        /// <summary>That pin is there, and gone.</summary>
        EchoLanded,
    }

    /// <summary>A hump on its way along a line.</summary>
    public sealed class WrightHump
    {
        public int Pin;
        public float Gone;
        public Vector2 At;
        internal readonly HashSet<int> Struck = new HashSet<int>();
    }

    /// <summary>
    /// The Cablewright's fight. It throws a pin on a cable that sticks in the ground, and from then on the fight has two ends:
    /// players hammer the pin until it is nailed fast, while the boss mows with the line, sends humps along it, and in the end
    /// flies to the pin or hauls it home. Nailed, it is tied and wide open. Each new stage begins with it up between its cables, out of
    /// reach until their ends are struck loose, and from the second one on its echo holds the other end of its line. Engine-free for tests; the scene side is <see cref="Cablewright"/>.
    /// </summary>
    public sealed partial class CablewrightBrain
    {
        // Line and body strike the same player again only after this long (s).
        const float Again = 0.75f;

        // Two different blows never strike the same player within this long (s).
        const float SameMoment = 0.4f;

        // However fast it has become, it shows this long what is coming: first of a row, and later in it (s).
        const float FirstTell = 0.6f, RowTell = 0.45f;

        // The run round the pin gathers speed over this long (s).
        const float RoundEase = 0.35f;

        // It stops this far short of the pin it flies to (m).
        const float ZipShort = 0.9f;

        /// <summary>How far before its middle it strikes as it flies (m).</summary>
        const float ZipFront = 0.4f;

        /// <summary>A player's own half width, for its body as it runs (m).</summary>
        const float BodyWide = 0.35f;

        /// <summary>How far ahead of its run it is worth telling (s): longer than any sign, also when the boss is quick.</summary>
        const float LooksAhead = 1.2f;

        readonly CablewrightConfig _config;
        readonly Vector2 _middle, _post, _front;
        readonly float _radius;
        readonly System.Random _dice;
        readonly WrightPin[] _pins = { new WrightPin(), new WrightPin() };
        readonly List<WrightHump> _humps = new List<WrightHump>();
        readonly List<WrightStrike> _strikes = new List<WrightStrike>();
        readonly List<WrightEvent> _events = new List<WrightEvent>();
        readonly List<WrightPhase> _plan = new List<WrightPhase>();
        readonly Dictionary<int, float> _spared = new Dictionary<int, float>(), _struckAt = new Dictionary<int, float>();
        readonly Vector2[] _linesBefore = new Vector2[2];

        IReadOnlyList<BossTarget> _targets = Array.Empty<BossTarget>();
        Vector2 _aim;
        readonly HashSet<int> _reached = new HashSet<int>();
        float _pause, _behind, _sinceShove = 99f, _side = 1f, _sideLeft, _before, _held, _stepped, _openFrom = 1f;
        int _target = -1, _cuffs, _stageShown, _zipTo, _zipsLeft, _sameEnd;
        WrightPhase _lastEnd = WrightPhase.Stalk;
        bool _released, _wantsGather, _turnedAway;

        // The run round a pin.
        int _hub;
        float _turned, _toTurn, _turnBackAt, _wait, _waits, _roundWay, _runFor, _ranUntil, _length;

        /// <param name="middle">Of its round ground, and that ground's radius. How high targets are counts from its floor.</param>
        /// <param name="post">Where it stands with the bridge's cable, looking <paramref name="front"/>.</param>
        public CablewrightBrain(CablewrightConfig config, Vector2 middle, float radius, Vector2 post, Vector2 front, int seed = 7)
        {
            _config = config;
            _middle = middle;
            _radius = radius;
            _post = post;
            _front = front.normalized;
            _dice = new System.Random(seed);
            _rowDice = new System.Random(seed + 1);
            Reset();
        }

        public WrightPhase Phase { get; private set; }
        public float PhaseTime { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Facing { get; private set; }

        /// <summary>How it walks just now, seen from itself: right, ahead (m/s).</summary>
        public Vector2 Walking { get; private set; }
        public IReadOnlyList<WrightPin> Pins => _pins;
        public IReadOnlyList<WrightHump> Humps => _humps;

        /// <summary>Where the last hump has burst: at its pin.</summary>
        public Vector2 LastBurst { get; private set; }

        /// <summary>What happened in the last tick.</summary>
        public IReadOnlyList<WrightEvent> Events => _events;

        /// <summary>What is left of its health (0 to 1). The scene keeps it.</summary>
        public float HealthLeft { get; set; } = 1f;

        /// <summary>Two or more really stand against it: with both pins out both must be nailed.</summary>
        public bool Together { get; set; }

        /// <summary>0, 1, 2. It changes only as it gathers, never within a move.</summary>
        public int Stage => _stageShown;
        public bool Fighting => Phase != WrightPhase.Waiting && Phase != WrightPhase.Entrance && Phase != WrightPhase.Beaten;

        /// <summary>It can do nothing.</summary>
        public bool IsOpen => Phase == WrightPhase.Nailed || Phase == WrightPhase.Reel || Phase == WrightPhase.Fallen;

        /// <summary>The line is out: the wheel is bare.</summary>
        public bool IsBare => !IsUp && (_pins[0].IsOut || _pins[1].IsOut || Phase == WrightPhase.Gather || IsOpen || IsWinded);

        /// <summary>How much of a sword's blow gets through just now.</summary>
        public float Share => ShareOf(echo: false);

        /// <summary>How much of a blow gets through just now. The wound cable stops blades, not what the network remembers; up between its cables nothing reaches it.</summary>
        public float ShareOf(bool echo) => IsUp ? 0f : IsOpen ? _config.OpenShare : IsBare || echo ? 1f : _config.ArmouredShare;

        /// <summary>How long it stands open this time (s).</summary>
        public float OpenLength { get; private set; }

        /// <summary>Which way round it runs: 1 clockwise as seen from above, -1 the other way.</summary>
        public float RoundWay => _roundWay;

        /// <summary>It is off round the pin, not leaning into the line any more, nor standing to turn back.</summary>
        public bool Mowing => Phase == WrightPhase.Round && PhaseTime >= _config.Round.Tell && _wait <= 0f && Mathf.Abs(_turned) < _toTurn;

        /// <summary>The run isn't over yet, also while it stands to turn back.</summary>
        public bool IsRunning => Phase == WrightPhase.Round && Mathf.Abs(_turned) < _toTurn;

        /// <summary>It is on its way along the line.</summary>
        public bool Flying => Phase == WrightPhase.Zip && _released && !_arrived;
        bool _arrived;

        /// <summary>The pin it works with: runs round, flies to.</summary>
        public int Hub => Phase == WrightPhase.Zip ? _zipTo : _hub;

        /// <summary>Which hand's pin it throws, or threw last.</summary>
        public int Throwing => Phase == WrightPhase.CastAgain ? 1 : 0;

        /// <summary>How long the wind-up takes that is running now (s), 0 when none is. Standing before it comes back counts as one.</summary>
        public float Tell => TryMove(out WrightMove move) && PhaseTime < move.Tell ? move.Tell / Pace : _wait > 0f ? _waits : 0f;

        /// <summary>How long until the blow that can be parried now lands (s); very long when there is none.</summary>
        public float TimeToParry
        {
            get
            {
                if (Phase == WrightPhase.Cuff || Phase == WrightPhase.CuffBack)
                {
                    float left = CuffLands - PhaseTime;
                    return left >= 0f ? Mathf.Max(0f, _held) + left / Pace : float.MaxValue;
                }

                if (Phase == WrightPhase.Drop)
                {
                    return HookLands;
                }

                if (Phase != WrightPhase.Cast && Phase != WrightPhase.CastAgain && Phase != WrightPhase.Span)
                {
                    return float.MaxValue;
                }

                // Until the pin is with whoever it is meant for.
                WrightPin pin = _pins[Throwing];
                float gap = Mathf.Max(0f, Vector2.Distance(_aim, _released ? pin.Position : Position) - _config.PinRadius);
                if (_released && (pin.State != PinState.Flying || Vector2.Dot(_aim - pin.Position, pin.Way) < 0f))
                {
                    return float.MaxValue;
                }

                return Starts + gap / _config.PinSpeed;
            }
        }

        /// <summary>
        /// How soon its whole body or its line reaches a player where they stand now, which no blade holds (s). -1 for not at all, or
        /// not soon enough to be told.
        /// </summary>
        /// <param name="line">The pin whose line it is, or <see cref="EndLines"/> and more for that end's; -1 for the body.</param>
        public float TimeToHeavy(BossTarget player, out int line)
        {
            line = -1;
            if (!player.Alive || Spared(player.Id))
            {
                return -1f;
            }

            Vector2 at = Flat(player);
            float starts = Starts;
            switch (Phase)
            {
                case WrightPhase.Shove:
                    return Vector2.Distance(at, Position) <= _config.ShoveReach ? WheelComes(at) : -1f;
                case WrightPhase.Swing:
                    return SwingsInto(player);
                case WrightPhase.Low:
                    return LinesCome(at, starts, out line);
                case WrightPhase.Span:
                    return SpanComes(at, out line);
                case WrightPhase.Zip when !_arrived:
                    return FliesInto(at, starts);
                case WrightPhase.Round when Mathf.Abs(_turned) < _toTurn:
                    return RunsOver(at, starts + Mathf.Max(0f, _wait), out line);
                default:
                    return -1f;
            }
        }

        /// <summary>What is left of the wind-up (s).</summary>
        float Starts => Mathf.Max(0f, Move.Tell - PhaseTime) / Pace;

        float FliesInto(Vector2 at, float starts)
        {
            Vector2 way = _pins[_zipTo].Position - Position, off = at - Position;
            Vector2 to = way.sqrMagnitude > 0.001f ? way.normalized : Facing;
            float along = Vector2.Dot(off, to), aside = Mathf.Abs(Cross(to, off)), wide = _config.ZipHalfWidth;
            if (aside >= wide)
            {
                return -1f;
            }

            float round = Mathf.Sqrt(wide * wide - aside * aside), gap = along - ZipFront - round;
            return along < -round || gap > way.magnitude - ZipShort ? -1f : starts + Mathf.Max(0f, gap) / _config.ZipSpeed;
        }

        /// <summary>Runs on in thought, just as it will, until it or one of its lines is there.</summary>
        float RunsOver(Vector2 at, float starts, out int line)
        {
            const float Step = 1f / 60f;
            line = -1;
            Vector2 position = Position;
            float length = _length, turned = _turned, runFor = _wait > 0f ? 0f : _runFor, end = Mathf.Min(_toTurn, _turnBackAt);
            for (float time = starts; time < LooksAhead && turned < end; time += Step)
            {
                Vector2 before = position;
                RunOn(ref position, ref length, ref turned, ref runFor, Step);
                if (OffLine(at, before, position) < _config.BodyRadius + BodyWide)
                {
                    return time;
                }

                for (int i = 0; i < _pins.Length; i++)
                {
                    if (_pins[i].Holds && Swept(at, _pins[i].Position, before, position, _config.LineHalfWidth))
                    {
                        line = i;
                        return time;
                    }
                }
            }

            return -1f;
        }

        public WrightMove Move => TryMove(out WrightMove move) ? move : default;

        bool TryMove(out WrightMove move)
        {
            switch (Phase)
            {
                case WrightPhase.Cast: move = _config.Cast; return true;
                case WrightPhase.CastAgain: move = _config.CastAgain; return true;
                case WrightPhase.Round: move = _config.Round; return true;
                case WrightPhase.Ripple: move = _config.Ripple; return true;
                case WrightPhase.Zip: move = _config.Zip; return true;
                case WrightPhase.Haul: move = _config.Haul; return true;
                case WrightPhase.Cuff: move = _config.Cuff; return true;
                case WrightPhase.CuffBack: move = _config.CuffBack; return true;
                case WrightPhase.Shove: move = _config.Shove; return true;
                case WrightPhase.Swing: move = _config.Swing; return true;
                case WrightPhase.Drop: move = _config.Drop; return true;
                case WrightPhase.Low: move = _config.Low; return true;
                case WrightPhase.Span: move = _config.Span; return true;
                default: move = default; return false;
            }
        }

        // ---- from outside ---------------------------------------------------------------------------------------------------

        public void Reset()
        {
            Position = _post;
            Facing = _front;
            Walking = Vector2.zero;
            HealthLeft = 1f;
            _stageShown = 0;
            _humps.Clear();
            _plan.Clear();
            _spared.Clear();
            _struckAt.Clear();
            _events.Clear();
            _strikes.Clear();
            _behind = _time = 0f;
            _temper.Clear();
            _meantAt.Clear();
            Chain.End();
            _sinceShove = 99f;
            _cuffs = 0;
            _target = -1;
            _wantsGather = false;
            TakeUpPins();
            ForgetPlayers();
            GetDown();
            LoseEcho();
            Enter(WrightPhase.Waiting);
        }

        public void Begin()
        {
            Chain.End();
            _stageShown = StageOf(HealthLeft);
            _spanDue = _stageShown > 0;
            Enter(WrightPhase.Entrance);
        }

        /// <summary>It lets go.</summary>
        public void Beat()
        {
            Chain.End();
            _humps.Clear();
            GetDown();
            LoseEcho();
            Enter(WrightPhase.Beaten);
        }

        /// <summary>It was struck. Whoever strikes on and on without an opening gets the wheel.</summary>
        /// <param name="by">Who it was; -1 if nobody knows.</param>
        public void Hurt(float damage, int by = -1)
        {
            if (!IsOpen && !IsWinded && !IsUp && Phase != WrightPhase.Gather)
            {
                _temper.Add(by, damage);
            }
        }

        /// <summary>Somebody strikes one of the pins.</summary>
        /// <returns>False if that does nothing just now.</returns>
        public bool Hammer(int pin, bool heavy)
        {
            WrightPin one = _pins[pin];
            if (!Fighting || IsUp || one.State != PinState.Stuck || TornSoon(pin))
            {
                return false;
            }

            bool nailed = one.Hammer(heavy ? 2 : 1);
            _events.Add(nailed ? WrightEvent.Nailed : WrightEvent.Notch);
            if (nailed && AllNailed)
            {
                float longer = _pins[0].State == PinState.Nailed && _pins[1].State == PinState.Nailed ? _config.NailedTwiceTime : _config.NailedTime;
                Open(WrightPhase.Nailed, longer);
            }

            return true;
        }

        /// <summary>A throw or a cuff was turned. The great throw opens it; a quick cuff is only stopped, and it goes on. Up there it only dangles.</summary>
        /// <returns>True when that opened it.</returns>
        public bool Parried()
        {
            if (!Fighting || IsOpen)
            {
                return false;
            }

            if (Phase == WrightPhase.Cuff || Phase == WrightPhase.CuffBack)
            {
                // Whoever turned the first has to turn the second as well.
                _turnedAway = true;
                return false;
            }

            if (IsUp)
            {
                Dangle();
                return false;
            }

            Reel();
            return true;
        }

        /// <summary>Nothing holds its line any more: it reels, wide open.</summary>
        void Reel()
        {
            TakeUpPins();
            Open(WrightPhase.Reel, _config.ParryOpenTime);
        }

        void TakeUpPins()
        {
            foreach (WrightPin pin in _pins)
            {
                pin.TakeUp(Position);
            }
        }

        /// <summary>It has the pin by the eye already.</summary>
        bool TornSoon(int pin) => Phase == WrightPhase.Zip && _arrived && _zipTo == pin;

        /// <summary>Enough pins are nailed to hold it: with two players and two pins out, both.</summary>
        bool AllNailed
        {
            get
            {
                int nailed = 0, stuck = 0;
                foreach (WrightPin pin in _pins)
                {
                    nailed += pin.State == PinState.Nailed ? 1 : 0;
                    stuck += pin.State == PinState.Stuck || pin.State == PinState.Flying ? 1 : 0;
                }

                return nailed > 0 && (!Together || stuck == 0);
            }
        }

        /// <param name="afterRow">The longer the row before it, the longer it stands open.</param>
        void Open(WrightPhase phase, float length, bool afterRow = true)
        {
            _humps.Clear();
            _plan.Clear();
            _temper.Clear();
            LoseEcho();
            _hunts = false;
            OpenLength = Due ? _config.TearTime * 2f : length * (afterRow ? Chain.OpenShare : 1f);
            _openFrom = HealthLeft;
            Chain.End();
            Enter(phase);
        }

        // ---- time -----------------------------------------------------------------------------------------------------------

        public IReadOnlyList<WrightStrike> Tick(float deltaTime, IReadOnlyList<BossTarget> targets)
        {
            _targets = targets;
            _time += deltaTime;
            _strikes.Clear();
            _events.Clear();
            _before = PhaseTime;
            PhaseTime += Passes(deltaTime);
            Walking = Vector2.zero;
            if (Phase == WrightPhase.Waiting || Phase == WrightPhase.Beaten)
            {
                return _strikes;
            }

            _sinceShove += deltaTime;
            _temper.Standing = Standing;
            _temper.Tick(_config.PatienceBack * deltaTime, false);
            foreach (BossTarget target in targets)
            {
                if (_spared.TryGetValue(target.Id, out float left))
                {
                    _spared[target.Id] = left - deltaTime;
                }
            }

            _linesBefore[0] = _linesBefore[1] = Position;
            WatchBack(deltaTime);
            WatchPlayers(deltaTime);
            TickEcho(deltaTime);
            LookRound(deltaTime);
            switch (Phase)
            {
                case WrightPhase.Entrance:
                    if (PhaseTime >= _config.EntranceTime)
                    {
                        Rest(0.2f);
                    }

                    break;
                case WrightPhase.Stalk: TickStalk(deltaTime); break;
                case WrightPhase.Cast:
                case WrightPhase.CastAgain: TickCast(deltaTime); break;
                case WrightPhase.Round: TickRound(deltaTime); break;
                case WrightPhase.Ripple: TickRipple(deltaTime); break;
                case WrightPhase.Zip: TickZip(deltaTime); break;
                case WrightPhase.Haul: TickHaul(deltaTime); break;
                case WrightPhase.Cuff:
                case WrightPhase.CuffBack: TickCuff(deltaTime); break;
                case WrightPhase.Shove: TickShove(); break;
                case WrightPhase.Gather:
                    if (PhaseTime >= _config.GatherTime)
                    {
                        StartHoist();
                    }

                    break;
                case WrightPhase.Hoist: TickHoist(deltaTime); break;
                case WrightPhase.Hang: TickHang(deltaTime); break;
                case WrightPhase.Swing: TickSwing(deltaTime); break;
                case WrightPhase.Drop: TickDrop(deltaTime); break;
                case WrightPhase.Low: TickLow(deltaTime); break;
                case WrightPhase.Fall: TickFall(deltaTime); break;
                case WrightPhase.Span: TickSpan(deltaTime); break;
                case WrightPhase.Fallen:
                case WrightPhase.Reel:
                    if (PhaseTime >= OpenLength)
                    {
                        Rest(0.25f);
                    }

                    break;
                case WrightPhase.Nailed:
                    Turn(ToPins(), _config.TurnSpeed * 2f, deltaTime);
                    if (PhaseTime >= OpenLength)
                    {
                        // It tears itself loose, which nobody should stand in the way of.
                        Enter(WrightPhase.Haul);
                    }

                    break;
            }

            TickHumps(deltaTime);
            foreach (WrightPin pin in _pins)
            {
                if (pin.State == PinState.Held)
                {
                    pin.TakeUp(Position);
                }
            }

            return _strikes;
        }

        void Enter(WrightPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
            _released = false;
            _arrived = false;
            _winded = 0f;
            _wait = 0f;
            switch (phase)
            {
                case WrightPhase.Cuff:
                case WrightPhase.CuffBack: StartCuff(); break;
                case WrightPhase.Round: StartRound(); break;
                case WrightPhase.Zip: StartZip(); break;
                case WrightPhase.Span: StartSpan(); break;
            }
        }

        void Rest(float extra = 0f)
        {
            _pause = extra + BossNumbers.Rest(At(_config.Pauses)) * (IsOut ? _config.OutPause : 1f);
            Enter(WrightPhase.Stalk);
        }

        bool IsOut => _pins[0].IsOut || _pins[1].IsOut;
        float At(float[] perStage) => perStage[Mathf.Min(_stageShown, perStage.Length - 1)];

        int StageOf(float health)
        {
            int stage = 0;
            foreach (float share in _config.Stages)
            {
                stage += health <= share ? 1 : 0;
            }

            return stage;
        }

        // ---- between moves --------------------------------------------------------------------------------------------------

        void TickStalk(float deltaTime)
        {
            if (IsWinded)
            {
                _winded -= deltaTime;
                return;
            }

            BossTarget? near = Nearest(Position);
            if (near == null)
            {
                return;
            }

            Vector2 at = Flat(near.Value);
            Vector2 way = at - Position;
            float gap = way.magnitude;
            Vector2 look = IsOut && gap > _config.Near ? ToPins() : way;
            Turn(look, _config.TurnSpeed, deltaTime);

            _sideLeft -= deltaTime;
            if (_sideLeft <= 0f)
            {
                _side = Chance(0.5f) ? 1f : -1f;
                _sideLeft = 1.2f + 1.6f * (float)_dice.NextDouble();
            }

            Vector2 to = gap > 0.01f ? way / gap : Facing, beside = new Vector2(to.y, -to.x) * _side;
            Vector2 step = gap > _config.Near * 1.7f ? to * _config.HurrySpeed
                : gap > _config.Near ? to * _config.WalkSpeed
                : beside * _config.SideSpeed + (IsOut && gap < 2.4f ? -to * _config.SideSpeed * 0.6f : Vector2.zero);
            Go(step, deltaTime);

            if (StageOf(HealthLeft) > _stageShown)
            {
                _wantsGather = true;
            }

            if (_wantsGather && !IsOut)
            {
                _wantsGather = false;
                _stageShown = StageOf(HealthLeft);
                _spanDue = true;
                _temper.Clear();
                _plan.Clear();
                Chain.End();
                Enter(WrightPhase.Gather);
                return;
            }

            if (Answers(gap))
            {
                return;
            }

            if (_sinceShove >= ShoveEvery && (_temper.IsOver(_config.Patience) && gap < _config.ShoveReach + 0.6f || _behind >= _config.BehindTime))
            {
                Enter(WrightPhase.Shove);
                return;
            }

            if (PhaseTime < _pause)
            {
                return;
            }

            if (IsOut)
            {
                NextOnTheLine();
            }
            else if (gap <= _config.CuffRange && _cuffs < _config.CuffsInARow && !MustThrow)
            {
                _cuffs++;
                Start(WrightPhase.Cuff);
            }
            else
            {
                _cuffs = 0;
                ChooseTarget();
                Start(Spans ? WrightPhase.Span : WrightPhase.Cast);
            }
        }

        /// <summary>The line is out: what is still planned, then an end of it.</summary>
        void NextOnTheLine()
        {
            if (FliesOn)
            {
                // In the middle of a row it follows its pin, strikes whoever is there, and throws again.
                _plan.Clear();
                Start(WrightPhase.Zip);
                _flew = true;
                return;
            }

            if (_plan.Count > 0)
            {
                WrightPhase next = _plan[0];
                _plan.RemoveAt(0);
                OnTheLine(next);
                return;
            }

            if (StaysOut)
            {
                OnTheLine(_lastOnLine == WrightPhase.Round ? WrightPhase.Ripple : WrightPhase.Round);
                return;
            }

            // Whoever is at the pins or on the line is ridden down; if nobody is, they are only hauled home. Never the same three times.
            bool free = _pins[0].State == PinState.Stuck || _pins[1].State == PinState.Stuck;
            WrightPhase end = free && SomebodyOnTheLine() ? WrightPhase.Zip : WrightPhase.Haul;
            if (end == _lastEnd && _sameEnd >= 2 && free)
            {
                end = end == WrightPhase.Zip ? WrightPhase.Haul : WrightPhase.Zip;
            }

            _sameEnd = end == _lastEnd ? _sameEnd + 1 : 1;
            _lastEnd = end;
            Start(end);
        }

        /// <param name="only">Asks for this one alone.</param>
        bool SomebodyOnTheLine(int only = -1)
        {
            foreach (BossTarget target in _targets)
            {
                foreach (WrightPin pin in _pins)
                {
                    if (target.Alive && (only < 0 || only == target.Id) && pin.Holds && OffLine(Flat(target), Position, pin.Position) < 3f)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        void MakePlan()
        {
            _plan.Clear();
            _plan.Add(WrightPhase.Round);
            if (_stageShown > 0)
            {
                _plan.Insert(Chance(0.5f) ? 0 : 1, WrightPhase.Ripple);
            }

            if (_stageShown > 1)
            {
                _plan.Add(WrightPhase.Ripple);
            }
        }

        // ---- cast -----------------------------------------------------------------------------------------------------------

        void TickCast(float deltaTime)
        {
            WrightMove move = Move;
            WrightPin pin = _pins[Throwing];
            if (!_released)
            {
                if (PhaseTime < move.Lock && TryTarget(out Vector2 at))
                {
                    // Where they will be if they run on like that.
                    _aim = at + Lead(_target, Starts + Vector2.Distance(at, Position) / _config.PinSpeed);
                }

                Turn(_aim - Position, move.TurnSpeed, deltaTime);
                if (PhaseTime < move.Tell)
                {
                    return;
                }

                _released = true;
                Vector2 way = _aim - Position;
                float far = way.magnitude;
                way = Roomy(far > 0.1f ? way / far : Facing, out float room);
                far = Mathf.Clamp(far + _config.PinPast, _config.PinLeast, Mathf.Max(_config.PinLeast, room));
                Facing = way;
                pin.Throw(Position, way, far, NotchesFor());
                _spared.Clear();
                Remember(way, far);
                _events.Add(WrightEvent.Thrown);
            }

            if (pin.State == PinState.Flying)
            {
                Vector2 before = pin.Position;
                bool stuck = pin.Fly(_config.PinSpeed * deltaTime);
                FlyAt(pin, before, byEcho: false);
                if (stuck)
                {
                    _events.Add(WrightEvent.Stuck);
                    PhaseTime = move.Tell;
                }

                return;
            }

            if (PhaseTime < move.Tell + move.Rest)
            {
                return;
            }

            if (_hunts)
            {
                // After whoever ran: it is there as soon as its pin.
                _hunts = false;
                _flew = true;
                Follow(WrightPhase.Zip);
                return;
            }

            if (Phase == WrightPhase.Cast && ThrowsTwo)
            {
                ChooseTarget();
                Follow(WrightPhase.CastAgain);
                return;
            }

            MakePlan();
            Over();
        }

        /// <summary>The way it throws: at somebody, or as near to that as the ground leaves room for the pin.</summary>
        Vector2 Roomy(Vector2 way, out float room)
        {
            for (int i = 0; i < 24; i++)
            {
                float turn = (i + 1) / 2 * 15f * (i % 2 == 0 ? 1f : -1f) * Mathf.Deg2Rad;
                var turned = new Vector2(way.x * Mathf.Cos(turn) - way.y * Mathf.Sin(turn), way.x * Mathf.Sin(turn) + way.y * Mathf.Cos(turn));
                room = ToEdge(Position, turned, _radius - _config.EdgePin);
                if (room >= _config.PinLeast)
                {
                    return turned;
                }
            }

            room = _config.PinLeast;
            return (_middle - Position).normalized;
        }

        int NotchesFor()
        {
            int needed = Meant > 1 ? _config.NotchesTogether + _config.NotchesForEach * (Meant - 2) : _config.NotchesAlone;
            return ThrowsTwo ? Mathf.Max(1, Mathf.RoundToInt(needed * _config.NotchesOfTwo)) : needed;
        }

        // ---- round ----------------------------------------------------------------------------------------------------------

        void StartRound()
        {
            _hub = _pins[0].Holds && (!_pins[1].Holds || Vector2.Distance(Position, _pins[0].Position) <= Vector2.Distance(Position, _pins[1].Position)) ? 0 : 1;
            _roundWay = Chance(0.5f) ? 1f : -1f;
            _turned = 0f;
            _toTurn = At(_config.RoundTurn);
            _turnsLeft = 1 + Pressure;
            _turnBackAt = TurnsBack ? _toTurn * _config.TurnBackAt : float.MaxValue;
            _wait = 0f;
            _runFor = _ranUntil = 0f;
            _length = Vector2.Distance(Position, _pins[_hub].Position);
        }

        void TickRound(float deltaTime)
        {
            WrightMove move = _config.Round;
            WrightPin hub = _pins[_hub];
            Vector2 off = Position - hub.Position;
            off = off.sqrMagnitude > 0.01f ? off.normalized : Facing;
            Vector2 running = new Vector2(off.y, -off.x) * _roundWay;
            if (PhaseTime < move.Tell)
            {
                Turn(running, move.TurnSpeed, deltaTime);
                return;
            }

            if (Mathf.Abs(_turned) >= _toTurn)
            {
                if (PhaseTime - _ranUntil >= move.Rest)
                {
                    Over();
                }

                return;
            }

            if (_wait > 0f)
            {
                _wait -= deltaTime;
                Turn(running, 720f, deltaTime);
                _runFor = 0f;
                return;
            }

            _linesBefore[0] = _linesBefore[1] = Position;
            Vector2 position = Position;
            off = RunOn(ref position, ref _length, ref _turned, ref _runFor, deltaTime);
            Position = position;
            Facing = new Vector2(off.y, -off.x) * _roundWay;
            Mow();
            _ranUntil = PhaseTime;
            if (_turned >= _turnBackAt)
            {
                _toTurn = _turnBackAt;
                _turned = 0f;
                _turnsLeft--;
                _turnBackAt = _turnsLeft > 0 && TurnsBack ? _toTurn * _config.TurnBackAt : float.MaxValue;
                _roundWay = -_roundWay;
                Wait(_config.TurnBackWait);
                _events.Add(WrightEvent.TurnedBack);
            }
        }

        void Wait(float seconds) => _wait = _waits = seconds;

        /// <summary>One step of the run about its hub. Returns the way from the hub to it.</summary>
        Vector2 RunOn(ref Vector2 position, ref float length, ref float turned, ref float runFor, float deltaTime)
        {
            Vector2 hub = _pins[_hub].Position, off = position - hub;
            off = off.sqrMagnitude > 0.01f ? off.normalized : Facing;
            runFor += deltaTime;
            float speed = At(_config.RoundSpeed) * Mathf.Clamp01(0.25f + runFor / RoundEase);
            float turn = Mathf.Min(speed * deltaTime, _toTurn - turned);
            turned += turn;
            float angle = -turn * _roundWay * Mathf.Deg2Rad;
            off = new Vector2(off.x * Mathf.Cos(angle) - off.y * Mathf.Sin(angle), off.x * Mathf.Sin(angle) + off.y * Mathf.Cos(angle));
            length = Mathf.MoveTowards(length, _config.RoundReach, _config.RoundPayOut * deltaTime);
            length = Mathf.Min(length, ToEdge(hub, off, _radius - _config.EdgeSelf));
            position = hub + off * length;
            return off;
        }

        /// <summary>Whoever the line has gone over since the last tick, with the feet too low; and whoever it runs into itself.</summary>
        void Mow()
        {
            foreach (BossTarget target in _targets)
            {
                if (!target.Alive || Spared(target.Id))
                {
                    continue;
                }

                Vector2 at = Flat(target);
                if (target.Position.y < _config.BodyHeight && OffLine(at, _linesBefore[0], Position) < _config.BodyRadius + BodyWide)
                {
                    Strike(target, WrightBlow.Body, (Facing + (at - Position).normalized * 0.7f).normalized, Position);
                    continue;
                }

                if (target.Position.y >= _config.LineHeight)
                {
                    continue;
                }

                for (int i = 0; i < _pins.Length; i++)
                {
                    if (_pins[i].Holds && Swept(at, _pins[i].Position, _linesBefore[i], Position, _config.LineHalfWidth))
                    {
                        Strike(target, WrightBlow.Line, Facing, Vector2.Lerp(_pins[i].Position, Position, 0.5f), i);
                        break;
                    }
                }
            }
        }

        /// <summary>Whether the line from a fixed end to a moving one has gone over a place.</summary>
        public static bool Swept(Vector2 at, Vector2 end, Vector2 before, Vector2 now, float half)
        {
            if (OffLine(at, end, now) <= half)
            {
                return true;
            }

            Vector2 way = at - end;
            float a = Cross(before - end, way), b = Cross(now - end, way);
            return a * b < 0f && Vector2.Dot(way, now - end) > 0f && way.magnitude <= (now - end).magnitude;
        }

        // ---- ripple ---------------------------------------------------------------------------------------------------------

        void TickRipple(float deltaTime)
        {
            WrightMove move = _config.Ripple;
            if (PhaseTime < move.Lock)
            {
                Turn(ToPins(), move.TurnSpeed, deltaTime);
            }

            if (!_released && PhaseTime >= move.Tell)
            {
                _released = true;
                for (int i = 0; i < _pins.Length; i++)
                {
                    if (_pins[i].Holds)
                    {
                        _humps.Add(new WrightHump { Pin = i, At = Position });
                    }
                }

                _events.Add(WrightEvent.RippleSent);
            }

            if (PhaseTime >= move.Tell + move.Rest)
            {
                Over();
            }
        }

        void TickHumps(float deltaTime)
        {
            for (int i = _humps.Count - 1; i >= 0; i--)
            {
                WrightHump hump = _humps[i];
                WrightPin pin = _pins[hump.Pin];
                if (!pin.Holds)
                {
                    _humps.RemoveAt(i);
                    continue;
                }

                Vector2 before = hump.At;
                float far = Vector2.Distance(Position, pin.Position);
                hump.Gone += _config.RippleSpeed * deltaTime;
                bool there = hump.Gone >= far;
                hump.At = Vector2.Lerp(Position, pin.Position, far > 0.01f ? hump.Gone / far : 1f);
                foreach (BossTarget target in _targets)
                {
                    Vector2 at = Flat(target);
                    bool caught = OffLine(at, before, hump.At) < _config.RippleRadius || there && Vector2.Distance(at, pin.Position) < _config.RippleBurst;
                    if (target.Alive && target.Position.y < _config.RippleHeight && caught && hump.Struck.Add(target.Id))
                    {
                        Vector2 away = at - pin.Position;
                        Strike(target, WrightBlow.Ripple, away.sqrMagnitude > 0.01f ? away.normalized : pin.Way, hump.At, hump.Pin);
                    }
                }

                if (there)
                {
                    LastBurst = pin.Position;
                    _events.Add(WrightEvent.RippleBurst);
                    _humps.RemoveAt(i);
                }
            }
        }

        // ---- the ends of a line ---------------------------------------------------------------------------------------------

        void StartZip()
        {
            // Between two pins it goes to the farther one first, and then all the way back to the other.
            bool a = _pins[0].State == PinState.Stuck, b = _pins[1].State == PinState.Stuck;
            float farA = Vector2.Distance(Position, _pins[0].Position), farB = Vector2.Distance(Position, _pins[1].Position);
            _zipTo = a && (!b || farA >= farB) ? 0 : 1;
            _zipsLeft = a && b ? 2 : 1;
        }

        void TickZip(float deltaTime)
        {
            WrightMove move = _config.Zip;
            WrightPin pin = _pins[_zipTo];
            Vector2 way = pin.Position - Position;
            if (!_released)
            {
                if (PhaseTime < move.Lock)
                {
                    Turn(way, move.TurnSpeed, deltaTime);
                }

                if (PhaseTime >= move.Tell)
                {
                    _released = true;
                    _spared.Clear();
                }

                return;
            }

            if (!_arrived)
            {
                Vector2 before = Position;
                float left = way.magnitude - ZipShort, step = Mathf.Min(Mathf.Max(0f, left), _config.ZipSpeed * deltaTime);
                Vector2 to = way.sqrMagnitude > 0.001f ? way.normalized : Facing;
                Position += to * step;
                Facing = to;
                foreach (BossTarget target in _targets)
                {
                    Vector2 at = Flat(target);
                    if (target.Alive && target.Position.y < _config.BodyHeight && !Spared(target.Id) && OffLine(at, before, Position + to * ZipFront) < _config.ZipHalfWidth)
                    {
                        float side = Cross(to, at - Position) >= 0f ? 1f : -1f;
                        Strike(target, WrightBlow.Body, (to + new Vector2(-to.y, to.x) * side * 0.7f).normalized, before);
                    }
                }

                if (left - step <= 0.01f)
                {
                    _arrived = true;
                    PhaseTime = move.Tell;
                    _events.Add(WrightEvent.Struck);
                }

                return;
            }

            // It tears the pin out as it gets up; its wheel takes up the rest of the line.
            if (pin.State == PinState.Stuck && PhaseTime >= move.Tell + move.Rest * 0.4f)
            {
                pin.TakeUp(Position);
                _events.Add(WrightEvent.Torn);
            }

            if (PhaseTime < move.Tell + move.Rest)
            {
                return;
            }

            if (--_zipsLeft > 0 && _pins[1 - _zipTo].State == PinState.Stuck)
            {
                int other = 1 - _zipTo;
                Enter(WrightPhase.Zip);
                _zipTo = other;
                _zipsLeft = 1;
                PhaseTime = Mathf.Min(move.Tell * 0.35f, move.Tell - RowTell * Pace); // already low and turning
                return;
            }

            if (IsOut)
            {
                Enter(WrightPhase.Haul); // one that is nailed, still
                return;
            }

            Over();
        }

        void TickHaul(float deltaTime)
        {
            WrightMove move = _config.Haul;
            if (!_released)
            {
                if (PhaseTime < move.Lock)
                {
                    Turn(ToPins(), move.TurnSpeed, deltaTime);
                }

                if (PhaseTime < move.Tell)
                {
                    return;
                }

                _released = true;
                _spared.Clear();
                foreach (WrightPin pin in _pins)
                {
                    if (pin.Holds || pin.State == PinState.Caught)
                    {
                        pin.Tear();
                    }
                }

                _events.Add(WrightEvent.Torn);
            }

            bool any = false;
            for (int i = 0; i < _pins.Length; i++)
            {
                WrightPin pin = _pins[i];
                if (pin.State != PinState.Dragged)
                {
                    continue;
                }

                Vector2 before = pin.Position;
                bool home = pin.Drag(Position, _config.HaulSpeed * deltaTime);
                foreach (BossTarget target in _targets)
                {
                    if (target.Alive && target.Position.y < _config.HaulHeight && !Spared(target.Id) && OffLine(Flat(target), before, pin.Position) < _config.HaulRadius)
                    {
                        Strike(target, WrightBlow.Dragged, (Position - before).normalized, before, i);
                    }
                }

                if (home)
                {
                    pin.TakeUp(Position);
                    _events.Add(WrightEvent.Home);
                }
                else
                {
                    any = true;
                }
            }

            if (any)
            {
                PhaseTime = move.Tell;
            }
            else if (PhaseTime >= move.Tell + move.Rest)
            {
                Over();
            }
        }

        // ---- close by -------------------------------------------------------------------------------------------------------

        void StartCuff()
        {
            _reached.Clear();
            _stepped = 0f;
            _held = Phase == WrightPhase.Cuff && Sly && _stageShown > 0 && Chance(_config.HoldShare)
                ? Mathf.Lerp(_config.HoldTime.x, _config.HoldTime.y, (float)_dice.NextDouble())
                : 0f;
            if (Phase == WrightPhase.CuffBack && _turnedAway)
            {
                _spared.Clear();
            }

            _turnedAway = false;
        }

        void TickCuff(float deltaTime)
        {
            WrightMove move = Move;
            BossTarget? near = Nearest(Position);
            if ((PhaseTime < move.Lock || HoldsBack) && near is BossTarget one)
            {
                Turn(Flat(one) - Position, HoldsBack ? move.TurnSpeed * 0.4f : move.TurnSpeed, deltaTime);
            }

            StepIn(near, move);
            float from = Mathf.Max(_before, CuffFrom), to = Mathf.Min(PhaseTime, CuffFrom + (CuffAngles.Length - 1) / CablewrightConfig.Rate);
            if (to >= from)
            {
                if (!_released)
                {
                    _released = true;
                    _events.Add(WrightEvent.Struck);
                }

                float start = PinAngle(from), end = PinAngle(to);
                foreach (BossTarget target in _targets)
                {
                    if (target.Alive && InCuff(target.Position, start, end) && _reached.Add(target.Id))
                    {
                        Vector2 off = Flat(target) - Position;
                        Strike(target, WrightBlow.Cuff, off.sqrMagnitude > 0.01f ? off.normalized : Facing, Position);
                    }
                }
            }

            bool back = Phase == WrightPhase.Cuff && CuffsBack;
            if (PhaseTime < move.Tell + move.Rest * (back ? 0.35f : 1f))
            {
                return;
            }

            if (back)
            {
                // Whoever has got round it gets the wheel, whoever still stands there the pin once more.
                Follow(GotRound(near) ? WrightPhase.Shove : WrightPhase.CuffBack);
                return;
            }

            Over();
        }

        /// <summary>It steps into the blow, body and pin alike, but not into whoever stands there.</summary>
        void StepIn(BossTarget? near, WrightMove move)
        {
            float gone = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CuffFrom - 0.1f, CuffLands + 0.03f, PhaseTime)) * _config.CuffStep, step = gone - _stepped;
            _stepped = gone;
            float room = near is BossTarget one ? Vector2.Distance(Flat(one), Position) - _config.BodyRadius - BodyWide - 0.1f : step;
            Position = Inside(Position + Facing * Mathf.Clamp(step, 0f, Mathf.Max(0f, room)));
        }

        bool GotRound(BossTarget? near) => near is BossTarget one && Vector2.Distance(Flat(one), Position) < _config.ShoveReach && Vector2.Angle(Facing, Flat(one) - Position) > 85f;

        float CuffFrom => Phase == WrightPhase.CuffBack ? _config.CuffBackFrom : _config.CuffFrom;
        float[] CuffAngles => Phase == WrightPhase.CuffBack ? _config.CuffBackAngles : _config.CuffAngles;

        /// <summary>When the pin comes past whoever is before it (take, s).</summary>
        float CuffLands
        {
            get
            {
                float[] angles = CuffAngles;
                float at = Nearest(Position) is BossTarget near ? Mathf.Clamp(AngleOf(Flat(near)), -45f, 45f) : 0f;
                for (int i = 1; i < angles.Length; i++)
                {
                    if ((angles[i - 1] - at) * (angles[i] - at) <= 0f)
                    {
                        return CuffFrom + (i - 1 + Mathf.InverseLerp(angles[i - 1], angles[i], at)) / CablewrightConfig.Rate;
                    }
                }

                return CuffFrom;
            }
        }

        /// <summary>Where the pin is in its cuff, in degrees from straight ahead (right is positive).</summary>
        float PinAngle(float time) => Read(CuffAngles, (time - CuffFrom) * CablewrightConfig.Rate);

        /// <summary>How far the wheel has gone round in a shove (degrees): from its back over its left.</summary>
        float WheelTurn(float time) => Read(_config.WheelAngles, (time - _config.WheelFrom) * CablewrightConfig.Rate);

        static float Read(float[] each, float frame)
        {
            frame = Mathf.Clamp(frame, 0f, each.Length - 1);
            int i = Mathf.Min((int)frame, each.Length - 2);
            return Mathf.Lerp(each[i], each[i + 1], frame - i);
        }

        /// <summary>In degrees from straight ahead, right is positive.</summary>
        float AngleOf(Vector2 at) => -Vector2.SignedAngle(Facing, at - Position);

        /// <summary>Whether the pin passes somebody here on its way between two angles.</summary>
        public bool InCuff(Vector3 position, float fromAngle, float toAngle)
        {
            var at = new Vector2(position.x, position.z);
            if (position.y >= 1.6f || Vector2.Distance(at, Position) > _config.CuffReach)
            {
                return false;
            }

            float angle = AngleOf(at);
            return angle <= Mathf.Max(fromAngle, toAngle) && angle >= Mathf.Min(fromAngle, toAngle);
        }

        /// <summary>Whether the wheel passes somebody here while it goes round from there to there (degrees).</summary>
        public bool InShove(Vector3 position, float fromTurn, float toTurn)
        {
            var at = new Vector2(position.x, position.z);
            float turn = TurnTo(at);
            return position.y < 1.8f && Vector2.Distance(at, Position) <= _config.ShoveReach
                && (turn <= toTurn + _config.WheelHalf && turn >= fromTurn - _config.WheelHalf || turn - 360f >= fromTurn - _config.WheelHalf);
        }

        /// <summary>How far round the wheel has to go to be there (0 to 360 degrees).</summary>
        float TurnTo(Vector2 at) => Mathf.Repeat(AngleOf(at) - 180f, 360f);

        /// <summary>How soon the wheel is there (s); -1 if it has gone by.</summary>
        float WheelComes(Vector2 at)
        {
            float turn = TurnTo(at) > 360f - _config.WheelHalf ? 0f : Mathf.Max(0f, TurnTo(at) - _config.WheelHalf);
            float[] angles = _config.WheelAngles;
            for (int i = 1; i < angles.Length; i++)
            {
                if (angles[i] >= turn)
                {
                    float left = Mathf.Max(_config.WheelFrom + (i - 1 + Mathf.InverseLerp(angles[i - 1], angles[i], turn)) / CablewrightConfig.Rate, _config.Shove.Tell) - PhaseTime;
                    return left >= 0f ? left / Pace : -1f;
                }
            }

            return -1f;
        }

        void TickShove()
        {
            WrightMove move = _config.Shove;
            _temper.Clear();
            _behind = 0f;
            _sinceShove = 0f;
            float from = _before;
            if (PhaseTime >= move.Tell && !_released)
            {
                _released = true;
                from = 0f; // whoever the wheel has met by now
                _spared.Clear();
                _events.Add(WrightEvent.Struck);
            }

            if (_released && from <= move.Tell + _config.ShoveTime)
            {
                float start = WheelTurn(from), end = WheelTurn(PhaseTime);
                foreach (BossTarget target in _targets)
                {
                    if (target.Alive && !Spared(target.Id) && InShove(target.Position, start, end))
                    {
                        Vector2 off = Flat(target) - Position;
                        Strike(target, WrightBlow.Shove, off.sqrMagnitude > 0.01f ? off.normalized : Facing, Position);
                    }
                }
            }

            if (PhaseTime >= move.Tell + _config.ShoveTime + move.Rest)
            {
                Over(-0.3f);
            }
        }

        void WatchBack(float deltaTime)
        {
            bool somebody = false;
            foreach (BossTarget target in _targets)
            {
                Vector2 off = Flat(target) - Position;
                somebody |= target.Alive && off.magnitude < _config.ShoveReach && Vector2.Angle(Facing, off) > 110f;
            }

            _behind = somebody && !IsOpen && !IsWinded && !IsUp ? _behind + deltaTime : 0f;
        }

        // ---- small things ---------------------------------------------------------------------------------------------------

        void Strike(BossTarget target, WrightBlow blow, Vector2 way, Vector2 from, int pin = -1, bool byEcho = false)
        {
            // A hump may come soon after something else, but nothing in the same moment, its echo's blows included.
            bool hump = blow == WrightBlow.Ripple;
            if (hump ? JustStruck(target.Id) : Spared(target.Id))
            {
                return;
            }

            _struckAt[target.Id] = _time;
            if (!hump)
            {
                _spared[target.Id] = Again;
            }

            _strikes.Add(new WrightStrike(target.Id, blow, way, from, pin, byEcho));
        }

        bool Spared(int id) => _spared.TryGetValue(id, out float left) && left > 0f || JustStruck(id);
        bool JustStruck(int id) => _struckAt.TryGetValue(id, out float at) && _time - at < SameMoment;

        /// <summary>Turns are taken: the one it did not go for last time, if there is another.</summary>
        void ChooseTarget()
        {
            if (TryWaiting(out int waits))
            {
                _target = waits;
                _meantAt[waits] = _time;
                return;
            }

            int other = -1, same = -1;
            foreach (BossTarget target in _targets)
            {
                if (!target.Alive)
                {
                    continue;
                }

                if (target.Id == _target)
                {
                    same = target.Id;
                }
                else if (other < 0 || Chance(0.5f))
                {
                    other = target.Id;
                }
            }

            _target = other >= 0 ? other : same;
        }

        bool TryTarget(out Vector2 at)
        {
            foreach (BossTarget target in _targets)
            {
                if (target.Id == _target && target.Alive)
                {
                    at = Flat(target);
                    return true;
                }
            }

            BossTarget? near = Nearest(Position);
            at = near != null ? Flat(near.Value) : default;
            return near != null;
        }

        BossTarget? Nearest(Vector2 to)
        {
            BossTarget? best = null;
            float gap = float.MaxValue;
            foreach (BossTarget target in _targets)
            {
                float far = (Flat(target) - to).sqrMagnitude;
                if (target.Alive && far < gap)
                {
                    gap = far;
                    best = target;
                }
            }

            return best;
        }

        /// <summary>The way to its pin, or between its two.</summary>
        Vector2 ToPins()
        {
            Vector2 sum = Vector2.zero;
            foreach (WrightPin pin in _pins)
            {
                if (pin.Holds)
                {
                    sum += (pin.Position - Position).normalized;
                }
            }

            return sum.sqrMagnitude > 0.05f ? sum : Facing;
        }

        void Turn(Vector2 toward, float speed, float deltaTime)
        {
            if (toward.sqrMagnitude < 0.0001f)
            {
                return;
            }

            float now = Mathf.Atan2(Facing.x, Facing.y) * Mathf.Rad2Deg, wanted = Mathf.Atan2(toward.x, toward.y) * Mathf.Rad2Deg;
            float next = Mathf.MoveTowardsAngle(now, wanted, speed * deltaTime) * Mathf.Deg2Rad;
            Facing = new Vector2(Mathf.Sin(next), Mathf.Cos(next));
        }

        void Go(Vector2 velocity, float deltaTime)
        {
            Vector2 before = Position, to = Position + velocity * deltaTime, off = to - _middle;
            float most = _radius - _config.EdgeSelf;
            if (off.magnitude > most)
            {
                to = _middle + off.normalized * most;
                _sideLeft = 0f;
            }

            Position = to;
            Vector2 gone = deltaTime > 0f ? (Position - before) / deltaTime : Vector2.zero;
            Walking = new Vector2(Vector2.Dot(gone, new Vector2(Facing.y, -Facing.x)), Vector2.Dot(gone, Facing));
        }

        /// <summary>The nearest place to that on its ground.</summary>
        Vector2 Inside(Vector2 at) => _middle + Vector2.ClampMagnitude(at - _middle, _radius - _config.EdgeSelf);

        /// <summary>How far it is from a place inside to a circle round the middle.</summary>
        float ToEdge(Vector2 from, Vector2 way, float radius)
        {
            Vector2 off = from - _middle;
            float b = Vector2.Dot(off, way), c = off.sqrMagnitude - radius * radius;
            float root = b * b - c;
            return root <= 0f ? 0.5f : Mathf.Max(0.5f, -b + Mathf.Sqrt(root));
        }

        bool Chance(float share) => _dice.NextDouble() < share;
        static Vector2 Flat(BossTarget target) => new Vector2(target.Position.x, target.Position.z);
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <summary>How far a place is from the line between two others.</summary>
        public static float OffLine(Vector2 at, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a;
            float t = way.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(at - a, way) / way.sqrMagnitude) : 0f;
            return Vector2.Distance(at, a + way * t);
        }
    }
}
