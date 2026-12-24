using System;
using UnityEngine;

namespace Echo.Session
{
    /// <summary>Snapshot of one player's numbers for a single stage.</summary>
    public readonly struct PlayerStageStats
    {
        public PlayerStageStats(int playerIndex, bool participated, int damageDone, int damageTaken,
            int enemiesBeaten, int timesDown, int partnersHelpedUp, int goldenHares, Color color)
        {
            PlayerIndex = playerIndex;
            Participated = participated;
            DamageDone = damageDone;
            DamageTaken = damageTaken;
            EnemiesBeaten = enemiesBeaten;
            TimesDown = timesDown;
            PartnersHelpedUp = partnersHelpedUp;
            GoldenHares = goldenHares;
            Color = color;
        }

        public int PlayerIndex { get; }
        public bool Participated { get; }
        public int DamageDone { get; }
        public int DamageTaken { get; }
        public int EnemiesBeaten { get; }
        public int TimesDown { get; }
        public int PartnersHelpedUp { get; }
        public int GoldenHares { get; }
        public Color Color { get; }
    }

    /// <summary>Immutable end-of-stage comparison of every player who took part.</summary>
    public sealed class StageStatsSnapshot
    {
        public StageStatsSnapshot(PlayerStageStats[] players)
        {
            Players = players ?? Array.Empty<PlayerStageStats>();
            int active = 0;
            for (int i = 0; i < Players.Length; i++)
            {
                if (Players[i].Participated)
                {
                    active++;
                }
            }

            TwoPlayers = active > 1;
        }

        public PlayerStageStats[] Players { get; }
        public bool TwoPlayers { get; }

        /// <summary>Returns 0 if Player 1 leads, 1 if Player 2 leads, or -1 for a tie or solo run.</summary>
        public int Leader(Func<PlayerStageStats, int> selector, bool lowerIsBetter = false)
        {
            if (!TwoPlayers || Players.Length < 2)
            {
                return -1;
            }

            int a = selector(Players[0]);
            int b = selector(Players[1]);
            if (a == b)
            {
                return -1;
            }

            return lowerIsBetter ? (a < b ? 0 : 1) : (a > b ? 0 : 1);
        }
    }

    /// <summary>
    /// Engine-independent per-stage counter for every player: damage done, damage taken, enemies beaten, times down,
    /// partners helped up, and golden hares. Owned by <see cref="PlayerJoinManager"/> for the current stage so stats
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
            public int GoldenHares;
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

        public void RecordDamageDone(int playerIndex, float damage, bool defeated)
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
            }

            if (defeated)
            {
                slot.EnemiesBeaten++;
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

        public void RecordGoldenHare(int playerIndex)
        {
            if (Valid(playerIndex))
            {
                _slots[playerIndex].Participated = true;
                _slots[playerIndex].GoldenHares++;
            }
        }

        public PlayerStageStats For(int playerIndex, PartyConfig config = null)
        {
            if (!Valid(playerIndex))
            {
                return default;
            }

            Slot s = _slots[playerIndex];
            Color color = config != null ? config.ColorFor(playerIndex)
                : playerIndex == 0 ? new Color(0.95f, 0.55f, 0.2f) : new Color(0.2f, 0.7f, 0.85f);
            return new PlayerStageStats(
                playerIndex,
                s.Participated,
                Mathf.RoundToInt(s.DamageDone),
                Mathf.RoundToInt(s.DamageTaken),
                s.EnemiesBeaten,
                s.TimesDown,
                s.PartnersHelpedUp,
                s.GoldenHares,
                color);
        }

        public StageStatsSnapshot Snapshot(PartyConfig config = null)
        {
            var players = new PlayerStageStats[_slots.Length];
            for (int i = 0; i < _slots.Length; i++)
            {
                players[i] = For(i, config);
            }

            return new StageStatsSnapshot(players);
        }

        bool Valid(int index) => index >= 0 && index < _slots.Length;
    }
}
