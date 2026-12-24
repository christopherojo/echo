using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum HoundPhase
    {
        /// <summary>Not in the court yet.</summary>
        Away,
        Arrive,
        Circle,
        Lie,
        Rise,
        Stalk,
        Bite,
        Creep,
        Grab,
        Tug,
        LetGo,
        HerdSet,
        Herd,
        CrossSet,
        CrossTell,
        Cross,
        Skid,
        Duck,
        Leap,
        Land,
        Rush,
        Pounce,
        Reel,
        Down,
        Watch,
        Wake,
        Howl,

        /// <summary>Not solid while the court belongs to the other one's time of day: it waits at the edge.</summary>
        Shade,
        Walk,
        Rest,
    }

    public enum HoundBlow
    {
        Bite,
        Grab,
        Tug,
        Herd,
        Cross,
        Land,
        Pounce,
    }

    public enum HoundPair
    {
        None,
        Herd,
        Cross,
        Over,
        Howl,
    }

    public enum HoundEventKind
    {
        Leapt,
        Landed,
        LayDown,
        Rose,
        Released,
        Fell,
        GuardBroken,
        Woke,
        Howled,
        Beaten,
        Rested,
    }

    /// <summary>What a blow on one of them did.</summary>
    public enum HoundStrike
    {
        /// <summary>It went through: there is nothing to hit just now.</summary>
        Nothing,
        Rang,
        Counted,

        /// <summary>On the side of the fallen one: its waking goes back.</summary>
        SetBack,
    }

    public readonly struct HoundHit
    {
        public readonly int Hound;
        public readonly int Id;
        public readonly HoundBlow Blow;
        public readonly Vector2 Push;

        public HoundHit(int hound, int id, HoundBlow blow, Vector2 push)
        {
            Hound = hound;
            Id = id;
            Blow = blow;
            Push = push;
        }
    }

    public readonly struct HoundEvent
    {
        public readonly HoundEventKind Kind;
        public readonly int Hound;
        public readonly Vector2 At;

        public HoundEvent(HoundEventKind kind, int hound, Vector2 at)
        {
            Kind = kind;
            Hound = hound;
            At = at;
        }
    }

    /// <summary>One of the two.</summary>
    public sealed class Hound
    {
        public readonly int Index;

        internal Hound(int index) => Index = index;

        public HoundPhase Phase { get; internal set; }
        public float PhaseTime { get; internal set; }

        /// <summary>On the court's floor (x, z); <see cref="Height"/> is how far above it.</summary>
        public Vector2 Position { get; internal set; }
        public float Height { get; internal set; }

        /// <summary>Which way it faces (degrees round y, 0 is +z).</summary>
        public float Heading { get; internal set; }
        public float Speed { get; internal set; }
        public float Life { get; internal set; }

        /// <summary>The player it goes for.</summary>
        public int Target { get; internal set; } = -1;

        /// <summary>The player it has by the cloak, or -1.</summary>
        public int Holding { get; internal set; } = -1;

        public bool Solid { get; internal set; } = true;

        /// <summary>While it is down: how far the other has woken it (0 to 1).</summary>
        public float Waking { get; internal set; }

        public Vector2 Forward => new Vector2(Mathf.Sin(Heading * Mathf.Deg2Rad), Mathf.Cos(Heading * Mathf.Deg2Rad));
        public Vector2 Right => new Vector2(Forward.y, -Forward.x);
        public bool IsDown => Phase == HoundPhase.Down;

        internal bool Settled;
        internal bool Struck;
        internal float BiteRest;
        internal float TugRest;
        internal float Guard;
        internal float Drained;
        internal Vector2 From, To;
        internal float Turn0;
        internal bool ToFallen;
        internal int Prey = -1;
    }

    /// <summary>
    /// The two Hounds' timing and decisions, engine-free (docs/design/levels/lost-valley.md). They come in over the court's rim, run round
    /// the party once and lie down; somebody's step brings them up. Then each keeps to a player and bites or creeps up to drag them, and
    /// in turns both herd, cross or go one over the other's back. A dog only rings on its plates; its ribs take blows from the side, and
    /// gape after a run, a landing, a reel or while it tugs. Whoever stays with one has the other in their back. When one goes down, the
    /// other runs to it and wakes it: only both down together ends it. Twice they howl, and for a while only the one whose time of day
    /// it is stays solid.
    /// </summary>
    public sealed class HoundsBrain
    {
        const float Margin = 1.2f, ArriveRise = 3f, SkidTime = 0.8f, RiseQuick = 0.6f, CrossAside = 0.75f;

        /// <summary>A tug takes its toll this often (s).</summary>
        public const float TugEvery = 0.5f;

        readonly HoundsConfig _config;
        readonly Vector2 _middle;
        readonly float _radius;
        readonly Vector2 _rest;
        readonly float _restHeading;
        readonly List<HoundHit> _hits = new List<HoundHit>();
        readonly List<HoundEvent> _events = new List<HoundEvent>();
        readonly List<HoundEvent> _between = new List<HoundEvent>();
        bool _ticking;
        readonly HashSet<int> _caught = new HashSet<int>();
        readonly List<Vector3> _stood = new List<Vector3>();
        readonly Hound[] _dogs = { new Hound(0), new Hound(1) };

        int _nextPair;
        int _leaper;
        float _pairTimer;
        Vector2 _pairMiddle;
        Vector2 _landAt;
        int _focusOn = -1;

        /// <summary>Which of them lies flat for the other's leap, while they go over each other's back.</summary>
        public int Ducker { get; private set; } = -1;
        int _focusHits;
        float _focusTime;
        int _focusBy = -1;
        float _beatenTime;

        public HoundsBrain(HoundsConfig config, Vector2 middle, float radius, Vector2 rest, float restHeading)
        {
            _config = config;
            _middle = middle;
            _radius = radius;
            _rest = rest;
            _restHeading = restHeading;
            Reset();
        }

        public IReadOnlyList<Hound> Dogs => _dogs;
        public IReadOnlyList<HoundEvent> Events => _events;
        public HoundPair Pair { get; private set; }
        public float MaxLife { get; private set; }

        /// <summary>Two players are in the fight.</summary>
        public bool Together { get; private set; }

        /// <summary>How often they have howled, and whether the court is in its night now.</summary>
        public int Howls { get; private set; }
        public bool Night { get; private set; }

        /// <summary>For so long more only one of them is solid.</summary>
        public float SoloLeft { get; private set; }

        public bool IsBeaten { get; private set; }

        /// <summary>The fight is on: they are up and about.</summary>
        public bool IsFighting => !IsBeaten && _dogs[0].Phase != HoundPhase.Away && !IsEntering;
        public bool IsEntering => _dogs[0].Phase <= HoundPhase.Lie && _dogs[0].Phase != HoundPhase.Away || _dogs[1].Phase <= HoundPhase.Lie && _dogs[1].Phase != HoundPhase.Away;

        /// <summary>Where the pair's leap comes down, while one is in the air.</summary>
        public Vector2 LandsAt => _landAt;
        public Vector2 HerdMiddle => _pairMiddle;

        /// <summary>The health of both together, as a share.</summary>
        public float LifeLeft => (Mathf.Max(0f, _dogs[0].Life) + Mathf.Max(0f, _dogs[1].Life)) / (2f * MaxLife);

        public void Reset()
        {
            IsBeaten = false;
            Pair = HoundPair.None;
            Howls = 0;
            Night = false;
            SoloLeft = 0f;
            _focusOn = -1;
            _focusHits = 0;
            _nextPair = 0;
            _leaper = 0;
            MaxLife = _config.MaxHealth;
            foreach (Hound dog in _dogs)
            {
                dog.Life = MaxLife;
                dog.Solid = true;
                dog.Holding = -1;
                dog.Target = -1;
                dog.Waking = 0f;
                dog.Height = 0f;
                dog.Speed = 0f;
                dog.Position = Gate(dog.Index);
                dog.Heading = 180f;
                Enter(dog, HoundPhase.Away);
            }
        }

        /// <summary>Somebody has come onto the court: they leap in.</summary>
        /// <param name="players">How many play.</param>
        public void Begin(int players)
        {
            if (_dogs[0].Phase != HoundPhase.Away)
            {
                return;
            }

            Together = players > 1;
            MaxLife = _config.MaxHealth + _config.PartnerHealth * Mathf.Max(0, players - 1);
            foreach (Hound dog in _dogs)
            {
                dog.Life = MaxLife;
                dog.Settled = false;
                dog.TugRest = _config.TugRest * (dog.Index == 0 ? 0.5f : 1f);
                dog.From = Gate(dog.Index);
                dog.To = Inside(_middle + new Vector2(dog.Index == 0 ? -3f : 3f, _radius - 6f));
                dog.Position = dog.From;
                Enter(dog, HoundPhase.Arrive);
                dog.PhaseTime = -dog.Index * _config.ArriveGap;
            }
        }

        /// <summary>Where each waits outside, over the court's northern rim.</summary>
        Vector2 Gate(int index) => _middle + new Vector2(index == 0 ? -3f : 3f, _radius + 3f);

        // ---- Blows on them ------------------------------------------------------------------------------------------------

        /// <summary>What a blow does to this one.</summary>
        /// <param name="toward">From the dog toward whoever struck.</param>
        /// <param name="fromAbove">A smash from the air lands on its back plates.</param>
        /// <param name="damage">What the blow does, and what it did here.</param>
        public HoundStrike Strike(int index, Vector2 toward, bool fromAbove, ref float damage, int attacker)
        {
            Hound dog = _dogs[index];
            float given = damage;
            damage = 0f;
            if (!dog.Solid || IsBeaten || dog.Phase == HoundPhase.Away || dog.Phase == HoundPhase.Arrive || dog.Phase == HoundPhase.Wake)
            {
                return HoundStrike.Nothing;
            }

            if (dog.Phase == HoundPhase.Circle || dog.Phase == HoundPhase.Lie)
            {
                // Before the fight they are all plate; a blow only brings them up.
                Up();
                return HoundStrike.Rang;
            }

            bool flank = !fromAbove && toward.sqrMagnitude > 1e-6f && Mathf.Abs(Vector2.Angle(dog.Forward, toward) - 90f) <= _config.FlankAngle;
            if (dog.IsDown)
            {
                if (!flank)
                {
                    return HoundStrike.Rang;
                }

                dog.Waking = Mathf.Max(0f, dog.Waking - _config.SideSetBack);
                return HoundStrike.SetBack;
            }

            if (!flank)
            {
                return HoundStrike.Rang;
            }

            damage = given * (IsWide(dog) ? _config.WideShare : _config.FlankShare);
            dog.Life -= damage;
            Focus(index, attacker);
            if (dog.Phase == HoundPhase.Watch)
            {
                dog.Guard += damage;
                if (dog.Guard >= _config.GuardBreak)
                {
                    Hound fallen = Other(dog);
                    fallen.Waking = Mathf.Max(0f, fallen.Waking - 0.4f);
                    Say(HoundEventKind.GuardBroken, index, dog.Position);
                    Enter(dog, HoundPhase.Reel);
                }
            }
            else if (dog.Phase == HoundPhase.Tug || dog.Phase == HoundPhase.Creep || dog.Phase == HoundPhase.Grab)
            {
                // Struck in the side while it has somebody: it lets go.
                Release(dog);
                Enter(dog, HoundPhase.LetGo);
            }

            if (dog.Life <= 0f)
            {
                Fall(dog);
            }

            return HoundStrike.Counted;
        }

        /// <summary>Its ribs gape: after a run, a landing, a reel, and while it has somebody by the cloak.</summary>
        public bool IsWide(Hound dog) => dog.Solid && (dog.Phase == HoundPhase.Skid || dog.Phase == HoundPhase.Land || dog.Phase == HoundPhase.Reel || dog.Phase == HoundPhase.Tug ||
                                                       dog.Phase == HoundPhase.Cross || dog.Phase == HoundPhase.LetGo);

        /// <summary>Its ribs can be struck at all.</summary>
        public bool IsOpen(Hound dog) => dog.Solid && !IsBeaten && dog.Phase >= HoundPhase.Rise && dog.Phase != HoundPhase.Down && dog.Phase != HoundPhase.Wake && dog.Phase != HoundPhase.Shade &&
                                         dog.Phase < HoundPhase.Walk;

        /// <summary>A grab was parried: it reels.</summary>
        public void Parried(int index)
        {
            Hound dog = _dogs[index];
            if (dog.Phase == HoundPhase.Grab || dog.Phase == HoundPhase.Bite || dog.Phase == HoundPhase.Pounce)
            {
                Release(dog);
                Enter(dog, HoundPhase.Reel);
            }
        }

        /// <summary>The grab caught this player: now it drags them.</summary>
        public void Hold(int index, int player)
        {
            Hound dog = _dogs[index];
            if (dog.Phase != HoundPhase.Grab)
            {
                return;
            }

            dog.Holding = player;
            dog.Drained = 0f;
            Enter(dog, HoundPhase.Tug);
        }

        void Focus(int index, int attacker)
        {
            if (_focusOn == index)
            {
                _focusHits++;
            }
            else
            {
                _focusOn = index;
                _focusHits = 1;
            }

            _focusTime = 0f;
            _focusBy = attacker;
        }

        void Fall(Hound dog)
        {
            dog.Life = 0f;
            Release(dog);
            dog.Height = 0f;
            dog.Waking = 0f;
            Pair = HoundPair.None;
            Enter(dog, HoundPhase.Down);
            Say(HoundEventKind.Fell, dog.Index, dog.Position);
            Hound other = Other(dog);
            if (other.IsDown)
            {
                IsBeaten = true;
                _beatenTime = 0f;
                SoloLeft = 0f;
                Say(HoundEventKind.Beaten, dog.Index, dog.Position);
                return;
            }

            if (other.Solid)
            {
                GoWake(other);
            }
        }

        void GoWake(Hound dog)
        {
            Release(dog);
            dog.Height = 0f;
            dog.ToFallen = true;
            Enter(dog, HoundPhase.Rush);
        }

        void Release(Hound dog)
        {
            if (dog.Holding >= 0)
            {
                Say(HoundEventKind.Released, dog.Index, dog.Position);
            }

            dog.Holding = -1;
        }

        Hound Other(Hound dog) => _dogs[1 - dog.Index];

        // ---- Time ---------------------------------------------------------------------------------------------------------

        /// <summary>Advances by <paramref name="dt"/>; returns the players hit this tick. <see cref="Events"/> says what else happened.</summary>
        public IReadOnlyList<HoundHit> Tick(float dt, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _events.Clear();
            // What blows did since the last tick is told with this one.
            _events.AddRange(_between);
            _between.Clear();
            _ticking = true;
            try
            {
                Advance(dt, players);
            }
            finally
            {
                _ticking = false;
            }

            return _hits;
        }

        void Say(HoundEventKind kind, int hound, Vector2 at) => (_ticking ? _events : _between).Add(new HoundEvent(kind, hound, at));

        void Advance(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_dogs[0].Phase == HoundPhase.Away)
            {
                return;
            }

            if (IsBeaten)
            {
                TickEnd(dt);
                return;
            }

            _dt = dt;
            Assign(players);
            _focusTime += dt;
            if (_focusTime > _config.FocusWindow)
            {
                _focusOn = -1;
                _focusHits = 0;
            }

            if (SoloLeft > 0f)
            {
                SoloLeft -= dt;
                if (SoloLeft <= 0f)
                {
                    BothSolid();
                }
            }

            if (Pair == HoundPair.None && IsFighting)
            {
                Choose(players, dt);
            }

            foreach (Hound dog in _dogs)
            {
                dog.PhaseTime += dt;
                dog.BiteRest -= dt;
                dog.TugRest -= dt;
                Step(dog, dt, players);
            }

            if (Pair != HoundPair.None && !InPair(_dogs[0]) && !InPair(_dogs[1]))
            {
                Pair = HoundPair.None;
            }
        }

        void Assign(IReadOnlyList<BossTarget> players)
        {
            int first = -1, second = -1;
            foreach (BossTarget player in players)
            {
                if (!player.Alive)
                {
                    continue;
                }

                if (first < 0)
                {
                    first = player.Id;
                }
                else if (second < 0)
                {
                    second = player.Id;
                }
            }

            _dogs[0].Target = first;
            _dogs[1].Target = second >= 0 ? second : first;
        }

        /// <summary>Both are free: time for the pair's next move, the howl first if it is due.</summary>
        void Choose(IReadOnlyList<BossTarget> players, float dt)
        {
            Hound a = _dogs[0], b = _dogs[1];
            bool free = a.Phase == HoundPhase.Stalk && b.Phase == HoundPhase.Stalk && a.Solid && b.Solid;
            if (!free)
            {
                return;
            }

            if (Howls < _config.Howls.Length && LifeLeft <= _config.Howls[Howls])
            {
                Pair = HoundPair.Howl;
                Enter(a, HoundPhase.Howl);
                Enter(b, HoundPhase.Howl);
                return;
            }

            _pairTimer -= dt;
            if (_pairTimer > 0f || !Find(players, a.Target, out BossTarget target))
            {
                return;
            }

            _pairTimer = Together ? _config.PairEvery : _config.PairEveryAlone;
            switch (_nextPair++ % 3)
            {
                case 0:
                    StartHerd(Flat(target.Position));
                    break;
                case 1:
                    StartCross(Flat(target.Position));
                    break;
                default:
                    StartOver();
                    break;
            }
        }

        float _dt;

        static bool InPair(Hound dog) => dog.Phase >= HoundPhase.HerdSet && dog.Phase <= HoundPhase.Land || dog.Phase == HoundPhase.Howl;

        void StartHerd(Vector2 around)
        {
            Pair = HoundPair.Herd;
            _pairMiddle = Inside(around, _config.HerdFrom + Margin);
            _caught.Clear();
            Vector2 off = _dogs[0].Position - _pairMiddle;
            float turn = off.sqrMagnitude > 0.01f ? Mathf.Atan2(off.y, off.x) : 0f;
            for (int i = 0; i < 2; i++)
            {
                Hound dog = _dogs[i];
                dog.Turn0 = turn + i * Mathf.PI;
                dog.From = dog.Position;
                dog.To = _pairMiddle + Round(dog.Turn0) * _config.HerdFrom;
                Enter(dog, HoundPhase.HerdSet);
            }
        }

        void StartCross(Vector2 through)
        {
            Pair = HoundPair.Cross;
            _caught.Clear();
            Vector2 axis = _dogs[0].Position - through;
            axis = axis.sqrMagnitude > 0.01f ? axis.normalized : Vector2.right;
            for (int tries = 0; tries < 12; tries++)
            {
                if (IsIn(through + axis * _config.CrossFrom) && IsIn(through - axis * _config.CrossFrom))
                {
                    break;
                }

                axis = Rotate(axis, 30f);
            }

            through = Inside(through, Margin);
            Vector2 aside = new Vector2(axis.y, -axis.x) * CrossAside;
            _dogs[0].From = Inside(through + axis * _config.CrossFrom + aside);
            _dogs[0].To = Inside(through - axis * _config.CrossFrom + aside);
            _dogs[1].From = Inside(through - axis * _config.CrossFrom - aside);
            _dogs[1].To = Inside(through + axis * _config.CrossFrom - aside);
            foreach (Hound dog in _dogs)
            {
                Enter(dog, HoundPhase.CrossSet);
            }
        }

        void StartOver()
        {
            Pair = HoundPair.Over;
            Hound leaper = _dogs[_leaper], ducker = _dogs[1 - _leaper];
            _leaper = 1 - _leaper;
            Ducker = ducker.Index;
            Enter(leaper, HoundPhase.Duck);
            leaper.Settled = false;
            Enter(ducker, HoundPhase.Duck);
            ducker.Settled = false;
            ducker.From = ducker.Position;
            leaper.Prey = leaper.Target;
        }

        void BothSolid()
        {
            SoloLeft = 0f;
            foreach (Hound dog in _dogs)
            {
                if (!dog.Solid)
                {
                    dog.Solid = true;
                    Hound other = Other(dog);
                    if (other.IsDown)
                    {
                        GoWake(dog);
                    }
                    else
                    {
                        Enter(dog, HoundPhase.Stalk);
                    }
                }
            }
        }

        void Step(Hound dog, float dt, IReadOnlyList<BossTarget> players)
        {
            float t = dog.PhaseTime;
            Find(players, dog.Target, out BossTarget target);
            Vector2 aim = target.Alive ? Flat(target.Position) : _middle;
            switch (dog.Phase)
            {
                case HoundPhase.Arrive:
                    if (t < 0f)
                    {
                        break;
                    }

                    if (!dog.Settled)
                    {
                        dog.Settled = true;
                        Say(HoundEventKind.Leapt, dog.Index, dog.Position);
                    }

                    float u = Mathf.Clamp01(t / _config.ArriveLeap);
                    dog.Position = Vector2.Lerp(dog.From, dog.To, u);
                    dog.Height = 4f * ArriveRise * u * (1f - u);
                    Face(dog, dog.To - dog.From, dt, snap: true);
                    if (u >= 1f)
                    {
                        dog.Height = 0f;
                        Say(HoundEventKind.Landed, dog.Index, dog.Position);
                        StartCircle(dog, players);
                    }

                    break;

                case HoundPhase.Circle:
                    float around = dog.Turn0 - Mathf.PI * 2f * Mathf.Clamp01(t / _config.CircleTime);
                    Vector2 was = dog.Position;
                    dog.Position = Inside(_pairMiddle + Round(around) * _config.CircleReach);
                    dog.Speed = (dog.Position - was).magnitude / Mathf.Max(dt, 1e-4f);
                    Face(dog, dog.Position - was, dt, snap: true);
                    if (t >= _config.CircleTime)
                    {
                        Enter(dog, HoundPhase.Lie);
                        dog.Settled = false;
                        dog.To = LieSpot(dog.Index);
                    }

                    break;

                case HoundPhase.Lie:
                    if (!dog.Settled)
                    {
                        if (MoveTo(dog, dog.To, _config.RunSpeed, dt))
                        {
                            dog.Settled = true;
                            dog.PhaseTime = 0f;
                            Say(HoundEventKind.LayDown, dog.Index, dog.Position);
                            if (Other(dog).Settled || Other(dog).Phase != HoundPhase.Lie)
                            {
                                Remember(players);
                            }
                        }

                        break;
                    }

                    dog.Speed = 0f;
                    Face(dog, _pairMiddle - dog.Position, dt);
                    if (Other(dog).Phase == HoundPhase.Lie && Other(dog).Settled && dog.Index == 0 && (SomebodyStepped(players) || t >= _config.LieMost))
                    {
                        Up();
                    }

                    break;

                case HoundPhase.Rise:
                    dog.Speed = 0f;
                    if (t >= _config.RiseTime)
                    {
                        Enter(dog, HoundPhase.Stalk);
                    }

                    break;

                case HoundPhase.Stalk:
                    Stalk(dog, aim, target.Alive, players);
                    break;

                case HoundPhase.Bite:
                    dog.Speed = 0f;
                    if (t < _config.BiteHit * 0.6f)
                    {
                        Face(dog, aim - dog.Position, dt);
                    }

                    if (!dog.Struck && t >= _config.BiteHit)
                    {
                        dog.Struck = true;
                        Cone(dog, players, _config.BiteReach, _config.BiteAngle, HoundBlow.Bite);
                    }

                    if (t >= _config.BiteTime)
                    {
                        dog.BiteRest = _config.BiteRest;
                        Enter(dog, HoundPhase.Stalk);
                    }

                    break;

                case HoundPhase.Creep:
                    Face(dog, aim - dog.Position, dt);
                    MoveTo(dog, aim, _config.CreepSpeed, dt, turn: false);
                    if (target.Alive && (aim - dog.Position).magnitude <= _config.GrabReach)
                    {
                        Enter(dog, HoundPhase.Grab);
                    }
                    else if (t >= _config.CreepMost || !target.Alive)
                    {
                        dog.TugRest = _config.TugRest * 0.5f;
                        Enter(dog, HoundPhase.Stalk);
                    }

                    break;

                case HoundPhase.Grab:
                    dog.Speed = 0f;
                    if (!dog.Struck && t >= _config.GrabHit)
                    {
                        dog.Struck = true;
                        if (target.Alive && InCone(dog, Flat(target.Position), _config.GrabReach * 1.25f, 60f))
                        {
                            _hits.Add(new HoundHit(dog.Index, target.Id, HoundBlow.Grab, dog.Forward));
                        }
                    }

                    if (t >= _config.GrabTime)
                    {
                        dog.TugRest = _config.TugRest;
                        Enter(dog, HoundPhase.Stalk);
                    }

                    break;

                case HoundPhase.Tug:
                    Tug(dog, players, dt);
                    break;

                case HoundPhase.LetGo:
                    dog.Speed = 0f;
                    Release(dog);
                    if (t >= _config.LetGoTime)
                    {
                        dog.TugRest = _config.TugRest;
                        Enter(dog, HoundPhase.Stalk);
                    }

                    break;

                case HoundPhase.HerdSet:
                    dog.Position = Vector2.MoveTowards(dog.Position, dog.To, Mathf.Max(_config.RunSpeed, (dog.To - dog.From).magnitude / _config.HerdSet) * dt);
                    Face(dog, Tangent(dog), dt);
                    dog.Speed = _config.RunSpeed * 0.5f;
                    if (t >= _config.HerdSet && dog.Index == 1)
                    {
                        Enter(_dogs[0], HoundPhase.Herd);
                        Enter(dog, HoundPhase.Herd);
                    }

                    break;

                case HoundPhase.Herd:
                    Herd(dog, players, dt);
                    break;

                case HoundPhase.CrossSet:
                    bool there = MoveTo(dog, dog.From, _config.RunSpeed, dt);
                    if (dog.Index == 1 && (there && (Other(dog).Position - Other(dog).From).sqrMagnitude < 0.01f || t >= _config.CrossSet))
                    {
                        foreach (Hound one in _dogs)
                        {
                            one.Position = one.From;
                            Enter(one, HoundPhase.CrossTell);
                        }
                    }

                    break;

                case HoundPhase.CrossTell:
                    // Still, facing each other, with somebody between.
                    dog.Speed = 0f;
                    Face(dog, dog.To - dog.From, dt);
                    if (t >= _config.CrossTell && dog.Index == 1)
                    {
                        foreach (Hound one in _dogs)
                        {
                            Face(one, one.To - one.From, dt, snap: true);
                            Enter(one, HoundPhase.Cross);
                        }
                    }

                    break;

                case HoundPhase.Cross:
                    bool done = MoveTo(dog, dog.To, _config.CrossSpeed, dt, turn: false);
                    Touch(dog, players, HoundBlow.Cross);
                    if (done)
                    {
                        dog.Speed = _config.CrossSpeed * 0.5f;
                        Skid(dog, _config.CrossOpen);
                    }

                    break;

                case HoundPhase.Skid:
                    dog.Speed = Mathf.MoveTowards(dog.Speed, 0f, 30f * dt);
                    dog.Position = Inside(dog.Position + dog.Forward * (dog.Speed * dt));
                    if (t >= dog.From.x)
                    {
                        Enter(dog, HoundPhase.Stalk);
                    }

                    break;

                case HoundPhase.Duck:
                    Over(dog, players, dt);
                    break;

                case HoundPhase.Leap:
                    float v = Mathf.Clamp01(t / _config.LeapTime);
                    dog.Position = Vector2.Lerp(dog.From, _landAt, v);
                    dog.Height = 4f * _config.LeapHeight * v * (1f - v);
                    dog.Speed = (_landAt - dog.From).magnitude / _config.LeapTime;
                    if (v >= 1f)
                    {
                        dog.Height = 0f;
                        Say(HoundEventKind.Landed, dog.Index, dog.Position);
                        foreach (BossTarget player in players)
                        {
                            Vector2 off = Flat(player.Position) - _landAt;
                            if (player.Alive && off.magnitude <= _config.LandReach)
                            {
                                _hits.Add(new HoundHit(dog.Index, player.Id, HoundBlow.Land, off.sqrMagnitude > 0.01f ? off.normalized : dog.Forward));
                            }
                        }

                        Enter(dog, HoundPhase.Land);
                    }

                    break;

                case HoundPhase.Land:
                    dog.Speed = 0f;
                    if (t >= _config.LandOpen)
                    {
                        Enter(dog, HoundPhase.Stalk);
                    }

                    break;

                case HoundPhase.Rush:
                    Rush(dog, players, dt);
                    break;

                case HoundPhase.Pounce:
                    if (t < _config.PounceHit * 0.5f && Find(players, dog.Prey, out BossTarget prey) && prey.Alive)
                    {
                        Face(dog, Flat(prey.Position) - dog.Position, dt);
                    }

                    dog.Speed = t < _config.PounceHit ? 4f : 0f;
                    dog.Position = Inside(dog.Position + dog.Forward * (dog.Speed * dt));
                    if (!dog.Struck && t >= _config.PounceHit)
                    {
                        dog.Struck = true;
                        Cone(dog, players, _config.PounceReach, 60f, HoundBlow.Pounce);
                    }

                    if (t >= _config.PounceTime)
                    {
                        Enter(dog, HoundPhase.Stalk);
                    }

                    break;

                case HoundPhase.Reel:
                    dog.Speed = 0f;
                    if (t >= _config.ReelTime)
                    {
                        if (Other(dog).IsDown)
                        {
                            GoWake(dog);
                        }
                        else
                        {
                            Enter(dog, HoundPhase.Stalk);
                        }
                    }

                    break;

                case HoundPhase.Down:
                    dog.Speed = 0f;
                    break;

                case HoundPhase.Watch:
                    Watch(dog, dt);
                    break;

                case HoundPhase.Wake:
                    dog.Speed = 0f;
                    if (t >= _config.WakeAnimTime)
                    {
                        Enter(dog, HoundPhase.Stalk);
                    }

                    break;

                case HoundPhase.Howl:
                    dog.Speed = 0f;
                    Face(dog, aim - dog.Position, dt);
                    if (t >= _config.HowlTime && dog.Index == 1)
                    {
                        Howled();
                    }

                    break;

                case HoundPhase.Shade:
                    // At the edge, out of the way, looking on.
                    Vector2 edge = _middle + (dog.Position - _middle).normalized * (_radius - Margin - 0.5f);
                    if (!MoveTo(dog, edge, _config.TrotSpeed, dt))
                    {
                        break;
                    }

                    Face(dog, aim - dog.Position, dt);
                    break;
            }
        }

        void StartCircle(Hound dog, IReadOnlyList<BossTarget> players)
        {
            if (dog.Index == 0 || Other(dog).Phase != HoundPhase.Circle)
            {
                _pairMiddle = Inside(Party(players), _config.CircleReach + Margin);
            }

            Vector2 off = dog.Position - _pairMiddle;
            dog.Turn0 = off.sqrMagnitude > 0.01f ? Mathf.Atan2(off.y, off.x) : dog.Index * Mathf.PI;
            Enter(dog, HoundPhase.Circle);
        }

        /// <summary>Facing the party, each a little to one side, on the far side from where they came over the rim.</summary>
        Vector2 LieSpot(int index)
        {
            Vector2 away = (_middle + new Vector2(0f, _radius) - _pairMiddle);
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.up;
            return Inside(_pairMiddle + away * _config.LieReach + new Vector2(away.y, -away.x) * (index == 0 ? -1.7f : 1.7f));
        }

        void Remember(IReadOnlyList<BossTarget> players)
        {
            _stood.Clear();
            foreach (BossTarget player in players)
            {
                _stood.Add(player.Alive ? player.Position : new Vector3(float.NaN, 0f, 0f));
            }
        }

        bool SomebodyStepped(IReadOnlyList<BossTarget> players)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (i >= _stood.Count)
                {
                    // Somebody new has come.
                    return true;
                }

                Vector3 off = players[i].Position - _stood[i];
                if (players[i].Alive && !float.IsNaN(off.x) && new Vector2(off.x, off.z).magnitude > _config.RiseStep)
                {
                    return true;
                }
            }

            return false;
        }

        void Up()
        {
            foreach (Hound dog in _dogs)
            {
                if (dog.Phase <= HoundPhase.Lie && dog.Phase != HoundPhase.Away)
                {
                    dog.Height = 0f;
                    Enter(dog, HoundPhase.Rise);
                }
            }

            _pairTimer = (Together ? _config.PairEvery : _config.PairEveryAlone) * 0.6f;
            Say(HoundEventKind.Rose, 0, _dogs[0].Position);
        }

        void Stalk(Hound dog, Vector2 aim, bool alive, IReadOnlyList<BossTarget> players)
        {
            if (!alive)
            {
                dog.Speed = 0f;
                return;
            }

            // Whoever stays with the other one has this one in their back.
            if (_focusHits >= _config.FocusHits && _focusOn == Other(dog).Index && Find(players, _focusBy, out BossTarget striker) && striker.Alive)
            {
                _focusHits = 0;
                _focusOn = -1;
                dog.Prey = striker.Id;
                dog.ToFallen = false;
                Enter(dog, HoundPhase.Rush);
                return;
            }

            float distance = (aim - dog.Position).magnitude;
            if (distance <= _config.BiteReach && dog.BiteRest <= 0f)
            {
                Enter(dog, HoundPhase.Bite);
                return;
            }

            Hound other = Other(dog);
            if (dog.TugRest <= 0f && Pair == HoundPair.None && distance > _config.GrabReach + 1f && distance < _config.StalkReach * 2.2f &&
                other.Phase != HoundPhase.Creep && other.Phase != HoundPhase.Grab && other.Phase != HoundPhase.Tug)
            {
                Enter(dog, HoundPhase.Creep);
                return;
            }

            // Round its player, each on its own side, and in when its bite is ready.
            Vector2 from = dog.Position - aim;
            from = from.sqrMagnitude > 0.01f ? from.normalized : Vector2.up;
            float keep = dog.BiteRest <= 0f ? _config.BiteReach * 0.8f : _config.StalkReach;
            Vector2 goal = Inside(aim + Rotate(from, dog.Index == 0 ? 25f : -25f) * keep);
            MoveTo(dog, goal, distance > _config.StalkReach * 1.8f ? _config.RunSpeed * 0.7f : _config.TrotSpeed, _dt, turn: false);
            Face(dog, aim - dog.Position, _dt);
        }

        void Tug(Hound dog, IReadOnlyList<BossTarget> players, float dt)
        {
            if (!Find(players, dog.Holding, out BossTarget held) || !held.Alive || dog.PhaseTime >= _config.TugTime)
            {
                Release(dog);
                Enter(dog, HoundPhase.LetGo);
                return;
            }

            // Backwards, away from the partner if there is one, toward the other dog if not.
            Vector2 partner = Vector2.zero;
            bool any = false;
            foreach (BossTarget player in players)
            {
                if (player.Alive && player.Id != held.Id)
                {
                    partner = Flat(player.Position);
                    any = true;
                }
            }

            Vector2 pull = any ? Flat(held.Position) - partner : Other(dog).Position - Flat(held.Position);
            pull = pull.sqrMagnitude > 0.01f ? pull.normalized : -dog.Forward;
            dog.Position = Inside(dog.Position + pull * (_config.TugSpeed * dt));
            dog.Speed = _config.TugSpeed;
            Face(dog, -pull, dt);
            dog.Drained += dt;
            if (dog.Drained >= TugEvery)
            {
                dog.Drained -= TugEvery;
                _hits.Add(new HoundHit(dog.Index, held.Id, HoundBlow.Tug, pull));
            }
        }

        /// <summary>Where whoever it has is held: in its jaws.</summary>
        public Vector2 Jaws(Hound dog) => dog.Position + dog.Forward * (_config.GrabReach * 0.75f);

        void Herd(Hound dog, IReadOnlyList<BossTarget> players, float dt)
        {
            float u = Mathf.Clamp01(dog.PhaseTime / _config.HerdTime);
            float radius = Mathf.Lerp(_config.HerdFrom, _config.HerdTo, Mathf.SmoothStep(0f, 1f, u));
            float turn = dog.Turn0 + (dog.Index == 0 ? 1f : -1f) * Mathf.PI * 2f * _config.HerdTurns * u;
            Vector2 was = dog.Position;
            dog.Position = _pairMiddle + Round(turn) * radius;
            dog.Speed = (dog.Position - was).magnitude / Mathf.Max(dt, 1e-4f);
            Face(dog, dog.Position - was, dt, snap: true);
            Touch(dog, players, HoundBlow.Herd);
            if (u >= 1f && dog.Index == 1)
            {
                // The ring is shut: whoever is still inside it is caught.
                foreach (BossTarget player in players)
                {
                    Vector2 off = Flat(player.Position) - _pairMiddle;
                    if (player.Alive && off.magnitude <= _config.HerdTo + _config.BodyReach && _caught.Add(player.Id))
                    {
                        _hits.Add(new HoundHit(dog.Index, player.Id, HoundBlow.Herd, off.sqrMagnitude > 0.01f ? off.normalized : dog.Forward));
                    }
                }

                foreach (Hound one in _dogs)
                {
                    // On past each other, out of the ring.
                    one.Speed = 6f;
                    Skid(one, SkidTime);
                }
            }
        }

        void Over(Hound dog, IReadOnlyList<BossTarget> players, float dt)
        {
            Hound leaper = _dogs[1 - _leaper], ducker = _dogs[_leaper];
            bool isLeaper = dog == leaper;
            Find(players, leaper.Prey, out BossTarget prey);
            if (!prey.Alive)
            {
                Find(players, leaper.Target, out prey);
            }

            Vector2 aim = prey.Alive ? Flat(prey.Position) : _middle;
            if (isLeaper)
            {
                dog.Speed = 0f;
                Face(dog, aim - dog.Position, dt);
                if (dog.PhaseTime >= _config.DuckTime && ducker.Settled)
                {
                    _landAt = Inside(aim, Margin);
                    dog.From = dog.Position;
                    Say(HoundEventKind.Leapt, dog.Index, dog.Position);
                    Enter(dog, HoundPhase.Leap);
                    Enter(ducker, HoundPhase.Rise);
                    ducker.PhaseTime = _config.RiseTime - RiseQuick;
                }

                return;
            }

            // Flat in front of the other, its back the step it leaps from.
            Vector2 toward = aim - leaper.Position;
            toward = toward.sqrMagnitude > 0.01f ? toward.normalized : leaper.Forward;
            Vector2 spot = Inside(leaper.Position + toward * 1.6f);
            if (!dog.Settled)
            {
                dog.Settled = MoveTo(dog, spot, _config.RunSpeed, dt) || dog.PhaseTime >= _config.DuckTime * 0.6f;
                if (dog.Settled)
                {
                    dog.Position = spot;
                    dog.Heading = Mathf.Atan2(toward.x, toward.y) * Mathf.Rad2Deg + 90f;
                }
            }
        }

        void Rush(Hound dog, IReadOnlyList<BossTarget> players, float dt)
        {
            if (dog.ToFallen)
            {
                Hound fallen = Other(dog);
                if (!fallen.IsDown)
                {
                    Enter(dog, HoundPhase.Stalk);
                    return;
                }

                // Over the fallen one's open side.
                Vector2 spot = Inside(fallen.Position + fallen.Right * (_config.WatchReach + 0.3f));
                if (MoveTo(dog, spot, _config.RunSpeed, dt))
                {
                    dog.Guard = 0f;
                    Enter(dog, HoundPhase.Watch);
                }

                return;
            }

            // Round behind whoever keeps striking the other one.
            if (!Find(players, dog.Prey, out BossTarget prey) || !prey.Alive)
            {
                Enter(dog, HoundPhase.Stalk);
                return;
            }

            Vector2 at = Flat(prey.Position), from = at - Other(dog).Position;
            from = from.sqrMagnitude > 0.01f ? from.normalized : -dog.Forward;
            Vector2 behind = Inside(at + from * _config.BehindReach);
            if (MoveTo(dog, behind, _config.RunSpeed, dt) || dog.PhaseTime >= _config.RushMost)
            {
                Face(dog, at - dog.Position, dt, snap: true);
                Enter(dog, HoundPhase.Pounce);
            }
        }

        void Watch(Hound dog, float dt)
        {
            Hound fallen = Other(dog);
            dog.Speed = 0f;
            if (!fallen.IsDown)
            {
                Enter(dog, HoundPhase.Stalk);
                return;
            }

            Face(dog, fallen.Position - dog.Position, dt);
            fallen.Waking += dt / (Together ? _config.WakeTime : _config.WakeTimeAlone);
            if (fallen.Waking >= 1f)
            {
                fallen.Waking = 0f;
                fallen.Life = MaxLife * _config.WakeHealth;
                Enter(fallen, HoundPhase.Wake);
                Enter(dog, HoundPhase.Stalk);
                _pairTimer = Mathf.Max(_pairTimer, 1.5f);
                Say(HoundEventKind.Woke, fallen.Index, fallen.Position);
            }
        }

        void Howled()
        {
            Howls++;
            Night = !Night;
            Pair = HoundPair.None;
            SoloLeft = _config.HowlSolo;
            int solid = Night ? 1 : 0;
            foreach (Hound dog in _dogs)
            {
                dog.Solid = dog.Index == solid || SoloLeft <= 0f;
                Enter(dog, dog.Solid ? HoundPhase.Stalk : HoundPhase.Shade);
            }

            _pairTimer = 1f;
            Say(HoundEventKind.Howled, solid, _dogs[solid].Position);
        }

        void Skid(Hound dog, float time)
        {
            Enter(dog, HoundPhase.Skid);
            dog.From = new Vector2(time, 0f);
        }

        void TickEnd(float dt)
        {
            _beatenTime += dt;
            if (_beatenTime < _config.RestDelay)
            {
                return;
            }

            foreach (Hound dog in _dogs)
            {
                dog.PhaseTime += dt;
                Vector2 spot = RestSpot(dog.Index);
                switch (dog.Phase)
                {
                    case HoundPhase.Down:
                        dog.Solid = true;
                        Enter(dog, HoundPhase.Wake);
                        break;
                    case HoundPhase.Wake when dog.PhaseTime >= _config.WakeAnimTime:
                        Enter(dog, HoundPhase.Walk);
                        break;
                    case HoundPhase.Walk:
                        if (MoveTo(dog, spot, _config.WalkSpeed, dt))
                        {
                            Enter(dog, HoundPhase.Rest);
                            Say(HoundEventKind.Rested, dog.Index, dog.Position);
                        }

                        break;
                    case HoundPhase.Rest:
                        dog.Speed = 0f;
                        dog.Heading = Mathf.MoveTowardsAngle(dog.Heading, _restHeading, _config.TurnSpeed * dt);
                        break;
                }
            }
        }

        /// <summary>By the pear tree, the second beside the first with its head across the other's neck.</summary>
        public Vector2 RestSpot(int index)
        {
            float h = _restHeading * Mathf.Deg2Rad;
            Vector2 forward = new Vector2(Mathf.Sin(h), Mathf.Cos(h)), right = new Vector2(forward.y, -forward.x);
            return index == 0 ? _rest : _rest + right * 0.6f - forward * 0.06f;
        }

        // ---- Contact --------------------------------------------------------------------------------------------------

        /// <summary>Anybody its body runs into, once each for the whole move.</summary>
        void Touch(Hound dog, IReadOnlyList<BossTarget> players, HoundBlow blow)
        {
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - dog.Position;
                if (player.Alive && off.magnitude <= _config.BodyReach && _caught.Add(player.Id))
                {
                    Vector2 side = off - dog.Forward * Vector2.Dot(off, dog.Forward);
                    Vector2 push = (dog.Forward + (side.sqrMagnitude > 0.01f ? side.normalized : dog.Right)).normalized;
                    _hits.Add(new HoundHit(dog.Index, player.Id, blow, push));
                }
            }
        }

        void Cone(Hound dog, IReadOnlyList<BossTarget> players, float reach, float halfAngle, HoundBlow blow)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive && InCone(dog, Flat(player.Position), reach, halfAngle))
                {
                    _hits.Add(new HoundHit(dog.Index, player.Id, blow, dog.Forward));
                }
            }
        }

        bool InCone(Hound dog, Vector2 at, float reach, float halfAngle)
        {
            Vector2 off = at - dog.Position;
            return off.magnitude <= reach && (off.sqrMagnitude < 0.04f || Vector2.Angle(dog.Forward, off) <= halfAngle);
        }

        /// <summary>When it would bite this player, if it is about to (s), or -1.</summary>
        public float TimeToBite(Hound dog, Vector3 player)
        {
            bool bites = dog.Phase == HoundPhase.Bite || dog.Phase == HoundPhase.Pounce || dog.Phase == HoundPhase.Grab;
            if (!bites || dog.Struck)
            {
                return -1f;
            }

            float hit = dog.Phase == HoundPhase.Bite ? _config.BiteHit : dog.Phase == HoundPhase.Grab ? _config.GrabHit : _config.PounceHit;
            return InCone(dog, Flat(player), (dog.Phase == HoundPhase.Pounce ? _config.PounceReach : _config.BiteReach) * 1.2f, 75f) ? hit - dog.PhaseTime : -1f;
        }

        // ---- Moving ---------------------------------------------------------------------------------------------------

        /// <returns>True once it is there.</returns>
        bool MoveTo(Hound dog, Vector2 goal, float speed, float dt, bool turn = true)
        {
            goal = Inside(goal);
            Vector2 off = goal - dog.Position;
            float step = speed * dt;
            if (off.magnitude <= Mathf.Max(step, 0.05f))
            {
                dog.Position = goal;
                dog.Speed = dt > 0f ? off.magnitude / dt : 0f;
                return true;
            }

            dog.Position += off.normalized * step;
            dog.Speed = speed;
            if (turn)
            {
                Face(dog, off, dt);
            }

            return false;
        }

        void Face(Hound dog, Vector2 way, float dt, bool snap = false)
        {
            if (way.sqrMagnitude < 1e-6f)
            {
                return;
            }

            float wanted = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
            dog.Heading = snap ? wanted : Mathf.MoveTowardsAngle(dog.Heading, wanted, _config.TurnSpeed * dt);
        }

        Vector2 Tangent(Hound dog)
        {
            Vector2 off = dog.Position - _pairMiddle;
            Vector2 tangent = new Vector2(-off.y, off.x) * (dog.Index == 0 ? 1f : -1f);
            return tangent.sqrMagnitude > 0.01f ? tangent : dog.Forward;
        }

        bool IsIn(Vector2 at) => (at - _middle).magnitude <= _radius - Margin;

        Vector2 Inside(Vector2 at, float margin = Margin)
        {
            Vector2 off = at - _middle;
            float most = Mathf.Max(0f, _radius - margin);
            return off.magnitude > most ? _middle + off.normalized * most : at;
        }

        static Vector2 Party(IReadOnlyList<BossTarget> players)
        {
            Vector2 sum = Vector2.zero;
            int count = 0;
            foreach (BossTarget player in players)
            {
                if (player.Alive)
                {
                    sum += Flat(player.Position);
                    count++;
                }
            }

            return count > 0 ? sum / count : Vector2.zero;
        }

        static bool Find(IReadOnlyList<BossTarget> players, int id, out BossTarget found)
        {
            foreach (BossTarget player in players)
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

        static Vector2 Round(float turn) => new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        static void Enter(Hound dog, HoundPhase phase)
        {
            dog.Phase = phase;
            dog.PhaseTime = 0f;
            dog.Struck = false;
        }
    }
}
