using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>How a step of a <see cref="TeachingLoop"/> plays its clip.</summary>
    public enum ClipUse
    {
        /// <summary>Round and round at its own speed.</summary>
        Loops,

        /// <summary>Exactly once, over the whole step.</summary>
        Fits,

        /// <summary>At its own speed, then holding its last pose.</summary>
        Holds,
    }

    /// <summary>One thing the remembered guard does: a clip, for a while, on the spot or on the way to another one.</summary>
    public readonly struct TeachingStep
    {
        public readonly string Clip;
        public readonly ClipUse Use;
        public readonly float Length;

        /// <summary>From and to, right and ahead of the lesson's place (m).</summary>
        public readonly Vector2 From;
        public readonly Vector2 To;

        /// <summary>Which way he looks, against the lesson's own (degrees).</summary>
        public readonly float Turn;

        /// <summary>When his blade lands in this step (s); negative: never.</summary>
        public readonly float Blow;

        public TeachingStep(string clip, ClipUse use, float length, Vector2 from, Vector2 to, float turn = 0f, float blow = -1f)
        {
            Clip = clip;
            Use = use;
            Length = length;
            From = from;
            To = to;
            Turn = turn;
            Blow = blow;
        }
    }

    /// <summary>
    /// What the remembered guard shows over and over: a row of steps, the moments his blade lands, and how he comes and goes.
    /// Plain times and places, so that it can be tested without him.
    /// </summary>
    public sealed class TeachingLoop
    {
        const float FadeTime = 0.35f;

        /// <summary>From the start of a swing to its blow, and all of it, as in ComboConfig (s).</summary>
        const float LightBlow = 0.22f, LightSwing = 0.6f, HeavyBlow = 0.24f, HeavySwing = 0.68f;

        readonly TeachingStep[] _steps;
        readonly float _rest;
        readonly float _delay;

        /// <param name="delay">He comes this long after the loop starts (s).</param>
        /// <param name="rest">Nobody is there for this long at its end (s).</param>
        public TeachingLoop(float delay, float rest, params TeachingStep[] steps)
        {
            _delay = delay;
            _rest = rest;
            _steps = steps;
            float length = delay + rest;
            foreach (TeachingStep step in steps)
            {
                length += step.Length;
            }

            Length = length;
        }

        public float Length { get; }

        static TeachingStep Stands(float length, Vector2 at, float turn = 0f) => new TeachingStep("Guard_Idle", ClipUse.Loops, length, at, at, turn);

        static TeachingStep Cuts(Vector2 at) => new TeachingStep("Slash1", ClipUse.Fits, LightSwing, at, at, 0f, LightBlow);

        static TeachingStep Swings(Vector2 at) => new TeachingStep("Heavy", ClipUse.Fits, HeavySwing, at, at, 0f, HeavyBlow);

        /// <summary>The blow a thing in the way needs.</summary>
        public static TeachingLoop For(BlowNeeded needs)
        {
            Vector2 at = Vector2.zero;
            switch (needs)
            {
                case BlowNeeded.Heavy:
                    return new TeachingLoop(0f, 1.1f, Stands(0.7f, at), Swings(at), Stands(1f, at));
                case BlowNeeded.ChargedHeavy:
                    // Drawn back, and held until it flashes.
                    return new TeachingLoop(0f, 1.1f, Stands(0.5f, at), new TeachingStep("Heavy_Charge", ClipUse.Holds, ChargeHold, at, at), Swings(at), Stands(1f, at));
                default:
                    return new TeachingLoop(0f, 1.1f, Stands(0.7f, at), Cuts(at), Stands(0.9f, at));
            }
        }

        /// <summary>How long he holds the great blow (s); it flashes a little before he lets it go.</summary>
        public const float ChargeHold = 0.95f;

        public const float ChargeFlash = 0.5f;

        /// <summary>When he plants his echo in the lesson of the echo (s).</summary>
        public const float PlantTime = 0.55f;

        /// <summary>
        /// The echo, for two discs that hang <paramref name="apart"/> from each other: he strikes the left one, runs to the
        /// right one, and strikes it while his echo repeats the first blow.
        /// </summary>
        public static (TeachingLoop Guard, TeachingLoop Echo) ForEcho(float apart)
        {
            var left = new Vector2(-apart * 0.5f, 0f);
            var right = new Vector2(apart * 0.5f, 0f);
            float run = apart / RunSpeed;
            const float before = 0.9f, turn = 0.15f, wait = 0.7f, after = 1.1f, rest = 1.2f;
            var guard = new TeachingLoop(0f, rest, Stands(before, left), Cuts(left), Stands(turn, left, 90f),
                new TeachingStep("Jog_Fwd_Loop", ClipUse.Loops, run, left, right, 90f), Stands(wait, right), Cuts(right), Stands(after, right));
            float comes = before + LightSwing + turn + run;
            var echo = new TeachingLoop(comes, rest + after * 0.5f, Stands(wait, left), Cuts(left), Stands(after * 0.5f, left));
            return (guard, echo);
        }

        /// <summary>As fast as the players run (m/s).</summary>
        const float RunSpeed = 5f;

        /// <summary>The step at this time of the loop and how long it has run; false while he isn't there.</summary>
        public bool At(float time, out TeachingStep step, out float since)
        {
            since = time - _delay;
            step = default;
            if (since < 0f)
            {
                return false;
            }

            foreach (TeachingStep one in _steps)
            {
                step = one;
                if (since < one.Length)
                {
                    return true;
                }

                since -= one.Length;
            }

            return false;
        }

        /// <summary>0 (gone) to 1 (there).</summary>
        public float Fade(float time)
        {
            float into = Mathf.Clamp01((time - _delay) / FadeTime);
            float out_ = Mathf.Clamp01((Length - _rest - time) / FadeTime);
            return Mathf.Min(into, out_);
        }

        /// <summary>True when a blow lands after <paramref name="before"/> and not after <paramref name="now"/>; the number of it counts from 0.</summary>
        public bool Lands(float before, float now, out int number)
        {
            float start = _delay;
            number = 0;
            foreach (TeachingStep step in _steps)
            {
                if (step.Blow >= 0f)
                {
                    float at = start + step.Blow;
                    if (at > before && at <= now)
                    {
                        return true;
                    }

                    number++;
                }

                start += step.Length;
            }

            return false;
        }
    }
}
