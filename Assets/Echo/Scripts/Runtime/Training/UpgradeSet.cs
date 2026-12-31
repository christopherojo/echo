using System;
using Echo.Progression;

namespace Echo.Training
{
    /// <summary>How much somebody has at the training ground's upgrade stone.</summary>
    public enum UpgradeSet
    {
        None,

        /// <summary>Half of every kind, so that every one of them is felt.</summary>
        Some,
        All,

        /// <summary>Each upgrade by itself (<see cref="UpgradeChoice"/>).</summary>
        Custom,
    }

    /// <summary>Which upgrades belong to the first three. Plain C# for tests.</summary>
    public static class UpgradeSets
    {
        public static int[] Picks(UpgradeSet set, ProgressionConfig config)
        {
            var picks = new int[PlayerUpgrades.All.Length];
            for (int i = 0; i < picks.Length; i++)
            {
                int most = config.MostOf((UpgradeKind)i);
                picks[i] = set switch
                {
                    UpgradeSet.None => 0,
                    UpgradeSet.Some => (most + 1) / 2,
                    UpgradeSet.All => most,
                    _ => throw new ArgumentOutOfRangeException(nameof(set), "A mixture belongs to somebody."),
                };
            }

            return picks;
        }

        /// <summary>The same picks, each no more than there can be.</summary>
        public static int[] Within(int[] picks, ProgressionConfig config)
        {
            var within = new int[PlayerUpgrades.All.Length];
            for (int i = 0; picks != null && i < Math.Min(within.Length, picks.Length); i++)
            {
                within[i] = Math.Max(0, Math.Min(config.MostOf((UpgradeKind)i), picks[i]));
            }

            return within;
        }
    }
}
