using System.Collections.Generic;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The casting yard: a ladle on a ring that blows send round (<see cref="LadleRing"/>), a tap that fills it, and four moulds of
    /// which one has the shape the hoist lacks. Whatever stands in a fast ladle's way is thrown, players and enemies alike.
    /// With three or four players two are at the ladle; the others hold the tap open while it runs, then the right mould still
    /// (<see cref="HandSpots"/>), so everybody has to cross the ring between two fillings.
    /// </summary>
    public sealed class CastingYard : MonoBehaviour, IHittable, IStageWork, IRiddle
    {
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly Color Heat = new Color(1f, 0.5f, 0.12f);
        static readonly Color Gold = new Color(1f, 0.92f, 0.35f);
        static readonly Color Iron = new Color(0.62f, 0.5f, 0.46f);

        /// <summary>Its foot and its brim above the floor (m).</summary>
        const float Foot = 1f, Brim = 2.4f;

        /// <summary>Whoever comes this near its middle has come into the yard (m).</summary>
        const float YardReach = 12f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AshforgeConfig _config;
        [SerializeField] CastGear _gear;

        [Header("The ring")]
        [SerializeField] float _radius = 8.5f;
        [SerializeField] float _tapBearing = 90f;
        [SerializeField] float[] _mouldBearings = new float[0];

        [Tooltip("Which of them the hub wants (used when randomize is off).")]
        [SerializeField] int _right;
        [SerializeField] bool _randomizeMould = true;
        [SerializeField] int[] _mouldSpokes = new int[0];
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
        Renderer[] _ladleRenderers;
        Renderer[] _metalRenderers;
        float[] _heat;
        MaterialPropertyBlock _block;
        MaterialPropertyBlock _ladleBlock;
        MaterialPropertyBlock _metalBlock;
        SmallLight _ladleGlow;
        SmallLight _mouldGlow;
        float _drip;
        float _sinceSearch;
        float _sparkTimer;
        HandSpots _hands;
        readonly List<Vector3> _handsAt = new List<Vector3>();

        public LadleRing Ring { get; private set; }

        /// <summary>Where hands are wanted at the moment, and whose are there.</summary>
        public HandSpots Hands => _hands;
        public IReadOnlyList<Vector3> HandsAt => _handsAt;
        public int RequiredSpokes => _mouldSpokes != null && _right >= 0 && _right < _mouldSpokes.Length ? _mouldSpokes[_right] : 5;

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
            if (_randomizeMould && _moulds.Length > 0)
            {
                _right = Random.Range(0, _moulds.Length);
            }

            Ring = new LadleRing(_config, _tapBearing, _mouldBearings, _right);
            _block = new MaterialPropertyBlock();
            _ladleBlock = new MaterialPropertyBlock();
            _metalBlock = new MaterialPropertyBlock();
            _heat = new float[_moulds.Length];
            _beds = new Renderer[_moulds.Length][];
            for (int i = 0; i < _moulds.Length; i++)
            {
                _beds[i] = _moulds[i].GetComponentsInChildren<Renderer>();
            }

            _ladleRenderers = _ladle != null ? _ladle.GetComponentsInChildren<Renderer>() : new Renderer[0];
            _metalRenderers = _metal != null ? _metal.GetComponentsInChildren<Renderer>() : new Renderer[0];

            BuildCues();
            _hands = new HandSpots(transform, _config.HandReach);
            Present();
        }

        public int Done => Ring.IsCast ? 1 : 0;

        public void SetDone(int done)
        {
            Ring.Restore();
            _mouldGlow.Glow = 0f;
            Present();
        }

        public bool IsSolved => Ring.IsCast;
        public Vector3 Place => At(_mouldBearings[_right]);

        /// <summary>The right mould is full, whatever the ladle holds and wherever it hangs, and the gear climbs out of it.</summary>
        public void Solve()
        {
            if (!Ring.IsCast)
            {
                Ring.Restore();
                Cast();
            }
        }

        void Cast()
        {
            CameraShake.Add(0.6f);
            _gear.Release(At(_mouldBearings[_right]));
        }

        void BuildCues()
        {
            _ladleGlow = Glowing("Molten Bucket Light", _ladle, _ladle.position + Vector3.up * 2.5f);
            _mouldGlow = Glowing("Wanted Mould Light", transform, At(_mouldBearings[_right]) + Vector3.up * 1.2f);
        }

        static SmallLight Glowing(string name, Transform parent, Vector3 at)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.position = at;
            var light = holder.AddComponent<SmallLight>();
            light.Glow = 0f;
            light.SetColor(new Color(1.5f, 0.7f, 0.2f));
            return light;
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

            Hold(players, Time.deltaTime);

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
                    break;
                case LadleEvent.Spoiled:
                    CameraShake.Add(0.5f);
                    ShardBurst.Spawn(_debrisMaterial, LadleAt + Vector3.up * 0.4f, Vector3.up, Heat, Iron, 40, 8f, 0.24f);
                    // The one it should have been flares up in answer.
                    ShardBurst.Spawn(_debrisMaterial, At(_mouldBearings[_right]) + Vector3.up * 0.4f, Vector3.up, Gold, Heat, 40, 9f, 0.22f);
                    _heat[_right] = 1f;
                    _spoiled.Call();
                    break;
                case LadleEvent.Cast:
                    Cast();
                    break;
            }

            Present();
            Warm(Time.deltaTime);
            Lead(Time.deltaTime);
            Search(Time.deltaTime);
            Sweep(players);
        }

        /// <summary>Inside the ring, in front of the tap while the ladle has room, then in front of the right mould: there the others are wanted.</summary>
        void Hold(IReadOnlyList<PlayerController> players, float dt)
        {
            bool here = !Ring.IsCast && PartyFight.Anyone(players, at => (at - transform.position).sqrMagnitude < YardReach * YardReach);
            int wanted = here ? HandPlaces.LeftOver(HandPlaces.Standing(players), _config.LadleHands) : 0;
            float bearing = Ring.PouringInto >= 0 || Ring.Metal >= 1f ? _mouldBearings[_right] : _tapBearing;
            if (wanted > 0)
            {
                _handsAt.Clear();
                for (int i = 0; i < wanted; i++)
                {
                    float at = (bearing + (i - (wanted - 1) * 0.5f) * _config.HandApart) * Mathf.Deg2Rad;
                    _handsAt.Add(transform.position + new Vector3(Mathf.Cos(at), 0f, Mathf.Sin(at)) * (_radius - _config.HandInside));
                }
            }

            _hands.Tick(dt, wanted, _handsAt, players);
            Ring.IsHeld = _hands.AreAllHeld;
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
                    player.ReceiveHit(new IncomingHit(_config.LadleDamage * (Difficulty.Together(players.Count) ? 1f : _config.AloneDamage), (way + off.normalized).normalized,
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
            float fill = Ring.Metal;
            bool full = fill >= 0.96f;
            _metal.SetActive(fill > 0.02f);
            // Overflow slightly above the brim when molten-full so empty vs. full is unmistakable at a glance.
            _metal.transform.localPosition = Vector3.down * ((1f - fill) * 0.7f) + Vector3.up * (full ? 0.14f : 0f);
            _metal.transform.localScale = full ? new Vector3(1.12f, 1.18f, 1.12f) : Vector3.one;

            Color metalGlow = Color.Lerp(Heat, new Color(1f, 0.92f, 0.35f), fill);
            metalGlow.a = Mathf.Lerp(0.45f, 0.95f, fill);
            _metalBlock.SetColor(FlashColorId, metalGlow);
            for (int i = 0; i < _metalRenderers.Length; i++)
            {
                _metalRenderers[i].SetPropertyBlock(_metalBlock);
            }

            Color bucketTint = fill > 0.05f ? new Color(1f, 0.56f, 0.14f, fill * 0.55f) : new Color(0.08f, 0.08f, 0.1f, 0.45f);
            _ladleBlock.SetColor(FlashColorId, bucketTint);
            for (int i = 0; i < _ladleRenderers.Length; i++)
            {
                if (_ladleRenderers[i] != null && !_ladleRenderers[i].transform.IsChildOf(_metal.transform))
                {
                    _ladleRenderers[i].SetPropertyBlock(_ladleBlock);
                }
            }

            if (_ladleGlow != null)
            {
                _ladleGlow.Glow = fill > 0.05f ? Mathf.Lerp(0.6f, 2.6f, fill) : 0f;
            }

            if (fill >= 0.95f && (_sparkTimer -= Time.deltaTime) <= 0f)
            {
                _sparkTimer = 0.22f;
                ShardBurst.Spawn(_debrisMaterial, LadleAt + Vector3.up * 2.5f, Vector3.up, Gold, Heat, 3, 2.8f, 0.09f);
            }

            bool pours = Ring.PouringInto >= 0 && (Ring.IsHeld || Ring.PouringInto != _right);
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

        /// <summary>
        /// The metal itself says where the ladle belongs: the tap drips while there is room in it, and once it is full embers rise
        /// from the mould the drive wants.
        /// </summary>
        void Lead(float dt)
        {
            bool full = Ring.Metal >= 0.95f;
            _mouldGlow.Glow = Ring.IsCast ? 0f : (full ? 1.6f : 0.7f) + 0.3f * Mathf.Sin(Time.time * (full ? 6f : 2.5f));
            if (Ring.IsCast || Ring.IsFilling || (_drip -= dt) > 0f)
            {
                return;
            }

            _drip = full ? 0.16f : 0.45f;
            if (full)
            {
                ShardBurst.Spawn(_debrisMaterial, At(_mouldBearings[_right]) + Vector3.up * 0.3f, Vector3.up, Heat, Gold, 3, 4.5f, 0.12f);
            }
            else
            {
                ShardBurst.Spawn(_debrisMaterial, _tap, Vector3.down, Heat, Gold, 2, 1.5f, 0.16f);
                ShardBurst.Spawn(_debrisMaterial, At(_tapBearing) + Vector3.up * 0.2f, Vector3.up, Heat, Gold, 3, 2.6f, 0.1f);
            }
        }

        /// <summary>The required mould always pulses softly in molten gold so players immediately spot it.</summary>
        void Warm(float dt)
        {
            for (int i = 0; i < _heat.Length; i++)
            {
                float target = i == _right && !Ring.IsCast
                    ? Mathf.Max(0.32f + 0.22f * Mathf.Sin(Time.time * 3.2f), 0.8f * Ring.Poured / Ring.Needed)
                    : 0f;
                _heat[i] = Mathf.MoveTowards(_heat[i], Ring.PouringInto == i ? 1f : target, dt * 0.9f);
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
