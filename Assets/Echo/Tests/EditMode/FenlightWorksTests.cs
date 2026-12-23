using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The rules of Fenlight's one flame, and of its sluice.</summary>
    public class FenlightWorksTests
    {
        const float Step = 1f / 60f;

        FenlightConfig _config;
        FlameWork _flame;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<FenlightConfig>();
            _flame = new FlameWork(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Pass(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                _flame.Tick(Step);
            }
        }

        bool Stand(int who, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                _flame.Tick(Step);
                if (_flame.Offer(who, Step))
                {
                    return true;
                }
            }

            return false;
        }

        void Take(int who) => Assert.That(Stand(who, 2f), Is.True);

        // ---- the flame -----------------------------------------------------------------------------------------------------

        [Test]
        public void WhoeverStaysAtTheFire_TakesIt()
        {
            Assert.That(_flame.Offer(0, Step), Is.False, "Not in passing.");
            Take(0);
            Assert.That(_flame.Phase, Is.EqualTo(FlamePhase.Carried));
            Assert.That(_flame.Bearer, Is.Zero);
        }

        [Test]
        public void Thrown_ItIsCaughtByTheOther_NeverByTheSame()
        {
            Take(0);
            _flame.Throw();
            Assert.That(_flame.Catch(0), Is.False);
            Assert.That(_flame.Catch(1), Is.True);
            Assert.That(_flame.Bearer, Is.EqualTo(1));
            Assert.That(_flame.Catches, Is.EqualTo(1));
        }

        [Test]
        public void OnTheGround_ItBurnsOnlySoLong_AndThenAFireGivesAnother()
        {
            Take(0);
            _flame.Lie();
            Pass(_config.BurnTime * 0.5f);
            Assert.That(_flame.Life, Is.EqualTo(0.5f).Within(0.02f));
            Pass(_config.BurnTime * 0.5f + 0.1f);
            Assert.That(_flame.Phase, Is.EqualTo(FlamePhase.Out));
            Assert.That(_flame.Losses, Is.EqualTo(1));
            Pass(_config.OutTime + 0.1f);
            Assert.That(_flame.Phase, Is.EqualTo(FlamePhase.Home));
        }

        [Test]
        public void SetDown_ItIsNotTakenUpAgainAtOnce_ByTheSame()
        {
            Take(0);
            _flame.Lie();
            Assert.That(Stand(0, _config.RestTime * 0.7f), Is.False);
            Assert.That(Stand(1, _config.TakeTime + 0.1f), Is.True, "The other may.");
        }

        [Test]
        public void WaterPutsItOut_UnlessASecondLanternIsRoundIt_Once()
        {
            Take(0);
            _flame.Spare = true;
            Assert.That(_flame.Drench(), Is.False);
            Assert.That(_flame.Bearer, Is.Zero);
            Assert.That(_flame.Drench(), Is.True);
            Assert.That(_flame.Phase, Is.EqualTo(FlamePhase.Out));
            Assert.That(_flame.Bearer, Is.EqualTo(-1));
        }

        [Test]
        public void Snuffwings_EatIt_TouchByTouch_AndAFireMakesUpForIt()
        {
            Take(0);
            Assert.That(_flame.Touch(), Is.False);
            Assert.That(_flame.Strength, Is.EqualTo(_config.Touches - 1));
            Assert.That(_flame.Touch(), Is.False, "Two at once count as one.");
            _flame.Kindle();
            Assert.That(_flame.Strength, Is.EqualTo(_config.Touches));
            for (int i = 0; i < _config.Touches; i++)
            {
                Pass(_config.TouchRest + 0.1f);
                Assert.That(_flame.Touch(), Is.EqualTo(i == _config.Touches - 1));
            }

            Assert.That(_flame.Phase, Is.EqualTo(FlamePhase.Out));
        }

        [Test]
        public void Alone_ItLastsLonger()
        {
            _flame.Alone = true;
            Assert.That(_flame.BurnTime, Is.GreaterThan(_config.BurnTime));
            Assert.That(_flame.Full, Is.GreaterThan(_config.Touches));
        }

        // ---- the sluice ----------------------------------------------------------------------------------------------------------

        [Test]
        public void TheSluice_OpensOnlyWithBothWheelsHome_AndStaysOpen()
        {
            var work = new LagoonWork(2, 1f, 2f) { Hold = 0.5f };
            for (int i = 0; i < 120; i++)
            {
                Assert.That(work.Tick(Step, new[] { true, false }), Is.False);
            }

            Assert.That(work.Turned(0), Is.EqualTo(1f));
            Assert.That(work.IsOpen, Is.False);
            bool opened = false;
            for (int i = 0; i < 70; i++)
            {
                opened |= work.Tick(Step, new[] { true, true });
            }

            Assert.That(opened, Is.True);
            for (int i = 0; i < 130; i++)
            {
                work.Tick(Step, new[] { false, false });
            }

            Assert.That(work.IsHigh, Is.True);
            Assert.That(work.Level, Is.EqualTo(1f));
        }

        [Test]
        public void AWheelLeftAlone_HoldsAWhile_ThenRunsBack()
        {
            var work = new LagoonWork(2, 1f, 2f) { Hold = 0.5f };
            bool[] at = { true, false }, gone = { false, false };
            for (int i = 0; i < 61; i++)
            {
                work.Tick(Step, at);
            }

            for (int i = 0; i < 25; i++)
            {
                work.Tick(Step, gone);
            }

            Assert.That(work.Turned(0), Is.EqualTo(1f));
            for (int i = 0; i < 200; i++)
            {
                work.Tick(Step, gone);
            }

            Assert.That(work.Turned(0), Is.Zero);
        }
    }
}
