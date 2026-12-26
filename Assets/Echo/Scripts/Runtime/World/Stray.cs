using System.Collections.Generic;
using Echo.Player;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// When something that can be carried comes back to where it started: once it has lain somewhere else for a while with nobody near
    /// it, and at once where nobody could get it back. Never while it moves or while somebody is beside it.
    /// </summary>
    public sealed class Stray
    {
        /// <summary>Slower than this it lies still (m/s), and this near its start it is there (m).</summary>
        const float Still = 0.2f, There = 0.4f;

        readonly float _after, _near;
        Vector3? _was;

        /// <param name="after">It lies alone for so long before it goes (s).</param>
        /// <param name="near">Nobody this near it (m).</param>
        public Stray(float after, float near)
        {
            _after = after;
            _near = near;
        }

        /// <summary>How long it has lain there alone (s).</summary>
        public float Alone { get; private set; }

        /// <summary>Somebody has it, or it is where it belongs.</summary>
        public void Rest()
        {
            Alone = 0f;
            _was = null;
        }

        /// <param name="nearest">How far off the nearest player is (m).</param>
        /// <param name="lost">In the water, off the land, or where nobody gets to.</param>
        /// <returns>True once: now it goes back.</returns>
        public bool Tick(float dt, Vector3 at, Vector3 start, float nearest, bool lost)
        {
            if ((at - start).sqrMagnitude < There * There)
            {
                Rest();
                return false;
            }

            bool lies = _was.HasValue && (at - _was.Value).magnitude <= Still * dt;
            _was = at;
            Alone = lies && nearest > _near ? Alone + dt : 0f;
            if (!lost && Alone < _after)
            {
                return false;
            }

            Rest();
            return true;
        }

        /// <summary>How far off the nearest living player is (m).</summary>
        public static float Nearest(IReadOnlyList<PlayerController> players, Vector3 at)
        {
            float least = float.MaxValue;
            foreach (PlayerController player in players)
            {
                if (!player.IsDead)
                {
                    least = Mathf.Min(least, (player.transform.position - at).magnitude);
                }
            }

            return least;
        }
    }
}
