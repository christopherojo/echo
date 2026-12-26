using System;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>What keeps an enemy from walking off the ground by accident (<see cref="EdgeSense"/>).</summary>
    public sealed partial class Enemy
    {
        /// <summary>A fall as deep as this it takes on purpose, to get down to a player (m).</summary>
        const float DeepestJump = 2.6f;

        /// <summary>Its feet feel this long ahead of what they do (s).</summary>
        const float FeelAhead = 0.16f;

        Func<Vector2, bool> _feel;

        /// <summary>Its own way, bent along an edge or stopped at it. Blows that push it come on top of this and can throw it over.</summary>
        Vector2 KeepOffEdges(Vector2 velocity, bool committed)
        {
            if (Flies || !_characterController.isGrounded || velocity.sqrMagnitude < 0.01f)
            {
                return velocity;
            }

            _feel ??= HasGround;
            float look = _characterController.radius + 0.15f + velocity.magnitude * FeelAhead;
            return EdgeSense.Keep(velocity, look, _feel, committed);
        }

        bool HasGround(Vector2 offset)
        {
            Vector3 eye = transform.position + Vector3.up * EyeHeight;
            var way = new Vector3(offset.x, 0f, offset.y);
            // Something in the way is no edge: it walks up to it and round it.
            return Physics.Raycast(eye, way.normalized, way.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                || Physics.Raycast(eye + way, Vector3.down, EyeHeight + DeepestJump, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
