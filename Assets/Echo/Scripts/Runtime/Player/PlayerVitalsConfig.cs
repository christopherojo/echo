using UnityEngine;

namespace Echo.Player
{
    /// <summary>Player health, hit reaction and respawn tuning.</summary>
    [CreateAssetMenu(menuName = "Echo/Player Vitals Config", fileName = "PlayerVitals")]
    public sealed class PlayerVitalsConfig : ScriptableObject
    {
        [Tooltip("Hit points.")]
        [Min(1f)] public float MaxHealth = 100f;

        [Tooltip("How long a hit taken mid-attack (or while recovering from a parry) takes control away (s). Other hits only hurt.")]
        [Min(0f)] public float HitStunDuration = 0.3f;

        [Tooltip("After a stagger, further enemy hits miss for this long, counted from the hit (s): a chance to roll out. "
            + "Attacking ends it early. 0 turns it off.")]
        [Min(0f)] public float StaggerProtection = 0.8f;

        [Tooltip("How fast knockback speed fades during hit stun (m/s per second).")]
        [Min(0f)] public float KnockbackDeceleration = 25f;

        [Tooltip("Seconds between dying and respawning.")]
        [Min(0f)] public float RespawnDelay = 4f;

        [Tooltip("How far to the side of a living partner a player respawns (m).")]
        [Min(0f)] public float RespawnOffset = 2f;

        [Tooltip("Falling below this height counts as falling into a pit (m).")]
        public float FallKillHeight = -10f;

        [Tooltip("Damage for falling into a pit; the player is put back at the last checkpoint.")]
        [Min(0f)] public float FallDamage = 20f;

        [Tooltip("How long the player flashes when hit (s).")]
        [Min(0f)] public float HitFlashDuration = 0.1f;

        [Header("Parry")]
        [Tooltip("How long after pressing Parry an incoming parryable hit is negated (s).")]
        [Min(0f)] public float ParryWindow = 0.15f;

        [Tooltip("After a parry that caught nothing: how long the player can't act and a hit staggers them (s).")]
        [Min(0f)] public float ParryWhiffRecovery = 0.4f;

        [Tooltip("After a successful parry: how long before the player can act again (s). Short, to allow a counter.")]
        [Min(0f)] public float ParrySuccessRecovery = 0.1f;

        [Tooltip("Hit stop on a successful parry, for both the player and the attacker (s).")]
        [Min(0f)] public float ParryHitStop = 0.08f;
    }
}
