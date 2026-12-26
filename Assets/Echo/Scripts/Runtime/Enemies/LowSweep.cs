using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>A blade that goes round low in front of it, from one hand to the other, and hits whom it is just passing.</summary>
    public static class LowSweep
    {
        /// <summary>It starts and ends this far to the side (degrees), and is this wide in time (share of the stroke).</summary>
        const float Side = 62f, Width = 0.16f;

        /// <param name="bearing">Where somebody stands as seen from it (degrees, right is positive).</param>
        /// <param name="progress">0 to 1 through the stroke, and how much of it this tick was.</param>
        /// <param name="back">It goes from left to right.</param>
        public static bool Passes(float bearing, float progress, float tick, bool back)
        {
            float at = Mathf.InverseLerp(back ? -Side : Side, back ? Side : -Side, bearing);
            return Mathf.Abs(bearing) <= Side + 14f && at <= progress + Width && at >= progress - tick - Width;
        }
    }
}
