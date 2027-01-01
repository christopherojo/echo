using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// A way the Kiln Pangolin has rolled, seen from above (x, z). Its echoes roll it again just as it was, so they only ever show what has
    /// been (D68). Engine-free.
    /// </summary>
    public sealed class PangolinPath
    {
        /// <summary>A new point is kept after so many metres.</summary>
        const float Apart = 0.5f;

        readonly List<Vector2> _points = new List<Vector2>();

        /// <summary>How far each point is from the start, along the way (m).</summary>
        readonly List<float> _far = new List<float>();

        public PangolinPath(Vector2 start)
        {
            _points.Add(start);
            _far.Add(0f);
        }

        /// <summary>Along a circle.</summary>
        /// <param name="from">Where it starts, seen from the middle (degrees; 0 is north, 90 east).</param>
        /// <param name="degrees">How far round; below 0 it goes against the clock.</param>
        public static PangolinPath Round(Vector2 middle, float radius, float from, float degrees)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(degrees) * Mathf.Deg2Rad * radius / Apart));
            var path = new PangolinPath(middle + On(from) * radius);
            for (int i = 1; i <= steps; i++)
            {
                path.Keep(middle + On(from + degrees * i / steps) * radius);
            }

            return path;
        }

        static Vector2 On(float bearing) => new Vector2(Mathf.Sin(bearing * Mathf.Deg2Rad), Mathf.Cos(bearing * Mathf.Deg2Rad));

        public Vector2 Start => _points[0];
        public float Length => _far[_far.Count - 1];

        /// <summary>The ball is here now.</summary>
        public void Add(Vector2 point)
        {
            if ((point - _points[_points.Count - 1]).magnitude >= Apart)
            {
                Keep(point);
            }
        }

        void Keep(Vector2 point)
        {
            _far.Add(Length + (point - _points[_points.Count - 1]).magnitude);
            _points.Add(point);
        }

        /// <summary>The stretch between two points in which this lies.</summary>
        int Stretch(float along)
        {
            int i = 0;
            while (i < _points.Count - 2 && _far[i + 1] <= along)
            {
                i++;
            }

            return i;
        }

        public Vector2 At(float along)
        {
            if (_points.Count < 2)
            {
                return _points[0];
            }

            int i = Stretch(along);
            return Vector2.Lerp(_points[i], _points[i + 1], (along - _far[i]) / (_far[i + 1] - _far[i]));
        }

        /// <summary>Which way it goes there.</summary>
        public Vector2 Way(float along)
        {
            if (_points.Count < 2)
            {
                return Vector2.up;
            }

            int i = Stretch(along);
            return (_points[i + 1] - _points[i]).normalized;
        }

        /// <summary>How near it comes to a place at the nearest, and how far along that is (m).</summary>
        public float Near(Vector2 place, out float along)
        {
            float least = (place - _points[0]).magnitude;
            along = 0f;
            for (int i = 0; i < _points.Count - 1; i++)
            {
                Vector2 way = _points[i + 1] - _points[i];
                float share = Mathf.Clamp01(Vector2.Dot(place - _points[i], way) / way.sqrMagnitude);
                float off = (place - _points[i] - way * share).magnitude;
                if (off < least)
                {
                    least = off;
                    along = _far[i] + way.magnitude * share;
                }
            }

            return least;
        }

        /// <summary>How far along something this wide (m, its half) first touches that place; -1 if it never does.</summary>
        /// <param name="from">What lies before that is behind it already (m).</param>
        public float Meets(Vector2 place, float wide, float from = 0f)
        {
            for (int i = Stretch(from); i < _points.Count - 1; i++)
            {
                float start = Mathf.Max(from, _far[i]);
                Vector2 way = (_points[i + 1] - _points[i]).normalized, off = place - _points[i] - way * (start - _far[i]);
                if (off.magnitude <= wide)
                {
                    return start;
                }

                float ahead = Vector2.Dot(off, way), room = wide * wide - (off.sqrMagnitude - ahead * ahead);
                float touches = room > 0f ? ahead - Mathf.Sqrt(room) : -1f;
                if (touches >= 0f && start + touches <= _far[i + 1])
                {
                    return start + touches;
                }
            }

            return -1f;
        }
    }
}
