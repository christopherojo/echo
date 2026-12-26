using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// What the throne and the tree would do, as shares of time: one grows and holds everybody fast, the other lets everybody go and turns
    /// green. Both stay as they have become until the choice is over.
    /// </summary>
    public readonly struct VisionBeats
    {
        /// <summary>How fast people walk about, 0 when they stand still for ever.</summary>
        public readonly float Walks;

        /// <summary>How much of them there is.</summary>
        public readonly float People;

        /// <summary>How far the roots, or the green, have come.</summary>
        public readonly float Grown;

        /// <summary>How strongly they turn into petals right now.</summary>
        public readonly float Petals;

        VisionBeats(float walks, float people, float grown, float petals)
        {
            Walks = walks;
            People = people;
            Grown = grown;
            Petals = petals;
        }

        /// <param name="time">Since the camera went there (s).</param>
        /// <param name="length">How long it looks (s).</param>
        public static VisionBeats Of(Side side, float time, float length)
        {
            if (time < 0f)
            {
                return new VisionBeats(1f, 0f, 0f, 0f);
            }

            float t = time / length, comes = Mathf.Clamp01(t / 0.15f);
            if (side == Side.HoldOn)
            {
                // The gold gets to them, and they stop where they are.
                float grown = Mathf.SmoothStep(0f, 1f, (t - 0.12f) / 0.6f);
                return new VisionBeats(1f - Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.35f), comes, grown, 0f);
            }

            float leaves = Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.5f);
            return new VisionBeats(1f, comes * (1f - leaves), Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.6f), Mathf.Sin(leaves * Mathf.PI));
        }
    }
}
