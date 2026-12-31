using System;
using System.Linq;
using Echo.Progression;

namespace Echo.Training
{
    /// <summary>
    /// What one player tries out at the upgrade stone: nothing, some, all, or their own mixture. The mixture is only changed one
    /// upgrade at a time and is still there after a look at the others (N404). Plain C# for tests.
    /// </summary>
    public sealed class UpgradeChoice
    {
        readonly ProgressionConfig _config;
        readonly int[] _custom;

        /// <param name="own">How often each kind was chosen when they came. Their mixture begins with it, but not with everything.</param>
        public UpgradeChoice(ProgressionConfig config, int[] own)
        {
            _config = config;
            _custom = UpgradeSets.Within(own, config);
            if (_custom.SequenceEqual(UpgradeSets.Picks(UpgradeSet.All, config)))
            {
                Set = UpgradeSet.All;
                Array.Clear(_custom, 0, _custom.Length);
            }
            else
            {
                Set = _custom.Any(count => count > 0) ? UpgradeSet.Custom : UpgradeSet.None;
            }
        }

        public UpgradeSet Set { get; private set; }

        /// <summary>How often each kind counts now.</summary>
        public int[] Picks => Set == UpgradeSet.Custom ? (int[])_custom.Clone() : UpgradeSets.Picks(Set, _config);

        public void Take(UpgradeSet set) => Set = set;

        /// <summary>One more or one less of a kind in their mixture, which they have from then on.</summary>
        /// <param name="around">After the most there is none again.</param>
        /// <returns>False when nothing changes.</returns>
        public bool Step(UpgradeKind kind, int by, bool around)
        {
            int most = _config.MostOf(kind), had = _custom[(int)kind];
            int next = around && had >= most ? 0 : Math.Max(0, Math.Min(most, had + by));
            if (Set == UpgradeSet.Custom && next == had)
            {
                return false;
            }

            Set = UpgradeSet.Custom;
            _custom[(int)kind] = next;
            return true;
        }
    }
}
