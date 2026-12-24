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

        /// <summary>Low and slow, turning after its target: a rake or a skip is coming.</summary>
        Aim,

        /// <summary>A <see cref="RayFlight"/> under way.</summary>
        Strike,
        Dive,

        /// <summary>Only its shadow shows, following its target.</summary>
        Under,

        /// <summary>The water swells where it will come out.</summary>
        Swell,

        /// <summary>Low on the water with a relay open, or both.</summary>
        Drift,

        /// <summary>Its tail swings round behind it.</summary>
        Lash,

        /// <summary>It lies on the water. It is over.</summary>
        Settled,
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

    /// <summary>A ring of water it has just sent out.</summary>
    public readonly struct RaySplash
    {
        public readonly Vector2 At;

        /// <summary>From a landing; otherwise from a skip's touch, which runs out sooner.</summary>
        public readonly bool Big;

        public RaySplash(Vector2 at, bool big)
        {
            At = at;
            Big = big;
        }
    }

    /// <summary>
    /// The Mirror Ray's timing, flight and decisions, engine-free. It is always on the move: it glides overhead to where an attack
    /// can begin, turns after one player, and strikes along a line that is fixed a moment before. Each strike leaves it low on
    /// the water with a relay open on the side it used, or both. Whoever keeps to the pool's edge is charged across it; whoever
    /// stays behind it meets its tail. Later its reflection repeats each attack from the other side.
    /// </summary>
    public sealed class MirrorRayBrain
    {
        public const int Left = 0, Right = 1;
        const float EdgeShare = 0.76f, HomeShare = 0.55f;
        const float DriftSpeed = 1.5f, AimSpeed = 1.8f, AimTurn = 300f;

        static readonly RayAttack[] Order = { RayAttack.Rake, RayAttack.Breach, RayAttack.Rake, RayAttack.Skip, RayAttack.Breach, RayAttack.Rake, RayAttack.Skip };

        readonly MirrorRayConfig _config;
        readonly PoolShape _pool;
        readonly float _floor;
        readonly List<RayHit> _hits = new List<RayHit>();
        readonly List<RaySplash> _splashes = new List<RaySplash>();
        readonly HashSet<int> _struck = new HashSet<int>();
        readonly HashSet<int> _struckByEcho = new HashSet<int>();
        readonly Dictionary<int, float> _atEdge = new Dictionary<int, float>();
        readonly Dictionary<int, Vector2> _lastSeen = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> _going = new Dictionary<int, Vector2>();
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
        bool _second;
        bool _lashed;
        bool _parried;
        float _speed;
        float _driftLength;
        float _glideLeast;

        RayFlight _echo;
        RayAttack _echoAttack;
        int _echoTarget;
        int _echoSide;
        float _echoTime = -1f;
        float _echoDistance;
        Vector2 _echoFrom;
        float _echoHeading;
        bool _echoLanded;

        /// <param name="floor">The height players stand at in the pool.</param>
        public MirrorRayBrain(MirrorRayConfig config, PoolShape pool, float floor)
        {
            _config = config;
            _pool = pool;
            _floor = floor;
            Reset();
        }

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

        /// <summary>Set by the owner as the fight begins: two play.</summary>
        public bool Together { get; set; }

        /// <summary>Attacks of one kind begun.</summary>
        public int Attacks(RayAttack kind) => _attacks[(int)kind];
        public int Lashes { get; private set; }
        public int Echoes { get; private set; }

        /// <summary>Openings so far.</summary>
        public int Openings { get; private set; }

        public IReadOnlyList<RaySplash> Splashes => _splashes;
        public bool IsOpen(int side) => _open[side] > 0f && _room[side] > 0f;

        /// <summary>The low wing of a rake: 1 right, -1 left.</summary>
        public int Side => _side;

        /// <summary>It is down among the players, so that they cannot walk through it.</summary>
        public bool IsLow => Phase == RayPhase.Drift || Phase == RayPhase.Lash || Phase == RayPhase.Aim;

        /// <summary>Where it was defeated when settling, for Crown Piece drop placement (PT-29).</summary>
        public Vector2 SettledAt { get; private set; }

        /// <summary>Opacity [0..1] of its underwater silhouette as it dives and swims away after defeat (PT-29).</summary>
        public float SettledShadowFade
        {
            get
            {
                if (Phase != RayPhase.Settled)
                {
                    return 0f;
                }

                float fadeIn = Mathf.Clamp01((PhaseTime - 0.35f) / 0.65f);
                float fadeOut = 1f - Mathf.Clamp01((PhaseTime - 3.2f) / 2.2f);
                return fadeIn * fadeOut;
            }
        }

        /// <summary>Its swing has begun: 0 to 1; -1 when it doesn't swing.</summary>
        public float LashShare => Phase == RayPhase.Lash && PhaseTime >= _config.LashTell ? Mathf.Min(1f, (PhaseTime - _config.LashTell) / _config.LashTime) : -1f;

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

        /// <summary>The flight it is on; null while it still rises.</summary>
        public RayFlight EchoFlight => _echo;
        public RayAttack EchoAttack => _echoAttack;
        public RayPose EchoPose { get; private set; }

        /// <summary>0 not there, 1 at its clearest.</summary>
        public float EchoShown { get; private set; }

        /// <summary>Where a breach of it will come up.</summary>
        public Vector2 EchoFrom => _echoFrom;

        /// <summary>How far its coming has got: 0 to 1.</summary>
        public float EchoRise => _echoTime < 0f ? 0f : Mathf.Clamp01(_echoTime / _config.EchoTell);

        bool EchoWanted => ChargeLeft <= (Together ? _config.EchoFromTogether : _config.EchoFrom);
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
            _second = _lashed = _parried = false;
            _atEdge.Clear();
            _lastSeen.Clear();
            _going.Clear();
            _open[0] = _open[1] = 0f;
            ChargeLeft = 1f;
            StopEcho();
            Enter(RayPhase.Waiting);
        }

        /// <summary>Its charge is spent: it dives smoothly into the water and swims away (PT-29).</summary>
        public void Settle()
        {
            SettledAt = _pool.Keep(_pose.Position, 0.85f);
            Flight = null;
            StopEcho();
            _open[0] = _open[1] = 0f;
            Vector2 farEdge = _pool.Centre + new Vector2(_pool.Radii.x * 0.75f, _pool.Radii.y * 0.75f);
            Vector2 away = farEdge - _pose.Position;
            if (away.sqrMagnitude > 0.25f)
            {
                _pose.Heading = RayPose.HeadingOf(away);
            }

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

        /// <summary>The low wing has met a sword at the right moment: it comes down where it is, with both relays open.</summary>
        public void Parried()
        {
            if (Phase == RayPhase.Strike && Flight.Attack == RayAttack.Rake)
            {
                _parried = true;
            }
        }

        /// <summary>The same for its reflection, which breaks.</summary>
        public void EchoParried() => StopEcho();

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

        float AimLength => _plan == RayAttack.Skip ? _config.SkipTell : _second ? _config.SecondTell : _config.RakeTell;

        // ---- Time ---------------------------------------------------------------------------------------------------------

        /// <summary>Moves on. Returns who was caught now.</summary>
        public IReadOnlyList<RayHit> Tick(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _splashes.Clear();
            if (deltaTime <= 0f)
            {
                return _hits;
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
                    _pose.Height = Mathf.Lerp(_config.GlideHeight, -2f, u * u);
                    Hold(deltaTime, -34f, -24f, 9f, 0f, -12f);
                    if (u >= 1f)
                    {
                        Enter(RayPhase.Under);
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

                case RayPhase.Settled:
                    // Dive smoothly nose-down beneath the water surface (0..1.15 s), then glide away underwater (PT-29).
                    if (PhaseTime < 1.15f)
                    {
                        float diveU = Mathf.Clamp01(PhaseTime / 1.15f);
                        _speed = Mathf.MoveTowards(_speed, 4.2f, 8f * deltaTime);
                        _pose.Position += _pose.Forward * (_speed * deltaTime);
                        _pose.Pitch = Mathf.Lerp(_pose.Pitch, -40f * Mathf.Sin(diveU * Mathf.PI * 0.85f), 1f - Mathf.Exp(-7f * deltaTime));
                        _pose.Roll = Mathf.MoveTowards(_pose.Roll, 0f, 80f * deltaTime);
                        _pose.Height = Mathf.MoveTowards(_pose.Height, -2.1f, 3.4f * deltaTime);
                        Hold(deltaTime, -22f, -14f, 6f, 0f, -8f);
                    }
                    else
                    {
                        _speed = Mathf.MoveTowards(_speed, 5.6f, 6f * deltaTime);
                        _pose.Position += _pose.Forward * (_speed * deltaTime);
                        _pose.Height = Mathf.MoveTowards(_pose.Height, -2.2f, 2f * deltaTime);
                        Level(deltaTime, 90f);
                        Hold(deltaTime, 4f, 0f, 4f, 0f, 0f);
                    }

                    break;
            }

            TickEcho(deltaTime, players);
            return _hits;
        }

        /// <summary>Where everybody goes, and how long each has kept to the edge.</summary>
        void Watch(float deltaTime, IReadOnlyList<BossTarget> players)
        {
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
                _atEdge.TryGetValue(player.Id, out float edge);
                _atEdge[player.Id] = !player.Alive ? 0f : _pool.Share(at) > EdgeShare ? edge + deltaTime : Mathf.Max(0f, edge - 2f * deltaTime);
            }
        }

        // ---- Between attacks ----------------------------------------------------------------------------------------------

        void Glide(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, _targetId, out BossTarget target))
            {
                Plan(players);
                if (!Find(players, _targetId, out target))
                {
                    Hold(deltaTime, 0f, 6f, 4f, 0f, 0f);
                    Fly(deltaTime, Ahead(_pool.Centre, 55f), _config.GlideSpeed, _config.TurnSpeed, _config.GlideHeight);
                    return;
                }
            }

            Vector2 to = Flat(target.Position);
            float away = (to - _pose.Position).magnitude;
            Vector2 goal = to;
            bool there = away < 5.5f;
            if (_plan != RayAttack.Breach)
            {
                // From across the pool, so that it has room to come from.
                Vector2 off = _pool.Centre - to;
                goal = _pool.Rim(off.sqrMagnitude > 4f ? off : -_pose.Forward, _plan == RayAttack.Skip ? 0.95f : 0.8f);
                there = (goal - _pose.Position).magnitude < 4f || _plan == RayAttack.Rake && away > 9f && away < 15f && _pool.Share(_pose.Position) < 1f;
            }

            Hold(deltaTime, 0f, 6f, 4f, 0f, 0f);
            Fly(deltaTime, goal, _config.GlideSpeed, _config.TurnSpeed, _config.GlideHeight);
            bool mayStrike = !EchoUp || EchoTogether && _echo != null;
            if (mayStrike && (there && PhaseTime >= _glideLeast || PhaseTime >= Mathf.Max(_config.GlideMost, _glideLeast)))
            {
                Enter(_plan == RayAttack.Breach ? RayPhase.Dive : RayPhase.Aim);
                if (Phase == RayPhase.Aim)
                {
                    ChooseSide(to);
                }
            }
        }

        /// <summary>The next attack and whom it is for. Two players are gone after in turn; one who keeps to the edge first.</summary>
        void Plan(IReadOnlyList<BossTarget> players)
        {
            _second = false;
            _parried = false;
            if (players == null)
            {
                _targetId = -1;
                return;
            }

            int before = _targetId;
            _targetId = -1;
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
                if (_targetId < 0 || _targetId == before)
                {
                    _targetId = player.Id;
                }

                if (_atEdge.TryGetValue(player.Id, out float edge) && edge >= longest)
                {
                    longest = edge;
                    camper = player.Id;
                }
            }

            if (alive == 0)
            {
                _targetId = -1;
                return;
            }

            _plan = Order[_cursor % Order.Length];
            if (camper >= 0)
            {
                _targetId = camper;
                _atEdge[camper] = 0f;
                _plan = RayAttack.Skip;
            }
            else
            {
                _cursor++;
                if (under == alive && _last != RayAttack.Breach && _plan == RayAttack.Rake)
                {
                    _plan = RayAttack.Breach;
                }
            }
        }

        // ---- Rake and skip ------------------------------------------------------------------------------------------------

        /// <summary>The side on which its body keeps nearer the middle of the pool.</summary>
        void ChooseSide(Vector2 target)
        {
            Vector2 way = (target - _pose.Position).normalized;
            var right = new Vector2(way.y, -way.x);
            float left = _pool.Share(target + right * _config.RakeAim), other = _pool.Share(target - right * _config.RakeAim);
            _side = Mathf.Abs(left - other) < 0.12f ? -_side : other < left ? 1 : -1;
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
                Wings(deltaTime, 7f, _side > 0 ? -6f : RayFlight.RaisedWing, _side > 0 ? RayFlight.RaisedWing : -6f, 12f, 12f);
                _pose.TailUp = Mathf.Lerp(_pose.TailUp, 8f, rate);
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
            _touched = 0;
            _last = flight.Attack;
            _attacks[(int)flight.Attack]++;
            Enter(RayPhase.Strike);
            if (EchoTogether && !_second)
            {
                RaiseEcho();
            }
        }

        void Strike(float before, IReadOnlyList<BossTarget> players)
        {
            RayPose was = _pose;
            _pose = Flight.Pose(PhaseTime);
            _pose.Tail = Mathf.Lerp(was.Tail, 0f, 0.2f);
            Catch(Flight, before, PhaseTime, players, _struck, byEcho: false);
            int touches = Flight.TouchesBy(PhaseTime);
            for (; _touched < touches; _touched++)
            {
                _splashes.Add(new RaySplash(_pose.Position + _pose.Forward * 0.5f, big: false));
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
                    if (Stage > 0 && !_second && _attacks[(int)RayAttack.Rake] % 2 == 0 && Find(players, _targetId, out _))
                    {
                        // Round at once, and back with the other wing.
                        _second = true;
                        _side = -_side;
                        Flight = null;
                        Enter(RayPhase.Aim);
                        return;
                    }

                    BeginDrift(_config.RakeOpen, left: _second || _side < 0, right: _second || _side > 0);
                    break;

                case RayAttack.Breach:
                    _splashes.Add(new RaySplash(Flight.End, big: true));
                    _speed = 0f;
                    BeginDrift(_config.BreachOpen, left: true, right: true);
                    break;

                case RayAttack.Skip:
                    _speed = 0f;
                    BeginDrift(_config.SkipOpen, left: true, right: true);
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
                Vector2 to = _pool.Keep(Flat(target.Position) + going * _config.UnderLead, 0.9f) - _pose.Position;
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

        // ---- Openings -----------------------------------------------------------------------------------------------------

        void BeginDrift(float open, bool left, bool right)
        {
            float room = Together ? _config.RelayRoomTogether : _config.RelayRoom;
            _open[Left] = left ? open : 0f;
            _open[Right] = right ? open : 0f;
            _room[Left] = _room[Right] = room;
            _driftLength = open;
            Openings++;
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
            if (_pool.Share(_pose.Position) > 0.35f)
            {
                _pose.Heading += Mathf.Clamp(turn, -32f * deltaTime, 32f * deltaTime);
            }

            _speed = Mathf.MoveTowards(_speed, _pool.Share(_pose.Position + _pose.Forward * 3f) > 0.95f ? 0f : DriftSpeed, 7f * deltaTime);
            _pose.Position += _pose.Forward * (_speed * deltaTime);
            _pose.Height = Mathf.Lerp(_pose.Height, 0.06f + 0.05f * Mathf.Sin(PhaseTime * 3f), 1f - Mathf.Exp(-8f * deltaTime));
            Hold(deltaTime, 13f, -6f, 6f, 0f, 2f);
            Level(deltaTime, 120f);
            bool open = IsOpen(Left) || IsOpen(Right);
            if (PhaseTime < _driftLength && (open || PhaseTime < 0.55f))
            {
                return;
            }

            _open[0] = _open[1] = 0f;

            // Its tail answers those who linger: not when both have done all they could, and not twice running.
            bool spent = PhaseTime < _driftLength;
            if (!_lashed && !spent && SomeoneBehind(players))
            {
                _lashed = true;
                Lashes++;
                _struck.Clear();
                _side = -_side;
                Enter(RayPhase.Lash);
                return;
            }

            _lashed = false;
            Rise(players);
        }

        void Rise(IReadOnlyList<BossTarget> players)
        {
            _glideLeast = Mathf.Lerp(_config.GlideTimeLate, _config.GlideTime, ChargeLeft);
            Plan(players);
            Enter(RayPhase.Glide);
        }

        // ---- The tail -----------------------------------------------------------------------------------------------------

        bool SomeoneBehind(IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                Vector2 seen = _pose.Seen(Flat(player.Position));
                if (player.Alive && seen.magnitude < _config.LashReach - 1.5f && Behind(seen) < _config.LashAngle - 10f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Degrees from straight behind it.</summary>
        static float Behind(Vector2 seen) => Mathf.Abs(BehindSigned(seen));

        /// <summary>The same, positive to its right.</summary>
        static float BehindSigned(Vector2 seen) => Mathf.Atan2(seen.x, -seen.y) * Mathf.Rad2Deg;

        /// <summary>Where the tail points (degrees from straight behind, to its right): drawn back, then through to the other side.</summary>
        public float TailAngle => Phase != RayPhase.Lash ? 0f
            : LashShare >= 0f ? _side * Mathf.Lerp(-_config.LashAngle, _config.LashAngle, Mathf.SmoothStep(0f, 1f, LashShare))
            : -_side * _config.LashAngle * Mathf.SmoothStep(0f, 1f, PhaseTime / (_config.LashTell * 0.8f));

        void Lash(float before, float deltaTime, IReadOnlyList<BossTarget> players)
        {
            float was = _pose.Tail;
            _pose.Tail = TailAngle;
            float rest = _config.LashTell + _config.LashTime;
            bool swinging = LashShare >= 0f && before <= rest;
            _pose.TailUp = Mathf.Lerp(_pose.TailUp, swinging ? 0f : PhaseTime < _config.LashTell ? 20f : 4f, 1f - Mathf.Exp(-12f * deltaTime));

            // Its whole body winds up the other way.
            _pose.Heading += _side * (swinging ? 95f : PhaseTime < _config.LashTell ? -26f : 0f) * deltaTime;
            _pose.Height = Mathf.Lerp(_pose.Height, 0.25f, 1f - Mathf.Exp(-8f * deltaTime));
            Wings(deltaTime, 6f, 16f, 16f, -4f, -4f);
            if (swinging)
            {
                foreach (BossTarget player in players)
                {
                    Vector2 seen = _pose.Seen(Flat(player.Position));
                    float at = BehindSigned(seen), far = seen.magnitude;
                    bool passed = _side > 0 ? at >= was - 6f && at <= _pose.Tail + 6f : at <= was + 6f && at >= _pose.Tail - 6f;
                    if (player.Alive && passed && far >= _config.LashInner && far <= _config.LashReach && player.Position.y - _floor < _config.LashHeight && _struck.Add(player.Id))
                    {
                        Vector2 out_ = (Flat(player.Position) - _pose.Position).normalized;
                        Vector2 along = new Vector2(-out_.y, out_.x) * _side;
                        _hits.Add(new RayHit(player.Id, RayBlow.Tail, false, (out_ + along).normalized));
                    }
                }
            }

            if (PhaseTime >= rest + _config.LashRest)
            {
                Rise(players);
            }
        }

        // ---- Its reflection -----------------------------------------------------------------------------------------------

        void RaiseEcho()
        {
            if (!EchoWanted || EchoUp)
            {
                return;
            }

            _echoAttack = _last;
            _echoTarget = _targetId;
            _echoSide = -_side;
            _echo = null;
            _echoTime = 0f;
            _echoLanded = false;
            _echoDistance = 0f;
            _struckByEcho.Clear();
            _echoFrom = _pool.Centre;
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

                if (t >= _echo.Length && !_echoLanded)
                {
                    _echoLanded = true;
                    if (_echo.Attack == RayAttack.Breach)
                    {
                        _splashes.Add(new RaySplash(_echo.End, big: true));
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
                // For the other one, if there is one; from the side the Ray itself is not on.
                foreach (BossTarget player in players)
                {
                    if (player.Alive && player.Id != _targetId)
                    {
                        _echoTarget = player.Id;
                    }
                }
            }

            if (!Find(players, _echoTarget, out BossTarget target) && !Any(players, out target))
            {
                StopEcho();
                return;
            }

            Vector2 mark = Flat(target.Position);
            bool aims = _echoTime < tell - _config.AimLock;
            float u = Mathf.Clamp01(_echoTime / tell);
            if (before <= 0f)
            {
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
            Phase = phase;
            PhaseTime = 0f;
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
    }
}
