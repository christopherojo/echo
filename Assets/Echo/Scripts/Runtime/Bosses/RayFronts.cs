using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The straight waves of the Mirror Ray, engine-free (N407): each is one line of water with two ends that sets off where a wing came down
    /// and runs one way. It catches a player once, as it passes them, unless their feet are above it: jump it, or be beyond its end.
    /// </summary>
    public sealed class RayFronts
    {
        sealed class Front
        {
            public Vector2 From, Way;
            public float Half, Speed, Reach, Gone;
            public readonly HashSet<int> Struck = new HashSet<int>();
        }

        /// <summary>So far out it still runs, as a share of the pool: over the salt at its edge.</summary>
        public const float Rim = 1.04f;

        // Over this last share of its way it sinks.
        const float Sinks = 0.18f;

        readonly PoolShape _pool;
        readonly float _halfDepth;
        readonly float _height;
        readonly float _floor;
        readonly List<Front> _fronts = new List<Front>();
        readonly List<(int Id, Vector2 Way)> _struck = new List<(int Id, Vector2 Way)>();

        /// <param name="pool">It runs nowhere else.</param>
        /// <param name="halfDepth">Half its thickness (m).</param>
        /// <param name="height">Feet at least this far above the floor are clear of it (m), and less where it sinks.</param>
        public RayFronts(PoolShape pool, float halfDepth, float height, float floor)
        {
            _pool = pool;
            _halfDepth = halfDepth;
            _height = height;
            _floor = floor;
        }

        public int Count => _fronts.Count;

        /// <summary>The middle of its crest now, the way it runs, and half its length (m).</summary>
        public Vector2 Middle(int front) => _fronts[front].From + _fronts[front].Way * _fronts[front].Gone;
        public Vector2 Way(int front) => _fronts[front].Way;
        public float Half(int front) => _fronts[front].Half;

        /// <summary>1 while it runs; it sinks to 0 at the end of its way.</summary>
        public float Strength(int front) => Strength(_fronts[front]);

        static float Strength(Front front) => Mathf.Clamp01((front.Reach - front.Gone) / Mathf.Max(0.01f, front.Reach * Sinks));

        /// <param name="from">The middle of the line as it sets off.</param>
        /// <param name="half">Half the length of the line (m).</param>
        /// <param name="speed">How fast it runs (m/s).</param>
        /// <param name="reach">How far (m).</param>
        public void Send(Vector2 from, Vector2 way, float half, float speed, float reach)
        {
            _fronts.Add(new Front { From = from, Way = way.normalized, Half = half, Speed = speed, Reach = reach });
        }

        public void Clear() => _fronts.Clear();

        /// <summary>Seconds until a front reaches somebody who stays there; -1 if none does.</summary>
        public float TimeTo(Vector2 place)
        {
            float soonest = -1f;
            foreach (Front front in _fronts)
            {
                (float ahead, float aside) = Seen(front, place);
                float comes = (ahead - _halfDepth) / front.Speed;
                if (aside <= front.Half && comes > 0f && front.Gone + ahead <= front.Reach && (soonest < 0f || comes < soonest))
                {
                    soonest = comes;
                }
            }

            return soonest;
        }

        /// <summary>They run on. Returns who is caught now, and which way the water takes them.</summary>
        public IReadOnlyList<(int Id, Vector2 Way)> Tick(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _struck.Clear();
            for (int i = _fronts.Count - 1; i >= 0; i--)
            {
                Front front = _fronts[i];
                float runs = front.Speed * deltaTime;
                front.Gone += runs;
                foreach (BossTarget player in players)
                {
                    var at = new Vector2(player.Position.x, player.Position.z);
                    (float ahead, float aside) = Seen(front, at);
                    if (player.Alive && ahead <= _halfDepth && ahead >= -runs - _halfDepth && aside <= front.Half && _pool.Share(at) <= Rim
                        && player.Position.y - _floor < _height * Strength(front) && front.Struck.Add(player.Id))
                    {
                        _struck.Add((player.Id, front.Way));
                    }
                }

                if (front.Gone >= front.Reach)
                {
                    _fronts.RemoveAt(i);
                }
            }

            return _struck;
        }

        /// <summary>How far a place lies ahead of its crest, and to either side of its middle (m).</summary>
        static (float Ahead, float Aside) Seen(Front front, Vector2 place)
        {
            Vector2 off = place - front.From;
            return (Vector2.Dot(off, front.Way) - front.Gone, Mathf.Abs(off.x * front.Way.y - off.y * front.Way.x));
        }
    }
}
