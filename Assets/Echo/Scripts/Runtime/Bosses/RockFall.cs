using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Rocks on their way down onto a court, engine-free: small ones that break where they land, and boulders that take the
    /// place of a broken wall. Whoever draws them shows each by the shade beneath it.
    /// </summary>
    public sealed class RockFall
    {
        public sealed class Rock
        {
            public Vector2 At;

            /// <summary>How it lies when it is down (degrees).</summary>
            public float Yaw;

            /// <summary>Whoever stands this near is hit (m).</summary>
            public float Radius;

            /// <summary>The wall whose place it takes; -1 for a small one.</summary>
            public int Wall;

            /// <summary>How long it falls, and how long already (s).</summary>
            public float Time;
            public float Fallen;

            public bool IsBoulder => Wall >= 0;

            /// <summary>0 as it breaks loose, 1 as it lands.</summary>
            public float Share => Mathf.Clamp01(Fallen / Mathf.Max(0.01f, Time));
        }

        readonly List<Rock> _falling = new List<Rock>();
        readonly List<Rock> _landed = new List<Rock>();

        public IReadOnlyList<Rock> Falling => _falling;

        /// <param name="late">Seconds before it breaks loose.</param>
        public Rock Drop(Vector2 at, float radius, float time, float late = 0f, int wall = -1, float yaw = 0f)
        {
            var rock = new Rock { At = at, Radius = radius, Time = time, Fallen = -late, Wall = wall, Yaw = yaw };
            _falling.Add(rock);
            return rock;
        }

        public void Clear() => _falling.Clear();

        /// <summary>A boulder is on its way to this wall's place.</summary>
        public bool Replaces(int wall) => _falling.Exists(rock => rock.Wall == wall);

        /// <summary>Lets them fall on. Returns those that landed now.</summary>
        public IReadOnlyList<Rock> Tick(float dt)
        {
            _landed.Clear();
            for (int i = _falling.Count - 1; i >= 0; i--)
            {
                _falling[i].Fallen += dt;
                if (_falling[i].Fallen >= _falling[i].Time)
                {
                    _landed.Add(_falling[i]);
                    _falling.RemoveAt(i);
                }
            }

            return _landed;
        }

        /// <summary>Nothing else comes down this near to the place.</summary>
        public bool IsFree(Vector2 at, float apart) => !_falling.Exists(rock => (rock.At - at).magnitude < apart + rock.Radius);
    }
}
