using System;

namespace Echo.Session
{
    /// <summary>What one player did in a stage, as it is kept until the end of the journey (and can be saved).</summary>
    [Serializable]
    public sealed class PlayerTally
    {
        public bool Joined;
        public int Dealt;
        public int Taken;
        public int Beaten;
        public int Falls;
        public int Helped;
        public int Finds;

        /// <summary>On no page: <see cref="Echo.Progression.StageNumbers"/> needs it to put a stage's numbers back.</summary>
        public int HardestBlow;

        public int LongestStreak;
        public int LastBlows;
        public int CrownPieces;
        public int Upgrades;
        public int Parries;

        public static PlayerTally Of(in PlayerStageStats stats) => new PlayerTally
        {
            Joined = stats.Participated,
            Dealt = stats.DamageDone,
            Taken = stats.DamageTaken,
            Beaten = stats.EnemiesBeaten,
            Falls = stats.TimesDown,
            Helped = stats.PartnersHelpedUp,
            Finds = stats.Finds,
            HardestBlow = stats.HardestBlow,
            LongestStreak = stats.LongestStreak,
            LastBlows = stats.LastBlows,
            CrownPieces = stats.CrownPieces,
            Upgrades = stats.Upgrades,
            Parries = stats.Parries,
        };

        /// <summary>Adds another stage; of blows, streaks and upgrades the most counts.</summary>
        public void Add(PlayerTally other)
        {
            Joined |= other.Joined;
            Dealt += other.Dealt;
            Taken += other.Taken;
            Beaten += other.Beaten;
            Falls += other.Falls;
            Helped += other.Helped;
            Finds += other.Finds;
            HardestBlow = Math.Max(HardestBlow, other.HardestBlow);
            LongestStreak = Math.Max(LongestStreak, other.LongestStreak);
            LastBlows += other.LastBlows;
            CrownPieces += other.CrownPieces;
            Upgrades = Math.Max(Upgrades, other.Upgrades);
            Parries += other.Parries;
        }

        public PlayerTally Copy() => (PlayerTally)MemberwiseClone();
    }
}
