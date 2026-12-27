using System;

namespace Echo.Session
{
    public enum DifficultyLevel
    {
        /// <summary>As many foes as there are players for.</summary>
        AsMany,

        /// <summary>At least as many as for two, also for one alone.</summary>
        ForTwo,

        /// <summary>As many as for three, and for one more than play from three on.</summary>
        Evil,

        /// <summary>As many as for four, and for two more than play from three on; bosses take less, rest less and are quicker.</summary>
        Impossible,
    }

    /// <summary>
    /// How hard the fights are. Only fights ask here; riddles that need two pairs of hands go on counting the players
    /// who are really there.
    /// </summary>
    public static class Difficulty
    {
        /// <summary>What the settings say.</summary>
        public static DifficultyLevel Level { get; set; }

        /// <summary>
        /// So many fighters are answered with more foes and more health. Whoever a fight is meant for beyond that makes it denser instead
        /// (<see cref="Pressure"/>): with more bodies for six it only gets longer. Can be changed, to measure just that.
        /// </summary>
        public static int MostBodies { get; set; } = UsualBodies;
        public const int UsualBodies = 4;

        /// <summary>For how many players foes and bosses are meant, with so many really playing.</summary>
        public static int Fighters(int players)
        {
            switch (Level)
            {
                case DifficultyLevel.ForTwo:
                    return Math.Max(2, players);
                case DifficultyLevel.Evil:
                    return Math.Max(3, players + 1);
                case DifficultyLevel.Impossible:
                    return Math.Max(4, players + 2);
                default:
                    return players;
            }
        }

        /// <summary>
        /// The fight is one for two or more, also when only one is there. What needs a second pair of hands must not ask here.
        /// </summary>
        public static bool Together(int players) => Fighters(players) > 1;

        /// <summary>For how many foes and health are counted out.</summary>
        public static int Bodies(int players) => Math.Min(Fighters(players), Math.Max(2, MostBodies));

        /// <summary>How many ask for more than a fight for two: 0, 1 (three) or 2 (four, and more than four).</summary>
        public static int BeyondTwo(int players) => Math.Max(0, Bodies(players) - 2);

        /// <summary>
        /// How much denser the fight is instead of longer: 0 up to four, 1 for five, 2 for six. The same foes wait less for each other, their
        /// reserves come sooner, and bosses go for two players at once.
        /// </summary>
        public static int Pressure(int players) => Math.Clamp(Fighters(players) - Bodies(players), 0, 2);

        /// <summary>
        /// How many more come one after another where so many come for two: half as many again for each beyond two. They wait until others
        /// have fallen, so that it gets longer and not crowded (D62).
        /// </summary>
        public static int More(int forTwo, int players) => (Math.Max(0, forTwo) * BeyondTwo(players) + 1) / 2;

        /// <summary>The share of a blow that a boss takes.</summary>
        public static float BossTakes => Level == DifficultyLevel.Impossible ? 0.75f : 1f;

        /// <summary>How long a boss rests between two attacks, against usual.</summary>
        public static float BossRest => Level == DifficultyLevel.Impossible ? 0.65f : 1f;

        /// <summary>How quickly a boss moves and strikes, against usual.</summary>
        public static float BossSpeed => Level == DifficultyLevel.Impossible ? 1.15f : 1f;
    }
}
