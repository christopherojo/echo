using Echo.Enemies;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class DyingTests
    {
        [TestCase(0.6f, 0.28f)]
        [TestCase(1.5f, 0.365f)]
        [TestCase(2.6f, 0.45f)]
        public void TheMany_ShowABitOfTheirOwnDeath_TheTallOnesMore(float height, float seen)
        {
            Dying dying = Dying.Breaking(height);

            Assert.That(dying.BreaksAt, Is.EqualTo(seen).Within(1e-3f));
            Assert.That(dying.Motion.Clip, Is.EqualTo(EnemyMotions.Death));
            Assert.That(dying.Motion.Duration, Is.EqualTo(seen * 2f).Within(1e-3f), "Half of the take, which is all of the falling.");
        }

        [Test]
        public void AGuard_GoesDownWhole_AndLiesThereBeforeItBreaks([Values] bool large)
        {
            Dying dying = Dying.Kneeling(large);

            Assert.That(dying.Motion.Clip, Is.EqualTo(EnemyMotions.Death));
            Assert.That(dying.BreaksAt, Is.GreaterThan(dying.Motion.Duration));
            Assert.That(dying.DownAt, Is.LessThan(dying.Motion.Duration));
        }
    }
}
