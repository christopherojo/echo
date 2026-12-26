using Echo.Capital;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>The second group at the capital's places: once, for two, and never on somebody who has only just come back.</summary>
    public sealed class SecondWaveRuleTests
    {
        const float Step = 0.1f;

        SecondWaveRule _rule;

        [SetUp]
        public void SetUp() => _rule = new SecondWaveRule(3);

        /// <summary>How often they are called in so many seconds.</summary>
        int Calls(float seconds, bool arrived = true, int left = 0, int others = 0, bool together = true, bool unhurt = true, bool open = true)
        {
            int calls = 0;
            for (float t = 0f; t < seconds; t += Step)
            {
                calls += _rule.Tick(Step, arrived, left, others, together, unhurt, open) ? 1 : 0;
            }

            return calls;
        }

        [Test]
        public void TheyComeOnce_WhenOneOfTheFirstIsLeft()
        {
            Assert.That(Calls(10f, left: 2), Is.Zero, "Two are still up.");
            Assert.That(Calls(10f, left: 1), Is.EqualTo(1));
            Assert.That(Calls(10f), Is.Zero, "Not again.");
        }

        [Test]
        public void Alone_NobodyComes() => Assert.That(Calls(20f, together: false), Is.Zero);

        [Test]
        public void NeverMoreThanFiveAtOnce()
        {
            Assert.That(Calls(10f, left: 1, others: 2), Is.Zero);
            Assert.That(Calls(10f, left: 1, others: 1), Is.EqualTo(1));
        }

        [Test]
        public void NotWhileSomebodyLiesDown_NorRightAfterTheyAreBack()
        {
            Assert.That(Calls(10f, unhurt: false), Is.Zero);
            Assert.That(Calls(2.5f), Is.Zero, "They get their breath first.");
            Assert.That(Calls(2f), Is.EqualTo(1));
        }

        [Test]
        public void NotWhereSomebodyStands_AndNotFarFromEverybody()
        {
            Assert.That(Calls(10f, open: false), Is.Zero);
            Assert.That(Calls(1f), Is.EqualTo(1));
        }

        [Test]
        public void AfterAWipe_TheyComeBehindTheFirstOnceMore()
        {
            Assert.That(Calls(5f), Is.EqualTo(1));
            Assert.That(Calls(1f, arrived: false), Is.Zero);
            Assert.That(Calls(5f), Is.EqualTo(1));
        }
    }
}
