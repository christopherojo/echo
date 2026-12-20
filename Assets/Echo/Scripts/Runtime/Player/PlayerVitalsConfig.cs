using UnityEngine;

namespace Echo.Player
{
    /// <summary>Player health, hit reaction and respawn tuning.</summary>
    [CreateAssetMenu(menuName = "Echo/Player Vitals Config", fileName = "PlayerVitals")]
    public sealed class PlayerVitalsConfig : ScriptableObject
    {
        [Tooltip("Hit points.")]
        [Min(1f)] public float MaxHealth = 100f;

        [Tooltip("How long a hit takes control away (s). Interrupts attacks and rolls.")]
        [Min(0f)] public float HitStunDuration = 0.3f;

        [Tooltip("How fast knockback speed fades during hit stun (m/s per second).")]
        [Min(0f)] public float KnockbackDeceleration = 25f;

        [Tooltip("Seconds between dying and respawning.")]
        [Min(0f)] public float RespawnDelay = 4f;

        [Tooltip("How far to the side of a living partner a player respawns (m).")]
        [Min(0f)] public float RespawnOffset = 2f;

        [Tooltip("How long the player flashes when hit (s).")]
        [Min(0f)] public float HitFlashDuration = 0.1f;
    }
}
