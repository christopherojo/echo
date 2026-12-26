using System.Collections.Generic;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// An open lift the party rides together; <see cref="LiftRide"/> decides when. It carries whoever stands on it, and each
    /// end has a gate that is open only while the platform rests there.
    /// </summary>
    public sealed class PartyLift : MonoBehaviour, IStageWork
    {
        // Within this of the waiting spot is waiting there (m).
        const float WaitReach = 2.6f;

        // Feet this far below or above the floor still ride it: a jump doesn't leave it (m).
        const float RideBelow = 0.4f;
        const float RideAbove = 2.5f;

        // Riders are pressed onto the floor after each move, or their controllers would report leaving the ground (m).
        const float Settle = 0.05f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] HighmarchConfig _config;

        [Tooltip("The platform, with its collider, built where it rests at the bottom.")]
        [SerializeField] Transform _platform;

        [Tooltip("Height of the platform's floor at each end (m).")]
        [SerializeField] float _bottom;
        [SerializeField] float _top = 6f;

        [Tooltip("The platform's floor: x min, z min, width, depth.")]
        [SerializeField] Rect _area;

        [Tooltip("Each is active, and so blocking, unless the platform rests at that end.")]
        [SerializeField] GameObject _topGate;
        [SerializeField] GameObject _bottomGate;

        [Tooltip("Someone near one of these is waiting for it.")]
        [SerializeField] Vector3 _topWait;
        [SerializeField] Vector3 _bottomWait;

        readonly List<PlayerController> _riders = new List<PlayerController>();
        readonly List<PlayerController> _settleQueue = new List<PlayerController>();
        Vector3 _rest;

        public LiftRide Ride { get; private set; }
        public Vector3 DeckCenter => _platform != null ? _platform.position : transform.position;

        /// <summary>0: nobody has ridden it yet. 1: it is at the bottom, 2: at the top, or on its way there.</summary>
        public int Done => !Ride.Opened ? 0 : Ride.Phase == LiftPhase.AtTop || Ride.Phase == LiftPhase.Rising ? 2 : 1;

        public void SetDone(int done)
        {
            Ride.Restore(atTop: done == 2);
            Present();
        }

        void Awake()
        {
            _rest = _platform.position;
            Ride = new LiftRide(_top - _bottom, _config.LiftSpeed, _config.LiftHold);
            Present();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _riders.Clear();
            int living = 0;
            int atTop = 0;
            int atBottom = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 at = player.transform.position;
                bool rides = !player.IsDead && IsAboard(at);

                // Nobody waits for a player whose controller is gone.
                if (player.IsDead || (!rides && player.InputSource.Devices.Count == 0))
                {
                    continue;
                }

                living++;
                if (rides)
                {
                    _riders.Add(player);
                }
                else if (Vector3.Distance(at, _topWait) <= WaitReach)
                {
                    atTop++;
                }
                else if (Vector3.Distance(at, _bottomWait) <= WaitReach)
                {
                    atBottom++;
                }
            }

            float oldDeckY = _bottom + Ride.Height;
            float moved = Ride.Tick(_riders.Count, living, atTop, atBottom, Time.deltaTime);
            float newDeckY = _bottom + Ride.Height;
            if (moved > 0f)
            {
                Carry(moved, oldDeckY, newDeckY);
                Present();
                SettleRiders(moved);
            }
            else if (moved < 0f)
            {
                Present();
                Carry(moved, oldDeckY, newDeckY);
                SettleRiders(moved);
            }
        }

        /// <summary>Whether somebody at this place stands on it, also while it is not running.</summary>
        public bool IsAboard(Vector3 at)
        {
            float above = at.y - (_bottom + Ride.Height);
            return _area.Contains(new Vector2(at.x, at.z)) && above >= -RideBelow && above <= RideAbove;
        }

        void Carry(float height, float oldDeckY, float newDeckY)
        {
            _settleQueue.Clear();
            Vector3 platformDelta = Vector3.up * height;
            MovingPlatformPhysics.CarryLying(_joinManager.Players, at => at.y - oldDeckY >= -RideBelow && at.y - oldDeckY <= RideAbove && _area.Contains(new Vector2(at.x, at.z)), platformDelta);
            foreach (PlayerController rider in _riders)
            {
                Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                    rider, platformDelta, oldDeckY, newDeckY, carryHorizontalWhileAirborne: false, out bool shouldSettle);
                if (carry.sqrMagnitude > 1e-10f)
                {
                    rider.Ride(carry);
                }

                if (shouldSettle)
                {
                    _settleQueue.Add(rider);
                }
            }
        }

        void SettleRiders(float moved)
        {
            float depth = Mathf.Max(Settle, MovingPlatformPhysics.SettleDepthFor(moved));
            for (int i = 0; i < _settleQueue.Count; i++)
            {
                _settleQueue[i].SettleOnPlatform(depth);
            }

            _settleQueue.Clear();
        }

        void Present()
        {
            _platform.position = _rest + Vector3.up * Ride.Height;
            _topGate.SetActive(Ride.Phase != LiftPhase.AtTop);
            _bottomGate.SetActive(Ride.Phase != LiftPhase.AtBottom);
            Physics.SyncTransforms();
        }
    }
}
