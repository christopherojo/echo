using Echo.World;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>The twin bells' rule: both must sound at once, and a miss costs only the try.</summary>
    public class PairedBellsTests
    {
        const float RingTime = 0.8f;

        [Test]
        public void StrikesWithinOneRing_OpenIt_ForGood()
        {
            var bells = new PairedBells(RingTime);
            Assert.That(bells.Strike(0), Is.False);
            bells.Tick(0.7f);
            Assert.That(bells.IsOpen, Is.False);
            Assert.That(bells.Strike(1), Is.True);
            bells.Tick(60f);
            Assert.That(bells.IsOpen, Is.True);
            Assert.That(bells.Sounding(0), Is.EqualTo(1f));
            Assert.That(bells.Strike(0), Is.False, "Opens once.");
            Assert.That(bells.Misses, Is.Zero);
        }

        [Test]
        public void TooLate_IsAMissEach_AndTheNextTryIsANewOne()
        {
            var bells = new PairedBells(RingTime);
            bells.Strike(0);
            bells.Tick(0.5f);
            bells.Tick(0.4f);
            Assert.That(bells.Sounding(0), Is.Zero);
            Assert.That(bells.Misses, Is.EqualTo(1));
            Assert.That(bells.Strike(1), Is.False);
            bells.Tick(0.9f);
            Assert.That(bells.Misses, Is.EqualTo(2));
            bells.Tick(5f);
            Assert.That(bells.Misses, Is.EqualTo(2), "Silence is not a miss.");
            bells.Strike(1);
            Assert.That(bells.Strike(0), Is.True);
        }

        [Test]
        public void OneBellTwice_OnlyStartsItsRingOver()
        {
            var bells = new PairedBells(RingTime);
            bells.Strike(0);
            bells.Tick(0.6f);
            Assert.That(bells.Sounding(0), Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(bells.Strike(0), Is.False);
            Assert.That(bells.Sounding(0), Is.EqualTo(1f));
            bells.Tick(0.6f);
            Assert.That(bells.Strike(1), Is.True, "Counted from the last strike.");
        }
    }
}
