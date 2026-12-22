using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>How the shooter's star looks at one moment.</summary>
    public readonly struct StarPose
    {
        /// <summary>0 to 1 of the star's full size.</summary>
        public readonly float Size;

        /// <summary>Degrees.</summary>
        public readonly float Spin;

        public readonly float Alpha;

        public StarPose(float size, float spin, float alpha)
        {
            Size = size;
            Spin = spin;
            Alpha = alpha;
        }
    }

    /// <summary>
    /// The laser's tell, engine-free: a small star glints and slowly turns, draws in for a moment, then spins up to full
    /// size just before the shot and collapses after it.
    /// </summary>
    public static class LaserTell
    {
        const float GlintSize = 0.32f;
        const float GlintTurn = 40f;
        const float FlareTurn = 270f;
        const float SpringTime = 0.35f;

        /// <param name="timeToShot">Seconds until it fires; negative after.</param>
        public static StarPose At(float timeToShot, RangedEnemyConfig config)
        {
            float glint = Mathf.Max(0.01f, config.GlintTime);
            float flare = Mathf.Max(0.01f, config.FlareTime);
            if (timeToShot > glint + flare)
            {
                return default;
            }

            if (timeToShot > flare)
            {
                float t = 1f - (timeToShot - flare) / glint;
                float appear = Overshoot(Mathf.Clamp01(t / 0.24f));
                float twinkle = 1f + 0.22f * Mathf.Sin(t * Mathf.PI * 6f);
                float gather = 1f - 0.6f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.78f) / 0.22f));
                return new StarPose(GlintSize * appear * twinkle * gather, GlintTurn * t, 1f);
            }

            if (timeToShot > 0f)
            {
                float t = 1f - timeToShot / flare;
                float open = 1f - Mathf.Pow(1f - t, 3f);
                return new StarPose(Mathf.Lerp(GlintSize * 0.4f, 1f, open), GlintTurn + FlareTurn * open, 1f);
            }

            float after = Mathf.Clamp01(-timeToShot / Mathf.Max(0.01f, config.LaserActiveTime + config.LaserFadeTime));
            float left = (1f - after) * (1f - after);
            return new StarPose(left, GlintTurn + FlareTurn + 90f * after, left > 0.001f ? 1f : 0f);
        }

        /// <summary>The body's size: swells while it aims, squeezes with the shot, then springs back. 1 is its own size.</summary>
        public static float Swell(float timeToShot, RangedEnemyConfig config)
        {
            if (timeToShot > 0f)
            {
                float t = 1f - Mathf.Clamp01(timeToShot / Mathf.Max(0.01f, config.AimTime));
                return 1f + config.ChargeSwell * t * t;
            }

            float after = Mathf.Clamp01(-timeToShot / SpringTime);
            return 1f - config.ChargeSwell * Mathf.Cos(after * Mathf.PI * 1.5f) * (1f - after);
        }

        static float Overshoot(float t) => 1f + 2.7f * Mathf.Pow(t - 1f, 3f) + 1.7f * Mathf.Pow(t - 1f, 2f);
    }
}
