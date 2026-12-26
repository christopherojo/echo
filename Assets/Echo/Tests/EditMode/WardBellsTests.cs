using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class WardBellsTests
    {
        const int West = 0, East = 1;
        const int One = 0, Two = 1;

        GuardLordConfig _config;
        WardBells _bells;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GuardLordConfig>();
            _bells = new WardBells(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void Alone_BothSilentAtOnceBreakIt()
        {
            Assert.That(_bells.Strike(West, One), Is.EqualTo(WardStroke.Silenced));
            _bells.Tick(_config.BellQuietTime * 0.9f);
            Assert.That(_bells.Strike(East, One), Is.EqualTo(WardStroke.Broken));
        }

        [Test]
        public void Alone_TooLateIsTooLate_AndTheLightHasComeBack()
        {
            _bells.Strike(West, One);
            _bells.Tick(_config.BellQuietTime * 0.5f);
            Assert.That(_bells.Back(West), Is.EqualTo(0.5f).Within(0.01f));
            _bells.Tick(_config.BellQuietTime * 0.6f);
            Assert.That(_bells.IsSilent(West), Is.False);
            Assert.That(_bells.Strike(East, One), Is.EqualTo(WardStroke.Silenced));
        }

        [Test]
        public void Together_OnePlayerAtBothBellsOnlyWakesTheFirst()
        {
            _bells.Together = true;
            for (int i = 0; i < 6; i++)
            {
                Assert.That(_bells.Strike(i % 2, One), Is.EqualTo(WardStroke.Silenced));
                Assert.That(_bells.IsSilent(1 - i % 2), Is.False);
                _bells.Tick(0.1f);
            }
        }

        [Test]
        public void Together_EachAtABellAtNearlyTheSameMoment_AndAgain()
        {
            _bells.Together = true;
            _bells.Strike(West, One);
            _bells.Tick(_config.TogetherQuietTime + 0.01f);
            Assert.That(_bells.Strike(East, Two), Is.EqualTo(WardStroke.Silenced), "Too late.");
            _bells.Tick(_config.TogetherQuietTime * 0.8f);
            Assert.That(_bells.Strike(West, One), Is.EqualTo(WardStroke.Cracked));
            Assert.That(_bells.Cracks, Is.EqualTo(1));

            // They don't answer for a moment: a wave has to be jumped in between.
            Assert.That(_bells.Strike(East, Two), Is.EqualTo(WardStroke.Nothing));
            _bells.Tick(_config.TogetherRest + 0.01f);
            Assert.That(_bells.Strike(East, Two), Is.EqualTo(WardStroke.Silenced));
            _bells.Tick(0.2f);
            Assert.That(_bells.Strike(West, One), Is.EqualTo(WardStroke.Broken));
        }

        [Test]
        public void StrikingASilentBellKeepsItSilentNoLonger()
        {
            _bells.Strike(West, One);
            _bells.Tick(_config.BellQuietTime * 0.7f);
            Assert.That(_bells.Strike(West, One), Is.EqualTo(WardStroke.Nothing));
            _bells.Tick(_config.BellQuietTime * 0.4f);
            Assert.That(_bells.IsSilent(West), Is.False);
        }

        [Test]
        public void WithAPartnerDownTheRuleForOneHolds()
        {
            _bells.Together = true;
            _bells.Strike(West, One);
            _bells.Strike(East, Two);
            _bells.Together = false;
            _bells.Tick(_config.TogetherRest + 0.01f);
            _bells.Strike(West, One);
            _bells.Tick(1.8f);
            Assert.That(_bells.Strike(East, One), Is.EqualTo(WardStroke.Broken));
        }

        [Test]
        public void ANewWardStartsWhole()
        {
            _bells.Together = true;
            _bells.Strike(West, One);
            _bells.Strike(East, Two);
            _bells.Reset();
            Assert.That(_bells.Cracks, Is.Zero);
            Assert.That(_bells.IsSilent(West) || _bells.IsSilent(East), Is.False);
        }
    }
}
