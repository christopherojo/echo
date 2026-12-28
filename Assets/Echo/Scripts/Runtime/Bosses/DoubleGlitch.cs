using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The world remembers the double only in pieces: while it stands open its picture tears (N347), engine-free. Slices of it are missing
    /// and stand beside it, it jumps a little, and for a moment it falls back into something it did before. Between two such moments one
    /// sees it whole.
    /// </summary>
    public sealed class DoubleGlitch
    {
        /// <summary>How long one picture lasts (s), and a short one that is nearly all torn.</summary>
        const float Least = 0.05f, Most = 0.17f, Burst = 0.05f;

        /// <summary>So quickly it begins and ends (s).</summary>
        const float Begins = 0.08f;

        readonly System.Random _random;
        readonly int _poses;
        float _left;

        /// <param name="poses">How many moments of before there are to fall back into.</param>
        public DoubleGlitch(int poses, int seed = 11)
        {
            _poses = poses;
            _random = new System.Random(seed);
        }

        /// <summary>0: it is whole. 1: at its worst.</summary>
        public float Amount { get; private set; }

        /// <summary>The share of its slices that stand beside it now.</summary>
        public float Torn { get; private set; }

        /// <summary>Which slices those are: another number, other slices.</summary>
        public float Seed { get; private set; }

        /// <summary>How far they stand beside it (m), to the right of whoever looks; and how far all of it has jumped.</summary>
        public float Aside { get; private set; }
        public float Jump { get; private set; }

        /// <summary>The moment of before it falls back into, or -1.</summary>
        public int Pose { get; private set; } = -1;

        public void Tick(float dt, bool on)
        {
            Amount = Mathf.MoveTowards(Amount, on ? 1f : 0f, dt / Begins);
            if (!on || _poses == 0)
            {
                Torn = Aside = Jump = 0f;
                Pose = -1;
                _left = 0f;
                return;
            }

            _left -= dt;
            if (_left > 0f)
            {
                return;
            }

            float kind = Next();
            Seed = Mathf.Floor(Next() * 997f) + 1f;
            float side = Next() < 0.5f ? -1f : 1f;
            if (kind < 0.24f)
            {
                // Whole for a moment, or nobody could tell what it is.
                (Torn, Aside, Jump, Pose) = (0f, 0f, 0f, -1);
                _left = Mathf.Lerp(Least, Most, Next());
            }
            else if (kind < 0.36f)
            {
                (Torn, Aside, Jump, Pose) = (0.8f, side * Mathf.Lerp(0.25f, 0.45f, Next()), 0f, -1);
                _left = Burst;
            }
            else
            {
                Torn = Mathf.Lerp(0.2f, 0.45f, Next());
                Aside = side * Mathf.Lerp(0.1f, 0.32f, Next());
                Jump = Next() < 0.4f ? -side * Mathf.Lerp(0.05f, 0.14f, Next()) : 0f;
                Pose = Next() < 0.4f ? _random.Next(_poses) : -1;
                _left = Mathf.Lerp(Least, Most, Next());
            }
        }

        float Next() => (float)_random.NextDouble();
    }
}
