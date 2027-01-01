using System;

namespace Echo.Mile
{
    public enum CourseMedal
    {
        None,
        Bronze,
        Silver,
        Gold,
    }

    /// <summary>
    /// The times that win a medal on the course. The gate asks for bronze, so nobody may be stuck at it: after a few runs that missed it
    /// bronze becomes easier run by run. Silver and gold stay what they are.
    /// </summary>
    public sealed class MedalTimes
    {
        /// <summary>No pace is told before so much of the way is behind them.</summary>
        const float TellsFrom = 0.04f;

        readonly float _bronze;
        readonly float _silver;
        readonly float _gold;
        readonly int _patience;
        readonly float _step;
        readonly float _most;

        /// <param name="patience">So many runs may miss bronze before it grows.</param>
        /// <param name="step">By this share with each run from then on.</param>
        /// <param name="most">And never by more than this share.</param>
        public MedalTimes(float bronze, float silver, float gold, int patience, float step, float most)
        {
            _bronze = bronze;
            _silver = silver;
            _gold = gold;
            _patience = Math.Max(1, patience);
            _step = Math.Max(0f, step);
            _most = Math.Max(0f, most);
        }

        /// <summary>Runs that missed bronze so far.</summary>
        public int Missed { get; private set; }

        /// <summary>The bronze time as it is now (s).</summary>
        public float Bronze => _bronze * (1f + Math.Min(_most, _step * Math.Max(0, Missed - _patience + 1)));

        public void Miss() => Missed++;

        public float Of(CourseMedal medal) => medal switch
        {
            CourseMedal.Gold => _gold,
            CourseMedal.Silver => _silver,
            CourseMedal.Bronze => Bronze,
            _ => float.PositiveInfinity,
        };

        public CourseMedal For(float time) =>
            time <= 0f ? CourseMedal.None
            : time <= _gold ? CourseMedal.Gold
            : time <= _silver ? CourseMedal.Silver
            : time <= Bronze ? CourseMedal.Bronze
            : CourseMedal.None;

        /// <summary>The one to go for next: the courier runs at its pace. After gold it stays gold.</summary>
        public static CourseMedal After(CourseMedal best) => best >= CourseMedal.Silver ? CourseMedal.Gold : best + 1;

        /// <summary>Which medal it would be if they went on as they have so far.</summary>
        /// <param name="share">Of the way, by the time it takes, 0 to 1.</param>
        public CourseMedal Pace(float time, float share) => share < TellsFrom ? CourseMedal.None : For(time / share);
    }
}
