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

        /// <summary>One of its blows met something that isn't fought (a bell, a disc): it has to be repeated just there.</summary>
        public bool StruckThing { get; set; }

        /// <summary>The next blow after a time, or the last one there is. False without any.</summary>
        public bool TryGetNextHit(float after, out SwingHitbox hitbox)
        {
            int at = _hitTimes.FindIndex(time => time > after);
            hitbox = _hits.Count == 0 ? default : _hits[at >= 0 ? at : _hits.Count - 1];
            return _hits.Count > 0;
        }

        public void Clear()
        {
            StruckThing = false;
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

        /// <summary>The same movement as in <paramref name="from"/>, but from another place, without its blows.</summary>
        /// <param name="at">Where its first moment is now.</param>
        /// <param name="turn">How it is turned round that place.</param>
        /// <param name="speed">So many times as fast.</param>
        public void Move(EchoRecording from, Vector3 at, Quaternion turn, float speed)
        {
            Clear();
            for (int frame = 0; frame < from._times.Count; frame++)
            {
                _times.Add(from._times[frame] / speed);
                int first = frame * _partCount;
                _positions.Add(at + turn * (from._positions[first] - from._positions[0]));
                _rotations.Add(turn * from._rotations[first]);
                for (int i = 1; i < _partCount; i++)
                {
                    _positions.Add(from._positions[first + i]);
                    _rotations.Add(from._rotations[first + i]);
                }
            }
        }

        /// <summary>Which way it faced at its first moment.</summary>
        public Quaternion FirstFacing => _rotations.Count > 0 ? _rotations[0] : Quaternion.identity;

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
