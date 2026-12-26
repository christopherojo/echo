using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The round court the Clockhorn Ram is fought in, engine-free and seen from above (x, z): its edge, and the low walls that
    /// stand in it until something breaks them. A boulder that falls later takes a broken wall's place wherever it lands.
    /// </summary>
    public sealed class RamCourt
    {
        public readonly Vector2 Middle;
        public readonly float Radius;

        readonly Vector2[] _centres;
        readonly float[] _halves;
        readonly Vector2[] _along;
        readonly Vector2[] _across;
        readonly bool[] _standing;
        readonly Vector2[] _builtAt;
        readonly float[] _builtYaw;
        readonly float[] _yaws;
        readonly bool[] _fallen;

        /// <param name="centres">The middle of each wall.</param>
        /// <param name="halves">Half its length (m).</param>
        /// <param name="yaws">How it is turned (degrees); 0 lies east and west.</param>
        public RamCourt(Vector2 middle, float radius, IReadOnlyList<Vector2> centres, IReadOnlyList<float> halves, IReadOnlyList<float> yaws)
        {
            Middle = middle;
            Radius = radius;
            _centres = new Vector2[centres.Count];
            _halves = new float[centres.Count];
            _along = new Vector2[centres.Count];
            _across = new Vector2[centres.Count];
            _standing = new bool[centres.Count];
            _builtAt = new Vector2[centres.Count];
            _builtYaw = new float[centres.Count];
            _yaws = new float[centres.Count];
            _fallen = new bool[centres.Count];
            for (int i = 0; i < centres.Count; i++)
            {
                _builtAt[i] = centres[i];
                _builtYaw[i] = yaws[i];
                _halves[i] = halves[i];
            }

            RaiseAll();
        }

        public int Walls => _centres.Length;
        public bool IsStanding(int wall) => _standing[wall];
        public Vector2 Centre(int wall) => _centres[wall];
        public float HalfLength(int wall) => _halves[wall];
        public float Yaw(int wall) => _yaws[wall];

        /// <summary>It is a boulder that fell there, not the wall that was built.</summary>
        public bool IsBoulder(int wall) => _fallen[wall];

        public int StandingWalls
        {
            get
            {
                int count = 0;
                foreach (bool standing in _standing)
                {
                    count += standing ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>Returns whether it stood until now.</summary>
        public bool Break(int wall)
        {
            bool stood = _standing[wall];
            _standing[wall] = false;
            return stood;
        }

        /// <summary>Every wall whole again, where it was built.</summary>
        public void RaiseAll()
        {
            for (int i = 0; i < Walls; i++)
            {
                Put(i, _builtAt[i], _builtYaw[i]);
                _fallen[i] = false;
            }
        }

        /// <summary>A boulder came down there and stands in this wall's stead.</summary>
        public void Land(int wall, Vector2 at, float yaw)
        {
            Put(wall, at, yaw);
            _fallen[wall] = true;
        }

        void Put(int wall, Vector2 at, float yaw)
        {
            float turn = yaw * Mathf.Deg2Rad;
            _centres[wall] = at;
            _yaws[wall] = yaw;
            _along[wall] = new Vector2(Mathf.Cos(turn), -Mathf.Sin(turn));
            _across[wall] = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn));
            _standing[wall] = true;
        }

        /// <summary>How far a place is from the middle line of a wall, standing or not.</summary>
        public float Off(int wall, Vector2 point)
        {
            Vector2 at = Seen(wall, point);
            return new Vector2(Mathf.Max(0f, Mathf.Abs(at.x) - _halves[wall]), at.y).magnitude;
        }

        /// <summary>A point as a wall sees it: x along it from its middle, y to its north side.</summary>
        Vector2 Seen(int wall, Vector2 point) => new Vector2(Vector2.Dot(point - _centres[wall], _along[wall]), Vector2.Dot(point - _centres[wall], _across[wall]));

        /// <summary>A standing wall lies between two points.</summary>
        public bool Between(Vector2 a, Vector2 b)
        {
            for (int i = 0; i < Walls; i++)
            {
                Vector2 from = Seen(i, a), to = Seen(i, b);
                if (_standing[i] && from.y * to.y < 0f && Mathf.Abs(Mathf.Lerp(from.x, to.x, from.y / (from.y - to.y))) < _halves[i])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The first standing wall that something this wide runs into.</summary>
        /// <param name="distance">How far it gets.</param>
        /// <returns>-1 for none.</returns>
        public int Ahead(Vector2 from, Vector2 direction, float halfWidth, float length, out float distance)
        {
            int first = -1;
            distance = length;
            for (int i = 0; i < Walls; i++)
            {
                Vector2 at = Seen(i, from);
                float closing = Vector2.Dot(direction, _across[i]);
                if (!_standing[i] || at.y * closing >= 0f)
                {
                    continue;
                }

                float reached = -at.y / closing;
                if (reached <= distance && Mathf.Abs(at.x + Vector2.Dot(direction, _along[i]) * reached) < _halves[i] + halfWidth)
                {
                    first = i;
                    distance = reached;
                }
            }

            return first;
        }

        /// <summary>The standing wall/boulder sheltering a point from an avalanche sweeping from north (top-to-bottom) or south; -1 for none.</summary>
        public int Shelter(Vector2 point, float depth, float margin, bool fromNorth = true)
        {
            for (int i = 0; i < Walls; i++)
            {
                Vector2 at = Seen(i, point);
                bool leeSide = fromNorth ? (at.y < 0f && at.y > -depth) : (at.y > 0f && at.y < depth);
                if (_standing[i] && leeSide && Mathf.Abs(at.x) < _halves[i] - margin)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Moves a round body out of the standing walls and back inside the court.</summary>
        public Vector2 KeepOut(Vector2 point, float fromWalls, float fromEdge)
        {
            for (int i = 0; i < Walls; i++)
            {
                if (!_standing[i])
                {
                    continue;
                }

                Vector2 at = Seen(i, point);
                var nearest = new Vector2(Mathf.Clamp(at.x, -_halves[i], _halves[i]), 0f);
                Vector2 off = at - nearest;
                if (off.sqrMagnitude < fromWalls * fromWalls)
                {
                    off = nearest + (off.sqrMagnitude > 0.0001f ? off.normalized : Vector2.up) * fromWalls;
                    point = _centres[i] + _along[i] * off.x + _across[i] * off.y;
                }
            }

            return Inside(point, fromEdge);
        }

        public Vector2 Inside(Vector2 point, float fromEdge) => Middle + Vector2.ClampMagnitude(point - Middle, Mathf.Max(0f, Radius - fromEdge));

        /// <summary>How far one can go in a direction before being this near the edge.</summary>
        public float ToEdge(Vector2 from, Vector2 direction, float fromEdge)
        {
            Vector2 off = from - Middle;
            float half = Vector2.Dot(off, direction);
            float reach = Radius - fromEdge;
            float inner = half * half - off.sqrMagnitude + reach * reach;
            return inner <= 0f ? 0f : Mathf.Max(0f, Mathf.Sqrt(inner) - half);
        }
    }
}
