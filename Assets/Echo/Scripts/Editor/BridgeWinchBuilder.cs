using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Session;
using Echo.Tutorial;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// The place in the stone bridge of Awakening whose floor has fallen in, and the <see cref="BridgeWinch"/> that brings planks
    /// over it. The bridge is one model with the land, so the hole is cut here: the ground is trimmed at its edges, the paving in it
    /// goes, and both parapets stay. The far edge gets a face of the bridge's own courses, turned round from its west wall, and the
    /// planks are those that lie on the bridge further on. What one walks on stays whole underneath: only the winch's unseen block
    /// keeps everybody out until the planks are there. The land comes in fresh with every build, so this can run again and again.
    /// </summary>
    public static class BridgeWinchBuilder
    {
        public const string RootName = "Bridge Winch";

        /// <summary>The middle of the near edge, and the way over the bridge. Before the round refuge, well before the barricade.</summary>
        public static readonly Vector3 Near = new Vector3(4.04f, 0f, 100.8f);
        public static readonly Vector3 Along = new Vector3(0.4f, 0f, 0.9165f);

        /// <summary>From edge to edge along the bridge, and half of it across, to inside the parapets (m).</summary>
        public const float Length = 3.5f;
        const float Half = 4.05f, HalfPaving = 3.7f;

        const string LandFolder = "Assets/Echo/Art/Environments/AwakeningLand";
        const string Folder = LandFolder + "/Gap";
        const string Highmarch = "Assets/Echo/Art/Environments/HighmarchLand";
        const string Friend = "Assets/Echo/Art/Environments/Lamplighter";

        const int Rows = 6, Abreast = 2;
        const float WaterLevel = -4.25f, AxleHeight = 1.06f;

        /// <summary>Of the winch: beside the west parapet, a step before the edge.</summary>
        static readonly Vector3 Foot = new Vector3(-2.6f, 0f, -1.3f);

        /// <summary>From the drum's middle to the lever's; and how far the lever leans to whoever comes (degrees).</summary>
        const float LeverAside = -0.74f, LeverLeans = 38f;

        /// <summary>A mesh of the land that reaches in here, with its corners as seen from the near edge: x across, z along.</summary>
        sealed class Tile
        {
            public MeshFilter Filter;
            public string Module;
            public Mesh Mesh;
            public Vector3[] At;
        }

        /// <summary>A stone or a plank: what hangs together by its faces.</summary>
        sealed class Piece
        {
            public readonly List<int> Faces = new List<int>();
            public Bounds Bounds;
        }

        public static BridgeWinch Build(PlayerJoinManager joinManager)
        {
            Transform land = GameObject.Find(AwakeningSceneBuilder.LandName).transform;
            Quaternion turn = Quaternion.LookRotation(Along);
            Matrix4x4 here = Matrix4x4.TRS(Near, turn, Vector3.one).inverse;
            ArenaSceneBuilder.EnsureFolder(Folder);

            List<Tile> tiles = TilesNear(land, here);
            var courses = new Shape();
            var planks = new List<Mesh>();
            foreach (Tile tile in tiles.Where(tile => IsOneOf(tile, "WK_Stone", "WK_Verge")))
            {
                foreach (Piece piece in Pieces(tile))
                {
                    Vector3 middle = piece.Bounds.center, size = piece.Bounds.size;
                    if (middle.x > -5f && middle.x < -3.85f && middle.z > -2.2f && middle.z < 7.3f && middle.y < -0.1f && middle.y > WaterLevel - 0.3f)
                    {
                        // A quarter turn: what looks west in the wall looks back at whoever stands at the near edge.
                        courses.Add(tile, piece, at => new Vector3(2.55f - at.z, at.y - 0.08f, Length + at.x + 4.12f), way => new Vector3(-way.z, way.y, way.x));
                    }
                    else if (size.x > 3.7f && size.y < 0.2f && middle.z > 6.8f && middle.z < 11f && Mathf.Abs(middle.y) < 0.12f)
                    {
                        planks.Add(Saved(Straightened(tile, piece), $"Plank {planks.Count + 1}"));
                    }
                }
            }

            if (courses.Count < 40 || planks.Count == 0)
            {
                throw new InvalidOperationException($"The bridge isn't where it was: {courses.Count} stones of its wall and {planks.Count} planks found.");
            }

            Material painted = tiles.First(tile => IsOneOf(tile, "WK_Stone")).Filter.GetComponent<Renderer>().sharedMaterial;
            Cut(tiles);
            BuildHole(land, turn, courses, painted);
            return BuildWinch(joinManager, turn, planks, painted);
        }

        // ---- The hole ---------------------------------------------------------------------------------------------

        static bool IsOneOf(Tile tile, params string[] modules) => modules.Any(module => tile.Module.StartsWith(module, StringComparison.Ordinal));

        static List<Tile> TilesNear(Transform land, Matrix4x4 here)
        {
            var near = new List<Tile>();
            var around = new Bounds(Near + Along * 4f, new Vector3(18f, 20f, 18f));
            foreach (Transform module in land)
            {
                foreach (MeshFilter filter in module.GetComponentsInChildren<MeshFilter>())
                {
                    if (filter.sharedMesh != null && !filter.TryGetComponent(out LooseGood _) && filter.TryGetComponent(out Renderer drawn) && drawn.enabled && drawn.bounds.Intersects(around))
                    {
                        Matrix4x4 place = here * filter.transform.localToWorldMatrix;
                        near.Add(new Tile { Filter = filter, Module = module.name, Mesh = filter.sharedMesh, At = Array.ConvertAll(filter.sharedMesh.vertices, place.MultiplyPoint3x4) });
                    }
                }
            }

            return near;
        }

        /// <summary>Everything of a mesh that hangs together. Corners in the same place are one, though each face has its own.</summary>
        static IEnumerable<Piece> Pieces(Tile tile)
        {
            var up = new int[tile.At.Length];
            var first = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < up.Length; i++)
            {
                Vector3Int place = Vector3Int.RoundToInt(tile.At[i] * 1000f);
                up[i] = first.TryGetValue(place, out int same) ? same : first[place] = i;
            }

            int Top(int i)
            {
                while (up[i] != i)
                {
                    i = up[i] = up[up[i]];
                }

                return i;
            }

            int[] faces = tile.Mesh.triangles;
            for (int i = 0; i < faces.Length; i += 3)
            {
                up[Top(faces[i + 1])] = Top(faces[i]);
                up[Top(faces[i + 2])] = Top(faces[i]);
            }

            var pieces = new Dictionary<int, Piece>();
            for (int i = 0; i < faces.Length; i++)
            {
                if (!pieces.TryGetValue(Top(faces[i]), out Piece piece))
                {
                    pieces[Top(faces[i])] = piece = new Piece { Bounds = new Bounds(tile.At[faces[i]], Vector3.zero) };
                }

                piece.Faces.Add(faces[i]);
                piece.Bounds.Encapsulate(tile.At[faces[i]]);
            }

            return pieces.Values;
        }

        static void Cut(List<Tile> tiles)
        {
            foreach (Tile tile in tiles)
            {
                Mesh cut = null;
                if (IsOneOf(tile, "WK_Land"))
                {
                    cut = WithoutFloor(tile);
                }
                else if (IsOneOf(tile, "WK_Stone", "WK_Verge", "WK_Plants", "WK_Hedge"))
                {
                    cut = WithoutPaving(tile);
                }

                if (cut != null)
                {
                    // The collider beside it keeps the whole ground.
                    tile.Filter.sharedMesh = Saved(cut, $"{tile.Module} Gap");
                }
            }
        }

        /// <summary>The ground, trimmed at the four sides of the hole. Null: it doesn't reach in.</summary>
        static Mesh WithoutFloor(Tile tile)
        {
            Mesh mesh = tile.Mesh;
            var at = new List<Vector3>(tile.At);
            var points = new List<Vector3>(mesh.vertices);
            var normals = new List<Vector3>(mesh.normals);
            var tangents = new List<Vector4>(mesh.tangents);
            var colors = new List<Color>(mesh.colors);
            var uvs = new List<Vector2>(mesh.uv);
            // How far inside each of its sides a corner is.
            var sides = new Func<Vector3, float>[] { p => p.x + Half, p => Half - p.x, p => p.z, p => Length - p.z };

            int Between(int a, int b, float t)
            {
                at.Add(Vector3.Lerp(at[a], at[b], t));
                points.Add(Vector3.Lerp(points[a], points[b], t));
                Mix(normals, a, b, (x, y) => Vector3.Lerp(x, y, t).normalized);
                Mix(tangents, a, b, (x, y) => Vector4.Lerp(x, y, t));
                Mix(colors, a, b, (x, y) => Color.Lerp(x, y, t));
                Mix(uvs, a, b, (x, y) => Vector2.Lerp(x, y, t));
                return points.Count - 1;
            }

            bool any = false;
            var left = new List<int>[mesh.subMeshCount];
            for (int s = 0; s < left.Length; s++)
            {
                left[s] = new List<int>();
                int[] faces = mesh.GetTriangles(s);
                for (int i = 0; i < faces.Length; i += 3)
                {
                    var inside = new List<int> { faces[i], faces[i + 1], faces[i + 2] };
                    if (sides.Any(side => inside.All(corner => side(at[corner]) <= 0f)))
                    {
                        left[s].AddRange(inside);
                        continue;
                    }

                    any = true;
                    foreach (Func<Vector3, float> side in sides)
                    {
                        // What lies beyond this side stays; the rest is tried on the next one.
                        var outside = new List<int>();
                        var rest = new List<int>();
                        for (int k = 0; k < inside.Count; k++)
                        {
                            int a = inside[k], b = inside[(k + 1) % inside.Count];
                            float da = side(at[a]), db = side(at[b]);
                            (da > 0f ? rest : outside).Add(a);
                            if (da > 0f != db > 0f)
                            {
                                int edge = Between(a, b, da / (da - db));
                                rest.Add(edge);
                                outside.Add(edge);
                            }
                        }

                        for (int k = 2; k < outside.Count; k++)
                        {
                            left[s].AddRange(new[] { outside[0], outside[k - 1], outside[k] });
                        }

                        inside = rest;
                        if (inside.Count < 3)
                        {
                            break;
                        }
                    }
                }
            }

            if (!any)
            {
                return null;
            }

            var cut = new Mesh { indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            cut.SetVertices(points);
            cut.SetNormals(normals);
            cut.SetTangents(tangents);
            cut.SetColors(colors);
            cut.SetUVs(0, uvs);
            cut.subMeshCount = left.Length;
            for (int s = 0; s < left.Length; s++)
            {
                cut.SetTriangles(left[s], s);
            }

            cut.RecalculateBounds();
            return cut;
        }

        /// <summary>One corner more, if the mesh has any of this at all.</summary>
        static void Mix<T>(List<T> all, int a, int b, Func<T, T, T> mix)
        {
            if (all.Count > 0)
            {
                all.Add(mix(all[a], all[b]));
            }
        }

        /// <summary>Without the stones, petals and weeds whose middle is over the hole. One that only reaches over its edge stays. Null: there is none.</summary>
        static Mesh WithoutPaving(Tile tile)
        {
            var gone = new HashSet<int>(Pieces(tile).Where(piece =>
            {
                Vector3 middle = piece.Bounds.center;
                return Mathf.Abs(middle.x) < HalfPaving && middle.z > 0f && middle.z < Length;
            }).SelectMany(piece => piece.Faces));
            if (gone.Count == 0)
            {
                return null;
            }

            Mesh cut = Object.Instantiate(tile.Mesh);
            for (int s = 0; s < cut.subMeshCount; s++)
            {
                int[] faces = cut.GetTriangles(s);
                var left = new List<int>(faces.Length);
                for (int i = 0; i < faces.Length; i += 3)
                {
                    if (!gone.Contains(faces[i]))
                    {
                        left.AddRange(new[] { faces[i], faces[i + 1], faces[i + 2] });
                    }
                }

                cut.SetTriangles(left, s);
            }

            cut.RecalculateBounds();
            return cut;
        }

        /// <summary>What one sees in it: the far side's courses, dark earth behind them and under the road, and the brook.</summary>
        static void BuildHole(Transform land, Quaternion turn, Shape courses, Material painted)
        {
            const float Wall = 4.3f, Top = -0.02f;
            Color earth = courses.Mean * 0.3f;
            earth.a = 1f;
            courses.Quad(new Vector3(-Wall, Top, Length + 0.12f), new Vector3(Wall, WaterLevel, Length + 0.12f), Vector3.back, earth);
            courses.Quad(new Vector3(-Wall, Top, -0.02f), new Vector3(Wall, WaterLevel, -0.02f), Vector3.forward, earth);
            courses.Quad(new Vector3(-Wall, -0.3f, 0f), new Vector3(-Wall, WaterLevel, Length), Vector3.right, earth);
            courses.Quad(new Vector3(Wall, -0.3f, 0f), new Vector3(Wall, WaterLevel, Length), Vector3.left, earth);

            var water = new Shape();
            // Red is how foamy it is, green how fast it runs (Echo/Water); its UVs are metres, y downstream, which is to the east here.
            water.Quad(new Vector3(-Wall, WaterLevel, -0.1f), new Vector3(Wall, WaterLevel, Length + 0.1f), Vector3.up, new Color(0.05f, 0.4f, 0f, 1f));

            GameObject hole = HighmarchSceneBuilder.Child("Bridge Gap", land, Near, turn);
            Look(hole.transform, "Far Side", Saved(courses.ToMesh(), "Far Side"), painted);
            Look(hole.transform, "Brook Below", Saved(water.ToMesh(), "Brook Below"), land.Find("WK_Water").GetComponentInChildren<Renderer>().sharedMaterial);
        }

        static Transform Look(Transform parent, string name, Mesh mesh, Material material)
        {
            var look = new GameObject(name);
            look.transform.SetParent(parent, false);
            look.AddComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = look.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            return look.transform;
        }

        // ---- What moves -------------------------------------------------------------------------------------------

        static BridgeWinch BuildWinch(PlayerJoinManager joinManager, Quaternion turn, List<Mesh> planks, Material painted)
        {
            Transform root = HighmarchSceneBuilder.Child(RootName, null, Near, turn).transform;
            Transform Stand(string name, Transform parent, Vector3 at, Quaternion turned) => HighmarchSceneBuilder.Child(name, parent, root.TransformPoint(at), turn * turned).transform;

            // Two chains hang from edge to edge all the time: something belongs there.
            foreach (float x in new[] { Foot.x, 2.4f })
            {
                Transform chain = Stand("Chain", root, new Vector3(x, -0.27f, Length + 0.75f), Quaternion.Euler(90f, 0f, 0f));
                ClockhornRamBuilder.Part("HM_Chain", chain, Highmarch);
                HighmarchSceneBuilder.NoShadows(chain);
            }

            Vector3 axle = Foot + Vector3.up * AxleHeight;
            Transform foot = Stand("Winch Foot", root, Foot, Quaternion.identity), drum = Stand("Drum", foot, axle, Quaternion.identity);
            ClockhornRamBuilder.Part("LF_WinchFoot", foot, Friend);
            ClockhornRamBuilder.Part("LF_Drum", drum, Friend);
            Vector3 from = axle + new Vector3(0f, -0.05f, 0.22f), to = new Vector3(Foot.x, -0.15f, 0.05f);
            Transform rope = Stand("Rope", root, from, Quaternion.LookRotation(to - from));
            ClockhornRamBuilder.Part("LF_Rope", rope, Friend);
            rope.localScale = new Vector3(1f, 1f, (to - from).magnitude);

            Transform lever = Stand("Lever", root, axle + Vector3.right * LeverAside, Quaternion.identity);
            Transform arm = Stand("Arm", lever, axle + Vector3.right * LeverAside, Quaternion.Euler(-LeverLeans, 0f, 0f));
            ClockhornRamBuilder.Part("HM_Lever", arm, Highmarch);
            Transform knob = HighmarchSceneBuilder.Child("Knob", arm, arm.TransformPoint(Vector3.up * 1.6f)).transform;
            // A blow anywhere on the winch is a blow on its lever.
            var touch = lever.gameObject.AddComponent<BoxCollider>();
            touch.center = new Vector3(0.4f, -0.12f, -0.25f);
            touch.size = new Vector3(1.7f, 1.88f, 1.5f);
            var thrown = lever.gameObject.AddComponent<WinchLever>();
            FenlightSceneBuilder.Set(thrown, ("_arm", arm), ("_knob", knob), ("_sparks", ArenaSceneBuilder.DebrisMaterial()));

            // The same paint as the land here: they come from other lands, with another light on them.
            foreach (Renderer part in root.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterials = Array.ConvertAll(part.sharedMaterials, _ => painted);
            }

            Transform[] floor = LayPlanks(root, planks, painted);
            GameObject block = HighmarchSceneBuilder.Child("Gap Blocker", root, Near, turn);
            var held = block.AddComponent<BoxCollider>();
            held.center = new Vector3(0f, AwakeningSceneBuilder.RailHeight * 0.5f, Length * 0.5f);
            held.size = new Vector3(7.9f, AwakeningSceneBuilder.RailHeight, Length);

            var winch = root.gameObject.AddComponent<BridgeWinch>();
            FenlightSceneBuilder.Set(winch, ("_config", ArenaSceneBuilder.LoadOrCreateAsset<TutorialConfig>(TutorialStretchBuilder.ConfigPath)), ("_joinManager", joinManager), ("_lever", thrown),
                ("_drum", drum), ("_planks", floor), ("_abreast", Abreast), ("_block", held), ("_length", Length), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()));
            return winch;
        }

        /// <summary>Two beside each other in every row, their joints shifted from row to row, none quite straight.</summary>
        static Transform[] LayPlanks(Transform root, List<Mesh> planks, Material painted)
        {
            var laid = new Transform[Rows * Abreast];
            const float Pitch = Length / Rows, Gap = 0.035f, Width = 3.86f;
            var chance = new System.Random(4);
            float Chance(float size) => ((float)chance.NextDouble() * 2f - 1f) * size;
            for (int i = 0; i < laid.Length; i++)
            {
                int row = i / Abreast, side = i % Abreast == 0 ? -1 : 1;
                float joint = row % 2 == 0 ? -0.35f : 0.35f, length = Width - side * joint;
                Mesh mesh = planks[(row * 2 + (side + 1) / 2 * 3 + row / 3) % planks.Count];
                Transform plank = Look(root, "Plank", mesh, painted);
                plank.localPosition = new Vector3(joint + side * (length * 0.5f + 0.02f) + Chance(0.03f), -0.06f, (row + 0.5f) * Pitch);
                plank.localRotation = Quaternion.Euler(0f, Chance(1.6f) + (row % 2 == 0 ? 0f : 180f), 0f);
                plank.localScale = new Vector3(length / mesh.bounds.size.x, 1.9f, (Pitch - Gap) / mesh.bounds.size.z);
                laid[i] = plank;
            }

            return laid;
        }

        /// <summary>A plank as a mesh of its own, its length along x and its middle at the origin.</summary>
        static Mesh Straightened(Tile tile, Piece piece)
        {
            float best = 0f, least = float.PositiveInfinity;
            for (float yaw = -15f; yaw <= 15f; yaw += 0.25f)
            {
                Quaternion tried = Quaternion.Euler(0f, yaw, 0f);
                var box = new Bounds(tried * tile.At[piece.Faces[0]], Vector3.zero);
                piece.Faces.ForEach(i => box.Encapsulate(tried * tile.At[i]));
                if (box.size.z < least)
                {
                    (least, best) = (box.size.z, yaw);
                }
            }

            Quaternion turn = Quaternion.Euler(0f, best, 0f);
            var shape = new Shape();
            shape.Add(tile, piece, at => turn * at, way => turn * way);
            Mesh mesh = shape.ToMesh();
            Vector3 middle = mesh.bounds.center;
            mesh.vertices = Array.ConvertAll(mesh.vertices, point => point - middle);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Into the asset of that name; one that is there already keeps its links.</summary>
        static Mesh Saved(Mesh mesh, string name)
        {
            mesh.name = name;
            string path = $"{Folder}/{name}.asset";
            var there = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (there == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, there);
            EditorUtility.SetDirty(there);
            Object.DestroyImmediate(mesh);
            return there;
        }

        /// <summary>Faces put together to one mesh, each with corners of its own.</summary>
        sealed class Shape
        {
            readonly List<Vector3> _points = new List<Vector3>();
            readonly List<Vector3> _normals = new List<Vector3>();
            readonly List<Color> _colors = new List<Color>();
            readonly List<Vector2> _uvs = new List<Vector2>();
            readonly Dictionary<Tile, (Vector3[] Normals, Color[] Colors)> _looks = new Dictionary<Tile, (Vector3[], Color[])>();

            /// <summary>Pieces in it.</summary>
            public int Count { get; private set; }

            public Color Mean => _colors.Aggregate(Color.clear, (sum, color) => sum + color / _colors.Count);

            public void Add(Tile tile, Piece piece, Func<Vector3, Vector3> place, Func<Vector3, Vector3> turn)
            {
                if (!_looks.TryGetValue(tile, out (Vector3[] Normals, Color[] Colors) looks))
                {
                    Quaternion back = Quaternion.Inverse(Quaternion.LookRotation(Along));
                    looks = (Array.ConvertAll(tile.Mesh.normals, normal => back * tile.Filter.transform.TransformDirection(normal)), tile.Mesh.colors);
                    _looks[tile] = looks;
                }

                Count++;
                foreach (int i in piece.Faces)
                {
                    _points.Add(place(tile.At[i]));
                    _normals.Add(turn(looks.Normals[i]).normalized);
                    _colors.Add(looks.Colors[i]);
                    _uvs.Add(Vector2.zero);
                }
            }

            /// <summary>An upright or level sheet between two opposite corners, looking that way.</summary>
            public void Quad(Vector3 a, Vector3 c, Vector3 facing, Color color)
            {
                Vector3 b = Mathf.Abs(facing.y) > 0.5f ? new Vector3(c.x, a.y, a.z) : new Vector3(a.x, c.y, a.z), d = a + c - b;
                bool right = Vector3.Dot(Vector3.Cross(b - a, c - a), facing) > 0f;
                foreach (Vector3 corner in right ? new[] { a, b, c, a, c, d } : new[] { a, c, b, a, d, c })
                {
                    _points.Add(corner);
                    _normals.Add(facing);
                    _colors.Add(color);
                    _uvs.Add(new Vector2(corner.z, corner.x));
                }
            }

            public Mesh ToMesh()
            {
                var mesh = new Mesh { indexFormat = _points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(_points);
                mesh.SetNormals(_normals);
                mesh.SetColors(_colors);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(Enumerable.Range(0, _points.Count).ToArray(), 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
