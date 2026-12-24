using Echo.Menus;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class TestingCheatsTests
    {
        [SetUp]
        [TearDown]
        public void Reset() => TestingCheats.Reset();

        [Test]
        public void Defaults_AreAllNeutralOff()
        {
            Assert.That(TestingCheats.Invincible, Is.False);
            Assert.That(TestingCheats.AutoFullHeal, Is.False);
            Assert.That(TestingCheats.InstantRespawn, Is.False);
            Assert.That(TestingCheats.NoCooldown, Is.False);
            Assert.That(TestingCheats.EffectiveDamageDealtMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.EffectiveDamageTakenMultiplier, Is.EqualTo(1f));
        }

        [Test]
        public void MultipliersAndInvincibility_StepAndResetCleanly()
        {
            TestingCheats.StepDamageDealt(1);
            Assert.That(TestingCheats.DamageDealtMultiplier, Is.EqualTo(2f));
            TestingCheats.StepDamageDealt(1);
            Assert.That(TestingCheats.DamageDealtMultiplier, Is.EqualTo(5f));

            TestingCheats.StepDamageTaken(1);
            Assert.That(TestingCheats.DamageTakenMultiplier, Is.EqualTo(0.5f));
            Assert.That(TestingCheats.EffectiveDamageTakenMultiplier, Is.EqualTo(0.5f));

            TestingCheats.Invincible = true;
            Assert.That(TestingCheats.EffectiveDamageTakenMultiplier, Is.EqualTo(0f));

            TestingCheats.Reset();
            Assert.That(TestingCheats.DamageDealtMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.DamageTakenMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.Invincible, Is.False);
        }
    }
}
