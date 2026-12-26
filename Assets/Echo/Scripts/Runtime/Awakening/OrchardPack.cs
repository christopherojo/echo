using System.Collections.Generic;
using Echo.Arena;
using Echo.Audio;
using Echo.Bosses;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Awakening
{
    /// <summary>
    /// The orchard fight for two: some of a wave wait and come when the first are nearly beaten, and they cover each other
    /// (<see cref="OrchardPackPlan"/>). For one player only a few come, each for itself.
    /// </summary>
    [DefaultExecutionOrder(50)] // After the arena, so that nobody who waits or isn't wanted is ever seen.
    public sealed class OrchardPack : MonoBehaviour
    {
        [SerializeField] OrchardPackConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] WaveArena _arena;

        [Tooltip("Where those who waited come in.")]
        [SerializeField] Transform[] _entrances = new Transform[0];

        readonly HashSet<Enemy> _seen = new HashSet<Enemy>();
        readonly List<Enemy> _waiting = new List<Enemy>();
        readonly Dictionary<int, float> _health = new Dictionary<int, float>();
        readonly List<OrchardFoe> _foes = new List<OrchardFoe>();
        readonly List<BossTarget> _players = new List<BossTarget>();
        OrchardPackPlan _plan;
        int _whenLeft;
        int _nextEntrance;

        /// <summary>Those of this wave who haven't come in yet.</summary>
        public int Waiting => _waiting.Count;

        void Awake() => _plan = new OrchardPackPlan(_config);

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _seen.RemoveWhere(enemy => enemy == null);
            _waiting.RemoveAll(enemy => enemy == null || enemy.IsDead);
            Sort();
            LetIn();

            _foes.Clear();
            foreach (Enemy enemy in _arena.Alive)
            {
                if (enemy == null || enemy.IsDead || !enemy.gameObject.activeSelf)
                {
                    continue;
                }

                int id = enemy.GetInstanceID();
                float health = enemy.Health.Current;
                bool struck = _health.TryGetValue(id, out float before) && health < before;
                _health[id] = health;
                Vector3 at = enemy.transform.position;
                _foes.Add(new OrchardFoe(id, KindOf(enemy), new Vector2(at.x, at.z), struck, enemy.IsFree));
            }

            PartyFight.Collect(_joinManager.Players, _players);
            foreach (OrchardOrder order in _plan.Tick(Time.deltaTime, _foes, _players))
            {
                Enemy foe = Find(order.Foe);
                foe.Order(_joinManager.Players[order.Player], order.Covers ? _config.Spacing : 0f, order.Place, _config.CoverHaste);
                if (_plan.SetsOffThisTick && order.Covers)
                {
                    SoundPlayer.PlayCue(lib => lib.HollowTell, volume: 0.8f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: foe.transform.position, rank: SoundRank.Warning, pitch: 1.15f);
                }
            }
        }

        /// <summary>A wave has just been put on the court: who stays, who waits, who isn't wanted.</summary>
        void Sort()
        {
            OrchardWave wave = _config.Waves[Mathf.Min(_arena.State.WaveIndex, _config.Waves.Length - 1)];
            bool alone = !Difficulty.Together(_joinManager.Players.Count);
            int blades = 0, shooters = 0;
            IReadOnlyList<Enemy> alive = _arena.Alive;
            for (int i = 0; i < alive.Count; i++)
            {
                Enemy enemy = alive[i];
                if (enemy == null || !_seen.Add(enemy))
                {
                    continue;
                }

                OrchardKind kind = KindOf(enemy);
                int nth = kind == OrchardKind.Blade ? ++blades : kind == OrchardKind.Shooter ? ++shooters : 1;
                if (alone)
                {
                    int wanted = kind == OrchardKind.Blade ? wave.BladesAlone : kind == OrchardKind.Shooter ? wave.ShootersAlone : 0;
                    if (nth > wanted)
                    {
                        enemy.gameObject.SetActive(false);
                        Destroy(enemy.gameObject);
                    }
                }
                else if (nth <= (kind == OrchardKind.Blade ? wave.BladesLater : kind == OrchardKind.Shooter ? wave.ShootersLater : 0))
                {
                    enemy.gameObject.SetActive(false);
                    _waiting.Add(enemy);
                    _whenLeft = wave.WhenLeft;
                }
            }
        }

        /// <summary>Those who waited rise out of the echo's smoke, away from the players.</summary>
        void LetIn()
        {
            if (_waiting.Count == 0 || _arena.Alive.Count - _waiting.Count > _whenLeft)
            {
                return;
            }

            var spots = new List<Vector3>();
            foreach (Transform entrance in _entrances)
            {
                spots.Add(entrance.position);
            }

            var living = new List<Vector3>();
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead)
                {
                    living.Add(player.transform.position);
                }
            }

            foreach (Enemy enemy in _waiting)
            {
                if (spots.Count > 0)
                {
                    int chosen = SpawnSpots.Choose(spots, living, _nextEntrance, _arena.Config.SpawnClearance);
                    _nextEntrance = chosen + 1;
                    enemy.transform.SetPositionAndRotation(_entrances[chosen].position, _entrances[chosen].rotation);
                }

                enemy.gameObject.SetActive(true);
                enemy.Initialize(_joinManager.Players, alert: true, pendingArrival: true);
                enemy.BeginArrival();
            }

            SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.7f, pitchJitter: 0.03f, worldPos: _waiting[0].transform.position, rank: SoundRank.Warning);
            _waiting.Clear();
        }

        static OrchardKind KindOf(Enemy enemy) =>
            enemy.Melee != null ? OrchardKind.Blade : enemy.Ranged != null ? OrchardKind.Shooter : OrchardKind.Roller;

        Enemy Find(int id)
        {
            foreach (Enemy enemy in _arena.Alive)
            {
                if (enemy != null && enemy.GetInstanceID() == id)
                {
                    return enemy;
                }
            }

            return null;
        }
    }
}
