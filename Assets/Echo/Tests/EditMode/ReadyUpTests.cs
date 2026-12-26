using Echo.Session;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>The pages between two stages: nothing goes on until everybody who can press has pressed.</summary>
    public class ReadyUpTests
    {
        static ReadyUp Two()
        {
            var ready = new ReadyUp(2, 0.4f);
            ready.SetHere(0, true);
            ready.SetHere(1, true);
            return ready;
        }

        static bool TickFor(ReadyUp ready, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.1f)
            {
                ready.Tick(0.1f);
            }

            return ready.Done;
        }

        [Test]
        public void NobodyOrOnlyOneReady_ItWaits_BothReady_ItGoesOnAfterTheBeat()
        {
            ReadyUp ready = Two();
            Assert.That(TickFor(ready, 60f), Is.False);
            ready.Toggle(1);
            Assert.That(TickFor(ready, 60f), Is.False);
            ready.Toggle(0);
            Assert.That(ready.Tick(0.1f), Is.False, "A beat to see it.");
            Assert.That(TickFor(ready, 0.5f), Is.True);
        }

        [Test]
        public void PressingAgain_TakesItBack_EvenDuringTheBeat()
        {
            ReadyUp ready = Two();
            ready.Toggle(0);
            ready.Toggle(1);
            ready.Tick(0.3f);
            ready.Toggle(1);
            Assert.That(ready.IsReady(1), Is.False);
            Assert.That(TickFor(ready, 5f), Is.False);
            ready.Toggle(1);
            Assert.That(ready.Tick(0.3f), Is.False, "The beat starts anew.");
            Assert.That(ready.Tick(0.3f), Is.True);
            Assert.That(ready.Toggle(0), Is.False, "Too late.");
        }

        [Test]
        public void SomebodyWithoutADevice_HoldsNobodyUp_AndIsAskedAnewWhenBack()
        {
            ReadyUp ready = Two();
            ready.Toggle(0);
            ready.SetHere(1, false);
            Assert.That(ready.Toggle(1), Is.False);
            Assert.That(TickFor(ready, 0.6f), Is.True);

            ready = Two();
            ready.Toggle(0);
            ready.Toggle(1);
            ready.SetHere(1, false);
            ready.SetHere(1, true);
            Assert.That(TickFor(ready, 2f), Is.False);
        }

        [Test]
        public void NobodyThereAtAll_ItWaits()
        {
            var ready = new ReadyUp(1, 0f);
            Assert.That(TickFor(ready, 10f), Is.False);
            ready.SetHere(0, true);
            ready.Toggle(0);
            Assert.That(ready.Tick(0.1f), Is.True);
        }

        [Test]
        public void Comparison_KnowsTheBetterSideOfEveryRow_AndWhoIsAhead()
        {
            var stats = new StageStats();
            stats.MarkJoined(0);
            stats.MarkJoined(1);
            stats.RecordDamageDone(0, 60f, false);
            stats.RecordDamageDone(1, 90f, true);
            stats.RecordDamageTaken(0, 40f, false);
            var both = new StageComparison(stats.Snapshot());
            Assert.That(both.Two, Is.True);
            Assert.That(both.Rows.Count, Is.EqualTo(7));
            Assert.That(both.Rows[0].Better, Is.EqualTo(1), "More dealt.");
            Assert.That(both.Rows[0].Share(1), Is.EqualTo(1f));
            Assert.That(both.Rows[0].Share(0), Is.EqualTo(60f / 90f).Within(0.01f));
            Assert.That(both.Rows[1].Better, Is.EqualTo(1), "Less taken.");
            Assert.That(both.Rows[3].Better, Is.EqualTo(-1), "Nobody fell.");
            Assert.That(both.Ahead(1), Is.True);
            Assert.That(both.Ahead(0), Is.False);

            var solo = new StageStats();
            solo.MarkJoined(0);
            solo.RecordDamageDone(0, 60f, false);
            var alone = new StageComparison(solo.Snapshot());
            Assert.That(alone.Rows.Count, Is.EqualTo(7), "The same rows alone.");
            Assert.That(alone.Rows[0].Better, Is.EqualTo(-1), "Compared with nothing.");
            Assert.That(alone.Ahead(0), Is.True);
        }
    }
}
