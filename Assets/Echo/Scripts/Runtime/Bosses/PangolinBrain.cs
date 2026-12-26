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

        /// <summary>It has had enough of rolling and sits dazed.</summary>
        Uncurl,

        /// <summary>Burst open by being sent back too often: it lies on its back.</summary>
        Back,

        /// <summary>Its claws were parried, or it was struck too hard while its blades grew.</summary>
        Reel,

        /// <summary>Braced, away from everybody: its broken blades grow again, one after another.</summary>
        Regrow,
        Folded,
    }

    public enum PangolinAttack
    {
        Roll,
        Throw,
        Rake,
        Whip,
    }

    public enum PangolinBlow
    {
        Roll,
        Rake,
        Whip,
        Blade,
    }

    public readonly struct PangolinHit
    {
        public readonly int Id;
        public readonly PangolinBlow Blow;
        public readonly Vector2 Push;

        /// <summary>The blade, if it was one.</summary>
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

        /// <summary>Somebody sent it back; the number says how often by now.</summary>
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
    /// another, and its coat turns every blow; but a parry or a heavy blow from the ground sends it back, and sent back often
    /// enough in one go it bursts open. On its feet it rakes whoever is in front of it, whips whoever is beside or behind it, and
    /// throws the blades from its back, which come home through the party. Every blade that is broken leaves its coat thinner, until
    /// it gets away for a moment and grows them again; who follows it there and strikes hard enough stops that and fells it.
    /// Later the furnace pours into the middle of the court, and the ball that has rolled through that burns.
    /// </summary>
    public sealed class PangolinBrain
    {
        // From the clips of Art/Blender/Claude/KilnPangolin (30 frames a second).
        public const float RiseTime = 94 / 30f, CurlTime = 21 / 30f, WhipTime = 54 / 30f, ThrowTime = 48 / 30f, RakeTime = 64 / 30f;
        const float ThrowAt = 27 / 30f, LockRake = 0.12f;
        static readonly Vector2[] Swipes = { new Vector2(18 / 30f, 24 / 30f), new Vector2(40 / 30f, 46 / 30f) };

        /// <summary>How far round its tail has gone in the clip (seconds, degrees).</summary>
        static readonly Vector2[] TailTurn = { new Vector2(20 / 30f, -17f), new Vector2(24 / 30f, 40f), new Vector2(36 / 30f, 300f), new Vector2(42 / 30f, 366f) };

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

        readonly PangolinConfig _config;
        readonly RamCourt _court;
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
        float _grace;
        float _beside;
        float _temper;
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

        public PangolinBrain(PangolinConfig config, RamCourt court)
        {
            _config = config;
            _court = court;
            _blades = new PangolinBlades(config, court);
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
        public PangolinBlades Blades => _blades;
        public IReadOnlyList<PangolinEvent> Events => _events;
        public int Attacks(PangolinAttack kind) => _attacks[(int)kind];

        /// <summary>How often it has been sent back in this go, and how often it takes.</summary>
        public int Returns { get; private set; }
        public int ReturnsNeeded => Together ? _config.Returns : _config.ReturnsAlone;

        /// <summary>How often it has burst open.</summary>
        public int Cracks { get; private set; }

        /// <summary>It digs in at the edge, turning on the spot.</summary>
        public bool Digs => Phase == PangolinPhase.Roll && _dig > 0f;
        public bool IsAlight => _alight > 0f;

        /// <summary>The metal runs into the middle now; a thin thread of it shows where, before.</summary>
        public bool Pours { get; private set; }
        public bool PourWarns { get; private set; }
        public Vector2 Middle => _court.Middle;

        /// <summary>How many blades its coat lacks.</summary>
        public int Missing => _blades.Broken + _blades.Out;

        /// <summary>What a blow on its coat counts for.</summary>
        public float Coat => Mathf.Lerp(_config.CoatShare, _config.BareShare, (float)Missing / _config.BladesToBare);

        /// <summary>Every blow counts, wherever it lands.</summary>
        public bool IsOpen => Phase == PangolinPhase.Reel || Phase == PangolinPhase.Uncurl || Phase == PangolinPhase.Back && PhaseTime < _config.BackOpen - 0.5f;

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
        public int Swipe => Phase != PangolinPhase.Rake ? -1 : Within(Swipes[0]) ? 0 : Within(Swipes[1]) ? 1 : -1;
        bool Within(Vector2 span) => PhaseTime >= span.x && PhaseTime < span.y;

        /// <summary>The way its tail points while it whips round (degrees).</summary>
        public float TailHeading => Heading + 180f + TailAt(PhaseTime);
        public bool TailBites => Phase == PangolinPhase.Whip && PhaseTime >= TailTurn[0].x && PhaseTime <= TailTurn[TailTurn.Length - 1].x;

        static Vector2 Way(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        static float Toward(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        float Rolls => (Together ? _config.RollSpeed : _config.RollSpeedAlone) + _config.RollFaster * Stage;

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
            Pours = PourWarns = _settles = _whipped = _retreats = false;
            _targetId = -1;
            _cursor = _step = _legs = _throwsLeft = 0;
            _speed = _dig = _grace = _beside = _temper = _alight = _sinceTrail = _pourTime = _bare = _grows = _growHurt = 0f;
            Enter(PangolinPhase.Asleep);
        }

        public void Begin()
        {
            if (Phase == PangolinPhase.Asleep)
            {
                Enter(PangolinPhase.Rise);
            }
        }

        /// <summary>Its health is gone.</summary>
        public void Fold()
        {
            _blades.Clear();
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
        public void Hurt(float damage)
        {
            if (Phase == PangolinPhase.Regrow)
            {
                _growHurt += damage;
                if (_growHurt >= (Together ? _config.RegrowStop : _config.RegrowStopAlone))
                {
                    _bare = _config.BareTime - _config.RegrowAgain;
                    _between.Add(new PangolinEvent(PangolinEventKind.GrowthStopped, Position, _blades.Broken));
                    Enter(PangolinPhase.Reel);
                }
            }
            else if (!IsOpen)
            {
                _temper += damage;
            }
        }

        /// <summary>Somebody parried its claws.</summary>
        public void Parried()
        {
            if (Phase == PangolinPhase.Rake)
            {
                _speed = 0f;
                Enter(PangolinPhase.Reel);
            }
        }

        /// <summary>Somebody sends the ball back this way. Returns whether it goes.</summary>
        public bool SendBack(Vector2 way)
        {
            if (Phase != PangolinPhase.Roll || _grace > 0f || _settles || way.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            Returns++;
            _grace = Grace;
            _dig = 0f;
            _struck.Clear();
            Heading = Toward(way);
            if (Returns >= ReturnsNeeded)
            {
                Cracks++;
                _alight = 0f;
                _speed = 8f;
                _between.Add(new PangolinEvent(PangolinEventKind.Cracked, Position, Returns));
                Enter(PangolinPhase.Back);
                return true;
            }

            _speed = Mathf.Min(_speed * _config.ReturnFaster, _config.FastestRoll);
            _legs++;
            _between.Add(new PangolinEvent(PangolinEventKind.Returned, Position, Returns));
            return true;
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
            if (Phase == PangolinPhase.Rake && InRake(off, 0.4f))
            {
                foreach (Vector2 swipe in Swipes)
                {
                    float at = (swipe.x + swipe.y) * 0.5f;
                    if (at > PhaseTime)
                    {
                        return at - PhaseTime;
                    }
                }
            }

            if (Phase == PangolinPhase.Roll && !Digs && _speed > Gentle)
            {
                float along = Vector2.Dot(off, Forward), aside = Mathf.Abs(off.x * Forward.y - off.y * Forward.x);
                if (along > 0f && aside < _config.BallRadius + Touch)
                {
                    return Mathf.Max(0.001f, (along - _config.BallRadius) / _speed);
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

            Watch(dt, players);
            _grace = Mathf.Max(0f, _grace - dt);
            _alight = Mathf.Max(0f, _alight - dt);
            _bare = _blades.Broken > 0 ? _bare + dt : 0f;
            TickBlades(dt, players);
            TickPour(dt);
            switch (Phase)
            {
                case PangolinPhase.Rise:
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
                case PangolinPhase.Uncurl:
                    if (PhaseTime >= _config.UncurlOpen)
                    {
                        Stalk(players);
                    }

                    break;
                case PangolinPhase.Back:
                    // It slides a little, spinning.
                    _speed = Mathf.Max(0f, 8f * (1f - PhaseTime / SlideTime));
                    Position = _court.Inside(Position + Forward * (_speed * dt), _config.EdgeKeep);
                    if (PhaseTime >= _config.BackOpen)
                    {
                        Stalk(players);
                    }

                    break;
                case PangolinPhase.Reel:
                    if (PhaseTime >= _config.ReelOpen)
                    {
                        Stalk(players);
                    }

                    break;
                case PangolinPhase.Regrow:
                    TickRegrow(dt, players);
                    break;
            }

            return _hits;
        }

        /// <summary>The one short warning it gives (s): how long it digs in at the edge before it rolls again; 0 otherwise.</summary>
        public float Tell => Digs ? _config.DigTime : 0f;

        bool Passed(float at, float dt) => PhaseTime >= at && PhaseTime - dt < at;

        void Enter(PangolinPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }

        /// <summary>Where everyone is going, and for how long somebody has stayed at its side or behind it.</summary>
        void Watch(float dt, IReadOnlyList<BossTarget> players)
        {
            bool beside = false;
            foreach (BossTarget player in players)
            {
                Vector2 at = Flat(player.Position);
                if (_lastSeen.TryGetValue(player.Id, out Vector2 was))
                {
                    _going.TryGetValue(player.Id, out Vector2 going);
                    _going[player.Id] = Vector2.Lerp(going, Vector2.ClampMagnitude((at - was) / dt, 8f), 1f - Mathf.Exp(-14f * dt));
                }

                _lastSeen[player.Id] = at;
                beside |= player.Alive && IsBeside(at);
            }

            bool onGuard = Phase == PangolinPhase.Stalk;
            _beside = beside && onGuard ? _beside + dt : Mathf.Max(0f, _beside - dt);
        }

        bool IsBeside(Vector2 at)
        {
            Vector2 off = at - Position;
            return off.magnitude < _config.CloseRange && Vector2.Angle(Forward, off) > 60f;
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
            }
        }

        /// <summary>From its first stage on the furnace pours into the middle, over and over.</summary>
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
                _events.Add(new PangolinEvent(PangolinEventKind.PourEnds, _court.Middle));
            }
            else if (!Pours && !PourWarns && _pourTime >= 0f)
            {
                PourWarns = true;
                _pourTime = 0f;
                _events.Add(new PangolinEvent(PangolinEventKind.PourWarns, _court.Middle));
            }
            else if (PourWarns && _pourTime >= _config.PourWarning)
            {
                PourWarns = false;
                Pours = true;
                _pourTime = 0f;
                _events.Add(new PangolinEvent(PangolinEventKind.PourRuns, _court.Middle));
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
            _speed = _temper = 0f;
            Next(players);
            _retreats = _blades.Broken > 0 && _bare >= _config.BareTime;
            Attack = Order[_step++ % Order.Length];
            _circling = _step % 2 == 0 ? -_circling : _circling;
            Position = _court.Inside(Position, _config.EdgeKeep);
            Enter(PangolinPhase.Stalk);
        }

        void TickStalk(float dt, IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, out BossTarget target))
            {
                Next(players);
                Pace(Position + Forward * 3f, _config.WalkSpeed, dt);
                return;
            }

            // Whoever stays at its side meets its tail, but not twice running: then its next attack comes first.
            if (_beside >= _config.CloseTime && !_whipped || _temper >= _config.Temper)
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
            if (PhaseTime >= BossNumbers.Rest(Mathf.Lerp(_config.StalkTime, _config.StalkTimeLate, _config.Stages.Length > 0 ? (float)Stage / _config.Stages.Length : 0f)))
            {
                switch (Attack)
                {
                    case PangolinAttack.Roll:
                    case PangolinAttack.Rake when PhaseTime >= _config.StalkMost:
                        Curl();
                        return;
                    case PangolinAttack.Throw when _blades.Out > 0:
                        // Its last ones aren't home yet.
                        Curl();
                        return;
                    case PangolinAttack.Throw:
                        Throw(Together && Stage > 0 || Stage > 1 ? 2 : 1);
                        return;
                    case PangolinAttack.Rake when off.magnitude < _config.RakeReach - 0.7f && Vector2.Angle(Forward, off) < 45f:
                        _attacks[(int)PangolinAttack.Rake]++;
                        _whipped = false;
                        _speed = 0f;
                        _swipe = -1;
                        Enter(PangolinPhase.Rake);
                        return;
                }
            }

            if (Attack == PangolinAttack.Rake)
            {
                Pace(at, _config.ChaseSpeed, dt);
            }
            else
            {
                Pace(_court.Inside(at + Way(Toward(-off) + 40f * _circling) * _config.Round, _config.EdgeKeep), _config.WalkSpeed, dt);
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

            _temper = 0f;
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
                Turn(way, _config.TurnSpeed, dt);
            }

            float straight = Mathf.Clamp01(Vector2.Dot(way.normalized, Forward));
            _speed = Mathf.MoveTowards(_speed, speed * Mathf.Lerp(0.4f, 1f, straight), 22f * dt);
            Position = _court.Inside(Position + Forward * (_speed * dt), _config.EdgeKeep);
        }

        /// <summary>It has had enough: its tail for whoever is near, but not twice running; otherwise it rolls itself up.</summary>
        void Answer(IReadOnlyList<BossTarget> players)
        {
            _beside = _temper = _speed = 0f;
            if (!_whipped && Near(players, _config.TailReach))
            {
                _whipped = true;
                Attack = PangolinAttack.Whip;
                _attacks[(int)PangolinAttack.Whip]++;
                _struck.Clear();
                Enter(PangolinPhase.Whip);
                return;
            }

            Curl();
        }

        bool InRake(Vector2 off, float more = 0f) => off.magnitude < _config.RakeReach + more && Vector2.Angle(Forward, off) < _config.RakeAngle;

        void TickRake(float dt, IReadOnlyList<BossTarget> players)
        {
            int swipe = Swipe;
            if (swipe != _swipe)
            {
                _swipe = swipe;
                _struck.Clear();
            }

            float next = PhaseTime < Swipes[0].x ? Swipes[0].x : Swipes[1].x;
            if (swipe < 0 && PhaseTime < next - LockRake && Find(players, out BossTarget target))
            {
                // It follows a step, so that a step back is not enough.
                Vector2 off = Flat(target.Position) - Position;
                Turn(off, 130f, dt);
                if (off.magnitude > 2.8f)
                {
                    Position = _court.Inside(Position + Forward * (_config.RakeStep * dt), _config.EdgeKeep);
                }
            }

            if (swipe >= 0 && PhaseTime >= Mathf.Lerp(Swipes[swipe].x, Swipes[swipe].y, 0.4f))
            {
                foreach (BossTarget player in players)
                {
                    Vector2 off = Flat(player.Position) - Position;
                    if (player.Alive && InRake(off) && _struck.Add(player.Id))
                    {
                        _hits.Add(new PangolinHit(player.Id, PangolinBlow.Rake, off.sqrMagnitude > 0.01f ? off.normalized : Forward));
                    }
                }
            }

            if (PhaseTime >= RakeTime)
            {
                Stalk(players);
            }
        }

        static float TailAt(float time)
        {
            for (int i = 1; i < TailTurn.Length; i++)
            {
                if (time < TailTurn[i].x)
                {
                    return Mathf.Lerp(TailTurn[i - 1].y, TailTurn[i].y, Mathf.InverseLerp(TailTurn[i - 1].x, TailTurn[i].x, time));
                }
            }

            return TailTurn[TailTurn.Length - 1].y;
        }

        void TickWhip(float dt, IReadOnlyList<BossTarget> players)
        {
            float from = TailAt(PhaseTime - dt), to = TailAt(PhaseTime);
            if (to > from)
            {
                foreach (BossTarget player in players)
                {
                    Vector2 off = Flat(player.Position) - Position;
                    if (!player.Alive || off.magnitude > _config.TailReach || player.Position.y > _blades.Floor + _config.TailHeight)
                    {
                        continue;
                    }

                    // Where the player is on the way the tail goes.
                    float at = Mathf.Repeat(Toward(off) - Heading - 180f - from, 360f);
                    if (at <= to - from && _struck.Add(player.Id))
                    {
                        Vector2 along = new Vector2(off.y, -off.x).normalized;
                        _hits.Add(new PangolinHit(player.Id, PangolinBlow.Whip, (off.normalized + along).normalized));
                    }
                }
            }

            if (PhaseTime >= WhipTime)
            {
                Stalk(players);
            }
        }

        // ---- Its blades ---------------------------------------------------------------------------------------------------------

        void Throw(int times)
        {
            _attacks[(int)PangolinAttack.Throw]++;
            _whipped = false;
            _throwsLeft = times;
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
                    _blades.Throw(Position + Forward * 1.2f, _aims, Together ? _config.Blades : _config.BladesAlone);
                    _events.Add(new PangolinEvent(PangolinEventKind.Thrown, Position));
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
                Stalk(players);
            }
        }

        // ---- Rolled up ------------------------------------------------------------------------------------------------------------

        void Curl()
        {
            Attack = PangolinAttack.Roll;
            _attacks[(int)PangolinAttack.Roll]++;
            _whipped = false;
            _speed = 0f;
            Enter(PangolinPhase.Curl);
        }

        void Roll(IReadOnlyList<BossTarget> players)
        {
            Returns = 0;
            _legs = (Together ? _config.Rolls : _config.RollsAlone) + _config.MoreRolls * Stage;
            _settles = false;
            _dig = 0f;
            _speed = Rolls;
            Enter(PangolinPhase.Roll);
            Launch(players);
        }

        void Launch(IReadOnlyList<BossTarget> players)
        {
            _legs--;
            _struck.Clear();
            Vector2 way = Aim(players) - Position;
            if (way.sqrMagnitude > 0.01f)
            {
                Heading = Toward(way);
            }

            _events.Add(new PangolinEvent(PangolinEventKind.Launch, Position));
        }

        void TickRoll(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_dig > 0f)
            {
                _dig -= dt;
                if (_dig <= 0f)
                {
                    Launch(players);
                }

                return;
            }

            if (_settles)
            {
                _speed = Mathf.Max(0f, _speed - Slows * dt);
                if (_speed <= 1f)
                {
                    _speed = _alight = 0f;
                    Position = _court.Inside(Position, _config.EdgeKeep);
                    Enter(PangolinPhase.Uncurl);
                    return;
                }
            }
            else if (_grace <= 0f && Find(players, out _))
            {
                Vector2 way = Aim(players) - Position;
                if (Vector2.Dot(way, Forward) > 3f)
                {
                    Turn(way, _config.Swerve, dt);
                }
            }

            float room = _court.ToEdge(Position, Forward, _config.BallRadius);
            float step = Mathf.Min(room, _speed * dt);
            if (_speed > Gentle)
            {
                Bowl(players, step);
            }

            Position += Forward * step;
            Burn(step);
            if (step < room)
            {
                return;
            }

            _events.Add(new PangolinEvent(PangolinEventKind.Bounce, Position));
            Next(players);
            _dig = _config.DigTime;
            if (_legs > 0 && !_settles)
            {
                return;
            }

            // Enough: it comes off the edge once more and runs down toward the middle.
            _settles = true;
            _dig = 0f;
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

        /// <summary>Through the metal it catches fire; burning, it leaves a trail.</summary>
        void Burn(float step)
        {
            bool metal = Pours && (Position - _court.Middle).magnitude < _config.PourRadius;
            if (metal)
            {
                if (_alight <= 0f)
                {
                    _events.Add(new PangolinEvent(PangolinEventKind.Alight, Position));
                    _sinceTrail = 0f;
                }

                _alight = _config.AlightTime;
                return;
            }

            _sinceTrail += step;
            if (_alight > 0f && _sinceTrail >= _config.TrailSpacing)
            {
                _sinceTrail = 0f;
                _events.Add(new PangolinEvent(PangolinEventKind.Trail, Position));
            }
        }
    }
}
