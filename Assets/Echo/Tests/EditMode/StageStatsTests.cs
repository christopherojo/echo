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
            stats.RecordGoldenHare(1);

            StageStatsSnapshot snap = stats.Snapshot();
            Assert.That(snap.TwoPlayers, Is.True);
            Assert.That(snap.Players[0].DamageDone, Is.EqualTo(42));
            Assert.That(snap.Players[0].DamageTaken, Is.EqualTo(20));
            Assert.That(snap.Players[0].EnemiesBeaten, Is.EqualTo(1));
            Assert.That(snap.Players[0].TimesDown, Is.EqualTo(0));
            Assert.That(snap.Players[0].PartnersHelpedUp, Is.EqualTo(1));
            Assert.That(snap.Players[0].GoldenHares, Is.EqualTo(0));

            Assert.That(snap.Players[1].DamageDone, Is.EqualTo(130));
            Assert.That(snap.Players[1].DamageTaken, Is.EqualTo(100));
            Assert.That(snap.Players[1].EnemiesBeaten, Is.EqualTo(2));
            Assert.That(snap.Players[1].TimesDown, Is.EqualTo(1));
            Assert.That(snap.Players[1].PartnersHelpedUp, Is.EqualTo(0));
            Assert.That(snap.Players[1].GoldenHares, Is.EqualTo(1));

            Assert.That(snap.Leader(s => s.DamageDone), Is.EqualTo(1));
            Assert.That(snap.Leader(s => s.DamageTaken, lowerIsBetter: true), Is.EqualTo(0));
            Assert.That(snap.Leader(s => s.EnemiesBeaten), Is.EqualTo(1));
            Assert.That(snap.Leader(s => s.TimesDown, lowerIsBetter: true), Is.EqualTo(0));
            Assert.That(snap.Leader(s => s.PartnersHelpedUp), Is.EqualTo(0));
            Assert.That(snap.Leader(s => s.GoldenHares), Is.EqualTo(1));
        }

        [Test]
        public void SummaryPanel_BuildsSideBySideComparisonIncludingGoldenHaresSlot()
        {
            var stats = new StageStats();
            stats.MarkJoined(0);
            stats.MarkJoined(1);
            stats.RecordDamageDone(0, 60f, true);
            stats.RecordDamageDone(1, 90f, true);

            var canvas = new GameObject("TestCanvas", typeof(RectTransform));
            try
            {
                RectTransform panel = StageSummaryPanel.Build(canvas.transform, stats.Snapshot());
                Assert.That(panel, Is.Not.Null);
                Text[] labels = panel.GetComponentsInChildren<Text>(true);
                Assert.That(System.Array.Exists(labels, l => l.text == "Player 1"), Is.True);
                Assert.That(System.Array.Exists(labels, l => l.text == "Player 2"), Is.True);
                Assert.That(System.Array.Exists(labels, l => l.text == "Damage done"), Is.True);
                Assert.That(System.Array.Exists(labels, l => l.text == "Damage taken"), Is.True);
                Assert.That(System.Array.Exists(labels, l => l.text == "Enemies beaten"), Is.True);
                Assert.That(System.Array.Exists(labels, l => l.text == "Times down"), Is.True);
                Assert.That(System.Array.Exists(labels, l => l.text == "Partners helped up"), Is.True);
                Assert.That(System.Array.Exists(labels, l => l.text == "Golden hares"), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void OverallWinner_AndCategoryWins_ComputeCorrectMvpAndTies()
        {
            var stats = new StageStats();
            stats.MarkJoined(0);
            stats.MarkJoined(1);

            // P1 wins DamageTaken (20 < 80), TimesDown (0 < 1), PartnersHelpedUp (1 > 0) = 3 wins.
            // P2 wins DamageDone (200 > 120), EnemiesBeaten (4 > 2) = 2 wins.
            stats.RecordDamageDone(0, 120f, defeated: true);
            stats.RecordDamageDone(0, 0f, defeated: true);
            stats.RecordDamageDone(1, 200f, defeated: true);
            stats.RecordDamageDone(1, 0f, defeated: true);
            stats.RecordDamageDone(1, 0f, defeated: true);
            stats.RecordDamageDone(1, 0f, defeated: true);
            stats.RecordDamageTaken(0, 20f, down: false);
            stats.RecordDamageTaken(1, 80f, down: true);
            stats.RecordPartnerHelpedUp(0);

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
            stats.RecordGoldenHare(0);

            var canvas = new GameObject("TestCanvas", typeof(RectTransform));
            try
            {
                RectTransform awakeningPanel = StageSummaryPanel.Build(canvas.transform, stats.Snapshot(stageScene: Echo.Menus.SceneNames.Awakening, stageCollectibleTotal: 3));
                Text[] awLabels = awakeningPanel.GetComponentsInChildren<Text>(true);
                Assert.That(System.Array.Exists(awLabels, l => l.text == "1 / 3"), Is.True, "Awakening shows 1 / 3 Golden hares.");

                var arenaStats = new StageStats();
                arenaStats.MarkJoined(0);
                RectTransform arenaPanel = StageSummaryPanel.Build(canvas.transform, arenaStats.Snapshot(stageScene: Echo.Menus.SceneNames.Arena, stageCollectibleTotal: 0));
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
