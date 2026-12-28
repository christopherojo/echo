using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>How often every boss strings how many attacks together, for each difficulty (<see cref="BossChain"/>).</summary>
    [CreateAssetMenu(menuName = "Echo/Boss Chain Config", fileName = "BossChains")]
    public sealed class BossChainConfig : ScriptableObject
    {
        [Header("How often one, two, three, four, five attacks come in a row")]
        public float[] AsMany = { 0.4f, 0.35f, 0.18f, 0.07f, 0f };
        public float[] ForTwo = { 0.3f, 0.35f, 0.22f, 0.1f, 0.03f };
        public float[] ForThree = { 0.24f, 0.32f, 0.25f, 0.13f, 0.06f };
        public float[] ForFour = { 0.18f, 0.28f, 0.28f, 0.17f, 0.09f };
        public float[] Evil = { 0.13f, 0.24f, 0.29f, 0.21f, 0.13f };
        public float[] Impossible = { 0.08f, 0.2f, 0.29f, 0.25f, 0.18f };

        [Tooltip("Between two attacks of a row (s). The warning of the next one comes on top.")]
        [Min(0f)] public float Beat = 0.2f;

        [Tooltip("For each attack beyond the first the boss stands open this share longer when the row is over.")]
        [Min(0f)] public float OpenMore = 0.2f;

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
