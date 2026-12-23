using System;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A closed ropeway: places spread evenly along its loop, and all move on by one place at a time, resting in between, so
    /// that there is always one at each end to step into. Engine-free for tests.
    /// </summary>
    public sealed class RopeLoop
    {
        readonly Vector3[] _corners;
        readonly float[] _reached;
        readonly int _places;
        readonly float _step;
        readonly float _rest;
        float _time;

        /// <param name="corners">The loop's corners in order; the first is a place where one rests.</param>
        /// <param name="step">Time to move on by one place (s).</param>
        /// <param name="rest">Time they hang still before that (s).</param>
        public RopeLoop(Vector3[] corners, int places, float step, float rest)
        {
            if (corners == null || corners.Length < 3)
            {
                throw new ArgumentException("A loop has at least three corners.", nameof(corners));
            }

            _corners = corners;
            _places = places;
            _step = step;
            _rest = rest;
            _reached = new float[corners.Length + 1];
            for (int i = 0; i < corners.Length; i++)
            {
                _reached[i + 1] = _reached[i] + Vector3.Distance(corners[i], corners[(i + 1) % corners.Length]);
            }
        }

        public float Length => _reached[_corners.Length];

        /// <summary>They hang still.</summary>
        public bool IsResting => _time % (_step + _rest) < _rest;

        public void Tick(float deltaTime) => _time = (_time + deltaTime) % ((_step + _rest) * _places);

        /// <summary>Where this one is now.</summary>
        public Vector3 At(int place)
        {
            float turn = _step + _rest;
            float moved = Mathf.Floor(_time / turn) + Mathf.SmoothStep(0f, 1f, (_time % turn - _rest) / _step);
            float along = Mathf.Repeat((place + moved) / _places, 1f) * Length;
            for (int i = 0; i < _corners.Length; i++)
            {
                if (along <= _reached[i + 1])
                {
                    return Vector3.Lerp(_corners[i], _corners[(i + 1) % _corners.Length], (along - _reached[i]) / (_reached[i + 1] - _reached[i]));
                }
            }

            return _corners[0];
        }
    }
}
