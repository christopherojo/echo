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

        [Tooltip("The loop's corners, at the height of the baskets' floor. One basket rests at the first.")]
        [SerializeField] Vector3[] _corners = new Vector3[0];

        [Tooltip("The baskets, each with a kinematic body and its floor at its own origin.")]
        [SerializeField] Transform[] _baskets = new Transform[0];

        [Tooltip("From the middle of a floor to its edge (m).")]
        [SerializeField] float _half = 1.15f;

        readonly List<(PlayerController Player, int Basket)> _riders = new List<(PlayerController, int)>();
        Vector3[] _moved;

        public RopeLoop Loop { get; private set; }
        public IReadOnlyList<Transform> Baskets => _baskets;

        void Awake()
        {
            _moved = new Vector3[_baskets.Length];
            Loop = new RopeLoop(_corners, _baskets.Length, _config.RopeStep, _config.RopeRest);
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
                int basket = player.IsDead ? -1 : BasketOf(player);
                if (basket >= 0)
                {
                    _riders.Add((player, basket));
                }
            }

            Loop.Tick(Time.deltaTime);
            for (int i = 0; i < _baskets.Length; i++)
            {
                Vector3 to = Loop.At(i);
                _moved[i] = to - _baskets[i].position;
                _baskets[i].position = to;
            }

            Physics.SyncTransforms();
            foreach ((PlayerController player, int basket) in _riders)
            {
                bool standing = player.IsGrounded && player.Velocity.y <= 0f;
                player.Ride(_moved[basket]);
                if (standing)
                {
                    player.Ride(Vector3.down * Settle);
                }
            }
        }
    }
}
