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
    }
}
