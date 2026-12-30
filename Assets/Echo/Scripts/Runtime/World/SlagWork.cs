using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Which channels of the slag field are cold enough to walk on, engine-free. Each runs between two stations, and water cools it
    /// while somebody holds the valve of either; after that it stays cold for a while, glows, and melts. Until the water has its
    /// pressure a valve only spits: a channel turns hard for a moment and melts again, however long it is held. With three or four
    /// players the same is true of the two channels that meet at one station: from before, they want both their valves held at once.
    /// </summary>
    public sealed class SlagWork
    {
        readonly Vector2Int[] _channels;
        readonly float[] _left;
        readonly float[] _rest;

        /// <summary>What the last tick left solid.</summary>
        readonly bool[] _was;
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
            _rest = new float[channels.Count];
            _was = new bool[channels.Count];
            _thaw = thaw;
        }

        public int Channels => _channels.Length;

        /// <summary>How long a channel stays cold once nobody holds its valves (s).</summary>
        public float Hold { get; set; } = 2f;

        /// <summary>The water has its pressure.</summary>
        public bool Pressed { get; set; } = true;

        /// <summary>Without it: how long a channel turns hard, and how long nothing comes after that (s).</summary>
        public float Spit { get; set; } = 0.4f;
        public float SpitRest { get; set; } = 1.3f;

        /// <summary>The field's own main is open: nothing melts any more.</summary>
        public bool Sealed { get; private set; }

        /// <summary>Set by the owner, three or four play: channels that run into the same station want the valves of all their near ends together, or the one at that station.</summary>
        public bool AreArmsJoined { get; set; }

        /// <summary>Whether another channel runs into the same station as this one.</summary>
        public bool IsArm(int channel)
        {
            for (int i = 0; i < _channels.Length; i++)
            {
                if (i != channel && _channels[i].y == _channels[channel].y)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The channels that turned solid, or melted, in the last tick.</summary>
        public IReadOnlyList<int> Cooled => _cooled;
        public IReadOnlyList<int> Melted => _melted;

        public bool IsSolid(int channel) => _left[channel] > 0f;

        /// <summary>0 while it is cold, up to 1 as it melts.</summary>
        public float Glow(int channel) => !IsSolid(channel) ? 1f : _thaw <= 0f ? 0f : 1f - Mathf.Clamp01(_left[channel] / _thaw);

        public void Seal() => Sealed = true;

        /// <summary>The field's own main was opened long ago: every channel is solid already, and none of them has just become so.</summary>
        public void Finish()
        {
            Pressed = true;
            Seal();
            for (int i = 0; i < _left.Length; i++)
            {
                _left[i] = Mathf.Max(Hold, 0.01f);
                _was[i] = true;
            }
        }

        /// <summary>The pressure comes: everything turns hard once, by itself.</summary>
        public void Flush()
        {
            Pressed = true;
            for (int i = 0; i < _left.Length; i++)
            {
                _left[i] = Mathf.Max(_left[i], Hold);
            }
        }

        /// <param name="held">For each station, whether somebody is at its valve.</param>
        public void Tick(float deltaTime, IReadOnlyList<bool> held)
        {
            _cooled.Clear();
            _melted.Clear();
            for (int i = 0; i < _channels.Length; i++)
            {
                bool open = held[_channels[i].x] || held[_channels[i].y], half = AreArmsJoined && !held[_channels[i].y] && !AreArmsHeld(i, held);
                _rest[i] -= deltaTime;
                if (Sealed || open && Pressed && !half)
                {
                    _left[i] = Mathf.Max(Hold, 0.01f);
                }
                else if (open && _rest[i] <= 0f)
                {
                    _left[i] = Spit;
                    _rest[i] = Spit + SpitRest;
                }
                else
                {
                    _left[i] = Mathf.Max(0f, _left[i] - deltaTime);
                }

                if (_was[i] != IsSolid(i))
                {
                    (_was[i] ? _melted : _cooled).Add(i);
                    _was[i] = !_was[i];
                }
            }
        }

        /// <summary>The near valves of everything that runs into the station at its end.</summary>
        bool AreArmsHeld(int channel, IReadOnlyList<bool> held)
        {
            foreach (Vector2Int other in _channels)
            {
                if (other.y == _channels[channel].y && !held[other.x])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
