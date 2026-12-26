using Echo.Arena;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class EncounterStateTests
    {
        const float Dt = 1f / 60f;

        WaveConfig _config;
        EncounterState _state;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<WaveConfig>();
            _state = new EncounterState(_config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        /// <summary>Ticks until the wave spawns; returns false if it never did.</summary>
        bool TickUntilSpawn(float maxSeconds = 10f)
        {
            for (float t = 0f; t < maxSeconds; t += Dt)
            {
                _state.Tick(Dt, 0, false);
                if (_state.SpawnWaveThisTick)
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void WaitsUntilBegun()
        {
            _state.Tick(10f, 0, false);

            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Waiting));
            Assert.That(_state.SpawnWaveThisTick, Is.False);
        }

        [Test]
        public void Begin_SpawnsFirstWaveAfterDelay()
        {
            _state.Begin();
            _state.Tick(_config.FirstWaveDelay - 0.1f, 0, false);
            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Intermission));

            _state.Tick(0.2f, 0, false);
            Assert.That(_state.SpawnWaveThisTick, Is.True);
            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Fighting));
            Assert.That(_state.WaveIndex, Is.EqualTo(0));
        }

        [Test]
        public void WaveStaysWhileEnemiesLive_ThenNextWaveAfterIntermission()
        {
            _state.Begin();
            Assert.That(TickUntilSpawn(), Is.True);

            _state.Tick(5f, 2, false);
            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Fighting));

            _state.Tick(Dt, 0, false);
            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Intermission));
            Assert.That(_state.WaveIndex, Is.EqualTo(1));
            Assert.That(_state.TimeLeft, Is.EqualTo(_config.IntermissionTime));
            Assert.That(TickUntilSpawn(), Is.True);
            Assert.That(_state.WaveIndex, Is.EqualTo(1));
        }

        [Test]
        public void LastWaveDefeated_ClearsThenWaitsAgain()
        {
            _state.Begin(_config.Waves.Length - 1);
            Assert.That(TickUntilSpawn(), Is.True);
            Assert.That(_state.CurrentWave.Boss, Is.True, "The default last wave is the boss.");

            _state.Tick(Dt, 0, false);
            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Cleared));

            _state.Tick(_config.ResultTime + Dt, 0, false);
            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Waiting));
            Assert.That(_state.WaveIndex, Is.EqualTo(0));
        }

        [Test]
        public void AllPlayersDown_FailsAndClearsEnemiesOnce()
        {
            _state.Begin();
            TickUntilSpawn();

            _state.Tick(Dt, 3, true);
            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Failed));
            Assert.That(_state.ClearEnemiesThisTick, Is.True);

            _state.Tick(Dt, 0, true);
            Assert.That(_state.ClearEnemiesThisTick, Is.False);
            _state.Tick(_config.ResultTime, 0, false);
            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Waiting));
        }

        [Test]
        public void OneTimeEncounter_StaysCompletedAfterClearing()
        {
            _config.RestartAfterClear = false;
            _state.Begin(_config.Waves.Length - 1);
            TickUntilSpawn();
            _state.Tick(Dt, 0, false);
            _state.Tick(_config.ResultTime + Dt, 0, false);

            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Completed));
            _state.Begin();
            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Completed), "Cannot be started again.");
        }

        [Test]
        public void ANewTry_OpensAWonFightOnceMore_AndLeavesARunningOneAlone()
        {
            _config.RestartAfterClear = false;
            _state.Complete();
            _state.Reopen();
            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Waiting));
            _state.Begin();
            Assert.That(TickUntilSpawn(), Is.True);
            Assert.That(_state.WaveIndex, Is.EqualTo(0));
            _state.Reopen();
            Assert.That(_state.Phase, Is.EqualTo(EncounterPhase.Fighting));
        }

        [Test]
        public void Begin_IsIgnoredWhileRunning()
        {
            _state.Begin();
            TickUntilSpawn();
            _state.Begin(2);

            Assert.That(_state.WaveIndex, Is.EqualTo(0));
        }
    }
}
