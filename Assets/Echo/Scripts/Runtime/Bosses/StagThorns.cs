using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What a bramble of the Belfry Stag's belongs to.</summary>
    public enum ThornKind
    {
        /// <summary>Low ones that run after somebody, out of the swing of its rack.</summary>
        Furrow,

        /// <summary>A ring round somebody, with one gap.</summary>
        Ring,

        /// <summary>What comes up inside that ring in the end.</summary>
        Fill,

        /// <summary>A long one that stands where it has run.</summary>
        Hedge,

        /// <summary>Along its own flanks and behind it, against whoever clings to it there.</summary>
        Guard,
    }

    /// <summary>
    /// The brambles the Belfry Stag calls out of the earth, engine-free. The earth heaves first, then they shoot up, stand a while and wither.
    /// They tear whoever is in them, once in a while and not in every moment, and never whoever is above them. A heavy blow cuts a
    /// ring or a hedge open, and so does the stag itself when it runs through. Each has a fixed place in a list, so that whoever shows
    /// them can keep one model for each.
    /// </summary>
    public sealed class StagThorns
    {
        public struct Bramble
        {
            public bool Used;
            public ThornKind Kind;
            public Vector2 At;

            /// <summary>Seconds since the earth began to heave; below 0 it is still to come.</summary>
            public float Age;

            /// <summary>It heaves for so long, and then they stand for so long (s).</summary>
            public float Warning, Stands;

            /// <summary>How far to each side and how high they reach (m).</summary>
            public float Radius, Tall;

            /// <summary>Seconds since they began to go; 0 while they stand or are still to come.</summary>
            public float Gone;

            /// <summary>They were cut or run through, not withered.</summary>
            public bool Torn;

            /// <summary>How far they have ducked under the stag's own body (0 to 1).</summary>
            public float Low;

            internal int Row;

            public bool IsUp => Used && Gone <= 0f && Age >= Warning;

            /// <summary>Whoever touches them is torn.</summary>
            public bool Bites => IsUp && Low < 0.5f;
        }

        sealed class Furrow
        {
            public Vector2 At;
            public float Heading, Left, Owed;
            public int Hunts;
        }

        public const int Most = 160;

        /// <summary>They wither, or fly to pieces, within this time (s).</summary>
        public const float WitherTime = 0.35f;

        /// <summary>Under the stag itself they duck, so near to its middle (m), and so quickly (1/s).</summary>
        const float DucksWithin = 2f, DuckSpeed = 7f;

        readonly StagConfig _config;
        readonly StagCourt _court;
        readonly Bramble[] _brambles = new Bramble[Most];
        readonly List<Furrow> _furrows = new List<Furrow>();
        readonly List<int> _hedges = new List<int>();
        readonly List<StagHit> _hits = new List<StagHit>();
        readonly Dictionary<int, float> _sore = new Dictionary<int, float>();
        readonly List<int> _ids = new List<int>();
        int _rows;
        float _owed;

        public StagThorns(StagConfig config, StagCourt court)
        {
            _config = config;
            _court = court;
        }

        public Bramble this[int index] => _brambles[index];

        /// <summary>How high the court's floor is: one can jump over the low ones.</summary>
        public float Floor { get; set; }

        /// <summary>Furrows that still run, and hedges that stand or come up.</summary>
        public int Running => _furrows.Count;

        public int Hedges
        {
            get
            {
                int count = 0;
                foreach (int row in _hedges)
                {
                    count += Stands(row) ? 1 : 0;
                }

                return count;
            }
        }

        public int CountOf(ThornKind kind)
        {
            int count = 0;
            foreach (Bramble one in _brambles)
            {
                count += one.Used && one.Kind == kind && one.Gone <= 0f ? 1 : 0;
            }

            return count;
        }

        public void Clear()
        {
            System.Array.Clear(_brambles, 0, Most);
            _furrows.Clear();
            _hedges.Clear();
            _sore.Clear();
            _owed = 0f;
        }

        /// <summary>They all go, those that are still to come too.</summary>
        public void Wither()
        {
            _furrows.Clear();
            _hedges.Clear();
            for (int i = 0; i < Most; i++)
            {
                Fade(i, false);
            }
        }

        // ---- What the stag calls for ------------------------------------------------------------------------------------------

        /// <summary>A furrow of low thorns that runs off this way and turns after somebody.</summary>
        public void Sow(Vector2 from, Vector2 way, int hunts) =>
            _furrows.Add(new Furrow { At = from, Heading = Toward(way), Left = _config.FurrowTime, Owed = _config.FurrowStep, Hunts = hunts });

        /// <summary>
        /// A ring that closes round this place: it comes up opposite its gap first and runs round to both sides of it. The gap stays free. When it has stood
        /// for a while, thorns come up inside.
        /// </summary>
        public void Close(Vector2 centre, Vector2 gap)
        {
            float radius = _config.SnareRadius, half = 180f - _config.SnareGap * 0.5f, step = _config.ThornRadius * 1.05f / radius * Mathf.Rad2Deg, behind = Toward(-gap);
            int each = Mathf.FloorToInt(half / step);
            float fills = _config.SnareWarning + _config.SnareCloses + _config.SnareFills;
            for (int i = -each; i <= each; i++)
            {
                float after = _config.SnareCloses * Mathf.Abs(i) / Mathf.Max(1, each);
                Put(ThornKind.Ring, centre + Way(behind + i * step) * radius, after, _config.SnareWarning, fills + _config.SnareStands - after - _config.SnareWarning, _config.SnareTall, _rows);
            }

            for (int i = 0; i < 7; i++)
            {
                Vector2 at = i == 0 ? centre : centre + Way(behind + i * 60f) * (radius * 0.52f);
                Put(ThornKind.Fill, at, fills - _config.SnareWarning, _config.SnareWarning, _config.SnareStands, _config.SnareTall * 0.75f, _rows);
            }

            _rows++;
        }

        /// <summary>Along both its flanks and behind it, two rows deep; before it stays free, for there its hooves come down.</summary>
        public void Surround(Vector2 at, float heading)
        {
            Row(_config.GuardNear, 32f);
            Row(_config.GuardFar, 20f);
            _rows++;

            void Row(float radius, float step)
            {
                for (float angle = _config.GuardFrom; angle < 180f; angle += step)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Put(ThornKind.Guard, at + Way(heading + angle * side) * radius, 0f, _config.GuardWarning, _config.GuardStands, _config.FurrowTall * 1.4f, _rows);
                    }
                }
            }
        }

        /// <summary>From here on a new hedge comes up behind it. With more than so many the oldest withers.</summary>
        public void Plant(int most)
        {
            _hedges.RemoveAll(row => !Stands(row));
            while (_hedges.Count > 0 && _hedges.Count >= most)
            {
                for (int i = 0; i < Most; i++)
                {
                    if (_brambles[i].Used && _brambles[i].Kind == ThornKind.Hedge && _brambles[i].Row == _hedges[0])
                    {
                        Fade(i, false);
                    }
                }

                _hedges.RemoveAt(0);
            }

            _hedges.Add(_rows++);
            _owed = _config.HedgeStep;
        }

        /// <summary>
        /// It has run on by so much and its tail is here: the hedge grows along. Never near the court's edge or a post, so that there is a
        /// way round it everywhere.
        /// </summary>
        public void Trail(Vector2 tail, Vector2 way, float step)
        {
            if (_hedges.Count == 0)
            {
                return;
            }

            _owed += step;
            for (; _owed >= _config.HedgeStep; _owed -= _config.HedgeStep)
            {
                Vector2 at = tail - way * (_owed - _config.HedgeStep);
                if ((at - _court.Middle).magnitude <= _court.Radius - _config.HedgeKeep && !NearAPost(at, _config.HedgeFromPosts))
                {
                    Put(ThornKind.Hedge, at, 0f, _config.HedgeWarning, _config.HedgeStands, _config.HedgeTall, _hedges[_hedges.Count - 1]);
                }
            }
        }

        /// <summary>A heavy blow cuts the ring or the hedge open there. Returns how many it took.</summary>
        public int Cut(Vector2 at)
        {
            int cut = 0;
            for (int i = 0; i < Most; i++)
            {
                Bramble one = _brambles[i];
                if (one.IsUp && (one.Kind == ThornKind.Hedge || one.Kind == ThornKind.Ring) && (one.At - at).magnitude <= _config.HedgeCut)
                {
                    Fade(i, true);
                    cut++;
                }
            }

            return cut;
        }

        /// <summary>The stag runs through what stands in its way, and nothing of that is left; the hedge that comes up behind it stays.</summary>
        public void Trample(Vector2 from, Vector2 way, float halfWidth, float reach)
        {
            for (int i = 0; i < Most; i++)
            {
                Bramble one = _brambles[i];
                Vector2 off = one.At - from;
                float along = Vector2.Dot(off, way);
                if (one.IsUp && along > 0f && along < reach && Mathf.Abs(off.x * way.y - off.y * way.x) < halfWidth)
                {
                    Fade(i, true);
                }
            }
        }

        /// <summary>Something of a hedge is so near to that place.</summary>
        public bool HedgeNear(Vector2 at, float within)
        {
            foreach (Bramble one in _brambles)
            {
                if (one.Used && one.Kind == ThornKind.Hedge && one.Gone <= 0f && (one.At - at).magnitude < within)
                {
                    return true;
                }
            }

            return false;
        }

        // ---- Time ---------------------------------------------------------------------------------------------------------------

        /// <param name="stag">Where it stands; null while it is in the air or not there.</param>
        public IReadOnlyList<StagHit> Tick(float dt, IReadOnlyList<BossTarget> players, Vector2? stag)
        {
            _hits.Clear();
            if (dt <= 0f)
            {
                return _hits;
            }

            for (int i = _furrows.Count - 1; i >= 0; i--)
            {
                if (!Runs(_furrows[i], dt, players))
                {
                    _furrows.RemoveAt(i);
                }
            }

            for (int i = 0; i < Most; i++)
            {
                if (_brambles[i].Used)
                {
                    Grow(ref _brambles[i], dt, stag);
                }
            }

            _ids.Clear();
            _ids.AddRange(_sore.Keys);
            foreach (int id in _ids)
            {
                _sore[id] = Mathf.Max(0f, _sore[id] - dt);
            }

            foreach (BossTarget player in players)
            {
                if (player.Alive && (!_sore.TryGetValue(player.Id, out float sore) || sore <= 0f))
                {
                    Tear(player);
                }
            }

            return _hits;
        }

        static void Grow(ref Bramble one, float dt, Vector2? stag)
        {
            one.Age += dt;
            one.Low = Mathf.MoveTowards(one.Low, stag.HasValue && (one.At - stag.Value).magnitude < DucksWithin ? 1f : 0f, DuckSpeed * dt);
            if (one.Gone > 0f || one.Age >= one.Warning + one.Stands)
            {
                one.Gone += dt;
                one.Used = one.Gone < WitherTime;
            }
        }

        /// <summary>The nearest that bites and that they stand in.</summary>
        void Tear(BossTarget player)
        {
            var at = new Vector2(player.Position.x, player.Position.z);
            float nearest = float.MaxValue;
            Vector2 push = default;
            foreach (Bramble one in _brambles)
            {
                Vector2 off = at - one.At;
                float far = off.magnitude;
                if (one.Bites && far < one.Radius && far < nearest && player.Position.y - Floor < one.Tall)
                {
                    nearest = far;
                    push = far > 0.1f ? off / far : (_court.Middle - at).normalized;
                }
            }

            if (nearest < float.MaxValue)
            {
                _sore[player.Id] = _config.ThornSore;
                _hits.Add(new StagHit(player.Id, StagBlow.Thorn, push));
            }
        }

        /// <summary>The earth breaks open further on; a standing post stops it, and so does the court's edge.</summary>
        bool Runs(Furrow furrow, float dt, IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == furrow.Hunts && player.Alive)
                {
                    var off = new Vector2(player.Position.x, player.Position.z) - furrow.At;
                    furrow.Heading = off.sqrMagnitude > 0.01f ? Mathf.MoveTowardsAngle(furrow.Heading, Toward(off), _config.FurrowTurn * dt) : furrow.Heading;
                }
            }

            float step = _config.FurrowSpeed * dt;
            furrow.At += Way(furrow.Heading) * step;
            furrow.Left -= dt;
            if (furrow.Left <= 0f || (furrow.At - _court.Middle).magnitude > _court.Radius - 0.3f || NearAPost(furrow.At, 0.2f))
            {
                return false;
            }

            furrow.Owed += step;
            if (furrow.Owed >= _config.FurrowStep)
            {
                furrow.Owed -= _config.FurrowStep;
                Put(ThornKind.Furrow, furrow.At, 0f, _config.FurrowWarning, _config.FurrowStands, _config.FurrowTall, -1);
            }

            return true;
        }

        // ---- Helpers --------------------------------------------------------------------------------------------------------------

        void Put(ThornKind kind, Vector2 at, float after, float warning, float stands, float tall, int row)
        {
            if ((at - _court.Middle).magnitude > _court.Radius - 0.2f || NearAPost(at, 0.3f))
            {
                return;
            }

            for (int i = 0; i < Most; i++)
            {
                if (!_brambles[i].Used)
                {
                    _brambles[i] = new Bramble { Used = true, Kind = kind, At = at, Age = -after, Warning = warning, Stands = stands, Radius = _config.ThornRadius, Tall = tall, Row = row };
                    return;
                }
            }
        }

        void Fade(int index, bool torn)
        {
            Bramble one = _brambles[index];
            if (!one.Used || one.Gone > 0f)
            {
                return;
            }

            if (!one.IsUp)
            {
                // Nothing of it was there yet.
                _brambles[index].Used = false;
                return;
            }

            _brambles[index].Gone = 0.0001f;
            _brambles[index].Torn = torn;
        }

        bool Stands(int row)
        {
            foreach (Bramble one in _brambles)
            {
                if (one.Used && one.Kind == ThornKind.Hedge && one.Row == row && one.Gone <= 0f)
                {
                    return true;
                }
            }

            return false;
        }

        bool NearAPost(Vector2 at, float within)
        {
            for (int i = 0; i < _court.Posts; i++)
            {
                if (_court.IsStanding(i) && (_court.Post(i) - at).magnitude < _court.PostRadius + within)
                {
                    return true;
                }
            }

            return false;
        }

        static Vector2 Way(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        static float Toward(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
    }
}
