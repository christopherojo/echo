using System;
using Echo.Combat;

namespace Echo.Training
{
    /// <summary>Which of the guard's moves a target answers to.</summary>
    public static class PracticeBlows
    {
        /// <param name="takes">None: every blow.</param>
        public static bool Takes(GuardMove[] takes, in HitInfo hit)
        {
            return takes == null || takes.Length == 0 || (MoveLedger.TryName(hit, out GuardMove move) && Array.IndexOf(takes, move) >= 0);
        }

        /// <summary>It came out of a roll: only so does one get that far that fast.</summary>
        public static bool IsOutOfRoll(in HitInfo hit) => hit.IsDashSlash || hit.IsRollingLunge;

        /// <summary>How high a blow sends the light up the mast, 0 to 1. Only the plunge reaches the bell.</summary>
        public static float MastShare(in HitInfo hit)
        {
            switch (hit.Kind)
            {
                case AttackKind.AerialHeavy: return 1f;
                case AttackKind.DashHeavy: return 0.62f;
                case AttackKind.Heavy: return hit.ChargeLevel >= 2 ? 0.8f : hit.ChargeLevel == 1 ? 0.68f : 0.5f;
                case AttackKind.Dash: return 0.34f;
                case AttackKind.Aerial: return 0.3f;
                default: return hit.IsFinisher ? 0.36f : 0.2f;
            }
        }
    }
}
