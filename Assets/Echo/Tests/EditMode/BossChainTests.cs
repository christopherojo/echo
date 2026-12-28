using Echo.Bosses;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>One to five attacks in a row, and what ends them.</summary>
    public class BossChainTests
    {
        static BossChain Of(params float[] chances)
        {
            var chain = new BossChain();
            chain.Set(chances, beat: 0.2f, openMore: 0.25f);
            return chain;
        }

        [Test]
        public void WithoutADifficulty_EveryAttackStandsAlone()
        {
            var chain = new BossChain();
            for (float roll = 0f; roll <= 1f; roll += 0.1f)
            {
                chain.Attack(roll);
                Assert.That(chain.GoesOn, Is.False);
                Assert.That(chain.OpenShare, Is.EqualTo(1f));
            }
        }

        [TestCase(0f, 1)]
        [TestCase(0.19f, 1)]
        [TestCase(0.21f, 2)]
        [TestCase(0.5f, 3)]
        [TestCase(0.7f, 4)]
        [TestCase(0.99f, 5)]
        [TestCase(1f, 5)]
        public void ItsLength_IsDrawnByTheChances(float roll, int length)
        {
            BossChain chain = Of(1f, 1f, 1f, 1f, 1f);
            chain.Attack(roll);
            Assert.That(chain.Length, Is.EqualTo(length));
        }

        [Test]
        public void WhatNeverComes_IsNeverDrawn()
        {
            BossChain chain = Of(0f, 0f, 1f, 0f, 0f);
            foreach (float roll in new[] { 0f, 0.5f, 1f })
            {
                chain.End();
                chain.Attack(roll);
                Assert.That(chain.Length, Is.EqualTo(3));
            }
        }

        [Test]
        public void ARow_GoesOnUntilItsLastAttack_AndThenANewOneIsDrawn()
        {
            BossChain chain = Of(0f, 0f, 1f);
            Assert.That(chain.IsRunning, Is.False);
            chain.Attack(0f);
            Assert.That(chain.GoesOn && chain.IsRunning, Is.True);
            chain.Attack(0f);
            Assert.That(chain.GoesOn, Is.True);
            chain.Attack(0f);
            Assert.That(chain.GoesOn, Is.False, "That was the third.");
            chain.Attack(0f);
            Assert.That(chain.Begun, Is.EqualTo(1));
            Assert.That(chain.GoesOn, Is.True);
        }

        [Test]
        public void TheLongerTheRow_TheLongerItIsOpenAfterIt()
        {
            BossChain chain = Of(0f, 0f, 1f);
            chain.Attack(0f);
            Assert.That(chain.OpenShare, Is.EqualTo(1f));
            chain.Attack(0f);
            chain.Attack(0f);
            Assert.That(chain.OpenShare, Is.EqualTo(1.5f).Within(0.001f));
            chain.End();
            Assert.That(chain.OpenShare, Is.EqualTo(1.5f).Within(0.001f), "The boss asks when the row is already over.");
        }

        [Test]
        public void WhateverEndsIt_NothingFollows()
        {
            BossChain chain = Of(0f, 0f, 0f, 0f, 1f);
            chain.Attack(0f);
            chain.End();
            Assert.That(chain.GoesOn || chain.IsRunning, Is.False);
        }
    }
}
