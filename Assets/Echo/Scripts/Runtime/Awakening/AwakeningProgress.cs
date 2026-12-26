using System.Collections.Generic;
using UnityEngine;

namespace Echo.Awakening
{
    public enum GuideMode
    {
        /// <summary>Standing at the start of the route, before anyone moves.</summary>
        Waiting,

        /// <summary>Jogging along the route.</summary>
        Running,

        /// <summary>In the defensive stance at the arch.</summary>
        Holding,

        /// <summary>The party went through; the memory has played out.</summary>
        Done,
    }

    /// <summary>One player as the opening sees them this tick.</summary>
    public readonly struct PlayerSample
    {
        public readonly int Id;
        public readonly Vector3 Position;

        /// <summary>The player was moved without walking (respawn after a fall): not a crossing, and it clears theirs.</summary>
        public readonly bool Teleported;

        /// <summary>The player is deliberately moving (stick or keys well past the dead zone).</summary>
        public readonly bool Moving;

        public PlayerSample(int id, Vector3 position, bool teleported, bool moving)
        {
            Id = id;
            Position = position;
            Teleported = teleported;
            Moving = moving;
        }
    }

    /// <summary>
    /// The Awakening opening's timing and per-player crossing state, in plain C#: when the past guard sets off, where it
    /// is, when it repeats for a player who missed it, when the movement hint shows, and when the whole party has gone
    /// through the arch (once). Players who are not in a tick's samples have left.
    /// </summary>
    public sealed class AwakeningProgress
    {
        sealed class Track
        {
            public float LastZ;
            public float FurthestZ;
            public bool Crossed;
            public bool Seen;
            public Vector3 Began;
            public bool HasWalked;
            public float Waited;
        }

        /// <summary>From here on somebody has left the spot they began on (m).</summary>
        const float Walked = 0.6f;

        readonly AwakeningConfig _config;
        readonly Vector3[] _path;
        readonly float[] _cumulative;
        readonly Dictionary<int, Track> _tracks = new Dictionary<int, Track>();
        readonly List<int> _gone = new List<int>();
        float _elapsed;
        float _stillTime;
        float _progressMark = float.NegativeInfinity;

        public AwakeningProgress(AwakeningConfig config)
        {
            _config = config;
            _path = config.GuidePath != null && config.GuidePath.Length >= 2
                ? config.GuidePath
                : new[] { Vector3.zero, Vector3.forward };
            _cumulative = new float[_path.Length];
            for (int i = 1; i < _path.Length; i++)
            {
                _cumulative[i] = _cumulative[i - 1] + Vector3.Distance(_path[i - 1], _path[i]);
            }
        }

        public GuideMode Mode { get; private set; } = GuideMode.Waiting;

        /// <summary>Distance the guide has jogged along the route (m).</summary>
        public float Distance { get; private set; }

        public float PathLength => _cumulative[_cumulative.Length - 1];
        public Vector3 GuidePosition => PointAt(Distance);

        /// <summary>The way the guide faces: along the route.</summary>
        public Vector3 GuideFacing
        {
            get
            {
                int segment = SegmentAt(Distance);
                Vector3 along = _path[segment + 1] - _path[segment];
                along.y = 0f;
                return along.sqrMagnitude > 1e-6f ? along.normalized : Vector3.forward;
            }
        }

        /// <summary>True from the first tick the guide set off.</summary>
        public bool CueStarted { get; private set; }

        /// <summary>How many times the guard reformed for someone who had not followed.</summary>
        public int Repeats { get; private set; }

        /// <summary>True on the tick a repeat started (the guide should reform at its new position).</summary>
        public bool RepeatedThisTick { get; private set; }

        public bool HintVisible { get; private set; }

        public bool IsComplete { get; private set; }

        /// <summary>True only on the tick the party finished going through.</summary>
        public bool CompletedThisTick { get; private set; }

        /// <summary>The players being tracked (those in the last tick's samples).</summary>
        public int PlayerCount => _tracks.Count;

        /// <summary>This player has stood on the spot they began on for so long that they may not know how to walk.</summary>
        public bool NeedsKeys(int id) => !IsComplete && _tracks.TryGetValue(id, out Track track) && !track.HasWalked && track.Waited >= _config.KeysAfter;

        public bool HasCrossed(int id) => _tracks.TryGetValue(id, out Track track) && track.Crossed;

        /// <summary>Northmost point reached by the player furthest behind (m); the repeat and hint follow them.</summary>
        public float TrailingProgress
        {
            get
            {
                float trailing = float.PositiveInfinity;
                foreach (Track track in _tracks.Values)
                {
                    trailing = Mathf.Min(trailing, track.FurthestZ);
                }

                return float.IsPositiveInfinity(trailing) ? _path[0].z : trailing;
            }
        }

        /// <summary>The party went through long ago.</summary>
        public void Finish()
        {
            CueStarted = true;
            IsComplete = true;
            HintVisible = false;
            Distance = PathLength;
            Mode = GuideMode.Done;
        }

        public void Tick(float deltaTime, IReadOnlyList<PlayerSample> players)
        {
            RepeatedThisTick = false;
            CompletedThisTick = false;
            bool anyMoving = UpdateTracks(players);
            if (IsComplete || deltaTime <= 0f)
            {
                return;
            }

            foreach (Track track in _tracks.Values)
            {
                track.Waited += deltaTime;
            }

            _elapsed += deltaTime;
            if (!CueStarted && (anyMoving || _elapsed >= _config.IdleStartDelay))
            {
                CueStarted = true;
                Mode = GuideMode.Running;
            }

            UpdateGuide(deltaTime);
            UpdateRepeat(deltaTime);
            CheckComplete();
        }

        /// <summary>Records each player's crossing. Returns true if anyone is deliberately moving.</summary>
        bool UpdateTracks(IReadOnlyList<PlayerSample> players)
        {
            foreach (Track track in _tracks.Values)
            {
                track.Seen = false;
            }

            bool anyMoving = false;
            float crossing = _config.CrossingZ;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerSample sample = players[i];
                anyMoving |= sample.Moving;
                float z = sample.Position.z;
                if (!_tracks.TryGetValue(sample.Id, out Track track))
                {
                    // A join already beyond the line counts as through.
                    track = new Track { LastZ = z, FurthestZ = z, Crossed = z >= crossing, Began = sample.Position };
                    _tracks.Add(sample.Id, track);
                }
                else if (sample.Teleported)
                {
                    // Respawned after a fall: their crossing and progress start again from where they are.
                    track.Crossed = !IsComplete && z >= crossing;
                    track.FurthestZ = z;
                    track.Began = sample.Position;
                }
                else if (track.LastZ < crossing && z >= crossing)
                {
                    // Compares last and current positions, so a long frame cannot step over the line unseen.
                    track.Crossed = true;
                }
                else if (track.LastZ >= crossing && z < crossing && !IsComplete)
                {
                    track.Crossed = false;
                }

                Vector3 way = sample.Position - track.Began;
                way.y = 0f;
                track.HasWalked |= way.sqrMagnitude > Walked * Walked;
                track.FurthestZ = Mathf.Max(track.FurthestZ, z);
                track.LastZ = z;
                track.Seen = true;
            }

            _gone.Clear();
            foreach (KeyValuePair<int, Track> pair in _tracks)
            {
                if (!pair.Value.Seen)
                {
                    _gone.Add(pair.Key);
                }
            }

            foreach (int id in _gone)
            {
                _tracks.Remove(id);
            }

            return anyMoving;
        }

        void UpdateGuide(float deltaTime)
        {
            if (Mode != GuideMode.Running)
            {
                return;
            }

            Distance = Mathf.Min(PathLength, Distance + _config.GuideSpeed * deltaTime);
            float guideZ = GuidePosition.z;
            bool overtaken = false;
            foreach (Track track in _tracks.Values)
            {
                overtaken |= track.LastZ > guideZ + _config.PassMargin;
            }

            if (Distance >= PathLength || overtaken)
            {
                // Someone ran past it: it dissolves straight into the arch pose rather than trailing behind.
                Distance = PathLength;
                Mode = GuideMode.Holding;
            }
        }

        void UpdateRepeat(float deltaTime)
        {
            float trailing = TrailingProgress;
            if (trailing >= _progressMark + _config.ProgressStep || float.IsNegativeInfinity(_progressMark))
            {
                _progressMark = trailing;
                _stillTime = 0f;
                HintVisible = false;
                return;
            }

            // The wait counts only once the guide has finished its run and is holding at the arch.
            if (Mode != GuideMode.Holding)
            {
                return;
            }

            _stillTime += deltaTime;
            if (_stillTime < _config.RepeatDelay)
            {
                return;
            }

            _stillTime = 0f;
            Repeats++;
            RepeatedThisTick = true;
            HintVisible = Repeats >= _config.HintAfterRepeats;
            Distance = Mathf.Min(DistanceAtZ(trailing + _config.RepeatLead), PathLength);
            Mode = Distance < PathLength ? GuideMode.Running : GuideMode.Holding;
        }

        void CheckComplete()
        {
            if (_tracks.Count == 0)
            {
                return;
            }

            foreach (Track track in _tracks.Values)
            {
                if (!track.Crossed)
                {
                    return;
                }
            }

            IsComplete = true;
            CompletedThisTick = true;
            HintVisible = false;
            Distance = PathLength;
            Mode = GuideMode.Done;
        }

        Vector3 PointAt(float distance)
        {
            int segment = SegmentAt(distance);
            float length = _cumulative[segment + 1] - _cumulative[segment];
            float t = length > 0f ? (distance - _cumulative[segment]) / length : 1f;
            return Vector3.Lerp(_path[segment], _path[segment + 1], Mathf.Clamp01(t));
        }

        int SegmentAt(float distance)
        {
            for (int i = 0; i < _path.Length - 2; i++)
            {
                if (distance < _cumulative[i + 1])
                {
                    return i;
                }
            }

            return _path.Length - 2;
        }

        /// <summary>Distance along the route where it first reaches <paramref name="z"/> (the route heads north).</summary>
        float DistanceAtZ(float z)
        {
            if (z <= _path[0].z)
            {
                return 0f;
            }

            for (int i = 0; i < _path.Length - 1; i++)
            {
                float from = _path[i].z;
                float to = _path[i + 1].z;
                if (z <= to && to > from)
                {
                    float t = (z - from) / (to - from);
                    return Mathf.Lerp(_cumulative[i], _cumulative[i + 1], t);
                }
            }

            return PathLength;
        }
    }
}
