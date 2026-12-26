using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Tests.EditMode
{
    public class StageStatsTests
    {
        [Test]
        public void RecordsPerPlayerStats_AndIgnoresUnattributedHits()
        {
            var stats = new StageStats();
            stats.MarkJoined(0);
            stats.MarkJoined(1);

            stats.RecordDamageDone(-1, 50f, defeated: true);
            stats.RecordDamageDone(0, 42.4f, defeated: true);
            stats.RecordDamageDone(1, 75f, defeated: false);
            stats.RecordDamageDone(1, 25f, defeated: true);
            stats.RecordDamageDone(1, 30f, defeated: true);

            stats.RecordDamageTaken(0, 20f, down: false);
            stats.RecordDamageTaken(1, 100f, down: true);
            stats.RecordPartnerHelpedUp(0);
            stats.RecordParry(0);
            stats.RecordParry(0);
            stats.RecordFind(1);

            StageStatsSnapshot snap = stats.Snapshot();
            Assert.That(snap.TwoPlayers, Is.True);
            Assert.That(snap.Players[0].DamageDone, Is.EqualTo(42));
            Assert.That(snap.Players[0].DamageTaken, Is.EqualTo(20));
            Assert.That(snap.Players[0].EnemiesBeaten, Is.EqualTo(1));
            Assert.That(snap.Players[0].TimesDown, Is.EqualTo(0));
            Assert.That(snap.Players[0].PartnersHelpedUp, Is.EqualTo(1));
            Assert.That(snap.Players[0].Finds, Is.EqualTo(0));

            Assert.That(snap.Players[1].DamageDone, Is.EqualTo(130));
            Assert.That(snap.Players[1].DamageTaken, Is.EqualTo(100));
            Assert.That(snap.Players[1].EnemiesBeaten, Is.EqualTo(2));
            Assert.That(snap.Players[1].TimesDown, Is.EqualTo(1));
            Assert.That(snap.Players[1].PartnersHelpedUp, Is.EqualTo(0));
            Assert.That(snap.Players[1].Finds, Is.EqualTo(1));

            Assert.That(snap.Leader(s => s.DamageDone), Is.EqualTo(1));
            Assert.That(snap.Leader(s => s.DamageTaken, lowerIsBetter: true), Is.EqualTo(0));
            Assert.That(snap.Leader(s => s.EnemiesBeaten), Is.EqualTo(1));
            Assert.That(snap.Leader(s => s.TimesDown, lowerIsBetter: true), Is.EqualTo(0));
            Assert.That(snap.Leader(s => s.PartnersHelpedUp), Is.EqualTo(0));
            Assert.That(snap.Leader(s => s.Finds), Is.EqualTo(1));
            Assert.That(snap.Players[0].Parries, Is.EqualTo(2));
            Assert.That(new StageComparison(snap).Rows[(int)StageFeat.Parried].Better, Is.EqualTo(0));
        }

        [Test]
        public void HardestBlow_Streak_LastBlowAndCrownPiece_AreKeptForEachPlayer()
        {
            var stats = new StageStats();
            stats.RecordDamageDone(0, 12f, defeated: false);
            stats.RecordDamageDone(0, 30f, defeated: true);
            stats.RecordDamageDone(0, 12f, defeated: false);
            stats.RecordDamageTaken(0, 5f, down: false);
            stats.RecordDamageDone(0, 12f, defeated: false);
            stats.RecordDamageDone(1, 9f, defeated: false, boss: true);
            stats.RecordDamageDone(1, 9f, defeated: true, boss: true);
            stats.RecordCrownPiece(1);

            StageStatsSnapshot snap = stats.Snapshot(upgradesOf: player => player + 2);
            Assert.That(snap.Players[0].HardestBlow, Is.EqualTo(30));
            Assert.That(snap.Players[0].LongestStreak, Is.EqualTo(3), "Being hit ends it.");
            Assert.That(snap.Players[0].LastBlows, Is.Zero, "That one was no boss.");
            Assert.That(snap.Players[1].LastBlows, Is.EqualTo(1));
            Assert.That(snap.Players[1].CrownPieces, Is.EqualTo(1));
            Assert.That(snap.Players[1].Upgrades, Is.EqualTo(3));
        }

        [Test]
        public void SummaryPanel_CountsUpBothSides_WithWordsOnlyIfTheyAreWanted([Values] bool names)
        {
            var stats = new StageStats();
            stats.MarkJoined(0);
            stats.MarkJoined(1);
            stats.RecordDamageDone(0, 60f, true);
            stats.RecordDamageDone(1, 90f, true);

            var canvas = new GameObject("TestCanvas", typeof(RectTransform));
            bool before = SymbolNames.Shown;
            try
            {
                SymbolNames.Shown = names;
                StageSummaryPanel panel = StageSummaryPanel.Build(canvas.transform, stats.Snapshot(), null);
                Assert.That(panel, Is.Not.Null);
                Assert.That(panel.Sides, Is.EqualTo(2));
                Assert.That(panel.Counted(0, 0), Is.EqualTo(0));
                for (int i = 0; i < 300 && !panel.Settled; i++)
                {
                    panel.Tick(0.02f);
                }

                Assert.That(panel.Settled, Is.True);
                Assert.That(panel.Counted(0, 0), Is.EqualTo(60));
                Assert.That(panel.Counted(0, 1), Is.EqualTo(90));
                Assert.That(panel.Comparison.Rows[0].Better, Is.EqualTo(1));
                Assert.That(panel.GetComponentsInChildren<Text>(true).Length > 0, Is.EqualTo(names));
            }
            finally
            {
                SymbolNames.Shown = before;
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void OverallWinner_AndCategoryWins_ComputeCorrectMvpAndTies()
        {
            var stats = new StageStats();
            stats.MarkJoined(0);
            stats.MarkJoined(1);

            // P1 wins DamageTaken (20 < 80), TimesDown (0 < 1), Parries (1 > 0) = 3 wins.
            // P2 wins DamageDone (200 > 120), EnemiesBeaten (4 > 2) = 2 wins.
            stats.RecordDamageDone(0, 120f, defeated: true);
            stats.RecordDamageDone(0, 0f, defeated: true);
            stats.RecordDamageDone(1, 200f, defeated: true);
            stats.RecordDamageDone(1, 0f, defeated: true);
            stats.RecordDamageDone(1, 0f, defeated: true);
            stats.RecordDamageDone(1, 0f, defeated: true);
            stats.RecordDamageTaken(0, 20f, down: false);
            stats.RecordDamageTaken(1, 80f, down: true);
            stats.RecordParry(0);

            StageStatsSnapshot snap = stats.Snapshot();
            Assert.That(snap.CategoryWins(0), Is.EqualTo(3));
            Assert.That(snap.CategoryWins(1), Is.EqualTo(2));
            Assert.That(snap.OverallWinner(), Is.EqualTo(0));

            // Tie case: both players have equal category wins -> OverallWinner == -1.
            var tie = new StageStats();
            tie.MarkJoined(0);
            tie.MarkJoined(1);
            tie.RecordDamageDone(0, 100f, defeated: true);
            tie.RecordDamageDone(1, 50f, defeated: false);
            tie.RecordDamageTaken(0, 50f, down: true);
            tie.RecordDamageTaken(1, 10f, down: false);
            StageStatsSnapshot tieSnap = tie.Snapshot();
            Assert.That(tieSnap.CategoryWins(0), Is.EqualTo(2));
            Assert.That(tieSnap.CategoryWins(1), Is.EqualTo(2));
            Assert.That(tieSnap.OverallWinner(), Is.EqualTo(-1));
        }

        [Test]
        public void SummaryPanel_ShowsStageCollectibleRatio_AndShowsNoneWhenStageHasZeroCollectibles()
        {
            var stats = new StageStats();
            stats.MarkJoined(0);
            stats.RecordFind(0);

            var canvas = new GameObject("TestCanvas", typeof(RectTransform));
            try
            {
                RectTransform awakeningPanel = StageStatsCard.Build(canvas.transform, stats.Snapshot(stageScene: Echo.Menus.SceneNames.Awakening, stageCollectibleTotal: 3));
                Text[] awLabels = awakeningPanel.GetComponentsInChildren<Text>(true);
                Assert.That(System.Array.Exists(awLabels, l => l.text == "1 / 3"), Is.True, "One of three found.");

                var arenaStats = new StageStats();
                arenaStats.MarkJoined(0);
                RectTransform arenaPanel = StageStatsCard.Build(canvas.transform, arenaStats.Snapshot(stageScene: Echo.Menus.SceneNames.Arena, stageCollectibleTotal: 0));
                Text[] arenaLabels = arenaPanel.GetComponentsInChildren<Text>(true);
                Assert.That(System.Array.Exists(arenaLabels, l => l.text == "None"), Is.True, "Arena with 0 collectibles displays None rather than missing count.");
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
