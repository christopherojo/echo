using Echo.Menus;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the difficulty and the testing panel do to every boss, in one place: how strong it is, what it takes, gives and rests,
    /// and how fast its time runs. Everything is as usual (times 1) unless somebody chose otherwise.
    /// </summary>
    public static class BossNumbers
    {
        /// <summary>A faster boss still shows what it is about to do for this long (s): so much the parry sign needs before a first blow.</summary>
        public const float ShortestTell = 0.45f;

        /// <summary>From the third fighter on, each adds this share of the health a boss has against two.</summary>
        public const float MoreForEach = 0.25f;

        /// <summary>Its health at the start of a fight.</summary>
        /// <param name="alone">Against one.</param>
        /// <param name="partner">What a second one adds.</param>
        /// <param name="players">How many are really playing.</param>
        public static float Health(float alone, float partner, int players)
        {
            int fighters = Difficulty.Fighters(players);
            return fighters < 2 ? alone : (alone + partner) * (1f + MoreForEach * (fighters - 2));
        }

        /// <summary>What a blow really takes off its health.</summary>
        public static float Taken(float damage) => damage * Difficulty.BossTakes / Mathf.Max(0.1f, TestingCheats.BossResistance);

        /// <summary>What one of its blows really does to a player.</summary>
        public static float Dealt(float damage) => damage * Difficulty.BossDamage * Mathf.Max(0f, TestingCheats.BossDamage);

        /// <summary>How long it really rests between two attacks (s).</summary>
        public static float Rest(float seconds) => seconds * Difficulty.BossRest;

        /// <summary>The time that passes for the boss while this much passes for everybody else (s): for its brain and its clips alike.</summary>
        /// <param name="tell">How long the wind-up that is running now takes at usual speed (s), 0 when none is. A short one isn't made too short.</param>
        public static float Clock(float deltaTime, float tell = 0f) => deltaTime * Speed(tell);

        /// <summary>How long something that takes so long on the boss's clock lasts for everybody else (s): for the parry sign, for sounds.</summary>
        public static float RealTime(float bossSeconds, float tell = 0f) => bossSeconds / Speed(tell);

        static float Speed(float tell)
        {
            float speed = Difficulty.BossSpeed;
            return tell > 0f && speed > 1f ? Mathf.Clamp(tell / ShortestTell, 1f, speed) : speed;
        }
    }
}
