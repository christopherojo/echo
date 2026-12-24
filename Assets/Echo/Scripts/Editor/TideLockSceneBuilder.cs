using System.Collections.Generic;
using Echo.Awakening;
using Echo.CameraRig;
using Echo.Echoes;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the twin-bell test stage (docs/production/tasks/005-lock.md): a bridge, a flat court with two bells and a
    /// spring, and a gate that both bells open. Uses the kit in Art/Blender/Saltcoast/TideLock at the kit's own X and Z. This
    /// scene has its floor at Y 0; the same lock stands behind the market's salt gate (<see cref="SaltcoastUpperBuilder"/>).
    /// Run with -executeMethod Echo.Editor.TideLockSceneBuilder.Build.
    /// </summary>
    public static class TideLockSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/TideLock.unity";
        const string ConfigPath = "Assets/Echo/Config/TideLock.asset";
        const string Source = "Art/Blender/Saltcoast/TideLock/FBX";
        internal const string Folder = "Assets/Echo/Art/Environments/TideLock";
        const string SpringSource = "Art/Blender/Claude/Spring/FBX";

        public static readonly Vector3 SpawnPosition = new Vector3(12f, 0.05f, 341.5f);
        public static readonly Vector3 SpringPosition = new Vector3(12f, 0f, 346.2f);

        /// <summary>
        /// The bells stand 9 m apart. The kit has them 5 m apart, where one player between them can strike both without an
        /// echo: a cut to each side is 0.4 s apart.
        /// </summary>
        public static readonly Vector3[] Bells = { new Vector3(7.5f, 0f, 350f), new Vector3(16.5f, 0f, 350f) };

        static readonly Vector3 Gate = new Vector3(12f, 0f, 356f);
        const float AxleHeight = 1.7f;

        /// <summary>The bell hangs this far below its axle; a sword reaches it here.</summary>
        const float BellDrop = 0.59f;
        const float BellRadius = 0.44f;

        internal static readonly Rect Bridge = Blockout.Area(10f, 14f, 339.5f, 343.5f);
        internal static readonly Rect Court = Blockout.Area(6.46f, 17.54f, 343.5f, 355.2f);
        internal static readonly Rect Passage = Blockout.Area(10f, 14f, 355.2f, 359.4f);

        static readonly string[] Modules =
        {
            "TL_Bridge", "TL_Court", "TL_Exit", "TL_Portal", "TL_LiftGate", "TL_Stand", "TL_Bell", "TL_Receiver", "TL_Conduit", "TL_Curb",
        };

        /// <summary>The kit's colour names in the market's colours: limewash, warm paving, blue cloth and slate.</summary>
        internal static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
        {
            ["plaster"] = "f0e4d2", ["sand"] = "d8c3a4", ["chalk"] = "bfb3ad", ["lime"] = "f6ecdc", ["pearl"] = "efe2cd", ["turquoise"] = "4f6fb0",
            ["navy"] = "2f4f9c", ["wood"] = "744636", ["oak"] = "935e40", ["bronze"] = "9a6134", ["brass"] = "dca956", ["bright"] = "ffe097",
        };

        [MenuItem("Echo/Build Twin Bells Test")]
        public static void Build()
        {
            Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            List<Object> scenery = BuildLock(0f, new[] { Bridge, Court, Passage }, null, null, joinManager, hud);
            BuildSea();
            TutorialStretchBuilder.FadeOccluders(joinManager, scenery);

            WarFrontSceneBuilder.CreateExit(null, joinManager, hud, Rect.MinMaxRect(Passage.xMin, 357f, Passage.xMax, Passage.yMax + 0.5f), "", null,
                "The lock is open. This is the end of the test.");
            hud.AddComponent<SceneFadeIn>();
            AtmosphereBuilder.ApplyCoast();

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Twin-bell test stage written to {ScenePath}");
        }

        internal static TideLockConfig Config() => ArenaSceneBuilder.LoadOrCreateAsset<TideLockConfig>(ConfigPath);

        /// <summary>
        /// The whole lock with its floor at this height: court, bells, gate and spring. Call it after opening a new scene, which
        /// unloads fresh assets. Returns the scenery that may hide a player.
        /// </summary>
        /// <param name="before">The floor it joins in the south, if any.</param>
        /// <param name="after">The floor it joins in the north, if any.</param>
        internal static List<Object> BuildLock(float height, Rect[] floors, Rect? before, Rect? after, PlayerJoinManager joinManager, GameObject hud)
        {
            TideLockConfig config = Config();
            Transform court = new GameObject("Tide Lock").transform;
            BuildCourt(court);
            Transform collision = new GameObject("Tide Lock Collision").transform;
            BuildCollision(collision, floors, before, after);
            Transform pieces = new GameObject("Tide Lock Pieces").transform;
            BuildBells(pieces, config, joinManager, hud);
            Transform spring = BuildSpring(SpringPosition, config, joinManager);
            foreach (Transform root in new[] { court, collision, pieces, spring })
            {
                root.position += Vector3.up * height;
            }

            return new List<Object> { court, pieces };
        }

        internal static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>();
            foreach (KeyValuePair<string, string> pair in Colors)
            {
                Material material = MillToSaltcoastBuilder.PaintedMaterial($"TL_{pair.Key}", outlined: true, Folder);
                material.SetFloat("_UseShade", 0f);
                ColorUtility.TryParseHtmlString("#" + pair.Value, out Color color);
                material.SetColor("_Albedo", color);
                materials[material.name] = material;
            }

            foreach (string module in Modules)
            {
                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", materials);
            }

            ImportSpring();
        }

        internal static void ImportSpring()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            Material water = MillToSaltcoastBuilder.ModelMaterial("SP_water", "Echo/Water", Folder);
            water.SetColor("_Deep", new Color(0.12f, 0.55f, 0.66f));
            water.SetColor("_Bright", new Color(0.62f, 0.95f, 1f));
            var spring = new Dictionary<string, Material>
            {
                ["SP_painted"] = MillToSaltcoastBuilder.PaintedMaterial("SP_painted", outlined: true, Folder),
                ["SP_water"] = water,
            };
            foreach (string module in new[] { "SP_Basin", "SP_Water" })
            {
                MillToSaltcoastBuilder.ImportModel($"{SpringSource}/{module}.fbx", $"{Folder}/{module}.fbx", spring);
            }
        }

        static GameObject Place(string module, Transform parent, Vector3 position, float yaw = 0f) =>
            MillToSaltcoastBuilder.Place(module, parent, position, yaw, Folder);

        static void BuildCourt(Transform court)
        {
            Place("TL_Bridge", court, new Vector3(12f, 0f, 341.5f));
            Place("TL_Court", court, new Vector3(12f, 0f, 349.5f));
            Place("TL_Exit", court, new Vector3(12f, 0f, 357.5f));
            Place("TL_Portal", court, Gate);
            foreach (float side in new[] { -1f, 1f })
            {
                Place("TL_Curb", court, new Vector3(12f + 2.23f * side, 0f, 341.5f));
                Place("TL_Curb", court, new Vector3(12f + 2.23f * side, 0f, 357.5f));
                foreach (float z in new[] { 345.5f, 349.5f, 353.5f })
                {
                    Place("TL_Curb", court, new Vector3(12f + 5.77f * side, 0f, z));
                }

                Place("TL_Curb", court, new Vector3(12f + 4f * side, 0f, 343.73f), -90f);
                Place("TL_Curb", court, new Vector3(12f + 4f * side, 0f, 355.27f), -90f);
            }

            foreach (Renderer renderer in court.GetComponentsInChildren<Renderer>())
            {
                renderer.gameObject.isStatic = true;
            }
        }

        static void BuildCollision(Transform collision, Rect[] floors, Rect? before, Rect? after)
        {
            foreach (Rect floor in floors)
            {
                Blockout.Floor(collision, floor);
            }

            Blockout.Outline(collision, floors, before, after);
            foreach (Vector3 bell in Bells)
            {
                StandBlock(collision, bell);
            }
        }

        internal static void StandBlock(Transform collision, Vector3 bell) =>
            Blockout.Solid(collision, "Bell Stand", Blockout.Area(bell.x - 0.92f, bell.x + 0.92f, bell.z - 0.32f, bell.z + 0.32f));

        static void BuildBells(Transform pieces, TideLockConfig config, PlayerJoinManager joinManager, GameObject hud)
        {
            GameObject gate = Place("TL_LiftGate", pieces, Gate);
            var block = Blockout.Solid(pieces, "Lift Gate Block", Blockout.Area(Bridge.xMin, Bridge.xMax, Gate.z - 0.4f, Gate.z + 0.3f));
            Blockout.ClearStatic(block);

            Material glow = Glow();
            var bells = new Object[PairedBells.Count];
            var dials = new Object[PairedBells.Count];
            var lines = new Object[PairedBells.Count];
            for (int i = 0; i < PairedBells.Count; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Place("TL_Stand", pieces, Bells[i]);
                bells[i] = Bell(pieces, Bells[i], i == 0 ? "Bell West" : "Bell East");
                GameObject dial = Place("TL_Receiver", pieces, new Vector3(Gate.x + 2.72f * side, 2.75f, 355.07f));
                dials[i] = dial.GetComponentInChildren<Renderer>();

                // The line runs from the bell to the foot of its dial. A lit copy lies on it and draws in toward the dial.
                Vector3 from = Bells[i] + Vector3.forward * 0.45f;
                var to = new Vector3(Gate.x + 2.9f * side, 0f, 354.9f);
                Vector3 along = to - from;
                float yaw = Quaternion.LookRotation(along).eulerAngles.y;
                GameObject line = Place("TL_Conduit", pieces, (from + to) * 0.5f, yaw);
                line.transform.localScale = Vector3.Scale(line.transform.localScale, new Vector3(1f, 1f, along.magnitude / 4.69f));
                lines[i] = LitLine(pieces, from, to, glow);
            }

            var tideLock = new GameObject("Twin Bells").AddComponent<TideLock>();
            var serialized = new SerializedObject(tideLock);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_bells"), bells);
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_dials"), dials);
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_lines"), lines);
            serialized.FindProperty("_gate").objectReferenceValue = gate.transform;
            serialized.FindProperty("_gateBlock").objectReferenceValue = block.GetComponent<Collider>();
            serialized.FindProperty("_message").objectReferenceValue = WarFrontSceneBuilder.CreateCaption(hud.transform, "Bell Message", 0f, 110f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Material Glow()
        {
            Material glow = MillToSaltcoastBuilder.ModelMaterial("TL_glow", "Echo/Glow", Folder);
            glow.SetColor("_BaseColor", new Color(1f, 0.72f, 0.24f));
            glow.SetFloat("_Strength", 1.8f);
            return glow;
        }

        /// <summary>A lit strip on the floor with its pivot at <paramref name="to"/>, so that it draws in toward it as its Z scale shrinks.</summary>
        internal static Transform LitLine(Transform parent, Vector3 from, Vector3 to, Material glow)
        {
            float length = (to - from).magnitude;
            var lit = new GameObject("Lit Line").transform;
            lit.SetParent(parent, false);
            lit.SetPositionAndRotation(to + Vector3.up * 0.04f, Quaternion.LookRotation(to - from));
            GameObject strip = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Strip", lit, glow);
            strip.transform.localPosition = Vector3.back * length * 0.5f;
            strip.transform.localScale = new Vector3(0.2f, 0.03f, length);
            strip.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return lit;
        }

        internal static StrikeBell Bell(Transform pieces, Vector3 stand, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(pieces, false);
            root.transform.position = stand + Vector3.up * AxleHeight;
            GameObject model = Place("TL_Bell", root.transform, root.transform.position);
            foreach (Transform part in root.GetComponentsInChildren<Transform>())
            {
                Blockout.ClearStatic(part.gameObject);
            }

            var reach = root.AddComponent<SphereCollider>();
            reach.isTrigger = true;
            reach.center = Vector3.down * BellDrop;
            reach.radius = BellRadius;
            var bell = root.AddComponent<StrikeBell>();
            var serialized = new SerializedObject(bell);
            serialized.FindProperty("_bell").objectReferenceValue = model.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return bell;
        }

        /// <summary>A solid basin that gives a charge to whoever has none. Its place is on the floor at Y 0; move the result up.</summary>
        internal static Transform BuildSpring(Vector3 place, TideLockConfig config, PlayerJoinManager joinManager)
        {
            var spring = new GameObject("Echo Spring");
            spring.transform.position = place;
            Place("SP_Basin", spring.transform, place);
            Place("SP_Water", spring.transform, place).GetComponentInChildren<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Round enough: eight sides.
            foreach (float turn in new[] { 0f, 45f })
            {
                Blockout.Box(spring.transform, "Spring", place + Vector3.up * 0.3f, new Vector3(1.95f, 0.6f, 0.8f), Quaternion.Euler(0f, turn, 0f));
                Blockout.Box(spring.transform, "Spring", place + Vector3.up * 0.3f, new Vector3(0.8f, 0.6f, 1.95f), Quaternion.Euler(0f, turn, 0f));
            }

            var serialized = new SerializedObject(spring.AddComponent<EchoSpring>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return spring.transform;
        }

        /// <summary>The market's harbour, brought down to this floor, so the court stands in water and not in the sky.</summary>
        static void BuildSea()
        {
            Transform sea = new GameObject("Harbour").transform;
            foreach (string module in new[] { "SM_Water", "SM_Town", "SM_Pans" })
            {
                WarFrontSceneBuilder.PlaceGround(module, sea, SaltcoastMarketBuilder.Folder);
            }

            sea.position = Vector3.down * SaltcoastMarketBuilder.LandingHeight;

            // Open water on the other side: the War Front's sea, brought up to the harbour's level and under the court.
            WarFrontSceneBuilder.PlaceGround("WF_Sea", sea);
            Transform open = sea.Find("WF_Sea");
            Bounds bounds = open.GetComponentInChildren<Renderer>().bounds;
            open.position += new Vector3(12f - bounds.center.x, -2.4f - bounds.max.y, 345f - bounds.center.z);
            Debug.Log($"[Echo] Open water {bounds.size} at {bounds.center}");
        }
    }
}
