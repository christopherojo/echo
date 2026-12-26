using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// The columns of metal in Ashforge's lake (<see cref="LavaColumn"/>). One climbs beside the way, its first drops fall on the way itself
    /// and lie there glowing, and then the rest comes down on them. It hurts whoever stands there, of either side, and stays hot for
    /// a moment. It never covers a channel's whole width.
    /// </summary>
    public sealed class LavaColumns : MonoBehaviour
    {
        /// <summary>The first drops: one where the middle will be, the others this far round it at most (m).</summary>
        const int Drops = 5;
        const float DropSize = 0.24f, LumpSize = 1.05f, DropPool = 0.2f;

        /// <summary>How high they fly over the straight way there (m).</summary>
        const float DropArc = 1.4f, LumpArc = 2.6f;

        /// <summary>Feet this far over the metal are clear of it (m).</summary>
        const float Clear = 1.4f;

        /// <summary>It turns this fast (degrees a second).</summary>
        const float Turn = 26f;

        static readonly Color Bright = new Color(1f, 0.72f, 0.3f), Heat = new Color(1f, 0.42f, 0.08f), Dull = new Color(0.72f, 0.26f, 0.12f);
        static readonly PlayerController[] Nobody = new PlayerController[0];
        static Mesh _ball;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AshforgeConfig _config;
        [SerializeField] SlagField _field;

        [Tooltip("Each column, its top at its origin.")]
        [SerializeField] Transform[] _columns = new Transform[0];

        [Tooltip("Where they come down, whose place each is, and the channel it lies on (-1: stone).")]
        [SerializeField] Vector3[] _spots = new Vector3[0];
        [SerializeField] int[] _spotColumns = new int[0];
        [SerializeField] int[] _spotChannels = new int[0];

        [Tooltip("The metal on the ground, and in the air.")]
        [SerializeField] Material _molten;
        [SerializeField] Material _glow;
        [SerializeField] Material _debrisMaterial;

        /// <summary>A lump in the air.</summary>
        sealed class Lump
        {
            public Transform Body;
            public Vector3 From, To;
            public float Age, Time, Arc, Size;

            /// <summary>The spot it falls on, if it is one of the first drops: it lies there until the rest comes.</summary>
            public int Leaves = -1;
        }

        readonly List<Lump> _lumps = new List<Lump>();
        readonly List<(MoltenPool Pool, int Channel)> _pools = new List<(MoltenPool, int)>();
        LavaColumn[] _work;

        /// <summary>Where each comes down this time, and came down last time (-1: nowhere yet).</summary>
        int[] _aims, _last;

        public IReadOnlyList<LavaColumn> Work => _work;
        public IReadOnlyList<Vector3> Spots => _spots;

        /// <summary>The spot a column has climbed for; -1 while it rests.</summary>
        public int AimOf(int column) => _aims[column];

        /// <summary>Players the metal has come down on, for tests.</summary>
        public int Struck { get; private set; }

        void Awake()
        {
            _work = new LavaColumn[_columns.Length];
            _aims = new int[_columns.Length];
            _last = new int[_columns.Length];
            for (int i = 0; i < _columns.Length; i++)
            {
                _work[i] = new LavaColumn(_config, i * 1.3f);
                _aims[i] = _last[i] = -1;
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            bool together = Difficulty.Together(_joinManager.Players.Count);
            for (int i = 0; i < _columns.Length; i++)
            {
                LavaColumn column = _work[i];
                int next = column.Phase == LavaPhase.Rest && !_field.Work.Sealed ? Choose(i) : -1;
                column.Together = together;
                column.Tick(dt, next >= 0, _field.Work.Sealed);
                if (column.Climbs)
                {
                    _aims[i] = _last[i] = next;
                    Sound(lib => lib.PourTell, 0.55f, _columns[i].position, SoundRank.Warning);
                }

                if (column.Spits)
                {
                    Spit(i);
                }

                if (column.Throws)
                {
                    Throw(Top(i), GroundOf(_aims[i]), _config.ColumnFlight, LumpArc, LumpSize, -1);
                    Sound(lib => lib.PotLob, 0.8f, _columns[i].position, SoundRank.Usual);
                }

                if (column.Lands)
                {
                    Land(_aims[i], together);
                    _aims[i] = -1;
                }

                Show(i, dt);
            }

            Fly(dt);

            // What lies on a crust goes with it.
            for (int i = _pools.Count - 1; i >= 0; i--)
            {
                (MoltenPool pool, int channel) = _pools[i];
                if (pool == null)
                {
                    _pools.RemoveAt(i);
                }
                else if (channel >= 0 && !_field.Work.IsSolid(channel))
                {
                    pool.Cool();
                }
            }
        }

        static void Sound(System.Func<AudioLibrary, AudioClip> which, float volume, Vector3 at, SoundRank rank, float pitch = 1f) =>
            SoundPlayer.PlayCue(which, volume: volume, pitchJitter: 0.06f, cooldown: 0.06f, worldPos: at, rank: rank, pitch: pitch);

        /// <summary>The place nearest to where somebody is going, not the same one twice running; -1 with nobody near.</summary>
        int Choose(int column)
        {
            int best = -1;
            float nearest = _config.ColumnReach;
            for (int spot = 0; spot < _spots.Length; spot++)
            {
                if (_spotColumns[spot] != column || spot == _last[column])
                {
                    continue;
                }

                foreach (PlayerController player in _joinManager.Players)
                {
                    Vector3 off = player.transform.position + player.transform.forward * 1.5f - _spots[spot];
                    off.y = 0f;
                    if (!player.IsDead && off.magnitude < nearest)
                    {
                        nearest = off.magnitude;
                        best = spot;
                    }
                }
            }

            return best;
        }

        bool IsHard(int spot) => _spotChannels[spot] < 0 || _field.Work.IsSolid(_spotChannels[spot]);

        /// <summary>Where it comes down there now: on the crust, on the stone, or in the lake.</summary>
        Vector3 GroundOf(int spot)
        {
            Vector3 at = _spots[spot];
            at.y = IsHard(spot) ? at.y : _field.Surface;
            return at;
        }

        Vector3 Top(int column) => _columns[column].position + Vector3.down * 0.3f;

        // ---- The first drops, and the rest ---------------------------------------------------------------------------------

        void Spit(int column)
        {
            int spot = _aims[column];
            Vector3 from = Top(column), to = GroundOf(spot);
            float turn = Random.value * 360f;
            for (int i = 0; i < Drops; i++)
            {
                Vector3 aside = i == 0 ? Vector3.zero : Quaternion.Euler(0f, turn + i * 360f / (Drops - 1), 0f) * Vector3.forward * (_config.SplashRadius * Random.Range(0.45f, 0.8f));
                Throw(from, to + aside, _config.ColumnDropFlight * (1f + 0.07f * i), DropArc, DropSize * Random.Range(0.8f, 1.25f), spot);
            }

            ShardBurst.Spawn(_debrisMaterial, from, Vector3.up, Bright, Dull, 10, 4f, 0.14f);
            Sound(lib => lib.EmberTell, 0.6f, to, SoundRank.Warning);
        }

        void Throw(Vector3 from, Vector3 to, float time, float arc, float size, int leaves)
        {
            var body = new GameObject(leaves < 0 ? "Slag Splash" : "Slag Drop");
            body.transform.SetParent(transform, false);
            body.transform.position = from;
            body.transform.localScale = Vector3.one * size;
            body.AddComponent<MeshFilter>().sharedMesh = Ball();
            var renderer = body.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _glow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var trail = body.AddComponent<TrailRenderer>();
            trail.sharedMaterial = _glow;
            trail.time = leaves < 0 ? 0.26f : 0.16f;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, size * 0.7f, 1f, 0f);
            trail.minVertexDistance = 0.1f;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            _lumps.Add(new Lump { Body = body.transform, From = from, To = to, Time = time, Arc = arc, Size = size, Leaves = leaves });
        }

        void Fly(float dt)
        {
            for (int i = _lumps.Count - 1; i >= 0; i--)
            {
                Lump lump = _lumps[i];
                lump.Age += dt;
                float t = lump.Age / lump.Time;
                if (t < 1f)
                {
                    float swell = 1f + 0.14f * Mathf.Sin(lump.Age * 26f);
                    lump.Body.position = Vector3.Lerp(lump.From, lump.To, t) + Vector3.up * (4f * lump.Arc * t * (1f - t));
                    lump.Body.localScale = new Vector3(lump.Size / swell, lump.Size * swell, lump.Size / swell);
                    continue;
                }

                if (lump.Leaves >= 0)
                {
                    // It lies there and glows, but does nothing to anybody.
                    ShardBurst.Spawn(_debrisMaterial, lump.To + Vector3.up * 0.1f, Vector3.up, Bright, Dull, 4, 2.6f, 0.08f);
                    Sound(lib => lib.SlagLand, 0.3f, lump.To, SoundRank.Small, 1.5f);
                    if (IsHard(lump.Leaves))
                    {
                        _pools.Add((MoltenPool.Spawn(_molten, lump.To, DropPool * Random.Range(0.8f, 1.3f), _config.ColumnWarning, 0f, Nobody), _spotChannels[lump.Leaves]));
                    }
                }

                Destroy(lump.Body.gameObject);
                _lumps.RemoveAt(i);
            }
        }

        void Land(int spot, bool together)
        {
            Vector3 at = GroundOf(spot);
            ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.2f, Vector3.up, Bright, Dull, 22, 6.5f, 0.2f);
            ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.3f, Vector3.up, Color.white, Heat, 10, 4f, 0.12f);
            Sound(lib => lib.SlagLand, 1f, at, SoundRank.Usual);
            float share = together ? 1f : _config.AloneDamage;
            foreach (PlayerController player in _joinManager.Players)
            {
                CameraShake.Add(Mathf.Clamp01(1f - Vector3.Distance(player.transform.position, at) / 14f) * 0.3f);
                if (!player.IsDead && IsUnder(player.transform.position, at))
                {
                    Struck++;
                    player.ReceiveHit(new IncomingHit(_config.SplashDamage * share, Aside(spot, player.transform.position - at), _config.SplashKnockback));
                }
            }

            foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (!enemy.IsDead && IsUnder(enemy.transform.position, at))
                {
                    enemy.ReceiveHit(new HitInfo(_config.SplashCrush, AttackKind.Heavy, -1, Aside(spot, enemy.transform.position - at), 0.05f));
                }
            }

            if (IsHard(spot))
            {
                _pools.Add((MoltenPool.Spawn(_molten, at, _config.SplashRadius * 0.8f, _config.SplashHot, _config.SplashBurn * share, _joinManager.Players), _spotChannels[spot]));
            }
        }

        bool IsUnder(Vector3 who, Vector3 at)
        {
            Vector3 off = who - at;
            float up = off.y;
            off.y = 0f;
            return off.magnitude < _config.SplashRadius && Mathf.Abs(up) < Clear;
        }

        /// <summary>Along the channel, and from the lake onto the stone: it throws nobody into the metal.</summary>
        Vector3 Aside(int spot, Vector3 off)
        {
            if (_spotChannels[spot] >= 0)
            {
                Vector3 along = _field.Along(_spotChannels[spot]);
                return Vector3.Dot(off, along) < 0f ? -along : along;
            }

            Vector3 inland = _spots[spot] - _columns[_spotColumns[spot]].position;
            inland.y = 0f;
            return inland.normalized;
        }

        // ---- Looks ------------------------------------------------------------------------------------------------------------

        /// <summary>Thinner the higher it stands, and always turning.</summary>
        void Show(int i, float dt)
        {
            LavaColumn column = _work[i];
            Vector3 at = _columns[i].position;
            at.y = _field.Surface + Mathf.Max(0f, column.Height) * _config.ColumnHeight;
            _columns[i].position = at;
            _columns[i].Rotate(0f, Turn * dt, 0f, Space.World);
            float wide = Mathf.Lerp(1.2f, 0.92f, column.Height) * (1f + 0.03f * Mathf.Sin(Time.time * 5f + i));
            _columns[i].localScale = new Vector3(wide, 1f, wide);
            if (column.Phase == LavaPhase.Swell && Random.value < dt * 9f)
            {
                // It boils over as it climbs.
                Vector3 aside = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward;
                ShardBurst.Spawn(_debrisMaterial, new Vector3(at.x, _field.Surface + 0.15f, at.z) + aside * 0.9f, aside + Vector3.up, Bright, Dull, 3, 3f, 0.12f);
            }
        }

        static Mesh Ball()
        {
            if (_ball == null)
            {
                GameObject shape = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _ball = shape.GetComponent<MeshFilter>().sharedMesh;
                Destroy(shape);
            }

            return _ball;
        }
    }
}
