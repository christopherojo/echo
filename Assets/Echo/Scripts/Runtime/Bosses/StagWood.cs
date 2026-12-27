using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the wood does while the Belfry Stag fights in it, engine-free: boughs that come down on their own shade, roots that
    /// break through the floor one after the other along a line, and the echo that runs each of its runs again. Boughs and roots
    /// have fixed places in a list, so that whoever shows them can keep one model for each.
    /// </summary>
    public sealed class StagWood
    {
        /// <summary>One bough or one root: when it comes, and for how long it is there.</summary>
        public struct Thing
        {
            public Vector2 At;

            /// <summary>Seconds since it began to show; below 0 it is still to come.</summary>
            public float Age;
            public bool Used;
        }

        /// <summary>One of its runs, once more.</summary>
        public sealed class EchoRun
        {
            public Vector2 From;
            public Vector2 Way;
            public float Length;

            /// <summary>Seconds since it set off; below 0 it stands where the run began.</summary>
            public float Age;
            public bool Used;

            /// <summary>One that parts from the stag for somebody else, seen from the first moment on, and whom it turns to until shortly before it runs. -1: it only runs again.</summary>
            public int Hunts = -1;
            internal readonly HashSet<int> Struck = new HashSet<int>();

            public Vector2 Position(float speed) => From + Way * Mathf.Clamp(Age * speed, 0f, Length);
        }

        public const int MostBoughs = 56, MostRoots = 110, MostEchoes = 6;

        readonly StagConfig _config;
        readonly StagCourt _court;
        readonly Thing[] _boughs = new Thing[MostBoughs];
        readonly Thing[] _roots = new Thing[MostRoots];
        readonly EchoRun[] _echoes = new EchoRun[MostEchoes];
        readonly List<int> _landed = new List<int>();
        readonly List<int> _broken = new List<int>();
        readonly List<StagHit> _hits = new List<StagHit>();

        public StagWood(StagConfig config, StagCourt court)
        {
            _config = config;
            _court = court;
            for (int i = 0; i < MostEchoes; i++)
            {
                _echoes[i] = new EchoRun();
            }
        }

        public Thing Bough(int index) => _boughs[index];
        public Thing Root(int index) => _roots[index];
        public EchoRun Echo(int index) => _echoes[index];

        /// <summary>Boughs that came down in the last tick, and roots that broke through.</summary>
        public IReadOnlyList<int> Landed => _landed;
        public IReadOnlyList<int> Broken => _broken;

        /// <summary>How many boughs are in the air or about to be.</summary>
        public int Falling
        {
            get
            {
                int count = 0;
                foreach (Thing bough in _boughs)
                {
                    count += bough.Used && bough.Age < _config.FallTime ? 1 : 0;
                }

                return count;
            }
        }

        public void Clear()
        {
            System.Array.Clear(_boughs, 0, MostBoughs);
            System.Array.Clear(_roots, 0, MostRoots);
            foreach (EchoRun echo in _echoes)
            {
                echo.Used = false;
            }

            _landed.Clear();
            _broken.Clear();
        }

        // ---- What the stag calls for ------------------------------------------------------------------------------------------

        /// <summary>A bough over this place; its shade shows after a while.</summary>
        public void Drop(Vector2 at, float after = 0f) => Put(_boughs, _court.Inside(at, 0.4f), after);

        /// <summary>Roots from here to the court's edge, one after the other.</summary>
        public void Split(Vector2 from, Vector2 way)
        {
            float far = _court.ToEdge(from, way, 0.3f);
            for (int i = 0; _config.RootFirst + i * _config.RootStep < far; i++)
            {
                float along = _config.RootFirst + i * _config.RootStep;
                Put(_roots, from + way * along, along / _config.RootSpeed);
            }
        }

        /// <summary>With three or more against it: an echo that parts from it here and goes for somebody else.</summary>
        public void Part(Vector2 from, Vector2 way, int hunts) => Set(from, way, _court.ToEdge(from, way, _config.EdgeKeep), hunts);

        public void Again(Vector2 from, Vector2 way, float length) => Set(from, way, length, -1);

        void Set(Vector2 from, Vector2 way, float length, int hunts)
        {
            foreach (EchoRun echo in _echoes)
            {
                if (!echo.Used)
                {
                    echo.Used = true;
                    echo.From = from;
                    echo.Way = way;
                    echo.Length = length;
                    echo.Hunts = hunts;
                    echo.Age = -_config.EchoDelay;
                    echo.Struck.Clear();
                    return;
                }
            }
        }

        /// <summary>How soon one of the echoes that run now reaches a player there, and which; -1 for not at all.</summary>
        public float TimeToEcho(Vector3 player, out int which)
        {
            float soonest = which = -1;
            for (int i = 0; i < MostEchoes; i++)
            {
                EchoRun echo = _echoes[i];
                if (!echo.Used || echo.Age < 0f)
                {
                    continue;
                }

                Vector2 at = echo.Position(_config.RunSpeed), off = new Vector2(player.x, player.z) - at;
                float along = Vector2.Dot(off, echo.Way), gap = Mathf.Max(0f, along - _config.RackReach);
                if (along <= 0f || Mathf.Abs(off.x * echo.Way.y - off.y * echo.Way.x) >= _config.EchoHalfWidth || gap > echo.Length - (at - echo.From).magnitude)
                {
                    continue;
                }

                float time = gap / _config.RunSpeed;
                if (which < 0 || time < soonest)
                {
                    soonest = time;
                    which = i;
                }
            }

            return soonest;
        }

        static void Put(Thing[] things, Vector2 at, float after)
        {
            for (int i = 0; i < things.Length; i++)
            {
                if (!things[i].Used)
                {
                    things[i] = new Thing { At = at, Age = -after, Used = true };
                    return;
                }
            }
        }

        // ---- Time -------------------------------------------------------------------------------------------------------------

        public IReadOnlyList<StagHit> Tick(float dt, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            Move(_boughs, dt, _config.FallTime, _config.FallTime + _config.BoughLies, _landed);
            Move(_roots, dt, _config.RootWarning, _config.RootWarning + _config.RootStands, _broken);
            foreach (int bough in _landed)
            {
                Catch(players, _boughs[bough].At, _config.BoughRadius, StagBlow.Bough);
            }

            foreach (int root in _broken)
            {
                Catch(players, _roots[root].At, _config.RootRadius, StagBlow.Root);
            }

            foreach (EchoRun echo in _echoes)
            {
                if (echo.Used)
                {
                    Run(echo, dt, players);
                }
            }

            return _hits;
        }

        static void Move(Thing[] things, float dt, float strikes, float gone, List<int> struck)
        {
            struck.Clear();
            for (int i = 0; i < things.Length; i++)
            {
                if (!things[i].Used)
                {
                    continue;
                }

                float was = things[i].Age;
                things[i].Age = was + dt;
                if (was < strikes && was + dt >= strikes)
                {
                    struck.Add(i);
                }

                things[i].Used = was + dt < gone;
            }
        }

        /// <summary>Two at once in one place are one blow.</summary>
        void Catch(IReadOnlyList<BossTarget> players, Vector2 at, float radius, StagBlow blow)
        {
            foreach (BossTarget player in players)
            {
                Vector2 off = new Vector2(player.Position.x, player.Position.z) - at;
                if (player.Alive && off.magnitude < radius && !_hits.Exists(hit => hit.Id == player.Id && hit.Blow == blow))
                {
                    _hits.Add(new StagHit(player.Id, blow, off.sqrMagnitude > 0.01f ? off.normalized : Vector2.down));
                }
            }
        }

        void Run(EchoRun echo, float dt, IReadOnlyList<BossTarget> players)
        {
            if (echo.Hunts >= 0 && echo.Age < -_config.AimLock)
            {
                Look(echo, players);
            }

            Vector2 was = echo.Position(_config.RunSpeed);
            echo.Age += dt;
            Vector2 now = echo.Position(_config.RunSpeed);
            float step = (now - was).magnitude;
            var right = new Vector2(echo.Way.y, -echo.Way.x);
            foreach (BossTarget player in players)
            {
                Vector2 off = new Vector2(player.Position.x, player.Position.z) - was;
                float along = Vector2.Dot(off, echo.Way), aside = Vector2.Dot(off, right);
                if (step > 0f && player.Alive && along > -0.5f && along < _config.RackReach + step && Mathf.Abs(aside) < _config.EchoHalfWidth && echo.Struck.Add(player.Id))
                {
                    _hits.Add(new StagHit(player.Id, StagBlow.Echo, (echo.Way + right * (Mathf.Sign(aside) * 0.7f)).normalized));
                }
            }

            echo.Used = echo.Age * _config.RunSpeed < echo.Length + _config.RunSpeed * EchoFade;
        }

        /// <summary>It keeps its rack on whomever it is for.</summary>
        void Look(EchoRun echo, IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                Vector2 off = new Vector2(player.Position.x, player.Position.z) - echo.From;
                if (player.Id == echo.Hunts && player.Alive && off.sqrMagnitude > 0.25f)
                {
                    echo.Way = off.normalized;
                    echo.Length = _court.ToEdge(echo.From, echo.Way, _config.EdgeKeep);
                }
            }
        }

        /// <summary>At the end of its way it takes this long to go out (s).</summary>
        public const float EchoFade = 0.35f;
    }
}
