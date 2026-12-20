using System;
using Echo.Combat;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class HealthTests
    {
        [Test]
        public void Damage_ReducesAndKillsExactlyOnce()
        {
            var health = new Health(40f);

            Assert.That(health.Damage(25f), Is.False);
            Assert.That(health.Current, Is.EqualTo(15f));
            Assert.That(health.Damage(25f), Is.True, "This hit kills.");
            Assert.That(health.Current, Is.EqualTo(0f));
            Assert.That(health.Damage(25f), Is.False, "Already dead.");
            Assert.That(health.IsDead, Is.True);
        }

        [Test]
        public void Restore_RefillsAndRevives()
        {
            var health = new Health(10f);
            health.Damage(10f);

            health.Restore();

            Assert.That(health.IsDead, Is.False);
            Assert.That(health.Fraction, Is.EqualTo(1f));
        }

        [Test]
        public void NonPositiveDamage_IsIgnored()
        {
            var health = new Health(10f);
            health.Damage(-5f);

            Assert.That(health.Current, Is.EqualTo(10f));
        }

        [Test]
        public void NonPositiveMax_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Health(0f));
        }
    }
}
