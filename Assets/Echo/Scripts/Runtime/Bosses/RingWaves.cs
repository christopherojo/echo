using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Rings of water that run out over the ground from where they were called, engine-free. Each catches a player once, as it
    /// passes them, unless their feet are above it: jump it.
    /// </summary>
    public sealed class RingWaves
    {
        sealed class Ring
        {
            public Vector2 Centre;
            public float Radius;
            public float From;
            public readonly HashSet<int> Struck = new HashSet<int>();
        }

        readonly float _speed;
        readonly float _halfWidth;
        readonly float _height;
        readonly float _reach;
        readonly float _floor;
        readonly float _swell;
        readonly float _sink;
        readonly List<Ring> _rings = new List<Ring>();
        readonly List<int> _struck = new List<int>();

        /// <param name="speed">How fast a ring grows (m/s).</param>
        /// <param name="halfWidth">Half its thickness (m).</param>
        /// <param name="height">Feet at least this far above the floor are clear of it (m).</param>
        /// <param name="reach">It is gone this far out (m).</param>
        /// <param name="swell">It swells up over this much of its way while it already runs (m); 0: it stands at once.</param>
        /// <param name="sink">It sinks over this last share of its way; 0: it runs on to its end at full height.</param>
        public RingWaves(float speed, float halfWidth, float height, float reach, float floor, float swell = 0f, float sink = 0.18f)
        {
            _swell = swell;
            _sink = sink;
            _speed = speed;
            _halfWidth = halfWidth;
            _height = height;
            _reach = reach;
            _floor = floor;
        }

        public int Count => _rings.Count;
        public Vector2 Centre(int ring) => _rings[ring].Centre;
        public float Radius(int ring) => _rings[ring].Radius;

        /// <summary>1 while it runs; it may swell up over the first bit of its way and sink to 0 over the last.</summary>
        public float Strength(int ring) => Strength(_rings[ring]);

        float Strength(Ring ring)
        {
            float up = _swell > 0f ? Mathf.SmoothStep(0f, 1f, 0.15f + 0.85f * (ring.Radius - ring.From) / _swell) : 1f;
            return up * (_sink > 0f ? Mathf.Clamp01((_reach - ring.Radius) / Mathf.Max(0.01f, _reach * _sink)) : 1f);
        }

        public void Send(Vector2 centre, float radius)
        {
            _rings.Add(new Ring { Centre = centre, Radius = radius, From = radius });
        }

        public void Clear() => _rings.Clear();

        /// <summary>Grows them; returns the ids of the players caught now.</summary>
        public IReadOnlyList<int> Tick(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _struck.Clear();
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                Ring ring = _rings[i];
                float before = ring.Radius;
                ring.Radius += _speed * deltaTime;
                foreach (BossTarget player in players)
                {
                    float away = (new Vector2(player.Position.x, player.Position.z) - ring.Centre).magnitude;
                    if (player.Alive && away >= before - _halfWidth && away <= ring.Radius + _halfWidth && player.Position.y - _floor < (_swell > 0f ? _height * Strength(ring) : _height)
                        && ring.Struck.Add(player.Id))
                    {
                        _struck.Add(player.Id);
                    }
                }

                if (ring.Radius >= _reach)
                {
                    _rings.RemoveAt(i);
                }
            }

            return _struck;
        }
    }
}
