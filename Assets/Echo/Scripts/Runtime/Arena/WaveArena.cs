using System.Collections.Generic;
using Echo.Audio;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>
    /// The arena encounter: stepping on the start circle begins the waves; each wave's enemies spawn at the spawn points;
    /// the last wave is the Bulwark. Fails (and clears the arena) if every player is down at once.
    /// </summary>
    public sealed class WaveArena : MonoBehaviour, IStageWork
    {
        [SerializeField] WaveConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [Tooltip("The small enemy that fights up close: a Lunger, or a quay crab in Saltcoast. A wave's Lungers counts them.")]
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

        [Tooltip("With gates: the floor they close in (X and Z). When the fight starts, a living partner outside it is brought " +
            "in beside a player who is inside, so nobody is shut out. Zero size: nobody is moved.")]
        [SerializeField] Bounds _area;

        readonly List<Enemy> _alive = new List<Enemy>();
        EncounterState _state;
        int _nextSpawnPoint;
        readonly List<Vector3> _spots = new List<Vector3>();
        readonly List<Vector3> _living = new List<Vector3>();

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
            _state ??= new EncounterState(_config);
        }

        /// <summary>Only a fight that comes once is ever done.</summary>
        public int Done => _state != null && !_config.RestartAfterClear && (_state.Phase == EncounterPhase.Cleared || _state.Phase == EncounterPhase.Completed) ? 1 : 0;

        public void SetDone(int done)
        {
            _state ??= new EncounterState(_config);
            _state.Complete();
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
                GatherStragglers();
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

        /// <summary>True when the position is on the gated floor (always true without an area).</summary>
        public bool IsInside(Vector3 position)
        {
            if (_area.size.x <= 0f || _area.size.z <= 0f)
            {
                return true;
            }

            return position.x >= _area.min.x && position.x <= _area.max.x && position.z >= _area.min.z && position.z <= _area.max.z;
        }

        void GatherStragglers()
        {
            if (_joinManager == null || _area.size.x <= 0f || _area.size.z <= 0f)
            {
                return;
            }

            PlayerController anchor = null;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead && IsInside(player.transform.position))
                {
                    anchor = player;
                    break;
                }
            }

            Vector3 centre = anchor != null ? anchor.transform.position : _startPad.position;
            int placed = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead || IsInside(player.transform.position))
                {
                    continue;
                }

                // Beside the player who walked in, on the side nearer the middle of the floor.
                placed++;
                float side = centre.x <= _area.center.x ? 1f : -1f;
                Vector3 spot = centre + new Vector3(side * 1.4f * placed, 0f, 0f);
                spot.x = Mathf.Clamp(spot.x, _area.min.x + 0.8f, _area.max.x - 0.8f);
                spot.z = Mathf.Clamp(spot.z, _area.min.z + 0.8f, _area.max.z - 0.8f);
                spot.y = centre.y;
                player.PlaceAt(spot);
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

            _spots.Clear();
            foreach (Transform spot in _spawnPoints)
            {
                _spots.Add(spot.position);
            }

            _living.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead)
                {
                    _living.Add(player.transform.position);
                }
            }

            int chosen = SpawnSpots.Choose(_spots, _living, _nextSpawnPoint, _config.SpawnClearance);
            _nextSpawnPoint = chosen + 1;
            Spawn(prefab, _spawnPoints[chosen].position, _spawnPoints[chosen].rotation);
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
