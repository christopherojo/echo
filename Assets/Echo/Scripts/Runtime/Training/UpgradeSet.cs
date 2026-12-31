using System;
using Echo.Progression;

namespace Echo.Training
{
    /// <summary>How much somebody has on the training ground's upgrade spot.</summary>
    public enum UpgradeSet
    {
        None,

        /// <summary>Half of every kind, so that every one of them is felt.</summary>
        Some,
        All,

        /// <summary>What they came with.</summary>
        Own,
    }

    /// <summary>Which upgrades belong to an <see cref="UpgradeSet"/>, and which set somebody's upgrades are. Plain C# for tests.</summary>
    public static class UpgradeSets
    {
        /// <param name="own">How often each kind was chosen when they came.</param>
        public static int[] Picks(UpgradeSet set, ProgressionConfig config, int[] own)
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
                    _ => own != null && i < own.Length ? Math.Max(0, Math.Min(most, own[i])) : 0,
                };
            }

            return picks;
        }

        /// <summary>Which of them this is, the first that fits; null for a mixture of one's own.</summary>
        public static UpgradeSet? Of(int[] picks, ProgressionConfig config, int[] own)
        {
            foreach (UpgradeSet set in (UpgradeSet[])Enum.GetValues(typeof(UpgradeSet)))
            {
                int[] wanted = Picks(set, config, own);
                bool same = true;
                for (int i = 0; i < wanted.Length; i++)
                {
                    same &= picks[i] == wanted[i];
                }

                if (same)
                {
                    return set;
                }
            }

            return null;
        }

        /// <summary>One more or one less of a kind. It stops at either end.</summary>
        public static int[] Step(int[] picks, UpgradeKind kind, int by, ProgressionConfig config)
        {
            var next = (int[])picks.Clone();
            next[(int)kind] = Math.Max(0, Math.Min(config.MostOf(kind), next[(int)kind] + by));
            return next;
        }
    }
}
