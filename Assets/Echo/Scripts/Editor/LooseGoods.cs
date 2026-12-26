using System;
using System.Collections.Generic;
using System.Linq;
using Echo.World;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// The sculpted lands have their crates, barrels and baskets in one mesh with the ground they stand on, so there was nothing in the
    /// game that a sword could break. As such a model comes in, each of them is cut out here and becomes a <see cref="LooseGood"/> of its
    /// own beside the rest. Where they stand is known from the scripts that drew them (Art/Blender/Claude).
    /// </summary>
    public sealed class LooseGoods : AssetPostprocessor
    {
        /// <summary>One of them: where its middle is on the ground plan, and how wide (half) and high it is at most (m).</summary>
        public readonly struct Spot
        {
            public readonly string Name;
            public readonly float X, Z, Reach, Height;

            public Spot(string name, float x, float z, float reach, float height)
            {
                Name = name;
                X = x;
                Z = z;
                Reach = reach;
                Height = height;
            }

            /// <summary>Its corners reach further than half its side.</summary>
            public static Spot Crate(float x, float z, float side) => new Spot("Crate", x, z, side * 0.76f + 0.05f, side * 1.06f);

            /// <summary>The old crates of the forge have wide bands.</summary>
            public static Spot Banded(float x, float z, float side) => new Spot("Crate", x, z, side * 0.8f + 0.05f, side * 0.95f);

            public static Spot Fen(float x, float z, float side) => new Spot("Crate", x, z, side * 0.82f + 0.05f, side * 1.12f);

            /// <summary>With the cap of snow on it.</summary>
            public static Spot Snowed(float x, float z, float side) => new Spot("Crate", x, z, side * 0.95f + 0.08f, side * 1.4f);

            public static Spot Basket(float x, float z, float radius) => new Spot("Basket", x, z, radius * 1.1f + 0.05f, radius * 1.5f);

            /// <param name="size">1 is a metre high and as wide.</param>
            public static Spot Barrel(float x, float z, float size) => new Spot("Barrel", x, z, 0.5f * size + 0.03f, size + 0.05f);

            /// <summary>Strapped goods on a cart, laid along it.</summary>
            public static Spot Bale(float x, float z) => new Spot("Bale", x, z, 0.47f, 0.54f);

            public static Spot Cask(float x, float z, float radius, float height) => new Spot("Barrel", x, z, radius * 1.05f + 0.06f, height);
        }

        const string Root = "Assets/Echo/Art/Environments/";

        static readonly Spot[] Greenwood =
        {
            Spot.Crate(-8.1f, 18.9f, 0.8f), Spot.Crate(-7.3f, 18.5f, 0.62f), Spot.Crate(-8f, 18.95f, 0.55f), Spot.Crate(17.9f, 17.9f, 0.8f), Spot.Crate(18.7f, 18.6f, 0.6f),
            Spot.Crate(-22.4f, 109.8f, 0.8f), Spot.Crate(-21.8f, 110.9f, 0.6f), Spot.Crate(-6.4f, 112.2f, 0.75f), Spot.Crate(-7.1f, 103.2f, 0.62f), Spot.Crate(-22.35f, 109.75f, 0.5f),
            Spot.Crate(-16.2f, 128.2f, 0.7f), Spot.Crate(5.2f, 136.4f, 0.7f), Spot.Crate(4.5f, 135.6f, 0.5f), Spot.Crate(17.4f, 155.6f, 0.75f),
            Spot.Crate(57.2f, 147.6f, 0.7f), Spot.Crate(58.1f, 147.9f, 0.55f), Spot.Crate(62.2f, 152.4f, 0.7f),
            Spot.Cask(-8.5f, 24.4f, 0.34f, 0.86f), Spot.Cask(-8.3f, 23.6f, 0.34f, 0.86f), Spot.Cask(5.9f, 19.1f, 0.34f, 0.86f), Spot.Cask(3.6f, 47.3f, 0.34f, 0.86f),
            Spot.Cask(4.2f, 46.6f, 0.34f, 0.86f), Spot.Cask(-5.6f, 110.4f, 0.34f, 0.86f), Spot.Cask(-6f, 111.2f, 0.3f, 0.74f), Spot.Cask(17.2f, 154.2f, 0.34f, 0.86f),
            Spot.Cask(61.9f, 153.4f, 0.34f, 0.86f),
        };

        static readonly Spot[] Ashforge =
        {
            Spot.Banded(-4.6f, 2.6f, 1.1f), Spot.Banded(-5.2f, 1.3f, 0.8f), Spot.Banded(4.6f, -3.6f, 1.2f), Spot.Banded(5.2f, -2.2f, 0.8f), Spot.Banded(-8.8f, 38.4f, 1.1f),
            Spot.Banded(-21f, 14f, 1.2f), Spot.Banded(-20.8f, 12.6f, 0.9f), Spot.Banded(-14.2f, 9.6f, 1f), Spot.Banded(22.6f, 80.2f, 1f), Spot.Banded(43.4f, 89.6f, 1.1f),
            Spot.Banded(43.2f, 91f, 0.8f), Spot.Banded(-4.8f, 97.4f, 1f), Spot.Banded(4.4f, 104.4f, 1.1f),
            Spot.Barrel(2.4f, 19.4f, 1f), Spot.Barrel(1.7f, 18.6f, 0.9f), Spot.Barrel(6.4f, 34f, 1f), Spot.Barrel(-14f, 14.4f, 1f), Spot.Barrel(-13.6f, 13.4f, 0.9f),
            Spot.Barrel(22.8f, 84.4f, 1f), Spot.Barrel(23.4f, 83.4f, 0.9f), Spot.Barrel(63.6f, 100.4f, 1f),
        };

        static readonly Spot[] Awakening =
        {
            Spot.Crate(7.9f, 132.1f, 0.85f), Spot.Crate(8f, 133.2f, 0.6f), Spot.Crate(19.4f, 131.4f, 0.8f), Spot.Crate(23.4f, 128.6f, 0.9f), Spot.Crate(22.6f, 127.8f, 0.7f),
            Spot.Crate(4.2f, 147f, 0.85f), Spot.Crate(4.4f, 164.6f, 0.85f),
            Spot.Basket(18.8f, 127.4f, 0.4f), Spot.Basket(20.8f, 164.6f, 0.42f), Spot.Basket(5.6f, 165.4f, 0.42f), Spot.Basket(22.8f, 178.2f, 0.42f), Spot.Basket(3.2f, 177.6f, 0.4f),
            Spot.Basket(-13.8f, 39.4f, 0.4f),
        };

        static readonly Spot[] LostValley =
        {
            Spot.Crate(13.9f, 108.6f, 0.9f), Spot.Crate(35f, 105.4f, 0.9f), Spot.Crate(34.4f, 104f, 0.7f), Spot.Crate(-55.5f, 69f, 0.9f), Spot.Crate(-55.6f, 70.6f, 0.7f),
            Spot.Crate(-8.7f, 38.2f, 0.9f), Spot.Crate(58.4f, 60.9f, 0.8f),
            Spot.Basket(14.1f, 107.2f, 0.45f), Spot.Basket(36f, 102.6f, 0.42f), Spot.Basket(-8.4f, 37f, 0.42f), Spot.Basket(-5.4f, -21.4f, 0.5f), Spot.Basket(-56.1f, 67.4f, 0.42f),
        };

        static readonly Spot[] Fenlight =
        {
            Spot.Fen(-4.6f, -1.2f, 1f), Spot.Fen(-5.2f, 0.3f, 0.8f), Spot.Fen(4.9f, -4f, 0.9f), Spot.Fen(-25.4f, 11.4f, 0.9f), Spot.Fen(-19.4f, 17.2f, 1f), Spot.Fen(-43.6f, 44.6f, 1f),
            Spot.Fen(7.6f, 90.6f, 1f), Spot.Fen(20.6f, 90.4f, 0.9f), Spot.Fen(-6f, 129.4f, 1f), Spot.Fen(-5.4f, 128f, 0.8f),
            Spot.Basket(3.6f, 31.4f, 0.5f), Spot.Basket(4.2f, 32.4f, 0.42f), Spot.Basket(20.6f, 27.2f, 0.45f), Spot.Basket(18.4f, 22.8f, 0.5f), Spot.Basket(-4.8f, -3.2f, 0.5f),
            Spot.Basket(5.4f, -2.4f, 0.45f),
        };

        static readonly Spot[] WagonRoad =
        {
            Spot.Snowed(-4.6f, 71f, 0.8f), Spot.Snowed(-4.2f, 72.2f, 0.6f), Spot.Snowed(5.4f, 90.6f, 0.75f), Spot.Snowed(6.6f, 91.6f, 0.55f), Spot.Snowed(3.6f, 45.6f, 0.8f),
            Spot.Snowed(2.8f, 46.7f, 0.6f), Spot.Snowed(30.4f, 94.8f, 0.8f), Spot.Snowed(38.6f, 34.6f, 0.7f), Spot.Snowed(27.8f, 23.6f, 0.6f),
        };

        static readonly Spot[] Camp =
        {
            Spot.Crate(14.4f, 116.4f, 0.7f), Spot.Crate(14.68f, 117.89f, 0.55f), Spot.Crate(28.4f, 197.2f, 0.8f), Spot.Crate(30.1f, 195.4f, 0.6f), Spot.Crate(9.4f, 197.4f, 0.75f),
            Spot.Crate(8.2f, 198.2f, 0.55f),
        };

        /// <summary>Which models have some, by the start of their path, and what is in all of them together.</summary>
        public static readonly IReadOnlyDictionary<string, Spot[]> Places = new Dictionary<string, Spot[]>
        {
            [Root + "Greenwood/GD_Works"] = Greenwood,
            [Root + "Greenwood/GU_Works"] = Greenwood,
            [Root + "AshforgeLand/AF_Stone_"] = Ashforge,
            [Root + "AwakeningLand/WK_Stone_"] = Awakening,
            [Root + "LostValleyLand/LV_Stone_"] = LostValley,
            [Root + "FenlightLand/FL_Stone_"] = Fenlight,
            [Root + "BuriedPassLand/BP_Stone"] = WagonRoad,
            [Root + "SaltcoastLand2/SC2_Camp"] = Camp,
            [Root + "Market/SM_Cart"] = new[] { Spot.Bale(-0.27f, -0.22f), Spot.Bale(0.28f, -0.22f), Spot.Bale(-0.27f, 0.52f), Spot.Bale(0.28f, 0.52f), Spot.Bale(0f, 0.15f) },
            [Root + "Market/SM_StallFish"] = new[] { new Spot("Basket", 1.35f, 0.85f, 0.4f, 0.6f) },
            [Root + "Market/SM_StallSalt"] = new[] { new Spot("Barrel", 1.45f, 0.8f, 0.36f, 0.85f), new Spot("Basket", -1.4f, 0.75f, 0.42f, 0.7f) },
            [Root + "Market/SM_Table"] = new[] { new Spot("Barrel", 1.18f, -0.25f, 0.34f, 0.5f), new Spot("Basket", 1.15f, 0.55f, 0.42f, 0.55f) },
        };

        /// <summary>Its middle is this near the place given, it is at least this share of its reach wide each way, and parts may stand out this far below and above (m).</summary>
        const float Off = 0.06f, Wide = 0.8f, Under = 0.12f, Over = 0.06f;

        /// <summary>Raise it when the places or the cutting change: the models are then brought in again.</summary>
        public override uint GetVersion() => 1;

        /// <summary>The places in this model; null if it has none.</summary>
        public static Spot[] SpotsIn(string path)
        {
            if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            foreach (KeyValuePair<string, Spot[]> place in Places)
            {
                if (path.StartsWith(place.Key, StringComparison.Ordinal))
                {
                    return place.Value;
                }
            }

            return null;
        }

        void OnPostprocessModel(GameObject root)
        {
            Spot[] spots = SpotsIn(assetPath);
            if (spots == null)
            {
                return;
            }

            int found = 0;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                // The builders turn and move the whole model themselves; what it is scaled by stays.
                Matrix4x4 flat = Matrix4x4.Scale(root.transform.localScale) * root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                foreach (GameObject good in Cut(filter, flat, spots))
                {
                    found++;
                    Mesh mesh = good.GetComponent<MeshFilter>().sharedMesh;
                    good.name = mesh.name = $"{good.name} {found:00}";
                    context.AddObjectToAsset(mesh.name, mesh);
                }
            }
        }

        /// <summary>A piece of the mesh that hangs together by its faces.</summary>
        sealed class Part
        {
            public readonly List<int> Corners = new List<int>();
            public Bounds Bounds;
            public bool Taken;
        }

        /// <summary>
        /// Cuts whatever stands at these places out of a mesh. Each becomes a child with its foot at its own origin; the mesh keeps the rest.
        /// </summary>
        /// <param name="flat">From the mesh to the metres the places are given in.</param>
        public static List<GameObject> Cut(MeshFilter filter, Matrix4x4 flat, IReadOnlyList<Spot> spots)
        {
            var goods = new List<GameObject>();
            Mesh whole = filter.sharedMesh;
            Vector3[] at = Array.ConvertAll(whole.vertices, flat.MultiplyPoint3x4);
            List<Part> parts = PartsNear(at, whole.triangles, spots);
            if (parts.Count == 0)
            {
                return goods;
            }

            var gone = new bool[at.Length];
            foreach (Spot spot in spots)
            {
                List<Part> mine = Find(parts, at, spot);
                if (mine == null)
                {
                    continue;
                }

                int[] corners = mine.SelectMany(part => part.Corners).ToArray();
                foreach (Part part in mine)
                {
                    part.Taken = true;
                }

                foreach (int i in corners)
                {
                    gone[i] = true;
                }

                goods.Add(StandUp(filter, whole, flat, at, corners, spot.Name));
            }

            if (goods.Count > 0)
            {
                Leave(whole, gone);
            }

            return goods;
        }

        /// <summary>The pieces that lie wholly within reach of some of the places.</summary>
        static List<Part> PartsNear(Vector3[] at, int[] faces, IReadOnlyList<Spot> spots)
        {
            var up = new int[at.Length];
            var first = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < at.Length; i++)
            {
                up[i] = -1;
                if (!IsNear(at[i], spots))
                {
                    continue;
                }

                // Corners in the same place are one, though each face has its own.
                Vector3Int place = Vector3Int.RoundToInt(at[i] * 1000f);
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

            var tied = new HashSet<int>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                if (up[a] >= 0 && up[b] >= 0 && up[c] >= 0)
                {
                    up[Top(b)] = Top(a);
                    up[Top(c)] = Top(a);
                    continue;
                }

                // It goes on outside.
                foreach (int corner in new[] { a, b, c })
                {
                    if (up[corner] >= 0)
                    {
                        tied.Add(corner);
                    }
                }
            }

            var loose = new HashSet<int>(tied.Select(Top));
            var parts = new Dictionary<int, Part>();
            for (int i = 0; i < at.Length; i++)
            {
                if (up[i] < 0 || loose.Contains(Top(i)))
                {
                    continue;
                }

                if (!parts.TryGetValue(Top(i), out Part part))
                {
                    parts[Top(i)] = part = new Part { Bounds = new Bounds(at[i], Vector3.zero) };
                }

                part.Corners.Add(i);
                part.Bounds.Encapsulate(at[i]);
            }

            return parts.Values.ToList();
        }

        static bool IsNear(Vector3 place, IReadOnlyList<Spot> spots)
        {
            for (int i = 0; i < spots.Count; i++)
            {
                if (IsWithin(place, spots[i]))
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsWithin(Vector3 place, in Spot spot)
        {
            float x = place.x - spot.X, z = place.z - spot.Z;
            return x * x + z * z <= spot.Reach * spot.Reach;
        }

        /// <summary>All pieces of what stands there: its body, and whatever is fixed to it. Null if there is no body.</summary>
        static List<Part> Find(List<Part> parts, Vector3[] at, Spot spot)
        {
            List<Part> inside = parts.Where(part => !part.Taken && part.Corners.All(i => IsWithin(at[i], spot))).ToList();
            float foot = float.PositiveInfinity;
            foreach (Part part in inside)
            {
                Vector3 off = part.Bounds.center - new Vector3(spot.X, part.Bounds.center.y, spot.Z);
                if (off.magnitude < Off && Mathf.Min(part.Bounds.size.x, part.Bounds.size.z) > spot.Reach * Wide)
                {
                    foot = Mathf.Min(foot, part.Bounds.min.y);
                }
            }

            return float.IsPositiveInfinity(foot) ? null : inside.Where(part => part.Bounds.min.y > foot - Under && part.Bounds.max.y < foot + spot.Height + Over).ToList();
        }

        static GameObject StandUp(MeshFilter filter, Mesh whole, Matrix4x4 flat, Vector3[] at, int[] corners, string name)
        {
            float yaw = Yaw(at, corners);
            Quaternion back = Quaternion.Euler(0f, -yaw, 0f);
            Bounds turned = Around(at, corners, back);
            Vector3 foot = Quaternion.Inverse(back) * new Vector3(turned.center.x, turned.min.y, turned.center.z);

            var good = new GameObject(name);
            good.transform.SetParent(filter.transform, false);
            good.transform.localPosition = flat.inverse.MultiplyPoint3x4(foot);
            good.transform.localRotation = Quaternion.Inverse(flat.rotation) * Quaternion.Euler(0f, yaw, 0f);
            good.transform.localScale = Vector3.one / flat.lossyScale.x;

            var now = new Dictionary<int, int>();
            foreach (int i in corners)
            {
                now[i] = now.Count;
            }

            Quaternion turn = back * flat.rotation;
            T[] Pick<T>(T[] all) => all.Length == 0 ? all : Array.ConvertAll(corners, i => all[i]);
            var mesh = new Mesh
            {
                name = name,
                vertices = Array.ConvertAll(corners, i => back * (at[i] - foot)),
                normals = Array.ConvertAll(Pick(whole.normals), normal => turn * normal),
                tangents = Array.ConvertAll(Pick(whole.tangents), tangent =>
                {
                    Vector3 along = turn * tangent;
                    return new Vector4(along.x, along.y, along.z, tangent.w);
                }),
                uv = Pick(whole.uv),
                subMeshCount = whole.subMeshCount,
            };

            // The paint, as finely as it came in.
            if (whole.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) && whole.GetVertexAttributeFormat(UnityEngine.Rendering.VertexAttribute.Color) == UnityEngine.Rendering.VertexAttributeFormat.UNorm8)
            {
                mesh.colors32 = Pick(whole.colors32);
            }
            else
            {
                mesh.colors = Pick(whole.colors);
            }

            for (int s = 0; s < whole.subMeshCount; s++)
            {
                mesh.SetTriangles(whole.GetTriangles(s).Where(now.ContainsKey).Select(i => now[i]).ToArray(), s);
            }

            mesh.RecalculateBounds();
            good.AddComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = good.AddComponent<MeshRenderer>();
            drawn.sharedMaterials = filter.GetComponent<MeshRenderer>().sharedMaterials;
            if (name == "Bale")
            {
                // Its cart throws shadow enough for both.
                drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            good.AddComponent<LooseGood>().Fit(mesh.bounds);
            return good;
        }

        /// <summary>How it is turned (degrees): the way in which its box is smallest. A round one stays as it is.</summary>
        static float Yaw(Vector3[] at, int[] corners)
        {
            float best = 0f, least = float.PositiveInfinity;
            for (int yaw = 0; yaw < 90; yaw++)
            {
                Vector3 size = Around(at, corners, Quaternion.Euler(0f, -yaw, 0f)).size;
                if (size.x * size.z < least * 0.99f)
                {
                    least = size.x * size.z;
                    best = yaw;
                }
            }

            return best;
        }

        static Bounds Around(Vector3[] at, int[] corners, Quaternion turn)
        {
            var bounds = new Bounds(turn * at[corners[0]], Vector3.zero);
            foreach (int i in corners)
            {
                bounds.Encapsulate(turn * at[i]);
            }

            return bounds;
        }

        /// <summary>Takes the faces of these corners away. The corners themselves stay, as nothing shows of them.</summary>
        static void Leave(Mesh mesh, bool[] gone)
        {
            Vector3[] at = mesh.vertices;
            var bounds = new Bounds();
            bool any = false;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] faces = mesh.GetTriangles(s);
                var left = new List<int>(faces.Length);
                for (int i = 0; i < faces.Length; i += 3)
                {
                    if (gone[faces[i]])
                    {
                        continue;
                    }

                    for (int k = 0; k < 3; k++)
                    {
                        left.Add(faces[i + k]);
                        if (any)
                        {
                            bounds.Encapsulate(at[faces[i + k]]);
                        }
                        else
                        {
                            bounds = new Bounds(at[faces[i + k]], Vector3.zero);
                            any = true;
                        }
                    }
                }

                mesh.SetTriangles(left, s, false);
            }

            mesh.bounds = bounds;
        }
    }
}
