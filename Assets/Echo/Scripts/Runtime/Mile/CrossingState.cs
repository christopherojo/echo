using System;

namespace Echo.Mile
{
    /// <summary>
    /// A way that everybody has to manage by themselves, but nobody is left behind at: alone once, with a partner each of the first two.
    /// Whoever can't is waited for only so long, and then the way opens all the same.
    /// </summary>
    public sealed class CrossingState
    {
        const int Most = 2;

        readonly float _patience;
        int _crossed;
        float _since;

        /// <param name="patience">So long after the first is over it opens in any case (s).</param>
        public CrossingState(float patience)
        {
            _patience = Math.Max(0f, patience);
        }

        public bool IsOpen { get; private set; }

        /// <summary>How many have come over by themselves.</summary>
        public int Crossed { get; private set; }

        /// <summary>This player stands beyond it.</summary>
        public void Cross(int player)
        {
            int bit = 1 << player;
            if (player >= 0 && (_crossed & bit) == 0)
            {
                _crossed |= bit;
                Crossed++;
            }
        }

        /// <param name="playing">How many play at the moment.</param>
        /// <returns>True at the moment it opens.</returns>
        public bool Tick(float deltaTime, int playing)
        {
            if (IsOpen || Crossed == 0)
            {
                return false;
            }

            _since += deltaTime;
            return (Crossed >= Math.Min(Most, Math.Max(1, playing)) || _since >= _patience) && Open();
        }

        public bool Open()
        {
            bool opens = !IsOpen;
            IsOpen = true;
            return opens;
        }
    }
}
