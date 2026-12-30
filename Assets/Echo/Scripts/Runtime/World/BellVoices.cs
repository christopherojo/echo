using System;

namespace Echo.World
{
    /// <summary>
    /// What bells must sound like for their gate to open. For one player both have to sound at once, whoever struck them.
    /// For two each bell has to sound twice at once, from a blade and from an echo: four voices, so both players need their
    /// echo in time with the other's. From three on there is a bell for each of them, and it answers to nobody else: a blade
    /// and an echo at each, all at once, so that nobody can stand by. Every blow sounds its own voice for a short while; one
    /// that dies away is a miss, and costs nothing else. Plain logic; <see cref="TideLock"/> shows it.
    /// </summary>
    public sealed class BellVoices
    {
        /// <summary>For one player and for two.</summary>
        public const int Bells = 2;

        /// <summary>One for each of four.</summary>
        public const int MostBells = 4;

        /// <summary>Nobody in particular struck.</summary>
        public const int Anybody = -1;

        readonly float _ringTime;
        readonly float _ringTimeTogether;
        readonly float _ringTimeMany;

        /// <summary>What is left of each voice (s): the bells struck by a blade, then the same by an echo.</summary>
        readonly float[] _left = new float[MostBells * 2];
        int _players = 1;

        /// <param name="ringTime">How long a voice sounds for one player (s).</param>
        /// <param name="ringTimeTogether">The same for two (s).</param>
        /// <param name="ringTimeMany">The same for three and four (s); without it, as long as for two.</param>
        public BellVoices(float ringTime, float ringTimeTogether, float ringTimeMany = 0f)
        {
            _ringTime = ringTime;
            _ringTimeTogether = ringTimeTogether;
            _ringTimeMany = ringTimeMany > 0f ? ringTimeMany : ringTimeTogether;
        }

        /// <summary>How many play. Changing it silences the bells: a try belongs to those who began it.</summary>
        public int Players
        {
            get => _players;
            set
            {
                int players = Math.Max(1, Math.Min(MostBells, value));
                if (_players == players)
                {
                    return;
                }

                _players = players;
                if (!IsOpen)
                {
                    Array.Clear(_left, 0, _left.Length);
                }
            }
        }

        /// <summary>Two play, or more.</summary>
        public bool Together
        {
            get => _players > 1;
            set => Players = value ? Math.Max(2, _players) : 1;
        }

        /// <summary>Each has a bell of their own.</summary>
        public bool HasOwners => _players > Bells;

        /// <summary>How many bells hang there for them.</summary>
        public int Hanging => HasOwners ? _players : Bells;

        /// <summary>All have sounded together. Stays true.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>How often a voice has died away in vain.</summary>
        public int Misses { get; private set; }

        /// <summary>Voices needed.</summary>
        public int Needed => Together ? Hanging * 2 : Hanging;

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

        float Ring => HasOwners ? _ringTimeMany : Together ? _ringTimeTogether : _ringTime;

        /// <summary>How much of a voice is left (1 just struck, 0 silent). All stay at 1 once open.</summary>
        /// <param name="echo">The one an echo strikes; there is none for a single player, whose echo sounds the same as they do.</param>
        public float Sounding(int bell, bool echo = false)
        {
            if (bell >= Hanging || echo && !Together)
            {
                return 0f;
            }

            return IsOpen ? 1f : Ring > 0f ? _left[Voice(bell, echo)] / Ring : 0f;
        }

        /// <summary>This bell answers to this one of them, or to their echo.</summary>
        public bool AnswersTo(int bell, int by) => !HasOwners || by == bell;

        /// <summary>A bell is struck; the same voice again starts over. True if this opened the gate.</summary>
        /// <param name="by">Who struck it, or whose echo: the first of them has the first bell.</param>
        public bool Strike(int bell, bool echo, int by = Anybody)
        {
            if (IsOpen || bell < 0 || bell >= Hanging || !AnswersTo(bell, by))
            {
                return false;
            }

            _left[Voice(bell, echo)] = Ring;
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

        int Voice(int bell, bool echo) => Together && echo ? MostBells + bell : bell;
    }
}
