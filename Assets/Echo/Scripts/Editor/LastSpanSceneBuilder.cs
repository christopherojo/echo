using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Awakening;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the Last Span (docs/gameplay/guard-boss/DESIGN.md): a winding way down a gorge, over two rope bridges one has to
    /// haul up first, past the runaway winch, and onto the round bridgehead that the Cablewright keeps. Between Ashforge and Fenlight. The land is
    /// Art/Blender/Claude/LastSpanLand, at Unity's own coordinates; its places.json says where the moving parts go.
    /// Run with -executeMethod Echo.Editor.LastSpanSceneBuilder.Build.
    /// </summary>
    public static class LastSpanSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/LastSpan.unity";
        const string Source = "Art/Blender/Claude/LastSpanLand/FBX";
        const string Folder = "Assets/Echo/Art/Environments/LastSpanLand";
        const string LandName = "Last Span Land";
        const int Planks = 22;

        static readonly string[] Modules = { "LS_Land", "LS_Cliff", "LS_Stone", "LS_Plants", "LS_Light", "LS_Far", "LS_Sky", "LS_Cloud", "LS_Rail" };
        static readonly string[] Parts = { "LS_Span", "LS_Plank", "LS_Drum" };
        static readonly string[] BackdropShadowExclusions = { "LS_Land", "LS_Cliff", "LS_Plants", "LS_Light", "LS_Far", "LS_Sky", "LS_Cloud" };

        // From Art/Blender/Claude/LastSpanLand/land.py.
        internal static readonly Vector3 SpawnPosition = new Vector3(-30f, 15.05f, -112f);
        static readonly Vector3 Middle = new Vector3(0f, 10.5f, 112f), Bridgehead = new Vector3(0f, 10.5f, 132f);
        const float Radius = 16f;

        [Serializable]
        sealed class Places
        {
            public SolidPlace[] solids;
            public BridgePlace bridge, cleft;
            public PinPlace[] pins;
            public float[] winch;
            public CablewrightBuilder.CablePlace cable;
        }

        [Serializable]
        sealed class BridgePlace
        {
            public float[] near, far, post;
        }

        [Serializable]
        sealed class PinPlace
        {
            public float[] at;
        }

        static Vector3 Land(float x, float z) => OnLand(x, z, LandName);

        [MenuItem("Echo/Build Last Span")]
        public static void Build()
        {
            Import();
            CablewrightBuilder.Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            var places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, Modules, "LS_Land", "LS_Rail", new[] { "LS_Sky", "LS_Cloud", "LS_Far", "LS_Light" }, places.solids, Folder);
            Physics.SyncTransforms();

            View("Gate", joinManager, SpawnPosition, 4f, 22f, 0.58f, "LastSpan");
            View("Lookout", joinManager, Land(30f, -70f), 6f, 22f, 0.56f, "LastSpan");
            View("Chasm", joinManager, Land(-9.5f, -53.5f), 24f, 21f, 0.5f, "LastSpan");
            View("Winch Yard", joinManager, Land(0f, 38f), 34f, 24f, 0.42f, "LastSpan");
            View("Bridgehead", joinManager, Land(0.4f, 90f), 9f, 23f, 0.56f, "LastSpan");
            int order = 0;
            foreach ((string name, float x, float z) in new[] { ("Chasm", -9.5f, -35f), ("Winch", 12.6f, 33.6f), ("Bridgehead", 1f, 86f) })
            {
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, $"{name} Checkpoint", Land(x, z), ++order);
            }

            Caption words = WarFrontSceneBuilder.CreateCaption(hud.transform, "Span Message", 1f, -225f);
            Transform guards = new GameObject("Last Span Guards").transform;
            (Enemy cinderfin, Enemy hookhand, Enemy slagtoad) = AshforgeFoeBuilder.Load();
            // Few at once: those who come here are two and know how to fight.
            PostGuard("Drum Yard", guards, joinManager, new[] { (hookhand, 4.4f, -92f, 220f), (cinderfin, 6f, -97.4f, 250f) },
                new[] { (cinderfin, 0.6f, -89.2f, 200f) }, false, Land);
            PostGuard("Terrace", guards, joinManager, new[] { (slagtoad, -26f, -14f, 150f), (cinderfin, -21f, -13.4f, 180f) },
                new[] { (cinderfin, -28f, -17.6f, 110f) }, false, Land);
            PostGuard("Landing", guards, joinManager, new[] { (cinderfin, 20.6f, 28.8f, 200f), (hookhand, 17f, 27.4f, 190f) },
                new[] { (slagtoad, 24.4f, 24f, 250f) }, false, Land);
            CliffEdgeBuilder.Open(land, "LS_Rail", new[] { "LS_Cliff", "LS_Stone" }, new[]
            {
                // The gate, the way onto the bridgehead, and the great bridge.
                Rect.MinMaxRect(-38f, -120f, -28f, -104f), Rect.MinMaxRect(-5f, 93.6f, 5f, 97.6f), Rect.MinMaxRect(-6f, 126.8f, 6f, 154f),
            }, joinManager, ArenaSceneBuilder.LoadOrCreateAsset<HighmarchConfig>("Assets/Echo/Config/Highmarch.asset"), guards.GetComponentsInChildren<GuardPost>(), Folder);

            HangingBridge first = BuildHangingBridge("Hanging Bridge", places.bridge, joinManager);
            Vector3 pin = At(places.pins[0].at);
            var hangs = new SerializedObject(first);
            hangs.FindProperty("_pin").objectReferenceValue = CablewrightBuilder.Pin("Loose Pin", first.transform, pin + Vector3.up * 0.88f);
            hangs.FindProperty("_pinAt").vector3Value = pin;
            hangs.ApplyModifiedPropertiesWithoutUndo();

            Transform spring = TideLockSceneBuilder.BuildSpring(Land(-9.8f, 35.4f), TideLockSceneBuilder.Config(), joinManager);
            RunawayWinch winch = BuildWinch(At(places.winch), Array.ConvertAll(places.pins, one => At(one.at)).Skip(1).ToArray(), spring.GetComponent<EchoSpring>(), joinManager);
            HangingBridge second = BuildHangingBridge("Wound Bridge", places.cleft, joinManager);
            hangs = new SerializedObject(second);
            hangs.FindProperty("_winch").objectReferenceValue = winch;
            hangs.ApplyModifiedPropertiesWithoutUndo();
            GameObject bridge = Child("Great Bridge", null, Bridgehead);
            ClockhornRamBuilder.Part("LS_Span", bridge.transform, Folder);
            bridge.transform.GetChild(0).localPosition = -Bridgehead;

            Transform court = new GameObject("Bridgehead Court").transform;
            GameObject back = SaltcoastUpperBuilder.Barrier("Way Back", court, new Vector3(0f, Middle.y, 96.4f), 7.2f, 0f, MistGateBuilder.Snow, low: true);
            GameObject on = SaltcoastUpperBuilder.Barrier("Way On", court, new Vector3(0f, Middle.y, 128.2f), 6.6f, 0f, MistGateBuilder.Snow);
            CablewrightBuilder.Build(court, Middle, Radius, joinManager, hud, words, bridge.transform, places.cable, back, on, "Bridgehead Overlook");
            WayOut(joinManager, hud);

            hud.AddComponent<SceneFadeIn>();
            AtmosphereBuilder.ApplySpan();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1500f;
            var haze = new SerializedObject(camera.GetComponent<CameraHaze>());
            haze.FindProperty("_ground").floatValue = -4f;
            haze.ApplyModifiedPropertiesWithoutUndo();
            var mist = new SerializedObject(new GameObject("Gorge Mist").AddComponent<GorgeMist>());
            mist.FindProperty("_top").floatValue = -10f;
            mist.FindProperty("_depth").floatValue = 9f;
            mist.FindProperty("_color").colorValue = new Color(0.63f, 0.79f, 0.8f); // Fenlight's wet air, out of the deep
            mist.ApplyModifiedPropertiesWithoutUndo();
            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene, bridge.transform, court, first.transform, second.transform, winch.transform, spring);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] The Last Span written to {ScenePath}");
        }

        /// <summary>
        /// Out over the great bridge the Cablewright kept. They come in at the gate in the south-west, whose unseen walls stay shut
        /// (<see cref="CliffEdgeBuilder"/>), and rest at the last shelf before the bridgehead; whoever goes over an edge is put back.
        /// </summary>
        static void WayOut(PlayerJoinManager joinManager, GameObject hud)
        {
            JourneyBuilder.WayPastAGuard(Echo.Menus.SceneNames.LastSpan, Object.FindAnyObjectByType<BossGround>(), joinManager, hud,
                Rect.MinMaxRect(-3.4f, 137f, 3.4f, 153f), new Vector3(0f, Middle.y, 141f), new Vector2(0f, 0.55f));
        }

        /// <summary>The drum in the wind, and the two pins that can catch its lines; for three and four players two more, a quarter turn from those.</summary>
        static RunawayWinch BuildWinch(Vector3 place, Vector3[] pinsAt, EchoSpring spring, PlayerJoinManager joinManager)
        {
            pinsAt = pinsAt.Concat(pinsAt.Select(at => place + Quaternion.Euler(0f, 90f, 0f) * (at - place))).ToArray();
            GameObject root = Child("Runaway Winch", null, place);
            Transform drum = Child("Drum", root.transform, place).transform;
            ClockhornRamBuilder.Part("LS_Drum", drum, Folder);
            var solid = Child("Drum Solid", root.transform, place).AddComponent<CapsuleCollider>();
            solid.radius = 0.95f;
            solid.height = 5f;
            solid.center = Vector3.up * 2.2f;
            var pins = new List<Object>();
            foreach (Vector3 at in pinsAt)
            {
                WrightPinBody pin = CablewrightBuilder.Pin("Yard Pin", root.transform, at + Vector3.up * 1.2f);
                // A long one: nailed fast it still stands over the height of the line, and catches it.
                var body = new SerializedObject(pin);
                body.FindProperty("_eye").vector2Value = new Vector2(1.2f, 0.55f);
                body.ApplyModifiedPropertiesWithoutUndo();
                pins.Add(pin);
            }

            var winch = root.AddComponent<RunawayWinch>();
            var serialized = new SerializedObject(winch);
            serialized.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<LastSpanConfig>("Assets/Echo/Config/LastSpan.asset");
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_drum").objectReferenceValue = drum;
            Fill(serialized.FindProperty("_pins"), pins);
            Fill(serialized.FindProperty("_pinsAt"), pinsAt.Length, (item, i) => item.vector3Value = pinsAt[i]);
            serialized.FindProperty("_spring").objectReferenceValue = spring;
            serialized.FindProperty("_cableMaterial").objectReferenceValue = CablewrightBuilder.Cable();
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return winch;
        }

        /// <summary>A rope bridge: planks one can stand on once it is up. What hauls it up is put on by the caller.</summary>
        static HangingBridge BuildHangingBridge(string name, BridgePlace place, PlayerJoinManager joinManager)
        {
            Vector3 near = At(place.near), far = At(place.far), post = At(place.post);
            GameObject root = Child(name, null, near);
            var planks = new List<Object>();
            for (int i = 0; i < Planks; i++)
            {
                GameObject plank = Child("Plank", root.transform, Vector3.Lerp(near, far, (i + 0.5f) / Planks));
                ClockhornRamBuilder.Part("LS_Plank", plank.transform, Folder);
                var floor = plank.AddComponent<BoxCollider>();
                floor.center = new Vector3(0f, -0.1f, 0f);
                floor.size = new Vector3(2.4f, 0.2f, 0.5f);
                planks.Add(plank.transform);
            }

            float east = 2f * near.x - post.x, beyond = far.z + (near.z - post.z);
            Vector3[] posts = { post, new Vector3(east, post.y, post.z), new Vector3(post.x, far.y + post.y - near.y, beyond), new Vector3(east, far.y + post.y - near.y, beyond) };
            var bridge = root.AddComponent<HangingBridge>();
            var serialized = new SerializedObject(bridge);
            serialized.FindProperty("_config").objectReferenceValue = CablewrightBuilder.Config();
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_near").vector3Value = near;
            serialized.FindProperty("_far").vector3Value = far;
            Fill(serialized.FindProperty("_posts"), posts.Length, (item, i) => item.vector3Value = posts[i]);
            Fill(serialized.FindProperty("_planks"), planks);
            serialized.FindProperty("_cableMaterial").objectReferenceValue = CablewrightBuilder.Cable();
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return bridge;
        }

        static void OptimizeScene(Scene scene, params Transform[] moving)
        {
            Transform[] roots = Array.ConvertAll(scene.GetRootGameObjects(), go => go.transform);
            ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            ScenePerfOptimizer.EnableGpuInstancing(roots, new[] { $"{Folder}/" });
            ScenePerfOptimizer.DeduplicateIdenticalMaterials(roots);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            foreach (Transform one in moving)
            {
                dynamicRoots.UnionWith(one.GetComponentsInChildren<Transform>(true));
            }

            ScenePerfOptimizer.ClearBatchingStatic(dynamicRoots);
            foreach (Transform root in roots)
            {
                ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots);
            }

            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["LS_painted"] = MillToSaltcoastBuilder.PaintedMaterial("LS_painted", outlined: true, Folder),
                ["LS_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("LS_leafy", outlined: false, Folder),
                ["LS_far"] = MillToSaltcoastBuilder.PaintedMaterial("LS_far", outlined: false, Folder),
                ["LS_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("LS_cloud", outlined: false, Folder),
                ["LS_sky"] = Unshaded("LS_sky", Color.white, Folder),
                ["LS_light"] = Unshaded("LS_light", new Color(2.1f, 1.15f, 0.62f), Folder),
            };
            Material ground = MillToSaltcoastBuilder.PaintedMaterial("LS_ground", outlined: false, Folder);
            materials["LS_unseen"] = ground;
            materials["LS_light"].SetFloat("_Gloom", 0f);
            materials["LS_sky"].SetFloat("_Gloom", 0f);
            foreach (Material stone in new[] { materials["LS_painted"], materials["LS_leafy"], materials["LS_far"], ground })
            {
                // Late sun: what lies in the shade turns violet.
                stone.SetFloat("_ShadowTint", 0.68f);
                stone.SetColor("_ShadowHue", new Color(0.92f, 0.82f, 1.14f));
            }

            Material cloud = materials["LS_cloud"];
            cloud.SetFloat("_ShadowTint", 0.92f);
            cloud.SetColor("_ShadowHue", new Color(0.96f, 0.9f, 1.06f));
            cloud.SetFloat("_Threshold", 0.12f);
            cloud.SetFloat("_Haze", 0.35f);
            materials["LS_far"].SetFloat("_Haze", 0f);
            materials["LS_sky"].SetFloat("_Haze", 0f);
            foreach (string module in Modules.Concat(Parts))
            {
                var own = new Dictionary<string, Material>(materials);
                if (module == "LS_Land" || module == "LS_Cliff")
                {
                    own["LS_painted"] = ground; // its shade is painted on
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }
        }
    }
}
