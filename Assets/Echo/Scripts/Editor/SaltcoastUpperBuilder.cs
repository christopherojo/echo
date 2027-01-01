using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Echo.Arena;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Session;
using Echo.UI;
using Echo.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// Saltcoast past the market's salt gate, in the same scene (docs/production/tasks/006, D50, D51): north through the
    /// twin-bell lock and the customs yard, then round a cove. The land is one sculpted model with its own mesh as the
    /// floor (Art/Blender/Claude/SaltcoastLand2, whose land.py holds the same places as this file), and reaches from the walk
    /// down to the War Front to the way on behind the court: up the cliff to a lookout from which the Guard-lord's court is
    /// seen, down to the tide flats, over two channels with an islet between them, and up the headland to her. The lock, the
    /// arcades, beacons and bells come from the kits in Art/Blender/Saltcoast.
    /// </summary>
    internal static class SaltcoastUpperBuilder
    {
        const string Kit = "Art/Blender/Saltcoast";
        const string Folder = "Assets/Echo/Art/Environments/Saltcoast";
        const string LandSource = "Art/Blender/Claude/SaltcoastLand2";
        const string LandFolder = "Assets/Echo/Art/Environments/SaltcoastLand2";
        const string ActorFolder = "Assets/Echo/Art/Characters/Saltcoast";
        const string LordSource = "Art/Blender/Claude/GuardLord";
        const string LordPath = ActorFolder + "/GuardLord.fbx";
        const string MachinePath = ActorFolder + "/CustomsMachine.fbx";

        /// <summary>Its slam, spin and charge. Art/Blender/Claude/CustomsMachine writes them here itself.</summary>
        const string MachineMovesPath = ActorFolder + "/CustomsMachine_Moves.fbx";
        const string LordConfigPath = "Assets/Echo/Config/GuardLord.asset";
        const string MachineConfigPath = "Assets/Echo/Config/CustomsMachine.asset";
        const string MachineShieldPath = "Assets/Echo/Config/MachineShield.asset";
        const string TideConfigPath = "Assets/Echo/Config/DryTide.asset";
        const string QuickTideConfigPath = "Assets/Echo/Config/DryTideQuick.asset";
        const string LevelConfigPath = "Assets/Echo/Config/SaltcoastLevel.asset";
        const string LedgeFightPath = "Assets/Echo/Config/SaltcoastLedge.asset";
        const string IslandFightPath = "Assets/Echo/Config/SaltcoastIsland.asset";
        const string CrabPackPath = "Assets/Echo/Config/CrabPack.asset";
        const string HeadlandFightPath = "Assets/Echo/Config/SaltcoastHeadland.asset";
        const string OverlookPath = "Assets/Echo/Config/SaltcoastOverlook.asset";
        const string CourtViewPath = "Assets/Echo/Config/GuardLordCourtView.asset";

        const float Height = SaltcoastMarketBuilder.LandingHeight;

        public static readonly Vector3 LockCheckpoint = new Vector3(12f, Height, 342.7f);

        /// <summary>In the lock's passage, past its gate: too narrow to miss, and out of reach until the gate is open.</summary>
        public static readonly Vector3 YardCheckpoint = new Vector3(12f, Height, 358.2f);

        /// <summary>
        /// Well up the path behind the yard's gate (east and north; it lies on the land there). It once stood right at the gate and
        /// reached through it into the yard, so that it could be lit without beating the machine (N229).
        /// </summary>
        public static readonly Vector2 LedgeCheckpoint = new Vector2(8.9f, 382.6f);

        /// <summary>On the west strand, before the first channel.</summary>
        public static readonly Vector3 StrandCheckpoint = new Vector3(37.2f, Height, 388.2f);

        /// <summary>On the beach behind the second channel.</summary>
        public static readonly Vector3 RefugeCheckpoint = new Vector3(56.5f, Height, 407f);

        /// <summary>At the foot of the court's steps.</summary>
        public static readonly Vector3 TerraceCheckpoint = new Vector3(24.5f, TerraceHeight, 418f);

        /// <summary>Where the court is seen across the cove.</summary>
        static readonly Vector3 Lookout = new Vector3(18f, 4.4f, 395f);

        public static readonly Vector3 MachinePosition = new Vector3(12f, Height, 365.5f);

        /// <summary>The court stands on the headland, over everything else.</summary>
        public const float CourtHeight = 6.5f;
        const float TerraceHeight = 5.5f;

        /// <summary>One sea everywhere, from the walk to the way on.</summary>
        internal const float SeaHeight = -1.5f;

        /// <summary>The channels lie lower: what the tide floods, and what it doesn't.</summary>
        const float ChannelDrop = 0.35f;
        public static readonly Vector3 LordPosition = new Vector3(24.5f, CourtHeight, 432.5f);

        /// <summary>
        /// Once round the court. The first two 20.4 m apart, against the north wall: nobody can stand behind them, and one player can't reach both
        /// at once. Those for a third and a fourth player against the south wall, either side of the steps, near enough to the others for all to stay together.
        /// </summary>
        static readonly Vector3[] CourtBells = { new Vector3(14.3f, 0f, 440.2f), new Vector3(34.7f, 0f, 440.2f), new Vector3(30f, 0f, 423.9f), new Vector3(19f, 0f, 423.9f) };
        static readonly string[] BellNames = { "Court Bell West", "Court Bell East", "Court Bell South East", "Court Bell South West" };

        /// <summary>So many of them are always there.</summary>
        const int BellsForTwo = 2;

        /// <summary>What a bell and its stand take up, up to the wall behind it.</summary>
        static Rect BellStand(Vector3 bell) => bell.z > LordPosition.z
            ? Blockout.Area(bell.x - 1.2f, bell.x + 1.2f, bell.z - 0.32f, SeaCourt.yMax + 0.1f)
            : Blockout.Area(bell.x - 1.2f, bell.x + 1.2f, SeaCourt.yMin - 0.1f, bell.z + 0.32f);

        /// <summary>Her double door stands in the north arch: where its leaves hang, and where she waits behind them.</summary>
        static readonly Vector3 CourtDoor = new Vector3(24.5f, CourtHeight, 441.4f);

        /// <summary>The beacons in the court's corners stand this far out from its middle line (m).</summary>
        const float BeaconsOut = 13.4f;
        static readonly Vector3 BehindDoor = new Vector3(24.5f, CourtHeight, 443.2f);

        /// <summary>
        /// Behind her door an open path runs on between the cliffs to the salt pans. Here, well before its end at Z 490, the
        /// picture begins to fade, and they walk on by themselves this way.
        /// </summary>
        static readonly Rect WayOn = Blockout.Area(22f, 38f, 458f, 490f);
        static readonly Vector2 Onward = new Vector2(0.2f, 0.51f);
        const float DoorWidth = 3.92f, DoorHeight = 3.42f;

        // The same places as in land.py.
        static readonly Rect Yard = Blockout.Area(1f, 23f, 359.4f, 371.6f);
        static readonly Rect YardGate = Blockout.Area(10f, 14f, 371.6f, 372.6f);
        static readonly Rect WestChannel = Blockout.Area(42f, 50f, 385.1f, 390.9f);
        static readonly Rect EastChannel = Blockout.Area(54.1f, 59.9f, 395f, 403f);
        static readonly Rect CourtSteps = Blockout.Area(22f, 27f, 420.5f, 423.4f);
        static readonly Rect SeaCourt = Blockout.Area(10.5f, 38.5f, 423.4f, 441.6f);

        /// <summary>Where the Guard-lord's feet may be: clear of the walls, the beacons and the bells, near enough to reach everything.</summary>
        static readonly Rect LordGround = Blockout.Area(12.1f, 36.9f, 425f, 438.9f);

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

        const string LandRoot = "Saltcoast Land";
        const string Rail = "SC2_Rail";

        /// <summary>What people walk on: the shape of the land itself, from south to north.</summary>
        static readonly string[] Floors = { "SC2_GroundA", "SC2_GroundB", "SC2_GroundC" };

        static readonly string[] Land =
        {
            "SC2_GroundA", "SC2_GroundB", "SC2_GroundC", "SC2_RockA", "SC2_RockB", "SC2_RockC", "SC2_StoneA", "SC2_StoneB", "SC2_StoneC",
            "SC2_PaveA", "SC2_PaveB", "SC2_PaveC", "SC2_PlantsA", "SC2_PlantsB", "SC2_PlantsC", "SC2_Camp", "SC2_Town", "SC2_Sea", "SC2_Far", Rail,
        };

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

            AssetDatabase.ImportAsset(MachineMovesPath, ImportAssetOptions.ForceUpdate);
            TutorialStretchBuilder.ImportClips(MachineMovesPath, loop: false);
        }

        static void ImportLand()
        {
            ArenaSceneBuilder.EnsureFolder(LandFolder);
            var materials = new Dictionary<string, Material>
            {
                ["SC2_painted"] = MillToSaltcoastBuilder.PaintedMaterial("SC2_painted", outlined: true, LandFolder),
                // The ground has its shade painted on; an outline would draw every fold of it.
                ["SC2_ground"] = MillToSaltcoastBuilder.PaintedMaterial("SC2_ground", outlined: false, LandFolder),
                ["SC2_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("SC2_leafy", outlined: false, LandFolder),
                ["SC2_sea"] = MillToSaltcoastBuilder.ModelMaterial("SC2_sea", "Echo/Water", LandFolder),
            };
            materials["SC2_sea"].SetFloat("_Painted", 1f);
            materials["SC2_sea"].SetFloat("_Speed", 0.35f);
            materials["SC2_unseen"] = materials["SC2_painted"];
            foreach (string module in Land)
            {
                MillToSaltcoastBuilder.ImportModel($"{LandSource}/FBX/{module}.fbx", $"{LandFolder}/{module}.fbx", materials);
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

            Transform upper = new GameObject("Saltcoast Upper").transform;
            PlaceScenery(upper);
            BuildCollision();

            LiftGate yardGate = BuildYardGate();
            CustomsYard machineYard = BuildMachine(joinManager, hud, yardGate);
            BuildTide(joinManager, "Dry Tide West", WestChannel, true, TideConfigPath);
            BuildTide(joinManager, "Dry Tide East", EastChannel, false, QuickTideConfigPath);
            BuildCrabFights(joinManager, assets);
            BuildOverlook(joinManager);
            Transform spring = TideLockSceneBuilder.BuildSpring(new Vector3(21.9f, 0f, 418.6f), TideLockSceneBuilder.Config(), joinManager);
            spring.position += Vector3.up * TerraceHeight;
            BuildCourt(joinManager, hud);

            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Post-Customs Checkpoint", OnLand(LedgeCheckpoint.x, LedgeCheckpoint.y), 4, LevelConfigPath, after: machineYard);
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Terrace Checkpoint", TerraceCheckpoint, 7, LevelConfigPath);
            scenery.Add(upper);
            scenery.Add(saltGate);
            scenery.Add(yardGate.transform);
            return scenery;
        }

        static GameObject Place(string module, Transform parent, Vector3 position, float yaw = 0f) =>
            MillToSaltcoastBuilder.Place(module, parent, position, yaw, Folder);

        /// <summary>
        /// The sculpted coast, where its file puts it. Its ground is what people walk on, and its rail what stops them at the
        /// edge. One piece from the walk to the way on, laid out so that it never hides a player for long, and so large that it
        /// could not fade: it stays out of the scenery that does. Build it before anything that stands on it.
        /// </summary>
        internal static void BuildLand()
        {
            Transform coast = new GameObject(LandRoot).transform;
            foreach (string module in Land)
            {
                WarFrontSceneBuilder.PlaceGround(module, coast, LandFolder);
            }

            foreach (string module in Floors.Append(Rail))
            {
                foreach (MeshFilter filter in coast.Find(module).GetComponentsInChildren<MeshFilter>())
                {
                    filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    filter.GetComponent<Renderer>().enabled = module != Rail;
                }
            }

            // Where the crabs' water runs off into the sea the rail is no higher than along the open edges, or it could only
            // press people against it.
            Open(coast.Find(Rail), "Water", Span(46.95f, 49.26f, -2f, 6f, 384.7f, 385.4f), Span(59.8f, 60.1f, -2f, 6f, 395.7f, 398.51f), Span(59.9f, 60.49f, -2f, 6f, 395.45f, 395.76f));
            const float channel = Height - ChannelDrop;
            LowRail(coast, new Vector3(46.9f, channel, 385f), new Vector3(49.36f, channel, 385f));
            LowRail(coast, new Vector3(60f, channel, 398.6f), new Vector3(60f, channel, 395.6f));
            LowRail(coast, new Vector3(60f, Height, 395.66f), new Vector3(60.5f, Height, 395.5f));
            Physics.SyncTransforms();
        }

        /// <summary>An unseen rail between two places on the ground that a jump clears.</summary>
        static void LowRail(Transform parent, Vector3 from, Vector3 to)
        {
            const float above = 0.92f, below = 1.2f;
            Blockout.Box(parent, "Low Rail", (from + to) * 0.5f + Vector3.up * ((above - below) * 0.5f), new Vector3(0.14f, above + below, (to - from).magnitude),
                Quaternion.LookRotation(to - from));
        }

        static Bounds Span(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            var span = new Bounds();
            span.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return span;
        }

        /// <summary>Takes whatever has its middle in one of these boxes out of a part of the land, seen and solid alike.</summary>
        static void Open(Transform part, string name, params Bounds[] boxes)
        {
            foreach (MeshFilter filter in part.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = Object.Instantiate(filter.sharedMesh);
                Matrix4x4 place = filter.transform.localToWorldMatrix;
                Vector3[] points = System.Array.ConvertAll(mesh.vertices, point => place.MultiplyPoint3x4(point));
                int gone = 0;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var kept = new List<int>();
                    int[] faces = mesh.GetTriangles(sub);
                    for (int i = 0; i < faces.Length; i += 3)
                    {
                        Vector3 middle = (points[faces[i]] + points[faces[i + 1]] + points[faces[i + 2]]) / 3f;
                        if (System.Array.Exists(boxes, box => box.Contains(middle)))
                        {
                            gone++;
                            continue;
                        }

                        kept.Add(faces[i]);
                        kept.Add(faces[i + 1]);
                        kept.Add(faces[i + 2]);
                    }

                    mesh.SetTriangles(kept, sub);
                }

                if (gone == 0)
                {
                    Object.DestroyImmediate(mesh);
                    continue;
                }

                mesh.name = $"{filter.name} {name}";
                string path = $"{LandFolder}/{mesh.name}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                filter.sharedMesh = mesh;
                if (filter.TryGetComponent(out MeshCollider solid))
                {
                    solid.sharedMesh = mesh;
                }
            }
        }

        /// <summary>A place on the land, wherever that is on its long way from the walk to the way on.</summary>
        internal static Vector3 OnLand(float x, float z)
        {
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 30f, z), Vector3.down, 40f))
            {
                if (hit.collider.transform.root.name == LandRoot && hit.normal.y > 0.5f)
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
                Dress("TL_Curb", upper, new Vector3(23.2f, Height, z), 0f, new Vector3(1f, 0.8f, 0.55f)); // the yard's east edge
            }

            // The yard is wider than the kit's: its south and north edges as far as the new corners.
            foreach (float x in new[] { 3.4f, 20.6f })
            {
                Dress("TL_Curb", upper, new Vector3(x, Height, 359.73f), -90f);
                Dress("TL_Curb", upper, new Vector3(x, Height, 371.27f), -90f);
            }

            // Either side of the market's gate, from its posts to the house and the quay: the rails there close the way, so there
            // has to be a wall to see.
            foreach ((float from, float to) in new[] { (3.85f, 6.75f), (13.25f, 18.2f) })
            {
                Dress("TL_Curb", upper, new Vector3((from + to) * 0.5f, -0.36f, 307.9f), -90f, new Vector3(2.2f, 2.3f, (to - from) * 0.25f));
            }

            DressCourt(upper);

            // At anchor in the cove and south of it.
            foreach ((float x, float z, float yaw) in new[] { (33f, 376f, -35f), (40f, 404.5f, 52f) })
            {
                MillToSaltcoastBuilder.Place("SM_Boat", upper, new Vector3(x, SeaHeight, z), yaw, SaltcoastMarketBuilder.Folder);
            }

            foreach ((float x, float z, float yaw) in new[] { (78f, 389f, 15f), (88f, 412f, -20f) })
            {
                Dress("TL_Sailboat", upper, new Vector3(x, SeaHeight + 0.2f, z), yaw);
            }

            Dress("QM_Skiff", upper, new Vector3(51.3f, 0.1f, 399.8f));

            // Left where the tide or the customs men put them, and on the walk what the army's train lost. Solid.
            var goods = new GameObject("Quay Goods");
            goods.transform.SetParent(upper, false);
            foreach ((string module, float x, float z, float yaw) in new[]
            {
                ("SM_Barrels", 61.2f, 390.2f, 20f), ("SM_Baskets", 53.4f, 383.6f, -35f), ("SM_Baskets", 37.2f, 385.4f, 10f), ("SM_Barrels", 60.2f, 409.2f, 70f), ("SM_Baskets", 27.6f, 419.6f, 40f),
                ("SM_Baskets", -10.8f, 103.2f, 15f), ("SM_Barrels", 12.2f, 137.4f, -30f), ("SM_Barrels", -10f, 149.8f, 60f), ("SM_Barrels", 27.6f, 186.4f, 25f),
                ("SM_Baskets", 12.8f, 186.6f, -20f), ("SM_Baskets", 25.8f, 195.2f, 70f),
            })
            {
                MillToSaltcoastBuilder.Place(module, goods.transform, OnLand(x, z), yaw, SaltcoastMarketBuilder.Folder);
            }

            // The sealed cargo in the yard is solid itself too, so that a broken one leaves nothing behind.
            var solid = new List<GameObject> { goods };
            foreach (Transform piece in upper)
            {
                if (piece.name.StartsWith("TL_SealedCargo"))
                {
                    solid.Add(piece.gameObject);
                }
            }

            SceneryCollision.Add(solid);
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
                // The yard is 22 m wide, the kit's 11: what stands at its edges, and the cargo in front of them, further out.
                bool across = piece.module == "TL_Curb" && Mathf.Abs(piece.yaw) > 45f;
                if (at.z >= 359f && Mathf.Abs(at.x - 12f) > 2.5f && !across)
                {
                    // The cargo stands clear of the arcade: one of the stack resting against it would hang there once the others are broken.
                    float further = piece.module == "TL_SealedCargo" && at.x < 12f ? 5f : 5.45f;
                    at.x += at.x < 12f ? -further : further;
                }

                // The derrick stands in the middle of the east side, and further north a roof would hide the cliff path's foot.
                return piece.module != "TL_Arcade" || at.x < 12f || at.z < 364.5f;
            }

            // The kit's straight road north and its small court: the land has its own way there, and DressCourt what stands round it.
            return false;
        }

        /// <summary>What stands round the Guard-lord's court: beacons in the corners, balconies and curbs along both sides, and the arch of her door.</summary>
        static void DressCourt(Transform upper)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in new[] { 424.6f, 440.6f })
                {
                    Dress("TL_Beacon", upper, new Vector3(LordPosition.x + BeaconsOut * side, CourtHeight, z));
                }

                float edge = LordPosition.x + 14.2f * side;
                foreach (float z in new[] { 428f, 432.4f, 436.8f })
                {
                    Dress("TL_Balcony", upper, new Vector3(edge, CourtHeight + 0.6f, z), -90f, new Vector3(1.25f, 1f, 1f));
                }

                foreach (float z in new[] { 426.5f, 431.5f, 436.5f })
                {
                    Dress("TL_Curb", upper, new Vector3(edge, CourtHeight, z), 0f, new Vector3(1f, 1f, 1.25f));
                }

                // From the arch to the corner.
                Dress("TL_Curb", upper, new Vector3(LordPosition.x + 8.4f * side, CourtHeight, SeaCourt.yMax), -90f, new Vector3(1f, 1f, 2.6f));
            }

            Dress("TL_Portal", upper, new Vector3(LordPosition.x, CourtHeight, 441.8f));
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

            // The yard: arcades along both sides. The cargo there is solid itself.
            // Higher than a jump off the stacked cargo beside it.
            Blockout.Solid(collision, "Arcade West", Blockout.Area(0.25f, 2.15f, 359.1f, 371.9f), 7f);
            Blockout.Solid(collision, "Arcade East", Blockout.Area(21.85f, 23.75f, 359.1f, 364.2f));

            // The court: beacons in the corners, and the bells with nothing but wall behind them.
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in new[] { 424.6f, 440.6f })
                {
                    var beacon = new Vector3(LordPosition.x + BeaconsOut * side, 0f, z);
                    Blockout.Solid(collision, "Beacon", Blockout.Area(beacon.x - 0.5f, beacon.x + 0.5f, beacon.z - 0.5f, beacon.z + 0.5f), 5f).transform.position += Vector3.up * climb;
                }
            }

            // Its walls: the land's own rail stops short of the court.
            const float gate = 2f;
            foreach (Rect side in new[]
            {
                Blockout.Area(SeaCourt.xMin - 0.4f, SeaCourt.xMin, SeaCourt.yMin - 0.4f, SeaCourt.yMax + 0.4f),
                Blockout.Area(SeaCourt.xMax, SeaCourt.xMax + 0.4f, SeaCourt.yMin - 0.4f, SeaCourt.yMax + 0.4f),
                Blockout.Area(SeaCourt.xMin, CourtSteps.xMin, SeaCourt.yMin - 0.4f, SeaCourt.yMin),
                Blockout.Area(CourtSteps.xMax, SeaCourt.xMax, SeaCourt.yMin - 0.4f, SeaCourt.yMin),
                Blockout.Area(SeaCourt.xMin, CourtDoor.x - gate, SeaCourt.yMax, SeaCourt.yMax + 0.4f),
                Blockout.Area(CourtDoor.x + gate, SeaCourt.xMax, SeaCourt.yMax, SeaCourt.yMax + 0.4f),
            })
            {
                Blockout.Solid(collision, "Court Wall", side, 4.2f).transform.position += Vector3.up * climb;
            }

            for (int i = 0; i < BellsForTwo; i++)
            {
                Blockout.Solid(collision, "Bell Stand", BellStand(CourtBells[i]), 5f).transform.position += Vector3.up * climb;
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

        static CustomsYard BuildMachine(PlayerJoinManager joinManager, GameObject hud, LiftGate gate)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<CustomsMachineConfig>(MachineConfigPath);
            // As far as the yard goes, and a faster turn (PT-26).
            config.RoamHalfExtents = new Vector2(8.6f, 5.0f);
            config.MaxRoamRadius = 10f;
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
                    created.Inner = 8f;
                    created.Outer = 12f;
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

            CustomsMachine machine = PlaceMachine(null, joinManager, hud, MachinePosition, openGround: 0f);

            var ground = new GameObject("Customs Yard").AddComponent<CustomsYard>();
            var yard = new SerializedObject(ground);
            yard.FindProperty("_joinManager").objectReferenceValue = joinManager;
            yard.FindProperty("_machine").objectReferenceValue = machine;
            yard.FindProperty("_gate").objectReferenceValue = gate;
            yard.FindProperty("_yard").rectValue = Yard;
            yard.ApplyModifiedPropertiesWithoutUndo();
            return ground;
        }

        /// <param name="openGround">Away from its yard: how far the open ground round it reaches (m); 0 at home.</param>
        internal static CustomsMachine PlaceMachine(Transform parent, PlayerJoinManager joinManager, GameObject hud, Vector3 at, float openGround)
        {
            (Transform root, Animator animator) = Actor("Customs Machine", MachinePath, at, new Vector2(0.85f, 2.5f));
            root.SetParent(parent, true);
            var machine = root.gameObject.AddComponent<CustomsMachine>();
            var serialized = new SerializedObject(machine);
            serialized.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<CustomsMachineConfig>(MachineConfigPath);
            serialized.FindProperty("_shield").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<ShieldConfig>(MachineShieldPath);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_openGround").floatValue = openGround;
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            SetClips(serialized, MachinePath, ("_wake", "Wake"), ("_brace", "Brace"), ("_bash", "Bash"), ("_stagger", "BellStagger"), ("_shutdown", "Shutdown"));
            SetClips(serialized, MachineMovesPath, ("_slam", "Slam"), ("_round", "Spin"), ("_charge", "Charge"), ("_throw", "Throw"));
            serialized.FindProperty("_shieldBone").objectReferenceValue = Bone(root, "Shield");
            serialized.FindProperty("_bellBone").objectReferenceValue = Bone(root, "Bell");
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            serialized.FindProperty("_bar").objectReferenceValue = Bar(hud, "Customs Machine");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return machine;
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

            var serialized = new SerializedObject(root.AddComponent<DryTide>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = TideConfig(configPath, quick: configPath == QuickTideConfigPath);
            serialized.FindProperty("_channel").rectValue = Blockout.Area(-across, across, -along, along);
            serialized.FindProperty("_fromX").floatValue = fromX;
            serialized.FindProperty("_toX").floatValue = toX;
            serialized.FindProperty("_ledgeHeight").floatValue = ChannelDrop;
            serialized.FindProperty("_near").floatValue = 5f;
            serialized.FindProperty("_seaDepth").floatValue = Height - ChannelDrop - SeaHeight - 0.1f;
            serialized.FindProperty("_wave").objectReferenceValue = wave;
            serialized.FindProperty("_lip").objectReferenceValue = lip;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.transform.SetPositionAndRotation(new Vector3(channel.center.x, Height - ChannelDrop, channel.center.y), Quaternion.Euler(0f, eastward ? 90f : 180f, 0f));
        }

        static DryTideConfig TideConfig(string path, bool quick)
        {
            var cfg = ArenaSceneBuilder.LoadOrCreateAsset<DryTideConfig>(path);
            // Faster and more frequent surging waves (PT-27).
            cfg.HarmlessSweeps = 0;
            cfg.WarningTime = quick ? 0.80f : 0.90f;
            cfg.SweepTime = quick ? 0.92f : 1.05f;
            cfg.FallTime = quick ? 0.45f : 0.50f;
            cfg.DryTime = quick ? 1.10f : 1.25f;
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        // ---- Quay crabs -------------------------------------------------------------------------------------------

        /// <summary>
        /// One alone on the strand, beside the first channel, then four on the islet in twos (with a spitter while two
        /// play), and a pair coming down the
        /// headland's path. Behind each a wall of rushing water stands across the way on from the start, higher than anybody
        /// jumps, and over everything one could walk on: each channel from sea to sea, and the headland as a fall out of the
        /// cliff, across the path and down into the cove. It runs dry once they are beaten.
        /// </summary>
        static void BuildCrabFights(PlayerJoinManager joinManager, SharedAssets assets)
        {
            // The island's wall of water stands far enough in for its whole reach to end at the low rail (see BuildLand), not beside it.
            Material waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Echo/Art/Environments/TideLock/SP_water.mat")
                ?? Painted("Breaker_water", OwnColors["Breaker"]["water"], Folder, sheet: true);
            Fight("Ledge Crab", LedgeFightPath, new Vector3(39.4f, Height, 388f), 2.4f, new[] { new Wave { Lungers = 1 } },
                new[] { OnLand(41.2f, 390.2f), OnLand(41.2f, 385.8f) }, new Vector3(WestChannel.xMax - 1.0f, Height - 0.1f, WestChannel.center.y), WestChannel.height, 90f, 1f, -9.4f, 10f);
            // On the islet two crabs work together against two players, and the second pair has a spitter behind it.
            WaveArena island = Fight("Island Crabs", IslandFightPath, new Vector3(54.6f, Height, 388f), 3.6f, new[] { new Wave { Lungers = 2 }, new Wave { Lungers = 2, Spitters = 1 } },
                new[] { OnLand(60.4f, 386.2f), OnLand(57.6f, 392.4f), OnLand(58.4f, 383.6f), OnLand(61f, 388.2f) }, new Vector3(EastChannel.center.x, Height - 0.1f, EastChannel.yMin + 2.2f), EastChannel.width, 0f, 1f, -9.2f, 10.6f);
            var pack = new SerializedObject(island.gameObject.AddComponent<CrabPack>());
            pack.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<CrabPackConfig>(CrabPackPath);
            pack.FindProperty("_joinManager").objectReferenceValue = joinManager;
            pack.FindProperty("_arena").objectReferenceValue = island;
            pack.ApplyModifiedPropertiesWithoutUndo();
            Fight("Headland Crabs", HeadlandFightPath, OnLand(45f, 413.8f), 4.5f, new[] { new Wave { Lungers = 2 } },
                new[] { OnLand(40.4f, 416.4f), OnLand(40.8f, 412.6f) }, OnLand(37.4f, 417f), 14.4f, -84f, -1f, -11.6f, 8f);

            WaveArena Fight(string name, string path, Vector3 centre, float radius, Wave[] waves, Vector3[] spawns, Vector3 shut, float width, float yaw, float flowSign, float from, float to)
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
                WaveArena arena = ArenaSceneBuilder.CreateEncounter(root, config, joinManager, assets, pad, spawns, null, null, assets.CrabPrefab);
                WaterBarrier(arena, shut, width, yaw, flowSign, from, to, joinManager, waterMat);
                return arena;
            }
        }

        /// <summary>How high the walls of water stand (m): over anybody's head, and over what a jump and a second one reach.</summary>
        const float WaterHigh = 3.3f;

        /// <summary>
        /// The wall of rushing water across a crossing. It covers everything between the two ends (local X), which lie in the
        /// sea or against a cliff; the ground under it is measured here, and it builds its sheet from that.
        /// </summary>
        static void WaterBarrier(WaveArena arena, Vector3 position, float width, float yaw, float flowSign, float from, float to,
            PlayerJoinManager joinManager, Material water)
        {
            var barrier = new GameObject("Flowing Water Barrier");
            barrier.transform.SetParent(arena.transform, false);
            barrier.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var solid = barrier.AddComponent<BoxCollider>();
            solid.center = new Vector3((from + to) * 0.5f, 2.2f, 0.78f);
            solid.size = new Vector3(to - from, 8f, 0.45f);
            BuildTorrentSpray(barrier.transform, width, flowSign);

            var serialized = new SerializedObject(barrier.AddComponent<FlowingWaterBarrier>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_arena").objectReferenceValue = arena;
            serialized.FindProperty("_solid").objectReferenceValue = solid;
            serialized.FindProperty("_water").objectReferenceValue = water;
            serialized.FindProperty("_from").floatValue = from;
            serialized.FindProperty("_to").floatValue = to;
            serialized.FindProperty("_width").floatValue = width + 0.6f;
            serialized.FindProperty("_height").floatValue = WaterHigh;
            serialized.FindProperty("_flowSign").floatValue = flowSign;
            SerializedProperty ground = serialized.FindProperty("_ground");
            ground.arraySize = Mathf.CeilToInt((to - from) / 0.4f) + 1;
            for (int i = 0; i < ground.arraySize; i++)
            {
                Vector3 at = barrier.transform.TransformPoint(new Vector3(Mathf.Lerp(from, to, i / (ground.arraySize - 1f)), 0f, 0f));
                ground.GetArrayElementAtIndex(i).floatValue = Lowest(at.x, at.z) - position.y;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The ground here, or the sea where that is higher. The unseen rail stands on the ground, so the lowest counts.</summary>
        static float Lowest(float x, float z)
        {
            float lowest = float.MaxValue;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 30f, z), Vector3.down, 40f))
            {
                if (hit.collider.transform.root.name == LandRoot && hit.normal.y > 0.05f)
                {
                    lowest = Mathf.Min(lowest, hit.point.y);
                }
            }

            return lowest < float.MaxValue ? Mathf.Max(lowest, SeaHeight) : SeaHeight;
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

        /// <summary>A way on or off a boss's ground, shut by the place's mist and solid as high as anyone can jump.</summary>
        /// <param name="low">It stands between the camera and the fight: the camera looks over it.</param>
        internal static GameObject Barrier(string name, Transform parent, Vector3 position, float width, float yaw, MistGateBuilder.Look look, bool low = false)
        {
            var barrier = new GameObject(name);
            barrier.transform.SetParent(parent, false);
            barrier.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var solid = barrier.AddComponent<BoxCollider>();
            // Higher than it looks: a jump with an echo's push goes 2.3 m up, and crates stand about.
            solid.center = Vector3.up * 3f;
            solid.size = new Vector3(width + 0.2f, 6.4f, 0.4f);
            MistGateBuilder.Fill(barrier, width + 1.2f, low, look);
            return barrier;
        }

        // ---- The Guard-lord's court -------------------------------------------------------------------------------

        static void BuildCourt(PlayerJoinManager joinManager, GameObject hud)
        {
            Transform court = new GameObject("Guard-lord Court").transform;
            Material glow = TideLockSceneBuilder.Glow();
            GuardLord lord = BuildLord(joinManager, hud, court, glow);
            GameObject barrier = Barrier("Court Barrier", court, new Vector3(CourtSteps.center.x, CourtHeight, SeaCourt.yMin), CourtSteps.width, 0f, MistGateBuilder.Sea, low: true);

            var bells = new List<Object>();
            var lines = new List<Object>();
            var halos = new List<Object>();
            var beads = new List<Object>();
            var stands = new List<Object>();
            Material haze = ArenaSceneBuilder.GlowMaterial("BellGlow", new Color(1f, 0.74f, 0.28f), 0.34f);
            for (int i = 0; i < CourtBells.Length; i++)
            {
                Vector3 stand = CourtBells[i] + Vector3.up * CourtHeight;
                bool north = CourtBells[i].z > LordPosition.z;
                Transform holds = court;
                if (i >= BellsForTwo)
                {
                    // Stand, bell and what one runs into: all of it is there only with a third and a fourth player.
                    holds = new GameObject(BellNames[i] + " Stand").transform;
                    holds.SetParent(court, false);
                    Blockout.Solid(holds, "Bell Stand", BellStand(CourtBells[i]), 5f).transform.position += Vector3.up * CourtHeight;
                    stands.Add(holds.gameObject);
                }

                MillToSaltcoastBuilder.Place("TL_Stand", holds, stand, north ? 0f : 180f, TideLockSceneBuilder.Folder);
                StrikeBell bell = TideLockSceneBuilder.Bell(holds, stand, BellNames[i]);
                if (!north)
                {
                    bell.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                }

                if (holds != court)
                {
                    holds.gameObject.SetActive(false);
                }

                bells.Add(bell);
                Vector3 toBell = (stand - LordPosition).normalized;
                Transform line = TideLockSceneBuilder.LitLine(court, stand + (north ? Vector3.back : Vector3.forward) * 0.45f + Vector3.up * 0.04f, LordPosition + toBell * (1.35f * lord.Config.Size) + Vector3.up * 0.04f, glow);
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

            GuardLordDoor door = BuildCourtDoor(court, glow);
            var beyond = new GameObject("Beyond the Court");
            beyond.transform.SetParent(court, false);
            StageExit exit = WarFrontSceneBuilder.CreateExit(beyond.transform, joinManager, hud, WayOn, Echo.Menus.SceneNames.SaltPans, null);
            CaveWay.WalkOn(exit);
            var walk = new SerializedObject(exit);
            walk.FindProperty("_onward").vector2Value = Onward; // the path bends east
            walk.ApplyModifiedPropertiesWithoutUndo();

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
            TutorialStretchBuilder.SetArray(fight.FindProperty("_stands"), stands);
            fight.FindProperty("_beyond").objectReferenceValue = beyond;
            fight.FindProperty("_crownDrop").objectReferenceValue = crownDrop;
            fight.FindProperty("_door").objectReferenceValue = door;
            fight.FindProperty("_group").objectReferenceValue = Object.FindAnyObjectByType<CinemachineTargetGroup>();
            fight.ApplyModifiedPropertiesWithoutUndo();

            // From further back in here. While her ward is up the bells themselves pull the picture wide enough for both (see the fight).
            var view = new GameObject("Court Camera View").AddComponent<CameraOverlook>();
            view.transform.position = LordPosition;
            var framing = new SerializedObject(view);
            framing.FindProperty("_joinManager").objectReferenceValue = joinManager;
            framing.FindProperty("_rig").objectReferenceValue = Object.FindAnyObjectByType<SharedCameraRig>();
            framing.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(CourtViewPath, made =>
            {
                made.Inner = 14.5f;
                made.Outer = 19f;
                made.Pitch = 34f;
                made.Distance = 26f;
                made.Below = 0.05f;
                made.ClearAir = 35f;
                made.Smoothing = 0.55f;
            });
            framing.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Two planked leaves with blue bands and brass rings in the north arch, hung to swing toward the court,
        /// and the lit edge that shows the way once the duel is over.
        /// </summary>
        static GuardLordDoor BuildCourtDoor(Transform court, Material glow)
        {
            Dictionary<string, string> colors = TideLockSceneBuilder.Colors;
            Material oak = Painted("TL_oak", colors["oak"], Folder), wood = Painted("TL_wood", colors["wood"], Folder);
            Material navy = Painted("TL_navy", colors["navy"], Folder), brass = Painted("TL_brass", colors["brass"], Folder);
            var root = new GameObject("Court Door");
            root.transform.SetParent(court, false);
            root.transform.position = CourtDoor;

            var leaves = new List<Object>();
            const float leaf = DoorWidth * 0.5f;
            foreach (float side in new[] { -1f, 1f })
            {
                Transform hinge = new GameObject(side < 0f ? "West Leaf" : "East Leaf").transform;
                hinge.SetParent(root.transform, false);
                hinge.localPosition = new Vector3(side * leaf, 0f, 0f);
                const int planks = 5;
                for (int i = 0; i < planks; i++)
                {
                    float at = (i + 0.5f) * leaf / planks;
                    Piece("Plank", hinge, i % 2 == 0 ? oak : wood, new Vector3(-side * at, DoorHeight * 0.5f + 0.02f, i % 2 * 0.015f), new Vector3(leaf / planks - 0.02f, DoorHeight, 0.12f));
                }

                foreach (float up in new[] { 0.55f, 1.75f, 2.95f })
                {
                    Piece("Band", hinge, navy, new Vector3(-side * leaf * 0.5f, up, 0f), new Vector3(leaf - 0.06f, 0.2f, 0.2f));
                    Piece("Hinge", hinge, brass, new Vector3(-side * 0.12f, up, 0f), new Vector3(0.22f, 0.26f, 0.24f));
                }

                Piece("Handle", hinge, brass, new Vector3(-side * (leaf - 0.22f), 1.32f, -0.13f), new Vector3(0.1f, 0.46f, 0.1f));
                leaves.Add(hinge);
            }

            var block = new GameObject("Shut");
            block.transform.SetParent(root.transform, false);
            var solid = block.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, 2.1f, 0.05f);
            solid.size = new Vector3(4.1f, 4.2f, 0.4f);

            Transform light = new GameObject("Court Door Light").transform;
            light.SetParent(root.transform, false);
            foreach (float side in new[] { -1f, 1f })
            {
                Piece("Edge", light, glow, new Vector3(side * 1.95f, DoorHeight * 0.5f, 0.35f), new Vector3(0.09f, DoorHeight, 0.09f));
            }

            Piece("Edge", light, glow, new Vector3(0f, DoorHeight, 0.35f), new Vector3(DoorWidth, 0.09f, 0.09f));
            Piece("Edge", light, glow, new Vector3(0f, 0.02f, 0.35f), new Vector3(DoorWidth, 0.05f, 0.14f));
            light.gameObject.SetActive(false);

            var door = root.AddComponent<GuardLordDoor>();
            var serialized = new SerializedObject(door);
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_leaves"), leaves);
            serialized.FindProperty("_block").objectReferenceValue = solid;
            serialized.FindProperty("_light").objectReferenceValue = light.gameObject;
            serialized.FindProperty("_splinters").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return door;

            void Piece(string name, Transform parent, Material material, Vector3 at, Vector3 size)
            {
                GameObject piece = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, name, parent, material);
                piece.transform.localPosition = at;
                piece.transform.localScale = size;
                piece.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static GuardLord BuildLord(PlayerJoinManager joinManager, GameObject hud, Transform court, Material glow)
        {
            // Her rounds: she tries one bell, looks down the steps, and tries the other.
            Vector3[] rounds = { new Vector3(15.5f, CourtHeight, 437.9f), new Vector3(24.5f, CourtHeight, 425.7f), new Vector3(33.5f, CourtHeight, 437.9f) };
            return PlaceLord(joinManager, hud, court, glow, LordPosition, LordGround, SeaCourt, rounds, guest: false);
        }

        /// <param name="ground">Where she herself may go.</param>
        /// <param name="floor">How far her water runs.</param>
        /// <param name="guest">Away from her court: no bells, no door, a round floor.</param>
        internal static GuardLord PlaceLord(PlayerJoinManager joinManager, GameObject hud, Transform court, Material glow, Vector3 home, Rect ground, Rect floor, Vector3[] rounds, bool guest)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<GuardLordConfig>(LordConfigPath);
            // As she is drawn: she and her ward grow by GuardLordConfig.Size when the scene starts.
            (Transform root, Animator animator) = Actor("Guard-lord", LordPath, home, new Vector2(0.55f, 2.3f));
            // Her colours are painted on the model itself: one white material shows them.
            Material painted = MillToSaltcoastBuilder.PaintedMaterial("GL_painted", outlined: true, ActorFolder);
            foreach (SkinnedMeshRenderer skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.sharedMaterial = painted;
            }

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
                half.transform.SetPositionAndRotation(home, Quaternion.Euler(0f, side < 0f ? 180f : 0f, 0f));
                half.GetComponent<MeshFilter>().sharedMesh = WardHalf();
                var renderer = half.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = glow;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                half.SetActive(false);
                halves.Add(half);
            }

            if (guest)
            {
                root.SetParent(court, true);
            }

            var lord = root.gameObject.AddComponent<GuardLord>();
            var serialized = new SerializedObject(lord);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            SetClips(serialized, LordPath, ("_guard", "Guard"), ("_walk", "Walk"), ("_sideStep", "Side"), ("_lunge", "Lunge"), ("_reap", "Reap"), ("_reapBack", "ReapBack"),
                ("_dash", "Dash"), ("_leap", "Leap"), ("_hop", "Backstep"), ("_call", "Call"), ("_reel", "BellBreak"), ("_disarm", "Disarm"),
                ("_heel", "Heel"), ("_butt", "Butt"), ("_block", "Block"));
            serialized.FindProperty("_ground").rectValue = ground;
            serialized.FindProperty("_isGuest").boolValue = guest;
            SerializedProperty stops = serialized.FindProperty("_rounds"), tries = serialized.FindProperty("_tries");
            stops.arraySize = tries.arraySize = rounds.Length;
            for (int i = 0; i < rounds.Length; i++)
            {
                stops.GetArrayElementAtIndex(i).vector3Value = rounds[i];
                tries.GetArrayElementAtIndex(i).boolValue = i != 1;
            }

            serialized.FindProperty("_door").vector3Value = BehindDoor;
            serialized.FindProperty("_court").rectValue = floor;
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
