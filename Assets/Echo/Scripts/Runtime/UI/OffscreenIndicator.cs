using UnityEngine;

namespace Echo.UI
{
    /// <summary>Screen-edge placement for markers that point at off-screen targets.</summary>
    public static class OffscreenIndicator
    {
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        /// <summary>
        /// If the target is off screen, returns where to pin its marker along the screen edge.
        /// </summary>
        /// <param name="viewportPoint">Target in viewport space (Camera.WorldToViewportPoint).</param>
        /// <param name="margin">Gap between the marker centre and the screen edge, as a fraction of width/height.</param>
        /// <param name="aspect">Screen width / height, so the arrow angle matches what the player sees.</param>
        /// <param name="edgePosition">Marker centre in viewport space.</param>
        /// <param name="angleDegrees">Direction from screen centre to the target, 0 = right, 90 = up.</param>
        public static bool TryGetEdgePosition(Vector3 viewportPoint, Vector2 margin, float aspect,
            out Vector2 edgePosition, out float angleDegrees)
        {
            var point = new Vector2(viewportPoint.x, viewportPoint.y);
            bool behindCamera = viewportPoint.z < 0f;
            if (behindCamera)
            {
                // Projection flips for points behind the camera.
                point = Vector2.one - point;
            }

            bool onScreen = !behindCamera && point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f;
            if (onScreen)
            {
                edgePosition = point;
                angleDegrees = 0f;
                return false;
            }

            Vector2 direction = point - Center;
            if (direction.sqrMagnitude < 1e-8f)
            {
                direction = Vector2.down;
            }

            float halfWidth = 0.5f - margin.x;
            float halfHeight = 0.5f - margin.y;
            float scaleX = direction.x != 0f ? halfWidth / Mathf.Abs(direction.x) : float.PositiveInfinity;
            float scaleY = direction.y != 0f ? halfHeight / Mathf.Abs(direction.y) : float.PositiveInfinity;

            edgePosition = Center + direction * Mathf.Min(scaleX, scaleY);
            angleDegrees = Mathf.Atan2(direction.y, direction.x * aspect) * Mathf.Rad2Deg;
            return true;
        }
    }
}
