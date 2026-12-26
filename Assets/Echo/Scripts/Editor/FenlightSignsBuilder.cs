using System.Collections.Generic;
using System.Linq;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// What says in Fenlight, without a word, how its works hang together: strings of small lamps from beacon to beacon, to the footbridge and
    /// to the wheels (<see cref="WayLights"/>), the ropes that hold the bridge up, and posts in the water that show how high it stands and
    /// how high it can.
    /// </summary>
    static class FenlightSignsBuilder
    {
        const string Folder = FenlightSceneBuilder.Folder;
        const float Apart = 3f, LampHigh = 0.34f;

        static readonly Color Wood = new Color(0.23f, 0.17f, 0.24f), Brass = new Color(0.78f, 0.55f, 0.2f), Weed = new Color(0.3f, 0.38f, 0.24f), Rope = new Color(0.72f, 0.62f, 0.46f);
        static readonly Color Fire = new Color(2.3f, 1.25f, 0.42f);

        // The middle of each way, from Art/Blender/Claude/FenlightLand/land.py (x, z), and how far beside it the lamps stand (m).
        static readonly Vector2[] Yard =
        {
            new Vector2(-38f, 49.6f), new Vector2(-37f, 52.4f), new Vector2(-37.4f, 57f), new Vector2(-36f, 62f), new Vector2(-32.6f, 66.6f), new Vector2(-25f, 70f), new Vector2(-16f, 69.4f), new Vector2(-8f, 64f),
            new Vector2(0f, 63f), new Vector2(6f, 68f), new Vector2(8f, 74f), new Vector2(9.4f, 79f), new Vector2(11.4f, 85f), new Vector2(12.6f, 88f), new Vector2(13.4f, 94.6f),
        };
        static readonly Vector2[] Foot = { new Vector2(15.4f, 94.6f), new Vector2(18f, 86.6f), new Vector2(21.4f, 81f), new Vector2(25f, 74f) };
        static readonly Vector2[] West = { new Vector2(11.6f, 97.4f), new Vector2(6f, 97f), new Vector2(0f, 99.6f), new Vector2(-6.4f, 100.4f) };
        static readonly Vector2[] East = { new Vector2(16.6f, 96f), new Vector2(22f, 95.4f), new Vector2(28f, 97.6f), new Vector2(34.4f, 98f) };
        const float Aside = 1.75f;

        /// <summary>The water from low to high (Lagoon), and how far down the posts reach (m).</summary>
        const float Low = -2.38f, High = 0.1f, Deep = -5.2f;

        /// <param name="leaf">What turns of the footbridge: it lies along its own -z.</param>
        /// <param name="hinge">Its holder, which never turns.</param>
        internal static void Build(PlayerJoinManager joinManager, LanternTown town, Lagoon lagoon, FireSpot[] beacons, Transform hinge, Transform leaf)
        {
            Transform root = new GameObject("Signs").transform;
            LampRun toSluice = Run(root, "To the Sluice", Yard), toBridge = Run(root, "To the Bridge", Foot, Hold(root, hinge, leaf));
            var toWheels = new Object[] { Run(root, "To the West Wheel", West), Run(root, "To the East Wheel", East) };
            FenlightSceneBuilder.Set(root.gameObject.AddComponent<WayLights>(), ("_joinManager", joinManager), ("_town", town), ("_yard", beacons[0]), ("_sluice", beacons[1]),
                ("_toSluice", toSluice), ("_toBridge", toBridge), ("_toWheels", toWheels), ("_before", hinge.position + hinge.forward * 2.2f));

            Vector3 beside = hinge.position + hinge.right * 3.7f + hinge.forward * 0.4f;
            foreach (Vector3 place in new[] { new Vector3(-11.6f, 0f, 96.8f), new Vector3(38.6f, 0f, 94.6f), new Vector3(beside.x, 0f, beside.z) })
            {
                Gauge(root, place, lagoon);
            }
        }

        /// <summary>Two posts beyond the gap, and from each a rope to the free end of the leaf that stands up on this side of it.</summary>
        /// <returns>A lamp on each post: there the string ends.</returns>
        static List<Renderer> Hold(Transform root, Transform hinge, Transform leaf)
        {
            const float beyond = 5.6f, wide = 2.85f, high = 2.9f;
            var lamps = new List<Renderer>();
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 foot = hinge.position + hinge.rotation * new Vector3(side * wide, 0f, -beyond);
                Beam(root, "Bridge Post", new Vector3(foot.x, Deep, foot.z), hinge.position.y + high - Deep, 0.3f);
                Transform top = Child("Rope Top", root, foot + Vector3.up * high).transform;
                Box(root, "Pulley", top.position, new Vector3(0.5f, 0.44f, 0.5f), Brass);
                Transform tip = Child("Rope End", leaf, leaf.TransformPoint(new Vector3(side * 2.2f, 0.08f, -4.6f))).transform;
                var rope = Box(root, "Rope", top.position, new Vector3(0.09f, 0.09f, 1f), Rope, along: true).gameObject.AddComponent<StretchedRope>();
                FenlightSceneBuilder.Set(rope, ("_from", top), ("_to", tip));
                rope.Stretch();
                lamps.Add(Lamp(root, top.position + Vector3.up * 0.42f, 0.34f));
            }

            return lamps;
        }

        /// <summary>
        /// A post in the water. A band of brass says how high it can stand, one of weed how low it lay, and a ring of brass swims on it.
        /// </summary>
        static void Gauge(Transform root, Vector3 at, Lagoon lagoon)
        {
            Beam(root, "Water Post", new Vector3(at.x, Deep, at.z), 1.7f - Deep, 0.36f);
            Box(root, "Cap", new Vector3(at.x, 1.76f, at.z), new Vector3(0.6f, 0.16f, 0.6f), Brass);
            Box(root, "Weed", new Vector3(at.x, (Low + High) / 2f - 0.6f, at.z), new Vector3(0.41f, 1.3f, 0.41f), Weed);
            Lamp(root, new Vector3(at.x, High + 0.3f, at.z), new Vector3(0.44f, 0.1f, 0.44f));

            // Up and down with the water, as the lilies do.
            Transform swims = Box(root, "Water Ring", new Vector3(at.x, Low, at.z), new Vector3(0.95f, 0.26f, 0.95f), Brass);
            var serialized = new SerializedObject(lagoon);
            SerializedProperty afloat = serialized.FindProperty("_afloat");
            afloat.arraySize++;
            afloat.GetArrayElementAtIndex(afloat.arraySize - 1).objectReferenceValue = swims;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A lamp on a short stake every few steps, on one side of the way and then on the other.</summary>
        static LampRun Run(Transform root, string name, Vector2[] way, List<Renderer> last = null)
        {
            Transform holder = Child(name, root, Vector3.zero).transform;
            var lamps = new List<Renderer>();
            float next = Apart * 0.5f, side = 1f;
            for (int i = 1; i < way.Length; i++)
            {
                Vector2 along = way[i] - way[i - 1];
                for (; next <= along.magnitude; next += Apart)
                {
                    Vector2 middle = way[i - 1] + along.normalized * next, off = new Vector2(along.y, -along.x).normalized * (side * Aside);
                    Vector3 foot = Beside(middle, off);
                    Box(holder, "Stake", foot + Vector3.up * (LampHigh * 0.5f - 0.1f), new Vector3(0.09f, LampHigh + 0.2f, 0.09f), Wood);
                    lamps.Add(Lamp(holder, foot + Vector3.up * (LampHigh + 0.12f), 0.24f));
                    side = -side;
                }

                next -= along.magnitude;
            }

            lamps.AddRange(last ?? new List<Renderer>());
            var run = holder.gameObject.AddComponent<LampRun>();
            FenlightSceneBuilder.Set(run, ("_lamps", lamps.Cast<Object>().ToArray()), ("_color", Fire), ("_speed", 11f));
            return run;
        }

        /// <summary>Beside the way, but no further than the ground goes there.</summary>
        static Vector3 Beside(Vector2 middle, Vector2 off)
        {
            Vector3 on = FenlightSceneBuilder.Land(middle.x, middle.y);
            for (float share = 1f; share > 0.2f; share -= 0.2f)
            {
                Vector2 at = middle + off * share;
                Vector3 foot = FenlightSceneBuilder.Land(at.x, at.y);
                if (Mathf.Abs(foot.y - on.y) < 0.35f)
                {
                    return foot;
                }
            }

            return on;
        }

        static Renderer Lamp(Transform parent, Vector3 at, float size) => Lamp(parent, at, new Vector3(size, size * 1.25f, size));

        static Renderer Lamp(Transform parent, Vector3 at, Vector3 size)
        {
            Material light = Unshaded("FL_sign", new Color(1.5f, 1f, 0.45f), Folder);
            light.SetFloat("_Gloom", 0f);
            EditorUtility.SetDirty(light);
            Renderer lamp = Box(parent, "Lamp", at, size, Color.white).GetComponent<Renderer>();
            lamp.sharedMaterial = light;
            return lamp;
        }

        static void Beam(Transform parent, string name, Vector3 foot, float tall, float wide) => Box(parent, name, foot + Vector3.up * (tall * 0.5f), new Vector3(wide, tall, wide), Wood);

        /// <param name="along">It reaches from its place along its z, instead of standing round it.</param>
        static Transform Box(Transform parent, string name, Vector3 at, Vector3 size, Color color, bool along = false)
        {
            GameObject box = Child(name, parent, at);
            box.transform.localScale = size;
            box.AddComponent<MeshFilter>().sharedMesh = Block(color, along);
            var renderer = box.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/FL_painted.mat");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return box.transform;
        }

        /// <summary>A cube in one colour. Each is written once and then shared.</summary>
        static Mesh Block(Color color, bool along)
        {
            string name = $"FL_Block_{ColorUtility.ToHtmlStringRGB(color)}{(along ? "_Along" : "")}", path = $"{Folder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
            {
                return mesh;
            }

            mesh = CreateVertexColoredBox(name, color, path);
            if (along)
            {
                // A rope is a metre of it from its place on, as thick as it is drawn: the rest is its scale.
                mesh.vertices = mesh.vertices.Select(one => new Vector3(one.x * 0.09f, one.y * 0.09f, one.z + 0.5f)).ToArray();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }

            return mesh;
        }
    }
}
