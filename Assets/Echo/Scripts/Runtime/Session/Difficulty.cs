using System;

namespace Echo.Session
{
    public enum DifficultyLevel
    {
        /// <summary>As many foes as there are players for.</summary>
        AsMany,

        /// <summary>At least as many as for two, also for one alone.</summary>
        ForTwo,

        /// <summary>As for five, whoever plays; bosses hit harder, rest less and string more attacks together.</summary>
        Evil,

        /// <summary>As for six, whoever plays; bosses hit much harder, take less, rest less, are quicker and string the most attacks together, and no well heals before them.</summary>
        Impossible,

        /// <summary>At least as many as for three. (It stands down here because settings keep the number; see <see cref="Difficulty.Order"/>.)</summary>
        ForThree,

        /// <summary>At least as many as for four.</summary>
        ForFour,
    }

    /// <summary>
    /// How hard the fights are. Only fights ask here; riddles that need two pairs of hands go on counting the players
    /// who are really there.
    /// </summary>
    public static class Difficulty
    {
        /// <summary>From the easiest to the hardest: first for so many players, then two for more than can play (N359).</summary>
        public static readonly DifficultyLevel[] Order =
        {
            DifficultyLevel.AsMany, DifficultyLevel.ForTwo, DifficultyLevel.ForThree, DifficultyLevel.ForFour, DifficultyLevel.Evil, DifficultyLevel.Impossible,
        };

        /// <summary>What the settings say.</summary>
        public static DifficultyLevel Level { get; set; }

        /// <summary>What the settings say: the wells before the bosses stand dry, however hard it is.</summary>
        public static bool DryWells { get; set; }

        /// <summary>The wells before the bosses heal and fill flasks. Never with Impossible (N401).</summary>
        public static bool WellsHeal => !DryWells && Level != DifficultyLevel.Impossible;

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
                case DifficultyLevel.ForThree:
                    return Math.Max(3, players);
                case DifficultyLevel.ForFour:
                    return Math.Max(4, players);
                case DifficultyLevel.Evil:
                    return 5;
                case DifficultyLevel.Impossible:
                    return 6;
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

        /// <summary>What each of <paramref name="all"/> gives where <paramref name="forTwo"/> come for two: together they give as much as those would.</summary>
        public static float ShareOf(int forTwo, int all) => all > forTwo && forTwo > 0 ? (float)forTwo / all : 1f;

        /// <summary>The share of a blow that a boss takes.</summary>
        public static float BossTakes => Level == DifficultyLevel.Impossible ? 0.75f : 1f;

        /// <summary>How long a boss rests between two attacks, against usual.</summary>
        public static float BossRest => Level == DifficultyLevel.Impossible ? 0.5f : Level == DifficultyLevel.Evil ? 0.7f : 1f;

        /// <summary>How hard a boss hits, against usual (N348).</summary>
        public static float BossDamage => Level == DifficultyLevel.Impossible ? 1.5f : Level == DifficultyLevel.Evil ? 1.25f : 1f;

        /// <summary>How often a boss uses what isn't simply an attack (it parries, sends echoes), against usual.</summary>
        public static float BossTricks => Level == DifficultyLevel.Impossible ? 1.7f : Level == DifficultyLevel.Evil ? 1.35f : 1f;

        /// <summary>How quickly a boss moves and strikes, against usual.</summary>
        public static float BossSpeed => Level == DifficultyLevel.Impossible ? 1.15f : 1f;
    }
}
