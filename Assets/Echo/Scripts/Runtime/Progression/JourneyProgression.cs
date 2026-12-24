using UnityEngine;

namespace Echo.Progression
{
    /// <summary>
    /// Holds the active journey's <see cref="SharedProgression"/> in memory across stage transitions (D63).
    /// Cleared on the title screen and lost on quitting (there is no save system yet).
    /// </summary>
    public static class JourneyProgression
    {
        static SharedProgression _current;

        public static SharedProgression Current
        {
            get
            {
                if (_current == null)
                {
                    _current = new SharedProgression(ProgressionLink.Load());
                }

                return _current;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            _current = null;
        }

        /// <summary>Starts fresh with a specific config (for tests).</summary>
        public static SharedProgression Reset(ProgressionConfig config = null, int seed = 17)
        {
            _current = new SharedProgression(config != null ? config : ProgressionLink.Load(), seed);
            return _current;
        }
    }
}
