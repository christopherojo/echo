using Echo.Arena;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The course of an endless fight: breath, wave, breath, until all are down.</summary>
    public class EndlessStateTests
    {
        const float Dt = 1f / 60f;

        EndlessConfig _config;
        EndlessState _state;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<EndlessConfig>();
            _state = new EndlessState(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <returns>How long it took until the next wave stepped out (s).</returns>
        float UntilWave(int players = 2)
        {
            for (float t = 0f; t < 30f; t += Dt)
            {
                _state.Tick(Dt, players, 0, allDown: false, ready: true);
                if (_state.WaveBegins)
                {
                    return t;
                }
            }

            Assert.Fail("No wave came");
            return 0f;
        }

        void Beat(int foes, bool boss = false)
        {
            for (int left = foes; left >= 0; left--)
            {
                _state.Tick(Dt, 2, left + 1, false, true);
                if (left > 0)
                {
                    _state.CountFoe();
                }
            }

            if (boss)
            {
                _state.CountBoss();
            }

            _state.Tick(Dt, 2, 0, false, true);
            Assert.That(_state.WaveEnds, Is.True);
        }

        [Test]
        public void NothingHappens_UntilItBegins()
        {
            _state.Tick(100f, 2, 0, allDown: true, ready: true);
            Assert.That(_state.Phase, Is.EqualTo(EndlessPhase.Waiting));
            Assert.That(_state.Begin(2), Is.True);
            Assert.That(_state.Begin(2), Is.False, "One runs already");
        }

        [Test]
        public void WaveFollowsWave_WithABreathBetween_LongerAfterABoss()
        {
            _state.Begin(2);
            Assert.That(UntilWave(), Is.EqualTo(_config.FirstBreath).Within(0.1f));
            Assert.That(_state.Reached, Is.EqualTo(1));
            Beat(3);
            Assert.That(_state.Wave, Is.EqualTo(2));
            Assert.That(_state.Reached, Is.EqualTo(1), "It has not come yet");
            Assert.That(UntilWave(), Is.EqualTo(_config.Breath).Within(0.1f));
            Beat(0, boss: true);
            Assert.That(UntilWave(), Is.EqualTo(_config.BreathAfterBoss).Within(0.1f));
            Assert.That(_state.Reached, Is.EqualTo(3));
            Assert.That(_state.Foes, Is.EqualTo(3));
            Assert.That(_state.Bosses, Is.EqualTo(1));
        }

        [Test]
        public void ABossThatFallsForLong_HasTakenItsBreathAlready_ButAShortOneIsLeft()
        {
            _state.Begin(2);
            UntilWave();
            _state.Tick(Dt, 2, 1, false, true);
            _state.CountBoss();
            for (float t = 0f; t < _config.BreathAfterBoss; t += Dt)
            {
                _state.Tick(Dt, 2, 1, false, true);
            }

            _state.Tick(Dt, 2, 0, false, true);
            Assert.That(_state.WaveEnds, Is.True);
            Assert.That(UntilWave(), Is.EqualTo(_config.Breath).Within(0.1f));
        }

        [Test]
        public void NoWaveComes_WhileTheStonesStillMove()
        {
            _state.Begin(2);
            for (float t = 0f; t < 20f; t += Dt)
            {
                _state.Tick(Dt, 2, 0, false, ready: false);
                Assert.That(_state.WaveBegins, Is.False);
            }

            _state.Tick(Dt, 2, 0, false, ready: true);
            Assert.That(_state.WaveBegins, Is.True);
        }

        [Test]
        public void AllDownAtOnce_EndsIt_ThenThePage_ThenTheStart()
        {
            _state.Begin(2);
            UntilWave();
            _state.Tick(Dt, 2, 3, allDown: true, ready: true);
            Assert.That(_state.RunEnds, Is.True);
            Assert.That(_state.Phase, Is.EqualTo(EndlessPhase.Fallen));
            float time = _state.Time;
            _state.CountFoe();
            float waited = 0f;
            while (!_state.PageComes && waited < 10f)
            {
                _state.Tick(Dt, 2, 3, true, true);
                waited += Dt;
            }

            Assert.That(waited, Is.EqualTo(_config.PageAfter).Within(0.1f));
            Assert.That(_state.Foes, Is.EqualTo(0), "What falls after them doesn't count");
            Assert.That(_state.Time, Is.EqualTo(time), "Nor does the time");
            _state.Tick(Dt, 2, 3, true, true);
            Assert.That(_state.PageComes, Is.False, "Once only");
            _state.Leave();
            Assert.That(_state.Phase, Is.EqualTo(EndlessPhase.Waiting));
            Assert.That(_state.Begin(1), Is.True, "And again from the beginning");
            Assert.That(_state.Wave, Is.EqualTo(1));
            Assert.That(_state.Time, Is.EqualTo(0f));
        }

        [Test]
        public void WhoeverHelped_CountsToTheParty_AlsoWhenTheyLeave()
        {
            _state.Begin(1);
            _state.Tick(Dt, 1, 0, false, true);
            Assert.That(_state.Party, Is.EqualTo(1));
            _state.Tick(Dt, 3, 0, false, true);
            _state.Tick(Dt, 2, 0, false, true);
            Assert.That(_state.Party, Is.EqualTo(3));
        }

        [Test]
        public void BegunInTheMiddle_ItIsNoWholeRun()
        {
            _state.Begin(2, 10);
            UntilWave();
            Assert.That(_state.Reached, Is.EqualTo(10));
            Assert.That(_state.IsWhole, Is.False);
        }

        [Test]
        public void TheHourChanges_EveryFewWaves_RoundAndRound()
        {
            Assert.That(EndlessLight.HourOf(0, 5, 3), Is.EqualTo(0));
            Assert.That(EndlessLight.HourOf(5, 5, 3), Is.EqualTo(0));
            Assert.That(EndlessLight.HourOf(6, 5, 3), Is.EqualTo(1));
            Assert.That(EndlessLight.HourOf(16, 5, 3), Is.EqualTo(3));
            Assert.That(EndlessLight.HourOf(21, 5, 3), Is.EqualTo(0));
        }
    }
}
