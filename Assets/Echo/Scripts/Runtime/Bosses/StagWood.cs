using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the wood does while the Belfry Stag fights in it, engine-free: boughs that come down on their own shade, roots that
    /// break through the floor one after the other along a line, and what it remembers of the stag: echoes that run its runs again,
    /// or swing its rack again. Boughs and roots have fixed places in a list, so that whoever shows them can keep one model for each.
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

        /// <summary>One of its runs or rakes, once more. It is seen as soon as it is used, and forms before it does anything.</summary>
        public sealed class EchoRun
        {
            public Vector2 From;
            public Vector2 Way;
            public float Length;

            /// <summary>Seconds since it set off, or since it began to swing; below 0 it stands there.</summary>
            public float Age;
            public bool Used;

            /// <summary>Seconds since it can be seen.</summary>
            public float Shown;

            /// <summary>It would strike somebody just when the stag does, and holds on for now.</summary>
            public bool Held;

            /// <summary>It goes together with the stag: it stands there until that starts, or until it has waited long enough.</summary>
            public bool Waits;

            /// <summary>It swings its rack once more where it stands. This one can be parried.</summary>
            public bool Rakes;

            /// <summary>A parry or an echo of a player's broke it: it went to pieces, and didn't just fade.</summary>
            public bool Broken;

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

        /// <summary>So many of its echoes there may be at the same time: the owner counts what else is on the floor.</summary>
        public int Room { get; set; } = 2;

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
        public void Part(Vector2 from, Vector2 way, int hunts) => Set(from, way, _court.ToEdge(from, way, _config.EdgeKeep), hunts, _config.EchoDelay);

        /// <summary>It runs that run once more.</summary>
        public void Again(Vector2 from, Vector2 way, float length) => Set(from, way, length, -1, _config.EchoDelay);

        /// <summary>
        /// It stands there and scrapes, and runs together with the stag (<see cref="Join"/>), at whomever <see cref="EchoRun.Hunts"/> says. Null if there is
        /// no room for it.
        /// </summary>
        public EchoRun Stand(Vector2 at, Vector2 way, int hunts)
        {
            EchoRun echo = Set(at, way, _court.ToEdge(at, way, _config.EdgeKeep), hunts, _config.EchoPatience);
            if (echo != null)
            {
                echo.Waits = true;
            }

            return echo;
        }

        /// <summary>The stag starts: one that waits for it follows after so long (s).</summary>
        public void Join(EchoRun echo, float after)
        {
            echo.Waits = false;
            echo.Age = -after;
        }

        /// <summary>It swings its rack once more there.</summary>
        public void RakeAgain(Vector2 from, Vector2 way)
        {
            EchoRun echo = Set(from, way, 0f, -1, _config.EchoRakeDelay);
            if (echo != null)
            {
                echo.Rakes = true;
            }
        }

        EchoRun Set(Vector2 from, Vector2 way, float length, int hunts, float delay)
        {
            int used = 0;
            EchoRun free = null;
            foreach (EchoRun echo in _echoes)
            {
                used += echo.Used ? 1 : 0;
                free = free ?? (echo.Used ? null : echo);
            }

            if (free == null || used >= Room)
            {
                return null;
            }

            free.Used = true;
            free.From = from;
            free.Way = way;
            free.Length = length;
            free.Hunts = hunts;
            free.Age = -delay;
            free.Shown = 0f;
            free.Waits = free.Rakes = free.Broken = free.Held = false;
            free.Struck.Clear();
            return free;
        }

        /// <summary>A parry or an echo of a player's has broken it: it strikes nobody any more.</summary>
        public void Break(int index)
        {
            _echoes[index].Broken |= _echoes[index].Used;
            _echoes[index].Used = false;
        }

        /// <summary>The stag itself is held: it can't hold on to its echoes either.</summary>
        public void BreakAll()
        {
            for (int i = 0; i < MostEchoes; i++)
            {
                Break(i);
            }
        }

        /// <summary>How long one that hasn't set off yet still needs until it strikes a player there; -1 if it is on its way already, waits for the stag, or misses them.</summary>
        public float TimeUntil(EchoRun echo, Vector3 player)
        {
            if (!echo.Used || echo.Waits || echo.Age >= (echo.Rakes ? StagSwing.Drawn : 0f))
            {
                return -1f;
            }

            var at = new Vector2(player.x, player.z);
            if (echo.Rakes)
            {
                return InRake(echo, at, out float where) ? StagSwing.When(0, where) - echo.Age : -1f;
            }

            Vector2 off = at - echo.From;
            float along = Vector2.Dot(off, echo.Way), gap = Mathf.Max(0f, along - _config.RunReach);
            bool meets = along > 0f && gap <= echo.Length && Mathf.Abs(off.x * echo.Way.y - off.y * echo.Way.x) < _config.EchoHalfWidth;
            return meets ? gap / _config.RunSpeed - echo.Age : -1f;
        }

        /// <summary>How soon one of the echoes that run now reaches a player there, and which; -1 for not at all.</summary>
        public float TimeToEcho(Vector3 player, out int which)
        {
            float soonest = which = -1;
            for (int i = 0; i < MostEchoes; i++)
            {
                EchoRun echo = _echoes[i];
                if (!echo.Used || echo.Rakes || echo.Age < 0f)
                {
                    continue;
                }

                Vector2 at = echo.Position(_config.RunSpeed), off = new Vector2(player.x, player.z) - at;
                float along = Vector2.Dot(off, echo.Way), gap = Mathf.Max(0f, along - _config.RunReach);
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

        /// <summary>How soon the rack of one that swings it again reaches a player there, and which; -1 for not at all.</summary>
        public float TimeToEchoRack(Vector3 player, out int which)
        {
            float soonest = which = -1;
            for (int i = 0; i < MostEchoes; i++)
            {
                EchoRun echo = _echoes[i];
                if (!echo.Used || !echo.Rakes || !InRake(echo, new Vector2(player.x, player.z), out float where))
                {
                    continue;
                }

                float time = StagSwing.When(0, where) - echo.Age;
                if (time > 0f && (which < 0 || time < soonest))
                {
                    soonest = time;
                    which = i;
                }
            }

            return soonest;
        }

        bool InRake(EchoRun echo, Vector2 at, out float where)
        {
            Vector2 off = at - echo.From;
            where = -Vector2.SignedAngle(echo.Way, off) / _config.RakeAngle;
            return off.magnitude < _config.RakeReach && Mathf.Abs(where) <= 1f;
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

            for (int i = 0; i < MostEchoes; i++)
            {
                EchoRun echo = _echoes[i];
                echo.Shown += dt;
                if (echo.Used && echo.Rakes)
                {
                    Rake(i, dt, players);
                }
                else if (echo.Used)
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
            if (echo.Hunts >= 0 && (echo.Waits || echo.Age < -_config.AimLock))
            {
                Look(echo, players);
            }

            if (echo.Waits)
            {
                // The stag never started, somebody held it up: then it goes by itself.
                echo.Waits = echo.Shown < _config.EchoPatience;
                echo.Age = echo.Waits ? -_config.EchoPatience : -_config.AimLock - 0.1f;
                return;
            }

            Vector2 was = echo.Position(_config.RunSpeed);
            echo.Age += echo.Held ? 0f : dt;
            Vector2 now = echo.Position(_config.RunSpeed);
            float step = (now - was).magnitude;
            var right = new Vector2(echo.Way.y, -echo.Way.x);
            foreach (BossTarget player in players)
            {
                Vector2 off = new Vector2(player.Position.x, player.Position.z) - was;
                float along = Vector2.Dot(off, echo.Way), aside = Vector2.Dot(off, right);
                if (step > 0f && player.Alive && along > -0.5f && along < _config.RunReach + step && Mathf.Abs(aside) < _config.EchoHalfWidth && echo.Struck.Add(player.Id))
                {
                    _hits.Add(new StagHit(player.Id, StagBlow.Echo, (echo.Way + right * (Mathf.Sign(aside) * 0.7f)).normalized));
                }
            }

            echo.Used = echo.Age * _config.RunSpeed < echo.Length + _config.RunSpeed * EchoFade;
        }

        /// <summary>Its rack goes across once, as the stag's did.</summary>
        void Rake(int index, float dt, IReadOnlyList<BossTarget> players)
        {
            EchoRun echo = _echoes[index];
            echo.Age += echo.Held ? 0f : dt;
            if (echo.Age >= StagSwing.From(0) && echo.Age - dt < StagSwing.To(0))
            {
                var right = new Vector2(echo.Way.y, -echo.Way.x);
                foreach (BossTarget player in players)
                {
                    if (player.Alive && InRake(echo, new Vector2(player.Position.x, player.Position.z), out float where) && StagSwing.Reaches(0, echo.Age, where) && echo.Struck.Add(player.Id))
                    {
                        _hits.Add(new StagHit(player.Id, StagBlow.EchoRake, (echo.Way * 0.6f - right).normalized, index));
                    }
                }
            }

            echo.Used = echo.Age < StagSwing.To(0) + EchoFade;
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
