using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// The mill's crank lies down by the race, and the only way there and back is the wheel. One holds its brake while the other rides
    /// (<see cref="WheelWork"/>). Once the miller has his crank he grinds his corn, and the wheel runs gently for good.
    /// </summary>
    public sealed class MillHome : MonoBehaviour
    {
        /// <summary>A seat's boards hang this far under its pin (m).</summary>
        const float Boards = 0.55f;
        const float HalfWide = 1.32f, HalfDeep = 1.28f, Press = 0.05f;
        const float RideWindow = 0.62f, ContinueRideWindow = 0.85f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] ValleyConfig _config;
        [SerializeField] ValleyMorning _morning;
        [SerializeField] int _home;
        [SerializeField] ValleyPerson _miller;

        [Header("The wheel")]
        [SerializeField] Transform _wheel;
        [SerializeField] Transform[] _seats = Array.Empty<Transform>();
        [SerializeField] float _reach = 5.5f;

        [Tooltip("The brake's lever, turning round its x at its origin.")]
        [SerializeField] Transform _brake;

        [Tooltip("Whoever is lower than this is down by the race (height).")]
        [SerializeField] float _below = 0f;

        [Header("The crank")]
        [SerializeField] MissingThing _crank;

        [Tooltip("Where it belongs.")]
        [SerializeField] Vector3 _place;

        [Tooltip("Come as soon as the crank is found.")]
        [SerializeField] GuardPost[] _called = Array.Empty<GuardPost>();

        [Tooltip("Alone the brake stays on this long after you let go of it, to get to the wheel (s).")]
        [Min(0f)] [SerializeField] float _linger = 14f;

        readonly HashSet<PlayerController> _riders = new HashSet<PlayerController>();
        readonly HashSet<PlayerController> _previousRiders = new HashSet<PlayerController>();
        readonly List<(PlayerController player, Vector3 carry, float settleDepth)> _ascendingRiders = new List<(PlayerController, Vector3, float)>(4);
        readonly List<(PlayerController player, Vector3 carry, float settleDepth)> _descendingRiders = new List<(PlayerController, Vector3, float)>(4);
        Vector3[] _nextPins;
        Quaternion[] _nextRots;
        Collider[] _floors;
        float _left;
        float _lever;
        float _grind;
        bool _on;

        public WheelWork Wheel { get; private set; }
        public MissingThing Crank => _crank;
        public bool BrakeIsOn => _on;
        public Vector3 BrakePlace => _brake.position;
        public Vector3 Seat(int seat) => _seats[seat].position + Vector3.down * Boards;
        public int Seats => _seats.Length;
        public bool Rides(PlayerController player) => _riders.Contains(player);

        void Awake()
        {
            Wheel = new WheelWork(_config);
            _floors = Array.ConvertAll(_seats, seat => seat.GetComponent<Collider>());
            _nextPins = new Vector3[_seats.Length];
            _nextRots = new Quaternion[_seats.Length];
            _crank.Found += Call;
            Turn(ride: false);
        }

        void Call()
        {
            foreach (GuardPost post in _called)
            {
                post.Call();
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Brake(dt, players);
            Wheel.Tick(dt, _on, _crank.IsHome);
            Turn(ride: true);
            _crank.Tick(players);
            if (_miller != null)
            {
                _miller.Watches = _crank.Bearer != null ? _crank.Bearer.transform : null;
            }

            if (_crank.Bearer != null && IsBeside(_crank.Bearer.transform.position))
            {
                _crank.Settle(_place, Quaternion.Euler(0f, 90f, 0f));
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, worldPos: _place);
                CameraShake.Add(0.2f);
                _grind = -90f; // his hand is at the top when he begins
                _morning.Rest(_home, _miller);
            }

            if (_crank.IsHome)
            {
                _grind += dt * (_morning.Morning.Since(_home) < _config.FinishTime ? 180f : Wheel.Speed);
                _crank.Model.rotation = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(_grind, 0f, 0f);
            }
        }

        bool IsBeside(Vector3 at) => Mathf.Abs(at.y + 1.1f - _place.y) < 1f && new Vector2(at.x - _place.x, at.z - _place.z).magnitude < _config.SetReach;

        void Brake(float dt, IReadOnlyList<PlayerController> players)
        {
            bool held = false;
            int above = 0, below = 0;
            foreach (PlayerController player in players)
            {
                if (player.IsDead)
                {
                    continue;
                }

                Vector3 off = player.transform.position - _brake.position;
                held |= Mathf.Abs(off.y) < 2f && new Vector2(off.x, off.z).magnitude < _config.BrakeReach;
                if (_riders.Contains(player) || player.transform.position.y < _below)
                {
                    below++;
                }
                else
                {
                    above++;
                }
            }

            _left = held ? 0f : _left + dt;
            bool was = _on;
            _on = WheelWork.Brake(held || (players.Count < 2 && _on && _left < _linger), above, below);
            if (_on != was)
            {
                SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.7f, worldPos: _brake.position);
            }

            // It creeps back while nobody holds it, so you see how long it still lasts.
            float wanted = !_on ? 0f : held || below > 0 ? 1f : 1f - 0.75f * _left / Mathf.Max(0.1f, _linger);
            _lever = Mathf.MoveTowards(_lever, wanted, dt * 5f);
            _brake.localRotation = Quaternion.Euler(Mathf.Lerp(-34f, 38f, _lever), 0f, 0f);
        }

        /// <summary>
        /// Unified 2P-safe wheel tick combining <see cref="MovingPlatformPhysics"/> jump safety with two-pass atomic
        /// seat movement and continuous descent riding (<see cref="ContinueRideWindow"/>).
        /// </summary>
        void Turn(bool ride)
        {
            _wheel.localRotation = Quaternion.Euler(0f, 0f, -Wheel.Angle);
            bool throws = Wheel.Throws;
            _previousRiders.Clear();
            foreach (PlayerController prev in _riders)
            {
                _previousRiders.Add(prev);
            }

            _riders.Clear();
            _ascendingRiders.Clear();
            _descendingRiders.Clear();

            IReadOnlyList<PlayerController> players = _joinManager != null ? _joinManager.Players : Array.Empty<PlayerController>();

            // Pass 1: compute target poses and evaluate ALL players against unmoved pre-move seat poses.
            for (int i = 0; i < _seats.Length; i++)
            {
                float angle = (360f / _seats.Length * i - Wheel.Angle) * Mathf.Deg2Rad;
                Vector3 pin = _wheel.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * _reach;
                Vector3 oldPin = _seats[i].position;
                Vector3 step = pin - oldPin;
                _nextPins[i] = pin;
                _nextRots[i] = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.7f + i) * Mathf.Min(10f, Wheel.Speed * 0.09f));

                if (_floors[i].enabled == throws)
                {
                    _floors[i].enabled = !throws;
                }

                if (!ride || throws)
                {
                    continue;
                }

                float oldDeckY = oldPin.y - Boards;
                float newDeckY = pin.y - Boards;
                float settleDepth = Mathf.Max(Press, MovingPlatformPhysics.SettleDepthFor(step.y));

                for (int p = 0; p < players.Count; p++)
                {
                    PlayerController player = players[p];
                    if (player == null || player.IsDead || _riders.Contains(player))
                    {
                        continue;
                    }

                    bool wasAboard = _previousRiders.Contains(player);
                    if (!Aboard(oldPin, player.transform.position, wasAboard))
                    {
                        continue;
                    }

                    // Respect upward jump velocity: never trap or suspend a jumping player!
                    if (player.Velocity.y > 0.05f)
                    {
                        continue;
                    }

                    Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                        player, step, oldDeckY, newDeckY, carryHorizontalWhileAirborne: false, out bool shouldSettle);
                    if (!shouldSettle && wasAboard && player.Velocity.y <= 0.05f)
                    {
                        // Continuous descent riding when feet momentarily lose ground contact on a downward seat.
                        carry = step;
                        shouldSettle = true;
                    }

                    if (!shouldSettle && carry.sqrMagnitude <= 1e-10f)
                    {
                        continue;
                    }

                    if (shouldSettle)
                    {
                        _riders.Add(player);
                    }

                    if (step.y >= 0f)
                    {
                        _ascendingRiders.Add((player, carry, shouldSettle ? settleDepth : 0f));
                    }
                    else
                    {
                        _descendingRiders.Add((player, carry, shouldSettle ? settleDepth : 0f));
                    }
                }
            }

            // Pass 2a: lift all ascending riders first so rising seats never clip through feet.
            for (int i = 0; i < _ascendingRiders.Count; i++)
            {
                if (_ascendingRiders[i].carry.sqrMagnitude > 1e-10f)
                {
                    _ascendingRiders[i].player.Ride(_ascendingRiders[i].carry);
                }
            }

            // Pass 2b: apply every seat transform atomically, then sync physics once.
            for (int i = 0; i < _seats.Length; i++)
            {
                _seats[i].SetPositionAndRotation(_nextPins[i], _nextRots[i]);
            }

            Physics.SyncTransforms();

            // Pass 2c: settle ascending riders and carry/settle descending riders onto updated seats.
            for (int i = 0; i < _ascendingRiders.Count; i++)
            {
                if (_ascendingRiders[i].settleDepth > 0f)
                {
                    _ascendingRiders[i].player.SettleOnPlatform(_ascendingRiders[i].settleDepth);
                }
            }

            for (int i = 0; i < _descendingRiders.Count; i++)
            {
                if (_descendingRiders[i].carry.sqrMagnitude > 1e-10f)
                {
                    _descendingRiders[i].player.Ride(_descendingRiders[i].carry);
                }

                if (_descendingRiders[i].settleDepth > 0f)
                {
                    _descendingRiders[i].player.SettleOnPlatform(_descendingRiders[i].settleDepth);
                }
            }
        }

        static bool Aboard(Vector3 pin, Vector3 at, bool wasAboard)
        {
            Vector3 off = at - pin;
            float yWindow = wasAboard ? ContinueRideWindow : RideWindow;
            return Mathf.Abs(off.y + Boards) < yWindow && Mathf.Abs(off.x) < HalfWide && Mathf.Abs(off.z) < HalfDeep;
        }
    }
}
