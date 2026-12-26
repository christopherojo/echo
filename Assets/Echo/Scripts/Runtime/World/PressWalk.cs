using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>The presses over the walk (<see cref="PressCycle"/>). They fall one after another, on whoever is under them.</summary>
    public sealed class PressWalk : MonoBehaviour
    {
        /// <summary>Lower than this nobody fits under one (m).</summary>
        const float HeadRoom = 1.9f;

        /// <summary>Each one follows the one before it by this share of a round.</summary>
        const float Follows = 0.32f;

        static readonly Color Dust = new Color(0.86f, 0.72f, 0.66f), DustShade = new Color(0.56f, 0.42f, 0.44f);
        static readonly Color Spark = new Color(1f, 0.72f, 0.3f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AshforgeConfig _config;

        [Tooltip("Each stands on its bed; its first child is the hammer, whose face is at its origin.")]
        [SerializeField] Transform[] _presses = new Transform[0];

        [Tooltip("How high a hammer hangs (m), and half its footprint.")]
        [SerializeField] float _raise = 4.8f;
        [SerializeField] Vector2 _half = new Vector2(2.2f, 3.05f);
        [SerializeField] Material _debrisMaterial;

        PressCycle[] _cycles;
        BoxCollider[] _blocks;
        DustCloud _dust;

        public int Count => _presses.Length;
        public PressCycle Cycle(int press) => _cycles[press];
        public Vector3 Bed(int press) => _presses[press].position;

        /// <summary>Players and enemies they have caught.</summary>
        public int Struck { get; private set; }
        public int Crushed { get; private set; }

        void Awake()
        {
            _cycles = new PressCycle[_presses.Length];
            _blocks = new BoxCollider[_presses.Length];
            _dust = new DustCloud(transform, _debrisMaterial, Dust, DustShade, 500);
            for (int i = 0; i < _presses.Length; i++)
            {
                _cycles[i] = new PressCycle(_config, 1f - i * Follows % 1f);
                _blocks[i] = _presses[i].gameObject.AddComponent<BoxCollider>();
                _blocks[i].size = new Vector3(_half.x * 2f, 2f, _half.y * 2f);
                _blocks[i].enabled = false;
            }
        }

        /// <summary>Someone, or the gear, has this long to get through under it (s).</summary>
        public bool IsClearFor(int press, float time) => _cycles[press].Phase == PressPhase.Up && _cycles[press].TimeToBlow > time;

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float period = Difficulty.Together(_joinManager.Players.Count) ? _config.PressPeriod : _config.PressPeriodAlone;
            for (int i = 0; i < _presses.Length; i++)
            {
                PressCycle cycle = _cycles[i];
                if (cycle.Period != period)
                {
                    cycle.SetPeriod(period);
                }

                if (cycle.Tick(Time.deltaTime))
                {
                    Strike(i);
                }

                float height = cycle.Height * _raise;
                Vector3 shiver = cycle.Phase == PressPhase.Shiver
                    ? new Vector3(Mathf.Sin(Time.time * 71f), 0f, Mathf.Sin(Time.time * 57f)) * 0.05f + Vector3.down * 0.12f
                    : Vector3.zero;
                _presses[i].GetChild(0).localPosition = Vector3.up * height + shiver;
                _blocks[i].center = Vector3.up * (height + 1f);
                _blocks[i].enabled = height < HeadRoom && cycle.Phase != PressPhase.Falling;
            }
        }

        bool IsUnder(int press, Vector3 at)
        {
            Vector3 off = at - _presses[press].position;
            return Mathf.Abs(off.x) < _half.x + 0.1f && Mathf.Abs(off.z) < _half.y + 0.1f && off.y > -1f && off.y < HeadRoom;
        }

        void Strike(int press)
        {
            Vector3 bed = _presses[press].position;
            bool together = Difficulty.Together(_joinManager.Players.Count);
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player.IsDead)
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                CameraShake.Add(Mathf.Clamp01(1f - Vector3.Distance(at, bed) / 16f) * 0.45f);
                if (!IsUnder(press, at))
                {
                    continue;
                }

                // It throws them out on the side they were nearer to.
                float side = at.x >= bed.x ? 1f : -1f;
                float before = player.Life.Health.Current;
                player.PlaceAt(new Vector3(bed.x + side * (_half.x + 0.55f), at.y, at.z));
                player.ReceiveHit(new IncomingHit(_config.PressDamage * (together ? 1f : _config.AloneDamage), Vector3.right * side, _config.PressKnockback, throws: true));
                Struck += player.Life.Health.Current < before ? 1 : 0;
            }

            foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (!enemy.IsDead && IsUnder(press, enemy.transform.position))
                {
                    Crushed++;
                    enemy.Drown();
                }
            }

            _dust.Ring(bed, _half.y + 0.6f, 44, 0.7f);
            ShardBurst.Spawn(_debrisMaterial, bed + Vector3.up * 0.2f + Vector3.back * _half.y, Vector3.back + Vector3.up * 0.4f, Spark, Color.white, 16, 7f, 0.1f);
        }
    }
}
