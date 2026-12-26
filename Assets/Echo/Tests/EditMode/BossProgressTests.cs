using Echo.Bosses;
using Echo.Menus;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>Whoever loses begins a boss fight at its beginning; a testing switch keeps what was won (N215).</summary>
    public class BossProgressTests
    {
        static readonly float[] Forms = { 0.66f, 0.33f };

        [SetUp]
        [TearDown]
        public void Reset() => TestingCheats.Reset();

        [TestCase(1f, 1f)]
        [TestCase(0.67f, 1f)]
        [TestCase(0.66f, 0.66f)]
        [TestCase(0.34f, 0.66f)]
        [TestCase(0.33f, 0.33f)]
        [TestCase(0.01f, 0.33f)]
        public void WithForms_ThePointIsTheStartOfTheFormItWasIn(float left, float from)
        {
            Assert.That(BossProgress.LastPassed(left, Forms), Is.EqualTo(from));
        }

        [TestCase(0.76f, 1f)]
        [TestCase(0.75f, 0.75f)]
        [TestCase(0.51f, 0.75f)]
        [TestCase(0.4f, 0.5f)]
        [TestCase(0.02f, 0.25f)]
        public void WithoutForms_ItIsTheLastQuarterThatWasPassed(float left, float from)
        {
            Assert.That(BossProgress.LastPassed(left), Is.EqualTo(from));
            Assert.That(BossProgress.LastPassed(left, new float[0]), Is.EqualTo(from));
        }

        [Test]
        public void TheOrderOfTheForms_AndABlowThatStopsJustAboveOne_MakeNoDifference()
        {
            Assert.That(BossProgress.LastPassed(0.2f, new[] { 0.33f, 0.66f }), Is.EqualTo(0.33f));
            Assert.That(BossProgress.LastPassed(0.6601f, Forms), Is.EqualTo(0.66f));
        }

        [Test]
        public void ABossThatIsDone_HasNoPointToGoOnFrom()
        {
            Assert.That(BossProgress.LastPassed(0f, Forms), Is.EqualTo(1f));
        }

        [Test]
        public void AfterALoss_ItBeginsWhole_AndOnlyWithTheSwitchAtThePoint()
        {
            var progress = new BossProgress(Forms);
            Assert.That(progress.Start, Is.EqualTo(1f));
            progress.Lost(0.5f);
            Assert.That(progress.Start, Is.EqualTo(1f));
            TestingCheats.KeepBossProgress = true;
            Assert.That(progress.Start, Is.EqualTo(0.66f), "Also when the switch is set after the loss.");
            progress.Lost(0.66f);
            Assert.That(progress.Start, Is.EqualTo(0.66f), "Lost again without a blow: no further back.");
            progress.Lost(0.2f);
            Assert.That(progress.Start, Is.EqualTo(0.33f));
            TestingCheats.KeepBossProgress = false;
            Assert.That(progress.Start, Is.EqualTo(1f));
        }

        [Test]
        public void TheSwitch_MakesNoDifferenceBeforeTheFirstLoss()
        {
            TestingCheats.KeepBossProgress = true;
            Assert.That(new BossProgress(Forms).Start, Is.EqualTo(1f));
        }
    }
}
