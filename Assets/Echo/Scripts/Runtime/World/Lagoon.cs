using System;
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
    /// The lagoon's one water and the sluice that raises it (<see cref="LagoonWork"/>). Low, the bed between the piles is a road and the
    /// floats lie in the mud; high, the floats are the road. Whoever goes under lies at the checkpoint until helped up; alone they stand on dry ground again, hurt;
    /// enemies are gone. With three or four players a wheel takes two of them to turn and one to keep; over it hangs a light for each hand
    /// it wants (<see cref="HandLight"/>).
    /// </summary>
    public sealed class Lagoon : MonoBehaviour, IWaterside, IStageWork, IRiddle
    {
        const float EnemyCheck = 0.25f;

        /// <summary>A float's boards lie this high over the water, and its drums reach this far under them (m).</summary>
        const float Freeboard = 0.45f, Draught = 0.74f;
        const float Bob = 0.035f;
        const float DampHeight = 0.6f;

        /// <summary>A wheel's middle is this high over the ground, its ring is this wide, and its light this big (m).</summary>
        const float WheelHigh = 1.25f, WheelRing = 1.3f, WheelLight = 0.5f;

        /// <summary>The lights over a wheel: so high over its middle, and so far apart (m).</summary>
        const float HandsHigh = 1.9f, HandsApart = 0.7f;

        static readonly Color Spray = new Color(0.72f, 0.8f, 1f), SprayShade = new Color(0.42f, 0.48f, 0.86f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] FenlightConfig _config;
        [SerializeField] StageNotes _notes;

        [Tooltip("Go up and down with it: the surface, and what floats on it. Built with the water at 0.")]
        [SerializeField] Transform[] _afloat = Array.Empty<Transform>();

        [Tooltip("The floats people cross on, their boards at their origins, and the ground under each.")]
        [SerializeField] Transform[] _floats = Array.Empty<Transform>();
        [SerializeField] float[] _beds = Array.Empty<float>();

        [SerializeField] float _low = -2.38f;
        [SerializeField] float _high = 0.1f;

        [Tooltip("The sluice's wheels, which turn round their z.")]
        [SerializeField] Transform[] _wheels = Array.Empty<Transform>();

        [Tooltip("Called when the sluice opens.")]
        [SerializeField] GuardPost[] _ambush = Array.Empty<GuardPost>();

        [Tooltip("Ground under water of its own: middle (x, z), reach, and height.")]
        [SerializeField] Vector4 _pool;

        [Tooltip("Beds nobody climbs out of: x and z of one corner, then x and z of the other. Whoever gets down there is taken with the water low, too.")]
        [SerializeField] Vector4[] _sinks = Array.Empty<Vector4>();

        [Tooltip("Where the old roads run down into it, corners as above: only there one may wade once it is high. Everywhere else what lies under it is no floor.")]
        [SerializeField] Vector4[] _shallows = Array.Empty<Vector4>();
        [SerializeField] Material _debrisMaterial;
        [SerializeField] MirrorView _mirror;

        [Tooltip("The rings and the lights at the wheels, and what else shines there, one for each wheel.")]
        [SerializeField] Material _ringMaterial;
        [SerializeField] SmallLight[] _wheelLights = Array.Empty<SmallLight>();

        static readonly int CoverId = Shader.PropertyToID("_Cover");
        static readonly int MirrorId = Shader.PropertyToID("_Mirror");
        static readonly Rect BasinArea = Rect.MinMaxRect(-42f, 54f, 16f, 94f);

        readonly Dictionary<PlayerController, Vector3> _firm = new Dictionary<PlayerController, Vector3>(), _dry = new Dictionary<PlayerController, Vector3>();
        readonly Dictionary<PlayerController, int> _falls = new Dictionary<PlayerController, int>();
        readonly List<PlayerController> _settleQueue = new List<PlayerController>();
        bool[] _held, _kept;
        HandPlaces[] _turning;
        HandLight[][] _hands;
        float[] _dip;
        DustCloud _spray;
        Material _waterMat;
        float _shownCover = 0.56f;
        float _sinceCheck;
        StandRing[] _rings;
        CallLight[] _calls;
        float[] _before;
        bool _waitsForThem;

        /// <summary>Before the water would take somebody it has caught down there, it stops this far short of it (m).</summary>
        const float Mercy = 0.12f;

        /// <summary>So high over the water a jump may go (m).</summary>
        const float JumpHigh = 3f;

        public LagoonWork Work { get; private set; }
        public float Surface => Mathf.Lerp(_low, _high, Work.Level);
        public Vector3 Wheel(int wheel) => _wheels[wheel].position;

        /// <summary>How many hands a wheel takes and has, with three or four. One and two are asked for none: whoever is there turns it.</summary>
        public HandPlaces HandsAt(int wheel) => _turning[wheel];
        public IReadOnlyList<Transform> Floats => _floats;

        /// <summary>How often the water has taken this player, and how many enemies.</summary>
        public int Falls(PlayerController player) => _falls.TryGetValue(player, out int count) ? count : 0;
        public int Drowned { get; private set; }
        public event Action Risen;

        void Awake()
        {
            Work = new LagoonWork(_wheels.Length, _config.WheelTime, _config.RiseTime);
            _held = new bool[_wheels.Length];
            _kept = new bool[_wheels.Length];
            _turning = Array.ConvertAll(_wheels, _ => new HandPlaces(_config.WheelHands));
            _hands = Array.ConvertAll(_turning, turning =>
            {
                var lights = new HandLight[turning.Most];
                for (int i = 0; i < lights.Length; i++)
                {
                    lights[i] = new HandLight(transform, 0.38f);
                }

                return lights;
            });
            _dip = new float[_floats.Length];
            _spray = new DustCloud(transform, _debrisMaterial, Spray, SprayShade, 500);
            if (_afloat != null && _afloat.Length > 0 && _afloat[0] != null)
            {
                Renderer r = _afloat[0].GetComponentInChildren<Renderer>();
                if (r != null)
                {
                    _waterMat = r.material;
                    if (_waterMat.HasProperty(MirrorId))
                    {
                        _waterMat.SetFloat(MirrorId, 0f);
                    }
                    if (_waterMat.HasProperty(CoverId))
                    {
                        _waterMat.SetFloat(CoverId, _shownCover);
                    }
                }
            }

            _before = new float[_wheels.Length];
            _rings = Array.ConvertAll(_wheels, _ => new StandRing(transform, _ringMaterial, WheelRing));
            _calls = Array.ConvertAll(_wheels, _ => new CallLight(transform, null, _debrisMaterial, WheelLight));
            Settle();
        }

        /// <summary>Whether something at that place is in water.</summary>
        public bool IsWet(Vector3 at)
        {
            return at.y < (InPool(at) ? _pool.w : Surface);
        }

        bool InPool(Vector3 at) => new Vector2(at.x - _pool.x, at.z - _pool.y).sqrMagnitude < _pool.z * _pool.z;

        /// <summary>A float's boards are awash too, so that there is no dry place out on the water.</summary>
        public bool IsDamp(Vector3 feet) => IsWet(feet + Vector3.down * DampHeight);

        void OnEnable() => Enemy.Water = this;

        void OnDisable()
        {
            if (ReferenceEquals(Enemy.Water, this))
            {
                Enemy.Water = null;
            }
        }

        public bool IsSolved => Work.IsOpen;

        /// <summary>The wheel that isn't home yet.</summary>
        public Vector3 Place => Wheel(Work.Turned(0) < 1f ? 0 : _wheels.Length - 1);

        /// <summary>
        /// Both wheels run home by themselves, and the water rises. Turned by hand nobody is down there then; now somebody may be,
        /// and it only follows them up as they climb out.
        /// </summary>
        public void Solve()
        {
            if (!Work.IsOpen)
            {
                Work.Open();
                _waitsForThem = true;
                Opened();
            }
        }

        void Opened()
        {
            CameraShake.Add(0.6f);
            foreach (GuardPost post in _ambush)
            {
                post.Call();
            }
        }

        /// <summary>It would take somebody if it rose any further. Whoever is in the air is asked again when they land.</summary>
        bool WouldTake(PlayerController player)
        {
            Vector3 at = player.transform.position;
            if (player.IsDead || IsIn(_sinks, at))
            {
                return false;
            }

            if (!player.IsGrounded)
            {
                return Work.Waits && at.y < Surface + JumpHigh;
            }

            return at.y < Surface + Mercy - (InPool(at) || IsIn(_shallows, at) ? _config.WadeDepth : _config.SwimDepth);
        }

        public int Done => Work.IsOpen ? 1 : 0;

        public void SetDone(int done) => Flood();

        /// <summary>High at once, for whoever begins further on.</summary>
        public void Flood()
        {
            Work.Flood();
            Settle();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Work.Hold = players.Count > 1 ? _config.WheelHold : _config.WheelHoldAlone;
            int wanted = HandPlaces.Standing(players) > 2 && !Work.IsOpen ? _config.WheelHands : 0;
            for (int i = 0; i < _wheels.Length; i++)
            {
                Vector3 wheel = _wheels[i].position;
                float before = _before[i] = Work.Turned(i);
                bool IsAt(Vector3 at) => Mathf.Abs(at.y - wheel.y) < 2.4f && new Vector2(at.x - wheel.x, at.z - wheel.z).magnitude < _config.WheelReach;
                _kept[i] = PartyFight.Anyone(players, IsAt);
                _turning[i].Tick(wanted, players.Count, (one, _) => !players[one].IsDead && IsAt(players[one].transform.position));
                _held[i] = _kept[i] && _turning[i].AreAllHeld;
                if (before >= 1f && !_kept[i] && !Work.IsOpen)
                {
                    // It shivers while it holds, so that they see it won't for long.
                    _wheels[i].localRotation = Quaternion.Euler(0f, 0f, 2.5f * Mathf.Sin(Time.time * 34f));
                }
            }

            bool wasHigh = Work.IsHigh;
            Work.Waits = _waitsForThem && AnyoneBelow(players);
            if (Work.Tick(dt, _held, _kept))
            {
                Opened();
            }

            for (int i = 0; i < _wheels.Length; i++)
            {
                if (Work.IsOpen || _held[i] || Work.Turned(i) < 1f)
                {
                    _wheels[i].localRotation = Quaternion.Euler(0f, 0f, -Work.Turned(i) * 540f);
                }
            }

            ShowWheels(dt);
            ShowHands(players, dt);
            if (!wasHigh && Work.IsHigh)
            {
                Risen?.Invoke();
            }

            Load(dt, players);
            UpdateBasinClarity(dt, players);
            Settle();
            Take(players);
            Drown(dt);
        }

        bool AnyoneBelow(IReadOnlyList<PlayerController> players)
        {
            foreach (PlayerController player in players)
            {
                if (WouldTake(player))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A light on each wheel until the sluice is open, and a ring that closes round whoever turns it. One that waits for the other beats faster.</summary>
        void ShowWheels(float dt)
        {
            for (int i = 0; i < _wheels.Length; i++)
            {
                Vector3 hub = _wheels[i].position, foot = hub + Vector3.down * WheelHigh;
                float turned = Work.Turned(i);
                bool waits = false;
                for (int other = 0; other < _wheels.Length; other++)
                {
                    waits |= other != i && Work.Turned(other) > 0.5f;
                }

                if (_before[i] < 1f && turned >= 1f)
                {
                    _rings[i].Burst(foot);
                }

                _rings[i].Tick(dt, !Work.IsOpen, foot, Work.IsOpen ? 0f : turned);
                _calls[i].Tick(dt, !Work.IsOpen && turned < 1f, hub + Vector3.back * 0.45f, waits);
                if (i < _wheelLights.Length && _wheelLights[i] != null)
                {
                    _wheelLights[i].Glow = Mathf.MoveTowards(_wheelLights[i].Glow, Work.IsOpen ? 0f : 0.7f + 0.3f * Mathf.Sin(Time.time * 3f), dt * 2f);
                }
            }
        }

        /// <summary>As many lights over each wheel as it takes hands to turn it.</summary>
        void ShowHands(IReadOnlyList<PlayerController> players, float dt)
        {
            for (int i = 0; i < _wheels.Length; i++)
            {
                for (int hand = 0; hand < _hands[i].Length; hand++)
                {
                    int holder = _turning[i].HolderOf(hand);
                    _hands[i][hand].Tick(dt, hand < _turning[i].Wanted && Work.Turned(i) < 1f, HandLight.InRow(_wheels[i].position + Vector3.up * HandsHigh, hand, _hands[i].Length, HandsApart),
                        holder == HandPlaces.Nobody ? (Color?)null : players[holder].Color);
                }
            }
        }

        /// <summary>Smoothly clears the central submerged basin water so walkable stone routes show unmistakably.</summary>
        void UpdateBasinClarity(float dt, IReadOnlyList<PlayerController> players)
        {
            if (_waterMat == null || !_waterMat.HasProperty(CoverId))
            {
                return;
            }

            bool nearOrInBasin = PartyFight.Anyone(players, at => BasinArea.Contains(new Vector2(at.x, at.z)));
            float wanted = nearOrInBasin ? 0.22f : Work.Level < 0.35f ? 0.42f : 0.62f;
            _shownCover = Mathf.MoveTowards(_shownCover, wanted, dt * 1.1f);
            _waterMat.SetFloat(CoverId, _shownCover);
        }

        /// <summary>A float goes down a little under whoever stands on it.</summary>
        void Load(float dt, IReadOnlyList<PlayerController> players)
        {
            for (int i = 0; i < _floats.Length; i++)
            {
                Vector3 place = _floats[i].position;
                bool loaded = PartyFight.Anyone(players, at => Mathf.Abs(at.y - place.y) < 0.6f && Mathf.Abs(at.x - place.x) < 2.4f && Mathf.Abs(at.z - place.z) < 2.4f);
                _dip[i] = Mathf.MoveTowards(_dip[i], loaded ? _config.FloatDip : 0f, dt * 0.5f);
            }
        }

        void Settle()
        {
            float surface = Surface;
            foreach (Transform thing in _afloat)
            {
                Vector3 at = thing.position;
                thing.position = new Vector3(at.x, surface, at.z);
            }

            bool movedAnyFloat = false;
            for (int i = 0; i < _floats.Length; i++)
            {
                float swims = surface + Freeboard - _dip[i] + Bob * Mathf.Sin(Time.time * 1.1f + i * 1.7f), lies = _beds[i] + Draught;
                Vector3 at = _floats[i].position;
                float before = at.y;
                at.y = Mathf.Max(swims, lies);
                float up = at.y - before;
                if (Mathf.Abs(up) <= 1e-5f)
                {
                    continue;
                }

                movedAnyFloat = true;
                _settleQueue.Clear();

                if (_joinManager != null && up > 0f)
                {
                    // Pass 1 (rising): carry all riders on this float before moving the float upward.
                    foreach (PlayerController player in _joinManager.Players)
                    {
                        if (player == null || player.IsDead)
                        {
                            continue;
                        }

                        Vector3 off = _floats[i].InverseTransformPoint(player.transform.position);
                        if (Mathf.Abs(off.x) < 2.3f && Mathf.Abs(off.z) < 2.3f && off.y >= -0.4f && off.y <= 1.2f)
                        {
                            Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                                player, Vector3.up * up, before, at.y, carryHorizontalWhileAirborne: false, out bool shouldSettle);
                            if (carry.sqrMagnitude > 1e-10f)
                            {
                                player.Ride(carry);
                            }

                            if (shouldSettle)
                            {
                                _settleQueue.Add(player);
                            }
                        }
                    }

                    // Pass 2: move float + sync transforms once for all riders.
                    _floats[i].position = at;
                    Physics.SyncTransforms();

                    // Pass 3: settle all queued riders onto the updated float deck.
                    float depth = MovingPlatformPhysics.SettleDepthFor(up);
                    for (int r = 0; r < _settleQueue.Count; r++)
                    {
                        _settleQueue[r].SettleOnPlatform(depth);
                    }
                }
                else
                {
                    // Pass 1 (descending): move float + sync transforms first.
                    _floats[i].position = at;
                    if (_joinManager != null)
                    {
                        Physics.SyncTransforms();
                        // Pass 2: carry all riders downward and queue settle.
                        foreach (PlayerController player in _joinManager.Players)
                        {
                            if (player == null || player.IsDead)
                            {
                                continue;
                            }

                            Vector3 off = _floats[i].InverseTransformPoint(player.transform.position);
                            if (Mathf.Abs(off.x) < 2.3f && Mathf.Abs(off.z) < 2.3f && off.y >= -0.4f && off.y <= 0.5f)
                            {
                                Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                                    player, Vector3.up * up, before, at.y, carryHorizontalWhileAirborne: false, out bool shouldSettle);
                                if (carry.sqrMagnitude > 1e-10f)
                                {
                                    player.Ride(carry);
                                }

                                if (shouldSettle)
                                {
                                    _settleQueue.Add(player);
                                }
                            }
                        }

                        // Pass 3: settle all queued riders.
                        float depth = MovingPlatformPhysics.SettleDepthFor(up);
                        for (int r = 0; r < _settleQueue.Count; r++)
                        {
                            _settleQueue[r].SettleOnPlatform(depth);
                        }
                    }
                }

                _settleQueue.Clear();
            }

            if (movedAnyFloat)
            {
                Physics.SyncTransforms();
            }

            if (_mirror != null)
            {
                _mirror.Level = surface;
            }
        }

        /// <summary>
        /// Whether the water has them there. Once it is high it is deep: what lies under it, be it a ledge or the foot of a quay, carries nobody,
        /// except where the old roads run down into it.
        /// </summary>
        public bool IsUnder(Vector3 at)
        {
            bool swims = Work.IsHigh && !InPool(at) && !IsIn(_shallows, at);
            return at.y < (IsIn(_sinks, at) ? _high : Surface) - (swims ? _config.SwimDepth : _config.WadeDepth);
        }

        static bool IsIn(Vector4[] places, Vector3 at)
        {
            foreach (Vector4 sink in places)
            {
                if (at.x > sink.x && at.x < sink.z && at.z > sink.y && at.z < sink.w)
                {
                    return true;
                }
            }

            return false;
        }

        void Take(IReadOnlyList<PlayerController> players)
        {
            foreach (PlayerController player in players)
            {
                if (player.IsDead)
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                if (IsUnder(at))
                {
                    _falls[player] = Falls(player) + 1;
                    CameraShake.Add(0.3f);
                    _spray.Ring(new Vector3(at.x, Surface, at.z), 0.8f, 22, 0.7f);
                    Vector3 back = _firm.TryGetValue(player, out Vector3 last) && !IsUnder(last) ? last : _dry.TryGetValue(player, out Vector3 dry) ? dry : transform.position;
                    player.FallOff(back);
                }
                else if (player.IsGrounded && IsFirm(at))
                {
                    _firm[player] = at;
                    if (at.y > _high)
                    {
                        _dry[player] = at;
                    }
                }
            }
        }

        void Drown(float dt)
        {
            _sinceCheck += dt;
            if (_sinceCheck < EnemyCheck)
            {
                return;
            }

            _sinceCheck = 0f;
            foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (!enemy.IsDead && !enemy.Flies && IsUnder(enemy.transform.position))
                {
                    Drowned++;
                    _spray.Ring(enemy.transform.position, 0.8f, 14, 0.7f);
                    enemy.Drown();
                }
            }
        }

        bool IsFirm(Vector3 at)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 aside = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward * _config.FirmReach;
                if (!Physics.Raycast(at + aside + Vector3.up * 0.6f, Vector3.down, 1.1f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
