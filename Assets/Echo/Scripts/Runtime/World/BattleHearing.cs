using UnityEngine;

namespace Echo.World
{
    /// <summary>How loud a battle is from where somebody stands: nothing far off, then it grows with every step toward it.</summary>
    public static class BattleHearing
    {
        /// <summary>Metres from here to the nearest edge of the field (x, z); 0 on it.</summary>
        public static float Distance(Rect field, Vector2 at)
        {
            float x = Mathf.Max(0f, Mathf.Max(field.xMin - at.x, at.x - field.xMax));
            float z = Mathf.Max(0f, Mathf.Max(field.yMin - at.y, at.y - field.yMax));
            return Mathf.Sqrt(x * x + z * z);
        }

        /// <param name="full">So near it is at its loudest (m).</param>
        /// <param name="from">So far off there is nothing yet (m).</param>
        public static float Loudness(float distance, float full, float from)
        {
            if (distance <= full)
            {
                return 1f;
            }

            // Faint for the first half of the way: it is noticed as something far off before it is loud.
            float near = Mathf.Clamp01((from - distance) / Mathf.Max(0.01f, from - full));
            return near * near;
        }
    }
}
