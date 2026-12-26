using System;
using UnityEngine;

namespace Echo.Arena
{
    public enum EncounterPhase
    {
        /// <summary>Waiting for a player to step on the start circle.</summary>
        Waiting,
        Intermission,
        Fighting,
        Cleared,
        Failed,

        /// <summary>A one-time encounter that has been cleared for good.</summary>
        Completed,
    }

    /// <summary>
    /// Engine-independent wave flow: start, a pause before each wave, fight until the wave is defeated, then cleared
    /// after the last wave (then waiting again, or completed for good), or failed if every player is down at once.
    /// </summary>
    public sealed class EncounterState
    {
        readonly WaveConfig _config;

        public EncounterState(WaveConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            if (_config.Waves == null || _config.Waves.Length == 0)
            {
                throw new ArgumentException("Wave config needs at least one wave.", nameof(config));
            }
        }

        public EncounterPhase Phase { get; private set; } = EncounterPhase.Waiting;

        /// <summary>Index of the current or upcoming wave.</summary>
        public int WaveIndex { get; private set; }

        public int WaveCount => _config.Waves.Length;
        public Wave CurrentWave => _config.Waves[WaveIndex];

        /// <summary>Seconds left in an intermission or result banner; 0 otherwise.</summary>
        public float TimeLeft { get; private set; }

        /// <summary>True on the tick the current wave should be spawned.</summary>
        public bool SpawnWaveThisTick { get; private set; }

        /// <summary>True on the tick the encounter failed and remaining enemies should be removed.</summary>
        public bool ClearEnemiesThisTick { get; private set; }

        /// <summary>Starts the encounter (from the start circle), optionally at a later wave.</summary>
        public void Begin(int firstWave = 0)
        {
            if (Phase != EncounterPhase.Waiting)
            {
                return;
            }

            WaveIndex = Mathf.Clamp(firstWave, 0, WaveCount - 1);
            Enter(EncounterPhase.Intermission, _config.FirstWaveDelay);
        }

        /// <summary>Cleared for good, long since.</summary>
        public void Complete()
        {
            WaveIndex = 0;
            SpawnWaveThisTick = ClearEnemiesThisTick = false;
            Enter(EncounterPhase.Completed, 0f);
        }

        /// <summary>It has been cleared, and waits for the party once more: they lost and try again. A fight that is on ends by itself.</summary>
        public void Reopen()
        {
            if (Phase == EncounterPhase.Cleared || Phase == EncounterPhase.Completed)
            {
                WaveIndex = 0;
                Enter(EncounterPhase.Waiting, 0f);
            }
        }

        /// <param name="aliveEnemies">Enemies still alive (including ones summoned during the wave).</param>
        /// <param name="allPlayersDown">True if every player is dead at the same time.</param>
        public void Tick(float deltaTime, int aliveEnemies, bool allPlayersDown)
        {
            SpawnWaveThisTick = false;
            ClearEnemiesThisTick = false;
            TimeLeft = Mathf.Max(0f, TimeLeft - deltaTime);

            switch (Phase)
            {
                case EncounterPhase.Intermission:
                    if (allPlayersDown)
                    {
                        Fail();
                    }
                    else if (TimeLeft <= 0f)
                    {
                        Enter(EncounterPhase.Fighting, 0f);
                        SpawnWaveThisTick = true;
                    }

                    break;

                case EncounterPhase.Fighting:
                    if (allPlayersDown)
                    {
                        Fail();
                    }
                    else if (aliveEnemies == 0)
                    {
                        if (WaveIndex >= WaveCount - 1)
                        {
                            Enter(EncounterPhase.Cleared, _config.ResultTime);
                        }
                        else
                        {
                            WaveIndex++;
                            Enter(EncounterPhase.Intermission, _config.IntermissionTime);
                        }
                    }

                    break;

                case EncounterPhase.Cleared:
                    if (TimeLeft <= 0f)
                    {
                        WaveIndex = 0;
                        Enter(_config.RestartAfterClear ? EncounterPhase.Waiting : EncounterPhase.Completed, 0f);
                    }

                    break;

                case EncounterPhase.Failed:
                    if (TimeLeft <= 0f)
                    {
                        WaveIndex = 0;
                        Enter(EncounterPhase.Waiting, 0f);
                    }

                    break;
            }
        }

        void Fail()
        {
            Enter(EncounterPhase.Failed, _config.ResultTime);
            ClearEnemiesThisTick = true;
        }

        void Enter(EncounterPhase phase, float time)
        {
            Phase = phase;
            TimeLeft = time;
        }
    }
}
