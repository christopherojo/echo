using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A closed ropeway: places spread evenly along its loop, and all of them always moving, equally fast everywhere. Its
    /// corners are rounded, so that a basket swings round them instead of turning on the spot. Engine-free for tests.
    /// </summary>
    public sealed class RopeLoop
    {
        // Short straight bits that make up one rounded corner.
        const int Bits = 10;

        readonly Vector3[] _points;
        readonly float[] _reached;
        readonly int _places;
        readonly float _turn;
        float _time;

        /// <param name="corners">The loop's corners in order. At first a place is halfway round the first of them.</param>
        /// <param name="turn">Until each place is where the one ahead of it was (s).</param>
        /// <param name="round">How far before and after a corner the way begins to bend (m).</param>
        public RopeLoop(Vector3[] corners, int places, float turn, float round)
        {
            if (corners == null || corners.Length < 3)
            {
                throw new ArgumentException("A loop has at least three corners.", nameof(corners));
            }

            _places = places;
            _turn = turn;
            _points = Rounded(corners, round);
            _reached = new float[_points.Length + 1];
            for (int i = 0; i < _points.Length; i++)
            {
                _reached[i + 1] = _reached[i] + Vector3.Distance(_points[i], _points[(i + 1) % _points.Length]);
            }
        }

        public float Length => _reached[_points.Length];

        /// <summary>How fast all of them go (m/s).</summary>
        public float Speed => Length / (_places * _turn);

        public void Tick(float deltaTime) => _time = (_time + deltaTime) % (_turn * _places);

        /// <summary>Where this one is now.</summary>
        public Vector3 At(int place)
        {
            float along = Mathf.Repeat((place + _time / _turn) / _places, 1f) * Length;
            for (int i = 0; i < _points.Length; i++)
            {
                if (along <= _reached[i + 1])
                {
                    return Vector3.Lerp(_points[i], _points[(i + 1) % _points.Length], (along - _reached[i]) / Mathf.Max(1e-5f, _reached[i + 1] - _reached[i]));
                }
            }

            return _points[0];
        }

        static Vector3[] Rounded(Vector3[] corners, float round)
        {
            var points = new List<Vector3>();
            int middle = 0;
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 corner = corners[i];
                Vector3 back = corners[(i + corners.Length - 1) % corners.Length] - corner, on = corners[(i + 1) % corners.Length] - corner;

                // Two corners that share a short side leave each other half of it.
                float reach = Mathf.Min(round, back.magnitude * 0.499f, on.magnitude * 0.499f);
                if (reach <= 0.01f)
                {
                    points.Add(corner);
                    continue;
                }

                Vector3 from = corner + back.normalized * reach, to = corner + on.normalized * reach;
                if (i == 0)
                {
                    middle = points.Count + Bits / 2;
                }

                // The arc that touches both sides there.
                float half = Vector3.Angle(back, on) * 0.5f * Mathf.Deg2Rad;
                Vector3 centre = corner + (back.normalized + on.normalized).normalized * (reach / Mathf.Cos(half));
                for (int bit = 0; bit <= Bits; bit++)
                {
                    points.Add(centre + Vector3.Slerp(from - centre, to - centre, bit / (float)Bits));
                }
            }

            points.AddRange(points.GetRange(0, middle));
            points.RemoveRange(0, middle);
            return points.ToArray();
        }
    }
}
