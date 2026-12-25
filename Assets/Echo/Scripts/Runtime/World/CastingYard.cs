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

        [Tooltip("Which of them the hub wants (used when randomize is off).")]
        [SerializeField] int _right;
        [SerializeField] bool _randomizeMould = true;
        [SerializeField] int[] _mouldSpokes = new int[0];
        [SerializeField] Vector3 _hubNoteAt;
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
        Transform _tapBeacon;
        Transform _mouldBeacon;
        SmallLight _ladleGlow;
        float _sinceSearch;
        float _sparkTimer;

        public LadleRing Ring { get; private set; }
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
            if (_notes != null && _hubNoteAt != Vector3.zero)
            {
                _notes.SetWords(_hubNoteAt, $"The hoist's drive has lost a wheel. It had {SpokeWord(RequiredSpokes)} spokes.");
            }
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
            Present();
        }

        static string SpokeWord(int spokes) => spokes switch
        {
            3 => "three",
            4 => "four",
            5 => "five",
            6 => "six",
            _ => spokes.ToString(),
        };

        void BuildCues()
        {
            Shader glow = Shader.Find("Echo/Glow") ?? Shader.Find("Unlit/Color");
            Material cueMat = new Material(glow) { name = "LadleCueGlow" };
            if (cueMat.HasProperty("_BaseColor"))
            {
                cueMat.SetColor("_BaseColor", new Color(1f, 0.7f, 0.2f, 0.72f));
            }
            if (cueMat.HasProperty("_Strength"))
            {
                cueMat.SetFloat("_Strength", 1.85f);
            }
            if (cueMat.HasProperty("_Alpha"))
            {
                cueMat.SetFloat("_Alpha", 0.72f);
            }

            _tapBeacon = MakeCueRing("Tap Cue", At(_tapBearing), cueMat);
            if (_right >= 0 && _right < _mouldBearings.Length)
            {
                _mouldBeacon = MakeCueRing("Required Mould Cue", At(_mouldBearings[_right]), cueMat);
            }

            if (_ladle != null)
            {
                var lightGo = new GameObject("Molten Bucket Light");
                lightGo.transform.SetParent(_ladle, false);
                lightGo.transform.localPosition = Vector3.up * 2.5f;
                _ladleGlow = lightGo.AddComponent<SmallLight>();
                _ladleGlow.Glow = 0f;
            }
        }

        Transform MakeCueRing(string name, Vector3 at, Material mat)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = name;
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(transform, false);
            ring.transform.position = at + Vector3.up * 0.14f;
            ring.transform.localScale = new Vector3(2.8f, 0.025f, 2.8f);
            var r = ring.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ring.transform;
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
                    _notes.Say($"Molten full! Push it over the {RequiredSpokes}-spoke mould.", 4f);
                    break;
                case LadleEvent.Tips:
                    CameraShake.Add(0.2f);
                    break;
                case LadleEvent.Poured:
                    _calls[2].Call();
                    _notes.Say($"Half full. Refill under the tap, then pour into {RequiredSpokes} spokes again.", 4.5f);
                    break;
                case LadleEvent.Spoiled:
                    CameraShake.Add(0.5f);
                    ShardBurst.Spawn(_debrisMaterial, LadleAt + Vector3.up * 0.4f, Vector3.up, Heat, Iron, 40, 8f, 0.24f);
                    _notes.Say($"Wrong wheel! The hoist's hub wants {RequiredSpokes} spokes.", 5f);
                    _spoiled.Call();
                    break;
                case LadleEvent.Cast:
                    CameraShake.Add(0.6f);
                    _notes.Say($"The {RequiredSpokes}-spoke gear is cast! Follow it!", 5f);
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

            float pulse = 2.65f + 0.45f * Mathf.Sin(Time.time * 4.2f);
            if (_tapBeacon != null)
            {
                bool showTap = !Ring.IsCast && fill < 0.95f;
                _tapBeacon.gameObject.SetActive(showTap);
                _tapBeacon.localScale = new Vector3(pulse, 0.025f, pulse);
            }

            if (_mouldBeacon != null)
            {
                bool showMould = !Ring.IsCast;
                _mouldBeacon.gameObject.SetActive(showMould);
                float mp = fill >= 0.95f ? 3.1f + 0.6f * Mathf.Sin(Time.time * 6f) : 2.3f + 0.25f * Mathf.Sin(Time.time * 2.5f);
                _mouldBeacon.localScale = new Vector3(mp, 0.025f, mp);
            }

            if (fill >= 0.95f && (_sparkTimer -= Time.deltaTime) <= 0f)
            {
                _sparkTimer = 0.22f;
                ShardBurst.Spawn(_debrisMaterial, LadleAt + Vector3.up * 2.5f, Vector3.up, new Color(1f, 0.92f, 0.35f), Heat, 3, 2.8f, 0.09f);
            }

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
