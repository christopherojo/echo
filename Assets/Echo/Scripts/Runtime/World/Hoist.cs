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
    /// The cargo sled up to the kiln court (<see cref="HoistRide"/>). It carries whoever stands on it; enemies come aboard on the
    /// way and drag it, so it only gets on once they are off it. Whoever goes over its edge is put back on it, hurt; enemies mind
    /// the edge and only fall if a blow throws them. Once its gear is in place a light runs down its chain to it, and the smithy's
    /// counterweight hangs beside it for all to see.
    /// </summary>
    public sealed class Hoist : MonoBehaviour, IStageWork
    {
        const float RideBelow = 0.5f, RideAbove = 3f, Settle = 0.05f;

        /// <summary>This far under its floor somebody has fallen off (m).</summary>
        const float Fallen = 2.2f;

        /// <summary>Somebody this near its foot waits for it (m).</summary>
        const float WaitReach = 10f;

        /// <summary>Its own attacks don't carry an enemy nearer to the edge than this (m); for so long after a blow they may (s).</summary>
        const float EdgeKeep = 0.55f, Thrown = 0.7f;

        /// <summary>An enemy no higher than this over the floor stands on it (m).</summary>
        const float StandsUpTo = 0.25f;

        /// <summary>Nobody comes aboard nearer to a player than this (m).</summary>
        const float BoardClear = 2.2f;

        /// <summary>Those who come a second time come this much further up (0-1).</summary>
        const float AgainLater = 0.08f;

        /// <summary>The counterweight falls this fast once it is hung on, and strikes the end of its chain (m/s).</summary>
        const float WeightFalls = 9f;

        static readonly Color MemoryColor = new Color(0.62f, 0.4f, 1f), SparkColor = new Color(1f, 0.78f, 0.35f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AshforgeConfig _config;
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

        [Tooltip("The weight on its chain beside the foot, and the chain: one metre long, hanging from its origin.")]
        [SerializeField] Transform _weight;
        [SerializeField] Transform _weightChain;

        [Tooltip("How far under the pulley the weight hangs: before, once it is on, and with the sled at the top (m).")]
        [SerializeField] Vector3 _weightHangs = new Vector3(1.4f, 4.2f, 10f);

        [Tooltip("The lamps from the drive along the chain, down to the sled.")]
        [SerializeField] LampRun _lamps;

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
        readonly Dictionary<Enemy, (float health, float free)> _footing = new Dictionary<Enemy, (float, float)>();
        bool[] _boarded;
        float _hang;
        float _strain;
        float _boardRest;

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
            _boarded = new bool[_boarders.Length * 2];
            _hang = _weightHangs.x;
            Present();
        }

        const int GearIn = 1, IsUp = 2, WeightOn = 4;

        /// <summary>Its gear is in, it is at the top, the counterweight hangs on it: one bit each.</summary>
        public int Done => (Ride.Phase != HoistPhase.Idle ? GearIn : 0) | (Ride.Phase == HoistPhase.Above ? IsUp : 0) | (_counterweight.IsDone ? WeightOn : 0);

        public void SetDone(int done)
        {
            if ((done & IsUp) != 0)
            {
                Ride.StandAbove();
            }

            if ((done & GearIn) != 0)
            {
                StandReady();
            }

            if ((done & WeightOn) != 0)
            {
                _hang = Mathf.Lerp(_weightHangs.y, _weightHangs.z, Ride.Share);
            }
        }

        /// <summary>The gear has been in its hub for long.</summary>
        public void StandReady()
        {
            Ride.Start();
            _lamps.LightUp();
            Present();
        }

        /// <summary>The gear is in its hub: the light runs down the chain to the sled, and the camera with it.</summary>
        public void Release()
        {
            Ride.Start();
            _lamps.Wave.Start();
            MechanismCameraFocus.Play(this, _below + Vector3.up * 1.5f, duration: 2.4f, focusWeight: 7f);
        }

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

            Hang(Time.deltaTime);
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

            Board(Time.deltaTime);
            KeepOn();
            Strain(crowd, Time.deltaTime);
        }

        /// <summary>The counterweight drops as soon as it is hung on, and goes down as the sled goes up.</summary>
        void Hang(float dt)
        {
            float wanted = _counterweight.IsDone ? Mathf.Lerp(_weightHangs.y, _weightHangs.z, Ride.Share) : _weightHangs.x;
            if (_hang < wanted && wanted - _hang <= WeightFalls * dt && _hang < _weightHangs.y)
            {
                CameraShake.Add(0.45f);
                ShardBurst.Spawn(_debrisMaterial, _weight.position, Vector3.up, SparkColor, Color.white, 26, 6f, 0.16f);
                ShardBurst.Spawn(_debrisMaterial, _sled.position + Vector3.up * 0.3f, Vector3.up, SparkColor, Color.white, 16, 5f, 0.14f);
            }

            _hang = Mathf.MoveTowards(_hang, wanted, WeightFalls * dt);
            _weight.position = _weightChain.position + Vector3.down * _hang;
            _weightChain.localScale = new Vector3(1f, _hang, 1f);
        }

        /// <summary>With enemies on it and no counterweight it grinds along its track: sparks fly, and it shivers.</summary>
        void Strain(int crowd, float dt)
        {
            if (crowd == 0 || _counterweight.IsDone || (_strain -= dt) > 0f)
            {
                return;
            }

            _strain = 0.35f;
            CameraShake.Add(0.05f);
            for (int side = -1; side <= 1; side += 2)
            {
                ShardBurst.Spawn(_debrisMaterial, _sled.position + new Vector3(side * _half.x * 0.8f, -0.3f, _half.y * 0.8f), Vector3.back + Vector3.down * 0.3f, SparkColor, Color.white, 5, 5f, 0.1f);
            }
        }

        /// <summary>Those who came aboard don't run or lunge over the edge. Only a blow throws them off.</summary>
        void KeepOn()
        {
            foreach (Enemy enemy in _enemies)
            {
                float health = enemy.Health.Current;
                (float health, float free) footing = _footing.TryGetValue(enemy, out (float, float) known) ? known : (health, 0f);
                footing = (health, health < footing.health ? Time.time + Thrown : footing.free);
                _footing[enemy] = footing;
                Vector3 off = enemy.transform.position - _sled.position;
                if (Time.time < footing.free || off.y < -RideBelow || off.y > RideAbove || Mathf.Abs(off.x) > _half.x + 0.9f || Mathf.Abs(off.z) > _half.y + 0.9f)
                {
                    continue;
                }

                var back = new Vector3(Mathf.Clamp(off.x, EdgeKeep - _half.x, _half.x - EdgeKeep) - off.x, 0f, Mathf.Clamp(off.z, EdgeKeep - _half.y, _half.y - EdgeKeep) - off.z);
                if (back != Vector3.zero)
                {
                    // A little up as well if it has sunk beside the floor, or that would be a wall to it.
                    enemy.Ride(back + Vector3.up * Mathf.Max(0f, -off.y));
                }

                // Lifted, it no longer knows that it stands, and feet in the air feel no edge: put it down on the floor again.
                if (Mathf.Abs(off.x) < _half.x && Mathf.Abs(off.z) < _half.y && off.y < StandsUpTo)
                {
                    enemy.Ride(Vector3.down * Settle);
                }
            }
        }

        void CollectRiders(out int living, out bool waitsBelow)
        {
            _riders.Clear();
            living = 0;
            waitsBelow = false;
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
                    player.FallOff(_sled.position + Vector3.up * 0.1f, nearPartner: true);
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
            MovingPlatformPhysics.CarryLying(_joinManager.Players, IsAboard, by);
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

        /// <summary>One by one, and only while there is room: whoever finds it full waits, and misses it if it gets to the top first.</summary>
        void Board(float dt)
        {
            _boardRest -= dt;
            bool together = Difficulty.Together(_joinManager.Players.Count);
            int party = _joinManager.Players.Count, all = _boarders.Length + Difficulty.More(_boarders.Length, party);
            int most = (together ? _config.HoistMostForTwo : _config.HoistMost) + BossHerd.OneMore(party);
            for (int nth = 0; nth < Mathf.Min(all, _boarded.Length); nth++)
            {
                // From the third fighter on some kinds come a second time, a little later than the first.
                int i = nth % _boarders.Length;
                if (_boarded[nth] || Ride.Share < _boardAt[i] + (nth == i ? 0f : AgainLater))
                {
                    continue;
                }

                if (_boardForTwo[i] && !together)
                {
                    _boarded[nth] = true;
                    continue;
                }

                if (_boardRest > 0f || _enemies.Count >= most)
                {
                    return;
                }

                _boarded[nth] = true;
                _boardRest = _config.HoistBoardsEvery;
                Vector3 place = new Vector3(_boardPlace[i].x, 0.08f, _boardPlace[i].y);
                if (PartyFight.Anyone(_joinManager.Players, player => (player - _sled.position - place).sqrMagnitude < BoardClear * BoardClear))
                {
                    place = new Vector3(-place.x, place.y, -place.z);
                }

                Vector3 at = _sled.position + place;
                Vector3 inward = _sled.position - at;
                inward.y = 0f;
                Enemy enemy = Instantiate(_boarders[i], at, Quaternion.LookRotation(inward.sqrMagnitude > 0.01f ? inward : Vector3.back));
                enemy.name = _boarders[i].name;
                enemy.Initialize(_joinManager.Players, alert: true);
                enemy.GivesMemory = PartyReturn.IsFirstTry;
                enemy.MemoryShare = Difficulty.ShareOf(_boarders.Length, all);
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
            _footing.Clear();
            _boardRest = 0f;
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
            Physics.SyncTransforms();
        }
    }
}
