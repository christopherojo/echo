using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum RamEchoState
    {
        Away,

        /// <summary>It stands there with its head going down, and can't hurt anybody yet.</summary>
        Stands,
        Runs,

        /// <summary>Its run is over, and it goes out.</summary>
        Fades,
    }

    /// <summary>
    /// The Clockhorn Ram's echo, engine-free: what the pass remembers of its runs. It stands where the brain puts it, its horns click
    /// once, and it runs one line. A standing wall holds it: it breaks to pieces there, and the wall stays.
    /// </summary>
    public sealed class RamEcho
    {
        /// <summary>It goes out in this long, and takes this long to step out of the ram (s).</summary>
        public const float FadeTime = 0.35f, StepTime = 0.55f;

        /// <summary>Its horns click so long before it runs (s).</summary>
        public const float ClickBefore = 0.45f;

        readonly RamConfig _config;
        readonly RamCourt _court;
        readonly HashSet<int> _struck = new HashSet<int>();
        Vector2 _from;
        Vector2 _at;
        float _room;

        public RamEcho(RamConfig config, RamCourt court)
        {
            _config = config;
            _court = court;
        }

        public RamEchoState State { get; private set; }

        /// <summary>Seconds in this state.</summary>
        public float StateTime { get; private set; }

        /// <summary>Seconds until it runs; endless while it waits for the ram.</summary>
        public float Left { get; private set; }

        public Vector2 Position { get; private set; }

        /// <summary>Degrees; 0 looks north, 90 east.</summary>
        public float Heading { get; private set; }

        /// <summary>Whom it turns to until shortly before it runs; -1: it keeps to its line.</summary>
        public int Hunts { get; private set; } = -1;

        public Vector2 Forward => new Vector2(Mathf.Sin(Heading * Mathf.Deg2Rad), Mathf.Cos(Heading * Mathf.Deg2Rad));

        /// <summary>It is about to run, or running.</summary>
        public bool IsThere => State == RamEchoState.Stands || State == RamEchoState.Runs;

        /// <param name="from">Where it steps out, and <paramref name="at"/> where it comes to stand; the same if it is just there.</param>
        /// <param name="wait">So long until it runs (s).</param>
        /// <param name="room">How far it runs (m); 0: to the edge of the court.</param>
        public void Stand(Vector2 from, Vector2 at, float heading, float wait, int hunts = -1, float room = 0f)
        {
            _from = from;
            _at = at;
            _room = room;
            Position = from;
            Heading = heading;
            Left = wait;
            Hunts = hunts;
            _struck.Clear();
            Enter(RamEchoState.Stands);
        }

        /// <summary>It has waited for the ram; now it runs after so long.</summary>
        public void RunIn(float wait) => Left = wait;

        /// <summary>It is gone at once. Returns whether there was anything to break.</summary>
        public bool Break()
        {
            bool there = IsThere;
            Enter(RamEchoState.Away);
            return there;
        }

        /// <summary>It goes out by itself.</summary>
        public void Leave()
        {
            if (IsThere)
            {
                Enter(RamEchoState.Fades);
            }
        }

        void Enter(RamEchoState state)
        {
            State = state;
            StateTime = 0f;
        }

        /// <summary>How soon it reaches a player there, on the line it points along now; -1 for not at all.</summary>
        public float TimeTo(Vector2 at)
        {
            if (!IsThere || float.IsInfinity(Left))
            {
                return -1f;
            }

            Vector2 off = at - Position;
            float along = Vector2.Dot(off, Forward), aside = Mathf.Abs(off.x * Forward.y - off.y * Forward.x), gap = Mathf.Max(0f, along - _config.HornReach);
            float far = State == RamEchoState.Runs || _room > 0f ? _room : _court.ToEdge(Position, Forward, _config.EdgeKeep);
            if (along <= 0f || aside >= _config.EchoHalfWidth || gap > far || _court.Ahead(Position, Forward, _config.EchoHalfWidth * 0.6f, along, out _) >= 0)
            {
                return -1f;
            }

            return (State == RamEchoState.Stands ? Mathf.Max(0f, Left) : 0f) + gap / _config.RunSpeed;
        }

        /// <param name="aim">Where whomever it hunts will be in a moment; null: nobody.</param>
        public void Tick(float dt, IReadOnlyList<BossTarget> players, Vector2? aim, List<RamHit> hits, List<RamEvent> events)
        {
            StateTime += dt;
            switch (State)
            {
                case RamEchoState.Stands:
                    Position = Vector2.Lerp(_from, _at, Mathf.SmoothStep(0f, 1f, StateTime / StepTime));
                    float before = Left;
                    Left -= dt;
                    if (before > ClickBefore && Left <= ClickBefore)
                    {
                        events.Add(new RamEvent(RamEventKind.EchoClick, Position));
                    }

                    if (aim.HasValue && Left > _config.AimLock)
                    {
                        Vector2 way = aim.Value - Position;
                        Heading = Mathf.MoveTowardsAngle(Heading, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, _config.AimTurn * dt);
                    }

                    if (Left <= 0f)
                    {
                        Position = _at;
                        _room = _room > 0f ? _room : _court.ToEdge(Position, Forward, _config.EdgeKeep);
                        events.Add(new RamEvent(RamEventKind.EchoRuns, Position));
                        Enter(RamEchoState.Runs);
                    }

                    break;
                case RamEchoState.Runs:
                    Run(dt, players, hits, events);
                    break;
                case RamEchoState.Fades:
                    if (StateTime >= FadeTime)
                    {
                        Enter(RamEchoState.Away);
                    }

                    break;
            }
        }

        void Run(float dt, IReadOnlyList<BossTarget> players, List<RamHit> hits, List<RamEvent> events)
        {
            float step = Mathf.Min(_config.RunSpeed * dt, _room);
            int wall = _court.Ahead(Position, Forward, _config.EchoHalfWidth * 0.6f, step + _config.HornReach, out float reached);
            step = wall >= 0 ? Mathf.Min(step, Mathf.Max(0f, reached - _config.HornReach)) : step;
            Vector2 ahead = Forward, right = new Vector2(ahead.y, -ahead.x);
            foreach (BossTarget player in players)
            {
                Vector2 off = new Vector2(player.Position.x, player.Position.z) - Position;
                float along = Vector2.Dot(off, ahead), aside = Vector2.Dot(off, right);
                if (player.Alive && along > -_config.BodyBack * 0.5f && along < Mathf.Min(_config.HornReach + step, wall >= 0 ? reached : float.MaxValue) && Mathf.Abs(aside) < _config.EchoHalfWidth
                    && _struck.Add(player.Id))
                {
                    hits.Add(new RamHit(player.Id, RamBlow.Echo, (ahead + right * (Mathf.Sign(aside) * 0.7f)).normalized));
                }
            }

            Position += ahead * step;
            _room -= step;
            if (wall >= 0)
            {
                events.Add(new RamEvent(RamEventKind.EchoBroke, Position + ahead * _config.HornReach, wall));
                Enter(RamEchoState.Away);
            }
            else if (_room <= 0.001f)
            {
                Enter(RamEchoState.Fades);
            }
        }
    }
}
