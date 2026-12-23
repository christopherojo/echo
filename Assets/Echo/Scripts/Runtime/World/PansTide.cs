using System.Collections.Generic;
using Echo.Bosses;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The tide of the salt pans in the scene: runs one <see cref="FieldTide"/>, throws whoever it catches along with it, and
    /// washes over the enemies that are after somebody. It grows quicker with every broken seal and stops with the last.
    /// </summary>
    public sealed class PansTide : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;
        [SerializeField] SealedGate _gate;

        [Tooltip("The waves' ground (x, z). They run from its west side to its east side.")]
        [SerializeField] Rect _field;

        [Tooltip("The low ground's height.")]
        [SerializeField] float _floor;

        [SerializeField] Material _water;
        [SerializeField] Material _foam;

        readonly List<BossTarget> _party = new List<BossTarget>();
        readonly List<TideFront> _fronts = new List<TideFront>();
        readonly HashSet<(int Wave, Enemy Enemy)> _washed = new HashSet<(int, Enemy)>();
        readonly Collider[] _touched = new Collider[128];
        int _oldest;
        float[] _ground;

        public FieldTide Tide { get; private set; }

        /// <summary>Players caught so far, and enemies.</summary>
        public int Caught { get; private set; }
        public int Washed { get; private set; }

        void Awake()
        {
            Tide = new FieldTide(_config, _field, _floor);
        }

        void OnDestroy()
        {
            foreach (TideFront front in _fronts)
            {
                front.Destroy();
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _party);
            bool wanted = !_gate.IsOpen && PartyFight.Anyone(players, at => at.z <= _field.yMax);
            foreach (int id in Tide.Tick(Time.deltaTime, _party, players.Count > 1, _gate.Broken, wanted))
            {
                Caught++;
                players[id].ReceiveHit(new IncomingHit(_config.TideDamage, Vector3.right, _config.TideKnockback, throws: true));
            }

            WashEnemies();
            while (_fronts.Count < Tide.Count)
            {
                _ground ??= TideFront.Sound(_field, _floor);
                _fronts.Add(new TideFront(transform, _water, _foam, _field, _floor, _config.TideHeight, _ground));
            }

            for (int i = 0; i < _fronts.Count; i++)
            {
                if (i < Tide.Count)
                {
                    _fronts[i].Show(Tide, i);
                }
                else
                {
                    _fronts[i].Hide();
                }
            }
        }

        void WashEnemies()
        {
            // Each wave washes an enemy once; what older waves did is forgotten.
            if (Tide.Count > 0 && Tide.Number(0) != _oldest)
            {
                _oldest = Tide.Number(0);
                _washed.RemoveWhere(washed => washed.Wave < _oldest);
            }

            for (int wave = 0; wave < Tide.Count; wave++)
            {
                var middle = new Vector3(Tide.Crest(wave, 0f) + FieldTide.Lag(0f), _floor + 0.6f, _field.center.y);
                int count = Physics.OverlapBoxNonAlloc(middle, new Vector3(3.4f, 0.9f, _field.height * 0.5f), _touched, Quaternion.identity,
                    Physics.AllLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var enemy = _touched[i].GetComponentInParent<Enemy>();
                    if (enemy != null && enemy.IsRoused && !enemy.Config.TideProof && Tide.Covers(enemy.transform.position) && _washed.Add((Tide.Number(wave), enemy)))
                    {
                        Washed++;
                        enemy.Wash(Vector3.right, _config.TideEnemyDamage);
                    }
                }
            }
        }
    }
}
