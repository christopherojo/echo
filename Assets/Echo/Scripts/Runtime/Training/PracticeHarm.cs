using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>What a practice blow costs: a little, and never the last of somebody's life.</summary>
    public static class PracticeHarm
    {
        /// <param name="wanted">What it would cost.</param>
        /// <param name="left">What they have.</param>
        public static float Share(float wanted, float left) => Mathf.Max(0f, Mathf.Min(wanted, left - 1f));

        /// <summary>One that no parry holds.</summary>
        public static void Hurt(PlayerController player, float most, Vector3 along, float knockback)
        {
            float damage = Share(most, player.Life.Health.Current);
            if (damage > 0f)
            {
                player.ReceiveHit(new IncomingHit(damage, along, knockback));
            }
        }

        /// <summary>One that can be parried. True if it was.</summary>
        public static bool Offer(PlayerController player, float most, Vector3 along, float knockback)
        {
            int before = player.ParriesLanded;
            float damage = Share(most, player.Life.Health.Current);
            if (damage > 0f || player.Parry.Phase == ParryPhase.Active)
            {
                player.ReceiveHit(new IncomingHit(damage, along, knockback, parryable: true));
            }

            return player.ParriesLanded > before;
        }
    }
}
