using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Which channels of the slag field are cold enough to walk on, engine-free. Each runs between two stations, and water cools it
    /// while somebody holds the valve of either; after that it stays cold for a while, glows, and melts.
    /// </summary>
    public sealed class SlagWork
    {
        readonly Vector2Int[] _channels;
        readonly float[] _left;
        readonly float _thaw;
        readonly List<int> _cooled = new List<int>();
        readonly List<int> _melted = new List<int>();

        /// <param name="channels">The two stations each one joins.</param>
        /// <param name="thaw">The last seconds of the cold, in which a channel glows.</param>
        public SlagWork(IReadOnlyList<Vector2Int> channels, float thaw)
        {
            _channels = new Vector2Int[channels.Count];
            for (int i = 0; i < channels.Count; i++)
            {
                _channels[i] = channels[i];
            }

            _left = new float[channels.Count];
            _thaw = thaw;
        }

        public int Channels => _channels.Length;

        /// <summary>How long a channel stays cold once nobody holds its valves (s).</summary>
        public float Hold { get; set; } = 2f;

        /// <summary>The field's own main is open: nothing melts any more.</summary>
        public bool Sealed { get; private set; }

        /// <summary>The channels that turned solid, or melted, in the last tick.</summary>
        public IReadOnlyList<int> Cooled => _cooled;
        public IReadOnlyList<int> Melted => _melted;

        public bool IsSolid(int channel) => _left[channel] > 0f;

        /// <summary>0 while it is cold, up to 1 as it melts.</summary>
        public float Glow(int channel) => !IsSolid(channel) ? 1f : _thaw <= 0f ? 0f : 1f - Mathf.Clamp01(_left[channel] / _thaw);

        public void Seal() => Sealed = true;

        /// <param name="held">For each station, whether somebody is at its valve.</param>
        public void Tick(float deltaTime, IReadOnlyList<bool> held)
        {
            _cooled.Clear();
            _melted.Clear();
            for (int i = 0; i < _channels.Length; i++)
            {
                bool was = IsSolid(i);
                _left[i] = Sealed || held[_channels[i].x] || held[_channels[i].y] ? Mathf.Max(Hold, 0.01f) : Mathf.Max(0f, _left[i] - deltaTime);
                if (was != IsSolid(i))
                {
                    (was ? _melted : _cooled).Add(i);
                }
            }
        }
    }
}
