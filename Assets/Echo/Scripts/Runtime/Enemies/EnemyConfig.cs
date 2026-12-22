using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>Tuning shared by every enemy archetype.</summary>
    public abstract class EnemyConfig : ScriptableObject
    {
        [Header("Body")]
        [Tooltip("Hit points.")]
        [Min(1f)] public float MaxHealth = 40f;

        [Tooltip("Walking speed (m/s). Players run at 7.")]
        [Min(0f)] public float MoveSpeed = 3.5f;

        [Tooltip("How fast it turns toward its target (degrees per second).")]
        [Min(0f)] public float TurnSpeed = 360f;

        [Header("Awareness")]
        [Tooltip("Notices a living player within this distance (m).")]
        [Min(0f)] public float AggroRange = 9f;

        [Tooltip("Once engaged, keeps chasing until the target is this far away (m).")]
        [Min(0f)] public float DisengageRange = 16f;

        [Header("Taking turns")]
        [Tooltip("How many of its kind (melee or ranged) may attack the same player at once.")]
        [Min(1)] public int MaxAttackers = 1;

        [Tooltip("When several may attack at once, their attacks start at least this far apart (s), so they can be read one by one.")]
        [Min(0f)] public float AttackSpacing = 0.3f;

        [Tooltip("After this enemy's attack ends, its turn stays empty this long before another of its kind may take it (s).")]
        [Min(0f)] public float AttackTurnGap = 0.5f;

        [Header("Getting hit")]
        [Tooltip("A hit that interrupts it staggers it for this long (s), cancelling any attack it was winding up.")]
        [Min(0f)] public float StaggerDuration = 0.4f;

        [Tooltip("How long a parried attack leaves it staggered (s): the counter-attack window.")]
        [Min(0f)] public float ParriedStaggerDuration = 1f;

        [Tooltip("Hit stop when its attack is parried (s).")]
        [Min(0f)] public float ParriedHitStop = 0.08f;

        [Tooltip("Speed a sword hit pushes it back (m/s). Heavy attacks push harder.")]
        [Min(0f)] public float KnockbackSpeed = 4f;

        [Tooltip("Multiplier on knockback for heavy attacks.")]
        [Min(0f)] public float HeavyKnockbackMultiplier = 2f;

        [Tooltip("How fast knockback fades (m/s per second).")]
        [Min(0f)] public float KnockbackDeceleration = 20f;

        [Tooltip("Falling below this height kills it (m).")]
        public float KillHeight = -10f;

        [Header("Landing a hit")]
        [Tooltip("It freezes this long when a swing of its own connects (s), so the blow lands with weight.")]
        [Min(0f)] public float HitLandedStop = 0.05f;

        [Header("Arena")]
        [Tooltip("Seconds after dying before the arena spawner brings it back.")]
        [Min(0f)] public float RespawnDelay = 6f;
    }
}
