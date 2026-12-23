using UnityEngine;

namespace Echo.Player
{
    /// <summary>
    /// Something a player holds in both hands. While they have it they walk slower and don't strike: Attack is what they do with it.
    /// Anything else that takes their hands (a roll, a parry, a heavy blow, being hit) makes them let go.
    /// </summary>
    public interface ILoad
    {
        /// <summary>The share of their speed that is left to them.</summary>
        float SpeedShare { get; }

        /// <summary>They pressed Attack. <paramref name="way"/>: where their stick points in the world (x, z), zero if nowhere.</summary>
        void Use(PlayerController player, Vector2 way);
    }
}
