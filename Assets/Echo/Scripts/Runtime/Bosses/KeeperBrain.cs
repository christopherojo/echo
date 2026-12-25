using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The timing, movement and decisions of the Lantern Keeper, engine-free. He holds on: first to every stroke (its light stays in the air
    /// and cuts once more), then to the two of them (hooks and a chain), then to the moment (the light in the middle of the hall). His health
    /// is the crown: six pieces, at most one for each time he is opened. Places are x and z from the middle of the floor.
    /// </summary>
    public sealed partial class KeeperBrain
    {
        public const int AllPieces = 6;

        /// <summary>The outline has this long to come to him and shut the lantern before his hands open.</summary>
        public const float OutlineComes = 2.6f;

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
        float _pause;
        float _before;
        float _openEnds;
        float _sideWay = 1f;
        bool _pieceFell;
        KeeperAct _last;
        int _inARow;

        public KeeperBrain(LanternKeeperConfig config, float radius, int seed = 1)
        {
            _config = config;
            _radius = radius;
            _seed = seed;
            HomeHeading = 48f;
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

        /// <summary>Two play, whether or not one is down.</summary>
        public bool Together => _players.Count > 1;
        public int TargetId { get; private set; } = -1;

        /// <summary>Pieces still in the crown.</summary>
        public int Pieces { get; private set; }

        /// <summary>What is left of the next piece (0 to 1).</summary>
        public float PieceLeft { get; private set; }

        /// <summary>What is left of the whole crown (0 to 1).</summary>
        public float Share => Pieces <= 0 ? 0f : (Pieces - 1 + PieceLeft) / AllPieces;

        public KeeperOpening Opening { get; private set; }
        public bool IsOpen => Act == KeeperAct.Open && Time >= OpensAfter;
        public float OpenLeft => Act == KeeperAct.Open ? Mathf.Max(0f, _openEnds - Time) : 0f;

        /// <summary>A blow on him means something.</summary>
        public bool CanBeStruck => Stage == KeeperStage.Fight && Act != KeeperAct.Break && Act != KeeperAct.Rise;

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

        /// <summary>0 to 1: how long both have stood beside him.</summary>
        public float Vigil { get; private set; }

        /// <summary>Where the crown comes to rest.</summary>
        public Vector2 CrownPlace => Position + Forward * KeeperMoves.CrownAhead;

        /// <summary>Where the clip in which he lets go is: it waits for the outline first.</summary>
        public float LettingGo => Mathf.Max(0f, Time - OutlineComes);

        // ---- Beginning and end ----------------------------------------------------------------------------------------------

        /// <param name="there">He already waits for them as the other one.</param>
        public void Reset(bool there = false)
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
            Stage = KeeperStage.Away;
            Part = KeeperPart.Pole;
            Pieces = AllPieces;
            PieceLeft = 1f;
            Vigil = 0f;
            TargetId = -1;
            Wanted = null;
            Velocity = Vector2.zero;
            Unveiled = there;
            LampsTurned = there ? 1f : 0f;
            Position = there ? new Vector2(0f, _radius * 0.3f) : Home;
            Heading = there ? 180f : HomeHeading;
            _pause = _openEnds = 0f;
            _inARow = 0;
            _last = KeeperAct.Idle;
            ClearPole();
            ClearHooks();
            ClearCrown();
            Do(KeeperAct.Idle);
        }

        /// <summary>The party has come.</summary>
        /// <param name="again">They have been here before: no entrance.</param>
        public void Begin(bool again)
        {
            Reset(there: again);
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
            Reset(there: true);
            StartFight();
            Part = part;
            Pieces = AllPieces - 2 * (int)part - fewer;
            Clearness = part == KeeperPart.Crown ? 0.25f : 0f;
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        /// <summary>One step. The players it returns are caught.</summary>
        public IReadOnlyList<KeeperHit> Tick(float dt, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _events.Clear();
            _players = players;
            if (dt <= 0f || Stage == KeeperStage.Away)
            {
                _pull.Clear();
                return _hits;
            }

            See(dt);
            _pull.Clear();
            _before = Time;
            Time += dt;
            Velocity = Vector2.zero;
            TickAct(dt);
            if (Stage == KeeperStage.Fight)
            {
                TickArcs(dt);
                TickTie(dt);
                TickLamps(dt);
                TickOutline(dt);
            }

            return _hits;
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
            }

            Remember(dt);
        }

        void TickAct(float dt)
        {
            switch (Act)
            {
                case KeeperAct.Idle:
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
                    }

                    break;
                case KeeperAct.Kneel:
                    After(KeeperMoves.Kneel, KeeperAct.KneelHold);
                    break;
                case KeeperAct.KneelHold:
                    TickVigil(dt);
                    break;
                case KeeperAct.LetGo:
                    TickLetGo(dt);
                    break;
                case KeeperAct.LetGoHold:
                    LampsTurned = Mathf.MoveTowards(LampsTurned, 0f, dt / 2f);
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
                    else
                    {
                        TickCrown(dt);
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

        /// <summary>Nobody strikes the last blow: both stand beside him for a while, one on each side.</summary>
        void TickVigil(float dt)
        {
            bool all = _players.Count > 0;
            foreach (BossTarget player in _players)
            {
                all &= player.Alive && (Flat(player) - Position).magnitude <= _config.VigilReach;
            }

            if (all && Together)
            {
                all = Vector2.Angle(Flat(_players[0]) - Position, Flat(_players[1]) - Position) >= 60f;
            }

            Vigil = Mathf.Clamp01(Vigil + (all ? dt / _config.VigilTime : -2f * dt));
            if (Vigil >= 1f)
            {
                Stage = KeeperStage.LettingGo;
                Say(KeeperEventKind.Eased);
                Do(KeeperAct.LetGo);
            }
        }

        void TickLetGo(float dt)
        {
            if (Passed(OutlineComes))
            {
                Say(KeeperEventKind.LanternShut);
            }

            if (Passed(OutlineComes + KeeperMoves.CrownDown))
            {
                Say(KeeperEventKind.CrownDown, CrownPlace, 0);
            }

            if (Time > OutlineComes + KeeperMoves.CrownDown)
            {
                LampsTurned = Mathf.MoveTowards(LampsTurned, 0f, dt / 2f);
            }

            if (Time >= OutlineComes + KeeperMoves.LetGo)
            {
                Stage = KeeperStage.Over;
                Do(KeeperAct.LetGoHold);
            }
        }

        // ---- Struck ---------------------------------------------------------------------------------------------------------

        float OpensAfter => Opening == KeeperOpening.Trip ? KeeperMoves.TripOpens : KeeperMoves.ReelOpens;
        float RallyTime => Opening == KeeperOpening.Trip ? KeeperMoves.TripEnd : Part == KeeperPart.Crown ? KeeperMoves.CrownRally : KeeperMoves.Rally;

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
            _ => _config.OpenFlail,
        };

        void OpenUp(KeeperOpening opening)
        {
            Opening = opening;
            _opened[(int)opening]++;
            _pieceFell = false;
            _openEnds = OpensAfter + OpenFor(opening);
            Disturbed();
            Do(KeeperAct.Open);
        }

        /// <summary>After two pieces he fights in another way, and after the last he kneels.</summary>
        void CloseUp()
        {
            if (Pieces <= 0)
            {
                Stage = KeeperStage.Vigil;
                ClearCrown();
                Say(KeeperEventKind.Kneels);
                Do(KeeperAct.Kneel);
            }
            else if (Pieces <= AllPieces - 4 && Part == KeeperPart.Hooks)
            {
                Part = KeeperPart.Crown;
                ClearHooks();
                Do(KeeperAct.Rise);
            }
            else if (Pieces <= AllPieces - 2 && Part == KeeperPart.Pole)
            {
                Part = KeeperPart.Hooks;
                ClearPole();
                Do(KeeperAct.Break);
            }
            else
            {
                Do(KeeperAct.Rally);
            }
        }

        /// <summary>A blow has reached him.</summary>
        /// <param name="way">Where it was going (x, z).</param>
        /// <param name="above">A plunging one.</param>
        /// <param name="counted">What of it goes off his crown.</param>
        public KeeperAnswer Strike(int player, Vector2 way, bool above, float damage, out float counted)
        {
            counted = 0f;
            if (!CanBeStruck)
            {
                return KeeperAnswer.Past;
            }

            bool front = way.sqrMagnitude < 0.0001f || Vector2.Angle(Forward, -way) <= _config.FrontAngle;
            if (IsOpen)
            {
                counted = Hurt(damage * (front ? _config.BreastShare : 1f), 0f);
                return KeeperAnswer.Cut;
            }

            if (above)
            {
                return KeeperAnswer.Points;
            }

            if (Touched(player, way))
            {
                return KeeperAnswer.Touched;
            }

            if (front || Act == KeeperAct.Beam || Act == KeeperAct.Grasp || Act == KeeperAct.Open)
            {
                return KeeperAnswer.Rang;
            }

            counted = Hurt(damage * _config.SideShare, _config.SideLeaves);
            return KeeperAnswer.Grazed;
        }

        /// <param name="leaves">The share of a piece that it can't take.</param>
        float Hurt(float damage, float leaves)
        {
            if (Act == KeeperAct.Open && _pieceFell || PieceLeft <= leaves)
            {
                return 0f;
            }

            float strength = _config.PieceStrength(Together), before = PieceLeft;
            PieceLeft = Mathf.Max(leaves, PieceLeft - damage / strength);
            float counted = (before - PieceLeft) * strength;
            if (PieceLeft <= 0f)
            {
                _pieceFell = true;
                Pieces--;
                PieceLeft = Pieces > 0 ? 1f : 0f;
                _openEnds = Mathf.Min(_openEnds, Time + _config.AfterPiece);
                Say(KeeperEventKind.PieceFell, AllPieces - 1 - Pieces);
            }

            return counted;
        }

        /// <summary>One of his blows has been parried.</summary>
        public void Parried(KeeperBlow blow, int player)
        {
            if (Stage != KeeperStage.Fight || Act == KeeperAct.Open)
            {
                return;
            }

            switch (blow)
            {
                case KeeperBlow.Lantern:
                    OpenUp(KeeperOpening.Lantern);
                    break;
                case KeeperBlow.LastCut:
                    OpenUp(KeeperOpening.Dance);
                    break;
                case KeeperBlow.Flail:
                    OpenUp(KeeperOpening.Flail);
                    break;
                case KeeperBlow.Hook:
                    ParriedHook(player);
                    break;
            }
        }

        // ---- Between two attacks --------------------------------------------------------------------------------------------

        void Stalk(float more)
        {
            Vector2 pause = Part == KeeperPart.Pole ? _config.PolePause : Part == KeeperPart.Hooks ? _config.HooksPause : _config.CrownPause;
            _pause = Mathf.Lerp(pause.x, pause.y, Roll()) + more + (Together ? 0f : _config.AlonePause);
            _sideWay = Roll() < 0.5f ? 1f : -1f;
            ChooseTarget();
            Do(KeeperAct.Stalk);
        }

        void TickStalk(float dt)
        {
            _pause -= dt;
            if (!TryFind(TargetId, out BossTarget target) || !target.Alive)
            {
                ChooseTarget();
                if (!TryFind(TargetId, out target))
                {
                    return;
                }
            }

            switch (Part)
            {
                case KeeperPart.Pole:
                    StalkWithPole(target, dt);
                    break;
                case KeeperPart.Hooks:
                    StalkWithHooks(target, dt);
                    break;
                default:
                    StalkInTheAir(target, dt);
                    break;
            }
        }

        /// <summary>Whoever has cut an arc, then whoever he has left alone for long, then whoever is near.</summary>
        void ChooseTarget()
        {
            float best = float.MinValue;
            TargetId = -1;
            foreach (BossTarget player in _players)
            {
                if (!player.Alive)
                {
                    continue;
                }

                float alone = _alone.TryGetValue(player.Id, out float time) ? time : 0f;
                float score = alone * 0.5f - (Flat(player) - Position).magnitude * 0.25f + (alone > _config.LeaveAlone ? 60f : 0f) + (player.Id == _cutter ? 40f : 0f);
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
            _inARow = act == _last ? _inARow + 1 : 1;
            _last = act;
            Do(act);
            Say(KeeperEventKind.Winds, (int)act);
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
            _done[(int)act]++;
            _caught.Clear();
        }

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
            if (_caught.Add(player.Id * 100 + which))
            {
                _hits.Add(new KeeperHit(player.Id, blow, push.sqrMagnitude > 0.0001f ? push.normalized : Forward));
            }
        }

        /// <summary>Within this distance and this far off the way he looks.</summary>
        bool Reaches(in BossTarget player, float distance, float angle)
        {
            Vector2 off = Flat(player) - Position;
            return player.Alive && off.magnitude <= distance + BodyReach && Vector2.Angle(Forward, off) <= angle;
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

        int Standing
        {
            get
            {
                int count = 0;
                foreach (BossTarget player in _players)
                {
                    count += player.Alive ? 1 : 0;
                }

                return count;
            }
        }

        bool OneIsDown => Together && Standing < _players.Count;

        static Vector2 Flat(in BossTarget player) => new Vector2(player.Position.x, player.Position.z);
        static Vector2 Way(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        static float HeadingOf(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <summary>The middle between the players.</summary>
        Vector2 Between()
        {
            Vector2 sum = Vector2.zero;
            foreach (BossTarget player in _players)
            {
                sum += Flat(player);
            }

            return _players.Count > 0 ? sum / _players.Count : Vector2.zero;
        }

        void Face(Vector2 place, float speed, float dt)
        {
            Vector2 way = place - Position;
            if (way.sqrMagnitude > 0.0025f)
            {
                Heading = Mathf.Repeat(Mathf.MoveTowardsAngle(Heading, HeadingOf(way), speed * dt), 360f);
            }
        }

        /// <summary>He never leaves the floor.</summary>
        void Walk(Vector2 velocity, float dt)
        {
            Vector2 before = Position;
            Position = Vector2.ClampMagnitude(Position + velocity * dt, _radius - 0.5f);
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
