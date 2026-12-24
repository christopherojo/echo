using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// The timing of a Gleaner whose echo goes first, engine-free. One wind-up holds both: the echo sets out at once, the body only
    /// after the lead, so each moment of the real stroke is that much behind the same moment of its picture.
    /// </summary>
    public static class EchoLead
    {
        const float ComesIn = 0.12f, GoesOut = 0.28f;

        /// <summary>How long the body itself winds up (s).</summary>
        public static float Body(float windup, float lead) => Mathf.Max(0.05f, windup - Mathf.Max(0f, lead));

        /// <summary>True while only the echo moves.</summary>
        public static bool BodyWaits(float elapsed, float lead) => elapsed < lead;

        /// <summary>How far the echo is, counted in its own wind-ups: at 1 its blade goes.</summary>
        public static float Progress(float elapsed, float windup, float lead) => elapsed / Body(windup, lead);

        /// <summary>True while the echo's blade goes over the ground.</summary>
        public static bool Cuts(float elapsed, float windup, float lead, float strike)
        {
            float body = Body(windup, lead);
            return elapsed >= body && elapsed < body + strike;
        }

        /// <summary>0 to 1: how clearly the echo shows. It has gone before the real blade comes.</summary>
        public static float Strength(float elapsed, float windup, float lead, float strike)
        {
            float gone = Body(windup, lead) + strike;
            float fades = Mathf.Min(GoesOut, Mathf.Max(0.01f, windup - gone));
            return Mathf.Clamp01(elapsed / ComesIn) * Mathf.Clamp01(1f - (elapsed - gone) / fades);
        }
    }

    /// <summary>
    /// From which end its next low stroke comes, and which one its echo shows. Now and then those differ, but never twice running and
    /// never the first time, so that the echo can be trusted before it is doubted.
    /// </summary>
    public sealed class EchoFeint
    {
        bool _mayDiffer;

        /// <summary>The echo's stroke starts at its left hand and not at its right.</summary>
        public bool ShownBack { get; private set; }

        /// <summary>The same of the stroke that hurts.</summary>
        public bool RealBack { get; private set; }

        public bool Differs => ShownBack != RealBack;

        /// <param name="chance">That the real one comes from the other end, after one that didn't.</param>
        /// <param name="side">0 to 1, by chance: picks the end the echo starts from.</param>
        /// <param name="other">0 to 1, by chance: below <paramref name="chance"/> the real one differs.</param>
        public void Next(float chance, float side, float other)
        {
            bool differs = _mayDiffer && other < chance;
            ShownBack = side < 0.5f;
            RealBack = differs ? !ShownBack : ShownBack;
            _mayDiffer = !differs;
        }
    }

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
