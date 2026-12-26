using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The way somebody has walked, as crumbs a little apart. Whoever comes after them is shown it from where they stand, without
    /// the turns and the ways back the first one made. Engine-free apart from the vectors.
    /// </summary>
    public sealed class Trail
    {
        /// <summary>From one crumb to the next (m).</summary>
        public const float Step = 2f;

        /// <summary>A crumb this much higher or lower lies on another floor (m).</summary>
        const float Floor = 1.2f;

        readonly List<Vector3> _crumbs = new List<Vector3>();

        public int Count => _crumbs.Count;

        public void Walk(Vector3 at)
        {
            if (_crumbs.Count == 0 || (at - _crumbs[_crumbs.Count - 1]).sqrMagnitude >= Step * Step)
            {
                _crumbs.Add(at);
            }
        }

        /// <summary>The way on from the crumb nearest to <paramref name="from"/>, at most so long, but never less than one crumb.</summary>
        public void Ahead(Vector3 from, float length, List<Vector3> way)
        {
            way.Clear();
            if (_crumbs.Count == 0)
            {
                return;
            }

            int at = 0;
            float nearest = float.MaxValue;
            for (int i = 0; i < _crumbs.Count; i++)
            {
                float far = (_crumbs[i] - from).sqrMagnitude;
                if (far <= nearest)
                {
                    nearest = far;
                    at = i;
                }
            }

            if (at == _crumbs.Count - 1)
            {
                way.Add(_crumbs[at]);
                return;
            }

            float walked = 0f;
            while (at < _crumbs.Count - 1 && walked < length)
            {
                int next = at + 1;
                for (int i = _crumbs.Count - 1; i > next; i--)
                {
                    // They came by here again later: what lies between was a detour.
                    Vector3 apart = _crumbs[i] - _crumbs[at];
                    if (Mathf.Abs(apart.y) < Floor && apart.sqrMagnitude < Step * Step * 1.2f)
                    {
                        next = i;
                        break;
                    }
                }

                walked += Vector3.Distance(_crumbs[at], _crumbs[next]);
                way.Add(_crumbs[next]);
                at = next;
            }
        }
    }
}
