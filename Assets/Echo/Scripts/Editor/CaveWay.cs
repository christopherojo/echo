using System.Collections.Generic;
using System.Linq;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// A way out of a stage that runs into the dark: cuts the land open behind a gate, puts a rough stone passage in the hole
    /// and heaps rock over whatever of it would stand in the open. All ways run north (+Z).
    /// </summary>
    static class CaveWay
    {
        const int Around = 11;
        const float Step = 1.5f;

        /// <summary>The light of the mouth is gone this far in (m).</summary>
        const float Dusk = 6.5f;

        /// <summary>Someone is on the way out from here on (m from the mouth): out of the light, not yet at the end.</summary>
        const float LeaveFrom = 3.4f;

        /// <summary>The footprint in which a stage is left, for <see cref="StageExit"/>.</summary>
        internal static Rect Leave(Vector3 mouth, float width, float length)
        {
            return Rect.MinMaxRect(mouth.x - width * 0.5f - 0.4f, mouth.z + LeaveFrom, mouth.x + width * 0.5f + 0.4f, mouth.z + length);
        }

        /// <summary>They walk on into the dark by themselves while the picture fades slowly.</summary>
        internal static void WalkOn(StageExit exit)
        {
            var serialized = new SerializedObject(exit);
            serialized.FindProperty("_onward").vector2Value = new Vector2(0f, 0.55f);
            serialized.FindProperty("_fade").floatValue = 1.3f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <param name="land">The stage's land: whatever of it stands in the passage is cut away, seen and solid parts alike.</param>
        /// <param name="mouth">Middle of the opening, on the ground.</param>
        /// <param name="rock">The land's own painted material, for the rock over the passage; null where a building hides it.</param>
        internal static void Build(Transform land, string name, Vector3 mouth, float width, float height, float length, Material rock, string folder)
        {
            Color stone = StoneNear(land, mouth);
            Cut(land, new Bounds(mouth + new Vector3(0f, height * 0.5f + 0.1f, length * 0.5f + 0.7f), new Vector3(width + 0.7f, height + 0.3f, length + 0.8f)), $"{folder}/{name}");

            // "Land" at the end of the name keeps the camera from fading it: one is meant to walk out of sight in there.
            var root = new GameObject($"{name} Land").transform;
            root.position = mouth;
            ArenaSceneBuilder.EnsureFolder(folder);
            string darkPath = $"{folder}/{name} Dark.mat";
            var dark = AssetDatabase.LoadAssetAtPath<Material>(darkPath);
            if (dark == null)
            {
                dark = new Material(Shader.Find("Echo/Cave"));
                AssetDatabase.CreateAsset(dark, darkPath);
            }

            var inside = new Facets();
            int rings = Mathf.CeilToInt(length / Step);
            Vector3[][] shape = Enumerable.Range(0, rings + 1).Select(i => Section(i, rings, width, height, length, 0f)).ToArray();
            for (int i = 0; i < rings; i++)
            {
                float near = Light(length * i / rings);
                float far = Light(length * (i + 1) / rings);
                for (int k = 0; k < Around; k++)
                {
                    float shade = 0.62f + 0.38f * Noise(i, k, 7);
                    inside.Quad(shape[i][k], shape[i][k + 1], shape[i + 1][k + 1], shape[i + 1][k], stone * (shade * near), stone * (shade * far));
                }

                // The floor: worn flags in two halves, a little lighter than the walls.
                Vector3 a = shape[i][0], b = shape[i][Around], c = shape[i + 1][Around], d = shape[i + 1][0];
                inside.Quad(b + Vector3.up * 0.01f, a + Vector3.up * 0.01f, d + Vector3.up * 0.01f, c + Vector3.up * 0.01f, stone * (1.05f * near), stone * (1.05f * far));
            }

            for (int k = 1; k < Around; k++)
            {
                inside.Triangle(shape[rings][0], shape[rings][k], shape[rings][k + 1], Color.black);
            }

            Part(root, "Passage", inside.Mesh($"{name} Passage", folder), dark, ShadowCastingMode.Off);
            Solid(root, "Floor", new Vector3(0f, -0.25f, length * 0.5f), new Vector3(width + 1.4f, 0.5f, length + 0.4f));
            Solid(root, "West Side", new Vector3(-width * 0.5f - 0.3f, height * 0.5f, length * 0.5f + 0.2f), new Vector3(0.6f, height, length));
            Solid(root, "East Side", new Vector3(width * 0.5f + 0.3f, height * 0.5f, length * 0.5f + 0.2f), new Vector3(0.6f, height, length));
            Solid(root, "End", new Vector3(0f, height * 0.5f, length + 0.2f), new Vector3(width + 1.2f, height, 0.4f));

            if (rock != null)
            {
                var over = new Facets();
                Vector3[][] shell = Enumerable.Range(0, rings + 2).Select(i => Section(i, rings, width, height, length, 1f)).ToArray();
                for (int i = 0; i <= rings; i++)
                {
                    for (int k = 0; k < Around; k++)
                    {
                        Color tint = stone * (0.82f + 0.36f * Noise(i, k, 21));
                        over.Quad(shell[i][k + 1], shell[i][k], shell[i + 1][k], shell[i + 1][k + 1], tint, tint);
                    }
                }

                // The face round the opening and the back.
                for (int k = 0; k < Around; k++)
                {
                    Color tint = stone * (0.8f + 0.3f * Noise(3, k, 33));
                    over.Quad(shape[0][k], shape[0][k + 1], shell[0][k + 1], shell[0][k], tint, tint);
                }

                Vector3[] back = shell[rings + 1];
                for (int k = 1; k < Around; k++)
                {
                    over.Triangle(back[0], back[k], back[k + 1], stone * 0.8f);
                }

                Part(root, "Rock Over It", over.Mesh($"{name} Rock", folder), rock, ShadowCastingMode.On);
            }
        }

        static float Light(float depth) => Mathf.Pow(1f - Mathf.SmoothStep(0f, 1f, depth / Dusk), 1.5f) * 0.85f;

        /// <summary>One ring of the passage, from the west foot over the top to the east foot; <paramref name="outer"/> 1 is the rock around it.</summary>
        static Vector3[] Section(int ring, int rings, float width, float height, float length, float outer)
        {
            var points = new Vector3[Around + 1];
            float z = Mathf.Min(ring, rings) * length / rings + (ring > rings ? 1.6f : 0f) + outer * (ring == 0 ? 0.55f : 0f);
            for (int k = 0; k <= Around; k++)
            {
                float turn = Mathf.PI * k / Around;
                float rough = ring == 0 && outer == 0f ? 0f : Noise(ring, k, outer > 0f ? 11 : 5);
                float grow = outer > 0f ? 0.9f + rough * 1.5f + Mathf.Min(ring, 3) * 0.25f : rough * 0.4f;
                // Upright sides, a round top.
                float x = -Mathf.Sign(Mathf.Cos(turn)) * Mathf.Pow(Mathf.Abs(Mathf.Cos(turn)), 0.55f) * (width * 0.5f + grow);
                float y = Mathf.Pow(Mathf.Sin(turn), 0.75f) * (height + grow);
                bool foot = k == 0 || k == Around;
                points[k] = new Vector3(x, foot ? -outer * 3f : y, z + (foot ? 0f : (Noise(ring, k, 3) - 0.5f) * (ring == 0 ? 0f : 0.5f)));
            }

            return points;
        }

        static float Noise(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + c * 2147483629);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        /// <summary>The colour of the steep ground near the mouth, so that the passage belongs to its hill.</summary>
        static Color StoneNear(Transform land, Vector3 mouth)
        {
            var sum = Color.black;
            int count = 0;
            foreach (MeshFilter part in land.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = part.sharedMesh;
                var renderer = part.GetComponent<Renderer>();
                if (mesh == null || renderer == null || !renderer.bounds.Intersects(new Bounds(mouth + Vector3.forward * 4f, Vector3.one * 18f)))
                {
                    continue;
                }

                Color[] colors = mesh.colors;
                Vector3[] points = mesh.vertices;
                Vector3[] normals = mesh.normals;
                if (colors.Length != points.Length || normals.Length != points.Length)
                {
                    continue;
                }

                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 at = part.transform.TransformPoint(points[i]);
                    if (at.y > mouth.y + 0.6f && (at - mouth).sqrMagnitude < 90f && Mathf.Abs(part.transform.TransformDirection(normals[i]).y) < 0.45f)
                    {
                        sum += colors[i];
                        count++;
                    }
                }
            }

            Color mean = count > 0 ? sum / count : new Color(0.22f, 0.2f, 0.24f);
            mean.a = 1f;
            return mean;
        }

        // ---- Cutting ----------------------------------------------------------------------------------------------

        /// <summary>Takes everything inside a box out of the meshes under <paramref name="land"/>. Triangles that reach in are cut at its sides.</summary>
        static void Cut(Transform land, Bounds box, string path)
        {
            var done = new Dictionary<Mesh, Dictionary<Matrix4x4, Mesh>>();
            int number = 0;
            Mesh Trimmed(Mesh mesh, Matrix4x4 place)
            {
                if (!done.TryGetValue(mesh, out Dictionary<Matrix4x4, Mesh> places))
                {
                    done[mesh] = places = new Dictionary<Matrix4x4, Mesh>();
                }

                if (!places.TryGetValue(place, out Mesh cut))
                {
                    cut = Without(mesh, place, box);
                    if (cut != mesh && cut.vertexCount > 0)
                    {
                        cut.name = $"{mesh.name} Open";
                        string asset = $"{path} Open {++number:00}.asset";
                        AssetDatabase.DeleteAsset(asset);
                        AssetDatabase.CreateAsset(cut, asset);
                    }

                    places[place] = cut;
                }

                return cut;
            }

            foreach (MeshFilter part in land.GetComponentsInChildren<MeshFilter>(true))
            {
                if (part.sharedMesh != null && part.TryGetComponent(out Renderer renderer) && renderer.bounds.Intersects(box))
                {
                    Mesh cut = Trimmed(part.sharedMesh, part.transform.localToWorldMatrix);
                    renderer.enabled &= cut.vertexCount > 0;
                    part.sharedMesh = cut.vertexCount > 0 ? cut : part.sharedMesh;
                }
            }

            foreach (Collider part in land.GetComponentsInChildren<Collider>(true))
            {
                if (!part.bounds.Intersects(box))
                {
                    continue;
                }

                if (part is MeshCollider body && body.sharedMesh != null && !body.convex)
                {
                    Mesh cut = Trimmed(body.sharedMesh, body.transform.localToWorldMatrix);
                    if (cut.vertexCount > 0)
                    {
                        body.sharedMesh = cut;
                    }
                    else
                    {
                        Object.DestroyImmediate(body);
                    }
                }
                else
                {
                    Debug.Log($"[Echo] {part.name} stood in a way out and is gone.");
                    Object.DestroyImmediate(part);
                }
            }
        }

        struct Corner
        {
            public Vector3 At;
            public Vector3 Normal;
            public Color Color;
            public Vector2 Uv;

            public static Corner Between(in Corner a, in Corner b, float t) => new Corner
            {
                At = Vector3.LerpUnclamped(a.At, b.At, t), Normal = Vector3.LerpUnclamped(a.Normal, b.Normal, t).normalized,
                Color = Color.LerpUnclamped(a.Color, b.Color, t), Uv = Vector2.LerpUnclamped(a.Uv, b.Uv, t),
            };
        }

        static Mesh Without(Mesh mesh, Matrix4x4 place, Bounds box)
        {
            Vector3[] points = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Color[] colors = mesh.colors;
            Vector2[] uvs = mesh.uv;
            Vector3[] world = System.Array.ConvertAll(points, p => place.MultiplyPoint3x4(p));
            Corner At(int i) => new Corner
            {
                At = points[i], Normal = normals.Length > 0 ? normals[i] : Vector3.up, Color = colors.Length > 0 ? colors[i] : Color.white,
                Uv = uvs.Length > 0 ? uvs[i] : Vector2.zero,
            };

            var corners = new List<Corner>();
            var parts = new List<int[]>();
            bool changed = false;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var kept = new List<int>();
                int[] old = mesh.GetTriangles(s);
                var moved = new Dictionary<int, int>();
                int Keep(int i)
                {
                    if (!moved.TryGetValue(i, out int at))
                    {
                        moved[i] = at = corners.Count;
                        corners.Add(At(i));
                    }

                    return at;
                }

                for (int i = 0; i < old.Length; i += 3)
                {
                    var around = new Bounds(world[old[i]], Vector3.zero);
                    around.Encapsulate(world[old[i + 1]]);
                    around.Encapsulate(world[old[i + 2]]);
                    if (!around.Intersects(box))
                    {
                        kept.Add(Keep(old[i]));
                        kept.Add(Keep(old[i + 1]));
                        kept.Add(Keep(old[i + 2]));
                        continue;
                    }

                    // Side by side: what lies outside one side of the box stays, the rest goes on to the next side.
                    var rest = new List<Corner> { At(old[i]), At(old[i + 1]), At(old[i + 2]) };
                    var outside = new List<List<Corner>>();
                    for (int side = 0; side < 6 && rest.Count > 2; side++)
                    {
                        int axis = side / 2;
                        float sign = side % 2 == 0 ? 1f : -1f;
                        float limit = sign > 0f ? box.max[axis] : box.min[axis];
                        Split(rest, c => sign * (place.MultiplyPoint3x4(c.At)[axis] - limit), out List<Corner> beyond, out rest);
                        if (beyond.Count > 2)
                        {
                            outside.Add(beyond);
                        }
                    }

                    if (rest.Count < 3)
                    {
                        kept.Add(Keep(old[i]));
                        kept.Add(Keep(old[i + 1]));
                        kept.Add(Keep(old[i + 2]));
                        continue;
                    }

                    changed = true;
                    foreach (List<Corner> piece in outside)
                    {
                        int first = corners.Count;
                        corners.AddRange(piece);
                        for (int k = 1; k < piece.Count - 1; k++)
                        {
                            kept.Add(first);
                            kept.Add(first + k);
                            kept.Add(first + k + 1);
                        }
                    }
                }

                parts.Add(kept.ToArray());
            }

            if (!changed)
            {
                return mesh;
            }

            var result = new Mesh { indexFormat = corners.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            if (parts.All(part => part.Length == 0))
            {
                return result;
            }

            result.vertices = corners.Select(c => c.At).ToArray();
            result.normals = corners.Select(c => c.Normal).ToArray();
            if (colors.Length > 0)
            {
                result.colors = corners.Select(c => c.Color).ToArray();
            }

            if (uvs.Length > 0)
            {
                result.uv = corners.Select(c => c.Uv).ToArray();
            }

            result.subMeshCount = parts.Count;
            for (int s = 0; s < parts.Count; s++)
            {
                result.SetTriangles(parts[s], s);
            }

            result.RecalculateBounds();
            return result;
        }

        static void Split(List<Corner> shape, System.Func<Corner, float> beyondBy, out List<Corner> beyond, out List<Corner> within)
        {
            beyond = new List<Corner>();
            within = new List<Corner>();
            for (int i = 0; i < shape.Count; i++)
            {
                Corner a = shape[i], b = shape[(i + 1) % shape.Count];
                float da = beyondBy(a), db = beyondBy(b);
                (da > 0f ? beyond : within).Add(a);
                if (da > 0f != db > 0f)
                {
                    Corner edge = Corner.Between(a, b, da / (da - db));
                    beyond.Add(edge);
                    within.Add(edge);
                }
            }
        }

        // ---- Building ---------------------------------------------------------------------------------------------

        static void Part(Transform root, string name, Mesh mesh, Material material, ShadowCastingMode shadows)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(root, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows;
        }

        static void Solid(Transform root, string name, Vector3 middle, Vector3 size)
        {
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(root, false);
            box.transform.localPosition = middle;
            box.size = size;
        }

        /// <summary>A mesh of flat faces, each with colours of its own.</summary>
        sealed class Facets
        {
            readonly List<Vector3> _points = new List<Vector3>();
            readonly List<Color> _colors = new List<Color>();

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color) => Add(a, b, c, color, color, color);

            /// <summary>a, b lie at the near end and take its colour; c, d at the far one.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color near, Color far)
            {
                Add(a, b, c, near, near, far);
                Add(a, c, d, near, far, far);
            }

            void Add(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
            {
                _points.AddRange(new[] { a, b, c });
                ca.a = cb.a = cc.a = 1f;
                _colors.AddRange(new[] { ca, cb, cc });
            }

            public Mesh Mesh(string name, string folder)
            {
                var mesh = new Mesh { name = name, vertices = _points.ToArray(), colors = _colors.ToArray(), triangles = Enumerable.Range(0, _points.Count).ToArray() };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                string path = $"{folder}/{name}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
        }
    }
}
