using System;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>All numbers of the endless arena: what comes, how much of it at a time, the breath between, the stones, the light, the end.</summary>
    [CreateAssetMenu(menuName = "Echo/Endless Arena", fileName = "Endless")]
    public sealed class EndlessConfig : ScriptableObject
    {
        /// <summary>The light of one time of the day.</summary>
        [Serializable]
        public struct Look
        {
            public Color Haze;
            public Color Sky;
            public Color Equator;
            public Color Ground;
            public Color Sun;
            [Min(0f)] public float SunStrength;

            [Tooltip("How high it stands and where it comes from (degrees).")]
            public Vector2 SunFrom;

            [Tooltip("How much of the dark lies over everything, 0 to 1; from a third on the lamps burn.")]
            [Range(0f, 1f)] public float Dark;
        }

        [Header("The start")]
        [Tooltip("Somebody has to stand on the stone in the middle this long (s).")]
        [Min(0f)] public float StandTime = 1.2f;

        [Tooltip("So near its middle counts (m).")]
        [Min(0.1f)] public float StandRadius = 1.5f;

        [Tooltip("From there to the first wave (s).")]
        [Min(0f)] public float FirstBreath = 2.6f;

        [Header("What comes (for two)")]
        [Tooltip("Every so many waves it is a boss.")]
        [Min(2)] public int BossEvery = 5;

        [Tooltip("What the first wave is worth, in the weights of the foe list.")]
        [Min(1f)] public float FirstBudget = 3f;

        [Tooltip("So much more is each wave worth than the one before.")]
        [Min(0f)] public float BudgetPerWave = 1.1f;

        [Tooltip("It never gets more than this: from there on it is only the mix, the haste and how fast they follow.")]
        [Min(1f)] public float MostBudget = 28f;

        [Tooltip("Never more of them in a wave than this; what is left of its worth goes into heavier ones.")]
        [Min(1)] public int MostFoes = 14;

        [Tooltip("From this wave on three kinds may come together, before that two.")]
        [Min(1)] public int ThreeKindsFrom = 6;

        [Tooltip("The share of a wave's worth that comes when the fight is meant for one.")]
        [Range(0.1f, 1f)] public float AloneShare = 0.6f;

        [Tooltip("Small foes beside a boss, one more each time all bosses have come, up to this.")]
        [Range(0, 4)] public int MostHelpers = 2;

        [Header("How many at a time")]
        [Range(1, 5)] public int FirstAtOnce = 3;

        [Tooltip("One more at a time after every so many waves.")]
        [Min(1)] public int OneMoreEvery = 3;
        [Range(1, 5)] public int MostAtOnce = 5;

        [Tooltip("The most at a time when the fight is meant for one.")]
        [Range(1, 5)] public int AloneAtOnce = 3;

        [Tooltip("So many who strike from afar at a time.")]
        [Range(0, 5)] public int MostShooters = 2;

        [Header("How fast")]
        [Tooltip("Enough of them have fallen: the next step out so much later (s). In the first wave, less in each, and never less than.")]
        [Min(0f)] public float FollowFirst = 2.4f;
        [Min(0f)] public float FollowPerWave = 0.12f;
        [Min(0f)] public float FollowLeast = 0.4f;

        [Tooltip("Between two who step out one after the other (s).")]
        [Min(0f)] public float StepOutGap = 0.35f;

        [Tooltip("From these waves on the fight is as dense as one meant for five, and for six (Difficulty.Pressure).")]
        [Min(1)] public int DenserFrom = 12;
        [Min(1)] public int DensestFrom = 20;

        [Tooltip("Nobody steps out of a mouth with a player this near, if there is another (m).")]
        [Min(0f)] public float SpawnClearance = 7f;

        [Tooltip("Somebody who is off the floor and near nobody for this long (s) has lost the way: they step out of another mouth.")]
        [Min(1f)] public float LostAfter = 12f;

        [Header("Between waves")]
        [Min(0f)] public float Breath = 4f;
        [Min(0f)] public float BreathAfterBoss = 7f;

        [Tooltip("What a mote of life gives (health), and how many fly up for each player: after a wave, and after a boss.")]
        [Min(0f)] public float MoteHeals = 12f;
        [Min(0)] public int Motes = 1;
        [Min(0)] public int MotesAfterBoss = 3;
        [Min(0)] public int FlasksAfterBoss = 1;

        [Header("The stones")]
        [Tooltip("They tremble and raise dust this long before they move (s), and then move so fast (m/s).")]
        [Min(0f)] public float TrembleTime = 0.8f;
        [Min(0.1f)] public float StoneSpeed = 1.7f;

        [Tooltip("On a stone higher than this most foes reach nobody (m): whoever rests there longer than so many seconds goes down with it.")]
        [Min(0f)] public float PerchHeight = 0.9f;
        [Min(1f)] public float PerchTime = 7f;

        [Header("The light")]
        [Tooltip("After every so many waves it is another time of the day.")]
        [Min(1)] public int LightEvery = 5;

        [Tooltip("It takes so long to change (s).")]
        [Min(0.1f)] public float LightTime = 5f;

        [Tooltip("What is left of the colours where it is quite dark and no lamp reaches.")]
        public Color Night = new Color(0.36f, 0.42f, 0.74f);

        [Tooltip("After the scene's own light, which is the morning: evening, night, first light. Then the morning again.")]
        public Look[] Looks =
        {
            new Look
            {
                Haze = new Color(0.9f, 0.62f, 0.56f), Sky = new Color(0.56f, 0.42f, 0.6f), Equator = new Color(0.56f, 0.38f, 0.44f), Ground = new Color(0.34f, 0.24f, 0.3f),
                Sun = new Color(1f, 0.68f, 0.42f), SunStrength = 1.4f, SunFrom = new Vector2(24f, 62f),
            },
            new Look
            {
                Haze = new Color(0.17f, 0.2f, 0.42f), Sky = new Color(0.34f, 0.4f, 0.68f), Equator = new Color(0.28f, 0.32f, 0.54f), Ground = new Color(0.18f, 0.18f, 0.32f),
                Sun = new Color(0.68f, 0.78f, 1f), SunStrength = 0.85f, SunFrom = new Vector2(52f, -38f), Dark = 0.85f,
            },
            new Look
            {
                Haze = new Color(0.8f, 0.72f, 0.88f), Sky = new Color(0.52f, 0.5f, 0.74f), Equator = new Color(0.48f, 0.42f, 0.6f), Ground = new Color(0.3f, 0.27f, 0.4f),
                Sun = new Color(1f, 0.82f, 0.74f), SunStrength = 1.2f, SunFrom = new Vector2(30f, -55f), Dark = 0.15f,
            },
        };

        [Header("The end")]
        [Tooltip("From the last fall to the page (s).")]
        [Min(0f)] public float PageAfter = 1.6f;

        [Tooltip("The page hears nothing for so long (s): the last blows of a lost fight must not close it.")]
        [Min(0f)] public float PageDeaf = 1.4f;
    }
}
