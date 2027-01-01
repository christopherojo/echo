using System;
using System.Collections.Generic;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The timing, movement and decisions of the Lantern Keeper, engine-free. He holds on: first to every stroke (its light stays in the air
    /// and cuts once more), then to the two of them (hooks and a chain), then to the moment (the light in the middle of the hall). At the end of
    /// each part he draws more out of the crown and grows, and at last his echo tears itself out of him and is fought alone. His health comes in
    /// pieces, two for each part, at most one for each time he is opened. One rule from beginning to end: every blow that reaches him counts
    /// a little, and while his light is out he is open and it counts several times as much. After three parts it looks as if he were dead; his
    /// echo is the last stage, with a full bar again. Places are x and z from the middle of the floor.
    /// </summary>
    public sealed partial class KeeperBrain
    {
        /// <summary>Two for each part.</summary>
        public const int AllPieces = 8;

        /// <summary>So many points the crown over his head has.</summary>
        public const int CrownPoints = 6;

        /// <summary>A blow reaches the near side of somebody, not only the spot between their feet.</summary>
        const float BodyReach = 0.25f;

        readonly LanternKeeperConfig _config;
        readonly float _radius;
        readonly int _seed;
        readonly List<KeeperHit> _hits = new List<KeeperHit>();
        readonly List<KeeperEvent> _events = new List<KeeperEvent>();
        readonly Dictionary<int, Vector2> _lastSeen = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> _step = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> _going = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> _pull = new Dictionary<int, Vector2>();
        readonly Dictionary<int, float> _alone = new Dictionary<int, float>();
        readonly HashSet<int> _caught = new HashSet<int>();
        readonly int[] _done = new int[Enum.GetValues(typeof(KeeperAct)).Length];
        readonly int[] _opened = new int[Enum.GetValues(typeof(KeeperOpening)).Length];
        System.Random _random;
        IReadOnlyList<BossTarget> _players = Array.Empty<BossTarget>();

        /// <summary>Those of them who are on their feet: nobody else is ever a target, or a second player.</summary>
        readonly List<BossTarget> _standing = new List<BossTarget>();
        float _pause;
        float _before;
        float _openEnds;
        float _sideWay = 1f;
        bool _pieceFell;
        bool _turnsOn;
        bool _follows;
        float _sinceBorne;
        int _striker = -1;
        Vector2 _givesWay;
        KeeperAct _last;
        int _inARow;
        float _pace = 1f;
        float _weary;
        bool _checked;

        public KeeperBrain(LanternKeeperConfig config, float radius, int seed = 1)
        {
            _config = config;
            _radius = radius;
            _seed = seed;
            HomeHeading = 48f;
            _marks[0] = ShareAfter(KeeperPart.Pole);
            _marks[1] = ShareAfter(KeeperPart.Hooks);
            Home = Way(HomeHeading) * (radius - 0.6f);
            Reset();
        }

        public KeeperStage Stage { get; private set; }
        public KeeperPart Part { get; private set; }
        public KeeperAct Act { get; private set; }

        /// <summary>How long he has been doing it (s).</summary>
        public float Time { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Velocity { get; private set; }

        /// <summary>Degrees, 0 toward +z.</summary>
        public float Heading { get; private set; }
        public Vector2 Forward => Way(Heading);
        public Vector2 Right => new Vector2(Forward.y, -Forward.x);
        public IReadOnlyList<KeeperEvent> Events => _events;

        /// <summary>He fights as against two or more: his strength and his rhythm. It may be so with only one there (<see cref="Difficulty"/>).</summary>
        public bool Together => Difficulty.Together(_players.Count);

        /// <summary>Two are really there and on their feet: for whatever takes two of them.</summary>
        public bool Pair => _standing.Count > 1;

        /// <summary>The usual length of the wind-up that runs now, if it is a short one, else 0 (s): it isn't made any shorter.</summary>
        public float Tell => Act == KeeperAct.Prod && Time < KeeperMoves.ProdFrom ? KeeperMoves.ProdFrom : Act == KeeperAct.Dance && Time < KeeperMoves.Dance[0].x ? KeeperMoves.Dance[0].x : 0f;
        public int TargetId { get; private set; } = -1;

        /// <summary>Pieces of his health still left.</summary>
        public int Pieces { get; private set; }

        /// <summary>What is left of the next piece (0 to 1).</summary>
        public float PieceLeft { get; private set; }

        /// <summary>Pieces of the last stage: nobody knows of it until his echo stands there.</summary>
        const int EchoPieces = 2;

        /// <summary>
        /// What his bar shows (0 to 1): every blow that counts moves it, wherever it lands. It is empty when the third part is over; then his echo
        /// comes, and it fills up to full again.
        /// </summary>
        public float Share
        {
            get
            {
                if (Pieces <= 0)
                {
                    return 0f;
                }

                float left = Left(Pieces - 1) + PieceLeft * _config.Weight(PartOf(Pieces));
                return Part != KeeperPart.Echo ? Mathf.Max(0f, left - Left(EchoPieces)) / (Left(AllPieces) - Left(EchoPieces))
                    : left / Left(EchoPieces) * (Act == KeeperAct.Tear ? Mathf.SmoothStep(0f, 1f, (Time - KeeperMoves.TearsOut - 0.3f) / (KeeperMoves.Tear - KeeperMoves.TearsOut - 0.7f)) : 1f);
            }
        }

        /// <summary>Where something new begins on his bar (0 to 1): where two of the three parts end, or half of his echo.</summary>
        public IReadOnlyList<float> Marks => Part == KeeperPart.Echo ? _echoMarks : _marks;

        readonly float[] _marks = new float[2], _echoMarks = { 0.5f };

        /// <summary>What is left on his bar when a part ends (0 to 1).</summary>
        public float ShareAfter(KeeperPart part) => part >= KeeperPart.Crown ? 0f : (Left(AllPieces - 2 * ((int)part + 1)) - Left(EchoPieces)) / (Left(AllPieces) - Left(EchoPieces));

        /// <summary>It looks as if he were dead, and his bar isn't seen any more.</summary>
        public bool LooksDead => Act == KeeperAct.FalseEnd && Time >= KeeperMoves.GoesDark || Act == KeeperAct.Tear && Time < KeeperMoves.TearsOut;

        /// <summary>The part whose piece is the next one, with so many left.</summary>
        static KeeperPart PartOf(int pieces) => (KeeperPart)Mathf.Clamp((AllPieces - pieces) / 2, 0, (int)KeeperPart.Echo);

        float Left(int pieces)
        {
            float sum = 0f;
            for (int i = 1; i <= pieces; i++)
            {
                sum += _config.Weight(PartOf(i));
            }

            return sum;
        }

        /// <summary>How far the part he fights in now is (0 to 1): what they have taken of its two pieces.</summary>
        public float Spent => Pieces <= 0 ? 1f : Mathf.Clamp01(1f - (Pieces - (AllPieces - 2 * ((int)Part + 1)) - 1 + PieceLeft) * 0.5f);

        /// <summary>How many times as fast this attack runs. The first cut of the dance is as short as it may be.</summary>
        public float Pace => Act == KeeperAct.Dance && Time < KeeperMoves.Dance[0].x ? 1f : _pace;

        /// <summary>Points struck out of the crown since he last drew from it: then they come back.</summary>
        public int PointsGone => Mathf.Clamp(AllPieces - 2 * (int)Part - Pieces, 0, 2);

        public KeeperOpening Opening { get; private set; }
        public bool IsOpen => Act == KeeperAct.Open && Time >= OpensAfter;
        /// <summary>His light is out, so blows count in full: from the moment it goes out.</summary>
        public bool IsDark => Act == KeeperAct.Open;
        public float OpenLeft => Act == KeeperAct.Open ? Mathf.Max(0f, _openEnds - Time) : 0f;

        /// <summary>A blow on him means something: always while he fights, unless he lies there, is high up, or outside.</summary>
        public bool CanBeStruck => Stage == KeeperStage.Fight && Act != KeeperAct.FalseEnd && Act != KeeperAct.Tear && Lift < 2.4f && !IsOutside;

        /// <summary>He is becoming somebody else, and loses no piece in it.</summary>
        public bool IsChanging => Act == KeeperAct.Break || Act == KeeperAct.Rise || Act == KeeperAct.Tear;

        /// <summary>How long that takes, and when he begins to grow in it (s).</summary>
        float ChangeTakes => Act == KeeperAct.Break ? KeeperMoves.Break : Act == KeeperAct.Rise ? KeeperMoves.Rise : KeeperMoves.Tear;
        float ChangeGrows => Act == KeeperAct.Break ? 0.7f : Act == KeeperAct.Rise ? 1f : KeeperMoves.TearsOut;

        /// <summary>How strongly he draws from the crown (0 to 1). Nothing of it hurts anybody.</summary>
        public float Drawing => Act == KeeperAct.FalseEnd ? Mathf.Clamp01((Time - KeeperMoves.PulledAt) / 0.4f)
            : IsChanging ? Mathf.Clamp01(Time / 0.4f + (Act == KeeperAct.Tear ? 1f : 0f)) * Mathf.Clamp01((ChangeTakes - Time) / 0.5f) : 0f;

        /// <summary>How far he has grown into the part that begins (0 to 1).</summary>
        public float Grown => IsChanging ? Mathf.SmoothStep(0f, 1f, (Time - ChangeGrows) / (ChangeTakes - ChangeGrows - 0.4f)) : 1f;

        /// <summary>How large he is; his echo, while that is the one they fight. Everything he reaches with grows with him.</summary>
        public float Size => IsChanging ? Mathf.Lerp(_config.SizeOf(Part - 1), _config.SizeOf(Part), Grown) : _config.SizeOf(Part);

        /// <summary>The great echo has burst, and nothing of it is left.</summary>
        public bool HasBurst => Stage == KeeperStage.Over || Act == KeeperAct.Fall && Time >= KeeperMoves.ShatterAt;

        /// <summary>How often he has done it, and been opened by it, for tests and tuning.</summary>
        public int Times(KeeperAct act) => _done[(int)act];
        public int Times(KeeperOpening opening) => _opened[(int)opening];

        /// <summary>The only thing he does, once he can (for tests).</summary>
        public KeeperAct? Wanted { get; set; }

        /// <summary>Where he hangs up the last lamp, and the way he looks there.</summary>
        public Vector2 Home { get; set; }
        public float HomeHeading { get; set; }

        /// <summary>How many of the lamps round the hall have turned violet (0 to 1); at the end they turn back.</summary>
        public float LampsTurned { get; private set; }

        /// <summary>He has become the other one.</summary>
        public bool Unveiled { get; private set; }

        // ---- Beginning and end ----------------------------------------------------------------------------------------------

        /// <param name="there">He already waits for them as the other one.</param>
        /// <param name="part">They have come this far before: he waits at the beginning of it.</param>
        public void Reset(bool there = false, KeeperPart part = KeeperPart.Pole)
        {
            _hits.Clear();
            _events.Clear();
            _lastSeen.Clear();
            _step.Clear();
            _going.Clear();
            _pull.Clear();
            _alone.Clear();
            Array.Clear(_done, 0, _done.Length);
            Array.Clear(_opened, 0, _opened.Length);
            _random = new System.Random(_seed);
            _rowDice = new System.Random(_seed ^ 0x2F5B);
            Chain.End();
            Stage = KeeperStage.Away;
            Part = part;
            Pieces = AllPieces - 2 * (int)part;
            PieceLeft = 1f;
            TargetId = -1;
            Wanted = null;
            Velocity = Vector2.zero;
            Unveiled = there;
            LampsTurned = there ? 1f : 0f;
            Position = there ? new Vector2(0f, _radius * 0.3f) : Home;
            Heading = there ? 180f : HomeHeading;
            _pause = _openEnds = _sinceBorne = 0f;
            _temper.Clear();
            _waits.Clear();
            _calledFor.Clear();
            _turnsOn = _follows = false;
            _striker = _helper = _onTheirOwn = -1;
            _givesWay = Vector2.zero;
            _inARow = 0;
            _last = KeeperAct.Idle;
            _weary = _lastHang = 0f;
            ClearPole();
            ClearHooks();
            ClearCrown();
            Clearness = part == KeeperPart.Crown ? 0.25f : 0f;
            ClearEcho();
            ClearWiles();
            ClearSelf();
            _roused = false;
            _awayRest = _config.AwayFirst;
            LiesThere(HomeHeading);
            Do(KeeperAct.Idle);
        }

        /// <summary>The party has come.</summary>
        /// <param name="again">They have been here before: no entrance.</param>
        /// <param name="part">Then the fight begins with this part.</param>
        public void Begin(bool again, KeeperPart part = KeeperPart.Pole)
        {
            Reset(there: again, again ? part : KeeperPart.Pole);
            if (again)
            {
                StartFight();
            }
            else
            {
                Stage = KeeperStage.Arrive;
                Do(KeeperAct.HangLamp);
            }
        }

        /// <summary>It was over before the party left the game: he lies there, and nothing of it happens again.</summary>
        public void StayBeaten()
        {
            Reset(there: true, KeeperPart.Echo);
            Pieces = 0;
            PieceLeft = 0f;
            LampsTurned = 0f;
            Stage = KeeperStage.Over;
        }

        /// <summary>He has come and greeted them already, somewhere else in the stage: here he only changes, before their eyes.</summary>
        public void Unveil(Vector2 at, float heading)
        {
            Reset();
            Position = at;
            Heading = heading;
            Stage = KeeperStage.Arrive;
            Do(KeeperAct.Unveil);
        }

        /// <summary>Whatever is left of his coming is left out.</summary>
        public void SkipArrival()
        {
            if (Stage == KeeperStage.Arrive)
            {
                // The next step is its last one, so that everybody hears of it as usual.
                Do(KeeperAct.Unveil);
                Time = KeeperMoves.Unveil;
            }
        }

        void StartFight()
        {
            Stage = KeeperStage.Fight;
            Unveiled = true;
            LampsTurned = 1f;
            Say(KeeperEventKind.FightBegan);
            Stalk(0.9f);
        }

        /// <summary>For tests and for looking at one part: the fight has already come this far.</summary>
        public void SkipTo(KeeperPart part, int fewer = 0)
        {
            Reset(there: true, part);
            StartFight();
            Pieces -= fewer;
            _roused = IsLast;
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        /// <summary>One step. The players it returns are caught.</summary>
        public IReadOnlyList<KeeperHit> Tick(float dt, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _events.Clear();
            _players = players;
            WhoStands();
            if (dt <= 0f || Stage == KeeperStage.Away)
            {
                _pull.Clear();
                return _hits;
            }

            See(dt);
            _pull.Clear();
            _manTime += HasMan && !IsStillHeld ? dt : 0f;
            _before = Time;
            Time += Goes(dt * Pace);
            Velocity = Vector2.zero;
            GiveWay(dt);
            TickAct(dt);
            if (Stage == KeeperStage.Fight)
            {
                TickArcs(dt);
                TickTie(dt);
                TickLamps(dt);
                TickOutline(dt);
                TickAround(dt);
                TickSelf(dt);
            }

            return _hits;
        }

        /// <summary>Somebody who goes down is nobody's target from that moment on: whatever he is doing, he turns to another.</summary>
        void WhoStands()
        {
            _standing.Clear();
            BossTarget? nearest = null;
            bool there = false;
            foreach (BossTarget player in _players)
            {
                if (!player.Alive)
                {
                    continue;
                }

                _standing.Add(player);
                there |= player.Id == TargetId;
                nearest = nearest == null || (Flat(player) - Position).sqrMagnitude < (Flat(nearest.Value) - Position).sqrMagnitude ? player : nearest;
            }

            if (!there && TargetId >= 0)
            {
                TargetId = nearest?.Id ?? -1;
            }

            _temper.Standing = _standing.Count;
            BossPrey.Helps(_players, out _helper);
        }

        void See(float dt)
        {
            foreach (BossTarget player in _players)
            {
                Vector2 at = Flat(player);
                Vector2 step = _lastSeen.TryGetValue(player.Id, out Vector2 last) ? Vector2.ClampMagnitude(at - last, 14f * dt) : Vector2.zero;
                _step[player.Id] = step - PullOn(player.Id);
                _going[player.Id] = _going.TryGetValue(player.Id, out Vector2 before) ? Vector2.Lerp(before, step / dt, 1f - Mathf.Exp(-18f * dt)) : Vector2.zero;
                _lastSeen[player.Id] = at;
                _alone[player.Id] = _alone.TryGetValue(player.Id, out float alone) && player.Alive ? alone + dt : 0f;
                _waits[player.Id] = _waits.TryGetValue(player.Id, out float waits) && player.Alive ? waits + dt : 0f;
                Minds(player, dt);
            }

            Remember(dt);
        }

        void TickAct(float dt)
        {
            switch (Act)
            {
                case KeeperAct.Idle:
                    LampsTurned = Stage == KeeperStage.Over ? Mathf.MoveTowards(LampsTurned, 0f, dt / 2f) : LampsTurned;
                    break;
                case KeeperAct.HangLamp:
                    if (Passed(KeeperMoves.LampHangs))
                    {
                        Say(KeeperEventKind.LampHung);
                    }

                    After(KeeperMoves.HangLamp, KeeperAct.TurnRound);
                    break;
                case KeeperAct.TurnRound:
                    // He turns to the hall and takes a step out into it.
                    Heading = HomeHeading + 180f * Mathf.SmoothStep(0f, 1f, Time / KeeperMoves.TurnRound);
                    Walk(Forward * (Time > KeeperMoves.TurnRound * 0.6f ? 1f : 0f), dt);
                    After(KeeperMoves.TurnRound, KeeperAct.Greet);
                    break;
                case KeeperAct.Greet:
                    Face(Between(), 60f, dt);
                    After(KeeperMoves.Greet, KeeperAct.Unveil);
                    break;
                case KeeperAct.Unveil:
                    TickUnveil();
                    break;
                case KeeperAct.Stalk:
                    TickStalk(dt);
                    break;
                case KeeperAct.Open:
                    if (Passed(OpensAfter))
                    {
                        Say(KeeperEventKind.Opened, (int)Opening);
                    }

                    if (Time >= _openEnds)
                    {
                        Say(KeeperEventKind.Closed, (int)Opening);
                        CloseUp();
                    }

                    break;
                case KeeperAct.Rally:
                    if (Time >= RallyTime)
                    {
                        Stalk(0f);
                        if (Part >= KeeperPart.Crown && (FallsDown || Opening == KeeperOpening.Worn))
                        {
                            _weary = _config.WearyTime;
                            _pause = Mathf.Max(_pause, _weary);
                        }
                    }

                    break;
                default:
                    if (Part == KeeperPart.Pole)
                    {
                        TickPole(dt);
                    }
                    else if (Part == KeeperPart.Hooks)
                    {
                        TickHooks(dt);
                    }
                    else if (Part == KeeperPart.Crown)
                    {
                        TickCrown(dt);
                    }
                    else
                    {
                        TickEcho(dt);
                    }

                    break;
            }
        }

        void TickUnveil()
        {
            const float first = 1.7f;
            LampsTurned = Mathf.Clamp01((Time - first) / (KeeperMoves.UnveilChange - first));
            if (Passed(KeeperMoves.HatDown))
            {
                Say(KeeperEventKind.HatOff);
            }

            if (Passed(KeeperMoves.UnveilChange))
            {
                Unveiled = true;
                Say(KeeperEventKind.Changed);
            }

            if (Time >= KeeperMoves.Unveil)
            {
                StartFight();
            }
        }

        // ---- Struck ---------------------------------------------------------------------------------------------------------

        float OpensAfter => FallsDown ? KeeperMoves.TripOpens : KeeperMoves.ReelOpens;

        /// <summary>
        /// A blow of theirs has put him down on one knee, and he is out of breath: his legs were taken away, or something came back into the
        /// great echo's breast. When only a piece of the crown has worn away he stays on his feet: nobody would see why he falls.
        /// </summary>
        public bool FallsDown => Opening == KeeperOpening.Trip || Part == KeeperPart.Echo && Opening != KeeperOpening.Worn;

        /// <summary>He has his breath back in a moment; until then he goes slowly, bent, and on his feet.</summary>
        public bool IsWeary => Act == KeeperAct.Stalk && _weary > 0f;
        float RallyTime => FallsDown ? KeeperMoves.TripEnd : Part >= KeeperPart.Crown ? KeeperMoves.CrownRally : KeeperMoves.Rally;

        float OpenFor(KeeperOpening opening) => opening switch
        {
            KeeperOpening.Lantern => _config.OpenLantern,
            KeeperOpening.Burst => _config.OpenBurst,
            KeeperOpening.Both => _config.OpenBoth,
            KeeperOpening.One => _config.OpenOne,
            KeeperOpening.Dance => _config.OpenDance,
            KeeperOpening.Trip => _config.OpenTrip,
            KeeperOpening.Beam => _config.OpenBeam,
            KeeperOpening.Grasp => _config.OpenGrasp,
            KeeperOpening.Lamp => _config.OpenLamp,
            KeeperOpening.Worn => _config.AfterPiece,
            KeeperOpening.Stuck => _config.OpenStuck,
            KeeperOpening.Caught => _config.OpenCaught,
            KeeperOpening.Mirrored => _config.OpenMirrored,
            KeeperOpening.HalfMirrored => _config.OpenHalfMirrored,
            KeeperOpening.Missed => _config.OpenMissed,
            KeeperOpening.Strained => _config.OpenStrained,
            _ => _config.OpenFlail,
        };

        /// <param name="longer">On top of what this opening always lasts (s).</param>
        void OpenUp(KeeperOpening opening, float longer = 0f)
        {
            Opening = opening;
            _opened[(int)opening]++;
            _pieceFell = false;
            _temper.Clear();
            // After a long row he pays longer for a leap into the empty floor. What they have done to him themselves always lasts the same.
            _openEnds = OpensAfter + OpenFor(opening) * (opening == KeeperOpening.Missed ? Chain.OpenShare : 1f) + longer;
            Chain.End();
            _mirrors.Clear();
            BreakPasts();
            BreakSelf();
            Disturbed();
            Do(KeeperAct.Open);
        }

        /// <summary>After two pieces he draws from the crown and fights in another way; after the last two his echo bursts.</summary>
        void CloseUp()
        {
            if (Pieces <= 0)
            {
                Stage = KeeperStage.Falling;
                ClearEcho();
                LiesDownNow();
                Say(KeeperEventKind.Falls);
                Do(KeeperAct.Fall);
                return;
            }

            if (IsLast && !_roused)
            {
                _roused = true;
                _awayRest = _config.AwayFirst;
                Do(KeeperAct.Rouse);
                Say(KeeperEventKind.Winds, (int)KeeperAct.Rouse);
                return;
            }

            if (Pieces > AllPieces - 2 * ((int)Part + 1))
            {
                Do(KeeperAct.Rally);
                return;
            }

            NextPart();
        }

        void NextPart()
        {
            Chain.End();
            ClearPole();
            ClearHooks();
            ClearCrown();
            BreakSelf();
            _cameInThisPart = false;
            Part++;
            Do(Part == KeeperPart.Hooks ? KeeperAct.Break : Part == KeeperPart.Crown ? KeeperAct.Rise : KeeperAct.Tear);
            Say(KeeperEventKind.Draws, (int)Part);
        }

        /// <summary>He stands in his new size.</summary>
        void SayGrown()
        {
            if (Passed(ChangeTakes - 0.4f))
            {
                Say(KeeperEventKind.Grown, (int)Part);
            }
        }

        /// <summary>A blow has reached him.</summary>
        /// <param name="way">Where it was going (x, z).</param>
        /// <param name="above">A plunging one.</param>
        /// <param name="counted">What of it goes off his crown.</param>
        /// <param name="heavy">It puts out more than one flame.</param>
        public KeeperAnswer Strike(int player, Vector2 way, bool above, float damage, out float counted, bool heavy = false)
        {
            counted = 0f;
            if (!CanBeStruck)
            {
                return KeeperAnswer.Past;
            }

            if (IsDark)
            {
                counted = Hurt(damage * _config.OpenShare);
                return KeeperAnswer.Cut;
            }

            // Shut: from every side the same.
            counted = Hurt(damage * _config.ShutShare);
            _temper.Add(player, IsChanging || Act == KeeperAct.Rally || Act == KeeperAct.Rouse ? 0f : 1f);
            _sinceBorne = 0f;
            _striker = player;
            if (IsDark || Act == KeeperAct.FalseEnd)
            {
                // That was the end of a piece.
                return KeeperAnswer.Cut;
            }

            if (above)
            {
                return KeeperAnswer.Points;
            }

            // In the floor the lantern is out of his hands: only a blow on the lantern itself puts it out.
            if (Act != KeeperAct.Stamp && PutOut(heavy))
            {
                return KeeperAnswer.Touched;
            }

            _givesWay += way.sqrMagnitude > 0.0001f ? way.normalized * _config.GivesWay : Vector2.zero;
            return KeeperAnswer.Grazed;
        }

        /// <summary>He is on his feet, and a blow moves him by a hand's breadth.</summary>
        void GiveWay(float dt)
        {
            Vector2 now = _givesWay * (1f - Mathf.Exp(-16f * dt));
            _givesWay -= now;
            if (Act != KeeperAct.BeamStart && Act != KeeperAct.Beam && Act != KeeperAct.FalseEnd && Act != KeeperAct.Away && Act != KeeperAct.Leap && Act != KeeperAct.Pounce)
            {
                Position = Kept(Position + now);
            }

            _sinceBorne += dt;
            if (_sinceBorne > _config.PatienceRests)
            {
                _temper.Clear();
            }
        }

        /// <summary>A piece that has just fallen, or his becoming somebody else, never costs him the next piece as well.</summary>
        float Hurt(float damage)
        {
            if (Pieces <= 0)
            {
                return 0f;
            }

            // For three and four he has more of it, and nothing else.
            float strength = _config.PieceStrength(Together, Part) * (1f + BossNumbers.MoreForEach * Difficulty.BeyondTwo(_players.Count)), before = PieceLeft;
            float leaves = IsChanging || Act == KeeperAct.Rouse || IsDark && _pieceFell ? Mathf.Min(before, 0.05f) : 0f;
            PieceLeft = Mathf.Max(leaves, PieceLeft - BossNumbers.Taken(damage) / strength);
            float counted = (before - PieceLeft) * strength;
            if (PieceLeft <= 0f && Part == KeeperPart.Crown && Pieces == EchoPieces + 1)
            {
                Pieces--;
                PieceLeft = 1f;
                Say(KeeperEventKind.PieceFell, AllPieces - 1 - Pieces);
                SeemsOver();
            }
            else if (PieceLeft <= 0f)
            {
                if (!IsDark)
                {
                    OpenUp(KeeperOpening.Worn);
                }

                _pieceFell = true;
                Pieces--;
                PieceLeft = Pieces > 0 ? 1f : 0f;
                _openEnds = Mathf.Min(_openEnds, Time + _config.AfterPiece);
                Say(KeeperEventKind.PieceFell, AllPieces - 1 - Pieces);
            }

            return counted;
        }

        /// <summary>
        /// One of his blows has been parried. Only the great one of each attack opens him: the lantern as it comes back, the last cut, the stroke he
        /// waits before, the lantern's last and fastest round. Every other parry stops the blow and no more, and he goes on.
        /// </summary>
        /// <param name="past">Which echo of a beaten boss struck it.</param>
        public void Parried(KeeperBlow blow, int player, int past = -1)
        {
            if (blow == KeeperBlow.Past)
            {
                ParriedPast(past);
                return;
            }

            if (blow == KeeperBlow.Self)
            {
                BreakSelf();
                return;
            }

            if (Stage != KeeperStage.Fight || Act == KeeperAct.Open)
            {
                return;
            }

            switch (blow)
            {
                case KeeperBlow.Lantern when Act == KeeperAct.SwingBack:
                    OpenUp(KeeperOpening.Lantern);
                    break;
                case KeeperBlow.LastCut:
                    OpenUp(KeeperOpening.Dance);
                    break;
                case KeeperBlow.Flail when NextStroke < 0f:
                    OpenUp(KeeperOpening.Flail);
                    break;
                case KeeperBlow.Hook:
                case KeeperBlow.Fetch:
                    ParriedHook(player);
                    break;
                case KeeperBlow.Cast when Act == KeeperAct.Cast:
                    OpenUp(KeeperOpening.Lantern);
                    break;
                case KeeperBlow.Reap when ReapRound(Time) == KeeperMoves.ReapRounds - 1:
                    OpenUp(KeeperOpening.Caught);
                    break;
                case KeeperBlow.Mirror:
                    ParriedMirror(player);
                    break;
                case KeeperBlow.Lantern:
                case KeeperBlow.Prod:
                case KeeperBlow.Cut:
                case KeeperBlow.Flail:
                case KeeperBlow.Reap:
                    _checked = true;
                    Say(KeeperEventKind.Checked, (int)blow);
                    break;
            }
        }

        // ---- Between two attacks --------------------------------------------------------------------------------------------

        /// <param name="turns">He goes for the other one at once.</param>
        void Stalk(float more, bool turns = false)
        {
            Vector2 pause = Part == KeeperPart.Pole ? _config.PolePause : Part == KeeperPart.Hooks ? _config.HooksPause : Part == KeeperPart.Crown ? _config.CrownPause : _config.EchoPause;
            _pause = BossNumbers.Rest(Mathf.Lerp(pause.x, pause.y, Roll()) * (IsLast ? _config.LastPauses : 1f) + (Together ? 0f : _config.AlonePause) + (OneIsDown ? _config.DownPause : SomeStand ? _config.DownPauseMany : 0f)) + more;
            _sideWay = Roll() < 0.5f ? 1f : -1f;
            _weary = 0f;
            int before = TargetId;
            ChooseTarget();
            _follows = turns;
            if (turns)
            {
                _pause = 0f;
                _next = KeeperAct.Flail;
                _chase = 0f;
                foreach (BossTarget player in _standing)
                {
                    TargetId = player.Id != before ? player.Id : TargetId;
                }

                TargetId = _helper >= 0 ? _helper : Beyond > 0 ? OtherThan(before).Id : TargetId;
            }

            Do(KeeperAct.Stalk);
        }

        void TickStalk(float dt)
        {
            _pause -= dt;
            _weary -= dt;
            if (!TryFind(TargetId, out BossTarget target) || !target.Alive)
            {
                ChooseTarget();
                if (!TryFind(TargetId, out target))
                {
                    return;
                }
            }

            if (RowIsLost() || AnswersWhoeverDrinks())
            {
                return;
            }

            WaitsForHisEcho();
            bool usesHisLight = Part == KeeperPart.Crown && _pause <= 0f && (_next == KeeperAct.BeamStart || _next == KeeperAct.LightLamp || _next == KeeperAct.Grasp);
            if (_temper.IsOver(_config.PatienceOf(Together)) && Wanted == null && !usesHisLight && !TakesHisTime)
            {
                HasEnough();
                return;
            }

            switch (Part)
            {
                case KeeperPart.Pole:
                    StalkWithPole(target, dt);
                    break;
                case KeeperPart.Hooks:
                    StalkWithHooks(target, dt);
                    break;
                case KeeperPart.Echo:
                    StalkAsEcho(target, dt);
                    break;
                default:
                    StalkInTheAir(target, dt);
                    break;
            }
        }

        /// <summary>They have struck at him while he was shut, over and over: what he does against whoever stays that near.</summary>
        void HasEnough()
        {
            // Of one or two whoever struck last; of more whoever has done the most of it.
            int most = _temper.Who;
            _temper.Clear();
            if (TryFind(most >= 0 ? most : _striker, out BossTarget striker) && striker.Alive)
            {
                TargetId = striker.Id;
            }

            Attack(Part == KeeperPart.Pole ? KeeperAct.Ward : Part == KeeperPart.Hooks ? KeeperAct.Snatch : Part == KeeperPart.Echo ? KeeperAct.Stomp : KeeperAct.Flail);
        }

        /// <summary>
        /// Whoever has cut an arc, then whoever he has left alone for long, then whoever is near. Among three or four, before all of them, whoever
        /// helps somebody up: the only one of two has him after them all that time as well.
        /// </summary>
        void ChooseTarget()
        {
            float best = float.MinValue;
            int guarded = ClosestToALamp();
            TargetId = -1;
            foreach (BossTarget player in _players)
            {
                if (!player.Alive)
                {
                    continue;
                }

                float alone = _alone.TryGetValue(player.Id, out float time) ? time : 0f;
                float score = (Beyond > 0 ? WaitsFor(player.Id) : alone) * 0.5f - (Flat(player) - Position).magnitude * 0.25f + (alone > LeavesAlone ? 60f : 0f) + (player.Id == _cutter ? 40f : 0f) + (player.Id == guarded ? 30f : 0f)
                    + (player.Id == _helper ? 120f : 0f);
                if (score > best)
                {
                    best = score;
                    TargetId = player.Id;
                }
            }

            _cutter = -1;
        }

        void Attack(KeeperAct act)
        {
            _turnsOn = !HasRows && Pair && !_follows && Wanted == null && Roll() < _config.TurnsOnOther;
            _follows = false;
            if (act != KeeperAct.SwingBack || !HasRows)
            {
                // In a row a swing that comes back is still the same one.
                _inARow = act == _last ? _inARow + 1 : 1;
                _last = act;
            }

            if (!_links)
            {
                Counts(act);
            }

            TakesTurns(act);
            Do(act);
            ChoosesItsEnd(act);
            Say(KeeperEventKind.Winds, (int)act);
            ComesAlong(act);
        }

        /// <summary>One of several by their weights; never the same one three times.</summary>
        KeeperAct? Pick(params (KeeperAct Act, float Weight)[] from)
        {
            if (Wanted != null)
            {
                return Array.Exists(from, one => one.Act == Wanted && one.Weight > 0f) ? Wanted : null;
            }

            float sum = 0f;
            for (int i = 0; i < from.Length; i++)
            {
                if (from[i].Act == _last)
                {
                    from[i].Weight *= _inARow >= 2 ? 0f : 0.45f;
                }

                sum += from[i].Weight;
            }

            float roll = Roll() * sum;
            foreach ((KeeperAct act, float weight) in from)
            {
                roll -= weight;
                if (weight > 0f && roll <= 0f)
                {
                    return act;
                }
            }

            return null;
        }

        // ---- Small things ---------------------------------------------------------------------------------------------------

        void Do(KeeperAct act)
        {
            Act = act;
            Time = _before = 0f;
            float winds = WindsUp(act);
            _pace = winds > 0f ? _config.Tempo(Spent, winds, Difficulty.BossSpeed) : 1f;
            _done[(int)act]++;
            _checked = false;
            _caught.Clear();
            _hold = 0f;
            _breaksAfter = -1;
        }

        /// <summary>His sweeping attacks grow quicker with the fight: how long each is wound up at usual speed (s); 0 for everything else.</summary>
        float WindsUp(KeeperAct act) => act switch
        {
            KeeperAct.Swing or KeeperAct.SwingBack => KeeperMoves.ActTime(act, KeeperMoves.PoleFrames(act).x / 30f, _config.SwingPace),
            // The first cut keeps its time, and the second never comes sooner than 0.3 s after it.
            KeeperAct.Dance => (KeeperMoves.Dance[1].x - KeeperMoves.Dance[0].x) * _config.ShortestWindUp / 0.3f,
            KeeperAct.Flail => KeeperMoves.Flail[0],
            KeeperAct.Palm => KeeperMoves.PalmFrom,
            KeeperAct.Reap => KeeperMoves.ReapFrom,
            KeeperAct.Spin => KeeperMoves.SpinFrom,
            _ => 0f,
        };

        void After(float time, KeeperAct next)
        {
            if (Time >= time)
            {
                Do(next);
            }
        }

        bool Passed(float time) => _before < time && Time >= time;
        bool During(Vector2 span) => Time >= span.x && _before <= span.y;
        void Say(KeeperEventKind kind, int index = 0) => Say(kind, Position, index);
        void Say(KeeperEventKind kind, Vector2 at, int index) => _events.Add(new KeeperEvent(kind, at, index));
        float Roll() => (float)_random.NextDouble();

        /// <summary>Once for each blow of an act.</summary>
        /// <param name="which">Tells the blows of one act apart.</param>
        void Catch(in BossTarget player, KeeperBlow blow, int which, Vector2 push)
        {
            _alone[player.Id] = 0f;
            if (_caught.Add(CaughtAs(player.Id, which)))
            {
                _hits.Add(new KeeperHit(player.Id, blow, push.sqrMagnitude > 0.0001f ? push.normalized : Forward));
            }
        }

        static int CaughtAs(int player, int which) => player * 100 + which;

        /// <summary>Within this distance, which grows with him, and this far off the way he looks.</summary>
        bool Reaches(in BossTarget player, float distance, float angle)
        {
            Vector2 off = Flat(player) - Position;
            return player.Alive && off.magnitude <= distance * Size + BodyReach && Vector2.Angle(Forward, off) <= angle;
        }

        /// <summary>
        /// A blow that comes later will reach somebody there: when he has gone so far toward his target, but not nearer than that, and turned
        /// by so much at most. Only then its sign is shown.
        /// </summary>
        bool WillReach(Vector2 place, float distance, float angle, float goes, float stopAt, float turns)
        {
            Vector2 to = Position;
            float heading = Heading;
            if (TryFind(TargetId, out BossTarget target))
            {
                Vector2 way = Flat(target) - Position;
                to += way.normalized * Mathf.Clamp(way.magnitude - stopAt, 0f, goes);
                heading = way.sqrMagnitude > 0.01f ? Mathf.MoveTowardsAngle(Heading, HeadingOf(way), turns) : heading;
            }

            Vector2 off = place - to;
            return off.magnitude <= distance + BodyReach && Vector2.Angle(Way(heading), off) <= angle;
        }

        bool TryFind(int id, out BossTarget found)
        {
            foreach (BossTarget player in _players)
            {
                if (player.Id == id)
                {
                    found = player;
                    return true;
                }
            }

            found = default;
            return false;
        }

        /// <summary>Of several only one is still on their feet: he rests more between two attacks, and does nothing that is meant for two.</summary>
        bool OneIsDown => _players.Count > 1 && _standing.Count < 2;

        static Vector2 Flat(in BossTarget player) => new Vector2(player.Position.x, player.Position.z);
        static Vector2 Way(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        static float HeadingOf(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <summary>The middle between those who stand.</summary>
        Vector2 Between()
        {
            Vector2 sum = Vector2.zero;
            foreach (BossTarget player in _standing)
            {
                sum += Flat(player);
            }

            return _standing.Count > 0 ? sum / _standing.Count : Vector2.zero;
        }

        void Face(Vector2 place, float speed, float dt)
        {
            Vector2 way = place - Position;
            if (way.sqrMagnitude > 0.0025f)
            {
                Heading = Mathf.Repeat(Mathf.MoveTowardsAngle(Heading, HeadingOf(way), speed * dt), 360f);
            }
        }

        /// <summary>He never leaves the floor. The great echo stays about its middle: from there it reaches everywhere, and it is seen whole.</summary>
        Vector2 Kept(Vector2 to)
        {
            if (Part != KeeperPart.Echo)
            {
                return Vector2.ClampMagnitude(to, _radius - 0.5f * Size);
            }

            // Torn out of him near the rim it comes in from there, and never goes back.
            return EchoMiddle + Vector2.ClampMagnitude(to - EchoMiddle, Mathf.Max(_config.EchoRoams, (Position - EchoMiddle).magnitude));
        }

        void Walk(Vector2 velocity, float dt)
        {
            Vector2 before = Position;
            Position = Kept(Position + velocity * (dt * (IsWeary ? _config.WearySpeed : 1f)));
            Velocity = (Position - before) / dt;
        }

        /// <summary>Toward somebody in the middle of an attack, but not into them.</summary>
        void StepTo(in BossTarget target, float speed, float stopAt, float dt)
        {
            Vector2 way = Flat(target) - Position;
            float left = way.magnitude - stopAt;
            if (left > 0f)
            {
                Walk(way.normalized * Mathf.Min(speed, left / dt), dt);
            }
        }

        /// <summary>Something draws this player along in this frame (m).</summary>
        public Vector2 PullOn(int player) => _pull.TryGetValue(player, out Vector2 way) ? way : Vector2.zero;

        void Pull(int player, Vector2 by)
        {
            // Never off the floor.
            Vector2 at = _lastSeen[player], to = at + by;
            if (to.magnitude <= _radius - 0.3f || to.sqrMagnitude <= at.sqrMagnitude)
            {
                _pull[player] = PullOn(player) + by;
            }
        }
    }
}
