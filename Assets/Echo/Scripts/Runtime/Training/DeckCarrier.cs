using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>Moves decks that people stand on, and takes along whoever is aboard: on their feet, in the air over it, or lying there.</summary>
    public sealed class DeckCarrier
    {
        /// <summary>Whoever is so far over a deck still goes along with it (m).</summary>
        const float Above = 2.4f, Below = 0.45f, Rim = 0.2f;

        readonly PlayerJoinManager _party;
        readonly Vector2 _half;
        readonly List<(PlayerController Player, float Depth)> _settle = new List<(PlayerController, float)>();

        /// <param name="half">Half as large as a deck is, east and north (m).</param>
        public DeckCarrier(PlayerJoinManager party, Vector2 half)
        {
            _party = party;
            _half = half;
        }

        public bool IsAboard(Vector3 at, Vector3 deck)
        {
            Vector3 offset = at - deck;
            return Mathf.Abs(offset.x) <= _half.x + Rim && Mathf.Abs(offset.z) <= _half.y + Rim && offset.y >= -Below && offset.y <= Above;
        }

        /// <summary>A deck that rises takes them up before it moves, so that it never cuts through their feet; otherwise it goes first.</summary>
        /// <param name="deck">Its origin is the middle of its top.</param>
        public void Move(Transform deck, Vector3 to)
        {
            Vector3 from = deck.position, by = to - from;
            if (by.sqrMagnitude < 1e-10f)
            {
                return;
            }

            _settle.Clear();
            MovingPlatformPhysics.CarryLying(_party.Players, at => IsAboard(at, from), by);
            if (by.y > 0f)
            {
                Carry(from, by);
            }

            deck.position = to;
            Physics.SyncTransforms();
            if (by.y <= 0f)
            {
                Carry(from, by);
            }

            foreach ((PlayerController player, float depth) in _settle)
            {
                player.SettleOnPlatform(depth);
            }
        }

        void Carry(Vector3 deck, Vector3 by)
        {
            foreach (PlayerController player in _party.Players)
            {
                if (player == null || player.IsDead || !IsAboard(player.transform.position, deck))
                {
                    continue;
                }

                Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(player, by, deck.y, deck.y + by.y, carryHorizontalWhileAirborne: true, out bool settles);
                if (carry.sqrMagnitude > 1e-10f)
                {
                    player.Ride(carry);
                }

                if (settles)
                {
                    _settle.Add((player, MovingPlatformPhysics.SettleDepthFor(by.y)));
                }
            }
        }
    }
}
