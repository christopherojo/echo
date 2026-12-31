using System;
using System.Collections.Generic;
using Echo.Player;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A boss's own part of the crown, set down beside the body when the boss falls. See <see cref="CrownPiece"/>.</summary>
    public sealed class BossCrownDrop : MonoBehaviour
    {
        const float PickupRadius = 2.2f;

        CrownPiece _piece;

        /// <summary>It has begun to come out of the ground.</summary>
        public bool IsRevealed => _piece.State.IsSeen;

        /// <summary>One can see it, and nobody has it yet.</summary>
        public bool IsShown => _piece.State.IsSeen && !_piece.IsTaken;
        public bool IsCollected => _piece.IsTaken;

        public event Action Collected;

        /// <param name="worldPos">Where the boss fell; the piece rises beside it, towards the players.</param>
        /// <param name="shardNumber">Which part of the crown, 1 to 12.</param>
        /// <param name="delay">At least this long after the fall (s); and never while the word for it is on the screen.</param>
        /// <param name="bossName">Only for the object's name.</param>
        /// <param name="debrisMaterial">Not used any more.</param>
        public static BossCrownDrop Spawn(Vector3 worldPos, IReadOnlyList<PlayerController> players, string bossName, int shardNumber, float delay = 0.8f, Material debrisMaterial = null)
        {
            return At(CrownPiece.Beside(worldPos, players), players, bossName, shardNumber, delay);
        }

        /// <summary>The same exactly there, for a fight that knows its ground better than a look downward does.</summary>
        public static BossCrownDrop At(Vector3 place, IReadOnlyList<PlayerController> players, string bossName, int shardNumber, float delay = 0.8f)
        {
            var host = new GameObject($"Crown Piece ({bossName})");
            host.transform.position = place;
            var drop = host.AddComponent<BossCrownDrop>();
            drop._piece = CrownPiece.On(host, shardNumber, PickupRadius, () => players);
            drop._piece.Taken += () => drop.Collected?.Invoke();
            drop._piece.Call(delay);
            return drop;
        }

        /// <summary>It hangs there already: its boss fell before the party left the game, and nobody took it.</summary>
        public static BossCrownDrop Left(Vector3 worldPos, IReadOnlyList<PlayerController> players, string bossName, int shardNumber)
        {
            return LeftAt(CrownPiece.Beside(worldPos, players), players, bossName, shardNumber);
        }

        /// <summary>The same exactly there.</summary>
        public static BossCrownDrop LeftAt(Vector3 place, IReadOnlyList<PlayerController> players, string bossName, int shardNumber)
        {
            BossCrownDrop drop = At(place, players, bossName, shardNumber);
            drop._piece.Stand();
            return drop;
        }

        /// <summary>Takes it at once (for tests).</summary>
        public void Collect() => _piece.Take();
    }
}
