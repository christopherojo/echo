using Echo.Greenwood;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class TimberCutsTests
    {
        [Test]
        public void Together_EitherHalfTakesOnlyItsShare()
        {
            var cuts = new TimberCuts();
            Assert.That(cuts.Take(-1f, 4, true), Is.EqualTo(0));
            Assert.That(cuts.Take(-1f, 4, true), Is.EqualTo(0));
            Assert.That(cuts.Take(-1f, 4, true), Is.EqualTo(-1), "The other half is still whole.");
            Assert.That(cuts.IsThrough(4, true), Is.False);
            Assert.That(cuts.Take(1f, 4, true), Is.EqualTo(1));
            Assert.That(cuts.Take(1f, 4, true), Is.EqualTo(1));
            Assert.That((cuts.IsThrough(4, true), cuts.Total), Is.EqualTo((true, 4)));
        }

        [Test]
        public void Alone_ItIsAllTheSameWhere()
        {
            var cuts = new TimberCuts();
            for (int i = 0; i < 3; i++)
            {
                Assert.That(cuts.IsThrough(3, false), Is.False);
                Assert.That(cuts.Take(1f, 3, false), Is.EqualTo(1));
            }

            Assert.That(cuts.IsThrough(3, false), Is.True);
        }

        [Test]
        public void AStrokeInItsMiddle_GoesWhereFewerHaveGone()
        {
            var cuts = new TimberCuts();
            cuts.Take(-1f, 4, true);
            Assert.That(cuts.Take(0f, 4, true), Is.EqualTo(1));
        }

        [Test]
        public void WhenTheOtherOneLeaves_WhatWasCutStillCounts()
        {
            var cuts = new TimberCuts();
            cuts.Take(-1f, 4, true);
            cuts.Take(-1f, 4, true);
            Assert.That(cuts.IsThrough(4, true), Is.False);
            cuts.Take(-1f, 3, false);
            Assert.That(cuts.IsThrough(3, false), Is.True);
        }
    }
}
