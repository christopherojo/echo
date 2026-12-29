using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// A drum's time. A bar has four beats; which of them are struck, and what is struck between them, is its pattern. It only ever runs or
    /// is silent: nothing makes it wait, so whoever has it in their feet can trust it. Engine-free apart from the numbers it uses.
    /// </summary>
    public sealed class BeatClock
    {
        public const int BeatsInBar = 4;

        // Two moments nearer together than this are one (beats): 0.1 + 0.2 isn't 0.3.
        const double Hair = 0.0001;

        static readonly float[] Even = { 0f, 1f, 2f, 3f };
        readonly List<double> _struck = new List<double>();
        float[] _pattern = Even;

        /// <summary>How long a beat is (s).</summary>
        public float BeatLength { get; private set; } = 1f;

        public bool Runs { get; private set; }

        /// <summary>Beats since its first one, which is 0. Before it, it counts up to it from below, and nothing is struck.</summary>
        public double Beats { get; private set; }

        /// <summary>The strokes that fell in the last tick (beats).</summary>
        public IReadOnlyList<double> Struck => _struck;
        public IReadOnlyList<float> Pattern => _pattern;

        /// <summary>How far into the beat it is (0 to 1).</summary>
        public float InBeat => (float)(Beats - System.Math.Floor(Beats));

        /// <param name="pattern">Where in the bar the drum is struck (0 to just under 4), in order. It begins on 0.</param>
        /// <param name="from">Where to start: -2 leaves two silent beats before the first stroke.</param>
        public void Start(float[] pattern, float beatLength, double from = 0d)
        {
            _pattern = pattern != null && pattern.Length > 0 ? pattern : Even;
            BeatLength = Mathf.Max(0.1f, beatLength);
            // A hair before, so that a stroke right at the start is one that falls in the first tick.
            Beats = from - Hair;
            Runs = true;
            _struck.Clear();
        }

        public void Stop()
        {
            Runs = false;
            _struck.Clear();
        }

        public void Tick(float deltaTime)
        {
            _struck.Clear();
            if (!Runs)
            {
                return;
            }

            double before = Beats;
            Beats += deltaTime / BeatLength;
            for (double at = StrokeAfter(before); at <= Beats; at = StrokeAfter(at))
            {
                _struck.Add(at);
            }
        }

        /// <summary>The first stroke after this moment (beats).</summary>
        public double StrokeAfter(double beat)
        {
            int bar = Mathf.Max(0, (int)System.Math.Floor(beat / BeatsInBar));
            while (true)
            {
                foreach (float one in _pattern)
                {
                    double at = bar * BeatsInBar + one;
                    if (at > beat + Hair * 0.5)
                    {
                        return at;
                    }
                }

                bar++;
            }
        }

        /// <summary>The last stroke up to this moment (beats), or far below 0 when there has been none.</summary>
        public double StrokeBefore(double beat)
        {
            for (int bar = (int)System.Math.Floor(beat / BeatsInBar); bar >= 0; bar--)
            {
                for (int i = _pattern.Length - 1; i >= 0; i--)
                {
                    double at = bar * BeatsInBar + _pattern[i];
                    if (at <= beat + Hair)
                    {
                        return at;
                    }
                }
            }

            return double.NegativeInfinity;
        }

        /// <summary>The drum is struck at this moment (beats).</summary>
        public bool IsStroke(double beat) => beat > -Hair && System.Math.Abs(StrokeBefore(beat + Hair) - beat) < Hair * 3;

        /// <summary>How long from now until this moment (s); below 0 when it is over.</summary>
        public float Until(double beat) => (float)((beat - Beats) * BeatLength);

        /// <summary>A stroke falls, has just fallen or is just about to, within this long (s).</summary>
        public bool IsTight(float within)
        {
            if (!Runs)
            {
                return false;
            }

            return Until(StrokeAfter(Beats)) <= within || -Until(StrokeBefore(Beats)) <= within;
        }
    }
}
