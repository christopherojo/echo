using System.Collections.Generic;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>A way over the land as a row of places, and where somebody is on it who has come so far.</summary>
    public sealed class RunWay
    {
        readonly Vector3[] _places;
        readonly float[] _far;

        public RunWay(IReadOnlyList<Vector3> places)
        {
            _places = new Vector3[places.Count];
            _far = new float[places.Count];
            for (int i = 0; i < places.Count; i++)
            {
                _places[i] = places[i];
                _far[i] = i == 0 ? 0f : _far[i - 1] + (places[i] - places[i - 1]).magnitude;
            }
        }

        public float Length => _far.Length > 0 ? _far[_far.Length - 1] : 0f;

        /// <param name="way">Which way it goes on from there, not straightened.</param>
        public Vector3 At(float far, out Vector3 way)
        {
            int i = 1;
            while (i < _places.Length - 1 && _far[i] < far)
            {
                i++;
            }

            way = (_places[i] - _places[i - 1]).normalized;
            return Vector3.Lerp(_places[i - 1], _places[i], Mathf.InverseLerp(_far[i - 1], _far[i], far));
        }
    }
}
