using System;
using System.Collections.Generic;

namespace Echo.Tutorial
{
    /// <summary>
    /// The gate with two eyes. One disc answers only a repeated blow, the other only a living one; whoever makes both ring at
    /// once, with their own echo and their own blade, has done their part. It opens when every player has.
    /// </summary>
    public sealed class EchoGateState
    {
        /// <summary>The first disc, under a diamond: only an echo's blow rings it.</summary>
        public const int Echoed = 0;

        /// <summary>The other, under a sword: only a living blade rings it.</summary>
        public const int Living = 1;

        readonly float _window;
        readonly PupilParts _parts = new PupilParts();

        /// <summary>How long each disc still rings from each player's blow (s); <see cref="PupilParts.Nobody"/> for one of nobody's.</summary>
        readonly Dictionary<int, float[]> _left = new Dictionary<int, float[]>();

        /// <param name="window">How long a disc goes on ringing (s).</param>
        public EchoGateState(float window)
        {
            _window = Math.Max(0.05f, window);
        }

        public bool IsOpen { get; private set; }

        public int Pupils => _parts.Pupils;

        /// <summary>How many players are through with it.</summary>
        public int Done => _parts.Sum;

        public bool HasDone(int player) => IsOpen || _parts.Of(player) > 0;

        /// <summary>How much of its ringing a disc has left, 1 to 0; it stays 1 once the gate is open.</summary>
        public float Ringing(int disc)
        {
            float most = IsOpen ? _window : 0f;
            foreach (float[] left in _left.Values)
            {
                most = Math.Max(most, left[disc]);
            }

            return most / _window;
        }

        /// <summary>The same, of this player's blow alone.</summary>
        public float Ringing(int disc, int player) => IsOpen ? 1f : _left.TryGetValue(player, out float[] left) ? left[disc] / _window : 0f;

        /// <summary>Who plays now. True when the only one who still owed something has left, and it opens.</summary>
        public bool SetPupils(IReadOnlyList<int> players)
        {
            if (IsOpen || !_parts.SetPupils(players) || _parts.Sum == 0 || !_parts.AllAt(1))
            {
                return false;
            }

            IsOpen = true;
            return true;
        }

        /// <summary>It was opened long ago.</summary>
        public void Finish() => IsOpen = true;

        /// <summary>True when the disc took the blow.</summary>
        public bool Strike(int disc, bool byEcho, int player = PupilParts.Nobody)
        {
            if (IsOpen || !Takes(disc, byEcho))
            {
                return false;
            }

            if (!_left.TryGetValue(player, out float[] left))
            {
                _left.Add(player, left = new float[2]);
            }

            left[disc] = _window;
            if (left[Echoed] > 0f && left[Living] > 0f)
            {
                _parts.Add(player, 1);
                IsOpen = _parts.AllAt(1);
            }

            return true;
        }

        public static bool Takes(int disc, bool byEcho) => byEcho == (disc == Echoed);

        public void Tick(float deltaTime)
        {
            foreach (float[] left in _left.Values)
            {
                for (int i = 0; i < left.Length; i++)
                {
                    left[i] = Math.Max(0f, left[i] - deltaTime);
                }
            }
        }
    }
}
