using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// What one sees before the throne and before the tree, as shares of time. It is what the king would show them, and what nobody knows: before
    /// the throne a golden ring round the land, and the friend they have lost. Before the tree only the crown in dark earth. What really comes of
    /// it nothing tells beforehand. Both stay as they have become until the choice is over.
    /// </summary>
    public readonly struct VisionBeats
    {
        /// <summary>How much of it there is at all.</summary>
        public readonly float There;

        /// <summary>The throne: how far the ring has grown out over the land, and how much there is of the friend.</summary>
        public readonly float Ring;
        public readonly float Friend;

        /// <summary>How far he has turned round to them, and how far he holds out his kite.</summary>
        public readonly float Turned;
        public readonly float Offers;

        /// <summary>The tree: how deep the crown is in the earth, and what is left of the light round it.</summary>
        public readonly float Sunk;
        public readonly float Light;

        VisionBeats(float there, float ring = 0f, float friend = 0f, float turned = 0f, float offers = 0f, float sunk = 0f, float light = 0f)
        {
            There = there;
            Ring = ring;
            Friend = friend;
            Turned = turned;
            Offers = offers;
            Sunk = sunk;
            Light = light;
        }

        /// <param name="time">Since the camera went there (s).</param>
        /// <param name="length">How long it looks (s).</param>
        public static VisionBeats Of(Side side, float time, float length)
        {
            if (time < 0f)
            {
                return new VisionBeats(0f);
            }

            float t = time / length, there = Mathf.Clamp01(t / 0.12f);
            return side == Side.HoldOn
                ? new VisionBeats(there, ring: Part(t, 0.08f, 0.5f), friend: Part(t, 0.26f, 0.2f), turned: Part(t, 0.42f, 0.26f), offers: Part(t, 0.7f, 0.3f))
                : new VisionBeats(there, sunk: Part(t, 0.26f, 0.46f), light: there * (1f - Part(t, 0.42f, 0.4f)));
        }

        static float Part(float t, float from, float takes) => Mathf.SmoothStep(0f, 1f, (t - from) / takes);
    }
}
