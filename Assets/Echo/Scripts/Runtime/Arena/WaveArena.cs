using System.Collections.Generic;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>
    /// The arena encounter: stepping on the start circle begins the waves; each wave's enemies spawn at the spawn points;
    /// the last wave is the Bulwark. Fails (and clears the arena) if every player is down at once.
    /// </summary>
    public sealed class WaveArena : MonoBehaviour
    {
        [SerializeField] WaveConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Enemy _lungerPrefab;
        [SerializeField] Enemy _spitterPrefab;
        [SerializeField] Enemy _bossPrefab;

        [Tooltip("Where wave enemies appear, used in turn.")]
        [SerializeField] Transform[] _spawnPoints = System.Array.Empty<Transform>();

        [SerializeField] Transform _bossSpawnPoint;

        [Tooltip("The start circle; hidden while the encounter runs.")]
        [SerializeField] Transform _startPad;

        [Tooltip("Optional blockers shown while the encounter runs (e.g. a gate that closes behind the players).")]
        [SerializeField] GameObject[] _gates = System.Array.Empty<GameObject>();

        readonly List<Enemy> _alive = new List<Enemy>();
        EncounterState _state;
        int _nextSpawnPoint;

        public EncounterState State => _state;
        public WaveConfig Config => _config;

        /// <summary>True while any gate is shown (the encounter is running).</summary>
        public bool GatesClosed
        {
            get
            {
                foreach (GameObject gate in _gates)
                {
                    if (gate != null && gate.activeSelf)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
        public IReadOnlyList<Enemy> Alive => _alive;

        /// <summary>The boss while it is alive, else null.</summary>
        public Enemy ActiveBoss { get; private set; }

        public Enemy LungerPrefab => _lungerPrefab;
        public Enemy SpitterPrefab => _spitterPrefab;
        public Enemy BossPrefab => _bossPrefab;
        public Transform StartPad => _startPad;

        void Awake()
        {
            _state = new EncounterState(_config);
        }

        /// <summary>Starts the encounter, optionally at a later wave (e.g. straight to the boss).</summary>
        public void Begin(int firstWave = 0)
        {
            _state.Begin(firstWave);
        }

        void Update()
        {
            _alive.RemoveAll(enemy => enemy == null || enemy.IsDead);
            if (ActiveBoss != null && ActiveBoss.IsDead)
            {
                ActiveBoss = null;
            }

            if (_state.Phase == EncounterPhase.Waiting && AnyLivingPlayerOnPad())
            {
                _state.Begin();
            }

            _state.Tick(Time.deltaTime, _alive.Count, AllPlayersDown());
            if (_state.SpawnWaveThisTick)
            {
                SpawnWave(_state.CurrentWave);
            }

            if (_state.ClearEnemiesThisTick)
            {
                foreach (Enemy enemy in _alive)
                {
                    Destroy(enemy.gameObject);
                }

                _alive.Clear();
                ActiveBoss = null;
            }

            if (_startPad != null)
            {
                _startPad.gameObject.SetActive(_state.Phase == EncounterPhase.Waiting);
            }

            bool running = _state.Phase == EncounterPhase.Intermission || _state.Phase == EncounterPhase.Fighting;
            foreach (GameObject gate in _gates)
            {
                if (gate != null)
                {
                    gate.SetActive(running);
                }
            }
        }

        bool AnyLivingPlayerOnPad()
        {
            if (_startPad == null || _joinManager == null)
            {
                return false;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - _startPad.position;
                offset.y = 0f;
                if (offset.magnitude <= _config.StartPadRadius)
                {
                    return true;
                }
            }

            return false;
        }

        bool AllPlayersDown()
        {
            if (_joinManager == null || _joinManager.Players.Count == 0)
            {
                return false;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead)
                {
                    return false;
                }
            }

            return true;
        }

        void SpawnWave(Wave wave)
        {
            if (wave.Boss && _bossPrefab != null)
            {
                Transform point = _bossSpawnPoint != null ? _bossSpawnPoint : transform;
                ActiveBoss = Spawn(_bossPrefab, point.position, point.rotation);
                ActiveBoss.SummonRequested += OnSummon;
            }

            for (int i = 0; i < wave.Lungers; i++)
            {
                SpawnAtNextPoint(_lungerPrefab);
            }

            for (int i = 0; i < wave.Spitters; i++)
            {
                SpawnAtNextPoint(_spitterPrefab);
            }
        }

        void OnSummon(Enemy boss, int count)
        {
            for (int i = 0; i < count; i++)
            {
                // Either side of the boss.
                Vector3 side = boss.transform.right * (i % 2 == 0 ? 3f : -3f);
                Spawn(_lungerPrefab, boss.transform.position + side, boss.transform.rotation);
            }
        }

        void SpawnAtNextPoint(Enemy prefab)
        {
            if (_spawnPoints.Length == 0)
            {
                return;
            }

            Transform point = _spawnPoints[_nextSpawnPoint % _spawnPoints.Length];
            _nextSpawnPoint++;
            Spawn(prefab, point.position, point.rotation);
        }

        Enemy Spawn(Enemy prefab, Vector3 position, Quaternion rotation)
        {
            Enemy enemy = Instantiate(prefab, position, rotation);
            enemy.name = prefab.name;
            enemy.Initialize(_joinManager.Players, alert: true);
            _alive.Add(enemy);
            return enemy;
        }
    }
}
