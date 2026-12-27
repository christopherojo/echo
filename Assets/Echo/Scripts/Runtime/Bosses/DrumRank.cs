using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// A row of the Drum Captain's lost company on its way across the ground: one step a beat, and between two steps it stands. One blow
    /// breaks one of them. They stay in line and never turn after anybody.
    /// </summary>
    public sealed class DrumRank
    {
        readonly bool[] _broken;
        internal readonly HashSet<int> Struck = new HashSet<int>();

        /// <param name="from">The middle of the row where it stands up.</param>
        /// <param name="way">Where it marches.</param>
        /// <param name="length">How far (m).</param>
        /// <param name="first">The beat of its first step.</param>
        public DrumRank(Vector2 from, Vector2 way, float length, double first, int size, float spacing)
        {
            From = from;
            Way = way.normalized;
            Length = length;
            First = first;
            Spacing = spacing;
            _broken = new bool[size];
        }

        public Vector2 From { get; }
        public Vector2 Way { get; }
        public float Length { get; }
        public double First { get; }
        public float Spacing { get; }
        public int Count => _broken.Length;

        /// <summary>How far it has come (m).</summary>
        public float Gone { get; private set; }

        /// <summary>Between two beats it stands, and hurts nobody.</summary>
        public bool Steps { get; private set; }

        /// <summary>It has come to the other side.</summary>
        public bool IsOver => Gone >= Length - 0.01f;

        public bool Stands(int index) => !_broken[index];

        public bool AnyStands
        {
            get
            {
                foreach (bool broken in _broken)
                {
                    if (!broken)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public Vector2 At(int index) => From + Way * Gone + new Vector2(Way.y, -Way.x) * ((index - (Count - 1) * 0.5f) * Spacing);

        internal bool Break(int index)
        {
            if (_broken[index])
            {
                return false;
            }

            _broken[index] = true;
            return true;
        }

        /// <param name="stands">The share of a beat in which nobody moves.</param>
        internal void March(double beats, float stride, float stands)
        {
            double since = beats - First;
            if (since <= 0d)
            {
                return;
            }

            double whole = System.Math.Floor(since);
            float step = Mathf.Clamp01(((float)(since - whole) - stands) / (1f - stands));
            Steps = step > 0f && step < 1f && !IsOver;
            Gone = Mathf.Min(Length, ((float)whole + Mathf.SmoothStep(0f, 1f, step)) * stride);
        }
    }
}
