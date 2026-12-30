using System.Collections.Generic;
using Echo.Bosses;
using Echo.Enemies;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>
    /// The woodcutter's timing and decisions, engine-free. Left alone he works at his stump and sees only what is before
    /// him: a blow he didn't see coming breaks him. Once he has noticed somebody he hunts: he comes at them, steps into his
    /// stroke, circles, and comes again, one player after another. While he hunts his axe is up: he catches heavy blows and
    /// answers at once. A parry breaks his loop, and after a stroke he hangs over it for a moment. When nobody is left on his
    /// ground he goes back to work.
    /// </summary>
    public sealed class WoodcutterBrain
    {
        /// <summary>He keeps this far from a player's middle (m), so that nobody is pushed.</summary>
        const float Elbow = 0.95f;

        readonly WoodcutterConfig _config;
        readonly Vector2 _home;
        readonly Vector2 _homeFacing;
        readonly IReadOnlyList<Vector3> _ground;
        readonly List<int> _struck = new List<int>();
        readonly HashSet<int> _struckThisStroke = new HashSet<int>();
        int _targetId;
        int _cursor;
        int _standing;
        float _haste;
        float _wait;
        float _circling;
        float _side;
        float _alone;
        float _lingering;
        Vector2 _answerTo;

        /// <param name="ground">Where he may go: discs of (x, z, radius) that overlap.</param>
        public WoodcutterBrain(WoodcutterConfig config, Vector3 position, Vector3 facing, IReadOnlyList<Vector3> ground)
        {
            _config = config;
            _home = Flat(position);
            Floor = position.y;
            _homeFacing = Flat(facing).normalized;
            _ground = ground;
            Reset();
        }

        public WoodcutterPhase Phase { get; private set; }

        /// <summary>Seconds into the current phase. In a stroke it runs with the take, so an answer rushes it.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>Where he is (x, z).</summary>
        public Vector2 Position { get; private set; }

        /// <summary>How he moved in the last tick (m/s; x, z).</summary>
        public Vector2 Velocity { get; private set; }

        /// <summary>The height of the ground under him.</summary>
        public float Floor { get; set; }

        /// <summary>Horizontal direction he faces (x, z).</summary>
        public Vector2 Facing { get; private set; }

        /// <summary>He has noticed somebody. Otherwise he works, or is on his way back to it.</summary>
        public bool Hunting { get; private set; }

        public bool AtHome => Position == _home;

        /// <summary>Whom he is after; -1 for nobody.</summary>
        public int TargetId => _targetId;

        public int Strokes { get; private set; }

        /// <summary>Heavy blows he caught and answered.</summary>
        public int Answers { get; private set; }

        /// <summary>Blows he didn't see coming.</summary>
        public int Surprises { get; private set; }

        /// <summary>Times he has gone back to work after a hunt.</summary>
        public int Returns { get; private set; }

        /// <summary>This stroke answers a heavy blow.</summary>
        public bool Answering => Phase == WoodcutterPhase.Stroke && _haste > 0f;

        /// <summary>His axe is up against somebody: a heavy blow is caught.</summary>
        public bool AxeUp => Hunting && (Phase == WoodcutterPhase.Hone || Phase == WoodcutterPhase.Walk || Phase == WoodcutterPhase.Stroke && PhaseTime < _config.SwingFrom);

        /// <summary>A stroke is on its way, or going round.</summary>
        public bool Warning => Phase == WoodcutterPhase.Stroke && PhaseTime < _config.SwingTo;

        /// <summary>The blade is moving fast enough to hurt.</summary>
        public bool Swinging => Phase == WoodcutterPhase.Stroke && PhaseTime >= _config.SwingFrom && PhaseTime <= _config.SwingTo;

        /// <summary>Seconds until the blade passes straight ahead; 0 when none is coming.</summary>
        public float TimeToBlow
        {
            get
            {
                if (Phase != WoodcutterPhase.Stroke || PhaseTime >= _config.CentreTime)
                {
                    return 0f;
                }

                float draw = Mathf.Max(0f, _config.SwingFrom - PhaseTime) / Rate;
                return draw + _config.CentreTime - Mathf.Max(PhaseTime, _config.SwingFrom);
            }
        }

        float Rate => _haste > 0f ? _haste : 1f;

        public void Reset()
        {
            Enter(WoodcutterPhase.Away);
            Position = _home;
            Velocity = Vector2.zero;
            Facing = _homeFacing;
            Hunting = false;
            Strokes = Answers = Surprises = Returns = 0;
            _targetId = -1;
            _cursor = 0;
            _haste = _wait = _circling = _alone = _lingering = 0f;
            _side = 1f;
            _struckThisStroke.Clear();
        }

        public void Rest() => Enter(WoodcutterPhase.Resting);

        /// <summary>His stroke was parried.</summary>
        public void Break()
        {
            if (Phase == WoodcutterPhase.Stroke)
            {
                Enter(WoodcutterPhase.Broken);
            }
        }

        /// <summary>Any blow. True if he hadn't noticed anybody: it breaks him, and from now on he hunts.</summary>
        public bool TryStartle()
        {
            if (Hunting || Phase == WoodcutterPhase.Away || Phase == WoodcutterPhase.Forming || Phase == WoodcutterPhase.Broken || Phase == WoodcutterPhase.Resting)
            {
                return false;
            }

            Surprises++;
            Notice(0f);
            Enter(WoodcutterPhase.Broken);
            return true;
        }

        /// <summary>
        /// A heavy blow from this direction (the way it travels). True if he caught it: it does nothing, and he swings back
        /// toward where it came from.
        /// </summary>
        public bool TryCatch(Vector2 blow)
        {
            if (!AxeUp)
            {
                return false;
            }

            float drawn = Phase == WoodcutterPhase.Stroke ? PhaseTime : 0f;
            if (Phase != WoodcutterPhase.Stroke)
            {
                BeginStroke();
            }

            Answers++;
            PhaseTime = Mathf.Max(drawn, _config.AnswerFrom);
            _haste = Mathf.Max(1f, (_config.SwingFrom - PhaseTime) / _config.AnswerTime);
            _answerTo = blow.sqrMagnitude > 1e-6f ? -blow.normalized : Facing;
            return true;
        }

        /// <summary>Advances by <paramref name="deltaTime"/>; returns the ids of the players his blade catches now, each once per stroke.</summary>
        public IReadOnlyList<int> Tick(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _struck.Clear();
            Velocity = Vector2.zero;
            _standing = BossPrey.Standing(players);
            switch (Phase)
            {
                case WoodcutterPhase.Away:
                    if (AnyoneWithin(players, _config.AppearRange))
                    {
                        Enter(WoodcutterPhase.Forming);
                    }

                    break;

                case WoodcutterPhase.Forming:
                    PhaseTime += deltaTime;
                    End(_config.FormTime);
                    break;

                case WoodcutterPhase.Hone:
                case WoodcutterPhase.Walk:
                    PhaseTime += deltaTime;
                    if (Hunting)
                    {
                        Hunt(deltaTime, players);
                    }
                    else
                    {
                        Work(deltaTime, players);
                    }

                    break;

                case WoodcutterPhase.Stroke:
                    Stroke(deltaTime, players);
                    break;

                case WoodcutterPhase.Broken:
                    PhaseTime += deltaTime;
                    End(_config.BrokenTime);
                    break;

                case WoodcutterPhase.Resting:
                    PhaseTime += deltaTime;
                    break;
            }

            return _struck;
        }

        // ---- At work ----------------------------------------------------------------------------------------------

        void Work(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (Notices(deltaTime, players))
            {
                Notice(_config.NoticePause);
                Stand();
                return;
            }

            if (!AtHome)
            {
                Vector2 way = _home - Position;
                Facing = EnemySenses.TurnToward(Facing, way, _config.TurnSpeed * deltaTime);
                Go(way, Mathf.Min(_config.ReturnSpeed, way.magnitude / deltaTime), deltaTime, players);
                if ((_home - Position).magnitude < 0.02f)
                {
                    Position = _home;
                    Returns++;
                    Stand();
                }

                return;
            }

            Facing = EnemySenses.TurnToward(Facing, _homeFacing, _config.TurnSpeed * deltaTime);
            if (PhaseTime >= _config.LoopPause && Vector2.Angle(Facing, _homeFacing) <= _config.Aim)
            {
                BeginStroke();
            }
        }

        /// <summary>Whether he becomes aware of anybody now: before his eyes, bumping into him, or at his back for too long.</summary>
        bool Notices(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            bool near = false;
            foreach (BossTarget player in players)
            {
                Vector2 offset = Flat(player.Position) - Position;
                if (!player.Alive || offset.magnitude > _config.SightRange || !Reachable(player))
                {
                    continue;
                }

                near = true;
                if (offset.magnitude <= _config.BumpRange || Vector2.Angle(Facing, offset) <= _config.SightAngle)
                {
                    return true;
                }
            }

            _lingering = near ? _lingering + deltaTime : 0f;
            return _lingering >= _config.LingerTime;
        }

        void Notice(float pause)
        {
            Hunting = true;
            _targetId = -1;
            _wait = pause;
            _circling = _alone = _lingering = 0f;
        }

        // ---- On the hunt ------------------------------------------------------------------------------------------

        void Hunt(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, _targetId, out BossTarget target) || !Reachable(target))
            {
                PickTarget(players);
                if (!Find(players, _targetId, out target))
                {
                    Stand();
                    _alone += deltaTime;
                    if (_alone >= _config.LoseTime)
                    {
                        Hunting = false;
                        _lingering = 0f;
                    }

                    return;
                }
            }

            _alone = 0f;
            Vector2 toTarget = Flat(target.Position) - Position;
            Facing = EnemySenses.TurnToward(Facing, toTarget, _config.TurnSpeed * deltaTime);
            _wait -= deltaTime;
            if (_circling > 0f && toTarget.magnitude < _config.CircleRadius + 1f)
            {
                _circling -= deltaTime;
                Circle(toTarget, deltaTime, players);
                return;
            }

            _circling = 0f;
            bool near = toTarget.magnitude <= _config.StrikeRange;
            if (!near && Go(toTarget, _config.StalkSpeed, deltaTime, players))
            {
                return;
            }

            // Near enough, or as near as he can get.
            Stand();
            if (_wait <= 0f && Vector2.Angle(Facing, toTarget) <= _config.Aim)
            {
                BeginStroke();
            }
        }

        /// <summary>Sideways round somebody at a distance, his eyes on them; the other way round when something stops him.</summary>
        void Circle(Vector2 toTarget, float deltaTime, IReadOnlyList<BossTarget> players)
        {
            Vector2 toward = toTarget.sqrMagnitude > 1e-6f ? toTarget.normalized : Facing;
            var along = new Vector2(-toward.y, toward.x) * _side;
            float off = Mathf.Clamp((toTarget.magnitude - _config.CircleRadius) * 1.6f, -1.2f, 1.2f);
            if (!Go(along + toward * off, _config.CircleSpeed, deltaTime, players))
            {
                _side = -_side;
            }
        }

        /// <summary>A step on his own ground, clear of the players. False if something stops him.</summary>
        bool Go(Vector2 way, float speed, float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (deltaTime <= 0f || way.sqrMagnitude < 1e-8f)
            {
                return true;
            }

            // Never faster than he walks, also where one disc of his ground hands him to the next.
            float step = speed * deltaTime;
            Vector2 next = Vector2.MoveTowards(Position, Keep(Position + way.normalized * step), step);
            foreach (BossTarget player in players)
            {
                float after = (Flat(player.Position) - next).magnitude;
                if (player.Alive && after < Elbow && after < (Flat(player.Position) - Position).magnitude)
                {
                    next = Position;
                }
            }

            Velocity = (next - Position) / deltaTime;
            Position = next;
            if (Phase != WoodcutterPhase.Walk && Phase != WoodcutterPhase.Stroke)
            {
                Enter(WoodcutterPhase.Walk);
            }

            return Velocity.magnitude > speed * 0.4f;
        }

        void Stand()
        {
            if (Phase != WoodcutterPhase.Hone)
            {
                Enter(WoodcutterPhase.Hone);
            }
        }

        /// <summary>The nearest place on his ground.</summary>
        Vector2 Keep(Vector2 place)
        {
            Vector3 best = _ground[0];
            float least = float.MaxValue;
            foreach (Vector3 disc in _ground)
            {
                float outside = Outside(place, disc);
                if (outside <= 0f)
                {
                    return place;
                }

                if (outside < least)
                {
                    least = outside;
                    best = disc;
                }
            }

            var centre = new Vector2(best.x, best.y);
            return centre + (place - centre).normalized * best.z;
        }

        /// <summary>Whether he could get at somebody without leaving his ground.</summary>
        public bool Reachable(in BossTarget player)
        {
            if (Mathf.Abs(player.Position.y - Floor) > 3f)
            {
                return false;
            }

            foreach (Vector3 disc in _ground)
            {
                if (Outside(Flat(player.Position), disc) <= _config.StrikeRange)
                {
                    return true;
                }
            }

            return false;
        }

        static float Outside(Vector2 place, Vector3 disc) => (place - new Vector2(disc.x, disc.y)).magnitude - disc.z;

        // ---- The stroke -------------------------------------------------------------------------------------------

        void BeginStroke()
        {
            Enter(WoodcutterPhase.Stroke);
            Strokes++;
            _haste = 0f;
            _struckThisStroke.Clear();
        }

        void Stroke(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (!Hunting && Notices(deltaTime, players))
            {
                Notice(_config.NoticePause);
            }

            float before = PhaseTime;
            if (before < _config.SwingFrom)
            {
                // Rushed only up to the swing: the blade itself always comes round at its own speed.
                float left = (_config.SwingFrom - before) / Rate;
                PhaseTime = deltaTime < left ? before + deltaTime * Rate : _config.SwingFrom + (deltaTime - left);
            }
            else
            {
                PhaseTime += deltaTime;
            }

            if (Answering && before < _config.SwingFrom)
            {
                Facing = EnemySenses.TurnToward(Facing, _answerTo, _config.AnswerTurnSpeed * deltaTime);
            }
            else if (before < _config.TurnUntil && Find(players, _targetId, out BossTarget target))
            {
                Vector2 toTarget = Flat(target.Position) - Position;
                Facing = EnemySenses.TurnToward(Facing, toTarget, _config.DrawTurnSpeed * deltaTime);
                if (toTarget.magnitude > _config.StepStop)
                {
                    Go(Facing, _config.DrawStep / _config.TurnUntil, deltaTime, players);
                }
            }

            if (PhaseTime >= _config.SwingFrom && before <= _config.SwingTo)
            {
                float from = SwingAngle(before), to = SwingAngle(PhaseTime);
                foreach (BossTarget player in players)
                {
                    if (player.Alive && Reaches(player.Position, from, to) && _struckThisStroke.Add(player.Id))
                    {
                        _struck.Add(player.Id);
                    }
                }
            }

            End(_config.StrokeTime);
        }

        /// <summary>Whether the blade passes someone standing here on its way between two angles.</summary>
        public bool Reaches(Vector3 position, float fromAngle, float toAngle)
        {
            Vector2 offset = Flat(position) - Position;
            if (offset.magnitude > _config.Reach || position.y - Floor >= _config.ClearHeight)
            {
                return false;
            }

            float angle = -Vector2.SignedAngle(Facing, offset); // right is positive
            return angle <= Mathf.Max(fromAngle, toAngle) && angle >= Mathf.Min(fromAngle, toAngle);
        }

        /// <summary>Whether the blade has come round to a thing at this place in the swing that is going on; it reaches a little further for things than for people.</summary>
        public bool Passes(Vector3 place, float further)
        {
            Vector2 offset = Flat(place) - Position;
            if (!Swinging || offset.magnitude > _config.Reach + further || Mathf.Abs(place.y - Floor) > 3f)
            {
                return false;
            }

            float angle = -Vector2.SignedAngle(Facing, offset);
            return angle <= _config.SwingAngles[0] && angle >= SwingAngle(PhaseTime);
        }

        /// <summary>Where the blade is in a stroke, in degrees from straight ahead (right is positive).</summary>
        public float SwingAngle(float phaseTime)
        {
            float frame = Mathf.Clamp((phaseTime - _config.SwingFrom) * _config.SwingRate, 0f, _config.SwingAngles.Length - 1);
            int i = Mathf.Min((int)frame, _config.SwingAngles.Length - 2);
            return Mathf.Lerp(_config.SwingAngles[i], _config.SwingAngles[i + 1], frame - i);
        }

        // ---- Players ----------------------------------------------------------------------------------------------

        void End(float length)
        {
            if (PhaseTime < length)
            {
                return;
            }

            // After a stroke or a fall he goes round them before he comes again, and takes the next player: neither
            // partner is ignored. With three or four he doesn't take his time, or it would be long until everyone had their turn.
            Enter(WoodcutterPhase.Hone);
            if (Hunting)
            {
                _targetId = -1;
                _circling = _standing > 2 ? _config.CircleTimeMany : _config.CircleTime;
                _side = -_side;
            }
        }

        /// <summary>
        /// The next living player in turn among those near him, else the nearest he can get at; nobody if there is none. Of three or four
        /// whoever helps somebody up comes first.
        /// </summary>
        void PickTarget(IReadOnlyList<BossTarget> players)
        {
            if (BossPrey.Helps(players, out _targetId) && Find(players, _targetId, out BossTarget helper) && Reachable(helper))
            {
                return;
            }

            _targetId = -1;
            int next = _cursor;
            float nearest = float.MaxValue;
            for (int step = 0; step < players.Count; step++)
            {
                int index = (_cursor + step) % players.Count;
                BossTarget player = players[index];
                float away = (Flat(player.Position) - Position).magnitude;
                if (!player.Alive || !Reachable(player) || away >= nearest)
                {
                    continue;
                }

                _targetId = player.Id;
                next = index + 1;
                if (away <= _config.TurnRange)
                {
                    break;
                }

                nearest = away;
            }

            // Also after somebody he had to go far for, it is the other one's turn.
            _cursor = next;
        }

        bool AnyoneWithin(IReadOnlyList<BossTarget> players, float reach)
        {
            foreach (BossTarget player in players)
            {
                if (player.Alive && (Flat(player.Position) - Position).magnitude <= reach)
                {
                    return true;
                }
            }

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

        void Enter(WoodcutterPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    }
}
