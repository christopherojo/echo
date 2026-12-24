using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Echo.Arena;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// Saltcoast past the market's salt gate, in the same scene (docs/production/tasks/006, D50, D51): north through the
    /// twin-bell lock and the customs yard, then round a cove. The land is one sculpted model with its own mesh as the
    /// floor (Art/Blender/Claude/SaltcoastLand, whose land.py holds the same places as this file): up the cliff to a
    /// lookout from which the Guard-lord's court is seen, down to the tide flats, over two channels with an islet between
    /// them, and up the headland to her. The lock, the arcades, beacons and bells come from the kits in Art/Blender/Saltcoast.
    /// </summary>
    internal static class SaltcoastUpperBuilder
    {
        const string Kit = "Art/Blender/Saltcoast";
        const string Folder = "Assets/Echo/Art/Environments/Saltcoast";
        const string LandSource = "Art/Blender/Claude/SaltcoastLand";
        const string LandFolder = "Assets/Echo/Art/Environments/SaltcoastLand";
        const string ActorFolder = "Assets/Echo/Art/Characters/Saltcoast";
        const string LordSource = "Art/Blender/Claude/GuardLord";
        const string LordPath = ActorFolder + "/GuardLord.fbx";
        const string MachinePath = ActorFolder + "/CustomsMachine.fbx";
        const string LordConfigPath = "Assets/Echo/Config/GuardLord.asset";
        const string MachineConfigPath = "Assets/Echo/Config/CustomsMachine.asset";
        const string MachineShieldPath = "Assets/Echo/Config/MachineShield.asset";
        const string TideConfigPath = "Assets/Echo/Config/DryTide.asset";
        const string QuickTideConfigPath = "Assets/Echo/Config/DryTideQuick.asset";
        const string LevelConfigPath = "Assets/Echo/Config/SaltcoastLevel.asset";
        const string LedgeFightPath = "Assets/Echo/Config/SaltcoastLedge.asset";
        const string IslandFightPath = "Assets/Echo/Config/SaltcoastIsland.asset";
        const string HeadlandFightPath = "Assets/Echo/Config/SaltcoastHeadland.asset";
        const string OverlookPath = "Assets/Echo/Config/SaltcoastOverlook.asset";

        const float Height = SaltcoastMarketBuilder.LandingHeight;

        public static readonly Vector3 LockCheckpoint = new Vector3(12f, Height, 342.7f);

        /// <summary>In the lock's passage, past its gate: too narrow to miss, and out of reach until the gate is open.</summary>
        public static readonly Vector3 YardCheckpoint = new Vector3(12f, Height, 358.2f);

        /// <summary>Right behind the yard's gate, immediately after defeating CustomsMachine (PT-23).</summary>
        public static readonly Vector3 LedgeCheckpoint = new Vector3(12f, Height, 373.4f);

        /// <summary>On the west strand, before the first channel.</summary>
        public static readonly Vector3 StrandCheckpoint = new Vector3(37.2f, Height, 388.2f);

        /// <summary>On the beach behind the second channel.</summary>
        public static readonly Vector3 RefugeCheckpoint = new Vector3(56.5f, Height, 407f);

        /// <summary>At the foot of the court's steps.</summary>
        public static readonly Vector3 TerraceCheckpoint = new Vector3(24.5f, TerraceHeight, 418f);

        /// <summary>Where the court is seen across the cove.</summary>
        static readonly Vector3 Lookout = new Vector3(18f, 4.2f, 395f);

        public static readonly Vector3 MachinePosition = new Vector3(12f, Height, 365.5f);

        /// <summary>The court stands on the headland, over everything else.</summary>
        public const float CourtHeight = 6.5f;
        const float TerraceHeight = 5.5f;
        const float SeaHeight = -2.4f;

        /// <summary>The channels lie lower: what the tide floods, and what it doesn't.</summary>
        const float ChannelDrop = 0.35f;
        public static readonly Vector3 LordPosition = new Vector3(24.5f, CourtHeight, 430.6f);

        /// <summary>The kit's court is 12 m across; hers is this much larger, and what stands round it further apart.</summary>
        const float CourtScale = 1.25f;

        /// <summary>11.5 m apart, against the north wall: nobody can stand behind them, and one player can't reach both at once.</summary>
        static readonly Vector3[] CourtBells = { new Vector3(18.75f, 0f, 436.2f), new Vector3(30.25f, 0f, 436.2f) };

        // The same places as in land.py. The yard is expanded to 16.8 m x 12.2 m for generous combat breathing room (PT-26).
        static readonly Rect Yard = Blockout.Area(3.6f, 20.4f, 359.4f, 371.6f);
        static readonly Rect YardGate = Blockout.Area(10f, 14f, 371.6f, 372.6f);
        static readonly Rect WestChannel = Blockout.Area(42f, 50f, 385.1f, 390.9f);
        static readonly Rect EastChannel = Blockout.Area(54.1f, 59.9f, 395f, 403f);
        static readonly Rect CourtSteps = Blockout.Area(22f, 27f, 420.5f, 423.4f);
        static readonly Rect SeaCourt = Blockout.Area(17.57f, 31.43f, 423.4f, 437.6f);

        /// <summary>Where the Guard-lord's feet may be: clear of the walls, the beacons and the bells, near enough to reach everything.</summary>
        static readonly Rect LordGround = Blockout.Area(18.6f, 30.4f, 424.6f, 435.1f);

        /// <summary>The kit's other colours, in the market's light: white and blue cloth, warm stone, clear water.</summary>
        static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
        {
            ["salmon"] = "f5efe4", ["blue"] = "4f78bf", ["cool"] = "cdb8a0", ["pale"] = "d9c8b2", ["stone"] = "b9a793", ["bark"] = "4c3330",
            ["foam"] = "eef8f5", ["water"] = "93dafa", ["river"] = "3f9fc0", ["ocean"] = "2a78ab", ["ice"] = "b5eef2",
            ["leaf"] = "7fa04c", ["moss"] = "5c8440", ["bud"] = "b52f76", ["petal"] = "e0589f",
        };

        /// <summary>Where one piece needs a colour of its own.</summary>
        static readonly Dictionary<string, Dictionary<string, string>> OwnColors = new Dictionary<string, Dictionary<string, string>>
        {
            ["TL_Flowers"] = new Dictionary<string, string> { ["salmon"] = "cf3f8a" },
            ["TL_SealedCargo"] = new Dictionary<string, string> { ["salmon"] = "c2553f" },
            ["Breaker"] = new Dictionary<string, string>
            {
                ["turquoise"] = "2f93b4", ["foam"] = "f4fbfa", ["water"] = "8fd8f2", ["river"] = "3f9fc0", ["ice"] = "b5eef2", ["pearl"] = "f7f3ea",
            },
        };

        /// <summary>The machine and the Guard-lord keep the colours they were painted with.</summary>
        static readonly Dictionary<string, string> ActorColors = new Dictionary<string, string>
        {
            ["bark"] = "4c3330", ["brass"] = "dca956", ["bright"] = "ffe097", ["bronze"] = "905a33", ["chalk"] = "c3ada4", ["ink"] = "48384c",
            ["lime"] = "f4d8ac", ["navy"] = "2b4a86", ["pearl"] = "efe2cd", ["skin"] = "ad6d47", ["turquoise"] = "238e99", ["wood"] = "744636",
            ["vein"] = "d3a1ff",
        };

        static readonly string[] Lists = { "Upper", "SeaCourt", "Customs" };

        /// <summary>The kits' floors, cliffs and seas, which the land replaces, and what is placed or replaced by code.</summary>
        static readonly HashSet<string> Left = new HashSet<string>
        {
            "TL_Court", "TL_Refuge", "TL_Channel", "TL_Compass", "TL_Cliffs", "TL_PortRow", "TL_Harbour", "TL_Sailboat", "TL_Ward", "TL_Stand", "TL_Bell", "TL_Flowers", "TL_Gauge",
        };

        static readonly string[] Land = { "SL_Land", "SL_Cliff", "SL_Stone", "SL_Town", "SL_Plants", "SL_Sea", "SL_Rail" };

        // ---- Import -----------------------------------------------------------------------------------------------

        public static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var shared = new Dictionary<string, Material>();
            foreach (KeyValuePair<string, string> pair in TideLockSceneBuilder.Colors)
            {
                shared["TL_" + pair.Key] = shared["QM_" + pair.Key] = Painted("TL_" + pair.Key, pair.Value, Folder);
            }

            foreach (KeyValuePair<string, string> pair in Colors)
            {
                shared["TL_" + pair.Key] = Painted("TL_" + pair.Key, pair.Value, Folder);
            }

            if (Directory.Exists(Kit))
            {
                foreach ((string module, string source) in Modules())
                {
                    if (!File.Exists(source))
                    {
                        continue;
                    }

                    // A thin, open sheet: shown from both sides, and without the ink outline, which would show through it as black shards.
                    bool sheet = module == "Breaker";
                    Dictionary<string, Material> materials = shared;
                    if (OwnColors.TryGetValue(module, out Dictionary<string, string> own))
                    {
                        materials = new Dictionary<string, Material>(shared);
                        foreach (KeyValuePair<string, string> pair in own)
                        {
                            materials["TL_" + pair.Key] = Painted($"{module}_{pair.Key}", pair.Value, Folder, sheet);
                        }
                    }

                    string path = $"{Folder}/{module}.fbx";
                    MillToSaltcoastBuilder.ImportModel(source, path, materials);
                    if (sheet)
                    {
                        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                        importer.importBlendShapes = true;
                        importer.importAnimation = false;
                        importer.SaveAndReimport();
                    }
                }
            }

            ImportLand();
            ArenaSceneBuilder.EnsureFolder(ActorFolder);
            var actors = new Dictionary<string, Material>();
            foreach (KeyValuePair<string, string> pair in ActorColors)
            {
                actors["TL_" + pair.Key] = Painted("SC_" + pair.Key, pair.Value, ActorFolder);
            }

            foreach ((string source, string path) in new[] { ($"{LordSource}/GuardLord.fbx", LordPath), ($"{Kit}/CustomsMachine/CustomsMachine.fbx", MachinePath) })
            {
                if (File.Exists(source))
                {
                    MillToSaltcoastBuilder.ImportModel(source, path, actors);
                    TutorialStretchBuilder.ImportClips(path, loop: false, keepMaterials: true);
                }
            }
        }

        static void ImportLand()
        {
            ArenaSceneBuilder.EnsureFolder(LandFolder);
            var materials = new Dictionary<string, Material>
            {
                ["SL_painted"] = MillToSaltcoastBuilder.PaintedMaterial("SL_painted", outlined: true, LandFolder),
                ["SL_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("SL_leafy", outlined: false, LandFolder),
                ["SL_sea"] = MillToSaltcoastBuilder.ModelMaterial("SL_sea", "Echo/Water", LandFolder),
            };
            materials["SL_sea"].SetFloat("_Painted", 1f);
            materials["SL_sea"].SetFloat("_Speed", 0.35f);
            materials["SL_unseen"] = materials["SL_painted"];

            // The ground has its shade painted on; an outline would draw every fold of it.
            Material ground = MillToSaltcoastBuilder.PaintedMaterial("SL_ground", outlined: false, LandFolder);
            foreach (string module in Land)
            {
                var own = new Dictionary<string, Material>(materials);
                if (module == "SL_Land")
                {
                    own["SL_painted"] = ground;
                }

                MillToSaltcoastBuilder.ImportModel($"{LandSource}/FBX/{module}.fbx", $"{LandFolder}/{module}.fbx", own);
            }
        }

        internal static Material Painted(string name, string hex, string folder, bool sheet = false)
        {
            Material material = MillToSaltcoastBuilder.PaintedMaterial(name, !sheet, folder);
            material.SetFloat("_Cull", (float)(sheet ? CullMode.Off : CullMode.Back));
            material.SetFloat("_UseShade", 0f);
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            material.SetColor("_Albedo", color);
            return material;
        }

        /// <summary>Every module the lists name, with its file.</summary>
        static IEnumerable<(string Module, string Source)> Modules()
        {
            var seen = new HashSet<string>();
            foreach (string kit in Lists)
            {
                foreach (KitPiece piece in Pieces(kit))
                {
                    bool used = !Left.Contains(piece.module) || piece.module == "TL_Sailboat";
                    if (!used || !seen.Add(piece.module))
                    {
                        continue;
                    }

                    string own = $"{Kit}/{kit}/FBX/{piece.module}.fbx";
                    yield return (piece.module, File.Exists(own) ? own : $"{Kit}/Market/FBX/{piece.module}.fbx");
                }
            }

            yield return ("QM_Skiff", $"{Kit}/Market/FBX/QM_Skiff.fbx");
            yield return ("Breaker", $"{Kit}/DryTideV2/Breaker.fbx");
        }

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

            public Vector3 At => new Vector3(position[0], position[1], position[2]);
        }

        static KitPiece[] Pieces(string kit)
        {
            string jsonPath = $"{Kit}/{kit}/modules.json";
            if (File.Exists(jsonPath))
            {
                return JsonUtility.FromJson<KitList>(File.ReadAllText(jsonPath)).unity;
            }

            return FallbackPieces(kit);
        }

        /// <summary>Worktree-safe placement fallback when untracked Art/Blender/Saltcoast/modules.json is not present.</summary>
        static KitPiece[] FallbackPieces(string kit)
        {
            static KitPiece P(string module, float x, float y, float z, float yaw) =>
                new KitPiece { module = module, position = new[] { x, y, z }, yaw = yaw };

            if (kit == "Customs")
            {
                return new[]
                {
                    P("TL_Arcade", 6.67f, Height, 361.5f, -90f),
                    P("TL_Arcade", 6.67f, Height, 365.5f, -90f),
                    P("TL_Arcade", 6.67f, Height, 369.5f, -90f),
                    P("TL_Arcade", 17.33f, Height, 361.5f, 90f),
                    P("TL_Curb", 6.23f, Height, 361.5f, 0f),
                    P("TL_Curb", 6.23f, Height, 365.5f, 0f),
                    P("TL_Curb", 6.23f, Height, 369.5f, 0f),
                    P("TL_Curb", 17.77f, Height, 361.5f, 0f),
                    P("TL_Curb", 17.77f, Height, 365.5f, 0f),
                    P("TL_Curb", 17.77f, Height, 369.5f, 0f),
                    P("TL_Curb", 8.0f, Height, 359.73f, -90f),
                    P("TL_Curb", 16.0f, Height, 359.73f, -90f),
                    P("TL_Curb", 8.0f, Height, 371.27f, -90f),
                    P("TL_Curb", 16.0f, Height, 371.27f, -90f),
                    P("TL_SealedCargo", 8.0f, Height, 364.0f, 0f),
                    P("TL_SealedCargo", 8.0f, Height, 365.2f, 0f),
                    P("TL_SealedCargo", 8.0f, 1.88f, 364.6f, 0f),
                    P("TL_SealedCargo", 16.0f, Height, 369.0f, 0f),
                    P("TL_SealedCargo", 22.5f, 1.65f, 365.23f, 0f),
                    P("TL_Derrick", 19.0f, Height, 365.5f, 0f),
                    P("TL_Drum", 19.0f, 2.05f, 365.5f, 0f),
                };
            }

            if (kit == "SeaCourt")
            {
                return new[]
                {
                    P("TL_Portal", 12.0f, Height, 399.5f, 0f),
                    P("TL_Beacon", 6.78f, Height, 388.2f, 0f),
                    P("TL_Beacon", 17.22f, Height, 388.2f, 0f),
                    P("TL_Beacon", 6.78f, Height, 398.8f, 0f),
                    P("TL_Beacon", 17.22f, Height, 398.8f, 0f),
                    P("TL_Balcony", 6.23f, Height + 0.6f, 390.0f, -90f),
                    P("TL_Balcony", 6.23f, Height + 0.6f, 393.5f, -90f),
                    P("TL_Balcony", 6.23f, Height + 0.6f, 397.0f, -90f),
                    P("TL_Balcony", 17.77f, Height + 0.6f, 390.0f, -90f),
                    P("TL_Balcony", 17.77f, Height + 0.6f, 393.5f, -90f),
                    P("TL_Balcony", 17.77f, Height + 0.6f, 397.0f, -90f),
                    P("TL_Curb", 6.23f, Height, 389.5f, 0f),
                    P("TL_Curb", 6.23f, Height, 393.5f, 0f),
                    P("TL_Curb", 6.23f, Height, 397.5f, 0f),
                    P("TL_Curb", 17.77f, Height, 389.5f, 0f),
                    P("TL_Curb", 17.77f, Height, 393.5f, 0f),
                    P("TL_Curb", 17.77f, Height, 397.5f, 0f),
                    P("TL_Curb", 8.0f, Height, 399.27f, -90f),
                    P("TL_Curb", 16.0f, Height, 399.27f, -90f),
                };
            }

            return System.Array.Empty<KitPiece>();
        }

        // ---- Scene ------------------------------------------------------------------------------------------------

        /// <summary>Everything from the salt gate to the end of the build. Returns the scenery that may hide a player.</summary>
        public static List<Object> Build(PlayerJoinManager joinManager, GameObject hud, SharedAssets assets)
        {
            Transform saltGate = SaltcoastMarketBuilder.BuildGate(joinManager);
            List<Object> scenery = TideLockSceneBuilder.BuildLock(Height,
                new[] { TideLockSceneBuilder.Bridge, TideLockSceneBuilder.Court, TideLockSceneBuilder.Passage }, SaltcoastMarketBuilder.Steps, Yard, joinManager, hud);

            // One piece of coast. Laid out so that it never hides a player for long, and so large that it could not fade: it
            // stays out of the scenery that does.
            Transform coast = new GameObject("Saltcoast Land").transform;
            BuildLand(coast);
            Transform upper = new GameObject("Saltcoast Upper").transform;
            PlaceScenery(upper);
            BuildQuay(upper);
            BuildCollision();

            LiftGate yardGate = BuildYardGate();
            BuildMachine(joinManager, hud, yardGate);
            BuildTide(joinManager, "Dry Tide West", WestChannel, true, TideConfigPath);
            BuildTide(joinManager, "Dry Tide East", EastChannel, false, QuickTideConfigPath);
            BuildCrabFights(joinManager, assets);
            BuildOverlook(joinManager);
            Transform spring = TideLockSceneBuilder.BuildSpring(new Vector3(21.9f, 0f, 418.6f), TideLockSceneBuilder.Config(), joinManager);
            spring.position += Vector3.up * TerraceHeight;
            BuildCourt(joinManager, hud);

            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Lock Checkpoint", LockCheckpoint, 2, LevelConfigPath, 3.2f);
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Yard Checkpoint", YardCheckpoint, 3, LevelConfigPath);
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Post-Customs Checkpoint", LedgeCheckpoint, 4, LevelConfigPath);
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Strand Checkpoint", StrandCheckpoint, 5, LevelConfigPath);
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Refuge Checkpoint", RefugeCheckpoint, 6, LevelConfigPath);
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Terrace Checkpoint", TerraceCheckpoint, 7, LevelConfigPath);
            scenery.Add(upper);
            scenery.Add(saltGate);
            scenery.Add(yardGate.transform);
            return scenery;
        }

        static GameObject Place(string module, Transform parent, Vector3 position, float yaw = 0f) =>
            MillToSaltcoastBuilder.Place(module, parent, position, yaw, Folder);

        /// <summary>The sculpted coast, where its file puts it. Its ground is what people walk on, and its rail what stops them at the edge.</summary>
        static void BuildLand(Transform coast)
        {
            foreach (string module in Land)
            {
                WarFrontSceneBuilder.PlaceGround(module, coast, LandFolder);
            }

            foreach (string module in new[] { "SL_Land", "SL_Rail" })
            {
                foreach (MeshFilter filter in coast.Find(module).GetComponentsInChildren<MeshFilter>())
                {
                    filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    filter.GetComponent<Renderer>().enabled = module != "SL_Rail";
                }
            }

            foreach (Renderer sea in coast.Find("SL_Sea").GetComponentsInChildren<Renderer>())
            {
                sea.shadowCastingMode = ShadowCastingMode.Off;
            }

            Physics.SyncTransforms();
        }

        /// <summary>A place on the land.</summary>
        static Vector3 OnLand(float x, float z)
        {
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 30f, z), Vector3.down, 40f))
            {
                if (hit.collider.transform.root.name == "Saltcoast Land" && hit.normal.y > 0.5f)
                {
                    return hit.point;
                }
            }

            Debug.LogError($"[Echo] There is no land at ({x}, {z}).");
            return new Vector3(x, Height, z);
        }

        static void PlaceScenery(Transform upper)
        {
            foreach (string kit in Lists)
            {
                foreach (KitPiece piece in Pieces(kit))
                {
                    if (Lay(piece, out Vector3 at, out Vector3 scale))
                    {
                        Dress(piece.module, upper, at, piece.yaw, scale);
                    }
                }
            }

            foreach (float z in new[] { 368.4f, 370.4f })
            {
                Dress("TL_Curb", upper, new Vector3(20.6f, Height, z), 0f, new Vector3(1f, 0.8f, 0.55f)); // expanded yard's east edge
            }

            // At anchor in the cove and south of it.
            foreach ((float x, float z, float yaw) in new[] { (32f, 377.5f, -35f), (37.5f, 404.5f, 52f), (26.5f, 406.8f, 80f) })
            {
                MillToSaltcoastBuilder.Place("SM_Boat", upper, new Vector3(x, SeaHeight, z), yaw, SaltcoastMarketBuilder.Folder);
            }

            foreach ((float x, float z, float yaw) in new[] { (78f, 389f, 15f), (88f, 412f, -20f) })
            {
                Dress("TL_Sailboat", upper, new Vector3(x, SeaHeight + 0.2f, z), yaw);
            }

            Dress("QM_Skiff", upper, new Vector3(51.3f, 0.75f, 399.8f));

            // Left where the tide or the customs men put them. Solid.
            var goods = new GameObject("Quay Goods");
            goods.transform.SetParent(upper, false);
            foreach ((string module, float x, float z, float yaw) in new[]
            {
                ("SM_Barrels", 61.2f, 390.2f, 20f), ("SM_Baskets", 53.4f, 383.6f, -35f), ("SM_Baskets", 37.2f, 385.4f, 10f), ("SM_Barrels", 60.2f, 409.2f, 70f), ("SM_Baskets", 27.6f, 419.6f, 40f),
            })
            {
                MillToSaltcoastBuilder.Place(module, goods.transform, OnLand(x, z), yaw, SaltcoastMarketBuilder.Folder);
            }

            SceneryCollision.Add(new[] { goods });
        }

        /// <summary>Where a piece of the kit's lists stands now. False: part of the land now, or placed by its own code.</summary>
        static bool Lay(KitPiece piece, out Vector3 at, out Vector3 scale)
        {
            at = piece.At;
            scale = Vector3.one;
            if (Left.Contains(piece.module))
            {
                return false;
            }

            if (at.z < 372f)
            {
                // Shift yard perimeter architecture outward by ±2.85 m to frame the expanded 16.8 m Customs Yard (PT-26).
                if (at.z >= 359f && Mathf.Abs(at.x - 12f) > 2.5f)
                {
                    at.x += at.x < 12f ? -2.85f : 2.85f;
                }

                // The derrick stands in the middle of the east side, and further north a roof would hide the cliff path's foot.
                return piece.module != "TL_Arcade" || at.x < 12f || at.z < 364.5f;
            }

            // Leave Guard-lord's north archway visibly open onto the continuing Salt Pans exit path (PT-29).
            if (piece.module == "TL_LiftGate")
            {
                return false;
            }

            Vector3 from = at - new Vector3(12f, Height, 393.5f);
            if (from.z < -5f && piece.module != "TL_Beacon")
            {
                // The old straight road, and the court's front, which has a wall of its own.
                return false;
            }

            // The court, larger, and up on the headland. What stands on it keeps its size.
            at = LordPosition + new Vector3(from.x * CourtScale, from.y, from.z * CourtScale);
            bool standing = piece.module == "TL_Beacon" || piece.module == "TL_Portal" || piece.module == "TL_LiftGate";
            scale = standing ? Vector3.one : piece.module == "TL_Balcony" ? new Vector3(CourtScale, 1f, 1f) : new Vector3(1f, 1f, CourtScale);
            return true;
        }

        static void Dress(string module, Transform upper, Vector3 at, float yaw = 0f, Vector3? scale = null)
        {
            GameObject placed = MillToSaltcoastBuilder.Place(module, upper, at, yaw, Folder);
            if (placed == null)
            {
                return;
            }

            if (scale.HasValue)
            {
                // The file's own turn may swap its axes, so the wrapper carries the scale.
                Transform wrapper = new GameObject(module).transform;
                wrapper.SetParent(upper, false);
                wrapper.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                placed.transform.SetParent(wrapper, true);
                wrapper.localScale = scale.Value;
            }

            if (module == "QM_Skiff")
            {
                placed.transform.rotation = Quaternion.Euler(3f, -13f, 16f); // on its side
            }

            foreach (Renderer renderer in placed.GetComponentsInChildren<Renderer>())
            {
                renderer.gameObject.isStatic = true;
            }
        }

        /// <summary>The slabs of the expanded lock and yard stand solidly down into the water, with paved yard wings (PT-26).</summary>
        static void BuildQuay(Transform upper)
        {
            Material wall = Painted("QuayWall", "e6d8c2", Folder);
            Material foot = Painted("QuayFoot", "a89684", Folder);
            (Rect Slab, float Top)[] slabs =
            {
                (Blockout.Area(10f, 14f, 340.4f, 343.2f), 0.3f),
                (Blockout.Area(3.6f, 20.4f, 343.2f, 355.6f), 0.3f),
                (Blockout.Area(10f, 14f, 355.6f, 359.4f), 0.3f),
                (Blockout.Area(3.4f, 20.6f, 359.4f, 371.8f), Height - 0.01f),
            };
            foreach ((Rect slab, float top) in slabs)
            {
                Block("Quay Wall", slab, 0.12f, -1.5f, top, wall);
                Block("Quay Foot", slab, -0.12f, -3.2f, -1.5f, foot);
            }

            void Block(string name, Rect slab, float inset, float bottom, float top, Material material)
            {
                GameObject block = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, name, upper, material);
                block.transform.position = new Vector3(slab.center.x, (bottom + top) * 0.5f, slab.center.y);
                block.transform.localScale = new Vector3(slab.width - inset * 2f, top - bottom, slab.height - inset * 2f);
                block.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                block.isStatic = true;
            }
        }

        /// <summary>What the land itself doesn't do: the flat floors of the yard and the court, the court's steps, and what stands on them.</summary>
        static void BuildCollision()
        {
            Transform collision = new GameObject("Saltcoast Upper Collision").transform;
            Blockout.Floor(collision, Yard);
            Blockout.Floor(collision, YardGate, "Gate Sill");
            Blockout.Outline(collision, new[] { Yard }, TideLockSceneBuilder.Passage, YardGate);

            const float climb = CourtHeight - Height, terrace = TerraceHeight - Height;
            Blockout.Floor(collision, SeaCourt, "Court Floor").transform.position += Vector3.up * climb;
            var foot = new Vector3(CourtSteps.center.x, terrace, CourtSteps.yMin - 0.05f);
            var head = new Vector3(CourtSteps.center.x, climb, CourtSteps.yMax + 0.05f);
            Quaternion slope = Quaternion.LookRotation(head - foot);
            Blockout.Box(collision, "Court Steps", (foot + head) * 0.5f - slope * Vector3.up * 0.2f, new Vector3(CourtSteps.width, 0.4f, (head - foot).magnitude), slope);

            // The expanded yard: arcades pushed outward ±2.85 m on both sides, with cargo tucked cleanly to the margins (PT-26).
            Blockout.Solid(collision, "Arcade West", Blockout.Area(2.85f, 4.75f, 359.1f, 371.9f));
            Blockout.Solid(collision, "Arcade East", Blockout.Area(19.25f, 21.15f, 359.1f, 364.2f));
            Blockout.Solid(collision, "Cargo", Blockout.Area(4.55f, 5.75f, 363.4f, 365.8f));
            Blockout.Solid(collision, "Cargo", Blockout.Area(18.25f, 19.45f, 368.4f, 369.6f));

            // The court: beacons in the corners, and the bells with nothing but wall behind them.
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -6.6f, 6.6f })
                {
                    Vector3 beacon = LordPosition + new Vector3(6.52f * side, 0f, z);
                    Blockout.Solid(collision, "Beacon", Blockout.Area(beacon.x - 0.5f, beacon.x + 0.5f, beacon.z - 0.5f, beacon.z + 0.5f), 5f).transform.position += Vector3.up * climb;
                }
            }

            foreach (Vector3 bell in CourtBells)
            {
                Blockout.Solid(collision, "Bell Stand", Blockout.Area(bell.x - 1.2f, bell.x + 1.2f, bell.z - 0.32f, SeaCourt.yMax + 0.1f), 5f).transform.position += Vector3.up * climb;
            }

            collision.position += Vector3.up * Height;
        }

        /// <summary>Puts a <see cref="LiftGate"/> on <paramref name="host"/>. With a join manager it opens once somebody is past that Z.</summary>
        internal static LiftGate Gate(GameObject host, Transform gate, Collider block, Vector3 travel, PlayerJoinManager joinManager = null, float opensPastZ = 0f)
        {
            foreach (Transform part in gate.GetComponentsInChildren<Transform>())
            {
                Blockout.ClearStatic(part.gameObject);
            }

            var lift = host.AddComponent<LiftGate>();
            var serialized = new SerializedObject(lift);
            serialized.FindProperty("_gate").objectReferenceValue = gate;
            serialized.FindProperty("_block").objectReferenceValue = block;
            serialized.FindProperty("_travel").vector3Value = travel;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_opensPastZ").floatValue = opensPastZ;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return lift;
        }

        static LiftGate BuildYardGate()
        {
            var root = new GameObject("Yard Gate");
            var place = new Vector3(12f, Height, 371.7f);
            GameObject bars = MillToSaltcoastBuilder.Place("TL_LiftGate", root.transform, place, 0f, TideLockSceneBuilder.Folder);
            GameObject block = Blockout.Solid(root.transform, "Yard Gate Block", Blockout.Area(10f, 14f, 371.4f, 372.0f));
            block.transform.position += Vector3.up * Height;
            Blockout.ClearStatic(block);
            return Gate(root, bars.transform, block.GetComponent<Collider>(), Vector3.down * 3.6f);
        }

        // ---- The customs machine ----------------------------------------------------------------------------------

        static void BuildMachine(PlayerJoinManager joinManager, GameObject hud, LiftGate gate)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<CustomsMachineConfig>(MachineConfigPath);
            // Sync expanded Customs Yard roam footprint & faster turn speed (PT-26).
            config.RoamHalfExtents = new Vector2(6.4f, 5.0f);
            config.MaxRoamRadius = 9.0f;
            config.TurnSpeedMultiplier = 1.85f;
            EditorUtility.SetDirty(config);

            var shield = ArenaSceneBuilder.LoadOrCreateAsset<ShieldConfig>(MachineShieldPath);
            shield.TurnSpeed = 115f;
            EditorUtility.SetDirty(shield);

            // Subtle camera pull-back inside the expanded Customs Yard so the 360° spin & bull-rush charge breathe (PT-26).
            SharedCameraRig rig = Object.FindAnyObjectByType<SharedCameraRig>();
            if (rig != null)
            {
                var yardViewCfg = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>("Assets/Echo/Config/CustomsYardView.asset", created =>
                {
                    created.Inner = 5.5f;
                    created.Outer = 9.0f;
                    created.Pitch = 31f;
                    created.Distance = 24.5f;
                    created.Below = 0.08f;
                    created.ClearAir = 35f;
                    created.Smoothing = 0.55f;
                });
                var viewGo = new GameObject("Customs Yard Camera View");
                viewGo.transform.position = MachinePosition;
                var overlook = viewGo.AddComponent<CameraOverlook>();
                var overSo = new SerializedObject(overlook);
                overSo.FindProperty("_joinManager").objectReferenceValue = joinManager;
                overSo.FindProperty("_rig").objectReferenceValue = rig;
                overSo.FindProperty("_config").objectReferenceValue = yardViewCfg;
                overSo.ApplyModifiedPropertiesWithoutUndo();
            }

            (Transform root, Animator animator) = Actor("Customs Machine", MachinePath, MachinePosition, new Vector2(0.85f, 2.5f));
            var machine = root.gameObject.AddComponent<CustomsMachine>();
            var serialized = new SerializedObject(machine);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_shield").objectReferenceValue = shield;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            SetClips(serialized, MachinePath, ("_wake", "Wake"), ("_brace", "Brace"), ("_bash", "Bash"), ("_stagger", "BellStagger"), ("_shutdown", "Shutdown"));
            serialized.FindProperty("_shieldBone").objectReferenceValue = Bone(root, "Shield");
            serialized.FindProperty("_bellBone").objectReferenceValue = Bone(root, "Bell");
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            serialized.FindProperty("_bar").objectReferenceValue = Bar(hud, "Customs Machine");
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var yard = new SerializedObject(new GameObject("Customs Yard").AddComponent<CustomsYard>());
            yard.FindProperty("_joinManager").objectReferenceValue = joinManager;
            yard.FindProperty("_machine").objectReferenceValue = machine;
            yard.FindProperty("_gate").objectReferenceValue = gate;
            yard.FindProperty("_yard").rectValue = Yard;
            yard.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A stationary actor: a wrapper that turns, the model in it, and a solid body that swords find (radius, height).</summary>
        static (Transform, Animator) Actor(string name, string path, Vector3 position, Vector2 body)
        {
            Transform root = new GameObject(name).transform;
            root.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.back));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root);
            model.name = name + " Model";
            Animator animator = model.GetComponent<Animator>();
            if (animator == null)
            {
                animator = model.AddComponent<Animator>();
            }

            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.updateWhenOffscreen = true;
            }

            var solid = root.gameObject.AddComponent<CapsuleCollider>();
            solid.center = Vector3.up * (body.y * 0.5f);
            solid.radius = body.x;
            solid.height = body.y;
            return (root, animator);
        }

        static void SetClips(SerializedObject target, string path, params (string Field, string Clip)[] clips)
        {
            foreach ((string field, string clip) in clips)
            {
                target.FindProperty(field).objectReferenceValue = WarFrontSceneBuilder.Clip(path, clip);
            }
        }

        static Transform Bone(Transform root, string name)
        {
            foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == name)
                {
                    return bone;
                }
            }

            Debug.LogError($"[Echo] {root.name} has no bone called {name}.");
            return null;
        }

        internal static BossBar Bar(GameObject hud, string label)
        {
            (RectTransform bar, RectTransform fill) = MillToSaltcoastBuilder.BossBar(hud.transform, label);
            var component = bar.gameObject.AddComponent<BossBar>();
            var serialized = new SerializedObject(component);
            serialized.FindProperty("_fill").objectReferenceValue = fill;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        // ---- The dry tide -----------------------------------------------------------------------------------------

        const float WaveScale = 0.65f;

        /// <summary>
        /// The breaker is one skinned mesh, so its file keeps the turn from its up axis to ours on its root, which placing it
        /// overwrites. Puts that back, and checks that it lies along the channel, on the floor, with its trail behind it.
        /// </summary>
        static void LayAcross(GameObject breaker, SkinnedMeshRenderer lip)
        {
            breaker.transform.localRotation = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/Breaker.fbx").transform.localRotation;
            Bounds bounds = Measured(lip);
            Vector3 at = breaker.transform.position;
            if (bounds.max.x - at.x > at.x - bounds.min.x)
            {
                breaker.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * breaker.transform.localRotation;
                bounds = Measured(lip);
            }

            bool lies = bounds.size.z > 7f && bounds.size.x < 4f && bounds.size.y < 1.5f && Mathf.Abs(bounds.min.y - at.y) < 0.15f && at.x - bounds.min.x > bounds.max.x - at.x;
            string measured = $"The breaker is {bounds.size.z:0.0} m long and {bounds.size.y:0.0} m high; its crest reaches {bounds.max.x - at.x:0.0} m ahead and its trail {at.x - bounds.min.x:0.0} m back.";
            if (lies)
            {
                Debug.Log("[Echo] " + measured);
            }
            else
            {
                Debug.LogError("[Echo] It doesn't lie across the channel. " + measured);
            }
        }

        static Bounds Measured(SkinnedMeshRenderer renderer)
        {
            var mesh = new Mesh();
            renderer.BakeMesh(mesh, true);
            Vector3[] points = mesh.vertices;
            Object.DestroyImmediate(mesh);
            var bounds = new Bounds(renderer.transform.TransformPoint(points[0]), Vector3.zero);
            foreach (Vector3 point in points)
            {
                bounds.Encapsulate(renderer.transform.TransformPoint(point));
            }

            return bounds;
        }

        /// <summary>
        /// One channel's wave: across the west one, which players cross eastward, out of the cove to the south; across the
        /// east one, which they cross northward, in from the open sea. Built facing north and then turned: its own X is the
        /// way the wave runs, its Z the way players cross.
        /// </summary>
        static void BuildTide(PlayerJoinManager joinManager, string name, Rect channel, bool eastward, string configPath)
        {
            const float fromX = -4f, toX = 4f;
            float across = (eastward ? channel.height : channel.width) * 0.5f, along = (eastward ? channel.width : channel.height) * 0.5f;
            var root = new GameObject(name);

            Transform wave = new GameObject("Wave").transform;
            wave.SetParent(root.transform, false);
            wave.localPosition = new Vector3(fromX, 0f, 0f);
            // As tall as the model it could not be believed that a jump clears it.
            Transform shape = new GameObject("Shape").transform;
            shape.SetParent(wave, false);
            shape.localPosition = new Vector3(0f, 0.06f, 0f); // its trail lies flat: clear of the tiles
            shape.localScale = new Vector3(1f, WaveScale, 1f);
            GameObject breaker = Place("Breaker", shape, shape.position);
            var lip = breaker.GetComponentInChildren<SkinnedMeshRenderer>();
            LayAcross(breaker, lip);
            if (lip == null || lip.sharedMesh.blendShapeCount != 4)
            {
                Debug.LogError("[Echo] The breaker came in without its four shapes; its lip will not ripple.");
            }
            else
            {
                lip.updateWhenOffscreen = true;
                lip.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Ugly blue ground arrows removed per PT-27; waves rise smoothly out of the channel at a 45° crest angle.
            var serialized = new SerializedObject(root.AddComponent<DryTide>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = TideConfig(configPath, quick: configPath == QuickTideConfigPath);
            serialized.FindProperty("_channel").rectValue = Blockout.Area(-across, across, -along, along);
            serialized.FindProperty("_fromX").floatValue = fromX;
            serialized.FindProperty("_toX").floatValue = toX;
            serialized.FindProperty("_ledgeHeight").floatValue = ChannelDrop;
            serialized.FindProperty("_near").floatValue = 5f;
            serialized.FindProperty("_wave").objectReferenceValue = wave;
            serialized.FindProperty("_lip").objectReferenceValue = lip;
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_arrows"), new List<Object>());
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.transform.SetPositionAndRotation(new Vector3(channel.center.x, Height - ChannelDrop, channel.center.y), Quaternion.Euler(0f, eastward ? 90f : 180f, 0f));
        }

        static DryTideConfig TideConfig(string path, bool quick)
        {
            var cfg = ArenaSceneBuilder.LoadOrCreateAsset<DryTideConfig>(path);
            // Faster and more frequent surging waves (PT-27).
            cfg.HarmlessSweeps = 0;
            cfg.WarningTime = quick ? 0.55f : 0.65f;
            cfg.SweepTime = quick ? 0.92f : 1.05f;
            cfg.FallTime = quick ? 0.28f : 0.30f;
            cfg.DryTime = quick ? 1.35f : 1.55f;
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        // ---- Quay crabs -------------------------------------------------------------------------------------------

        /// <summary>
        /// One alone on the strand, beside the first channel, then four on the islet in twos, and a pair coming down the
        /// headland's path. While one of the fights runs, continuously flowing rapid water surges across the exit crossing
        /// and pushes players back/off the edge until the waves are cleared (PT-28).
        /// </summary>
        static void BuildCrabFights(PlayerJoinManager joinManager, SharedAssets assets)
        {
            // Reuse existing scrolling Echo/Water (SP_water) + Breaker_foam so zero extra unique materials are added (PT-28).
            Material waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Echo/Art/Environments/TideLock/SP_water.mat")
                ?? Painted("Breaker_water", OwnColors["Breaker"]["water"], Folder, sheet: true);
            Material foamMat = Painted("Breaker_foam", OwnColors["Breaker"]["foam"], Folder, sheet: true);
            Fight("Ledge Crab", LedgeFightPath, new Vector3(39.4f, Height, 388f), 2.4f, new[] { new Wave { Lungers = 1 } },
                new[] { OnLand(41.2f, 390.2f), OnLand(41.2f, 385.8f) }, new Vector3(WestChannel.xMax - 1.0f, Height - 0.1f, WestChannel.center.y), WestChannel.height, 90f, 1f);
            Fight("Island Crabs", IslandFightPath, new Vector3(54.6f, Height, 388f), 3.6f, new[] { new Wave { Lungers = 2 }, new Wave { Lungers = 2 } },
                new[] { OnLand(60.4f, 386.2f), OnLand(57.6f, 392.4f), OnLand(58.4f, 383.6f), OnLand(61f, 388.2f) }, new Vector3(EastChannel.center.x, Height - 0.1f, EastChannel.yMin + 1.1f), EastChannel.width, 0f, 1f);
            Fight("Headland Crabs", HeadlandFightPath, OnLand(42f, 414.2f), 2.6f, new[] { new Wave { Lungers = 2 } },
                new[] { OnLand(36.4f, 415.8f), OnLand(38f, 413.6f) }, OnLand(31.4f, 416.6f), 5.6f, -76f, -1f);

            void Fight(string name, string path, Vector3 centre, float radius, Wave[] waves, Vector3[] spawns, Vector3 shut, float width, float yaw, float flowSign)
            {
                var config = ArenaSceneBuilder.LoadOrCreateAsset<WaveConfig>(path, made =>
                {
                    made.Waves = waves;
                    made.FirstWaveDelay = 0.3f;
                    made.IntermissionTime = 1.2f;
                    made.StartPadRadius = radius;
                    made.SpawnClearance = 3f;
                    made.RestartAfterClear = false;
                });
                var root = new GameObject(name);
                root.transform.position = centre;
                Transform pad = new GameObject("Trigger").transform;
                pad.SetParent(root.transform, false);
                GameObject gate = WaterBarrier("Flowing Water Barrier", root.transform, shut, width, yaw, flowSign, joinManager, waterMat, foamMat);
                gate.SetActive(false);
                ArenaSceneBuilder.CreateEncounter(root, config, joinManager, assets, pad, spawns, null, new[] { gate }, assets.CrabPrefab);
            }
        }

        /// <summary>
        /// Continuously flowing sculpted Echo/Water torrent across a crossing with a downward waterfall drop over the
        /// seaward lip, curling sculpted whitewater foam crest, and spray motes (PT-28; zero flat primitive cubes).
        /// </summary>
        static GameObject WaterBarrier(string name, Transform parent, Vector3 position, float width, float yaw, float flowSign,
            PlayerJoinManager joinManager, Material waterMat, Material foamMat)
        {
            var barrier = new GameObject(name);
            barrier.transform.SetParent(parent, false);
            barrier.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            // Backstop collider prevents cheesing forward over the torrent while the crabs live.
            var solid = barrier.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, 1.4f, 0.78f);
            solid.size = new Vector3(width + 0.4f, 3.2f, 0.45f);

            Mesh streamMesh = BuildTorrentStreamMesh();
            Mesh crestMesh = BuildTorrentCrestMesh();

            // Sculpted cambered rapids chute with curved seaward waterfall drop (scaled by crossing width & flowSign).
            var stream = new GameObject("Rushing Stream", typeof(MeshFilter), typeof(MeshRenderer));
            stream.transform.SetParent(barrier.transform, false);
            stream.transform.localPosition = new Vector3(0f, 0.08f, -0.05f);
            stream.transform.localScale = new Vector3(width * flowSign, 1f, 2.35f);
            stream.GetComponent<MeshFilter>().sharedMesh = streamMesh;
            var streamRen = stream.GetComponent<MeshRenderer>();
            streamRen.sharedMaterial = waterMat;
            streamRen.shadowCastingMode = ShadowCastingMode.Off;

            // Sculpted curling whitewater foam crest surging across the rushing rapids.
            var crest = new GameObject("Foam Crest", typeof(MeshFilter), typeof(MeshRenderer));
            crest.transform.SetParent(barrier.transform, false);
            crest.transform.localPosition = new Vector3(0f, 0.36f, -0.25f);
            crest.transform.localScale = new Vector3(width * 0.92f * flowSign, 1f, 1.15f);
            crest.GetComponent<MeshFilter>().sharedMesh = crestMesh;
            var crestRen = crest.GetComponent<MeshRenderer>();
            crestRen.sharedMaterial = foamMat;
            crestRen.shadowCastingMode = ShadowCastingMode.Off;

            // Continuous foaming spray particle stream pouring toward the seaward edge.
            BuildTorrentSpray(barrier.transform, width, flowSign);

            var flow = barrier.AddComponent<FlowingWaterBarrier>();
            var so = new SerializedObject(flow);
            so.FindProperty("_joinManager").objectReferenceValue = joinManager;
            so.FindProperty("_streamVisual").objectReferenceValue = stream.transform;
            so.FindProperty("_crestVisual").objectReferenceValue = crest.transform;
            so.FindProperty("_width").floatValue = width + 0.6f;
            so.FindProperty("_depth").floatValue = 2.6f;
            so.FindProperty("_lateralPushSpeed").floatValue = 16.5f;
            so.FindProperty("_backPushSpeed").floatValue = 0.8f;
            so.FindProperty("_flowSign").floatValue = flowSign;
            so.ApplyModifiedPropertiesWithoutUndo();
            return barrier;
        }

        /// <summary>
        /// Subdivided cambered waterfall/rapids surface mesh authored for Echo/Water (u across channel, v downstream,
        /// vertex R = foaminess, vertex G = flow speed, curving down -1.7 m over the seaward lip at u = +0.5..+0.68).
        /// </summary>
        static Mesh BuildTorrentStreamMesh()
        {
            const string path = Folder + "/SC_TorrentStream.asset";
            const int cols = 20;
            const int rows = 8;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var tris = new List<int>();

            for (int ix = 0; ix <= cols; ix++)
            {
                float tx = ix / (float)cols; // 0 = upstream, 1 = seaward waterfall plunge
                float lx = Mathf.Lerp(-0.62f, 0.88f, tx);
                // Smoothly arch over the crossing, then plunge smoothly downward off the seaward edge into the cove!
                float drop = tx > 0.72f ? Mathf.Pow((tx - 0.72f) / 0.28f, 1.85f) * 2.15f : 0f;
                float upstreamTaper = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tx / 0.14f));
                float waveCrest = 0.28f * upstreamTaper + 0.08f * Mathf.Sin(tx * Mathf.PI * 5f) * upstreamTaper;

                for (int iz = 0; iz <= rows; iz++)
                {
                    float tz = iz / (float)rows;
                    float lz = Mathf.Lerp(-0.5f, 0.5f, tz);
                    float edgeCrown = Mathf.Sin(tz * Mathf.PI); // arched cross-section, zero flat vertical box walls!
                    float ripple = 0.055f * Mathf.Sin(tx * 16f + tz * 9f);
                    float ly = (waveCrest + ripple) * (0.25f + 0.75f * edgeCrown) - drop;

                    verts.Add(new Vector3(lx, ly, lz));
                    // Echo/Water scrolls along UV.y downstream; map lx -> UV.y so streaks rush smoothly toward +lx!
                    uvs.Add(new Vector2(lz * 2.4f, tx * 6.5f));
                    // High vertex R foam along the turbulent rapids crest & waterfall lip, fast flow G = 0.95.
                    float foam = Mathf.Clamp01(0.32f + 0.45f * edgeCrown * (0.5f + 0.5f * Mathf.Sin(tx * 14f)) + (tx > 0.70f ? 0.55f : 0f));
                    colors.Add(new Color(foam, 0.95f, 0.85f, 1f));
                }
            }

            int stride = rows + 1;
            for (int ix = 0; ix < cols; ix++)
            {
                for (int iz = 0; iz < rows; iz++)
                {
                    int a = ix * stride + iz;
                    int b = a + 1;
                    int c = (ix + 1) * stride + iz;
                    int d = c + 1;
                    tris.Add(a);
                    tris.Add(b);
                    tris.Add(d);
                    tris.Add(a);
                    tris.Add(d);
                    tris.Add(c);
                }
            }

            return SaveTorrentMesh(path, "SC_TorrentStream", verts, uvs, colors, tris);
        }

        /// <summary>Sculpted undulating curling whitewater foam ridge riding across the rushing torrent.</summary>
        static Mesh BuildTorrentCrestMesh()
        {
            const string path = Folder + "/SC_TorrentCrest.asset";
            const int cols = 18;
            const int rows = 5;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var tris = new List<int>();

            for (int ix = 0; ix <= cols; ix++)
            {
                float tx = ix / (float)cols;
                float lx = Mathf.Lerp(-0.52f, 0.58f, tx);
                float envelope = Mathf.Sin(tx * Mathf.PI);
                float billows = 0.14f + 0.12f * Mathf.Abs(Mathf.Sin(tx * Mathf.PI * 3.5f));
                float drop = tx > 0.78f ? Mathf.Pow((tx - 0.78f) / 0.22f, 1.8f) * 0.85f : 0f;

                for (int iz = 0; iz <= rows; iz++)
                {
                    float tz = iz / (float)rows;
                    float arc = tz * Mathf.PI; // curled foam lip arch
                    float lz = Mathf.Cos(arc) * 0.36f + 0.12f * Mathf.Sin(tx * 12f);
                    float ly = Mathf.Sin(arc) * billows * (0.35f + 0.65f * envelope) - drop;
                    verts.Add(new Vector3(lx, ly, lz));
                    uvs.Add(new Vector2(tx, tz));
                    float shade = 0.82f + 0.18f * Mathf.Sin(arc);
                    colors.Add(new Color(shade, shade, 1f, 1f));
                }
            }

            int stride = rows + 1;
            for (int ix = 0; ix < cols; ix++)
            {
                for (int iz = 0; iz < rows; iz++)
                {
                    int a = ix * stride + iz;
                    int b = a + 1;
                    int c = (ix + 1) * stride + iz;
                    int d = c + 1;
                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(d);
                    tris.Add(a);
                    tris.Add(d);
                    tris.Add(b);
                }
            }

            return SaveTorrentMesh(path, "SC_TorrentCrest", verts, uvs, colors, tris);
        }

        static Mesh SaveTorrentMesh(string path, string name, List<Vector3> verts, List<Vector2> uvs, List<Color> colors, List<int> tris)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = mesh == null;
            if (created)
            {
                mesh = new Mesh { name = name };
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (created)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }

            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static void BuildTorrentSpray(Transform barrier, float width, float flowSign)
        {
            var go = new GameObject("Torrent Spray");
            go.transform.SetParent(barrier, false);
            go.transform.localPosition = new Vector3(0f, 0.26f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.99f, 1f, 0.9f), new Color(0.55f, 0.90f, 0.96f, 0.75f));
            main.maxParticles = 48;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 28f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(width * 0.85f, 0.25f, 1.5f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(5.2f * flowSign);
            vel.y = new ParticleSystem.MinMaxCurve(0.6f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ArenaSceneBuilder.DebrisMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>Floating glowing golden Crown Piece dropped on boss defeat (PT-29), reusing existing glow material.</summary>
        internal static SaltcoastCrownDrop CreateCrownDrop(Transform parent, Vector3 anchor, PlayerJoinManager joinManager, Material glowMaterial, string label = "CROWN PIECE RECOVERED")
        {
            var holder = new GameObject("Boss Crown Piece");
            holder.transform.SetParent(parent, false);
            holder.transform.position = anchor;

            Transform visual = new GameObject("Crown Visual").transform;
            visual.SetParent(holder.transform, false);

            // Faceted glowing golden crown diadem (3 angled crystal prongs + base ring, zero new materials!).
            GameObject baseRing = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Crown Base", visual, glowMaterial);
            baseRing.transform.localPosition = new Vector3(0f, -0.14f, 0f);
            baseRing.transform.localScale = new Vector3(0.72f, 0.10f, 0.72f);
            baseRing.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f * Mathf.Deg2Rad;
                GameObject prong = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, $"Crown Shard {i + 1}", visual, glowMaterial);
                prong.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.24f, 0.14f, Mathf.Sin(ang) * 0.24f);
                prong.transform.localRotation = Quaternion.Euler(Mathf.Sin(ang) * 18f, i * 90f, -Mathf.Cos(ang) * 18f);
                prong.transform.localScale = new Vector3(0.16f, 0.48f, 0.16f);
                prong.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            GameObject spire = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Crown Center Spire", visual, glowMaterial);
            spire.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            spire.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            spire.transform.localScale = new Vector3(0.22f, 0.62f, 0.22f);
            spire.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Light glowLight = new GameObject("Crown Light").AddComponent<Light>();
            glowLight.transform.SetParent(holder.transform, false);
            glowLight.type = LightType.Point;
            glowLight.color = new Color(1f, 0.84f, 0.36f);
            glowLight.range = 6.5f;
            glowLight.intensity = 2.8f;
            glowLight.shadows = LightShadows.None;
            glowLight.enabled = false;

            var drop = holder.AddComponent<SaltcoastCrownDrop>();
            var so = new SerializedObject(drop);
            so.FindProperty("_joinManager").objectReferenceValue = joinManager;
            so.FindProperty("_visual").objectReferenceValue = visual;
            so.FindProperty("_pickupLabel").stringValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
            return drop;
        }

        /// <summary>Up here the camera sinks and looks across the cove, to the court and its bell tower.</summary>
        static void BuildOverlook(PlayerJoinManager joinManager)
        {
            var overlook = new GameObject("Overlook").AddComponent<CameraOverlook>();
            overlook.transform.position = Lookout;
            var serialized = new SerializedObject(overlook);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_rig").objectReferenceValue = Object.FindAnyObjectByType<SharedCameraRig>();
            serialized.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(OverlookPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A low line of light, solid as high as anyone can jump, so it never hides anybody: the camera looks over it.</summary>
        internal static GameObject Barrier(string name, Transform parent, Vector3 position, float width, float yaw, Material glow)
        {
            var barrier = new GameObject(name);
            barrier.transform.SetParent(parent, false);
            barrier.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var solid = barrier.AddComponent<BoxCollider>();
            solid.center = Vector3.up * 1.5f;
            solid.size = new Vector3(width + 0.2f, 3.4f, 0.4f);
            GameObject line = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Line", barrier.transform, glow);
            line.transform.localPosition = Vector3.up * 0.14f;
            line.transform.localRotation = Quaternion.identity;
            line.transform.localScale = new Vector3(width, 0.22f, 0.12f);
            line.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return barrier;
        }

        // ---- The Guard-lord's court -------------------------------------------------------------------------------

        static void BuildCourt(PlayerJoinManager joinManager, GameObject hud)
        {
            Transform court = new GameObject("Guard-lord Court").transform;
            Material glow = TideLockSceneBuilder.Glow();
            GuardLord lord = BuildLord(joinManager, hud, court, glow);
            GameObject barrier = Barrier("Court Barrier", court, new Vector3(CourtSteps.center.x, CourtHeight, SeaCourt.yMin), CourtSteps.width, 0f, glow);

            var bells = new List<Object>();
            var lines = new List<Object>();
            var halos = new List<Object>();
            var beads = new List<Object>();
            Material haze = ArenaSceneBuilder.GlowMaterial("BellGlow", new Color(1f, 0.74f, 0.28f), 0.34f);
            for (int i = 0; i < CourtBells.Length; i++)
            {
                Vector3 stand = CourtBells[i] + Vector3.up * CourtHeight;
                MillToSaltcoastBuilder.Place("TL_Stand", court, stand, 0f, TideLockSceneBuilder.Folder);
                StrikeBell bell = TideLockSceneBuilder.Bell(court, stand, i == 0 ? "Court Bell West" : "Court Bell East");
                bells.Add(bell);
                Vector3 toBell = (stand - LordPosition).normalized;
                Transform line = TideLockSceneBuilder.LitLine(court, stand + Vector3.back * 0.45f + Vector3.up * 0.04f, LordPosition + toBell * 1.35f + Vector3.up * 0.04f, glow);
                line.gameObject.SetActive(false);
                lines.Add(line);

                Transform halo = Glowing(PrimitiveType.Sphere, "Bell Glow", bell.transform.position + Vector3.down * 0.45f, 1.75f, haze);
                halos.Add(halo.parent);
                for (int k = 0; k < 4; k++)
                {
                    beads.Add(Glowing(PrimitiveType.Sphere, "Bead", stand, 0.3f, glow).parent);
                }
            }

            // Under a parent of its own, which the code scales and moves.
            Transform Glowing(PrimitiveType shape, string name, Vector3 at, float size, Material material)
            {
                Transform holder = new GameObject(name).transform;
                holder.SetParent(court, false);
                holder.position = at;
                GameObject ball = ArenaSceneBuilder.CreateVisual(shape, "Glow", holder, material);
                ball.transform.localScale = Vector3.one * size;
                ball.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                holder.gameObject.SetActive(false);
                return ball.transform;
            }

            var beyond = new GameObject("Beyond the Court");
            beyond.transform.SetParent(court, false);
            // Visual continuing stone walkway extending north out of the Guard-lord's court into the Salt Pans road (PT-29).
            Material exitStone = Painted("QuayWall", "e6d8c2", Folder);
            GameObject exitPath = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Court Exit Road", beyond.transform, exitStone);
            exitPath.transform.position = new Vector3(24.5f, CourtHeight - 0.14f, 442.5f);
            exitPath.transform.localScale = new Vector3(5.2f, 0.28f, 11.0f);
            exitPath.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            WarFrontSceneBuilder.CreateExit(beyond.transform, joinManager, hud, Rect.MinMaxRect(22f, 434.5f, 27f, 443.5f), Echo.Menus.SceneNames.SaltPans, null,
                travel: WarFrontSceneBuilder.TravelConfig("Assets/Echo/Config/SaltPansTravel.asset", "SaltPans/", "The Salt Pans"));

            SaltcoastCrownDrop crownDrop = CreateCrownDrop(court, LordPosition, joinManager, glow, "CROWN PIECE RECOVERED");

            var fight = new SerializedObject(new GameObject("Guard-lord Fight").AddComponent<GuardLordCourt>());
            fight.FindProperty("_joinManager").objectReferenceValue = joinManager;
            fight.FindProperty("_lord").objectReferenceValue = lord;
            fight.FindProperty("_court").rectValue = Rect.MinMaxRect(SeaCourt.xMin, SeaCourt.yMin + 0.4f, SeaCourt.xMax, SeaCourt.yMax);
            fight.FindProperty("_startZ").floatValue = SeaCourt.yMin + 1.2f;
            fight.FindProperty("_middle").vector3Value = LordPosition + Vector3.back * 5f;
            fight.FindProperty("_barrier").objectReferenceValue = barrier;
            TutorialStretchBuilder.SetArray(fight.FindProperty("_bells"), bells);
            TutorialStretchBuilder.SetArray(fight.FindProperty("_lines"), lines);
            TutorialStretchBuilder.SetArray(fight.FindProperty("_halos"), halos);
            TutorialStretchBuilder.SetArray(fight.FindProperty("_beads"), beads);
            fight.FindProperty("_beyond").objectReferenceValue = beyond;
            fight.FindProperty("_crownDrop").objectReferenceValue = crownDrop;
            fight.FindProperty("_words").objectReferenceValue = WarFrontSceneBuilder.CreateCaption(hud.transform, "Court Words", 0f, 160f);
            fight.FindProperty("_greeting").stringValue = "Keep that blade where I can see it.";
            fight.ApplyModifiedPropertiesWithoutUndo();
        }

        static GuardLord BuildLord(PlayerJoinManager joinManager, GameObject hud, Transform court, Material glow)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<GuardLordConfig>(LordConfigPath);
            (Transform root, Animator animator) = Actor("Guard-lord", LordPath, LordPosition, new Vector2(0.55f, 2.3f));
            Transform hook = HookTip(root, animator.gameObject);
            var trail = hook.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = ArenaSceneBuilder.GlowMaterial("HookTrail", new Color(1f, 0.93f, 0.8f), 0.6f);
            trail.time = 0.18f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.5f, 1f, 0f);
            trail.minVertexDistance = 0.08f;
            trail.emitting = false;
            trail.shadowCastingMode = ShadowCastingMode.Off;

            // Two halves of a cage of light, one for each bell.
            var halves = new List<Object>();
            foreach (float side in new[] { -1f, 1f })
            {
                var half = new GameObject(side < 0f ? "Ward West" : "Ward East", typeof(MeshFilter), typeof(MeshRenderer));
                half.transform.SetParent(court, false);
                half.transform.SetPositionAndRotation(LordPosition, Quaternion.Euler(0f, side < 0f ? 180f : 0f, 0f));
                half.GetComponent<MeshFilter>().sharedMesh = WardHalf();
                var renderer = half.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = glow;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                half.SetActive(false);
                halves.Add(half);
            }

            var lord = root.gameObject.AddComponent<GuardLord>();
            var serialized = new SerializedObject(lord);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            SetClips(serialized, LordPath, ("_guard", "Guard"), ("_walk", "Walk"), ("_sideStep", "Side"), ("_lunge", "Lunge"), ("_reap", "Reap"), ("_reapBack", "ReapBack"),
                ("_dash", "Dash"), ("_leap", "Leap"), ("_hop", "Backstep"), ("_call", "Call"), ("_reel", "BellBreak"), ("_disarm", "Disarm"));
            serialized.FindProperty("_ground").rectValue = LordGround;
            serialized.FindProperty("_court").rectValue = SeaCourt;
            serialized.FindProperty("_hook").objectReferenceValue = hook;
            serialized.FindProperty("_trail").objectReferenceValue = trail;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            serialized.FindProperty("_waterMaterial").objectReferenceValue = Painted("Breaker_water", OwnColors["Breaker"]["water"], Folder, sheet: true);
            serialized.FindProperty("_foamMaterial").objectReferenceValue = Painted("Breaker_foam", OwnColors["Breaker"]["foam"], Folder, sheet: true);
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_wardHalves"), halves);
            serialized.FindProperty("_bar").objectReferenceValue = Bar(hud, "The Guard-lord");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return lord;
        }

        /// <summary>Half a cage of light, on the side of +X: ribs from the floor to the top and two hoops, 2.7 m across and 2.75 m high.</summary>
        static Mesh WardHalf()
        {
            const string path = Folder + "/WardHalf.asset";
            const float radius = 1.35f, height = 2.75f, thick = 0.05f;
            var points = new List<Vector3>();
            var faces = new List<int>();
            for (int rib = 0; rib < 6; rib++)
            {
                float around = Mathf.Lerp(-82f, 82f, rib / 5f) * Mathf.Deg2Rad;
                Band(t => On(around, t * 86f * Mathf.Deg2Rad), 12, new Vector3(-Mathf.Sin(around), 0f, Mathf.Cos(around)));
            }

            foreach (float up in new[] { 2f, 38f })
            {
                Band(t => On(Mathf.Lerp(-88f, 88f, t) * Mathf.Deg2Rad, up * Mathf.Deg2Rad), 18, Vector3.up);
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            mesh = made ? new Mesh() : mesh;
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (made)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }

            EditorUtility.SetDirty(mesh);
            return mesh;

            Vector3 On(float around, float up) =>
                new Vector3(Mathf.Cos(around) * Mathf.Cos(up) * radius, Mathf.Sin(up) * height, Mathf.Sin(around) * Mathf.Cos(up) * radius);

            // Seen from both sides.
            void Band(System.Func<float, Vector3> along, int steps, Vector3 wide)
            {
                int first = points.Count;
                for (int i = 0; i <= steps; i++)
                {
                    Vector3 at = along(i / (float)steps);
                    points.Add(at - wide * thick);
                    points.Add(at + wide * thick);
                }

                for (int i = 0; i < steps; i++)
                {
                    int a = first + i * 2;
                    faces.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3, a, a + 2, a + 1, a + 2, a + 3, a + 1 });
                }
            }
        }

        /// <summary>
        /// An empty on the hook's bone at the bend of the hook, placed from the measured path (contact.json: frame, lateral,
        /// height, forward) and checked against every take, so a changed rig or export can't put the hits somewhere else.
        /// </summary>
        static Transform HookTip(Transform root, GameObject model)
        {
            Transform bone = Bone(root, "Hook");
            Transform tip = new GameObject("Hook Tip").transform;
            tip.SetParent(bone, false);
            float worst = 0f;
            string where = "";
            bool placed = false;
            foreach ((string take, Vector4[] path) in Contacts($"{LordSource}/contact.json"))
            {
                AnimationClip clip = WarFrontSceneBuilder.Clip(LordPath, take);
                foreach (Vector4 sample in path)
                {
                    clip.SampleAnimation(model, (sample.x - 1f) / 30f);

                    // The model's left is Blender's +X and Unity's -X.
                    Vector3 expected = root.TransformPoint(new Vector3(-sample.y, sample.z, sample.w));
                    if (!placed)
                    {
                        placed = true;
                        tip.position = expected;
                    }

                    float off = Vector3.Distance(tip.position, expected);
                    if (off > worst)
                    {
                        worst = off;
                        where = $"{take} frame {sample.x}";
                    }
                }
            }

            WarFrontSceneBuilder.Clip(LordPath, "Guard").SampleAnimation(model, 0f);
            string report = $"[Echo] The Guard-lord's hook follows its measured path to within {worst * 100f:0.0} cm (worst at {where}).";
            if (!placed || worst > 0.05f)
            {
                Debug.LogError(report);
            }
            else
            {
                Debug.Log(report);
            }

            return tip;
        }

        /// <summary>{"Take": [[frame, lateral, height, forward], ...], ...}: lists in lists, which JsonUtility can't read.</summary>
        static IEnumerable<(string Take, Vector4[] Path)> Contacts(string file)
        {
            foreach (Match take in Regex.Matches(File.ReadAllText(file), "\"(\\w+)\"\\s*:\\s*\\[((?:\\s*\\[[^\\]]*\\]\\s*,?)*)\\s*\\]"))
            {
                var samples = new List<Vector4>();
                foreach (Match row in Regex.Matches(take.Groups[2].Value, "\\[([^\\]]*)\\]"))
                {
                    string[] parts = row.Groups[1].Value.Split(',');
                    samples.Add(new Vector4(Number(parts[0]), Number(parts[1]), Number(parts[2]), Number(parts[3])));
                }

                yield return (take.Groups[1].Value, samples.ToArray());
            }

            static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
        }
    }
}
