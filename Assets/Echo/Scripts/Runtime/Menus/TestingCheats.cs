using System;
using Echo.Progression;
using Echo.Session;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>
    /// Live testing switches from the tucked-away Testing panel (title and pause): each player's own (<see cref="For"/>), and those
    /// for the whole game. As made they change nothing, so normal play and automated tests are unaffected. They are never saved.
    /// </summary>
    public static class TestingCheats
    {
        /// <summary>For both numbers of the bosses.</summary>
        public static readonly float[] BossOptions = { 0.25f, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f, 2.5f, 3f };

        /// <summary>0 = as the journey goes, positive = explicit cap, -1 = unlimited.</summary>
        public static readonly int[] LevelCapOptions = { 0, 5, 10, 15, 20, 30, 50, 99, -1 };

        static readonly PlayerCheats[] Each = NewOnes();

        /// <summary>That player's own switches, by their 0-based index.</summary>
        public static PlayerCheats For(int player) => Each[Mathf.Clamp(player, 0, Each.Length - 1)];

        public static void ForBoth(Action<PlayerCheats> change)
        {
            foreach (PlayerCheats one in Each)
            {
                change(one);
            }
        }

        public static bool InstantRespawn { get; set; }

        /// <summary>The level list opens every stage, also those nobody has reached yet.</summary>
        public static bool AllStages { get; set; }

        /// <summary>A boss that beat the party goes on from the last saved point of its health bar, instead of from its beginning (<see cref="Bosses.BossProgress"/>).</summary>
        public static bool KeepBossProgress { get; set; }

        /// <summary>How well bosses withstand a blow, 1 as usual: at 2 it does half of what it would, at 0.5 twice as much.</summary>
        public static float BossResistance { get; set; } = 1f;

        /// <summary>To multiply what a boss's blow does with, 1 as usual.</summary>
        public static float BossDamage { get; set; } = 1f;

        /// <summary>0 = the journey's own caps, positive = explicit cap, -1 = unlimited.</summary>
        public static int LevelCapOverride { get; set; }

        /// <summary>Effective shared progression level cap given the config's default max level.</summary>
        public static int EffectiveMaxLevel(int configMaxLevel)
        {
            if (LevelCapOverride < 0)
            {
                return int.MaxValue;
            }

            if (LevelCapOverride > 0)
            {
                return Math.Max(2, LevelCapOverride);
            }

            return Math.Max(2, configMaxLevel);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            NewOnes().CopyTo(Each, 0);
            InstantRespawn = false;
            AllStages = false;
            KeepBossProgress = false;
            BossResistance = 1f;
            BossDamage = 1f;
            LevelCapOverride = 0;
        }

        public static void StepBossResistance(int direction) => BossResistance = PlayerCheats.Step(BossOptions, BossResistance, direction);

        public static void StepBossDamage(int direction) => BossDamage = PlayerCheats.Step(BossOptions, BossDamage, direction);

        /// <summary>The caps go round: from the usual one a step back is without any.</summary>
        public static void StepLevelCap(int direction)
        {
            int now = Math.Max(0, Array.IndexOf(LevelCapOptions, LevelCapOverride)), count = LevelCapOptions.Length;
            LevelCapOverride = LevelCapOptions[(now + (direction < 0 ? count - 1 : 1)) % count];
        }

        public static string LevelCapLabel()
        {
            if (LevelCapOverride < 0)
            {
                return "Unlimited";
            }

            return LevelCapOverride == 0 ? "Default" : $"Lv {LevelCapOverride}";
        }

        /// <summary>One level more, also past what the bosses on the way have opened so far.</summary>
        public static void LevelUp(SharedProgression progress) => LevelUpTo(progress, progress.Level + 1);

        /// <summary>As high as one can ever come; without any cap, as high as one usually can.</summary>
        public static void LevelUpToHighest(SharedProgression progress) =>
            LevelUpTo(progress, LevelCapOverride < 0 ? progress.Config.MaxLevel : EffectiveMaxLevel(progress.Config.MaxLevel));

        static void LevelUpTo(SharedProgression progress, int level)
        {
            progress.RaiseCap(level);
            while (progress.Level < level && progress.AddMemory(progress.MemoryForNextLevel - progress.Memory) > 0)
            {
            }
        }

        static PlayerCheats[] NewOnes()
        {
            var fresh = new PlayerCheats[PlayerDeviceRoster.MaxPlayers];
            for (int i = 0; i < fresh.Length; i++)
            {
                fresh[i] = new PlayerCheats();
            }

            return fresh;
        }
    }
}
