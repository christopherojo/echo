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
            public readonly HashSet<int> Struck = new HashSet<int>();
        }

        readonly float _speed;
        readonly float _halfWidth;
        readonly float _height;
        readonly float _reach;
        readonly float _floor;
        readonly List<Ring> _rings = new List<Ring>();
        readonly List<int> _struck = new List<int>();

        /// <param name="speed">How fast a ring grows (m/s).</param>
        /// <param name="halfWidth">Half its thickness (m).</param>
        /// <param name="height">Feet at least this far above the floor are clear of it (m).</param>
        /// <param name="reach">It is gone this far out (m).</param>
        public RingWaves(float speed, float halfWidth, float height, float reach, float floor)
        {
            _speed = speed;
            _halfWidth = halfWidth;
            _height = height;
            _reach = reach;
            _floor = floor;
        }

        public int Count => _rings.Count;
        public Vector2 Centre(int ring) => _rings[ring].Centre;
        public float Radius(int ring) => _rings[ring].Radius;

        /// <summary>1 while it runs; sinks to 0 over the last bit of its way.</summary>
        public float Strength(int ring) => Mathf.Clamp01((_reach - _rings[ring].Radius) / Mathf.Max(0.01f, _reach * 0.18f));

        public void Send(Vector2 centre, float radius)
        {
            _rings.Add(new Ring { Centre = centre, Radius = radius });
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
                    if (player.Alive && away >= before - _halfWidth && away <= ring.Radius + _halfWidth && player.Position.y - _floor < _height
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
