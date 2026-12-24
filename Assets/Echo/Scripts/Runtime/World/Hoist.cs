using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The cargo sled up to the kiln court (<see cref="HoistRide"/>). It carries whoever stands on it; enemies come aboard on the
    /// way and drag it, so it only gets on once they are off it. Whoever goes over its edge is put back on it, hurt; enemies fall.
    /// </summary>
    public sealed class Hoist : MonoBehaviour
    {
        const float RideBelow = 0.5f, RideAbove = 3f, Settle = 0.05f;

        /// <summary>This far under its floor somebody has fallen off (m).</summary>
        const float Fallen = 2.2f;

        /// <summary>Somebody this near its foot waits for it (m).</summary>
        const float WaitReach = 10f;

        static readonly Color MemoryColor = new Color(0.62f, 0.4f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AshforgeConfig _config;
        [SerializeField] StageNotes _notes;

        [Tooltip("The platform, with its collider; its floor is at its origin.")]
        [SerializeField] Transform _sled;
        [SerializeField] Vector3 _below;
        [SerializeField] Vector3 _above;
        [SerializeField] Vector2 _half = new Vector2(3.8f, 3.3f);

        [Tooltip("Each blocks unless the sled rests at that end.")]
        [SerializeField] GameObject _gateBelow;
        [SerializeField] GameObject _gateAbove;

        [Tooltip("Round its other sides while it rests at that end.")]
        [SerializeField] GameObject _railsBelow;
        [SerializeField] GameObject _railsAbove;

        [Tooltip("The smithy's counterweight.")]
        [SerializeField] HandWheel _counterweight;

        [Header("Who comes aboard")]
        [SerializeField] Enemy[] _boarders = new Enemy[0];

        [Tooltip("How far up (0-1), where on the sled (x, z), and whether only while two play.")]
        [SerializeField] float[] _boardAt = new float[0];
        [SerializeField] Vector2[] _boardPlace = new Vector2[0];
        [SerializeField] bool[] _boardForTwo = new bool[0];
        [SerializeField] Material _debrisMaterial;

        readonly List<PlayerController> _riders = new List<PlayerController>();
        readonly List<PlayerController> _settleQueue = new List<PlayerController>();
        readonly List<Enemy> _enemies = new List<Enemy>();
        Collider _sledFloor;
        bool[] _boarded;
        bool _crowdNoted;
        Transform _boardingRing;

        public HoistRide Ride { get; private set; }

        /// <summary>Those who came aboard and still live.</summary>
        public IReadOnlyList<Enemy> Boarders => _enemies;

        /// <summary>How often a player went over the edge.</summary>
        public int Falls { get; private set; }
        public Vector3 SledAt => _sled.position;

        float SledDeckTopY => _sledFloor != null ? _sledFloor.bounds.max.y : _sled.position.y;

        void Awake()
        {
            _sledFloor = _sled != null ? _sled.GetComponent<Collider>() : null;
            Ride = new HoistRide(Vector3.Distance(_below, _above), _config.HoistSpeed, _config.HoistHold);
            _boarded = new bool[_boarders.Length];
            BuildBoardingCue();
            Present();
        }

        void BuildBoardingCue()
        {
            Shader glow = Shader.Find("Echo/Glow") ?? Shader.Find("Unlit/Color");
            var cueMat = new Material(glow) { name = "HoistGuideCue" };
            if (cueMat.HasProperty("_BaseColor"))
            {
                cueMat.SetColor("_BaseColor", new Color(1f, 0.78f, 0.28f, 0.65f));
            }
            if (cueMat.HasProperty("_Strength"))
            {
                cueMat.SetFloat("_Strength", 1.7f);
            }
            if (cueMat.HasProperty("_Alpha"))
            {
                cueMat.SetFloat("_Alpha", 0.65f);
            }

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Hoist Boarding Cue";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(_sled, false);
            ring.transform.localPosition = Vector3.up * 0.08f;
            ring.transform.localScale = new Vector3(3.6f, 0.025f, 3.6f);
            var r = ring.GetComponent<Renderer>();
            r.sharedMaterial = cueMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _boardingRing = ring.transform;
        }

        /// <summary>The gear is in its hub.</summary>
        public void Release() => Ride.Start();

        bool IsAboard(Vector3 at)
        {
            Vector3 off = at - _sled.position;
            return Mathf.Abs(off.x) < _half.x && Mathf.Abs(off.z) < _half.y && off.y >= -RideBelow && off.y <= RideAbove;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            CollectRiders(out int living, out bool waitsBelow);
            int crowd = CountCrowd();
            Ride.CrowdedShare = _counterweight.IsDone ? _config.WeightedShare : _config.CrowdedShare;
            HoistPhase was = Ride.Phase;
            float moved = Ride.Tick(_riders.Count, living, crowd, waitsBelow, Time.deltaTime);
            if (was != Ride.Phase)
            {
                CameraShake.Add(0.25f);
                if (Ride.Phase == HoistPhase.Below)
                {
                    Forget();
                }
            }

            if (moved != 0f)
            {
                Carry((_above - _below).normalized * moved);
            }
            else if (was != Ride.Phase)
            {
                Present();
            }

            if (Ride.Phase != HoistPhase.Climbing)
            {
                return;
            }

            Board();
            if (crowd > 0 && !_crowdNoted && !_counterweight.IsDone)
            {
                _crowdNoted = true;
                _notes.Say("Their weight drags the hoist. Clear it!", 4f);
            }
        }

        void CollectRiders(out int living, out bool waitsBelow)
        {
            _riders.Clear();
            living = 0;
            waitsBelow = false;
            bool together = _joinManager.Players.Count > 1;
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 at = player.transform.position;
                bool aboard = !player.IsDead && IsAboard(at);

                // Nobody waits for a player whose controller is gone.
                if (player.IsDead || !aboard && player.InputSource.Devices.Count == 0)
                {
                    continue;
                }

                living++;
                bool below = (at - _below).sqrMagnitude < WaitReach * WaitReach;
                waitsBelow |= below && !aboard;
                if (!aboard && !below && Ride.Phase == HoistPhase.Climbing && at.y < _sled.position.y - Fallen)
                {
                    Falls++;
                    player.CarryTo(_sled.position + Vector3.up * 0.1f, _config.HoistFallDamage * (together ? 1f : _config.AloneDamage));
                    aboard = !player.IsDead;
                }

                if (aboard)
                {
                    _riders.Add(player);
                }
            }
        }

        int CountCrowd()
        {
            int crowd = 0;
            _enemies.RemoveAll(enemy => enemy == null || enemy.IsDead);
            foreach (Enemy enemy in _enemies)
            {
                Vector3 at = enemy.transform.position;
                if (at.y < _sled.position.y - Fallen)
                {
                    enemy.Drown();
                }
                else if (IsAboard(at))
                {
                    crowd++;
                }
            }

            return crowd;
        }

        void Carry(Vector3 by)
        {
            float oldDeckY = SledDeckTopY;
            float newDeckY = oldDeckY + by.y;
            bool up = by.y > 0f;
            if (!up)
            {
                Present();
            }

            _settleQueue.Clear();
            foreach (PlayerController rider in _riders)
            {
                Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                    rider, by, oldDeckY, newDeckY, carryHorizontalWhileAirborne: true, out bool shouldSettle);
                if (carry.sqrMagnitude > 1e-10f)
                {
                    rider.Ride(carry);
                }

                if (shouldSettle)
                {
                    _settleQueue.Add(rider);
                }
            }

            foreach (Enemy enemy in _enemies)
            {
                if (IsAboard(enemy.transform.position))
                {
                    enemy.Ride(by);
                }
            }

            if (up)
            {
                Present();
            }

            float depth = Mathf.Max(Settle, MovingPlatformPhysics.SettleDepthFor(by.y));
            for (int i = 0; i < _settleQueue.Count; i++)
            {
                _settleQueue[i].SettleOnPlatform(depth);
            }

            _settleQueue.Clear();
        }

        void Board()
        {
            bool together = _joinManager.Players.Count > 1;
            for (int i = 0; i < _boarders.Length; i++)
            {
                if (_boarded[i] || Ride.Share < _boardAt[i])
                {
                    continue;
                }

                _boarded[i] = true;
                if (_boardForTwo[i] && !together)
                {
                    continue;
                }

                Vector3 at = _sled.position + new Vector3(_boardPlace[i].x, 0.08f, _boardPlace[i].y);
                Vector3 inward = _sled.position - at;
                inward.y = 0f;
                Enemy enemy = Instantiate(_boarders[i], at, Quaternion.LookRotation(inward.sqrMagnitude > 0.01f ? inward : Vector3.back));
                enemy.name = _boarders[i].name;
                enemy.Initialize(_joinManager.Players, alert: true);
                ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.9f, Vector3.up, MemoryColor, Color.white, 22, 5f, 0.2f);
                _enemies.Add(enemy);
            }
        }

        /// <summary>Down again: whoever was on it is gone, and will come again.</summary>
        void Forget()
        {
            foreach (Enemy enemy in _enemies)
            {
                if (enemy != null)
                {
                    Destroy(enemy.gameObject);
                }
            }

            _enemies.Clear();
            System.Array.Clear(_boarded, 0, _boarded.Length);
        }

        void Present()
        {
            _sled.position = Vector3.Lerp(_below, _above, Ride.Share);
            bool below = Ride.Phase == HoistPhase.Idle || Ride.Phase == HoistPhase.Below, above = Ride.Phase == HoistPhase.Above;
            _railsBelow.SetActive(below);
            _railsAbove.SetActive(above);
            _gateBelow.SetActive(!below);
            _gateAbove.SetActive(!above);
            if (_boardingRing != null)
            {
                bool showCue = Ride.Phase == HoistPhase.Below || Ride.Phase == HoistPhase.Idle;
                _boardingRing.gameObject.SetActive(showCue);
                if (showCue)
                {
                    float pulse = 3.2f + 0.65f * Mathf.Sin(Time.time * 4f);
                    _boardingRing.localScale = new Vector3(pulse, 0.025f, pulse);
                }
            }

            Physics.SyncTransforms();
        }
    }
}
