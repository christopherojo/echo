using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The rhythm in which the Clockhorn Ram strikes twelve, engine-free: four bars of three, its horns there, its horns back, its
    /// hooves. The horns can be parried, the hooves can't. Before it its spring clicks twelve times, so one hears what is coming.
    /// </summary>
    public static class RamToll
    {
        public const int Strokes = 12, Bar = 3;

        /// <summary>A parry of this stroke fells it: the last time its horns come back. Whoever holds it never hears the twelfth.</summary>
        public const int Fells = 10;

        /// <summary>Its horns are this long before and behind the middle of a swing (s).</summary>
        public const float HalfSwing = 0.12f;

        public static bool IsHooves(int stroke) => stroke % Bar == 2;

        /// <summary>Its horns swing from the left to the right, back again.</summary>
        public static bool ComesBack(int stroke) => stroke % Bar == 1;

        /// <summary>When a stroke lands (0 to 11), from the moment its spring begins to wind (s). Of a swing, when its horns point straight ahead.</summary>
        public static float At(RamConfig config, int stroke)
        {
            int bars = stroke / Bar, beat = stroke % Bar;
            return config.TollWind + bars * (config.TollShort + config.TollLong + config.TollTurn) + (beat > 0 ? config.TollShort : 0f) + (beat > 1 ? config.TollLong : 0f);
        }

        /// <summary>How long one has from the last stroke to this one (s); before the first, as long as its spring winds.</summary>
        public static float Before(RamConfig config, int stroke) =>
            stroke <= 0 ? config.TollWind : IsHooves(stroke) ? config.TollLong : ComesBack(stroke) ? config.TollShort : config.TollTurn;

        /// <summary>When its spring clicks (0 to 11).</summary>
        public static float NotchAt(RamConfig config, int notch) => config.TollFirstNotch + config.TollNotchEvery * notch;

        /// <summary>The last echo of it has died away: from here on it stands open.</summary>
        public static float Over(RamConfig config) => At(config, Strokes - 1) + config.TollEnd;

        /// <summary>
        /// Which of its clips shows it at a moment, and where in that (s). They are drawn at 30 frames a second: in "Sweep" the horns are
        /// drawn out by 17, there by 24, held, and come back from 37 to 45; in "Stamp" the hooves strike at 24.
        /// </summary>
        /// <param name="stroke">The next stroke or the one under way; 12 after the last.</param>
        /// <param name="left">Until it lands (s).</param>
        public static (string Clip, float Time) Pose(RamConfig config, int stroke, float left)
        {
            const float DrawsOut = 0.5f, Bowed = 1.4f;
            float gone = Before(config, stroke) - left;
            if (stroke >= Strokes)
            {
                return ("Stamp", Mathf.Lerp(24f, 34f, gone / config.TollEnd) / 30f);
            }

            if (IsHooves(stroke))
            {
                return ("Stamp", Mathf.Lerp(4f, 24f, Mathf.InverseLerp(HalfSwing, config.TollLong, gone)) / 30f);
            }

            float swing = Mathf.InverseLerp(HalfSwing, -HalfSwing, left);
            if (ComesBack(stroke))
            {
                return ("Sweep", (left > HalfSwing ? Mathf.Lerp(24f, 37f, Mathf.InverseLerp(HalfSwing, config.TollShort - HalfSwing, gone)) : Mathf.Lerp(37f, 45f, swing)) / 30f);
            }

            return stroke == 0 && left > DrawsOut
                ? ("Wind", Mathf.Min(gone, Bowed))
                : ("Sweep", (left > HalfSwing ? Mathf.Lerp(3f, 17f, Mathf.InverseLerp(DrawsOut, HalfSwing, left)) : Mathf.Lerp(17f, 24f, swing)) / 30f);
        }
    }
}
