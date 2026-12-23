using System.Collections.Generic;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The casting yard: a ladle on a ring that blows send round (<see cref="LadleRing"/>), a tap that fills it, and four moulds of
    /// which one has the shape the hoist lacks. Whatever stands in a fast ladle's way is thrown, players and enemies alike.
    /// </summary>
    public sealed class CastingYard : MonoBehaviour, IHittable
    {
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly Color Heat = new Color(1f, 0.5f, 0.12f);
        static readonly Color Iron = new Color(0.62f, 0.5f, 0.46f);

        /// <summary>Its foot and its brim above the floor (m).</summary>
        const float Foot = 1f, Brim = 2.4f;

        /// <summary>Whoever comes this near its middle has come into the yard (m).</summary>
        const float YardReach = 12f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AshforgeConfig _config;
        [SerializeField] StageNotes _notes;
        [SerializeField] CastGear _gear;

        [Header("The ring")]
        [SerializeField] float _radius = 8.5f;
        [SerializeField] float _tapBearing = 90f;
        [SerializeField] float[] _mouldBearings = new float[0];

        [Tooltip("Which of them the hub wants.")]
        [SerializeField] int _right;
        [SerializeField] Transform _arm;
        [SerializeField] Transform _ladle;

        [Tooltip("The metal in it, and a stream of it (a cylinder two metres high).")]
        [SerializeField] GameObject _metal;
        [SerializeField] Transform _stream;
        [SerializeField] Vector3 _tap;
        [SerializeField] GameObject[] _moulds = new GameObject[0];

        [Header("Who comes")]
        [Tooltip("When somebody comes into the yard, when the ladle is first full, and when it has first poured.")]
        [SerializeField] GuardPost[] _calls = new GuardPost[0];

        [Tooltip("When metal went into the wrong mould.")]
        [SerializeField] GuardPost _spoiled;
        [SerializeField] Material _debrisMaterial;

        readonly HashSet<PlayerController> _struck = new HashSet<PlayerController>();
        readonly HashSet<Enemy> _crushed = new HashSet<Enemy>();
        readonly List<Enemy> _near = new List<Enemy>();
        Renderer[][] _beds;
        float[] _heat;
        MaterialPropertyBlock _block;
        float _sinceSearch;

        public LadleRing Ring { get; private set; }

        /// <summary>Players and enemies the ladle has struck.</summary>
        public int Struck { get; private set; }
        public int Crushed { get; private set; }

        /// <summary>Not a foe: it earns no echo charge.</summary>
        public bool IsFoe => false;

        /// <summary>How fast the ladle goes over the ground (m/s).</summary>
        public float Speed => Mathf.Abs(Ring.Spin) * Mathf.Deg2Rad * _radius;
        public Vector3 LadleAt => At(Ring.Bearing);

        /// <summary>The way along the ring, anticlockwise.</summary>
        public Vector3 Along => new Vector3(-Mathf.Sin(Ring.Bearing * Mathf.Deg2Rad), 0f, Mathf.Cos(Ring.Bearing * Mathf.Deg2Rad));

        void Awake()
        {
            Ring = new LadleRing(_config, _tapBearing, _mouldBearings, _right);
            _block = new MaterialPropertyBlock();
            _heat = new float[_moulds.Length];
            _beds = new Renderer[_moulds.Length][];
            for (int i = 0; i < _moulds.Length; i++)
            {
                _beds[i] = _moulds[i].GetComponentsInChildren<Renderer>();
            }

            Present();
        }

        public Vector3 At(float bearing) =>
            transform.position + new Vector3(Mathf.Cos(bearing * Mathf.Deg2Rad), 0f, Mathf.Sin(bearing * Mathf.Deg2Rad)) * _radius;

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!Ring.Strike(Vector3.Dot(hit.Direction, Along), hit.IsHeavy))
            {
                return false;
            }

            _struck.Clear();
            _crushed.Clear();
            CameraShake.Add(hit.IsHeavy ? 0.35f : 0.12f);
            ShardBurst.Spawn(_debrisMaterial, LadleAt + Vector3.up * 1.8f - hit.Direction * _config.LadleRadius, -hit.Direction + Vector3.up * 0.5f,
                new Color(1f, 0.8f, 0.4f), Color.white, hit.IsHeavy ? 14 : 6, 5f, 0.12f);
            return false;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Ring.Together = players.Count > 1;
            if (!Ring.IsCast && PartyFight.Anyone(players, at => (at - transform.position).sqrMagnitude < YardReach * YardReach))
            {
                _calls[0].Call();
            }

            switch (Ring.Tick(Time.deltaTime))
            {
                case LadleEvent.Filled:
                    _calls[1].Call();
                    break;
                case LadleEvent.Tips:
                    CameraShake.Add(0.2f);
                    break;
                case LadleEvent.Poured:
                    _calls[2].Call();
                    _notes.Say("Half full. Once more.");
                    break;
                case LadleEvent.Spoiled:
                    CameraShake.Add(0.5f);
                    ShardBurst.Spawn(_debrisMaterial, LadleAt + Vector3.up * 0.4f, Vector3.up, Heat, Iron, 40, 8f, 0.24f);
                    _notes.Say("The wrong wheel. The hoist's hub wants five spokes.", 5f);
                    _spoiled.Call();
                    break;
                case LadleEvent.Cast:
                    CameraShake.Add(0.6f);
                    _notes.Say("It is cast. Follow the gear!", 5f);
                    _gear.Release(At(_mouldBearings[_right]));
                    break;
            }

            Present();
            Warm(Time.deltaTime);
            Search(Time.deltaTime);
            Sweep(players);
        }

        /// <summary>Which enemies are in the yard at all.</summary>
        void Search(float dt)
        {
            _sinceSearch += dt;
            if (_sinceSearch < 0.3f)
            {
                return;
            }

            _sinceSearch = 0f;
            _near.Clear();
            foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if ((enemy.transform.position - transform.position).sqrMagnitude < 300f)
                {
                    _near.Add(enemy);
                }
            }
        }

        void Sweep(IReadOnlyList<PlayerController> players)
        {
            bool fast = Speed >= _config.LadleBites;
            if (!fast)
            {
                _struck.Clear();
                _crushed.Clear();
            }

            Vector3 way = Along * Mathf.Sign(Ring.Spin);
            foreach (PlayerController player in players)
            {
                Vector3 off = player.transform.position - LadleAt;
                float up = off.y;
                off.y = 0f;
                float inside = _config.LadleRadius + player.BodyRadius - off.magnitude;
                if (player.IsDead || up > Brim || inside <= 0f)
                {
                    continue;
                }

                // Only what is ahead of it is struck; beside and behind it there is just no room.
                if (fast && Vector3.Dot(off, way) > 0f && _struck.Add(player))
                {
                    Struck++;
                    player.ReceiveHit(new IncomingHit(_config.LadleDamage * (players.Count > 1 ? 1f : _config.AloneDamage), (way + off.normalized).normalized,
                        _config.LadleKnockback, throws: true));
                }

                player.Shove((off.sqrMagnitude > 0.0004f ? off.normalized : -way) * Mathf.Min(inside, 9f * Time.deltaTime));
            }

            foreach (Enemy enemy in _near)
            {
                if (!fast || enemy == null || enemy.IsDead)
                {
                    continue;
                }

                Vector3 off = enemy.transform.position - LadleAt;
                off.y = 0f;
                if (off.magnitude < _config.LadleRadius + 0.5f && _crushed.Add(enemy))
                {
                    Crushed++;
                    CameraShake.Add(0.3f);
                    enemy.ReceiveHit(new HitInfo(_config.LadleCrush, AttackKind.Heavy, -1, way, 0.05f));
                }
            }
        }

        void Present()
        {
            Quaternion turn = Quaternion.Euler(0f, 90f - Ring.Bearing, 0f);
            _arm.rotation = turn;
            _ladle.SetPositionAndRotation(LadleAt, turn);
            _metal.SetActive(Ring.Metal > 0.02f);
            _metal.transform.localPosition = Vector3.down * ((1f - Ring.Metal) * 0.7f);
            bool pours = Ring.PouringInto >= 0;
            _stream.gameObject.SetActive(Ring.IsFilling || pours);
            if (Ring.IsFilling)
            {
                Run(_tap, LadleAt + Vector3.up * (Brim - 0.3f), 0.4f);
            }
            else if (pours)
            {
                Run(LadleAt + Vector3.up * (Foot + 0.3f), LadleAt + Vector3.up * 0.16f, 0.5f);
            }
        }

        void Run(Vector3 top, Vector3 bottom, float width)
        {
            _stream.position = (top + bottom) / 2f;
            _stream.localScale = new Vector3(width, (top.y - bottom.y) / 2f, width);
        }

        /// <summary>A mould glows with what is in it.</summary>
        void Warm(float dt)
        {
            for (int i = 0; i < _heat.Length; i++)
            {
                float metal = i == _right && !Ring.IsCast ? 0.75f * Ring.Poured / Ring.Needed : 0f;
                _heat[i] = Mathf.MoveTowards(_heat[i], Ring.PouringInto == i ? 1f : metal, dt * 0.8f);
                Color heat = Heat;
                heat.a = _heat[i] * 0.9f;
                _block.SetColor(FlashColorId, heat);
                foreach (Renderer renderer in _beds[i])
                {
                    renderer.SetPropertyBlock(_block);
                }
            }
        }
    }
}
