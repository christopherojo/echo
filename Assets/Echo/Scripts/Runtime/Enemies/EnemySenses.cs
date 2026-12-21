using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>What an enemy brain knows this tick.</summary>
    public readonly struct EnemySenses
    {
        public readonly bool HasTarget;

        /// <summary>World-space (x, z) offset from the enemy to its target (m).</summary>
        public readonly Vector2 ToTarget;

        /// <summary>False while another enemy has the turn to attack this target.</summary>
        public readonly bool MayAttack;

        public EnemySenses(bool hasTarget, Vector2 toTarget, bool mayAttack = true)
        {
            MayAttack = mayAttack;
            HasTarget = hasTarget;
            ToTarget = toTarget;
        }

        public static EnemySenses None => new EnemySenses(false, Vector2.zero);

        /// <summary>Rotates <paramref name="facing"/> toward <paramref name="target"/> by at most <paramref name="maxDegrees"/>.</summary>
        public static Vector2 TurnToward(Vector2 facing, Vector2 target, float maxDegrees)
        {
            if (target.sqrMagnitude < 1e-6f)
            {
                return facing;
            }

            Vector3 turned = Vector3.RotateTowards(new Vector3(facing.x, 0f, facing.y), new Vector3(target.x, 0f, target.y).normalized,
                maxDegrees * Mathf.Deg2Rad, 0f);
            return new Vector2(turned.x, turned.z).normalized;
        }
    }
}
