using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// How the Belfry Stag's rack really goes across in its clips "Rake" and "RakeTwice", engine-free: it starts slowly, is quickest
    /// before its chest, and brakes at the end. Whoever stands before it is struck when the rack is there and not before (N406).
    /// Measured on the model: the edge of the rack that goes first, 1 all the way to its right and -1 all the way to its left.
    /// </summary>
    public static class StagSwing
    {
        /// <summary>Its rack is drawn back all the way (s into the clip); a rake that is held back waits here.</summary>
        public const float Drawn = 16 / 30f;

        const float Frame = 1 / 30f;

        // Frame, and where that edge is then.
        static readonly Vector2[][] Edges =
        {
            new[]
            {
                new Vector2(18f, 1f), new Vector2(20f, 0.47f), new Vector2(22f, 0.37f), new Vector2(24f, 0.2f), new Vector2(25f, 0.07f), new Vector2(26f, -0.09f),
                new Vector2(27f, -0.26f), new Vector2(28f, -0.47f), new Vector2(29f, -0.7f), new Vector2(30f, -1f),
            },
            new[]
            {
                new Vector2(42f, -1f), new Vector2(44f, -0.5f), new Vector2(46f, -0.41f), new Vector2(48f, -0.24f), new Vector2(49f, -0.1f), new Vector2(50f, 0.05f),
                new Vector2(51f, 0.24f), new Vector2(52f, 0.45f), new Vector2(53f, 0.68f), new Vector2(54f, 1f),
            },
        };

        public static int Count => Edges.Length;

        /// <summary>When a swing begins and when it is over (s into the clip).</summary>
        public static float From(int swing) => Edges[swing][0].x * Frame;
        public static float To(int swing) => Edges[swing][Edges[swing].Length - 1].x * Frame;

        /// <summary>The swing that runs at this moment of the clip; -1 for none.</summary>
        public static int At(float time, int swings)
        {
            for (int i = 0; i < swings; i++)
            {
                if (time >= From(i) && time < To(i))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Where the edge that goes first is at this moment (-1 to 1).</summary>
        public static float Edge(int swing, float time)
        {
            Vector2[] edge = Edges[swing];
            float frame = time / Frame;
            for (int i = 1; i < edge.Length; i++)
            {
                if (frame <= edge[i].x)
                {
                    return Mathf.Lerp(edge[i - 1].y, edge[i].y, (frame - edge[i - 1].x) / (edge[i].x - edge[i - 1].x));
                }
            }

            return edge[edge.Length - 1].y;
        }

        /// <summary>The moment it gets there (s into the clip).</summary>
        public static float When(int swing, float where)
        {
            Vector2[] edge = Edges[swing];
            float way = Mathf.Sign(edge[edge.Length - 1].y);
            for (int i = 1; i < edge.Length; i++)
            {
                if ((edge[i].y - where) * way >= 0f)
                {
                    return Mathf.Lerp(edge[i - 1].x, edge[i].x, Mathf.Clamp01((where - edge[i - 1].y) / (edge[i].y - edge[i - 1].y))) * Frame;
                }
            }

            return To(swing);
        }

        /// <summary>The rack has got as far as somebody who stands there.</summary>
        public static bool Reaches(int swing, float time, float where) => swing == 0 ? where >= Edge(swing, time) : where <= Edge(swing, time);
    }
}
