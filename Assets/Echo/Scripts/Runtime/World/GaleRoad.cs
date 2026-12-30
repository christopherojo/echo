using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The gale road's rules, engine-free: a wind that comes and goes and always blows down the road, and a wagon that rolls up
    /// it, whose lee is the only shelter there is.
    /// </summary>
    public sealed class GaleRoad
    {
        readonly GaleConfig _config;
        readonly Vector3[] _points;
        readonly float[] _along;
        float _clock;
        float _alone;

        /// <param name="points">The middle of the road, from its foot to its top.</param>
        public GaleRoad(GaleConfig config, IReadOnlyList<Vector3> points)
        {
            _config = config;
            _points = new Vector3[points.Count];
            _along = new float[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                _points[i] = points[i];
                _along[i] = i == 0 ? 0f : _along[i - 1] + Flat(points[i] - points[i - 1]).magnitude;
            }

            Wagon = _config.HalfLength;
        }

        public float Length => _along[_along.Length - 1];

        /// <summary>How far up the road the middle of the wagon is (m).</summary>
        public float Wagon { get; private set; }

        /// <summary>0 at the foot, 1 at the top.</summary>
        public float Share => Mathf.InverseLerp(_config.HalfLength, Length - _config.HalfLength, Wagon);
        public bool HasArrived => Share >= 1f;

        /// <summary>0 while it is quiet, 1 while it blows.</summary>
        public float Wind
        {
            get
            {
                float t = _clock - _config.LullTime;
                float ends = _config.RiseTime + _config.BlowTime;
                return HasArrived || t <= 0f ? 0f : t < _config.RiseTime ? 0.35f * t / _config.RiseTime : Mathf.Clamp01((ends + 0.5f - t) / 0.5f);
            }
        }

        /// <summary>It is strong enough to push.</summary>
        public bool Blows => Wind > 0.4f;

        /// <summary>Seconds until it blows; 0 while it does.</summary>
        public float UntilItBlows => Blows ? 0f : Mathf.Max(0f, _config.LullTime + _config.RiseTime - _clock);

        /// <summary>The wagon has been up here for long.</summary>
        public void Finish() => Wagon = Length - _config.HalfLength;

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <param name="company">A living player is near the wagon.</param>
        /// <param name="slips">Left alone for a while it rolls back.</param>
        /// <param name="pushed">Enough of them push. Company alone keeps it where it is.</param>
        public void Tick(float dt, bool company, bool slips = false, bool pushed = true)
        {
            _alone = company ? 0f : _alone + dt;
            _clock += dt;
            if (_clock >= _config.LullTime + _config.RiseTime + _config.BlowTime + 0.5f)
            {
                _clock = 0f;
            }

            if (company && pushed)
            {
                Wagon = Mathf.Min(Length - _config.HalfLength, Wagon + (Blows ? _config.RollSpeedInWind : _config.RollSpeed) * dt);
            }
            else if (!company && slips && _alone > _config.SlipAfter && !HasArrived)
            {
                Knock(_config.SlipSpeed * dt);
            }
        }

        /// <summary>Something throws the wagon back down the road, never beyond where it started.</summary>
        public void Knock(float by) => Wagon = Mathf.Max(_config.HalfLength, Wagon - by);

        public Vector3 At(float along, out Vector3 way)
        {
            int i = 1;
            while (i < _points.Length - 1 && _along[i] < along)
            {
                i++;
            }

            way = Flat(_points[i] - _points[i - 1]).normalized;
            return Vector3.LerpUnclamped(_points[i - 1], _points[i], (along - _along[i - 1]) / (_along[i] - _along[i - 1]));
        }

        /// <summary>How far up the road a point is, and how far beside its middle.</summary>
        public float Nearest(Vector3 point, out float aside, out Vector3 way)
        {
            float best = 0f;
            aside = float.MaxValue;
            way = Vector3.forward;
            for (int i = 1; i < _points.Length; i++)
            {
                Vector3 from = Flat(_points[i - 1]), step = Flat(_points[i]) - from;
                float u = Mathf.Clamp01(Vector3.Dot(Flat(point) - from, step) / step.sqrMagnitude);
                float away = (Flat(point) - from - step * u).magnitude;
                if (away < aside)
                {
                    aside = away;
                    best = _along[i - 1] + step.magnitude * u;
                    way = step.normalized;
                }
            }

            return best;
        }

        /// <summary>The wagon stands between somebody there and the wind.</summary>
        public bool InLee(Vector3 point)
        {
            Vector3 at = At(Wagon, out Vector3 way);
            Vector3 off = Flat(point - at);
            float behind = -Vector3.Dot(off, way);
            return behind > -_config.HalfLength && behind < _config.HalfLength + _config.LeeLength && Mathf.Abs(Vector3.Dot(off, Vector3.Cross(Vector3.up, way))) < _config.LeeHalfWidth;
        }

        /// <summary>Whether the wind has hold of somebody there, and which way it pushes them.</summary>
        public bool Catches(Vector3 point, out Vector3 push)
        {
            float along = Nearest(point, out float aside, out Vector3 way);
            push = -way;
            return Blows && along > 0.5f && along < Length - 0.5f && aside < 6f && !InLee(point);
        }
    }
}
