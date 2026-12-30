using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// The signs over the heads of those who stand close together: they hang beside each other as the camera sees them, none over
    /// another, in the order the players stand in, and each as near to its own player as that leaves room for. Plain logic.
    /// </summary>
    public static class SignRow
    {
        /// <summary>So wide is a sign with its room (m).</summary>
        public const float Apart = 3.4f;

        /// <summary>Those who stand in line with each other, or nearly, keep the order they joined in, so that signs don't swap to and fro (m).</summary>
        const float SameLine = 0.05f;

        /// <summary>How far a sign moves aside from over its player's head (m along <paramref name="right"/>; left is negative).</summary>
        /// <param name="players">Where everybody stands who has one.</param>
        /// <param name="who">Which of them it is about.</param>
        /// <param name="reach">Whoever stands further off than this has no part in it (m).</param>
        public static float Shift(IReadOnlyList<Vector3> players, int who, Vector3 right, float apart = Apart, float reach = float.PositiveInfinity)
        {
            int count = players.Count;
            if (count < 2)
            {
                return 0f;
            }

            // Whoever is near to one of them belongs to them.
            Span<bool> near = stackalloc bool[count];
            near[who] = true;
            for (bool grows = true; grows;)
            {
                grows = false;
                for (int one = 0; one < count; one++)
                {
                    for (int other = 0; other < count && !near[one]; other++)
                    {
                        near[one] = near[other] && (players[one] - players[other]).magnitude < reach;
                        grows |= near[one];
                    }
                }
            }

            // From left to right.
            Span<int> order = stackalloc int[count];
            int standing = 0;
            for (int one = 0; one < count; one++)
            {
                if (!near[one])
                {
                    continue;
                }

                int at = standing++;
                float along = Vector3.Dot(players[one], right);
                for (; at > 0 && Vector3.Dot(players[order[at - 1]], right) > along + SameLine; at--)
                {
                    order[at] = order[at - 1];
                }

                order[at] = one;
            }

            // Those who are too close share one middle, and whoever is pushed onto the next joins them.
            Span<float> middle = stackalloc float[standing];
            Span<int> size = stackalloc int[standing];
            int groups = 0;
            for (int i = 0; i < standing; i++)
            {
                middle[groups] = Vector3.Dot(players[order[i]], right) - i * apart;
                size[groups++] = 1;
                while (groups > 1 && middle[groups - 2] > middle[groups - 1])
                {
                    int both = size[groups - 2] + size[groups - 1];
                    middle[groups - 2] = (middle[groups - 2] * size[groups - 2] + middle[groups - 1] * size[groups - 1]) / both;
                    size[--groups - 1] = both;
                }
            }

            for (int group = 0, i = 0; group < groups; group++)
            {
                for (int k = 0; k < size[group]; k++, i++)
                {
                    if (order[i] == who)
                    {
                        return middle[group] + i * apart - Vector3.Dot(players[who], right);
                    }
                }
            }

            return 0f;
        }
    }
}
