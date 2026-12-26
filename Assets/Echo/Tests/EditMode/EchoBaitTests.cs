using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>How often a boss takes a planted echo for a player.</summary>
    public class EchoBaitTests
    {
        [Test]
        public void ItFallsForOne_ThenForNoneForAWhile_AndForLongerEachTime()
        {
            var bait = new EchoBait();
            Assert.That(bait.Tempts, Is.True);
            bait.Take(10f, 5f);
            bait.Tick(9.9f);
            Assert.That(bait.Tempts, Is.False);
            bait.Tick(0.2f);
            Assert.That(bait.Tempts, Is.True);
            bait.Take(10f, 5f);
            bait.Tick(14.9f);
            Assert.That(bait.Tempts, Is.False, "It has learned something.");
            bait.Tick(0.2f);
            Assert.That(bait.Tempts, Is.True);
            Assert.That(bait.Taken, Is.EqualTo(2));
            bait.Reset();
            Assert.That(bait.Taken, Is.Zero);
        }

        [Test]
        public void TheDarkerTheCourt_TheMoreTheCloaksShine()
        {
            var config = ScriptableObject.CreateInstance<HeronConfig>();
            Assert.That(config.CloaksWith(4), Is.Zero, "By lantern light nobody needs it.");
            for (int burning = 4; burning > 0; burning--)
            {
                Assert.That(config.CloaksWith(burning - 1), Is.GreaterThan(config.CloaksWith(burning)));
            }

            Assert.That(config.CloaksWith(0), Is.EqualTo(1f));
            Object.DestroyImmediate(config);
        }
    }
}
