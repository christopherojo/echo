using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Whether somebody has gone over the edge of the mountain, engine-free. Remembers where they last stood well inside, and
    /// says so once they are far below that, or outside and lower for a while (caught on a ledge they can't get back from).
    /// </summary>
    public sealed class EdgeFall
    {
        /// <summary>Lower than this outside the edge is not beside it any more (m), and nobody is left there for longer (s).</summary>
        const float Lower = 1.5f, Stuck = 1.2f;

        /// <summary>On a narrow way nobody is ever far from an edge: this near still counts, once it is somewhere else (m).</summary>
        const float Near = 0.45f, Elsewhere = 3f;

        readonly float _safe, _depth;
        float _outside;

        /// <param name="safe">Well inside is this far from the edge (m).</param>
        /// <param name="depth">Fallen is this far below (m).</param>
        public EdgeFall(float safe, float depth)
        {
            _safe = safe;
            _depth = depth;
        }

        public bool HasStand { get; private set; }

        /// <summary>Where they last stood safely.</summary>
        public Vector3 Stand { get; private set; }

        /// <summary>Put somewhere else by the game: what was before no longer counts.</summary>
        public void Forget()
        {
            HasStand = false;
            _outside = 0f;
        }

        /// <param name="inside">How far inside the edge they are (m); negative outside, huge where there is none.</param>
        /// <returns>True when they have fallen.</returns>
        public bool Tick(Vector3 at, bool grounded, float inside, float dt)
        {
            if (inside >= 0f)
            {
                _outside = 0f;
                if (grounded && (inside >= _safe || inside >= Near && (!HasStand || (at - Stand).sqrMagnitude > Elsewhere * Elsewhere)))
                {
                    Stand = at;
                    HasStand = true;
                    return false;
                }
            }

            if (!HasStand)
            {
                return false;
            }

            float below = Stand.y - at.y;
            if (inside < 0f && below > Lower)
            {
                _outside += dt;
            }

            return below > _depth || _outside > Stuck;
        }
    }
}
