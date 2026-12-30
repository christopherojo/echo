using System;
using UnityEngine;

namespace Echo.Session
{
    /// <summary>
    /// Where a joining player appears: beside player 1 along the camera's right, else on their left, else behind them
    /// (toward the camera), else closer, before them or aslant, so that on a narrow way four don't end up on one spot; else at
    /// the fallback (the party spawn point), else on player 1. The first place
    /// <c>isSafe</c> accepts wins, so a join next to a wall, rail or drop never lands outside the playable area.
    /// </summary>
    public static class JoinPlacement
    {
        const float Closer = 0.7f;

        public static Vector3 Choose(Vector3 anchor, Vector3 cameraRight, float offset, Vector3 fallback, Func<Vector3, bool> isSafe)
        {
            Vector3 right = Flatten(cameraRight, Vector3.right);
            Vector3 back = Vector3.Cross(Vector3.up, right);
            Vector3[] candidates =
            {
                anchor + right * offset,
                anchor - right * offset,
                anchor + back * offset,
                anchor + right * (offset * Closer),
                anchor - right * (offset * Closer),
                anchor - back * offset,
                anchor + (back + right) * (offset * Closer),
                anchor + (back - right) * (offset * Closer),
                anchor - (back - right) * (offset * Closer),
                anchor - (back + right) * (offset * Closer),
                fallback,
            };

            foreach (Vector3 candidate in candidates)
            {
                if (isSafe(candidate))
                {
                    return candidate;
                }
            }

            return anchor;
        }

        static Vector3 Flatten(Vector3 direction, Vector3 fallback)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 1e-6f ? direction.normalized : fallback;
        }
    }
}
