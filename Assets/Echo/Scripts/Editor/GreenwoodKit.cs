using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// Greenwood's models. The land and the forest on it come from Art/Blender/Claude/Greenwood, whose placement.json says
    /// where everything single stands; what lies behind the gate comes with an upper.json of its own. From the settlement kit in Art/Blender/Greenwood/Approach come the lodges, the wheel,
    /// the logs, the stump and the two plank bridges: none of its floors.
    /// </summary>
    internal static class GreenwoodKit
    {
        const string KitSource = "Art/Blender/Greenwood/Approach";
        const string ForestSource = "Art/Blender/Claude/Greenwood";
        const string CutterSource = "Art/Blender/Greenwood/Cutter";
        public const string Folder = "Assets/Echo/Art/Environments/Greenwood";
        const string ActorFolder = "Assets/Echo/Art/Characters/Greenwood";

        public const string CutterPath = ActorFolder + "/Cutter.fbx";

        /// <summary>The measured path of the axe's edge, for each take.</summary>
        public const string ContactPath = ActorFolder + "/Cutter.contact.json";

        /// <summary>His walking takes, on the same bones.</summary>
        public const string CutterStepsPath = ActorFolder + "/CutterSteps.fbx";

        const string Lodge = "GW_Lodge";
        const string Logs = "GW_Logs";

        static readonly string[] Modules = { Lodge, Logs, "GW_Span", "GW_Stump", "GW_Wheel" };

        const string Land = "GD_Land";
        const string LandEdge = "GD_Edge";

        /// <summary>Boards and moss for a lodge that turns its bare side to the camera.</summary>
        const string LodgeSide = "GD_LodgeSide";
        const string LodgeMoss = "GD_LodgeMoss";

        /// <summary>Greenwood's own pieces, with the world's origin.</summary>
        static readonly string[] Whole = { Land, "GD_Water", "GD_Rocks", "GD_Plants", "GD_Rails", "GD_Works", "GD_Light", "GD_Shafts", "GD_Dapple" };

        /// <summary>And those that are placed one by one.</summary>
        static readonly string[] Single = { LandEdge, LodgeSide, LodgeMoss, "GD_Trunk", "GD_Cedar", "GD_Ivy", "GD_Crown" };

        /// <summary>What falls and what breaks through the floor in the Belfry Stag's court; court_props.py.</summary>
        static readonly string[] CourtProps = { "GU_Bough", "GU_BoughLight", "GU_Root" };

        /// <summary>The kit's colour names. Its four planks are nearer to each other than in the kit, so that the road reads as
        /// one floor with sun on it, like the concept's, and not as stripes.</summary>
        static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
        {
            ["bark"] = "5a3b30", ["wood"] = "8a583d", ["oak"] = "9f6a47", ["plaster"] = "b17d57", ["sand"] = "bf9164", ["bronze"] = "905a33",
            ["brass"] = "dca956", ["dawn"] = "ffd785", ["ink"] = "4a3d58", ["lime"] = "f4e2c0", ["leaf"] = "a9b750", ["moss"] = "7f9445", ["meadow"] = "93a055",
        };

        static readonly Dictionary<string, string> CutterColors = new Dictionary<string, string>
        {
            ["bark"] = "4c3330", ["lilac"] = "a480c5", ["slate"] = "42557b", ["bronze"] = "905a33", ["bright"] = "ffe097", ["oak"] = "935e40", ["cool"] = "908293", ["wood"] = "744636",
            ["ink"] = "48384c", ["pale"] = "ac9898", ["vein"] = "d3a1ff", ["sand"] = "d8b383", ["brass"] = "dca956", ["navy"] = "264567", ["pearl"] = "efe2cd", ["turquoise"] = "238e99",
        };

        /// <summary>placement.json, written by Art/Blender/Claude/Greenwood/build.py.</summary>
        [System.Serializable]
        public sealed class Placement
        {
            public Spot wheel;
            public Spot[] pieces;
            public Spot[] trees;
            public Solid[] solids;
            public Places places;
            public Disc[] hunt;
        }

        [System.Serializable]
        public sealed class Spot
        {
            public string module;
            public float x;
            public float y;
            public float z;
            public float yaw;
            public float scale;

            /// <summary>A tree by the road.</summary>
            public bool near;

            /// <summary>A tree whose leaves never hang between the camera and the road.</summary>
            public bool crown;

            public Vector3 Position => new Vector3(x, y, z);
        }

        /// <summary>upper.json, written by Art/Blender/Claude/Greenwood/upper.py: the wood behind the gate.</summary>
        [System.Serializable]
        public sealed class Upper
        {
            /// <summary>With the world's origin.</summary>
            public string[] modules;

            /// <summary>With one of their own, for things that move.</summary>
            public string[] singles;
            public Spot[] pieces;
            public Spot[] trees;
            public Solid[] solids;
            public Mark[] spots;

            /// <summary>A named place.</summary>
            public Vector3 this[string name]
            {
                get
                {
                    foreach (Mark mark in spots)
                    {
                        if (mark.name == name)
                        {
                            return mark.at;
                        }
                    }

                    throw new KeyNotFoundException($"upper.json has no place called {name}.");
                }
            }
        }

        [System.Serializable]
        public sealed class Mark
        {
            public string name;
            public Vector3 at;
        }

        /// <summary>A box nobody walks through, or walks on.</summary>
        [System.Serializable]
        public sealed class Solid
        {
            public float x;
            public float y;
            public float z;
            public float w;
            public float h;
            public float d;
            public float yaw;
            public float pitch;
        }

        [System.Serializable]
        public sealed class Places
        {
            public Vector3 spawn;
            public Vector3 lookout;
            public Vector3 lower;
            public Vector3 upper;
            public Vector3 stump;
            public Vector3 work;
            public Vector3 gate;
        }

        /// <summary>Ground the woodcutter may walk on.</summary>
        [System.Serializable]
        public sealed class Disc
        {
            public float x;
            public float z;
            public float r;
        }

        public static Placement ReadPlacement() => JsonUtility.FromJson<Placement>(File.ReadAllText($"{ForestSource}/placement.json"));

        public static Upper ReadUpper() => JsonUtility.FromJson<Upper>(File.ReadAllText($"{ForestSource}/upper.json"));

        // ---- Import -----------------------------------------------------------------------------------------------

        public static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            Dictionary<string, Material> kit = Painted("GW_", Colors, Folder);
            foreach (string module in Modules)
            {
                Import($"{KitSource}/FBX/{module}.fbx", $"{Folder}/{module}.fbx", kit);
            }

            Material leafy = MillToSaltcoastBuilder.PaintedMaterial("GD_leafy", outlined: false, Folder);
            leafy.SetFloat("_Cull", (float)CullMode.Off);
            var forest = new Dictionary<string, Material>
            {
                ["GD_painted"] = MillToSaltcoastBuilder.PaintedMaterial("GD_painted", outlined: true, Folder),
                ["GD_ground"] = MillToSaltcoastBuilder.PaintedMaterial("GD_ground", outlined: false, Folder),
                ["GD_leafy"] = leafy,
                ["GD_water"] = Water(),
                ["GD_light"] = LanternLight(),
                ["GD_shaft"] = ArenaSceneBuilder.GlowMaterial("ForestShaft", new Color(1f, 0.93f, 0.68f), 0.055f),
                ["GD_ring"] = RingLight(),
                ["GD_mist"] = Mist(),
                ["GD_unseen"] = MillToSaltcoastBuilder.PaintedMaterial("GD_unseen", outlined: false, Folder),
            };
            Upper upper = ReadUpper();
            foreach (string[] modules in new[] { Whole, Single, CourtProps, upper.modules, upper.singles })
            {
                foreach (string module in modules)
                {
                    Import($"{ForestSource}/FBX/{module}.fbx", $"{Folder}/{module}.fbx", forest);
                }
            }

            ArenaSceneBuilder.EnsureFolder(ActorFolder);
            Refresh($"{CutterSource}/contact.json", ContactPath);
            Import($"{CutterSource}/Cutter.fbx", CutterPath, Painted("TL_", CutterColors, ActorFolder));
            TutorialStretchBuilder.ImportClips(CutterPath, loop: false, keepMaterials: true);
            File.Copy($"{ForestSource}/FBX/CutterSteps.fbx", CutterStepsPath, true);
            AssetDatabase.ImportAsset(CutterStepsPath, ImportAssetOptions.ForceUpdate);
            TutorialStretchBuilder.ImportClips(CutterStepsPath, loop: true);
        }

        /// <summary>From the kit's folder if it is there, else the copy already in the project again (for its materials).</summary>
        static void Import(string source, string path, Dictionary<string, Material> materials)
        {
            if (File.Exists(source))
            {
                MillToSaltcoastBuilder.ImportModel(source, path, materials);
                return;
            }

            string copy = Path.GetTempFileName();
            File.Copy(path, copy, true);
            MillToSaltcoastBuilder.ImportModel(copy, path, materials);
            File.Delete(copy);
        }

        static void Refresh(string source, string path)
        {
            if (File.Exists(source))
            {
                File.Copy(source, path, true);
                AssetDatabase.ImportAsset(path);
            }
        }

        static Dictionary<string, Material> Painted(string prefix, Dictionary<string, string> colors, string folder)
        {
            var materials = new Dictionary<string, Material>();
            foreach (KeyValuePair<string, string> pair in colors)
            {
                Material material = MillToSaltcoastBuilder.PaintedMaterial(prefix + pair.Key, outlined: true, folder);
                material.SetFloat("_UseShade", 0f);
                ColorUtility.TryParseHtmlString("#" + pair.Value, out Color color);
                material.SetColor("_Albedo", color);
                materials[material.name] = material;
            }

            return materials;
        }

        static Material Water()
        {
            Material water = MillToSaltcoastBuilder.ModelMaterial("GD_water", "Echo/Water", Folder);
            water.SetColor("_Deep", new Color(0.17f, 0.44f, 0.5f));
            water.SetColor("_Bright", new Color(0.4f, 0.7f, 0.72f));
            water.SetFloat("_Speed", 2.8f);
            return water;
        }

        static Material LanternLight()
        {
            Material light = MillToSaltcoastBuilder.ModelMaterial("GD_light", "Echo/Glow", Folder);
            light.SetColor("_BaseColor", new Color(1f, 0.78f, 0.38f));
            light.SetFloat("_Strength", 1.7f);
            return light;
        }

        /// <summary>What still glows in the stumps of the Root Hall — warm amber-gold heartwood rings harmonised with Greenwood's cedar/moss/lantern palette.</summary>
        static Material RingLight()
        {
            Material light = MillToSaltcoastBuilder.ModelMaterial("GD_ring", "Echo/Glow", Folder);
            light.SetColor("_BaseColor", new Color(0.95f, 0.78f, 0.44f));
            light.SetFloat("_Strength", 0.92f);
            return light;
        }

        static Material Mist()
        {
            Material mist = MillToSaltcoastBuilder.PaintedMaterial("GD_mist", outlined: false, Folder);
            mist.SetFloat("_ShadowTint", 0.93f);
            mist.SetColor("_ShadowHue", new Color(0.92f, 0.88f, 1.1f));
            mist.SetFloat("_Threshold", 0.12f);
            return mist;
        }

        /// <summary>The violet the woodcutter is made of while he comes and goes, and the Belfry Stag's echoes.</summary>
        public static Material Memory()
        {
            Material memory = MillToSaltcoastBuilder.ModelMaterial("CT_memory", "Echo/Memory", ActorFolder);
            memory.SetColor("_Deep", new Color(0.36f, 0.16f, 0.62f));
            memory.SetColor("_Bright", new Color(0.8f, 0.62f, 1f));
            memory.SetColor("_Rim", new Color(0.93f, 0.8f, 1f));
            return memory;
        }

        // ---- Placing ----------------------------------------------------------------------------------------------

        /// <summary>What <see cref="Place"/> put into the scene that the rules need again.</summary>
        public sealed class Placed
        {
            public Transform Wheel;

            /// <summary>The ground people stand on: the land's own mesh.</summary>
            public MeshCollider Land;

            /// <summary>The same behind the gate, and the boards between the trees.</summary>
            public MeshCollider UpperLand;

            /// <summary>Everything that has the world's origin.</summary>
            public Transform Whole;

            /// <summary>What may come between the camera and a player.</summary>
            public readonly List<Object> Scenery = new List<Object>();
        }

        public static Placed Place(Placement placement, Upper upper)
        {
            var placed = new Placed();
            Transform land = placed.Whole = new GameObject("Land").transform;
            foreach (string[] modules in new[] { Whole, upper.modules })
            {
                foreach (string module in modules)
                {
                    MillToSaltcoastBuilder.Place(module, land, Vector3.zero, 0f, Folder);
                }
            }

            foreach (string part in new[] { "GD_Water", "GD_Light", "GD_Shafts", "GU_Water", "GU_Light", "GU_Shafts", "GU_Rings", "GU_Mist" })
            {
                Cast(land.Find(part), ShadowCastingMode.Off);
            }

            Cast(land.Find("GD_Dapple"), ShadowCastingMode.ShadowsOnly);
            Cast(land.Find("GU_Dapple"), ShadowCastingMode.ShadowsOnly);
            placed.Land = Solidify(land.Find(Land));
            placed.UpperLand = Solidify(land.Find("GU_Land"));

            // The outline of the walkable ground, where a bank, rocks, a rail or the gorge stop people; and the boards between the
            // trees as a floor.
            MillToSaltcoastBuilder.Place(LandEdge, land, Vector3.zero, 0f, Folder);
            foreach (string part in new[] { LandEdge, "GU_Edge", "GU_Deck" })
            {
                Solidify(land.Find(part));
                foreach (Renderer renderer in land.Find(part).GetComponentsInChildren<Renderer>())
                {
                    renderer.enabled = false;
                }
            }

            Transform works = new GameObject("Bridges and Goods").transform;
            Transform houses = new GameObject("Lodges").transform;
            placed.Wheel = Stand(works, placement.wheel);
            foreach (Spot piece in All(placement.pieces, upper.pieces))
            {
                Stand(piece.module == Lodge || piece.module == Logs ? houses : works, piece);
                if (piece.module == Lodge && piece.yaw != 0f)
                {
                    MillToSaltcoastBuilder.Place(LodgeSide, houses, piece.Position, 0f, Folder);
                    MillToSaltcoastBuilder.Place(LodgeMoss, houses, piece.Position, 0f, Folder);
                }
            }

            Transform near = new GameObject("Cedars").transform;
            Transform far = new GameObject("Far Cedars").transform;
            foreach (Spot tree in All(placement.trees, upper.trees))
            {
                Transform parent = tree.near ? near : far;
                foreach (string part in tree.near ? new[] { "GD_Cedar", "GD_Ivy" } : new[] { "GD_Trunk" })
                {
                    tree.module = part;
                    Stand(parent, tree);
                }

                if (tree.crown)
                {
                    // The broken light on the road comes from GD_Dapple; whole crowns would leave it in the dark.
                    tree.module = "GD_Crown";
                    Cast(Stand(parent, tree), ShadowCastingMode.Off);
                }
            }

            foreach (Transform root in new[] { land, works, houses, near, far })
            {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                {
                    renderer.gameObject.isStatic = !renderer.transform.IsChildOf(placed.Wheel);
                }
            }

            placed.Scenery.Add(houses);
            placed.Scenery.Add(near);
            return placed;
        }

        static IEnumerable<Spot> All(params Spot[][] lists)
        {
            foreach (Spot[] list in lists)
            {
                foreach (Spot spot in list)
                {
                    yield return spot;
                }
            }
        }

        static MeshCollider Solidify(Transform piece)
        {
            MeshFilter filter = piece.GetComponentInChildren<MeshFilter>();
            var solid = filter.gameObject.AddComponent<MeshCollider>();
            solid.sharedMesh = filter.sharedMesh;
            return solid;
        }

        static Transform Stand(Transform parent, Spot spot)
        {
            Transform placed = MillToSaltcoastBuilder.Place(spot.module, parent, spot.Position, spot.yaw, Folder).transform;
            placed.localScale *= spot.scale;
            return placed;
        }

        static void Cast(Transform piece, ShadowCastingMode mode)
        {
            foreach (Renderer renderer in piece.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = mode;
            }
        }
    }
}
