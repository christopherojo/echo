using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Echo.Bosses;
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
    /// Saltcoast past the market's salt gate, in the same scene and straight on (docs/production/tasks/006): the twin-bell
    /// lock, the customs yard and its machine, the channel the dry tide sweeps, a dry refuge, and the sea court with the
    /// Guard-lord. Uses the kits in Art/Blender/Saltcoast at the places in their modules.json, in the market's colours.
    /// Everything stands on the market landing's height.
    /// </summary>
    internal static class SaltcoastUpperBuilder
    {
        const string Kit = "Art/Blender/Saltcoast";
        const string Folder = "Assets/Echo/Art/Environments/Saltcoast";
        const string ActorFolder = "Assets/Echo/Art/Characters/Saltcoast";
        const string LordPath = ActorFolder + "/GuardLord.fbx";
        const string MachinePath = ActorFolder + "/CustomsMachine.fbx";
        const string LordConfigPath = "Assets/Echo/Config/GuardLord.asset";
        const string MachineConfigPath = "Assets/Echo/Config/CustomsMachine.asset";
        const string MachineShieldPath = "Assets/Echo/Config/MachineShield.asset";
        const string TideConfigPath = "Assets/Echo/Config/DryTide.asset";
        const string LevelConfigPath = "Assets/Echo/Config/SaltcoastLevel.asset";

        const float Height = SaltcoastMarketBuilder.LandingHeight;

        public static readonly Vector3 LockCheckpoint = new Vector3(12f, Height, 341.8f);

        /// <summary>In the lock's passage, past its gate: too narrow to miss, and out of reach until the gate is open.</summary>
        public static readonly Vector3 YardCheckpoint = new Vector3(12f, Height, 358.2f);
        public static readonly Vector3 RefugeCheckpoint = new Vector3(12f, Height, 385.6f);

        public static readonly Vector3 MachinePosition = new Vector3(12f, Height, 365.5f);
        public static readonly Vector3 LordPosition = new Vector3(12f, Height, 393.5f);

        /// <summary>9 m apart, like the lock's: closer together, one player can ring both without an echo.</summary>
        static readonly Vector3[] CourtBells = { new Vector3(7.5f, 0f, 396.8f), new Vector3(16.5f, 0f, 396.8f) };

        // Floors run to the inner face of the curbs.
        static readonly Rect Yard = Blockout.Area(6.46f, 17.54f, 359.4f, 371.2f);
        static readonly Rect SouthLedge = Blockout.Area(9.04f, 14.96f, 371.2f, 375.5f);
        static readonly Rect Channel = Blockout.Area(9.04f, 14.96f, 375.5f, 383.5f);
        static readonly Rect Refuge = Blockout.Area(9.04f, 14.96f, 383.5f, 387.7f);
        static readonly Rect SeaCourt = Blockout.Area(6.46f, 17.54f, 387.7f, 399.1f);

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
            ["TL_Harbour"] = new Dictionary<string, string> { ["turquoise"] = "2f93b4" },
            ["TL_Brine"] = new Dictionary<string, string> { ["turquoise"] = "58bcc6" },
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

        static readonly string[] Lists = { "Upper", "SeaCourt", "Customs", "DryTide" };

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

            foreach ((string module, string source) in Modules())
            {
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

            ArenaSceneBuilder.EnsureFolder(ActorFolder);
            var actors = new Dictionary<string, Material>();
            foreach (KeyValuePair<string, string> pair in ActorColors)
            {
                actors["TL_" + pair.Key] = Painted("SC_" + pair.Key, pair.Value, ActorFolder);
            }

            foreach ((string source, string path) in new[] { ("GuardLord/GuardLord.fbx", LordPath), ("CustomsMachine/CustomsMachine.fbx", MachinePath) })
            {
                MillToSaltcoastBuilder.ImportModel($"{Kit}/{source}", path, actors);
                TutorialStretchBuilder.ImportClips(path, loop: false, keepMaterials: true);
            }
        }

        static Material Painted(string name, string hex, string folder, bool sheet = false)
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
                    if (!seen.Add(piece.module))
                    {
                        continue;
                    }

                    string own = $"{Kit}/{kit}/FBX/{piece.module}.fbx";
                    yield return (piece.module, File.Exists(own) ? own : $"{Kit}/Market/FBX/{piece.module}.fbx");
                }
            }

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

        static KitPiece[] Pieces(string kit) => JsonUtility.FromJson<KitList>(File.ReadAllText($"{Kit}/{kit}/modules.json")).unity;

        // ---- Scene ------------------------------------------------------------------------------------------------

        /// <summary>Everything from the salt gate to the end of the build. Returns the scenery that may hide a player.</summary>
        public static List<Object> Build(PlayerJoinManager joinManager, GameObject hud)
        {
            Transform saltGate = SaltcoastMarketBuilder.BuildGate(joinManager);
            List<Object> scenery = TideLockSceneBuilder.BuildLock(Height,
                new[] { TideLockSceneBuilder.Bridge, TideLockSceneBuilder.Court, TideLockSceneBuilder.Passage }, SaltcoastMarketBuilder.Steps, Yard, joinManager, hud);

            Transform upper = new GameObject("Saltcoast Upper").transform;
            PlaceScenery(upper);
            BuildQuay(upper);
            BuildCollision();

            LiftGate yardGate = BuildYardGate();
            BuildMachine(joinManager, hud, yardGate);
            BuildTide(joinManager);
            BuildCourt(joinManager, hud);

            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Lock Checkpoint", LockCheckpoint, 2, LevelConfigPath, 3.2f);
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Yard Checkpoint", YardCheckpoint, 3, LevelConfigPath);
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Refuge Checkpoint", RefugeCheckpoint, 4, LevelConfigPath);
            scenery.Add(upper);
            scenery.Add(saltGate);
            scenery.Add(yardGate.transform);
            return scenery;
        }

        static GameObject Place(string module, Transform parent, Vector3 position, float yaw = 0f) =>
            MillToSaltcoastBuilder.Place(module, parent, position, yaw, Folder);

        static void PlaceScenery(Transform upper)
        {
            foreach (string kit in Lists)
            {
                foreach (KitPiece piece in Pieces(kit))
                {
                    Vector3 at = piece.At;
                    switch (piece.module)
                    {
                        // Shown by their own code, or replaced: the ward's lines, the tide, the bells (moved further apart).
                        case "TL_Ward":
                        case "TL_Surge":
                        case "TL_RecalledTide":
                        case "TL_Stand":
                        case "TL_Bell":
                            continue;

                        // The derrick stands in the middle of the east side.
                        case "TL_Arcade" when at.x > 12f && Mathf.Abs(at.z - 365.5f) < 1f:
                            continue;

                        // Where the bells are now.
                        case "TL_Flowers" when at.z > 395f:
                            continue;
                    }

                    GameObject placed = Place(piece.module, upper, at, piece.yaw);
                    if (placed == null)
                    {
                        continue;
                    }

                    if (piece.module == "TL_Harbour")
                    {
                        // Starts behind the market's own harbour.
                        placed.transform.localScale = Vector3.Scale(placed.transform.localScale, new Vector3(1.3f, 1f, 1f));
                        placed.transform.position = new Vector3(12f, -2.4f, 403f);
                    }
                    else if (piece.module == "QM_Skiff")
                    {
                        // Left behind by the tide, on its side.
                        placed.transform.rotation = Quaternion.Euler(3f, -13f, 16f);
                    }

                    bool flat = piece.module == "TL_Harbour" || piece.module == "TL_Compass" || piece.module == "TL_Brine" || piece.module == "TL_Salt";
                    foreach (Renderer renderer in placed.GetComponentsInChildren<Renderer>())
                    {
                        renderer.shadowCastingMode = flat ? ShadowCastingMode.Off : ShadowCastingMode.On;
                        renderer.gameObject.isStatic = true;
                    }
                }
            }
        }

        /// <summary>The kit's slabs are half a metre thick: walls down into the water, so they stand instead of hanging there.</summary>
        static void BuildQuay(Transform upper)
        {
            Material wall = Painted("QuayWall", "e6d8c2", Folder);
            Material foot = Painted("QuayFoot", "a89684", Folder);
            Rect[] slabs =
            {
                Blockout.Area(10f, 14f, 340.4f, 343.5f), Blockout.Area(6f, 18f, 343.5f, 355.5f), Blockout.Area(10f, 14f, 355.5f, 359.5f),
                Blockout.Area(6f, 18f, 359.5f, 371.5f), Blockout.Area(9f, 15f, 371.5f, 387.5f), Blockout.Area(6f, 18f, 387.5f, 399.5f),
            };
            foreach (Rect slab in slabs)
            {
                Block("Quay Wall", slab, 0.12f, -1.5f, 0.3f, wall);
                Block("Quay Foot", slab, -0.12f, -3.2f, -1.5f, foot);
            }

            void Block(string name, Rect slab, float inset, float bottom, float top, Material material)
            {
                GameObject block = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, name, upper, material);
                block.transform.position = new Vector3(slab.center.x, (bottom + top) * 0.5f, slab.center.y);
                block.transform.localScale = new Vector3(slab.width - inset * 2f, top - bottom, slab.height - inset * 2f);
                block.isStatic = true;
            }
        }

        static void BuildCollision()
        {
            Transform collision = new GameObject("Saltcoast Upper Collision").transform;
            Rect[] floors = { Yard, SouthLedge, Channel, Refuge, SeaCourt };
            foreach (Rect floor in floors)
            {
                Blockout.Floor(collision, floor);
            }

            Blockout.Outline(collision, floors, TideLockSceneBuilder.Passage, null);

            // The openings north of the yard and south of the court are 4 m wide; the ledges are 6.
            foreach (float z in new[] { 371.27f, 387.73f })
            {
                Blockout.Solid(collision, "Curb", Blockout.Area(8.5f, 10f, z - 0.23f, z + 0.23f));
                Blockout.Solid(collision, "Curb", Blockout.Area(14f, 15.5f, z - 0.23f, z + 0.23f));
            }

            // The yard: arcades on both sides (a gap in the east for the derrick), and what the machine guards.
            Blockout.Solid(collision, "Arcade West", Blockout.Area(5.7f, 7.6f, 359.1f, 371.9f));
            Blockout.Solid(collision, "Arcade East", Blockout.Area(16.4f, 18.3f, 359.1f, 363.9f));
            Blockout.Solid(collision, "Arcade East", Blockout.Area(16.4f, 18.3f, 367.1f, 371.9f));
            Blockout.Solid(collision, "Cargo", Blockout.Area(7.4f, 8.6f, 363.4f, 365.8f));
            Blockout.Solid(collision, "Cargo", Blockout.Area(15.4f, 16.6f, 368.4f, 369.6f));

            // The court: beacons in the corners, flowers, bell stands.
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in new[] { 388.2f, 398.8f })
                {
                    Blockout.Solid(collision, "Beacon", Blockout.Area(12f + 5.22f * side - 0.5f, 12f + 5.22f * side + 0.5f, z - 0.5f, z + 0.5f));
                }

                Blockout.Solid(collision, "Flowers", Blockout.Area(12f + 4.72f * side - 0.7f, 12f + 4.72f * side + 0.7f, 388.8f, 390.2f));
            }

            foreach (Vector3 bell in CourtBells)
            {
                TideLockSceneBuilder.StandBlock(collision, bell);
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
            var place = new Vector3(12f, Height, 371.3f);
            GameObject bars = MillToSaltcoastBuilder.Place("TL_LiftGate", root.transform, place, 0f, TideLockSceneBuilder.Folder);
            GameObject block = Blockout.Solid(root.transform, "Yard Gate Block", Blockout.Area(10f, 14f, 371f, 371.6f));
            block.transform.position += Vector3.up * Height;
            Blockout.ClearStatic(block);
            return Gate(root, bars.transform, block.GetComponent<Collider>(), Vector3.down * 3.6f);
        }

        // ---- The customs machine ----------------------------------------------------------------------------------

        static void BuildMachine(PlayerJoinManager joinManager, GameObject hud, LiftGate gate)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<CustomsMachineConfig>(MachineConfigPath);
            bool made = AssetDatabase.LoadAssetAtPath<ShieldConfig>(MachineShieldPath) == null;
            var shield = ArenaSceneBuilder.LoadOrCreateAsset<ShieldConfig>(MachineShieldPath);
            if (made)
            {
                // Slower to turn than the practice shield: it is big, and running round it is the way to its bell.
                shield.TurnSpeed = 95f;
                EditorUtility.SetDirty(shield);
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
            serialized.FindProperty("_warning").objectReferenceValue = Strip("Bash Mark", root, config.BashHalfWidth * 2f, config.BashReach);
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

        /// <summary>The red of the Hare's kick: a blow lands here.</summary>
        static Material DangerMaterial() => MillToSaltcoastBuilder.Tinted("SaltcoastDanger", new Color(0.88f, 0.1f, 0.1f, 0.5f));

        /// <summary>The bright border that lifts a mark off the pale paving.</summary>
        static Material DangerRimMaterial() => MillToSaltcoastBuilder.Tinted("SaltcoastDangerRim", new Color(1f, 0.95f, 0.9f, 0.95f));

        /// <summary>A flat strip straight ahead of an actor.</summary>
        static GameObject Strip(string name, Transform actor, float width, float reach)
        {
            const float rim = GuardLord.MarkRim;
            var strip = new GameObject(name);
            strip.transform.SetParent(actor, false);
            Box("Fill", DangerMaterial(), 0f, reach * 0.5f, width, reach, 0.07f);
            Box("End", DangerRimMaterial(), 0f, reach - rim * 0.5f, width, rim, 0.08f);
            foreach (float side in new[] { -1f, 1f })
            {
                Box("Side", DangerRimMaterial(), side * (width - rim) * 0.5f, reach * 0.5f, rim, reach, 0.08f);
            }

            strip.SetActive(false);
            return strip;

            void Box(string part, Material material, float x, float z, float wide, float deep, float height)
            {
                GameObject box = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, part, strip.transform, material);
                box.transform.localPosition = new Vector3(x, height, z);
                box.transform.localRotation = Quaternion.identity;
                box.transform.localScale = new Vector3(wide, 0.02f, deep);
                box.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static BossBar Bar(GameObject hud, string label)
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

        static void BuildTide(PlayerJoinManager joinManager)
        {
            const float fromX = 8f, toX = 16f;
            var root = new GameObject("Dry Tide");
            root.transform.position = new Vector3(12f, Height, Channel.center.y);

            Transform wave = new GameObject("Wave").transform;
            wave.SetParent(root.transform, false);
            wave.position = new Vector3(fromX, Height, Channel.center.y);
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

            // Which way it runs: arrows on both ledges, a pair for each step across.
            var arrows = new List<Object>();
            const int steps = 5;
            var light = AssetDatabase.LoadAssetAtPath<Material>(WarFrontSceneBuilder.SoldierFolder + "/MemoryTide.mat");
            for (int i = 0; i < steps; i++)
            {
                foreach (float z in new[] { Channel.yMin - 0.6f, Channel.yMax + 0.6f })
                {
                    var arrow = new GameObject("Tide Arrow", typeof(MeshFilter), typeof(MeshRenderer));
                    arrow.transform.SetParent(root.transform, false);
                    arrow.transform.SetPositionAndRotation(new Vector3(Mathf.Lerp(Channel.xMin + 0.5f, Channel.xMax - 0.5f, i / (steps - 1f)), Height + 0.07f, z),
                        Quaternion.LookRotation(Vector3.right));
                    arrow.transform.localScale = new Vector3(0.42f, 1f, 0.7f);
                    arrow.GetComponent<MeshFilter>().sharedMesh = WarFrontSceneBuilder.Chevron();
                    var renderer = arrow.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = light;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    arrows.Add(renderer);
                }
            }

            var serialized = new SerializedObject(root.AddComponent<DryTide>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<DryTideConfig>(TideConfigPath);
            serialized.FindProperty("_channel").rectValue = Channel;
            serialized.FindProperty("_fromX").floatValue = fromX;
            serialized.FindProperty("_toX").floatValue = toX;
            serialized.FindProperty("_startZ").floatValue = 371.8f;
            serialized.FindProperty("_endZ").floatValue = SeaCourt.yMin + 0.4f;
            serialized.FindProperty("_wave").objectReferenceValue = wave;
            serialized.FindProperty("_lip").objectReferenceValue = lip;
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_arrows"), arrows);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- The Guard-lord's court -------------------------------------------------------------------------------

        static void BuildCourt(PlayerJoinManager joinManager, GameObject hud)
        {
            Transform court = new GameObject("Guard-lord Court").transform;
            Material glow = TideLockSceneBuilder.Glow();
            GuardLord lord = BuildLord(joinManager, hud, court, glow);

            // Low, so it never hides anybody: the camera looks over it.
            var barrier = new GameObject("Court Barrier");
            barrier.transform.SetParent(court, false);
            barrier.transform.position = new Vector3(12f, Height, SeaCourt.yMin);
            var solid = barrier.AddComponent<BoxCollider>();
            solid.center = Vector3.up * 1.5f;
            solid.size = new Vector3(4.2f, 3f, 0.4f);
            GameObject line = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Line", barrier.transform, glow);
            line.transform.localPosition = Vector3.up * 0.14f;
            line.transform.localScale = new Vector3(4f, 0.22f, 0.12f);
            line.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var bells = new List<Object>();
            var lines = new List<Object>();
            for (int i = 0; i < CourtBells.Length; i++)
            {
                Vector3 stand = CourtBells[i] + Vector3.up * Height;
                MillToSaltcoastBuilder.Place("TL_Stand", court, stand, 0f, TideLockSceneBuilder.Folder);
                bells.Add(TideLockSceneBuilder.Bell(court, stand, i == 0 ? "Court Bell West" : "Court Bell East"));
                Vector3 toBell = (stand - LordPosition).normalized;
                lines.Add(TideLockSceneBuilder.LitLine(court, stand + Vector3.back * 0.45f + Vector3.up * 0.04f, LordPosition + toBell * 0.9f + Vector3.up * 0.04f, glow));
            }

            var beyond = new GameObject("Beyond the Court");
            beyond.transform.SetParent(court, false);
            WarFrontSceneBuilder.CreateExit(beyond.transform, joinManager, hud, Rect.MinMaxRect(9.5f, 396f, 14.5f, 400f), "", null,
                "The way to the salt pans isn't built yet. This is the end of the build.");

            var fight = new SerializedObject(new GameObject("Guard-lord Fight").AddComponent<GuardLordCourt>());
            fight.FindProperty("_joinManager").objectReferenceValue = joinManager;
            fight.FindProperty("_lord").objectReferenceValue = lord;
            fight.FindProperty("_court").rectValue = Rect.MinMaxRect(SeaCourt.xMin, SeaCourt.yMin + 0.4f, SeaCourt.xMax, SeaCourt.yMax);
            fight.FindProperty("_startZ").floatValue = 389f;
            fight.FindProperty("_barrier").objectReferenceValue = barrier;
            TutorialStretchBuilder.SetArray(fight.FindProperty("_bells"), bells);
            TutorialStretchBuilder.SetArray(fight.FindProperty("_lines"), lines);
            fight.FindProperty("_beyond").objectReferenceValue = beyond;
            fight.FindProperty("_words").objectReferenceValue = WarFrontSceneBuilder.CreateCaption(hud.transform, "Court Words", 0f, 160f);
            fight.FindProperty("_greeting").stringValue = "Clear the quay. Keep that blade where I can see it.";
            fight.ApplyModifiedPropertiesWithoutUndo();
        }

        static GuardLord BuildLord(PlayerJoinManager joinManager, GameObject hud, Transform court, Material glow)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<GuardLordConfig>(LordConfigPath);
            (Transform root, Animator animator) = Actor("Guard-lord", LordPath, LordPosition, new Vector2(0.55f, 2.3f));
            Transform hook = HookTip(root, animator.gameObject);
            var trail = hook.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = ArenaSceneBuilder.GlowMaterial("HookTrail", new Color(1f, 0.5f, 0.42f), 0.55f);
            trail.time = 0.18f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.5f, 1f, 0f);
            trail.minVertexDistance = 0.08f;
            trail.emitting = false;
            trail.shadowCastingMode = ShadowCastingMode.Off;

            var fan = new GameObject("Sweep Mark", typeof(MeshFilter), typeof(MeshRenderer));
            fan.transform.SetParent(root, false);
            fan.transform.localPosition = Vector3.up * 0.08f;
            var fanRenderer = fan.GetComponent<MeshRenderer>();
            fanRenderer.sharedMaterials = new[] { DangerMaterial(), DangerRimMaterial() };
            fanRenderer.shadowCastingMode = ShadowCastingMode.Off;
            fan.SetActive(false);

            GameObject ward = Place("TL_Ward", court, LordPosition + Vector3.up * 0.06f);
            foreach (Renderer renderer in ward.GetComponentsInChildren<Renderer>())
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                System.Array.Fill(materials, glow);
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            ward.SetActive(false);

            var lord = root.gameObject.AddComponent<GuardLord>();
            var serialized = new SerializedObject(lord);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            SetClips(serialized, LordPath, ("_guard", "Guard"), ("_thrust", "Thrust"), ("_sweep", "Sweep"), ("_ward", "Ward"), ("_reel", "BellBreak"), ("_disarm", "Disarm"));
            serialized.FindProperty("_hook").objectReferenceValue = hook;
            serialized.FindProperty("_trail").objectReferenceValue = trail;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            serialized.FindProperty("_thrustMark").objectReferenceValue = Strip("Thrust Mark", root, config.ThrustHalfWidth * 2f, config.ThrustReach);
            serialized.FindProperty("_sweepMark").objectReferenceValue = fan.GetComponent<MeshFilter>();
            serialized.FindProperty("_wardLight").objectReferenceValue = ward;
            serialized.FindProperty("_bar").objectReferenceValue = Bar(hud, "The Guard-lord");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return lord;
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
            foreach ((string take, Vector4[] path) in Contacts($"{Kit}/GuardLord/contact.json"))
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
