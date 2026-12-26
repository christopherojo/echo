using System;
using System.Collections.Generic;
using System.IO;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// What ties Ashforge's works together, for all to see: the water pipe from the quay's main to the valves at the slag, the
    /// chain from the smithy's counterweight to the drive, and the lamps along the drive's own chain down to the hoist.
    /// </summary>
    static class AshforgeLinesBuilder
    {
        const string Folder = AshforgeSceneBuilder.Folder;
        const float PipeRadius = 0.15f, ChainRadius = 0.06f;

        static readonly Color Iron = new Color(0.27f, 0.22f, 0.24f), Rope = new Color(0.74f, 0.64f, 0.46f), Wood = new Color(0.3f, 0.19f, 0.15f), Brass = new Color(0.72f, 0.5f, 0.2f);
        static readonly Color Water = new Color(0.45f, 1.5f, 2.3f), Fire = new Color(2.3f, 1.2f, 0.42f), Pale = new Color(1.9f, 1.7f, 1.3f);

        // On the ground of Art/Blender/Claude/AshforgeLand (x, z): up the quay's ramp at the foot of its east wall, round the
        // south of the exchange and down the lane to the first valve.
        static readonly Vector2 Exchange = new Vector2(0f, 42f);
        static readonly Vector2[] Ramp = { new Vector2(-16.6f, 15.6f), new Vector2(-15.2f, 16.6f), new Vector2(-14.45f, 23.3f), new Vector2(-10.7f, 29.2f), new Vector2(-6.1f, 34.5f) };
        static readonly Vector2[] Lane = { new Vector2(9.4f, 46.3f), new Vector2(13.8f, 47.85f), new Vector2(19f, 48.15f), new Vector2(21.7f, 48.2f) };
        const float RoundRadius = 10.35f, RoundFrom = -121f, RoundTo = 24f;

        /// <summary>The posts that carry the drive's chain, as they are drawn; the last stands beside the hoist's foot.</summary>
        static readonly Vector3[] Posts = { new Vector3(2.6f, 8.4f, 53.1f), new Vector3(-9.6f, 8.6f, 53.2f), new Vector3(-19.8f, 8.2f, 51.4f) };

        /// <summary>A post behind the smithy's wheel, and one on the roof over the drive.</summary>
        static readonly Vector3 SmithyPost = new Vector3(20.4f, 7.4f, 83.3f), RoofPost = new Vector3(7.2f, 9.6f, 53.6f);
        const float SmithyHigh = 4.6f, RoofHigh = 1.4f;

        /// <summary>The water pipe, with a sight glass every few steps that lights up as the water comes.</summary>
        internal static LampRun Pipe(Transform parent, Func<float, float, Vector3> land)
        {
            var corners = new List<Vector2>(Ramp);
            for (float angle = RoundFrom; angle <= RoundTo; angle += 7f)
            {
                corners.Add(Exchange + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * RoundRadius);
            }

            corners.AddRange(Lane);
            var way = new List<Vector3>();
            for (int i = 0; i < corners.Count; i++)
            {
                int steps = i == 0 ? 1 : Mathf.Max(1, Mathf.RoundToInt((corners[i] - corners[i - 1]).magnitude));
                for (int step = 1; step <= steps; step++)
                {
                    Vector2 at = i == 0 ? corners[0] : Vector2.Lerp(corners[i - 1], corners[i], (float)step / steps);
                    way.Add(land(at.x, at.y) + Vector3.up * PipeRadius * 0.7f);
                }
            }

            GameObject root = Child("Water Pipe", parent, Vector3.zero);
            Show(Child("Pipe", root.transform, Vector3.zero), Tube("AF_WaterPipe", way, PipeRadius, Iron), Painted());
            return Run(root, Lamps(root.transform, way, 2.4f, Vector3.up * 0.06f, new Vector3(0.44f, 0.4f, 0.44f)), Water, 20f);
        }

        /// <summary>From the smithy's counterweight over the roofs to the drive.</summary>
        internal static LampRun SmithyChain(Transform parent)
        {
            GameObject root = Child("Smithy Chain", parent, Vector3.zero);
            Post(root.transform, SmithyPost, SmithyHigh, 0.24f).gameObject.AddComponent<BoxCollider>();
            Post(root.transform, RoofPost, RoofHigh, 0.2f);
            Vector3 from = SmithyPost + Vector3.up * SmithyHigh, over = RoofPost + Vector3.up * RoofHigh;
            List<Vector3> rope = Hung(from, over, 0.9f);
            rope.AddRange(Hung(over, Posts[0], 0.1f));
            Show(Child("Rope", root.transform, Vector3.zero), Tube("AF_SmithyRope", rope, ChainRadius, Rope), Painted());

            // The wheel's own end of it.
            var down = new List<Vector3> { from, new Vector3(from.x, SmithyPost.y + 1.2f, from.z - 0.9f) };
            Show(Child("Wheel Rope", root.transform, Vector3.zero), Tube("AF_WheelRope", down, ChainRadius, Rope), Painted());
            down.Reverse();
            List<Renderer> lamps = Lamps(root.transform, down, 1.2f, Vector3.zero, Vector3.one * 0.24f);
            lamps.AddRange(Lamps(root.transform, rope, 2.2f, Vector3.down * 0.3f, new Vector3(0.28f, 0.36f, 0.28f)));
            return Run(root, lamps, Pale, 14f);
        }

        /// <summary>Along the chain from the drive to the hoist's foot, down to the lamps beside its mouth, and the sled's own four.</summary>
        internal static LampRun DriveChain(Transform parent, Transform sled, Vector2 half, IReadOnlyList<Renderer> mouth)
        {
            GameObject root = Child("Drive Lamps", parent, Vector3.zero);
            List<Vector3> way = Hung(Posts[0] + Vector3.down * 0.42f, Posts[1] + Vector3.down * 0.42f, 0.3f);
            way.AddRange(Hung(Posts[1] + Vector3.down * 0.42f, Posts[2] + Vector3.down * 0.42f, 0.3f));
            List<Renderer> lamps = Lamps(root.transform, way, 2f, Vector3.down * 0.3f, new Vector3(0.32f, 0.42f, 0.32f));
            lamps.AddRange(mouth);
            foreach (Vector2 corner in new[] { new Vector2(1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f), new Vector2(-1f, 1f) })
            {
                lamps.Add(Lamp(sled, sled.position + new Vector3(corner.x * (half.x - 0.3f), 0.3f, corner.y * (half.y - 0.3f)), new Vector3(0.34f, 0.5f, 0.34f)));
            }

            return Run(root, lamps, Fire, 12f);
        }

        /// <summary>The counterweight on its pulley at the last post. Returns the weight and its chain, one metre long.</summary>
        internal static (Transform weight, Transform chain) Counterweight(Transform parent)
        {
            Vector3 pulley = Posts[2] + new Vector3(1.15f, 0.1f, 0.1f);
            GameObject root = Child("Counterweight Tackle", parent, Vector3.zero);
            Box(root.transform, "Arm", (Posts[2] + pulley) / 2f + Vector3.up * 0.12f, new Vector3(1.7f, 0.18f, 0.2f), Block("AF_Wood", Wood));
            Box(root.transform, "Pulley", pulley, new Vector3(0.42f, 0.42f, 0.24f), Block("AF_Brass", Brass));
            GameObject chain = Child("Weight Chain", root.transform, pulley);
            Box(chain.transform, "Chain", pulley + Vector3.down * 0.5f, new Vector3(0.12f, 1f, 0.12f), Block("AF_Iron", Iron));
            GameObject weight = Child("Weight", root.transform, pulley + Vector3.down * 1.4f);
            Box(weight.transform, "Iron", weight.transform.position + Vector3.down * 0.7f, new Vector3(1.05f, 1.3f, 1.05f), Block("AF_Iron", Iron));
            Box(weight.transform, "Band", weight.transform.position + Vector3.down * 0.45f, new Vector3(1.15f, 0.22f, 1.15f), Block("AF_Brass", Brass));
            Box(weight.transform, "Eye", weight.transform.position, new Vector3(0.3f, 0.3f, 0.3f), Block("AF_Brass", Brass));
            return (weight.transform, chain.transform);
        }

        internal static void Drive(HandWheel wheel, LampRun run)
        {
            var serialized = new SerializedObject(wheel);
            serialized.FindProperty("_run").objectReferenceValue = run;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Renderer Post(Transform parent, Vector3 foot, float high, float wide)
        {
            Box(parent, "Post Pulley", foot + Vector3.up * high, new Vector3(0.6f, 0.6f, 0.4f), Block("AF_Brass", Brass));
            return Box(parent, "Chain Post", foot + Vector3.up * (high / 2f), new Vector3(wide, high + 0.3f, wide), Block("AF_Wood", Wood));
        }

        /// <summary>A rope between two places, hanging through in the middle.</summary>
        static List<Vector3> Hung(Vector3 from, Vector3 to, float sag)
        {
            var points = new List<Vector3>();
            int steps = Mathf.Max(4, Mathf.RoundToInt((to - from).magnitude / 1.5f));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                points.Add(Vector3.Lerp(from, to, t) + Vector3.down * (4f * t * (1f - t) * sag));
            }

            return points;
        }

        static LampRun Run(GameObject root, IReadOnlyList<Renderer> lamps, Color color, float speed)
        {
            var run = root.AddComponent<LampRun>();
            var serialized = new SerializedObject(run);
            Fill(serialized.FindProperty("_lamps"), lamps.Count, (item, i) => item.objectReferenceValue = lamps[i]);
            serialized.FindProperty("_color").colorValue = color;
            serialized.FindProperty("_speed").floatValue = speed;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return run;
        }

        /// <summary>One lamp every so many metres of the way.</summary>
        static List<Renderer> Lamps(Transform parent, IReadOnlyList<Vector3> way, float apart, Vector3 off, Vector3 size)
        {
            var lamps = new List<Renderer>();
            float next = apart / 2f;
            for (int i = 1; i < way.Count; i++)
            {
                float length = Vector3.Distance(way[i - 1], way[i]);
                for (; next <= length; next += apart)
                {
                    lamps.Add(Lamp(parent, Vector3.Lerp(way[i - 1], way[i], next / length) + off, size));
                }

                next -= length;
            }

            return lamps;
        }

        static Renderer Lamp(Transform parent, Vector3 at, Vector3 size) =>
            Box(parent, "Lamp", at, size, Block("AF_LampGlass", Color.white), AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/AF_light.mat"));

        static Material Painted() => AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/AF_painted.mat");

        static Renderer Box(Transform parent, string name, Vector3 at, Vector3 size, Mesh mesh, Material material = null)
        {
            GameObject box = Child(name, parent, at);
            box.transform.localScale = size;
            return Show(box, mesh, material != null ? material : Painted());
        }

        static Renderer Show(GameObject one, Mesh mesh, Material material)
        {
            one.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = one.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>A cube in one colour. Each is written once and then shared.</summary>
        static Mesh Block(string name, Color color)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{Folder}/{name}Block.asset");
            return mesh != null ? mesh : CreateVertexColoredBox($"{name}Block", color, $"{Folder}/{name}Block.asset");
        }

        /// <summary>A tube along these points, open at both ends.</summary>
        static Mesh Tube(string name, IReadOnlyList<Vector3> way, float radius, Color color)
        {
            const int sides = 8;
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (int i = 0; i < way.Count; i++)
            {
                Vector3 along = (way[Mathf.Min(i + 1, way.Count - 1)] - way[Mathf.Max(i - 1, 0)]).normalized;
                Quaternion turn = Quaternion.LookRotation(along, Mathf.Abs(along.y) > 0.95f ? Vector3.forward : Vector3.up);
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * Mathf.PI * 2f / sides;
                    Vector3 out_ = turn * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    points.Add(way[i] + out_ * radius);
                    normals.Add(out_);
                    colors.Add(color);
                    if (i > 0)
                    {
                        int here = i * sides + side, next = i * sides + (side + 1) % sides;
                        triangles.AddRange(new[] { here - sides, next - sides, here, here, next - sides, next });
                    }
                }
            }

            string path = $"{Folder}/{name}.asset";
            if (File.Exists(path))
            {
                AssetDatabase.DeleteAsset(path);
            }

            var mesh = new Mesh { name = name, vertices = points.ToArray(), normals = normals.ToArray(), colors = colors.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
