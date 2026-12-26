using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Makes sure that nothing solid is left where a crate was. The art-led stages block some of their goods with an unseen box that has
    /// nothing to do with the crate one sees, so breaking the crate left the box standing. Such boxes are found here and taken away, and
    /// each crate gets a body of its own, which goes with it.
    /// </summary>
    public static class BreakableCrateSolids
    {
        /// <summary>An unseen box stands in for crates when they cover at least this much of its ground plan. Less, and something else needs it too.</summary>
        public const float CoveredShare = 0.6f;

        const int Samples = 9;
        const float Slack = 0.12f;
        const float LargestPlan = 30f;
        const float OnTop = 0.35f;

        static readonly Collider[] Near = new Collider[128];

        /// <summary>Takes the unseen boxes round these crates away and makes the crates themselves solid. Returns how many boxes went.</summary>
        public static int Settle(IReadOnlyList<BreakableCrate> crates)
        {
            Physics.SyncTransforms();
            var boxes = new HashSet<Collider>();
            foreach (BreakableCrate crate in crates)
            {
                Bounds body = crate.Body;
                int count = Physics.OverlapBoxNonAlloc(body.center, body.extents, Near, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    if (IsUnseenBox(Near[i]))
                    {
                        boxes.Add(Near[i]);
                    }
                }
            }

            int gone = 0;
            foreach (Collider box in boxes)
            {
                if (Covered(box.bounds, crates) < CoveredShare)
                {
                    continue;
                }

                Bounds place = box.bounds;
                box.enabled = false;
                gone++;
                foreach (BreakableCrate crate in crates)
                {
                    if (crate.Body.Intersects(place))
                    {
                        crate.MakeSolid();
                    }
                }
            }

            return gone;
        }

        /// <summary>How much of this box's ground plan the crates cover (0 to 1).</summary>
        public static float Covered(Bounds box, IReadOnlyList<BreakableCrate> crates)
        {
            if (box.size.x * box.size.z > LargestPlan)
            {
                return 0f;
            }

            int inside = 0;
            for (int i = 0; i < Samples * Samples; i++)
            {
                float x = Mathf.Lerp(box.min.x, box.max.x, (i % Samples + 0.5f) / Samples);
                float z = Mathf.Lerp(box.min.z, box.max.z, (i / Samples + 0.5f) / Samples);
                foreach (BreakableCrate crate in crates)
                {
                    Bounds body = crate.Body;
                    if (x >= body.min.x - Slack && x <= body.max.x + Slack && z >= body.min.z - Slack && z <= body.max.z + Slack
                        && body.min.y < box.max.y && body.max.y > box.min.y)
                    {
                        inside++;
                        break;
                    }
                }
            }

            return inside / (float)(Samples * Samples);
        }

        /// <summary>A plain solid shape without a picture and without a job: only there to stand in somebody's way.</summary>
        public static bool IsUnseenBox(Collider collider)
        {
            if (!collider.enabled || collider.isTrigger || collider.attachedRigidbody != null
                || !(collider is BoxCollider || collider is CapsuleCollider || collider is SphereCollider)
                || collider.GetComponentInParent<BreakableCrate>() != null)
            {
                return false;
            }

            foreach (Renderer renderer in collider.GetComponentsInChildren<Renderer>())
            {
                if (renderer.enabled)
                {
                    return false;
                }
            }

            foreach (MonoBehaviour script in collider.GetComponentsInParent<MonoBehaviour>(true))
            {
                if (script != null && (script.GetType().Namespace ?? string.Empty).StartsWith("Echo.", StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The crates that stood on this one and have nothing below them any more.</summary>
        internal static List<BreakableCrate> LeftInTheAir(BreakableCrate gone)
        {
            var falling = new List<BreakableCrate>();
            Bounds under = gone.Body;
            var above = new Vector3(under.center.x, under.max.y, under.center.z);
            foreach (Collider near in Physics.OverlapBox(above, new Vector3(under.extents.x, OnTop, under.extents.z), Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Collide))
            {
                BreakableCrate other = near.GetComponentInParent<BreakableCrate>();
                if (other != null && other != gone && !other.IsBroken && !falling.Contains(other)
                    && Mathf.Abs(other.Body.min.y - under.max.y) < OnTop && !Stands(other))
                {
                    falling.Add(other);
                }
            }

            return falling;
        }

        static bool Stands(BreakableCrate crate)
        {
            Bounds body = crate.Body;
            var below = new Vector3(body.center.x, body.min.y - 0.1f, body.center.z);
            foreach (Collider near in Physics.OverlapBox(below, new Vector3(body.extents.x * 0.8f, 0.15f, body.extents.z * 0.8f), Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Collide))
            {
                BreakableCrate other = near.GetComponentInParent<BreakableCrate>();
                if (other != null ? other != crate && !other.IsBroken : !near.isTrigger && near.attachedRigidbody == null && !(near is CharacterController))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
