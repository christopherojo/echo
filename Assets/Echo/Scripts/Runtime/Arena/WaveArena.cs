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
    /// the last wave is the Bulwark. Fails (and clears the arena) if every player is down at once. A new try and Continue bring
    /// back every fight that isn't a boss's, also one that was won before the checkpoint (N230).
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
        readonly Queue<Enemy> _reserve = new Queue<Enemy>();
        int _most;
        float _share = 1f;
        EncounterState _state;
        int _nextSpawnPoint;
        int _come;
        int _given;
        bool _forGood;

        /// <summary>In <see cref="Done"/>, over the two bits that tell how far it is: whose memory has been given, eight for each wave.</summary>
        const int GivenFrom = 2, OfAWave = 8, MostGiven = 29;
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

        void OnEnable()
        {
            PartyReturn.WentBack += ComeAgain;
        }

        void OnDisable()
        {
            PartyReturn.WentBack -= ComeAgain;
        }

        /// <summary>The party lost and tries again: they are here once more, whenever they were beaten.</summary>
        void ComeAgain()
        {
            if (!IsBoss && !_forGood)
            {
                _state.Reopen();
            }
        }

        /// <summary>One of its waves is a boss, and a beaten boss stays beaten.</summary>
        bool IsBoss => System.Array.Exists(_config.Waves, wave => wave.Boss);

        bool IsWon => _state != null && (_state.Phase == EncounterPhase.Cleared || _state.Phase == EncounterPhase.Completed);

        /// <summary>1: won for good, which only a boss's fight ever is. Over that, one bit for each foe who has given their memory.</summary>
        public int Done => _config.RestartAfterClear ? 0 : (_forGood || IsBoss && IsWon ? 1 : 0) | _given << GivenFrom;

        public void SetDone(int done)
        {
            _given = done >> GivenFrom;
            if ((done & 1) != 0)
            {
                _forGood = true;
                _state ??= new EncounterState(_config);
                _state.Complete();
            }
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

            Reinforce();
            _state.Tick(Time.deltaTime, _alive.Count + _reserve.Count, AllPlayersDown());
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
                _reserve.Clear();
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
            _come = 0;
            Hold(wave);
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

        /// <summary>From the third fighter on more wait behind a wave, of the same kinds in turn; none behind one with a boss.</summary>
        void Hold(Wave wave)
        {
            _reserve.Clear();
            _most = wave.Lungers + wave.Spitters;
            int more = wave.Boss ? 0 : Difficulty.More(_most, _joinManager.Players.Count);
            for (int i = 0; i < more; i++)
            {
                bool shooter = wave.Lungers == 0 || i % 2 == 1 && i / 2 < wave.Spitters;
                _reserve.Enqueue(shooter ? _spitterPrefab : _lungerPrefab);
            }

            _share = Difficulty.ShareOf(_most, _most + more);

            _most += more > 0 ? GuardWavePlan.RoomForMany(_joinManager.Players.Count, _most) : 0;
        }

        /// <summary>Those who wait come once two have fallen, or all: never more at a time than the wave began with.</summary>
        void Reinforce()
        {
            if (_reserve.Count == 0 || _state.Phase != EncounterPhase.Fighting || _alive.Count > Mathf.Max(0, _most - GuardWavePlan.FallenFirst(Difficulty.Pressure(_joinManager.Players.Count))) || AllPlayersDown())
            {
                return;
            }

            while (_reserve.Count > 0 && _alive.Count < _most)
            {
                SpawnAtNextPoint(_reserve.Dequeue());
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
            enemy.MemoryShare = _share;
            _alive.Add(enemy);
            if (!_config.RestartAfterClear)
            {
                GiveOnce(enemy);
            }

            return enemy;
        }

        /// <summary>Everybody gives their memory once in a stage: those who come back after a lost try have none left to give.</summary>
        void GiveOnce(Enemy enemy)
        {
            int own = 1 << Mathf.Min(_state.WaveIndex * OfAWave + Mathf.Min(_come++, OfAWave - 1), MostGiven - 1);
            enemy.GivesMemory = (_given & own) == 0;
            enemy.Died += _ => _given |= own;
        }
    }
}
