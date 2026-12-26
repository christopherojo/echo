using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Echoes
{
    /// <summary>
    /// What a player did: the pose of every body part at each moment, and each live hitbox. Entry 0 of a pose is the
    /// player's place in the world; the rest are relative to their parents.
    /// </summary>
    public sealed class EchoRecording
    {
        readonly int _partCount;
        readonly List<float> _times = new List<float>();
        readonly List<Vector3> _positions = new List<Vector3>();
        readonly List<Quaternion> _rotations = new List<Quaternion>();
        readonly List<float> _hitTimes = new List<float>();
        readonly List<SwingHitbox> _hits = new List<SwingHitbox>();

        public EchoRecording(int partCount)
        {
            _partCount = partCount;
        }

        public int FrameCount => _times.Count;
        public int HitCount => _hits.Count;

        /// <summary>When its first blow falls (s); -1 without one.</summary>
        public float FirstHit => _hitTimes.Count > 0 ? _hitTimes[0] : -1f;
        public float Duration => _times.Count > 0 ? _times[_times.Count - 1] : 0f;

        public void Clear()
        {
            _times.Clear();
            _positions.Clear();
            _rotations.Clear();
            _hitTimes.Clear();
            _hits.Clear();
        }

        /// <summary>Adds a moment; times must not go backwards.</summary>
        public void AddFrame(float time, Vector3[] positions, Quaternion[] rotations)
        {
            _times.Add(time);
            for (int i = 0; i < _partCount; i++)
            {
                _positions.Add(positions[i]);
                _rotations.Add(rotations[i]);
            }
        }

        public void AddHit(float time, in SwingHitbox hitbox)
        {
            _hitTimes.Add(time);
            _hits.Add(hitbox);
        }

        /// <summary>The pose at a time, blended between recorded moments and held at both ends.</summary>
        public void Sample(float time, Vector3[] positions, Quaternion[] rotations)
        {
            if (_times.Count == 0)
            {
                return;
            }

            int next = 0;
            while (next < _times.Count - 1 && _times[next] < time)
            {
                next++;
            }

            int previous = Mathf.Max(0, next - 1);
            float span = _times[next] - _times[previous];
            float blend = span > 0f ? Mathf.Clamp01((time - _times[previous]) / span) : 1f;
            for (int i = 0; i < _partCount; i++)
            {
                int a = previous * _partCount + i;
                int b = next * _partCount + i;
                positions[i] = Vector3.Lerp(_positions[a], _positions[b], blend);
                rotations[i] = Quaternion.Slerp(_rotations[a], _rotations[b], blend);
            }
        }

        /// <summary>
        /// How fast an echo runs through the time before its first blow, so that this takes no longer than <paramref name="rush"/>;
        /// 1 if it is as short as that by itself.
        /// </summary>
        /// <param name="until">Up to here it hurries (s).</param>
        public static float RushSpeed(float firstHit, float keeps, float rush, out float until)
        {
            until = Mathf.Max(0f, firstHit - keeps);
            return Mathf.Max(1f, until / Mathf.Max(0.01f, rush));
        }

        /// <summary>Collects the hitboxes after <paramref name="after"/>, up to and including <paramref name="upTo"/>.</summary>
        public void GetHits(float after, float upTo, List<SwingHitbox> results)
        {
            results.Clear();
            for (int i = 0; i < _hits.Count; i++)
            {
                if (_hitTimes[i] > after && _hitTimes[i] <= upTo)
                {
                    results.Add(_hits[i]);
                }
            }
        }
    }
}
