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

        [Tooltip("The player and the attacker freeze this long when an attack connects (s), so it lands with weight.")]
        [Min(0f)] public float HurtHitStop = 0.05f;

        [Header("Thrown by a heavy blow (a boss's kick or landing)")]
        [Tooltip("How long a heavy blow takes the player off their feet, whatever they were doing (s).")]
        [Min(0f)] public float ThrownStunDuration = 0.7f;

        [Tooltip("Upward speed when thrown (m/s).")]
        [Min(0f)] public float ThrownLift = 6f;

        [Tooltip("How fast a throw's speed fades (m/s per second). Lower flies further.")]
        [Min(0f)] public float ThrownDeceleration = 16f;

        [Tooltip("Enemy hits miss for this long after getting up (s). Attacking ends it early.")]
        [Min(0f)] public float ThrownProtection = 0.6f;

        [Tooltip("Hit stop when thrown (s).")]
        [Min(0f)] public float ThrownHitStop = 0.1f;

        [Tooltip("Hitting a wall while still thrown at least this fast is a slam (m/s).")]
        [Min(0f)] public float WallSlamSpeed = 4f;

        [Tooltip("Stun from the slam (s): it replaces what was left of the throw's.")]
        [Min(0f)] public float WallSlamStunDuration = 0.8f;

        [Header("Dying")]
        [Tooltip("Seconds between dying and respawning.")]
        [Min(0f)] public float RespawnDelay = 4f;

        [Tooltip("How far to the side of a living partner a player respawns (m).")]
        [Min(0f)] public float RespawnOffset = 2f;

        [Header("Partner revive (D63)")]
        [Tooltip("Seconds a living partner must stay beside a fallen player to bring them back up.")]
        [Min(0.1f)] public float ReviveDuration = 2f;

        [Tooltip("How close a living partner must stand to revive a fallen player (m).")]
        [Min(0.5f)] public float ReviveRadius = 2.4f;

        [Tooltip("Share of max health each time a partner gets you up: the first time, the second, and so on. After the last nobody can, until a checkpoint, a beaten boss or a new try.")]
        public float[] ReviveShares = { 0.5f, 0.25f, 0.1f, 0.05f };

        [Tooltip("Share of max health somebody has who comes back by themself beside a partner (a setting). After a lost try it is what they had at the checkpoint.")]
        [Range(0.05f, 1f)] public float ReturnHealthFraction = 0.25f;

        [Tooltip("Enemy hits miss for this long after a partner gets you up (s). Attacking ends it early.")]
        [Min(0f)] public float ReviveProtection = 1f;

        [Header("Falling into the sea or off the land")]
        [Tooltip("Falling below this height counts as falling off the land (m).")]
        public float FallKillHeight = -10f;

        [Tooltip("What a fall costs somebody nobody can help up, as a share of max health. With a partner on their feet they lie down at the checkpoint instead.")]
        [Range(0f, 1f)] public float FallShare = 0.4f;

        [Tooltip("How long the player flashes when hit (s).")]
        [Min(0f)] public float HitFlashDuration = 0.1f;

        [Header("Parry")]
        [Tooltip("How long after pressing Parry an incoming parryable hit is negated (s). It starts with the press. ParryCue's star flashes 0.18 s before the blow, so a press on the star holds, one 0.07 s too early as well.")]
        [Min(0f)] public float ParryWindow = 0.25f;

        [Tooltip("After a parry that caught nothing: how long the player can't act and a hit staggers them (s).")]
        [Min(0f)] public float ParryWhiffRecovery = 0.35f;

        [Tooltip("After a successful parry: how long before the player can act again (s). Short, to allow a counter.")]
        [Min(0f)] public float ParrySuccessRecovery = 0.1f;

        [Tooltip("Hit stop on a successful parry, for both the player and the attacker (s).")]
        [Min(0f)] public float ParryHitStop = 0.08f;

        [Tooltip("A parry pressed this soon before the player can parry is remembered and fires as soon as they can (s).")]
        [Min(0f)] public float ParryBufferTime = 0.15f;
    }
}
