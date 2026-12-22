using UnityEngine;

namespace Echo.Combat
{
    /// <summary>A shield carried in front: it stops blows that come from the side it faces.</summary>
    public static class FacingGuard
    {
        /// <param name="facing">Horizontal direction the shield faces (x, z).</param>
        /// <param name="blow">Horizontal direction the blow travels (x, z).</param>
        /// <param name="cover">Whole angle the shield covers (degrees).</param>
        public static bool Stops(Vector2 facing, Vector2 blow, float cover)
        {
            return blow.sqrMagnitude > 1e-6f && Vector2.Angle(facing, -blow) <= cover * 0.5f;
        }
    }
}
