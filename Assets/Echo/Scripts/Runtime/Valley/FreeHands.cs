using System.Collections.Generic;
using Echo.Player;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// Who takes something up: whoever stands still beside it with empty hands. Not whoever has just put it down, until they have
    /// stepped away from it.
    /// </summary>
    public sealed class FreeHands
    {
        /// <summary>Whoever runs past doesn't want it (m/s).</summary>
        const float StillSpeed = 2.5f;

        readonly HashSet<PlayerController> _left = new HashSet<PlayerController>();

        public void PutDown(PlayerController player) => _left.Add(player);

        public PlayerController Nearest(IReadOnlyList<PlayerController> players, Vector3 at, float reach)
        {
            PlayerController best = null;
            float least = reach;
            foreach (PlayerController player in players)
            {
                Vector3 off = player.transform.position - at;
                float far = Mathf.Abs(off.y) > 1.8f ? float.MaxValue : new Vector2(off.x, off.z).magnitude;
                if (far > reach * 1.4f)
                {
                    _left.Remove(player);
                }

                if (far >= least || _left.Contains(player) || !IsFree(player))
                {
                    continue;
                }

                least = far;
                best = player;
            }

            return best;
        }

        static bool IsFree(PlayerController player) =>
            !player.IsDead && !player.IsStunned && !player.IsAttacking && !player.IsRolling && player.IsGrounded && player.Load == null
            && player.Velocity.sqrMagnitude < StillSpeed * StillSpeed;
    }
}
