using System;
using System.Collections.Generic;
using Echo.Player;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One way out of the hall for the man who crawls.</summary>
    [Serializable]
    public sealed class KeeperWay
    {
        /// <summary>Degrees, 0 toward +z.</summary>
        public float Heading;

        /// <summary>How high he is at every tenth of a metre from the middle of the hall on (m over its floor).</summary>
        public float[] Ground;

        /// <summary>From where the camera sees all of him, for every metre he has crawled (seen from the middle of the hall).</summary>
        public Vector3[] Views;

        /// <summary>From where to look at him when he has crawled so far.</summary>
        public Vector3 View(float crawled) => Views[Mathf.Clamp(Mathf.RoundToInt(crawled), 0, Views.Length - 1)];
    }

    /// <summary>
    /// The ground outside the Lantern Keeper's hall, for the man who crawls out of it: which ways nothing stands in, how high the ground is
    /// along them, and from where one sees him there. What the ruins look like has no colliders in the game, so the scene's builder asks this
    /// while they have some, and <see cref="KeeperFight"/> keeps the answer.
    /// </summary>
    public static class KeeperWayOut
    {
        /// <summary>Nothing he crawls over is higher than this, and no ground he comes to lower (m, from the floor of the hall).</summary>
        const float Highest = 0.95f, Lowest = -1.2f;

        /// <summary>Further round than this he would lie between the players and the camera, which looks north (degrees).</summary>
        const float Widest = 110f;

        const float Every = 10f, Body = 0.45f, Chest = 1.25f, FromLamps = 1.6f;

        /// <summary>He has to have a choice, or somebody stands in his way.</summary>
        const int Enough = 4;

        /// <summary>No pillar stands so near to where he lies at last (m), and over so much rubble he crawls only if he must.</summary>
        const float Room = 1.5f, Rough = 0.5f;

        /// <summary>The camera is so far from him that he fills about a third of the picture's width, with this view (m, degrees).</summary>
        const float Near = 4.4f;
        public const float Wide = 40f;

        static readonly float[] Rises = { 30f, 42f, 56f }, Turns = { 0f, 18f, -18f, 36f, -36f };

        /// <summary>Where along his body the camera has to see him, from his hips (m).</summary>
        static readonly float[] Spots = { -0.75f, -0.2f, 0.4f, 0.85f };

        /// <summary>
        /// The best ways out: those nothing stands in, first of all the ones where he lies in the open and the camera sees him.
        /// If something stands in all of them, all that the camera could see.
        /// </summary>
        /// <param name="hall">The middle of the floor.</param>
        /// <param name="from">He begins so far out (m), and crawls so far.</param>
        /// <param name="lamps">They hang on something.</param>
        public static List<KeeperWay> Survey(Transform hall, float from, float crawls, IReadOnlyList<KeeperLampLight> lamps)
        {
            var all = new List<(float worth, KeeperWay way)>();
            for (float heading = -Mathf.Floor(Widest / Every) * Every; heading <= Widest; heading += Every)
            {
                Vector3 way = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                float to = from + crawls;
                var one = new KeeperWay { Heading = heading, Ground = Along(hall, way, to), Views = new Vector3[Mathf.CeilToInt(crawls) + 1] };
                bool seen = false;
                for (int i = 0; i < one.Views.Length; i++)
                {
                    float far = from + Mathf.Min(i, crawls);
                    Vector3 at = hall.position + way * far + Vector3.up * one.Ground[Mathf.RoundToInt(far * 10f)];
                    seen = View(hall, at, way, out Vector3 view);
                    one.Views[i] = view - hall.position;
                }

                Vector3 lies = hall.position + way * to;
                float highest = 0f;
                for (int i = Mathf.RoundToInt(from * 10f); i < one.Ground.Length; i++)
                {
                    highest = Mathf.Max(highest, one.Ground[i]);
                }

                // Seen there above all, then nothing in his way, then no pillar beside him, then not over the worst of the rubble.
                float worth = (seen ? 8f : 0f) + (IsFree(hall, way, from, to, lamps) ? 4f : 0f) + (Stands(hall, lies + Vector3.up * (Room + 0.6f), Room) ? 0f : 2f) + (highest < Rough ? 1f : 0f);
                all.Add((worth, one));
            }

            all.Sort((a, b) => b.worth != a.worth ? b.worth.CompareTo(a.worth) : Mathf.Abs(a.way.Heading).CompareTo(Mathf.Abs(b.way.Heading)));
            var best = new List<KeeperWay>();
            foreach ((float worth, KeeperWay way) in all)
            {
                // Never through something he could not get through, as long as there is any other way.
                if (worth < all[0].worth && (best.Count >= Enough || worth < 12f && best.Count > 0))
                {
                    break;
                }

                best.Add(way);
            }

            return best;
        }

        static bool IsFree(Transform hall, Vector3 way, float from, float to, IReadOnlyList<KeeperLampLight> lamps)
        {
            foreach (KeeperLampLight lamp in lamps)
            {
                Vector3 off = lamp.transform.position - hall.position;
                off.y = 0f;
                if (Vector3.Dot(off, way) > 0f && Vector3.Cross(way, off).magnitude < FromLamps)
                {
                    return false;
                }
            }

            for (float far = from; far <= to + 1f; far += Body)
            {
                Vector3 at = hall.position + way * far;
                if (Stands(hall, at + Vector3.up * Chest, Body) || !Ground(hall, at, out _))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// From where the camera sees all of him, lying across the picture: from the side it stands on anyway if it can, and low if it can.
        /// </summary>
        /// <param name="man">His hips.</param>
        /// <param name="way">Where his head points.</param>
        /// <returns>False if something stands before him from everywhere; then it looks down steeply.</returns>
        public static bool View(Transform hall, Vector3 man, Vector3 way, out Vector3 from)
        {
            Vector3 aside = Vector3.Cross(Vector3.up, way);
            aside = aside.z > 0f ? -aside : aside;
            from = default;
            foreach (float rise in Rises)
            {
                foreach (float turn in Turns)
                {
                    foreach (float side in new[] { 1f, -1f })
                    {
                        Vector3 out_ = Quaternion.Euler(0f, turn, 0f) * aside * side;
                        from = Middle(man, way) + (out_ * Mathf.Cos(rise * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(rise * Mathf.Deg2Rad)) * Near;
                        if (!Stands(hall, from, 0.4f) && Sees(hall, from, man, way))
                        {
                            return true;
                        }
                    }
                }
            }

            from = Middle(man, way) + (aside * 0.5f + Vector3.up * 0.86f) * Near;
            return false;
        }

        /// <summary>Where the camera looks: the middle of him, from head to foot.</summary>
        public static Vector3 Middle(Vector3 man, Vector3 way) => man + way * 0.1f + Vector3.up * 0.2f;

        static bool Sees(Transform hall, Vector3 from, Vector3 man, Vector3 way)
        {
            foreach (float along in Spots)
            {
                Vector3 off = man + way * along + Vector3.up * 0.4f - from;
                foreach (RaycastHit hit in Physics.SphereCastAll(from, 0.1f, off.normalized, off.magnitude - 0.15f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (IsShown(hit.collider, hall))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        static bool Stands(Transform hall, Vector3 at, float round)
        {
            foreach (Collider one in Physics.OverlapSphere(at, round, ~0, QueryTriggerInteraction.Ignore))
            {
                if (IsShown(one, hall))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Something one sees and that stays. What keeps the players on the floor isn't seen, and doesn't keep him.</summary>
        static bool IsShown(Collider one, Transform hall)
        {
            var shown = one.GetComponentInChildren<MeshRenderer>();
            return shown != null && shown.enabled && !Moves(one, hall);
        }

        /// <summary>One of them, or something that belongs to the fight.</summary>
        static bool Moves(Collider one, Transform hall) => one.transform.IsChildOf(hall) || one.GetComponentInParent<PlayerController>() != null || one.attachedRigidbody != null;

        /// <summary>The highest thing there that he can lie on.</summary>
        /// <param name="high">Above the floor of the hall (m); 0 if there is nothing.</param>
        public static bool Ground(Transform hall, Vector3 at, out float high)
        {
            high = float.MinValue;
            at.y = hall.position.y + 2.5f;
            foreach (RaycastHit hit in Physics.RaycastAll(at, Vector3.down, 2.5f - Lowest, ~0, QueryTriggerInteraction.Ignore))
            {
                float up = hit.point.y - hall.position.y;
                high = up <= Highest && up > high && !Moves(hit.collider, hall) ? up : high;
            }

            bool any = high > float.MinValue;
            high = any ? high : 0f;
            return any;
        }

        /// <summary>
        /// How high he is at every tenth of a metre of his way, from the middle of the hall on: over whatever lies under him, and never in it.
        /// </summary>
        static float[] Along(Transform hall, Vector3 way, float to)
        {
            const float half = 0.45f;
            int count = Mathf.CeilToInt(to * 10f) + 12, wide = Mathf.RoundToInt(half * 10f);
            var ground = new float[count];
            for (int i = 0; i < count; i++)
            {
                // Two abreast, or he would lie in a stone beside him.
                Vector3 at = hall.position + way * (i * 0.1f), side = Vector3.Cross(Vector3.up, way) * 0.18f;
                bool left = Ground(hall, at - side, out float a), right = Ground(hall, at + side, out float b);
                ground[i] = left && right ? Mathf.Max(a, b) : left ? a : right ? b : i > 0 ? ground[i - 1] : 0f;
            }

            var most = new float[count];
            var smooth = new float[count];
            for (int i = 0; i < count; i++)
            {
                most[i] = float.MinValue;
                for (int k = Mathf.Max(0, i - wide); k <= Mathf.Min(count - 1, i + wide); k++)
                {
                    most[i] = Mathf.Max(most[i], ground[k]);
                }
            }

            for (int i = 0; i < count; i++)
            {
                float sum = 0f;
                int from = Mathf.Max(0, i - wide), until = Mathf.Min(count - 1, i + wide);
                for (int k = from; k <= until; k++)
                {
                    sum += most[k];
                }

                smooth[i] = sum / (until - from + 1);
            }

            return smooth;
        }
    }
}
