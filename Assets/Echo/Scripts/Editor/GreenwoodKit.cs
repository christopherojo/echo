using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// Greenwood's models: the settlement kit in Art/Blender/Greenwood/Approach at the places in its modules.json, and the
    /// forest round it from Art/Blender/Claude/Greenwood. The kit's own cedars, rails and flat stream are left out: the
    /// forest kit has them split, on every open edge, and running.
    /// </summary>
    internal static class GreenwoodKit
    {
        const string KitSource = "Art/Blender/Greenwood/Approach";
        const string ForestSource = "Art/Blender/Claude/Greenwood";
        const string CutterSource = "Art/Blender/Greenwood/Cutter";
        const string Folder = "Assets/Echo/Art/Environments/Greenwood";
        const string ActorFolder = "Assets/Echo/Art/Characters/Greenwood";
        const string ListPath = Folder + "/GreenwoodApproach.json";

        public const string CutterPath = ActorFolder + "/Cutter.fbx";

        /// <summary>The measured path of the axe's edge, for each take.</summary>
        public const string ContactPath = ActorFolder + "/Cutter.contact.json";

        const string WheelModule = "GW_Wheel";

        static readonly string[] Modules = { "GW_Court", "GW_Landing", "GW_Lodge", "GW_Logs", "GW_Rise", "GW_Span", "GW_Step", "GW_Stump", WheelModule };

        /// <summary>Boards and moss for a lodge that turns its bare side to the camera.</summary>
        const string LodgeSide = "GD_LodgeSide";
        const string LodgeMoss = "GD_LodgeMoss";

        /// <summary>One piece each, with the road's origin, but the lodge's and the cedar's.</summary>
        static readonly string[] Forest = { "GD_Ground", "GD_Water", "GD_Rocks", "GD_Plants", "GD_Rails", "GD_Works", "GD_Light", "GD_Shafts", "GD_Dapple", LodgeSide, LodgeMoss, "GD_Trunk", "GD_Crown" };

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

        [System.Serializable]
        sealed class KitList
        {
            public KitPiece[] unity;
        }

        [System.Serializable]
        sealed class KitPiece
        {
            public string module;
            public float[] position;
            public float yaw;
        }

        [System.Serializable]
        sealed class Grove
        {
            public Spot wheel;
            public Spot[] trees;
        }

        /// <summary>
        /// Written by Art/Blender/Claude/Greenwood/build.py, like the wheel's place. Near ones stand by the road; only far
        /// crowns are ever in the picture.
        /// </summary>
        [System.Serializable]
        sealed class Spot
        {
            public float x;
            public float y;
            public float z;
            public float yaw;
            public float scale;
            public bool near;
            public bool crown;
        }

        // ---- Import -----------------------------------------------------------------------------------------------

        public static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            Refresh($"{KitSource}/modules.json", ListPath);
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
                ["GD_leafy"] = leafy,
                ["GD_water"] = Water(),
                ["GD_light"] = LanternLight(),
                ["GD_shaft"] = ArenaSceneBuilder.GlowMaterial("ForestShaft", new Color(1f, 0.93f, 0.68f), 0.055f),
            };
            foreach (string module in Forest)
            {
                Import($"{ForestSource}/FBX/{module}.fbx", $"{Folder}/{module}.fbx", forest);
            }

            ArenaSceneBuilder.EnsureFolder(ActorFolder);
            Refresh($"{CutterSource}/contact.json", ContactPath);
            Import($"{CutterSource}/Cutter.fbx", CutterPath, Painted("TL_", CutterColors, ActorFolder));
            TutorialStretchBuilder.ImportClips(CutterPath, loop: false, keepMaterials: true);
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

        /// <summary>The violet the woodcutter is made of while he comes and goes.</summary>
        public static Material Memory()
        {
            Material memory = MillToSaltcoastBuilder.ModelMaterial("CT_memory", "Echo/Memory", ActorFolder);
            memory.SetColor("_Deep", new Color(0.36f, 0.16f, 0.62f));
            memory.SetColor("_Bright", new Color(0.8f, 0.62f, 1f));
            memory.SetColor("_Rim", new Color(0.93f, 0.8f, 1f));
            return memory;
        }

        // ---- Placing ----------------------------------------------------------------------------------------------

        /// <summary>Puts everything in its place. Returns the wheel, and in <paramref name="scenery"/> what may hide a player.</summary>
        public static Transform Place(List<Object> scenery)
        {
            Transform road = new GameObject("Settlement Road").transform;
            Transform houses = new GameObject("Lodges").transform;
            var grove = JsonUtility.FromJson<Grove>(File.ReadAllText($"{ForestSource}/placement.json"));
            Transform wheel = Stand(WheelModule, road, grove.wheel);
            foreach (KitPiece piece in JsonUtility.FromJson<KitList>(File.ReadAllText(ListPath)).unity)
            {
                if (piece.module == WheelModule || System.Array.IndexOf(Modules, piece.module) < 0)
                {
                    continue;
                }

                bool tall = piece.module == "GW_Lodge" || piece.module == "GW_Logs";
                var at = new Vector3(piece.position[0], piece.position[1], piece.position[2]);
                MillToSaltcoastBuilder.Place(piece.module, tall ? houses : road, at, piece.yaw, Folder);
                if (piece.module == "GW_Lodge" && piece.yaw != 0f)
                {
                    MillToSaltcoastBuilder.Place(LodgeSide, houses, at, 0f, Folder);
                    MillToSaltcoastBuilder.Place(LodgeMoss, houses, at, 0f, Folder);
                }
            }

            Transform forest = new GameObject("Forest").transform;
            foreach (string module in Forest)
            {
                if (module != "GD_Trunk" && module != "GD_Crown" && module != LodgeSide && module != LodgeMoss)
                {
                    MillToSaltcoastBuilder.Place(module, forest, Vector3.zero, 0f, Folder);
                }
            }

            Cast(forest.Find("GD_Water"), ShadowCastingMode.Off);
            Cast(forest.Find("GD_Light"), ShadowCastingMode.Off);
            Cast(forest.Find("GD_Shafts"), ShadowCastingMode.Off);
            Cast(forest.Find("GD_Dapple"), ShadowCastingMode.ShadowsOnly);

            Transform near = new GameObject("Cedars").transform;
            Transform far = new GameObject("Far Cedars").transform;
            foreach (Spot tree in grove.trees)
            {
                Transform parent = tree.near ? near : far;
                Stand("GD_Trunk", parent, tree);
                if (tree.crown)
                {
                    // The broken light on the road comes from GD_Dapple; whole crowns would leave it in the dark.
                    Cast(Stand("GD_Crown", parent, tree), ShadowCastingMode.Off);
                }
            }

            foreach (Transform root in new[] { road, houses, forest, near, far })
            {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                {
                    renderer.gameObject.isStatic = !renderer.transform.IsChildOf(wheel);
                }
            }

            scenery.Add(houses);
            scenery.Add(near);
            return wheel;
        }

        static Transform Stand(string module, Transform parent, Spot spot)
        {
            Transform placed = MillToSaltcoastBuilder.Place(module, parent, new Vector3(spot.x, spot.y, spot.z), spot.yaw, Folder).transform;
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
