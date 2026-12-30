using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Awakening;
using Echo.Bosses;
using Echo.CameraRig;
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
    /// Generates the Muster Ground (docs/gameplay/guard-boss-drum/DESIGN.md): the round ground under a pass of Highmarch where the
    /// Drum Captain still calls her company. A stage that is only its guard, between Highmarch's road and the buried pass.
    /// The land is Art/Blender/Claude/MusterGroundLand, at Unity's own coordinates.
    /// Run with -executeMethod Echo.Editor.MusterGroundSceneBuilder.Build.
    /// </summary>
    public static class MusterGroundSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/MusterGround.unity";
        const string Source = "Art/Blender/Claude/MusterGroundLand/FBX";
        const string Folder = "Assets/Echo/Art/Environments/MusterGroundLand";

        /// <summary>With a boss in its name no crates are strewn over it (StageBreakableCratePlacer).</summary>
        const string LandName = "Muster Ground Boss Land";

        static readonly string[] Modules = { "MG_Land", "MG_Cliff", "MG_Stone", "MG_Plants", "MG_Cloth", "MG_Far", "MG_Sky", "MG_Cloud", "MG_Rail" };
        static readonly string[] BackdropShadowExclusions = { "MG_Land", "MG_Cliff", "MG_Plants", "MG_Far", "MG_Sky", "MG_Cloud" };

        // From Art/Blender/Claude/MusterGroundLand/land.py.
        internal static readonly Vector3 SpawnPosition = new Vector3(0f, -2.6f, -25f);
        static readonly Vector3 Middle = Vector3.zero, Post = new Vector3(0f, 0f, 9.6f);
        const float Radius = 15.5f;

        static Vector3 Land(float x, float z) => OnLand(x, z, LandName);

        [MenuItem("Echo/Build Muster Ground")]
        public static void Build()
        {
            Import();
            DrumCaptainBuilder.Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, Modules, "MG_Land", "MG_Rail", new[] { "MG_Sky", "MG_Cloud", "MG_Far" }, new SolidPlace[0], Folder);
            Physics.SyncTransforms();
            MeshFilter banners = land.Find("MG_Cloth").GetComponentInChildren<MeshFilter>();
            var cloth = banners.gameObject.AddComponent<BeatCloth>();
            var moves = new SerializedObject(cloth);
            moves.FindProperty("_filter").objectReferenceValue = banners;
            moves.ApplyModifiedPropertiesWithoutUndo();

            View("Gate", joinManager, SpawnPosition, 14f, 22f, 0.5f, "MusterGround");
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Muster Ground Checkpoint", Land(0f, -23f), 1);

            Caption words = WarFrontSceneBuilder.CreateCaption(hud.transform, "Muster Ground Message", 1f, -225f);
            Transform court = new GameObject("Muster Ground Court").transform;
            GameObject back = SaltcoastUpperBuilder.Barrier("Way Back", court, Land(0f, -15.6f), 6.4f, 0f, MistGateBuilder.Snow, low: true);
            GameObject on = SaltcoastUpperBuilder.Barrier("Way On", court, Land(0f, 17.4f), 7f, 0f, MistGateBuilder.Snow);
            DrumCaptainBuilder.Build(court, Middle, Radius, Post, cloth, joinManager, hud, words, back, on, "Gate Overlook");
            WayOut(joinManager, hud);

            hud.AddComponent<SceneFadeIn>();
            AtmosphereBuilder.ApplyPeaks();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1400f;
            var haze = new SerializedObject(camera.GetComponent<CameraHaze>());
            haze.FindProperty("_ground").floatValue = -5f;
            haze.ApplyModifiedPropertiesWithoutUndo();
            var mist = new SerializedObject(new GameObject("Gorge Mist").AddComponent<GorgeMist>());
            mist.FindProperty("_top").floatValue = -11f;
            mist.FindProperty("_depth").floatValue = 9f;
            mist.ApplyModifiedPropertiesWithoutUndo();
            Flakes("Snowfall", camera.transform, 110f, new ParticleSystem.MinMaxCurve(0.05f, 0.13f), new ParticleSystem.MinMaxCurve(-1.1f, -0.4f), new ParticleSystem.MinMaxCurve(-1.5f, -0.9f));
            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene, court, banners.transform);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] The Muster Ground written to {ScenePath}");
        }

        /// <summary>
        /// On through the pass her company marched into. They come up the ramp in the south, where the first fire burns; the land's
        /// unseen rail runs round all of it, ramp and pass too, so there is no other way off it.
        /// </summary>
        static void WayOut(PlayerJoinManager joinManager, GameObject hud)
        {
            JourneyBuilder.WayPastAGuard(Echo.Menus.SceneNames.MusterGround, Object.FindAnyObjectByType<BossGround>(), joinManager, hud,
                Rect.MinMaxRect(-4f, 25f, 4f, 34f), Land(0.4f, 27f), new Vector2(0f, 0.55f));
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
                ["MG_painted"] = MillToSaltcoastBuilder.PaintedMaterial("MG_painted", outlined: true, Folder),
                ["MG_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("MG_leafy", outlined: false, Folder),
                ["MG_far"] = MillToSaltcoastBuilder.PaintedMaterial("MG_far", outlined: false, Folder),
                ["MG_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("MG_cloud", outlined: false, Folder),
                ["MG_sky"] = Unshaded("MG_sky", Color.white, Folder),
                ["MG_ground"] = MillToSaltcoastBuilder.PaintedMaterial("MG_ground", outlined: false, Folder),
            };
            materials["MG_unseen"] = materials["MG_ground"];
            materials["MG_sky"].SetFloat("_Gloom", 0f);
            foreach (string name in new[] { "MG_painted", "MG_leafy", "MG_far", "MG_ground" })
            {
                // As on the road below: snow in the shade is blue, and hardly darker.
                materials[name].SetFloat("_ShadowTint", 0.72f);
                materials[name].SetColor("_ShadowHue", new Color(0.8f, 0.9f, 1.16f));
            }

            Material cloud = materials["MG_cloud"];
            cloud.SetFloat("_ShadowTint", 0.93f);
            cloud.SetColor("_ShadowHue", new Color(0.9f, 0.96f, 1.06f));
            cloud.SetFloat("_Threshold", 0.12f);
            cloud.SetFloat("_Haze", 0.35f);
            materials["MG_far"].SetFloat("_Haze", 0f);
            materials["MG_sky"].SetFloat("_Haze", 0f);
            foreach (string module in Modules)
            {
                var own = new Dictionary<string, Material>(materials);
                if (module == "MG_Cliff")
                {
                    own["MG_painted"] = materials["MG_ground"]; // its shade is painted on
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }

            // The banners are moved point by point.
            var cloth = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/MG_Cloth.fbx");
            cloth.isReadable = true;
            cloth.SaveAndReimport();
        }
    }
}
