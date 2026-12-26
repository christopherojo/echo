using System;
using System.Collections.Generic;
using Echo.Player;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Shared, engine-independent moving-platform rider physics used by <see cref="PartyLift"/>, <see cref="Hoist"/>,
    /// <see cref="Ropeway"/>, <see cref="Lagoon"/>, <see cref="Echo.Greenwood.LogPond"/>, and <see cref="Echo.Valley.MillHome"/>.
    /// Keeps grounded riders cleanly glued to rising/descending decks while never interfering with airborne jump arcs
    /// or letting a rising deck clip upward through a falling player's feet.
    /// </summary>
    public static class MovingPlatformPhysics
    {
        /// <summary>Max distance above the deck surface for a grounded player to count as standing on it (m).</summary>
        public const float GroundContactTolerance = 0.35f;

        /// <summary>Minimum downward settle press applied to grounded riders after a platform step (m).</summary>
        public const float MinSettleDepth = 0.08f;

        /// <summary>
        /// Computes the displacement to apply to a player on or above a moving platform.
        /// Grounded riders receive the full platform delta; airborne jumpers never receive vertical platform delta
        /// (preventing mid-air suspension or crushed jump arcs). If a rising deck sweeps upward past a falling rider's
        /// feet, catches them cleanly onto the new deck top so thin moving colliders cannot clip through their capsule.
        /// </summary>
        public static Vector3 ComputeRiderCarry(
            Vector3 platformDelta,
            bool isGroundedOnPlatform,
            float verticalVelocity,
            float riderFeetY,
            float oldDeckY,
            float newDeckY,
            bool carryHorizontalWhileAirborne,
            out bool shouldSettle)
        {
            if (isGroundedOnPlatform)
            {
                shouldSettle = true;
                return platformDelta;
            }

            // Ascending jump: never apply vertical platform displacement so the jump arc stays full and clean.
            if (verticalVelocity > 0.05f)
            {
                shouldSettle = false;
                return carryHorizontalWhileAirborne
                    ? new Vector3(platformDelta.x, 0f, platformDelta.z)
                    : Vector3.zero;
            }

            // Falling onto a rising deck: catch feet cleanly on top before the deck sweeps through the capsule.
            if (platformDelta.y > 0f && riderFeetY >= oldDeckY - 0.35f && riderFeetY <= newDeckY + 0.08f)
            {
                float lift = Mathf.Max(0f, newDeckY + 0.02f - riderFeetY);
                shouldSettle = true;
                return new Vector3(
                    carryHorizontalWhileAirborne ? platformDelta.x : 0f,
                    lift,
                    carryHorizontalWhileAirborne ? platformDelta.z : 0f);
            }

            shouldSettle = false;
            return carryHorizontalWhileAirborne
                ? new Vector3(platformDelta.x, 0f, platformDelta.z)
                : Vector3.zero;
        }

        /// <summary>True when <paramref name="rider"/> is grounded and resting on the deck at <paramref name="deckY"/>.</summary>
        public static bool IsStandingOnDeck(PlayerController rider, float deckY, float belowTolerance = 0.4f)
        {
            if (rider == null || !rider.CanRidePlatform)
            {
                return false;
            }

            float above = rider.transform.position.y - deckY;
            return above >= -belowTolerance && above <= GroundContactTolerance;
        }

        /// <summary>Computes the carry displacement for a live <see cref="PlayerController"/> rider.</summary>
        public static Vector3 ComputeCarryForPlayer(
            PlayerController rider,
            Vector3 platformDelta,
            float oldDeckY,
            float newDeckY,
            bool carryHorizontalWhileAirborne,
            out bool shouldSettle)
        {
            if (rider == null || rider.IsDead)
            {
                shouldSettle = false;
                return Vector3.zero;
            }

            bool standing = IsStandingOnDeck(rider, oldDeckY);
            return ComputeRiderCarry(
                platformDelta,
                standing,
                rider.Velocity.y,
                rider.transform.position.y,
                oldDeckY,
                newDeckY,
                carryHorizontalWhileAirborne,
                out shouldSettle);
        }

        /// <summary>Takes along whoever lies on a floor that moves; call it before the floor has moved.</summary>
        public static void CarryLying(IReadOnlyList<PlayerController> players, Func<Vector3, bool> isOnIt, Vector3 by)
        {
            foreach (PlayerController player in players)
            {
                if (player != null && player.IsDead && isOnIt(player.transform.position))
                {
                    player.RideLying(by);
                }
            }
        }

        /// <summary>Recommended downward settle distance for a platform vertical delta.</summary>
        public static float SettleDepthFor(float verticalDelta)
        {
            return verticalDelta < 0f
                ? Mathf.Max(MinSettleDepth, -verticalDelta + 0.06f)
                : MinSettleDepth;
        }
    }
}
