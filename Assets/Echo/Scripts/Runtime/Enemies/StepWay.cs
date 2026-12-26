using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>Which way somebody walks, seen from themselves.</summary>
    public enum StepWay
    {
        Ahead,
        Back,
        Left,
        Right,
    }

    /// <summary>
    /// Tells walking on from backing off and from stepping aside, for a body that faces one way and moves another. It keeps to
    /// what it has decided until the way has clearly changed, so that the feet don't dither between two takes.
    /// </summary>
    public sealed class Footwork
    {
        // Degrees from straight ahead: the borders between ahead, aside and back, and how far beyond one it has to be to change.
        const float AheadUpTo = 55f, BackFrom = 125f, Slack = 12f;

        /// <summary>Slower than this it says nothing about the way (m/s).</summary>
        const float Slow = 0.15f;

        public StepWay Way { get; private set; }

        public void Tick(Vector2 facing, Vector2 velocity)
        {
            if (velocity.sqrMagnitude < Slow * Slow || facing.sqrMagnitude < 1e-6f)
            {
                return;
            }

            float angle = Vector2.SignedAngle(facing, velocity);
            float off = Mathf.Abs(angle);
            float ahead = AheadUpTo + (Way == StepWay.Ahead ? Slack : -Slack);
            float back = BackFrom + (Way == StepWay.Back ? -Slack : Slack);
            Way = off <= ahead ? StepWay.Ahead : off >= back ? StepWay.Back : angle > 0f ? StepWay.Left : StepWay.Right;
        }
    }
}
