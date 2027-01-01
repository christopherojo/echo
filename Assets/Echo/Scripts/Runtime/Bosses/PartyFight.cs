using System;
using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What the arenas ask about the whole party: is anyone here, is everyone down, bring the others in.</summary>
    public static class PartyFight
    {
        public static bool Anyone(IReadOnlyList<PlayerController> players, Func<Vector3, bool> here)
        {
            foreach (PlayerController player in players)
            {
                if (player != null && !player.IsDead && here(player.transform.position))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A wipe. An empty party isn't one.</summary>
        public static bool EveryoneDown(IReadOnlyList<PlayerController> players)
        {
            return players.Count > 0 && !Anyone(players, _ => true);
        }

        /// <summary>Puts living players who are outside beside one who is inside, so a closed gate never shuts anybody out.</summary>
        public static void BringEveryoneIn(IReadOnlyList<PlayerController> players, Func<Vector3, bool> inside, Vector3 centre)
        {
            PlayerController anchor = null;
            foreach (PlayerController player in players)
            {
                if (player != null && !player.IsDead && inside(player.transform.position))
                {
                    anchor = player;
                    break;
                }
            }

            if (anchor == null)
            {
                return;
            }

            int placed = 0;
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || inside(player.transform.position))
                {
                    continue;
                }

                // Beside the player who is in, toward the middle.
                placed++;
                Vector3 toCentre = centre - anchor.transform.position;
                toCentre.y = 0f;
                Vector3 side = toCentre.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, toCentre.normalized) : Vector3.right;
                Vector3 spot = anchor.transform.position + (toCentre.normalized * 0.8f + side) * (1.2f * placed);
                var middle = new Vector3(centre.x, spot.y, centre.z);
                for (int i = 0; i < 40 && !inside(spot); i++)
                {
                    spot = Vector3.MoveTowards(spot, middle, 0.5f);
                }

                player.PlaceAt(spot);
            }
        }

        /// <summary>The party as a brain sees it. Ids are places in <paramref name="players"/>.</summary>
        public static void Collect(IReadOnlyList<PlayerController> players, List<BossTarget> targets)
        {
            targets.Clear();
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null)
                {
                    targets.Add(new BossTarget(i, players[i].transform.position, !players[i].IsDead,
                        !players[i].IsGrounded && players[i].CurrentAttack == AttackKind.AerialHeavy,
                        players[i].IsDrinkingFlask));
                }
            }
        }
    }
}
