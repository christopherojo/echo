using System;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>
    /// The log pond: rafts drift across it and over the weir (<see cref="LogDrift"/>), and people cross by jumping from one to the
    /// next as they go. A raft carries one of them; under two it goes down, so each has to find their own way over. Whoever falls in
    /// lies at the checkpoint until helped up; alone they stand ashore again, hurt.
    /// </summary>
    public sealed class LogPond : MonoBehaviour
    {
        public const int PerLane = 5;
        const float Gap = 12f;

        /// <summary>A raft deeper under than this is no place to pull anybody out onto (m).</summary>
        const float TooDeep = 0.3f;

        /// <summary>Whoever goes in right beside a raft, no further from its middle than this, still gets hold of it (m).</summary>
        const float Grasp = 2.2f;

        /// <summary>The boards lie this high over the water (m).</summary>
        const float Freeboard = 0.62f;

        const float HalfWide = 1.45f, HalfLong = 2.65f;

        /// <summary>Riders are pressed onto the boards after each move, or their controllers would report leaving the ground (m).</summary>
        const float Press = 0.03f;

        static readonly Color Spray = new Color(0.9f, 0.97f, 0.98f), SprayShade = new Color(0.45f, 0.72f, 0.74f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] GreenwoodConfig _config;

        [Tooltip("Lane by lane, five to each, their boards at their origins.")]
        [SerializeField] Transform[] _rafts = Array.Empty<Transform>();

        [Tooltip("The river down the lanes, from its upper end: z, the middle's x, how far the outer lanes are from it, and the surface.")]
        [SerializeField] Vector4[] _river = Array.Empty<Vector4>();

        [Tooltip("Below here (z) the river is too near the weir to be pulled out onto a raft.")]
        [SerializeField] float _lastZ;

        [Tooltip("The water people may fall into: x, z.")]
        [SerializeField] Rect _water;
        [SerializeField] Material _debrisMaterial;

        readonly Dictionary<PlayerController, Vector3> _firm = new Dictionary<PlayerController, Vector3>();
        readonly Dictionary<PlayerController, int> _falls = new Dictionary<PlayerController, int>();
        readonly List<PlayerController> _aboardRiders = new List<PlayerController>();
        readonly List<PlayerController> _settleQueue = new List<PlayerController>();
        float[] _dip;
        DustCloud _spray;

        public LogDrift Drift { get; private set; }
        public IReadOnlyList<Transform> Rafts => _rafts;

        /// <summary>How often the river has taken this player.</summary>
        public int Falls(PlayerController player) => _falls.TryGetValue(player, out int count) ? count : 0;

        int Lanes => _rafts.Length / PerLane;

        void Awake()
        {
            Drift = new LogDrift(PerLane, Gap, _config.DriftSpeed);
            _dip = new float[_rafts.Length];
            _spray = new DustCloud(transform, _debrisMaterial, Spray, SprayShade, 400);
            Settle(ride: false);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Drift.Tick(dt);
            Load(dt, players);
            Settle(ride: true);
            Take(players);
        }

        void Load(float dt, IReadOnlyList<PlayerController> players)
        {
            for (int i = 0; i < _rafts.Length; i++)
            {
                Transform raft = _rafts[i];
                int riders = 0;
                foreach (PlayerController player in players)
                {
                    riders += !player.IsDead && Aboard(raft, player.transform.position) ? 1 : 0;
                }

                _dip[i] = LogDrift.Depth(_dip[i], riders, _config.RaftDip, _config.RaftSink, _config.RaftSinkTime, _config.RaftRise, dt);
                if (riders > 1 && UnityEngine.Random.value < dt * 14f)
                {
                    // Water comes up over its edge, on whichever side.
                    Vector3 edge = raft.TransformPoint(new Vector3(UnityEngine.Random.value < 0.5f ? -HalfWide : HalfWide, 0f, UnityEngine.Random.Range(-HalfLong, HalfLong)));
                    _spray.Scuff(edge, 0.5f, 3, 0.45f);
                }
            }
        }

        static bool Aboard(Transform raft, Vector3 at)
        {
            Vector3 off = raft.InverseTransformPoint(at);
            return Mathf.Abs(off.y) < 0.4f && Mathf.Abs(off.x) < HalfWide && Mathf.Abs(off.z) < HalfLong;
        }

        /// <summary>Puts every raft where the drift has brought it, and carries riders.</summary>
        void Settle(bool ride)
        {
            for (int i = 0; i < _rafts.Length; i++)
            {
                int lane = i / PerLane;
                float across = Lanes > 1 ? 2f * lane / (Lanes - 1) - 1f : 0f;
                (Vector3 place, Quaternion turn) = At(Drift.Along(lane, i % PerLane), across);
                place.y += Freeboard - _dip[i] + 0.03f * Mathf.Sin(Time.time * 1.3f + i * 1.9f);
                Transform raft = _rafts[i];
                Vector3 step = place - raft.position;
                float oldDeckY = raft.position.y;
                float newDeckY = place.y;

                // Collect all riders aboard this raft against its pre-move pose (2P-safe).
                _aboardRiders.Clear();
                _settleQueue.Clear();
                if (ride && step.sqrMagnitude < 1f)
                {
                    foreach (PlayerController player in _joinManager.Players)
                    {
                        if (player != null && !player.IsDead && Aboard(raft, player.transform.position))
                        {
                            _aboardRiders.Add(player);
                        }
                    }
                }

                if (_aboardRiders.Count == 0)
                {
                    raft.SetPositionAndRotation(place, turn);
                    continue;
                }

                if (step.y > 0f)
                {
                    // Pass 1 (rising): carry all riders before moving the raft upward.
                    for (int r = 0; r < _aboardRiders.Count; r++)
                    {
                        PlayerController player = _aboardRiders[r];
                        Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                            player, step, oldDeckY, newDeckY, carryHorizontalWhileAirborne: false, out bool shouldSettle);
                        if (carry.sqrMagnitude > 1e-10f)
                        {
                            player.Ride(carry);
                        }

                        if (shouldSettle)
                        {
                            _settleQueue.Add(player);
                        }
                    }

                    // Pass 2: move raft + sync transforms once for all riders.
                    raft.SetPositionAndRotation(place, turn);
                    Physics.SyncTransforms();
                }
                else
                {
                    // Pass 1 (level/descending): move raft + sync transforms first.
                    raft.SetPositionAndRotation(place, turn);
                    Physics.SyncTransforms();

                    // Pass 2: carry all riders cleanly.
                    for (int r = 0; r < _aboardRiders.Count; r++)
                    {
                        PlayerController player = _aboardRiders[r];
                        Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                            player, step, oldDeckY, newDeckY, carryHorizontalWhileAirborne: false, out bool shouldSettle);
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

                // Pass 3: settle all queued riders onto the updated raft deck.
                float settleDepth = Mathf.Max(Press, MovingPlatformPhysics.SettleDepthFor(step.y));
                for (int r = 0; r < _settleQueue.Count; r++)
                {
                    _settleQueue[r].SettleOnPlatform(settleDepth);
                }
            }

            Physics.SyncTransforms();
        }

        /// <summary>A place on the river, so far down it (m), between its left (-1) and right (1) lanes.</summary>
        (Vector3 Place, Quaternion Turn) At(float along, float across)
        {
            Vector3 Middle(float z)
            {
                int i = 0;
                while (i < _river.Length - 2 && _river[i + 1].x > z)
                {
                    i++;
                }

                float t = Mathf.Clamp01((_river[i].x - z) / (_river[i].x - _river[i + 1].x));
                Vector4 here = Vector4.Lerp(_river[i], _river[i + 1], t);
                return new Vector3(here.y + across * here.z, here.w, z);
            }

            float z = _river[0].x - along;
            Vector3 up = Middle(z + 1.4f), down = Middle(z - 1.4f);
            return ((up + down) / 2f, Quaternion.LookRotation(up - down));
        }

        bool IsUnder(Vector3 at) => _water.Contains(new Vector2(at.x, at.z)) && at.y < At(_river[0].x - at.z, 0f).Place.y - _config.WadeDepth;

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
                    _spray.Ring(new Vector3(at.x, at.y + _config.WadeDepth, at.z), 0.8f, 24, 0.7f);
                    // Allow riding a passing floating log/raft safely when falling right beside it instead of instant shore reset.
                    Transform rescueRaft = FindNearbyRaft(at, Grasp);
                    if (rescueRaft != null)
                    {
                        player.CarryTo(rescueRaft.position + Vector3.up * 0.12f, 0f);
                    }
                    else
                    {
                        player.FallOff(_firm.TryGetValue(player, out Vector3 firm) ? firm : transform.position);
                    }
                }
                else if (player.IsGrounded && !Afloat(at) && IsFirm(at))
                {
                    _firm[player] = at;
                }
            }
        }

        Transform FindNearbyRaft(Vector3 at, float maxDist)
        {
            Transform best = null;
            float bestSq = maxDist * maxDist;
            for (int i = 0; i < _rafts.Length; i++)
            {
                Transform raft = _rafts[i];
                if (raft == null || _dip[i] > TooDeep || raft.position.z < _lastZ || raft.position.z > _river[0].x - 2f)
                {
                    continue;
                }

                Vector3 diff = raft.position - at;
                diff.y = 0f;
                float dSq = diff.sqrMagnitude;
                if (dSq <= bestSq)
                {
                    bestSq = dSq;
                    best = raft;
                }
            }

            return best;
        }

        bool Afloat(Vector3 at)
        {
            foreach (Transform raft in _rafts)
            {
                if (Aboard(raft, at))
                {
                    return true;
                }
            }

            return false;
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
