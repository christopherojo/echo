using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class TideCycleTests
    {
        const float Step = 1f / 60f;
        const float Floor = 0.75f;
        const float Radius = 0.4f;

        DryTideConfig _config;
        TideCycle _tide;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<DryTideConfig>();
            _tide = new TideCycle(_config, Rect.MinMaxRect(9f, 375.5f, 15f, 383.5f), 8f, 16f, Floor);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        float Cycle => _config.WarningTime + _config.SweepTime + _config.FallTime + _config.DryTime;

        void Run(float seconds)
        {
            for (float t = 0f; t < seconds - Step * 0.5f; t += Step)
            {
                _tide.Tick(Step, wanted: true);
            }
        }

        /// <summary>Past the harmless first wave, to the start of the second one's crossing.</summary>
        void RunToTheSecondWave()
        {
            for (float t = 0f; t < Cycle * 2f && !(_tide.Sweeps == 1 && _tide.Phase == TidePhase.Sweeping); t += Step)
            {
                _tide.Tick(Step, wanted: true);
            }

            Assert.That(_tide.Phase, Is.EqualTo(TidePhase.Sweeping));
        }

        /// <summary>How often it catches someone standing here within this time.</summary>
        int Catches(Vector3 feet, float seconds)
        {
            int count = 0;
            for (float t = 0f; t < seconds; t += Step)
            {
                _tide.Tick(Step, wanted: true);
                count += _tide.Catches(feet, Radius) ? 1 : 0;
            }

            return count;
        }

        [Test]
        public void RisesOnlyWhileSomebodyIsNear()
        {
            for (float t = 0f; t < 5f; t += Step)
            {
                _tide.Tick(Step, wanted: false);
            }

            Assert.That(_tide.Phase, Is.EqualTo(TidePhase.Dry));
            Assert.That(_tide.Height, Is.Zero);
            Run(Step);
            Assert.That(_tide.Phase, Is.EqualTo(TidePhase.Rising));

            // They leave: this one still runs out, and no other follows.
            for (float t = 0f; t < Cycle * 3f; t += Step)
            {
                _tide.Tick(Step, wanted: false);
            }

            Assert.That(_tide.Phase, Is.EqualTo(TidePhase.Dry));
            Assert.That(_tide.Sweeps, Is.EqualTo(1));
        }

        [Test]
        public void TheFirstWaveOnlyShowsTheWay()
        {
            var middle = new Vector3(12f, Floor, 379f);
            Assert.That(Catches(middle, Cycle), Is.Zero);
            Assert.That(_tide.Sweeps, Is.EqualTo(1));
            Assert.That(Catches(middle, Cycle), Is.GreaterThan(0));
        }

        [Test]
        public void HitsOnlyWhileItCrossesAndOnlyAtItsCrest()
        {
            RunToTheSecondWave();
            Run(_config.SweepTime * 0.5f);
            float crest = _tide.CrestX;
            Assert.That(crest, Is.EqualTo(12f).Within(0.4f));
            Assert.That(_tide.Catches(new Vector3(crest, Floor, 379f), Radius), Is.True);
            Assert.That(_tide.Catches(new Vector3(crest + 2f, Floor, 379f), Radius), Is.False, "Still ahead of it.");
            Assert.That(_tide.Catches(new Vector3(crest - 2f, Floor, 379f), Radius), Is.False, "The foam behind it is harmless.");
            Run(_config.SweepTime * 0.5f + 2f * Step);
            Assert.That(_tide.Phase, Is.EqualTo(TidePhase.Falling));
            Assert.That(_tide.Catches(new Vector3(_tide.CrestX, Floor, 379f), Radius), Is.False);
        }

        [Test]
        public void ItRollsInFromTheSeaAndOutAgain_InOneMovement()
        {
            _tide.Tick(Step, wanted: true);
            Assert.That(_tide.Phase, Is.EqualTo(TidePhase.Rising));
            Assert.That(_tide.CrestX, Is.LessThan(8f - 3f), "It is first seen well outside.");
            float across = 8f / _config.SweepTime * Step, was = _tide.CrestX;
            while (_tide.Phase != TidePhase.Dry)
            {
                TidePhase phase = _tide.Phase;
                _tide.Tick(Step, wanted: true);
                if (_tide.Phase == TidePhase.Dry)
                {
                    break;
                }

                Assert.That(_tide.CrestX - was, Is.InRange(across * 0.35f, across * 1.05f), $"It neither stands nor jumps: {phase} at {_tide.PhaseTime:0.00}");
                was = _tide.CrestX;
            }

            Assert.That(was, Is.GreaterThan(16f + 2f), "And it goes on beyond the channel.");
        }

        [Test]
        public void NeverReachesTheLedges()
        {
            Run(Cycle);
            Assert.That(Catches(new Vector3(12f, Floor, 375.4f), Cycle * 2f), Is.Zero);
            Assert.That(Catches(new Vector3(12f, Floor, 383.6f), Cycle * 2f), Is.Zero);
        }

        [Test]
        public void AJumpClearsIt()
        {
            RunToTheSecondWave();
            Run(_config.SweepTime * 0.5f);
            Assert.That(_tide.Catches(new Vector3(_tide.CrestX, Floor + _config.CrestHeight + 0.05f, 379f), Radius), Is.False);
            Assert.That(_tide.Catches(new Vector3(_tide.CrestX, Floor + _config.CrestHeight - 0.05f, 379f), Radius), Is.True);
        }

        [Test]
        public void TheDryTimeIsLongEnoughToRunAcross()
        {
            const float runSpeed = 7f, channel = 8f;
            Assert.That(_config.DryTime + _config.WarningTime, Is.GreaterThan(channel / runSpeed * 2f), "Twice the time it takes.");
        }
    }
}
