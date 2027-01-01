using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>How often every boss strings how many attacks together, for each difficulty (<see cref="BossChain"/>).</summary>
    [CreateAssetMenu(menuName = "Echo/Boss Chain Config", fileName = "BossChains")]
    public sealed class BossChainConfig : ScriptableObject
    {
        [Header("How often one, two, three, four, five attacks come in a row")]
        public float[] AsMany = { 0.28f, 0.34f, 0.24f, 0.11f, 0.03f };
        public float[] ForTwo = { 0.2f, 0.32f, 0.27f, 0.15f, 0.06f };
        public float[] ForThree = { 0.16f, 0.28f, 0.28f, 0.18f, 0.1f };
        public float[] ForFour = { 0.12f, 0.25f, 0.3f, 0.2f, 0.13f };
        public float[] Evil = { 0.09f, 0.21f, 0.3f, 0.23f, 0.17f };
        public float[] Impossible = { 0.05f, 0.17f, 0.29f, 0.28f, 0.21f };

        [Tooltip("Between two attacks of a row (s). The warning of the next one comes on top.")]
        [Min(0f)] public float Beat = 0.2f;

        [Tooltip("For each attack beyond the first the boss stands open this share longer when the row is over.")]
        [Min(0f)] public float OpenMore = 0.2f;

        [Header("Echoes wear a boss down (N427)")]
        [Tooltip("So many splinters open it for one player. A cut of an echo leaves 1, the end of a string 2, a heavy 2 to 4.")]
        [Min(1f)] public float StrainAlone = 6f;

        [Tooltip("So many more for each further player.")]
        [Min(0f)] public float StrainMore = 2.5f;

        [Tooltip("With no new ones they stay for this long (s), and then fall off one by one, each after so long (s).")]
        [Min(0f)] public float StrainHolds = 7f;
        [Min(0.05f)] public float StrainFalls = 1.4f;

        [Tooltip("After it stood open because of them nothing sticks for so long (s).")]
        [Min(0f)] public float StrainRest = 9f;

        public float[] ChancesNow => For(Difficulty.Level);

        public float[] For(DifficultyLevel level)
        {
            switch (level)
            {
                case DifficultyLevel.ForTwo:
                    return ForTwo;
                case DifficultyLevel.ForThree:
                    return ForThree;
                case DifficultyLevel.ForFour:
                    return ForFour;
                case DifficultyLevel.Evil:
                    return Evil;
                case DifficultyLevel.Impossible:
                    return Impossible;
                default:
                    return AsMany;
            }
        }
    }
}
