using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class PartLightTests
    {
        const float Step = 1f / 60f;
        HitZonesConfig _config;
        PartLight _light;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<HitZonesConfig>();
            _light = new PartLight(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>The brightest it gets in this time.</summary>
        float Run(float seconds, bool open, bool wide, bool near = false, float worn = 0f)
        {
            float most = 0f;
            for (float t = 0f; t < seconds; t += Step)
            {
                _light.Tick(Step, open, wide, near, worn);
                most = Mathf.Max(most, _light.Bright);
            }

            return most;
        }

        [Test]
        public void ShutPart_GivesNoLight()
        {
            Assert.That(Run(3f, open: false, wide: false, near: true, worn: 1f), Is.Zero);
        }

        [Test]
        public void Opening_FlaresOnce_ThenOnlyBreathes()
        {
            float flare = Run(_config.FlareTime, open: true, wide: true);
            float after = Run(4f, open: true, wide: true);
            Assert.That(flare, Is.GreaterThan(1.5f), "It can't be missed as it opens.");
            Assert.That(after, Is.InRange(0.95f, 1.05f), "Then it is only as bright as an open part.");
            Assert.That(_light.Bright, Is.GreaterThan(0.6f), "It never goes out while it is open.");
        }

        [Test]
        public void PartThatIsNeverCovered_ShinesLessThanAnOpening_AndDoesNotFlare()
        {
            float covered = Run(4f, open: true, wide: false);
            Assert.That(covered, Is.InRange(0.3f, 0.5f));
            Assert.That(_light.Open, Is.EqualTo(_config.Guarded).Within(1e-4f));
        }

        [Test]
        public void ItSaysOnce_ThatItOpensAndShuts()
        {
            int opened = 0, shut = 0;
            for (int i = 0; i < 180; i++)
            {
                _light.Tick(Step, i >= 30, i >= 60 && i < 120, false, 0f);
                opened += _light.JustOpened ? 1 : 0;
                shut += _light.JustShut ? 1 : 0;
            }

            Assert.That((opened, shut), Is.EqualTo((1, 1)));
        }

        [Test]
        public void OpeningAgainAndAgain_FlashesFewerThanThreeTimesInASecond()
        {
            int flares = 0;
            bool bright = false;
            for (int i = 0; i < 240; i++)
            {
                _light.Tick(Step, true, i % 12 < 6, false, 0f);
                bool now = _light.Bright > 1.3f;
                flares += now && !bright ? 1 : 0;
                bright = now;
            }

            Assert.That(flares, Is.LessThan(4 * 3), "Four seconds.");
        }

        [Test]
        public void SomebodyNear_AndAWornBoss_MakeItBrighter()
        {
            Run(2f, true, true);
            float alone = Run(_config.BreathTime, true, true);
            float near = Run(_config.BreathTime * 2f, true, true, near: true);
            float worn = Run(_config.BreathTime * 2f, true, true, near: true, worn: 1f);
            Assert.That(near, Is.GreaterThan(alone + 0.2f));
            Assert.That(worn, Is.GreaterThan(near + 0.2f));
        }

        [Test]
        public void Ring_RunsOutwardFromTheBlow_AndEnds()
        {
            var ring = new ShieldRing();
            Assert.That(ring.Runs, Is.False);
            ring.Strike(Vector3.one);
            float radius = 0f, bright = 2f;
            for (float t = 0f; t < _config.RingTime - Step; t += Step)
            {
                ring.Tick(Step, _config);
                Assert.That(ring.Radius(_config), Is.GreaterThan(radius));
                Assert.That(ring.Bright(_config), Is.LessThanOrEqualTo(bright));
                radius = ring.Radius(_config);
                bright = ring.Bright(_config);
            }

            Assert.That(radius, Is.GreaterThan(_config.RingReach * 0.9f));
            ring.Tick(2f * Step, _config);
            Assert.That((ring.Runs, ring.Bright(_config)), Is.EqualTo((false, 0f)));
        }
    }
}
