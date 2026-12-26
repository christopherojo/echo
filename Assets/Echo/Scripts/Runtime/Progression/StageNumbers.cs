using Echo.Session;
using UnityEngine;

namespace Echo.Progression
{
    /// <summary>Gives a stage's counter back what a player had done there before they left the game.</summary>
    public static class StageNumbers
    {
        public static void Restore(StageStats stats, int player, PlayerTally had)
        {
            if (had == null || !had.Joined)
            {
                return;
            }

            stats.MarkJoined(player);
            Blows(stats, player, had);
            for (int i = 0; i < had.Beaten; i++)
            {
                stats.RecordDamageDone(player, 0f, defeated: true, boss: i < had.LastBlows);
            }

            for (int i = 0; i < had.Falls; i++)
            {
                stats.RecordDamageTaken(player, 0f, down: true);
            }

            for (int i = 0; i < had.Helped; i++)
            {
                stats.RecordPartnerHelpedUp(player);
            }

            for (int i = 0; i < had.Parries; i++)
            {
                stats.RecordParry(player);
            }

            for (int i = 0; i < had.Finds; i++)
            {
                stats.RecordFind(player);
            }

            for (int i = 0; i < had.CrownPieces; i++)
            {
                stats.RecordCrownPiece(player);
            }
        }

        /// <summary>
        /// The hardest blow, then the rest in the longest streak there was. If that can't hold it all, there were hits in between:
        /// then what they took is counted out between the streaks.
        /// </summary>
        static void Blows(StageStats stats, int player, PlayerTally had)
        {
            float hardest = Mathf.Max(1, had.HardestBlow);
            int streak = Mathf.Max(1, had.LongestStreak);
            int breaks = had.Dealt > 0 ? Mathf.CeilToInt(had.Dealt / (hardest * streak)) : 0;
            float left = had.Dealt;
            for (int i = 0; i < breaks; i++)
            {
                for (int blow = 0; blow < streak && left > 0f; blow++)
                {
                    // Never more than the hardest, and the first streak has as many blows as the longest had.
                    float share = blow == 0 && i == 0 ? hardest : left / Mathf.Max(1, streak - blow);
                    float dealt = Mathf.Min(left, Mathf.Min(hardest, share));
                    stats.RecordDamageDone(player, dealt, defeated: false);
                    left -= dealt;
                }

                stats.RecordDamageTaken(player, had.Taken / (float)(breaks + 1), down: false);
            }

            stats.RecordDamageTaken(player, had.Taken / (float)(breaks + 1), down: false);
        }
    }
}
