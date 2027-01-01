using System;

namespace Echo.Mile
{
    /// <summary>
    /// The quick beat of a race: one voice from the start and one more for each medal whose pace the fastest keeps. All of them run together
    /// all the time (<see cref="CourseMusic"/>); this says how loud each is. A voice comes and goes only with a new bar.
    /// </summary>
    public sealed class CourseBeat
    {
        public const int Voices = 4;

        /// <summary>In one round of the loops.</summary>
        public const int Bars = 8;

        // How long a voice takes to come in and to leave, and all of them once the race is over (s).
        const float ComesIn = 0.08f, Leaves = 0.4f, Ends = 1.1f;

        /// <summary>It comes in so much before its bar, to be there on the first stroke (share of a bar).</summary>
        const float Early = 0.06f;

        readonly float[] _loud = new float[Voices];
        int _voices = 1;
        int _bar = -1;
        bool _runs;

        /// <summary>No race, and nothing left of the last one.</summary>
        public bool IsSilent => !_runs && Array.TrueForAll(_loud, loud => loud <= 0f);

        /// <summary>How loud this voice is, 0 to 1.</summary>
        public float Of(int voice) => _loud[voice];

        public void Begin()
        {
            _runs = true;
            _voices = 1;
            _bar = -1;
        }

        public void End() => _runs = false;

        /// <param name="round">Where the loops are, 0 to 1.</param>
        /// <param name="voices">How many it should have, 1 to 4.</param>
        public void Tick(float deltaTime, float round, int voices)
        {
            int bar = (int)(round * Bars + Early) % Bars;
            if (bar != _bar)
            {
                // A race begins somewhere in a bar, and always with one voice.
                _voices = _bar < 0 ? 1 : Math.Clamp(voices, 1, Voices);
                _bar = bar;
            }

            for (int i = 0; i < Voices; i++)
            {
                _loud[i] = _runs && i < _voices
                    ? Math.Min(1f, _loud[i] + deltaTime / ComesIn)
                    : Math.Max(0f, _loud[i] - deltaTime / (_runs ? Leaves : Ends));
            }
        }
    }
}
