using System;

namespace Echo.World
{
    /// <summary>
    /// What two bells must sound like for their gate to open. For one player both have to sound at once, whoever struck them.
    /// For two each bell has to sound twice at once, from a blade and from an echo: four voices, so both players need their
    /// echo in time with the other's. Every blow sounds its own voice for a short while; one that dies away is a miss, and
    /// costs nothing else. Plain logic; <see cref="TideLock"/> shows it.
    /// </summary>
    public sealed class BellVoices
    {
        public const int Bells = 2;

        readonly float _ringTime;
        readonly float _ringTimeTogether;

        /// <summary>What is left of each voice (s): both bells struck by a blade, then both by an echo.</summary>
        readonly float[] _left = new float[Bells * 2];
        bool _together;

        /// <param name="ringTime">How long a voice sounds for one player (s).</param>
        /// <param name="ringTimeTogether">The same for two (s).</param>
        public BellVoices(float ringTime, float ringTimeTogether)
        {
            _ringTime = ringTime;
            _ringTimeTogether = ringTimeTogether;
        }

        /// <summary>Two play. Changing it silences the bells: a try belongs to those who began it.</summary>
        public bool Together
        {
            get => _together;
            set
            {
                if (_together == value)
                {
                    return;
                }

                _together = value;
                if (!IsOpen)
                {
                    Array.Clear(_left, 0, _left.Length);
                }
            }
        }

        /// <summary>All have sounded together. Stays true.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>How often a voice has died away in vain.</summary>
        public int Misses { get; private set; }

        /// <summary>Voices needed.</summary>
        public int Needed => _together ? Bells * 2 : Bells;

        /// <summary>Voices that sound now.</summary>
        public int Lit
        {
            get
            {
                if (IsOpen)
                {
                    return Needed;
                }

                int lit = 0;
                foreach (float left in _left)
                {
                    lit += left > 0f ? 1 : 0;
                }

                return lit;
            }
        }

        /// <summary>How near they are to opening the gate (0 to 1).</summary>
        public float Share => (float)Lit / Needed;

        /// <summary>How much of a voice is left (1 just struck, 0 silent). All stay at 1 once open.</summary>
        /// <param name="echo">The one an echo strikes; there is none for a single player, whose echo sounds the same as they do.</param>
        public float Sounding(int bell, bool echo = false)
        {
            if (echo && !_together)
            {
                return 0f;
            }

            float ring = _together ? _ringTimeTogether : _ringTime;
            return IsOpen ? 1f : ring > 0f ? _left[Voice(bell, echo)] / ring : 0f;
        }

        /// <summary>A bell is struck; the same voice again starts over. True if this opened the gate.</summary>
        public bool Strike(int bell, bool echo)
        {
            if (IsOpen)
            {
                return false;
            }

            _left[Voice(bell, echo)] = _together ? _ringTimeTogether : _ringTime;
            IsOpen = Lit >= Needed;
            return IsOpen;
        }

        /// <summary>They sounded together long ago.</summary>
        public void Finish() => IsOpen = true;

        public void Tick(float deltaTime)
        {
            if (IsOpen)
            {
                return;
            }

            for (int i = 0; i < _left.Length; i++)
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

        int Voice(int bell, bool echo) => _together && echo ? Bells + bell : bell;
    }
}
