using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>The Lunger: chases, winds up with a visible tell, then lunges. Long recovery to punish.</summary>
    [CreateAssetMenu(menuName = "Echo/Melee Enemy Config", fileName = "Lunger")]
    public sealed class MeleeEnemyConfig : EnemyConfig
    {
        [Header("Attack")]
        [Tooltip("Starts winding up when the target is this close (m).")]
        [Min(0f)] public float AttackRange = 2.2f;

        [Tooltip("Telegraph before the lunge (s). It glows during this time.")]
        [Min(0f)] public float WindupTime = 0.6f;

        [Tooltip("It stops turning toward the target this long before the lunge (s), so a late dodge works.")]
        [Min(0f)] public float WindupLockTime = 0.25f;

        [Tooltip("How long the lunge's hitbox is live (s).")]
        [Min(0.01f)] public float StrikeTime = 0.15f;

        [Tooltip("Distance covered by the lunge (m).")]
        [Min(0f)] public float StrikeLungeDistance = 1.4f;

        [Tooltip("Stands still after the lunge (s): the opening to punish it.")]
        [Min(0f)] public float RecoverTime = 0.8f;

        [Tooltip("Damage to a player.")]
        [Min(0f)] public float Damage = 15f;

        [Tooltip("Knockback speed on the player (m/s).")]
        [Min(0f)] public float PlayerKnockbackSpeed = 7f;

        [Tooltip("Hitbox centre relative to its feet, in its local space (m).")]
        public Vector3 HitboxCenter = new Vector3(0f, 0.7f, 0.9f);

        [Tooltip("Hitbox size (m).")]
        public Vector3 HitboxSize = new Vector3(1.4f, 1.2f, 1.4f);
    }
}
