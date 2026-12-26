using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Awakening;
using Echo.Bosses;
using Echo.CameraRig;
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
    /// Generates the Last Span (docs/gameplay/guard-boss/DESIGN.md): down the wall of a gorge, over a rope bridge one has to haul up
    /// first, and onto the round bridgehead that the Cablewright keeps. A place of its own, not yet part of the journey. The land is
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
        static readonly string[] Parts = { "LS_Span", "LS_Plank" };
        static readonly string[] BackdropShadowExclusions = { "LS_Land", "LS_Cliff", "LS_Plants", "LS_Light", "LS_Far", "LS_Sky", "LS_Cloud" };

        // From Art/Blender/Claude/LastSpanLand/land.py.
        internal static readonly Vector3 SpawnPosition = new Vector3(-19.4f, 9.05f, 2f);
        static readonly Vector3 Middle = new Vector3(0f, 10.5f, 112f), Bridgehead = new Vector3(0f, 10.5f, 132f);
        const float Radius = 16f;

        [Serializable]
        sealed class Places
        {
            public SolidPlace[] solids;
            public BridgePlace bridge;
            public CablewrightBuilder.CablePlace cable;
        }

        [Serializable]
        sealed class BridgePlace
        {
            public float[] near, far, pin, post;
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
            View("Cleft", joinManager, Land(0f, 42f), 24f, 21f, 0.5f, "LastSpan");
            View("Bridgehead", joinManager, Land(0.4f, 90f), 9f, 23f, 0.56f, "LastSpan");
            int order = 0;
            foreach ((string name, float x, float z) in new[] { ("Shelf", 2.4f, 39.6f), ("Bridgehead", 1f, 86f) })
            {
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, $"{name} Checkpoint", Land(x, z), ++order);
            }

            // Out over the great bridge, and back to the title: where the journey would lead from here is not decided.
            StageExit exit = WarFrontSceneBuilder.CreateExit(null, joinManager, hud, Rect.MinMaxRect(-3.4f, 137f, 3.4f, 153f), "", null);
            CaveWay.WalkOn(exit);

            Caption words = WarFrontSceneBuilder.CreateCaption(hud.transform, "Span Message", 1f, -225f);
            Transform guards = new GameObject("Last Span Guards").transform;
            (Enemy cinderfin, Enemy hookhand, Enemy _) = AshforgeFoeBuilder.Load();
            PostGuard("Landing", guards, joinManager, new[] { (cinderfin, 20.6f, 28.8f, 200f), (hookhand, 17f, 27.4f, 190f) },
                new[] { (cinderfin, 24.4f, 24f, 250f), (hookhand, 14.2f, 31.6f, 130f) }, false, Land);
            CliffEdgeBuilder.Open(land, "LS_Rail", new[] { "LS_Cliff", "LS_Stone" }, new[]
            {
                // The gate, the way onto the bridgehead, and the great bridge.
                Rect.MinMaxRect(-27f, -6f, -18f, 10f), Rect.MinMaxRect(-5f, 93.6f, 5f, 97.6f), Rect.MinMaxRect(-6f, 126.8f, 6f, 154f),
            }, joinManager, ArenaSceneBuilder.LoadOrCreateAsset<HighmarchConfig>("Assets/Echo/Config/Highmarch.asset"), guards.GetComponentsInChildren<GuardPost>(), Folder);

            BuildHangingBridge(places.bridge, joinManager);
            GameObject bridge = Child("Great Bridge", null, Bridgehead);
            ClockhornRamBuilder.Part("LS_Span", bridge.transform, Folder);
            bridge.transform.GetChild(0).localPosition = -Bridgehead;

            Transform court = new GameObject("Bridgehead Court").transform;
            GameObject back = SaltcoastUpperBuilder.Barrier("Way Back", court, new Vector3(0f, Middle.y, 96.4f), 7.2f, 0f, MistGateBuilder.Snow, low: true);
            GameObject on = SaltcoastUpperBuilder.Barrier("Way On", court, new Vector3(0f, Middle.y, 128.2f), 6.6f, 0f, MistGateBuilder.Snow);
            CablewrightBuilder.Build(court, Middle, Radius, joinManager, hud, words, bridge.transform, places.cable, back, on, "Bridgehead Overlook");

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
            OptimizeScene(scene, bridge.transform, court, Object.FindAnyObjectByType<HangingBridge>().transform);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] The Last Span written to {ScenePath}");
        }

        /// <summary>The rope bridge in the cleft: planks one can stand on once it is up, and the pin its cable runs to.</summary>
        static void BuildHangingBridge(BridgePlace place, PlayerJoinManager joinManager)
        {
            Vector3 near = At(place.near), far = At(place.far), post = At(place.post);
            GameObject root = Child("Hanging Bridge", null, near);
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

            float east = -post.x, beyond = far.z + (near.z - post.z);
            Vector3[] posts = { post, new Vector3(east, post.y, post.z), new Vector3(post.x, far.y + post.y - near.y, beyond), new Vector3(east, far.y + post.y - near.y, beyond) };
            var serialized = new SerializedObject(root.AddComponent<HangingBridge>());
            serialized.FindProperty("_config").objectReferenceValue = CablewrightBuilder.Config();
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_pin").objectReferenceValue = CablewrightBuilder.Pin("Loose Pin", root.transform, At(place.pin) + Vector3.up * 0.88f);
            serialized.FindProperty("_pinAt").vector3Value = At(place.pin);
            serialized.FindProperty("_near").vector3Value = near;
            serialized.FindProperty("_far").vector3Value = far;
            Fill(serialized.FindProperty("_posts"), posts.Length, (item, i) => item.vector3Value = posts[i]);
            Fill(serialized.FindProperty("_planks"), planks);
            serialized.FindProperty("_cableMaterial").objectReferenceValue = CablewrightBuilder.Cable();
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
