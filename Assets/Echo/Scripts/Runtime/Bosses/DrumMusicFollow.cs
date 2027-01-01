using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What the music has to do now.</summary>
    public enum DrumMusicTurn
    {
        GoesOn,

        /// <summary>Another march, or the same one from another place, from now on.</summary>
        Begins,

        /// <summary>She has lost the beat: it breaks off.</summary>
        Breaks,

        /// <summary>The fight is over without an end: it goes away.</summary>
        Fades,

        /// <summary>She is beaten.</summary>
        LastChord,
    }

    /// <summary>
    /// Keeps the Drum Captain's march on her beat. For each part of the fight there is a circle of sixteen bars, made for exactly that beat
    /// (Art/Audio/Claude/make_drum.py), in sections of four. It comes in on the beat before her first stroke, breaks off when she loses the
    /// beat, and goes on from the next section when she has found it. Engine-free apart from the numbers it uses; <see cref="DrumMusic"/> plays it.
    /// </summary>
    public sealed class DrumMusicFollow
    {
        public const int Beats = 64, Section = 16;

        /// <summary>So many beats before her first stroke the marching drum leads in.</summary>
        public const double LeadsIn = 1d;

        /// <summary>Further off than this it is taken up anew in the right place, nearer than this it is right (s).</summary>
        public const float TooFar = 0.085f, NearEnough = 0.015f;

        // Between the two it runs a little faster or slower, by no more than an ear takes for the same pitch; and how long it looks before it believes it (s).
        const float MostNudge = 0.006f, NudgeWhole = 0.03f, Looks = 0.5f;

        readonly int[] _next;
        double _first, _was;
        float _off;
        bool _fought;

        /// <param name="parts">How many parts the fight has, each with a march of its own.</param>
        public DrumMusicFollow(int parts) => _next = new int[parts];

        /// <summary>The march that plays, -1 for none.</summary>
        public int Part { get; private set; } = -1;

        /// <summary>Where in the circle it has to be at this moment of her clock (beats, 0 to 64).</summary>
        public double At(double beats) => Mod(_first + beats, Beats);

        public DrumMusicTurn Tick(DrumPhase phase, int stage, bool runs, double beats)
        {
            bool plays = runs && beats >= -LeadsIn && (phase == DrumPhase.Marching || phase == DrumPhase.Moving);
            if (!plays)
            {
                return Ends(phase);
            }

            int part = Mathf.Clamp(stage, 0, _next.Length - 1);
            bool anew = part != Part || beats < _was - 0.5d;
            if (anew)
            {
                Leave();
                Part = part;
                _first = _next[part] * Section;
                _off = 0f;
                _fought = true;
            }

            _was = beats;
            return anew ? DrumMusicTurn.Begins : DrumMusicTurn.GoesOn;
        }

        DrumMusicTurn Ends(DrumPhase phase)
        {
            bool played = Part >= 0;
            Leave();
            switch (phase)
            {
                case DrumPhase.Beaten:
                    bool fought = _fought;
                    _fought = false;
                    return fought ? DrumMusicTurn.LastChord : DrumMusicTurn.GoesOn;
                case DrumPhase.Waiting:
                case DrumPhase.Halting:
                    _fought = false;
                    Array.Clear(_next, 0, _next.Length);
                    return played ? DrumMusicTurn.Fades : DrumMusicTurn.GoesOn;
                default:
                    return played ? DrumMusicTurn.Breaks : DrumMusicTurn.GoesOn;
            }
        }

        /// <summary>The next time this part's march goes on with the section after the one it had reached.</summary>
        void Leave()
        {
            if (Part >= 0 && _was >= 0d)
            {
                _next[Part] = ((int)(At(_was) / Section) + 1) % (Beats / Section);
            }

            Part = -1;
        }

        /// <summary>How much faster it has to run to stay with her (times).</summary>
        /// <param name="wanted">Where it should be, and <paramref name="heard"/> where it is (s from its start); <paramref name="length"/>: the whole circle.</param>
        /// <param name="tooFar">It has to be taken up anew.</param>
        public float Steer(double wanted, double heard, double length, float deltaTime, out bool tooFar)
        {
            float off = (float)(Mod(wanted - heard + length * 0.5d, length) - length * 0.5d);
            _off = Mathf.Lerp(_off, off, 1f - Mathf.Exp(-deltaTime / Looks));
            tooFar = Mathf.Abs(_off) > TooFar;
            if (tooFar)
            {
                _off = 0f;
                return 1f;
            }

            return 1f + Mathf.Sign(_off) * MostNudge * Mathf.Clamp01((Mathf.Abs(_off) - NearEnough) / NudgeWhole);
        }

        static double Mod(double value, double by) => value - Math.Floor(value / by) * by;
    }
}
