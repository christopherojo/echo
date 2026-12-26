using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Session
{
    /// <summary>
    /// What each of them did on the whole journey, stage by stage, for the last page of the game. A stage played again counts
    /// once, as it went the last time. Plain data, so that it can lie in the save.
    /// </summary>
    [Serializable]
    public sealed class JourneyTally
    {
        public List<StageTally> Stages = new List<StageTally>();

        /// <summary>The journey they are on. Whoever loads a save puts the saved one here.</summary>
        public static JourneyTally Current { get; set; } = new JourneyTally();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            Current = new JourneyTally();
        }

        /// <summary>They leave a stage behind them.</summary>
        public void Keep(string scene, StageStatsSnapshot snapshot, int found, int total, int level)
        {
            if (snapshot == null || string.IsNullOrEmpty(scene))
            {
                return;
            }

            var stage = new StageTally { Scene = scene, Found = found, Total = total, Level = level, Players = new PlayerTally[snapshot.Players.Length] };
            for (int i = 0; i < stage.Players.Length; i++)
            {
                stage.Players[i] = PlayerTally.Of(snapshot.Players[i]);
            }

            int before = Stages.FindIndex(one => one.Scene == scene);
            if (before >= 0)
            {
                Stages[before] = stage;
            }
            else
            {
                Stages.Add(stage);
            }
        }

        public void Clear() => Stages.Clear();

        public StageTally Of(string scene) => Stages.Find(stage => stage.Scene == scene);

        /// <summary>The whole journey as if it had been one stage.</summary>
        public StageStatsSnapshot Sum(PartyConfig config = null)
        {
            var players = new PlayerStageStats[PlayerDeviceRoster.MaxPlayers];
            for (int i = 0; i < players.Length; i++)
            {
                var sum = new PlayerTally();
                foreach (StageTally stage in Stages)
                {
                    if (stage.Players != null && i < stage.Players.Length && stage.Players[i] != null)
                    {
                        sum.Add(stage.Players[i]);
                    }
                }

                players[i] = new PlayerStageStats(i, sum.Joined, sum.Dealt, sum.Taken, sum.Beaten, sum.Falls, sum.Helped, sum.Finds,
                    StageStats.ColorOf(i, config), sum.HardestBlow, sum.LongestStreak, sum.LastBlows, sum.CrownPieces, sum.Upgrades, sum.Parries);
            }

            return new StageStatsSnapshot(players);
        }

        public JourneyTally Copy() => new JourneyTally { Stages = (Stages ?? new List<StageTally>()).ConvertAll(stage => stage.Copy()) };
    }
}
