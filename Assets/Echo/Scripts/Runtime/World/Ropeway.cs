using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A <see cref="RopeLoop"/> of baskets that carry whoever stands in them.</summary>
    public sealed class Ropeway : MonoBehaviour
    {
        // Feet this far below or above a floor still ride it: a jump doesn't leave the basket (m).
        const float RideBelow = 0.4f;
        const float RideAbove = 2f;

        // Riders are pressed onto the floor after each move, or their controllers would report leaving the ground (m).
        const float Settle = 0.05f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;

        [Tooltip("The loop's corners, at the height of the baskets' floor. The baskets never stop; they swing round the corners.")]
        [SerializeField] Vector3[] _corners = new Vector3[0];

        [Tooltip("The baskets, each with a kinematic body and its floor at its own origin.")]
        [SerializeField] Transform[] _baskets = new Transform[0];

        [Tooltip("From the middle of a floor to its edge (m).")]
        [SerializeField] float _half = 1.15f;

        readonly List<(PlayerController Player, int Basket)> _riders = new List<(PlayerController, int)>();
        readonly List<(PlayerController Player, float Depth)> _settleQueue = new List<(PlayerController, float)>();
        Vector3[] _moved;
        float[] _oldY;

        public RopeLoop Loop { get; private set; }
        public IReadOnlyList<Transform> Baskets => _baskets;

        void Awake()
        {
            _moved = new Vector3[_baskets.Length];
            _oldY = new float[_baskets.Length];
            Loop = new RopeLoop(_corners, _baskets.Length, _config.RopeTurn, _config.RopeRound);
            for (int i = 0; i < _baskets.Length; i++)
            {
                _baskets[i].position = Loop.At(i);
            }
        }

        public bool Rides(PlayerController player) => BasketOf(player) >= 0;

        int BasketOf(PlayerController player)
        {
            for (int i = 0; i < _baskets.Length; i++)
            {
                Vector3 offset = player.transform.position - _baskets[i].position;
                if (Mathf.Abs(offset.x) <= _half && Mathf.Abs(offset.z) <= _half && offset.y >= -RideBelow && offset.y <= RideAbove)
                {
                    return i;
                }
            }

            return -1;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _riders.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                int basket = BasketOf(player);
                if (basket >= 0)
                {
                    _riders.Add((player, basket));
                }
            }

            Loop.Tick(Time.deltaTime);
            for (int i = 0; i < _baskets.Length; i++)
            {
                Vector3 to = Loop.At(i);
                _oldY[i] = _baskets[i].position.y;
                _moved[i] = to - _baskets[i].position;
            }

            foreach ((PlayerController player, int basket) in _riders)
            {
                player.RideLying(_moved[basket]);
            }

            // Carry riders whose basket is rising BEFORE moving the basket upward so the deck cannot clip feet.
            _settleQueue.Clear();
            foreach ((PlayerController player, int basket) in _riders)
            {
                Vector3 delta = _moved[basket];
                if (delta.y > 0f)
                {
                    Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                        player, delta, _oldY[basket], _oldY[basket] + delta.y, carryHorizontalWhileAirborne: true, out bool shouldSettle);
                    if (carry.sqrMagnitude > 1e-10f)
                    {
                        player.Ride(carry);
                    }

                    if (shouldSettle)
                    {
                        _settleQueue.Add((player, Mathf.Max(Settle, MovingPlatformPhysics.SettleDepthFor(delta.y))));
                    }
                }
            }

            for (int i = 0; i < _baskets.Length; i++)
            {
                _baskets[i].position += _moved[i];
            }

            Physics.SyncTransforms();
            foreach ((PlayerController player, int basket) in _riders)
            {
                Vector3 delta = _moved[basket];
                if (delta.y <= 0f)
                {
                    Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                        player, delta, _oldY[basket], _oldY[basket] + delta.y, carryHorizontalWhileAirborne: true, out bool shouldSettle);
                    if (carry.sqrMagnitude > 1e-10f)
                    {
                        player.Ride(carry);
                    }

                    if (shouldSettle)
                    {
                        _settleQueue.Add((player, Mathf.Max(Settle, MovingPlatformPhysics.SettleDepthFor(delta.y))));
                    }
                }
            }

            for (int i = 0; i < _settleQueue.Count; i++)
            {
                _settleQueue[i].Player.SettleOnPlatform(_settleQueue[i].Depth);
            }

            _settleQueue.Clear();
        }
    }
}
