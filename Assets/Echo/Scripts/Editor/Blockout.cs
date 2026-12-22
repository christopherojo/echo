using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Invisible collision for art-led areas: flat floors whose top is at Y 0, rails taller than any jump along their
    /// edges (open where the next floor continues), sloped decks and simple solid boxes. The Blender art is the picture;
    /// these are the rules.
    /// </summary>
    internal static class Blockout
    {
        public const float RailThickness = 0.5f;
        const float FloorThickness = 0.4f;

        /// <summary>Floor rectangle in (x min, z min) to (x max, z max).</summary>
        public static Rect Area(float xMin, float xMax, float zMin, float zMax) => Rect.MinMaxRect(xMin, zMin, xMax, zMax);

        public static GameObject Floor(Transform parent, Rect area, string name = "Floor")
        {
            return Box(parent, name, new Vector3(area.center.x, -FloorThickness * 0.5f, area.center.y),
                new Vector3(area.width, FloorThickness, area.height), Quaternion.identity);
        }

        public static GameObject Box(Transform parent, string name, Vector3 centre, Vector3 size, Quaternion rotation)
        {
            var block = new GameObject(name);
            block.transform.SetParent(parent, false);
            block.transform.SetPositionAndRotation(centre, rotation);
            block.AddComponent<BoxCollider>().size = size;
            block.isStatic = true;
            return block;
        }

        /// <summary>A solid box standing on the floor, footprint (x min..x max, z min..z max).</summary>
        public static GameObject Solid(Transform parent, string name, Rect footprint, float height = AwakeningSceneBuilder.RailHeight)
        {
            return Box(parent, name, new Vector3(footprint.center.x, height * 0.5f, footprint.center.y),
                new Vector3(footprint.width, height, footprint.height), Quaternion.identity);
        }

        /// <summary>
        /// A rail along the segment a-b, pushed away from <paramref name="inside"/> so its inner face is on the line. By default
        /// it runs half a rail past each end to close corners; <paramref name="flush"/> stops it at the ends, so no end cap
        /// pokes into an opening a player walks through.
        /// </summary>
        public static GameObject Rail(Transform parent, Vector3 a, Vector3 b, Vector3 inside, string name = "Rail", bool flush = false)
        {
            a.y = b.y = 0f;
            Vector3 along = b - a;
            float length = along.magnitude;
            if (length < 0.01f)
            {
                return null;
            }

            Vector3 direction = along / length;
            Vector3 normal = new Vector3(direction.z, 0f, -direction.x);
            Vector3 middle = (a + b) * 0.5f;
            Vector3 toInside = inside - middle;
            if (Vector3.Dot(normal, toInside) > 0f)
            {
                normal = -normal;
            }

            float height = AwakeningSceneBuilder.RailHeight;
            Vector3 centre = middle + normal * (RailThickness * 0.5f) + Vector3.up * (height * 0.5f);
            float extra = flush ? 0f : RailThickness;
            return Box(parent, name, centre, new Vector3(RailThickness, height, length + extra), Quaternion.LookRotation(direction));
        }

        /// <summary>
        /// Rails round a chain of floors running north: both sides of each, and across each south and north edge except
        /// where the neighbouring floor overlaps it. <paramref name="before"/> and <paramref name="after"/> are the floors
        /// beyond the ends (null closes the end).
        /// </summary>
        public static void Outline(Transform parent, IReadOnlyList<Rect> floors, Rect? before, Rect? after, IEnumerable<Vector2> northOpenings = null)
        {
            for (int i = 0; i < floors.Count; i++)
            {
                Rect floor = floors[i];
                Vector3 inside = new Vector3(floor.center.x, 0f, floor.center.y);
                Rect? south = i > 0 ? floors[i - 1] : before;
                Rect? north = i < floors.Count - 1 ? floors[i + 1] : after;
                Side(floor.xMin, "Rail West", other => other.xMin < floor.xMin - 0.01f);
                Side(floor.xMax, "Rail East", other => other.xMax > floor.xMax + 0.01f);

                // Half a rail past each end closes the corners, but beside a wider floor it would stand in that floor: an
                // unseen lip that stops anyone running along its edge toward the opening.
                void Side(float x, string name, System.Func<Rect, bool> wider)
                {
                    float from = floor.yMin - (south != null && wider(south.Value) ? 0f : RailThickness * 0.5f);
                    float to = floor.yMax + (north != null && wider(north.Value) ? 0f : RailThickness * 0.5f);
                    Rail(parent, new Vector3(x, 0f, from), new Vector3(x, 0f, to), inside, name, flush: true);
                }

                Edge(parent, floor, floor.yMin, south == null ? null : new[] { new Vector2(south.Value.xMin, south.Value.xMax) });
                IEnumerable<Vector2> openings = north == null ? (i == floors.Count - 1 ? northOpenings : null) : new[] { new Vector2(north.Value.xMin, north.Value.xMax) };
                Edge(parent, floor, floor.yMax, openings);
            }
        }

        /// <summary>A rail across a floor's edge at <paramref name="z"/>, leaving the given x ranges open.</summary>
        public static void Edge(Transform parent, Rect floor, float z, IEnumerable<Vector2> openings)
        {
            var gaps = new List<Vector2>();
            if (openings != null)
            {
                foreach (Vector2 opening in openings)
                {
                    gaps.Add(new Vector2(Mathf.Max(floor.xMin, opening.x), Mathf.Min(floor.xMax, opening.y)));
                }
            }

            gaps.Sort((a, b) => a.x.CompareTo(b.x));
            Vector3 inside = new Vector3(floor.center.x, 0f, floor.center.y);
            float x = floor.xMin;
            foreach (Vector2 gap in gaps)
            {
                if (gap.x > x + 0.01f)
                {
                    Rail(parent, new Vector3(x, 0f, z), new Vector3(gap.x, 0f, z), inside, "Rail Shoulder", flush: true);
                }

                x = Mathf.Max(x, gap.y);
            }

            if (floor.xMax > x + 0.01f)
            {
                Rail(parent, new Vector3(x, 0f, z), new Vector3(floor.xMax, 0f, z), inside, "Rail Shoulder", flush: true);
            }
        }

        /// <summary>
        /// A straight deck from <paramref name="start"/> to <paramref name="end"/> (centre line), <paramref name="widthAlongX"/>
        /// wide measured along X, with rails on both sides. Its ends overlap the floors it joins.
        /// </summary>
        public static void Deck(Transform parent, string name, Vector3 start, Vector3 end, float widthAlongX)
        {
            Vector3 along = end - start;
            along.y = 0f;
            float length = along.magnitude;
            Vector3 direction = along / length;
            float slant = Mathf.Abs(direction.z);
            float width = widthAlongX * slant;
            Vector3 middle = (start + end) * 0.5f;
            Box(parent, name + " Floor", middle + Vector3.down * (FloorThickness * 0.5f), new Vector3(width, FloorThickness, length + 2f),
                Quaternion.LookRotation(direction));
            Vector3 half = Vector3.right * (widthAlongX * 0.5f);
            Rail(parent, start - half, end - half, middle, name + " Rail West", flush: true);
            Rail(parent, start + half, end + half, middle, name + " Rail East", flush: true);
        }

        public static void ClearStatic(GameObject target)
        {
            GameObjectUtility.SetStaticEditorFlags(target, 0);
        }
    }
}
