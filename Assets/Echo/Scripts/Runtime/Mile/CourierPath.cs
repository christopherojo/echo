using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>What a courier does from one point of their way to the next.</summary>
    public enum CourierMove
    {
        Run,
        Jump,

        /// <summary>A jump in which their echo pushes them on.</summary>
        Pushed,
        Roll,

        /// <summary>A heavy blow on the spot.</summary>
        Strike,
        Stand,
    }

    [Serializable]
    public struct CourierKey
    {
        public Vector3 At;

        [Tooltip("When they are there (s).")]
        public float Time;

        [Tooltip("What they do from here to the next point.")]
        public CourierMove Move;
    }

    public readonly struct CourierPose
    {
        public readonly Vector3 At;

        /// <summary>Level, and of length 1.</summary>
        public readonly Vector3 Way;
        public readonly CourierMove Move;

        /// <summary>How far they are between the two points, 0 to 1.</summary>
        public readonly float Share;

        /// <summary>Over the ground (m/s), at the path's own times.</summary>
        public readonly float Speed;

        public CourierPose(Vector3 at, Vector3 way, CourierMove move, float share, float speed)
        {
            At = at;
            Way = way;
            Move = move;
            Share = share;
            Speed = speed;
        }
    }

    /// <summary>A way a courier once ran, as points with their times. Run again at another pace, all of its times stretch alike.</summary>
    public sealed class CourierPath
    {
        /// <summary>How high they go in a jump, and in one that is pushed (m).</summary>
        const float JumpHigh = 1.6f, PushedHigh = 2.3f;

        readonly IReadOnlyList<CourierKey> _keys;

        public CourierPath(IReadOnlyList<CourierKey> keys)
        {
            _keys = keys != null && keys.Count > 1 ? keys : throw new ArgumentException("A way has a beginning and an end.", nameof(keys));
            for (int i = 1; i < keys.Count; i++)
            {
                if (keys[i].Time < keys[i - 1].Time)
                {
                    throw new ArgumentException($"Point {i} comes before the one in front of it.", nameof(keys));
                }
            }
        }

        /// <summary>How long it takes at its own pace (s).</summary>
        public float Whole => _keys[_keys.Count - 1].Time - _keys[0].Time;

        public int Count => _keys.Count;

        /// <summary>Where they are on a clock on which the whole of it takes <paramref name="whole"/>.</summary>
        public CourierPose At(float clock, float whole) => At(whole > 0f ? clock * Whole / whole : Whole);

        /// <param name="time">Since the first point, at its own pace (s).</param>
        public CourierPose At(float time)
        {
            float t = _keys[0].Time + Mathf.Clamp(time, 0f, Whole);
            int i = 0;
            while (i < _keys.Count - 2 && t >= _keys[i + 1].Time)
            {
                i++;
            }

            CourierKey from = _keys[i], to = _keys[i + 1];
            float takes = to.Time - from.Time;
            float share = takes > 0f ? Mathf.Clamp01((t - from.Time) / takes) : 1f;
            Vector3 along = to.At - from.At;
            var level = new Vector3(along.x, 0f, along.z);
            Vector3 at = from.At + along * share;
            float high = from.Move == CourierMove.Jump ? JumpHigh : from.Move == CourierMove.Pushed ? PushedHigh : 0f;
            at.y += high * 4f * share * (1f - share);
            return new CourierPose(at, level.sqrMagnitude > 1e-4f ? level.normalized : WayBefore(i), from.Move, share, takes > 0f ? level.magnitude / takes : 0f);
        }

        /// <summary>How much of the way, by its time, lies behind somebody who is there: 0 at the start, 1 at the end.</summary>
        /// <param name="from">What they had behind them before; the way never goes back.</param>
        public float ShareAt(Vector3 place, float from = 0f)
        {
            float best = float.PositiveInfinity, share = from;
            for (int i = 0; i < _keys.Count - 1; i++)
            {
                float whole = Mathf.Max(0.001f, Whole);
                if ((_keys[i + 1].Time - _keys[0].Time) / whole < from)
                {
                    continue;
                }

                Vector3 along = _keys[i + 1].At - _keys[i].At;
                float on = along.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector3.Dot(place - _keys[i].At, along) / along.sqrMagnitude) : 0f;
                float away = (place - _keys[i].At - along * on).sqrMagnitude;
                if (away < best)
                {
                    best = away;
                    share = (Mathf.Lerp(_keys[i].Time, _keys[i + 1].Time, on) - _keys[0].Time) / whole;
                }
            }

            return Mathf.Max(from, share);
        }

        /// <summary>Whoever stands looks where they were going.</summary>
        Vector3 WayBefore(int key)
        {
            for (int i = key; i > 0; i--)
            {
                Vector3 along = _keys[i].At - _keys[i - 1].At;
                along.y = 0f;
                if (along.sqrMagnitude > 1e-4f)
                {
                    return along.normalized;
                }
            }

            return Vector3.forward;
        }
    }
}
