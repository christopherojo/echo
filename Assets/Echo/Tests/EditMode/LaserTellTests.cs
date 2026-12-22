using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The shooter's star: a half-second glint, a tenth of a second of spin-up, the shot, then gone.</summary>
    public class LaserTellTests
    {
        RangedEnemyConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<RangedEnemyConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void TheTellFitsInsideTheAim()
        {
            Assert.That(_config.GlintTime, Is.EqualTo(0.5f));
            Assert.That(_config.FlareTime, Is.EqualTo(0.1f));
            Assert.That(_config.AimTime, Is.GreaterThanOrEqualTo(_config.GlintTime + _config.FlareTime));
        }

        [Test]
        public void NothingShowsBeforeTheGlint()
        {
            Assert.That(LaserTell.At(_config.GlintTime + _config.FlareTime + 0.01f, _config).Size, Is.EqualTo(0f));
        }

        [Test]
        public void TheGlintStaysSmall_ThenSpinsUpToFullSize()
        {
            for (float t = _config.GlintTime + _config.FlareTime; t > _config.FlareTime; t -= 0.01f)
            {
                Assert.That(LaserTell.At(t, _config).Size, Is.LessThan(0.45f), $"{t} s before the shot.");
            }

            StarPose glint = LaserTell.At(_config.FlareTime + 0.001f, _config);
            StarPose full = LaserTell.At(0.0001f, _config);
            Assert.That(full.Size, Is.GreaterThan(0.95f));
            Assert.That(full.Spin - glint.Spin, Is.GreaterThan(180f), "It spins as it opens.");
        }

        [Test]
        public void AfterTheShot_ItCollapsesWithTheBeam()
        {
            float beam = _config.LaserActiveTime + _config.LaserFadeTime;
            Assert.That(LaserTell.At(-beam * 0.5f, _config).Size, Is.LessThan(0.4f));
            Assert.That(LaserTell.At(-beam, _config).Alpha, Is.EqualTo(0f));
        }

        [Test]
        public void TheBodySwells_SqueezesWithTheShot_AndSettles()
        {
            Assert.That(LaserTell.Swell(_config.AimTime, _config), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(LaserTell.Swell(0.0001f, _config), Is.EqualTo(1f + _config.ChargeSwell).Within(1e-2f));
            Assert.That(LaserTell.Swell(0f, _config), Is.LessThan(1f));
            Assert.That(LaserTell.Swell(-1f, _config), Is.EqualTo(1f).Within(1e-4f));
        }
    }
}
