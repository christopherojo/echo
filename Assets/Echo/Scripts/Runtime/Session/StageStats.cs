using System;
using UnityEngine;

namespace Echo.Session
{
    /// <summary>Snapshot of one player's numbers for a single stage.</summary>
    public readonly struct PlayerStageStats
    {
        public PlayerStageStats(int playerIndex, bool participated, int damageDone, int damageTaken,
            int enemiesBeaten, int timesDown, int partnersHelpedUp, int finds, Color color,
            int hardestBlow = 0, int longestStreak = 0, int lastBlows = 0, int crownPieces = 0, int upgrades = 0, int parries = 0)
        {
            PlayerIndex = playerIndex;
            Participated = participated;
            DamageDone = damageDone;
            DamageTaken = damageTaken;
            EnemiesBeaten = enemiesBeaten;
            TimesDown = timesDown;
            PartnersHelpedUp = partnersHelpedUp;
            Finds = finds;
            Color = color;
            HardestBlow = hardestBlow;
            LongestStreak = longestStreak;
            LastBlows = lastBlows;
            CrownPieces = crownPieces;
            Upgrades = upgrades;
            Parries = parries;
        }

        public int PlayerIndex { get; }
        public bool Participated { get; }
        public int DamageDone { get; }
        public int DamageTaken { get; }
        public int EnemiesBeaten { get; }
        public int TimesDown { get; }
        public int PartnersHelpedUp { get; }

        /// <summary>Of the stage's things to find.</summary>
        public int Finds { get; }

        /// <summary>The old name of <see cref="Finds"/>.</summary>
        public int GoldenHares => Finds;

        public Color Color { get; }

        /// <summary>The most one blow took off an enemy. Not compared: everybody would only go for one big blow.</summary>
        public int HardestBlow { get; }

        /// <summary>The most blows that landed one after another without being hit in between.</summary>
        public int LongestStreak { get; }

        /// <summary>Bosses this player gave the last blow.</summary>
        public int LastBlows { get; }

        /// <summary>Pieces of the crown this player picked up.</summary>
        public int CrownPieces { get; }

        /// <summary>Upgrades chosen on the journey so far.</summary>
        public int Upgrades { get; }

        /// <summary>Blows of the enemy this player turned aside.</summary>
        public int Parries { get; }
    }

    /// <summary>Immutable end-of-stage comparison of every player who took part.</summary>
    public sealed class StageStatsSnapshot
    {
        public StageStatsSnapshot(PlayerStageStats[] players, string stageScene = "", int stageCollectibleTotal = -1)
        {
            Players = players ?? Array.Empty<PlayerStageStats>();
            StageScene = stageScene ?? string.Empty;
            StageCollectibleTotal = stageCollectibleTotal;
            int active = 0;
            for (int i = 0; i < Players.Length; i++)
            {
                if (Players[i].Participated)
                {
                    active++;
                }
            }

            Active = active;
        }

        public PlayerStageStats[] Players { get; }

        /// <summary>How many took part.</summary>
        public int Active { get; }

        /// <summary>More than one: there is something to compare.</summary>
        public bool TwoPlayers => Active > 1;

        /// <summary>Optional scene name of the stage this tally represents (empty when unspecified).</summary>
        public string StageScene { get; }

        /// <summary>Optional live collectible total registered in the stage (-1 when unspecified).</summary>
        public int StageCollectibleTotal { get; }

        /// <summary>Returns the index of the one player who is ahead of all others, or -1 for a tie at the top or a solo run.</summary>
        public int Leader(Func<PlayerStageStats, int> selector, bool lowerIsBetter = false) =>
            Ahead(i => lowerIsBetter ? -selector(Players[i]) : selector(Players[i]));

        int Ahead(Func<int, int> worth)
        {
            if (!TwoPlayers)
            {
                return -1;
            }

            int best = -1;
            bool even = false;
            for (int i = 0; i < Players.Length; i++)
            {
                if (!Players[i].Participated)
                {
                    continue;
                }

                int more = best < 0 ? 1 : worth(i).CompareTo(worth(best));
                even = more == 0 || more < 0 && even;
                best = more > 0 ? i : best;
            }

            return even ? -1 : best;
        }

        /// <summary>
        /// Counts how many of the 6 stage categories (Damage Done, Least Damage Taken, Enemies Beaten,
        /// Fewest Downs, Blows Parried, Things Found) <paramref name="playerIndex"/> won in a co-op stage.
        /// </summary>
        public int CategoryWins(int playerIndex)
        {
            if (!TwoPlayers || playerIndex < 0 || playerIndex >= Players.Length)
            {
                return 0;
            }

            int wins = 0;
            if (Leader(s => s.DamageDone, lowerIsBetter: false) == playerIndex) wins++;
            if (Leader(s => s.DamageTaken, lowerIsBetter: true) == playerIndex) wins++;
            if (Leader(s => s.EnemiesBeaten, lowerIsBetter: false) == playerIndex) wins++;
            if (Leader(s => s.TimesDown, lowerIsBetter: true) == playerIndex) wins++;
            if (Leader(s => s.Parries, lowerIsBetter: false) == playerIndex) wins++;
            if (Leader(s => s.Finds, lowerIsBetter: false) == playerIndex) wins++;
            return wins;
        }

        /// <summary>
        /// Returns the index of the overall stage Winner/MVP, or -1 for a tie or solo run.
        /// </summary>
        public int OverallWinner() => Ahead(CategoryWins);

        /// <summary>Total collectibles found across all participating players.</summary>
        public int TotalCollectiblesFound()
        {
            int total = 0;
            for (int i = 0; i < Players.Length; i++)
            {
                if (Players[i].Participated)
                {
                    total += Mathf.Max(0, Players[i].Finds);
                }
            }

            return total;
        }
    }

    /// <summary>
    /// Engine-independent per-stage counter for every player: damage done, damage taken, enemies beaten, times down,
    /// partners helped up, blows parried, things found, and what there is to boast about. Owned by <see cref="PlayerJoinManager"/> for the current stage so stats
    /// survive a partner leaving and rejoining, and reset cleanly on every new stage.
    /// </summary>
    public sealed class StageStats
    {
        sealed class Slot
        {
            public bool Participated;
            public float DamageDone;
            public float DamageTaken;
            public int EnemiesBeaten;
            public int TimesDown;
            public int PartnersHelpedUp;
            public int Finds;
            public float HardestBlow;
            public int Streak;
            public int LongestStreak;
            public int LastBlows;
            public int CrownPieces;
            public int Parries;
        }

        readonly Slot[] _slots;

        /// <summary>The active stage's counter, bound by <see cref="PlayerJoinManager"/> while a stage runs.</summary>
        public static StageStats Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            Current = null;
        }

        public static void Bind(StageStats stats) => Current = stats;

        public static void Unbind(StageStats stats)
        {
            if (ReferenceEquals(Current, stats))
            {
                Current = null;
            }
        }

        public StageStats(int capacity = PlayerDeviceRoster.MaxPlayers)
        {
            int count = Mathf.Max(1, capacity);
            _slots = new Slot[count];
            for (int i = 0; i < count; i++)
            {
                _slots[i] = new Slot();
            }
        }

        public void MarkJoined(int playerIndex)
        {
            if (Valid(playerIndex))
            {
                _slots[playerIndex].Participated = true;
            }
        }

        /// <param name="boss">It hit a stage's boss: whoever defeats that one gave the last blow.</param>
        public void RecordDamageDone(int playerIndex, float damage, bool defeated, bool boss = false)
        {
            if (!Valid(playerIndex))
            {
                return;
            }

            Slot slot = _slots[playerIndex];
            slot.Participated = true;
            if (damage > 0f)
            {
                slot.DamageDone += damage;
                slot.HardestBlow = Mathf.Max(slot.HardestBlow, damage);
                slot.Streak++;
                slot.LongestStreak = Mathf.Max(slot.LongestStreak, slot.Streak);
            }

            if (defeated)
            {
                slot.EnemiesBeaten++;
                if (boss)
                {
                    slot.LastBlows++;
                }
            }
        }

        public void RecordDamageTaken(int playerIndex, float damage, bool down)
        {
            if (!Valid(playerIndex))
            {
                return;
            }

            Slot slot = _slots[playerIndex];
            slot.Participated = true;
            if (damage > 0f)
            {
                slot.DamageTaken += damage;
                slot.Streak = 0;
            }

            if (down)
            {
                slot.TimesDown++;
            }
        }

        public void RecordPartnerHelpedUp(int playerIndex)
        {
            if (Valid(playerIndex))
            {
                _slots[playerIndex].Participated = true;
                _slots[playerIndex].PartnersHelpedUp++;
            }
        }

        /// <summary>A blow of the enemy turned aside.</summary>
        public void RecordParry(int playerIndex)
        {
            if (Valid(playerIndex))
            {
                _slots[playerIndex].Participated = true;
                _slots[playerIndex].Parries++;
            }
        }

        /// <summary>One of the stage's things to find.</summary>
        public void RecordFind(int playerIndex)
        {
            if (Valid(playerIndex))
            {
                _slots[playerIndex].Participated = true;
                _slots[playerIndex].Finds++;
            }
        }

        /// <summary>A piece of the crown a boss left.</summary>
        public void RecordCrownPiece(int playerIndex)
        {
            if (Valid(playerIndex))
            {
                _slots[playerIndex].Participated = true;
                _slots[playerIndex].CrownPieces++;
            }
        }

        public PlayerStageStats For(int playerIndex, PartyConfig config = null, int upgrades = 0)
        {
            if (!Valid(playerIndex))
            {
                return default;
            }

            Slot s = _slots[playerIndex];
            return new PlayerStageStats(
                playerIndex,
                s.Participated,
                Mathf.RoundToInt(s.DamageDone),
                Mathf.RoundToInt(s.DamageTaken),
                s.EnemiesBeaten,
                s.TimesDown,
                s.PartnersHelpedUp,
                s.Finds,
                ColorOf(playerIndex, config),
                Mathf.RoundToInt(s.HardestBlow),
                s.LongestStreak,
                s.LastBlows,
                s.CrownPieces,
                upgrades,
                s.Parries);
        }

        /// <param name="upgradesOf">How many upgrades a player has chosen (optional).</param>
        public StageStatsSnapshot Snapshot(PartyConfig config = null, string stageScene = "", int stageCollectibleTotal = -1, Func<int, int> upgradesOf = null)
        {
            var players = new PlayerStageStats[_slots.Length];
            for (int i = 0; i < _slots.Length; i++)
            {
                players[i] = For(i, config, upgradesOf != null ? upgradesOf(i) : 0);
            }

            return new StageStatsSnapshot(players, stageScene, stageCollectibleTotal);
        }

        internal static Color ColorOf(int playerIndex, PartyConfig config) => config != null ? config.ColorFor(playerIndex)
            : playerIndex == 0 ? new Color(0.95f, 0.55f, 0.2f) : new Color(0.2f, 0.7f, 0.85f);

        bool Valid(int index) => index >= 0 && index < _slots.Length;
    }
}
