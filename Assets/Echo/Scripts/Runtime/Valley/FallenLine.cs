using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// The shape of the washing line without its pole, along its own x, in heights below its two nails (m, negative): from the one nail
    /// down to the hand that won't let go of it, from there into the grass, and up again to the other nail.
    /// </summary>
    public sealed class FallenLine
    {
        /// <summary>The nails are this far from the middle, and whole it hangs this much in the middle (LV_Cloths).</summary>
        public const float Half = 10f, Sag = 0.8f;

        /// <summary>From her hand it reaches the ground after this much (m); it leaves it again this far from the middle.</summary>
        const float Falls = 3.4f, Rises = 4.4f;

        readonly float _hand, _held, _ground;

        /// <param name="hand">Where along it she holds it.</param>
        /// <param name="held">How high her hand is.</param>
        /// <param name="ground">How high the ground is under its middle.</param>
        public FallenLine(float hand, float held, float ground)
        {
            _hand = hand;
            _held = held;
            _ground = ground;
        }

        public static float Whole(float x)
        {
            float t = Mathf.Clamp01((x + Half) / (2f * Half));
            return -Sag * 4f * t * (1f - t);
        }

        public float At(float x)
        {
            if (x <= _hand)
            {
                float s = Mathf.Clamp01((x + Half) / (_hand + Half));
                return _held * s - 0.3f * 4f * s * (1f - s);
            }

            if (x <= Rises)
            {
                float left = 1f - Mathf.Clamp01((x - _hand) / Falls);
                return Mathf.Lerp(_ground, _held, left * left);
            }

            float up = Mathf.Clamp01((x - Rises) / (Half - Rises));
            return _ground * (1f - up * up);
        }

        /// <summary>Where a point of the washing is. What would be under the ground lies on it, spread toward the camera.</summary>
        /// <param name="point">Where it is on the whole line.</param>
        /// <param name="broken">1: it lies there. 0: the line is whole.</param>
        /// <param name="ground">How high the ground is here.</param>
        public Vector3 Hang(Vector3 point, float broken, float ground)
        {
            float whole = Whole(point.x), below = whole - point.y;
            float y = Mathf.Lerp(whole, At(point.x), broken) - below, low = ground + 0.03f;
            if (y >= low || broken <= 0f)
            {
                return new Vector3(point.x, y, point.z);
            }

            float lies = low - y;
            return new Vector3(point.x, low + 0.06f * Mathf.Min(1f, lies * 3f) * Mathf.Abs(Mathf.Sin(point.x * 5f + lies * 8f)), point.z - lies * 0.94f);
        }
    }
}
