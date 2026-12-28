using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// How many attacks a boss strings together before it rests, one to five (N351), engine-free. A series is drawn when its first attack
    /// begins; between two attacks of it there is only a short beat, and the boss doesn't stand open. Whoever parries it open, breaks
    /// its attack or brings about its next part ends the series. The longer it was, the longer the boss is open after it.
    /// Without <see cref="Set"/> every attack stands alone.
    /// </summary>
    public sealed class BossChain
    {
        public const int Longest = 5;

        /// <summary>For tests of a single attack or its answer: every attack stands alone, whatever the difficulty wants, and no boss has tricks. A game never sets it.</summary>
        public static bool Singly { get; set; }

        float[] _chances;
        float _beat;
        float _openMore;

        /// <summary>So many attacks this series has, 0 between two series.</summary>
        public int Length { get; private set; }

        /// <summary>So many of them have begun.</summary>
        public int Begun { get; private set; }

        /// <summary>After the attack that runs now another one follows at once.</summary>
        public bool GoesOn => Begun < Length;

        /// <summary>The attack that runs now, or comes next, belongs to a series that has already begun.</summary>
        public bool IsRunning => Begun > 0 && GoesOn;

        /// <summary>From the end of one attack of a series to the start of the next (s). The next one's own warning comes on top.</summary>
        public float Beat => _beat;

        /// <summary>What the opening after a series is multiplied by: 1 after a single attack.</summary>
        public float OpenShare { get; private set; } = 1f;

        /// <summary>From now on as the difficulty wants it. Call it before a fight begins.</summary>
        public void Set()
        {
            if (Singly)
            {
                Set(null, 0f, 0f);
                return;
            }

            Set(BossChainLink.Load());
        }

        public void Set(BossChainConfig config) => Set(config.ChancesNow, config.Beat, config.OpenMore);

        /// <param name="chances">How often a series has one, two, three, four, five attacks; they needn't add up to 1. Null: every attack stands alone.</param>
        public void Set(float[] chances, float beat, float openMore)
        {
            _chances = chances;
            _beat = beat;
            _openMore = openMore;
            End();
            OpenShare = 1f;
        }

        /// <summary>An attack begins: the next of its series, or the first of a new one.</summary>
        /// <param name="roll">0 to 1, from the boss's own dice.</param>
        public void Attack(float roll)
        {
            if (!GoesOn)
            {
                Length = Draw(roll);
                Begun = 0;
            }

            Begun++;
            OpenShare = 1f + _openMore * (Begun - 1);
        }

        /// <summary>The series is over, or something ended it. <see cref="OpenShare"/> stays until the next attack.</summary>
        public void End() => Length = Begun = 0;

        int Draw(float roll)
        {
            float all = 0f;
            for (int i = 0; _chances != null && i < _chances.Length && i < Longest; i++)
            {
                all += Mathf.Max(0f, _chances[i]);
            }

            float left = Mathf.Clamp01(roll) * all;
            for (int i = 0; all > 0f && i < _chances.Length && i < Longest; i++)
            {
                left -= Mathf.Max(0f, _chances[i]);
                if (left < 0f)
                {
                    return i + 1;
                }
            }

            // A roll of exactly 1 falls behind the last: the longest there is.
            for (int i = Mathf.Min(_chances?.Length ?? 0, Longest) - 1; i >= 0; i--)
            {
                if (_chances[i] > 0f)
                {
                    return i + 1;
                }
            }

            return 1;
        }
    }
}
