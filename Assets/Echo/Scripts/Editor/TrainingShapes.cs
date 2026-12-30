using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// The few clean shapes from which the things of the training ground are put together: turned ones, boxes with broken edges, rings
    /// and half shells. Each is kept once as a mesh, and they wear plain painted colours.
    /// </summary>
    internal static class TrainingShapes
    {
        public const string Folder = "Assets/Echo/Art/Environments/TrainingCourse";

        static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
        {
            ["wood"] = "9A6B43",
            ["oak"] = "6B4630",
            ["straw"] = "DDB866",
            ["stone"] = "B9AFA2",
            ["slate"] = "6F7C93",
            ["bronze"] = "C98F45",
            ["cream"] = "F3E4C6",
            ["ochre"] = "C8573A",
            ["sky"] = "5FA8DA",
            ["violet"] = "8E68C9",
            ["gold"] = "E6B34A",
            ["orange"] = "EC8A3A",
            ["leaf"] = "7DA85A",
        };

        /// <summary>One of the plain colours.</summary>
        public static Material Paint(string color)
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            Material material = MillToSaltcoastBuilder.PaintedMaterial($"TC_{color}", outlined: true, Folder);
            material.SetFloat("_UseShade", 0f);
            ColorUtility.TryParseHtmlString("#" + Colors[color], out Color plain);
            material.SetColor("_Albedo", plain);
            return material;
        }

        public static Color ColorOf(string color)
        {
            ColorUtility.TryParseHtmlString("#" + Colors[color], out Color plain);
            return plain;
        }

        /// <summary>Puts a shape there, seen from its parent.</summary>
        public static GameObject Part(Transform parent, string name, Mesh mesh, Material material, Vector3 at, Vector3 turn = default, float scale = 1f)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = at;
            part.transform.localRotation = Quaternion.Euler(turn);
            part.transform.localScale = Vector3.one * scale;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        /// <summary>The same as something that shines: it throws no shadow and takes none.</summary>
        public static Renderer Light(Transform parent, string name, Mesh mesh, Material light, Vector3 at, Vector3 turn = default, float scale = 1f)
        {
            var renderer = Part(parent, name, mesh, light, at, turn, scale).GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        // ---- The shapes --------------------------------------------------------------------------------------------------

        /// <summary>Turned on a lathe: an outline from the bottom up, x its distance from the axis and y its height (m). Its edges stay sharp.</summary>
        public static Mesh Turned(string name, int sides, params Vector2[] outline)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var faces = new List<int>();
            for (int step = 0; step + 1 < outline.Length; step++)
            {
                Vector2 low = outline[step], high = outline[step + 1], way = (high - low).normalized;
                int first = points.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / sides;
                    var away = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                    points.Add(away * low.x + Vector3.up * low.y);
                    points.Add(away * high.x + Vector3.up * high.y);
                    Vector3 normal = away * way.y - Vector3.up * way.x;
                    normals.Add(normal);
                    normals.Add(normal);
                }

                for (int i = 0; i < sides; i++)
                {
                    int at = first + i * 2;
                    faces.AddRange(new[] { at, at + 2, at + 1, at + 2, at + 3, at + 1 });
                }
            }

            return Keep(name, points, normals, faces);
        }

        public static Mesh Post(string name, float radius, float height) => Turned(name, 10,
            new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius * 0.9f, height - radius * 0.5f), new Vector2(radius * 0.55f, height), new Vector2(0f, height));

        public static Mesh Disc(string name, float radius, float height, int sides = 20) => Turned(name, sides,
            new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius, height * 0.6f), new Vector2(radius - height * 0.4f, height), new Vector2(0f, height));

        /// <summary>A box round its middle, its edges broken.</summary>
        public static Mesh Block(string name, Vector3 size, float edge = 0.05f)
        {
            Vector3 half = size * 0.5f;
            edge = Mathf.Min(edge, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.8f);
            Vector3 inner = half - Vector3.one * edge;
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var faces = new List<int>();
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };

            void Face(Vector3 normal, params Vector3[] corners)
            {
                // Whichever way round they come, it looks outwards.
                if (Vector3.Dot(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]), normal) < 0f)
                {
                    System.Array.Reverse(corners);
                }

                int first = points.Count;
                foreach (Vector3 corner in corners)
                {
                    points.Add(corner);
                    normals.Add(normal.normalized);
                }

                for (int i = 2; i < corners.Length; i++)
                {
                    faces.AddRange(new[] { first, first + i - 1, first + i });
                }
            }

            Vector3 On(int main, Vector3 signs) => Vector3.Scale(signs, inner) + axes[main] * (signs[main] * edge);

            for (int a = 0; a < 3; a++)
            {
                int b = (a + 1) % 3, c = (a + 2) % 3;
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 Corner(int u, int v)
                    {
                        Vector3 signs = Vector3.zero;
                        signs[a] = s;
                        signs[b] = u;
                        signs[c] = v;
                        return signs;
                    }

                    Face(axes[a] * s, On(a, Corner(-1, -1)), On(a, Corner(1, -1)), On(a, Corner(1, 1)), On(a, Corner(-1, 1)));

                    // The broken edge between this side and the next one round.
                    foreach (int t in new[] { -1, 1 })
                    {
                        Vector3 one = Corner(t, -1), other = Corner(t, 1);
                        Face(axes[a] * s + axes[b] * t, On(a, one), On(a, other), On(b, other), On(b, one));
                    }
                }
            }

            for (int i = 0; i < 8; i++)
            {
                var signs = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                Face(signs, On(0, signs), On(1, signs), On(2, signs));
            }

            return Keep(name, points, normals, faces);
        }

        /// <summary>A ring lying flat round its middle.</summary>
        public static Mesh Band(string name, float radius, float thick, int sides = 22, int round = 7)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var faces = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                var outward = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                for (int k = 0; k <= round; k++)
                {
                    float turn = k * Mathf.PI * 2f / round;
                    Vector3 normal = outward * Mathf.Cos(turn) + Vector3.up * Mathf.Sin(turn);
                    points.Add(outward * radius + normal * thick);
                    normals.Add(normal);
                }
            }

            for (int i = 0; i < sides; i++)
            {
                for (int k = 0; k < round; k++)
                {
                    int at = i * (round + 1) + k, next = at + round + 1;
                    faces.AddRange(new[] { at, next, at + 1, next, next + 1, at + 1 });
                }
            }

            return Keep(name, points, normals, faces);
        }

        /// <summary>
        /// Half of a dome with a thick wall, on the side of the negative x. Its origin is at its foot, furthest from the other half: there
        /// it turns open.
        /// </summary>
        public static Mesh HalfShell(string name, float radius, float thick, int around = 12, int up = 7)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var faces = new List<int>();
            Vector3 hinge = Vector3.left * radius;

            Vector3 Way(int i, int k)
            {
                float angle = Mathf.PI + i * Mathf.PI / around, high = k * Mathf.PI * 0.5f / up;
                return new Vector3(Mathf.Sin(angle) * Mathf.Cos(high), Mathf.Sin(high), Mathf.Cos(angle) * Mathf.Cos(high));
            }

            foreach (bool outside in new[] { true, false })
            {
                int first = points.Count;
                for (int i = 0; i <= around; i++)
                {
                    for (int k = 0; k <= up; k++)
                    {
                        Vector3 way = Way(i, k);
                        points.Add(way * (outside ? radius : radius - thick) - hinge);
                        normals.Add(outside ? way : -way);
                    }
                }

                for (int i = 0; i < around; i++)
                {
                    for (int k = 0; k < up; k++)
                    {
                        int at = first + i * (up + 1) + k, next = at + up + 1;
                        faces.AddRange(outside ? new[] { at, next, at + 1, next, next + 1, at + 1 } : new[] { at, at + 1, next, next, at + 1, next + 1 });
                    }
                }
            }

            // The wall's own thickness, where the two halves meet.
            foreach (int i in new[] { 0, around })
            {
                for (int k = 0; k < up; k++)
                {
                    int first = points.Count;
                    foreach ((int level, float far) in new[] { (k, radius), (k + 1, radius), (k + 1, radius - thick), (k, radius - thick) })
                    {
                        points.Add(Way(i, level) * far - hinge);
                        normals.Add(Vector3.right);
                    }

                    faces.AddRange(i == 0 ? new[] { first, first + 1, first + 2, first, first + 2, first + 3 } : new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
                }
            }

            return Keep(name, points, normals, faces);
        }

        /// <summary>The same mesh again on every build, so that scenes keep pointing at it.</summary>
        static Mesh Keep(string name, List<Vector3> points, List<Vector3> normals, List<int> faces)
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            string path = $"{Folder}/TC_{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made)
            {
                mesh = new Mesh();
            }

            mesh.name = $"TC_{name}";
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
            if (made)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }

            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
