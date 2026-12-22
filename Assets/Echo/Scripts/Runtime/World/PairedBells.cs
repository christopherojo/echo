using System;

namespace Echo.World
{
    /// <summary>
    /// Two bells that open a lock when both are sounding at once. Each strike sounds its bell for a short while; a bell that
    /// falls silent alone is a miss, and nothing else is lost. Plain logic; <see cref="TideLock"/> shows it.
    /// </summary>
    public sealed class PairedBells
    {
        public const int Count = 2;

        readonly float _ringTime;
        readonly float[] _left = new float[Count];

        /// <param name="ringTime">How long a struck bell sounds (s).</param>
        public PairedBells(float ringTime)
        {
            _ringTime = ringTime;
        }

        /// <summary>Both have sounded together. Stays true.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>How often a bell has fallen silent without the other.</summary>
        public int Misses { get; private set; }

        /// <summary>How much of a bell's ring is left (1 just struck, 0 silent). Both stay at 1 once open.</summary>
        public float Sounding(int bell) => IsOpen ? 1f : _ringTime > 0f ? _left[bell] / _ringTime : 0f;

        /// <summary>A bell is struck; striking it again starts its ring over. True if this opened the lock.</summary>
        public bool Strike(int bell)
        {
            if (IsOpen)
            {
                return false;
            }

            _left[bell] = _ringTime;
            IsOpen = _left[1 - bell] > 0f;
            return IsOpen;
        }

        public void Tick(float deltaTime)
        {
            if (IsOpen)
            {
                return;
            }

            for (int i = 0; i < Count; i++)
            {
                if (_left[i] <= 0f)
                {
                    continue;
                }

                _left[i] = Math.Max(0f, _left[i] - deltaTime);
                if (_left[i] <= 0f)
                {
                    Misses++;
                }
            }
        }
    }
}
