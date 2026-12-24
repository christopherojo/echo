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
        const float HalfWide = 1.2f, HalfDeep = 1.15f, Press = 0.03f;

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

        /// <summary>Seats hang from the rim, and whoever stands on one goes with it, unless the wheel throws them.</summary>
        void Turn(bool ride)
        {
            _wheel.localRotation = Quaternion.Euler(0f, 0f, -Wheel.Angle);
            bool throws = Wheel.Throws;
            _riders.Clear();
            for (int i = 0; i < _seats.Length; i++)
            {
                float angle = (360f / _seats.Length * i - Wheel.Angle) * Mathf.Deg2Rad;
                Vector3 pin = _wheel.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * _reach;
                Vector3 step = pin - _seats[i].position;
                if (_floors[i].enabled == throws)
                {
                    _floors[i].enabled = !throws;
                }

                Vector3 oldPin = _seats[i].position;
                float oldDeckY = oldPin.y - Boards;
                float newDeckY = pin.y - Boards;
                Quaternion seatRot = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.7f + i) * Mathf.Min(14f, Wheel.Speed * 0.12f));
                bool movedSeat = false;
                if (ride && !throws)
                {
                    foreach (PlayerController player in _joinManager.Players)
                    {
                        if (!player.IsDead && Aboard(oldPin, player.transform.position))
                        {
                            if (!movedSeat && step.y <= 0f)
                            {
                                _seats[i].SetPositionAndRotation(pin, seatRot);
                                Physics.SyncTransforms();
                                movedSeat = true;
                            }

                            Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                                player, step, oldDeckY, newDeckY, carryHorizontalWhileAirborne: false, out bool shouldSettle);
                            if (shouldSettle)
                            {
                                _riders.Add(player);
                            }

                            if (carry.sqrMagnitude > 1e-10f)
                            {
                                player.Ride(carry);
                            }

                            if (shouldSettle)
                            {
                                if (!movedSeat)
                                {
                                    _seats[i].SetPositionAndRotation(pin, seatRot);
                                    Physics.SyncTransforms();
                                    movedSeat = true;
                                }

                                player.SettleOnPlatform(Mathf.Max(Press, MovingPlatformPhysics.SettleDepthFor(step.y)));
                            }
                        }
                    }
                }

                if (!movedSeat)
                {
                    _seats[i].SetPositionAndRotation(pin, seatRot);
                }
            }

            Physics.SyncTransforms();
        }

        static bool Aboard(Vector3 pin, Vector3 at)
        {
            Vector3 off = at - pin;
            return Mathf.Abs(off.y + Boards) < 0.42f && Mathf.Abs(off.x) < HalfWide && Mathf.Abs(off.z) < HalfDeep;
        }
    }
}
