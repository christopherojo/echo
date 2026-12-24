using System.Collections.Generic;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>
    /// Pure-C# soft melee aim magnetism. Finds the nearest target inside a cone around the player's aim/input direction
    /// and gently bends the swing facing toward it without snapping behind the player or overriding intentional away input.
    /// </summary>
    public static class MeleeMagnetism
    {
        public const float DefaultRange = 3.8f;
        public const float DefaultMaxAngleDeg = 38f;
        public const float DefaultBlend = 0.65f;

        /// <summary>
        /// Attempts to nudge <paramref name="currentFacing"/> toward the nearest target within
        /// <paramref name="range"/> and ±<paramref name="maxAngleDeg"/> of the active aim direction
        /// (<paramref name="inputDir"/> if held, otherwise <paramref name="currentFacing"/>).
        /// </summary>
        public static bool TryNudgeFacing(
            Vector2 currentFacing,
            Vector2 inputDir,
            Vector2 origin,
            IReadOnlyList<Vector2> targetPositions,
            out Vector2 nudgedFacing)
        {
            return TryNudgeFacing(
                currentFacing, inputDir, origin, targetPositions, DefaultRange, DefaultMaxAngleDeg, out nudgedFacing);
        }

        /// <summary>
        /// Attempts to nudge <paramref name="currentFacing"/> toward the nearest target within
        /// <paramref name="range"/> and ±<paramref name="maxAngleDeg"/> of the active aim direction
        /// (<paramref name="inputDir"/> if held, otherwise <paramref name="currentFacing"/>).
        /// </summary>
        public static bool TryNudgeFacing(
            Vector2 currentFacing,
            Vector2 inputDir,
            Vector2 origin,
            IReadOnlyList<Vector2> targetPositions,
            float range,
            float maxAngleDeg,
            out Vector2 nudgedFacing)
        {
            Vector2 fallback = currentFacing.sqrMagnitude > 1e-6f ? currentFacing.normalized : Vector2.zero;
            Vector2 aimDir = inputDir.sqrMagnitude > 1e-4f ? inputDir.normalized : fallback;
            nudgedFacing = fallback;

            if (targetPositions == null || targetPositions.Count == 0 || aimDir.sqrMagnitude < 1e-6f
                || range <= 0f || maxAngleDeg <= 0f)
            {
                return false;
            }

            float maxRangeSq = range * range;
            float minDot = Mathf.Cos(Mathf.Min(180f, maxAngleDeg) * Mathf.Deg2Rad);
            float bestDistSq = float.MaxValue;
            Vector2 bestDir = Vector2.zero;
            bool found = false;

            for (int i = 0; i < targetPositions.Count; i++)
            {
                Vector2 toTarget = targetPositions[i] - origin;
                float distSq = toTarget.sqrMagnitude;
                if (distSq <= 1e-6f || distSq > maxRangeSq || distSq >= bestDistSq)
                {
                    continue;
                }

                Vector2 dir = toTarget / Mathf.Sqrt(distSq);
                float dot = aimDir.x * dir.x + aimDir.y * dir.y;
                if (dot < minDot)
                {
                    continue;
                }

                bestDistSq = distSq;
                bestDir = dir;
                found = true;
            }

            if (!found)
            {
                return false;
            }

            float clampedDot = Mathf.Clamp(aimDir.x * bestDir.x + aimDir.y * bestDir.y, -1f, 1f);
            float angleRad = Mathf.Acos(clampedDot);
            if (angleRad < 1e-4f)
            {
                nudgedFacing = aimDir;
                return true;
            }

            float cross = aimDir.x * bestDir.y - aimDir.y * bestDir.x;
            float sign = cross >= 0f ? 1f : -1f;
            float bendRad = angleRad * DefaultBlend * sign;
            float cos = Mathf.Cos(bendRad);
            float sin = Mathf.Sin(bendRad);
            nudgedFacing = new Vector2(aimDir.x * cos - aimDir.y * sin, aimDir.x * sin + aimDir.y * cos).normalized;
            return true;
        }
    }
}
