using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Whom a boss goes for when three or four are there, and whose turn was how long ago. With two it is always one or the other,
    /// and everything stays as it is.
    /// </summary>
    public sealed class BossPrey
    {
        /// <summary>So near to one who is down somebody is helping them up (m): a little more than the circle in which it counts.</summary>
        public const float HelpReach = 2.6f;

        /// <summary>Whoever had their turn earlier comes first, however far away; near comes before far only among the others (m).</summary>
        const float ATurn = 100f;

        readonly Dictionary<int, int> _had = new Dictionary<int, int>();
        int _turns;

        /// <summary>It goes for this one now.</summary>
        public void Had(int id) => _had[id] = ++_turns;

        /// <summary>The higher, the later their last turn was; 0 for never.</summary>
        public int TurnOf(int id) => _had.TryGetValue(id, out int turn) ? turn : 0;

        public void Clear()
        {
            _had.Clear();
            _turns = 0;
        }

        /// <summary>Whoever was left alone longest, and of several the nearest. False if nobody else stands.</summary>
        /// <param name="but">Not this one.</param>
        /// <param name="within">Only as far away as this (m).</param>
        public bool LeftAlone(IReadOnlyList<BossTarget> players, Vector2 from, out BossTarget next, int but = -1, float within = float.MaxValue)
        {
            next = default;
            float least = float.MaxValue;
            foreach (BossTarget player in players)
            {
                if (!player.Alive || player.Id == but)
                {
                    continue;
                }

                float far = (new Vector2(player.Position.x, player.Position.z) - from).magnitude, cost = TurnOf(player.Id) * ATurn + far;
                if (far <= within && cost < least)
                {
                    least = cost;
                    next = player;
                }
            }

            return least < float.MaxValue;
        }

        public static int Standing(IReadOnlyList<BossTarget> players)
        {
            int standing = 0;
            foreach (BossTarget player in players)
            {
                standing += player.Alive ? 1 : 0;
            }

            return standing;
        }

        /// <summary>
        /// Somebody stands over one who is down, while the others keep it busy. Whoever is left of two has it after them all the time while
        /// they help, so it goes for a helper among three or four first as well. False with one or two.
        /// </summary>
        public static bool Helps(IReadOnlyList<BossTarget> players, out int helper)
        {
            helper = -1;
            if (players.Count < 3)
            {
                return false;
            }

            float least = HelpReach;
            foreach (BossTarget down in players)
            {
                if (down.Alive)
                {
                    continue;
                }

                foreach (BossTarget player in players)
                {
                    Vector3 off = player.Position - down.Position;
                    off.y = 0f;
                    if (player.Alive && off.magnitude < least)
                    {
                        least = off.magnitude;
                        helper = player.Id;
                    }
                }
            }

            return helper >= 0;
        }
    }
}
