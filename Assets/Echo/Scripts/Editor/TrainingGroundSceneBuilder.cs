using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Arena;
using Echo.Awakening;
using Echo.CameraRig;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the training ground (the owner's notes N383 to N390): a spring valley above the opening village with a place for every move
    /// the tutorial teaches, an obstacle course round it and a ring for the foes and bosses one calls. The land is
    /// Art/Blender/Claude/TrainingGroundLand, at Unity's own coordinates; what one practises on is <see cref="TrainingCourseBuilder"/>'s.
    /// The old flat scene (<see cref="TrainingSceneBuilder"/>) is something else and stays.
    /// Run with -executeMethod Echo.Editor.TrainingGroundSceneBuilder.Build.
    /// </summary>
    public static class TrainingGroundSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/TrainingGround.unity";

        /// <summary>With a boss in its name no crates are strewn over it (StageBreakableCratePlacer).</summary>
        public const string LandName = "Training Ground Boss Land";

        /// <summary>Under this <see cref="TrainingCourseBuilder"/> puts what only stands there.</summary>
        const string StandsStill = "Training Course Scenery";

        const string Source = "Art/Blender/Claude/TrainingGroundLand/FBX";
        const string Folder = "Assets/Echo/Art/Environments/TrainingGroundLand";
        const string Stage = "TrainingGround";

        /// <summary>These come in tiles, with a number behind the name.</summary>
        static readonly string[] Tiled = { "TG_Land", "TG_Cliff", "TG_Stone", "TG_Trees", "TG_Plants" };
        static readonly string[] Lit = { "TG_Sky", "TG_Cloud", "TG_Far", "TG_Water", "TG_Falls" };
        static readonly string[] BackdropShadowExclusions = { "TG_Land", "TG_Plants", "TG_Far", "TG_Sky", "TG_Cloud", "TG_Water", "TG_Falls" };

        // From Art/Blender/Claude/TrainingGroundLand/land.py.
        public static readonly Vector3 SpawnPosition = new Vector3(0f, 0.05f, -5f);
        static readonly Vector3 Ring = new Vector3(0f, -1f, -31f);
        const float RingRadius = 14f;

        [Serializable]
        sealed class Places
        {
            public SolidPlace[] solids;
        }

        [MenuItem("Echo/Build Training Valley")]
        public static void Build()
        {
            string[] modules = Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            var places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, modules, "TG_Land", "TG_Rail", Lit, places.solids, Folder);
            Physics.SyncTransforms();

            // Where one starts, the whole valley; on the crag, the ledges above; over the ravine, both its sides.
            Look("Hub", joinManager, SpawnPosition, 15f, 26f, 0.32f, 1.5f, 6f);
            Look("Crag", joinManager, OnLand(35.4f, 28.4f, LandName), 23f, 24f, 0.42f, 5f, 9.5f);
            Look("Ravine", joinManager, new Vector3(20f, 7.1f, 39f), 25f, 27f, 0.42f, 8f, 12f);

            Air();
            hud.AddComponent<SceneFadeIn>();

            // Whatever these two put here may move, so none of it is baked into place but the course's own scenery.
            Transform[] still = Parts(scene, land);
            Transform ring = new GameObject("Training Ring").transform;
            BossGuests guests = BossGuestBuilder.Build(ring, Ring, RingRadius, joinManager, hud);
            FoeList foes = BossGuestBuilder.Foes();
            TrainingCourseBuilder.Build(land, joinManager, hud, guests, foes);

            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene, Parts(scene, land).Except(still).Where(part => part.name != StandsStill).Append(guests.transform).ToArray());

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] The training ground written to {ScenePath}");
        }

        /// <summary>What stands in the scene by itself, and what stands on the land.</summary>
        static Transform[] Parts(Scene scene, Transform land) =>
            scene.GetRootGameObjects().Select(root => root.transform).Concat(land.Cast<Transform>()).ToArray();

        /// <summary>A view as the other stages have it, with a reach of its own. Once made it is only changed by hand.</summary>
        static void Look(string name, PlayerJoinManager joinManager, Vector3 place, float pitch, float distance, float below, float inner, float outer)
        {
            string path = $"Assets/Echo/Config/{Stage}{name}View.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(path) == null;
            View(name, joinManager, place, pitch, distance, below, Stage);
            if (made)
            {
                var config = AssetDatabase.LoadAssetAtPath<OverlookConfig>(path);
                config.Inner = inner;
                config.Outer = outer;
                EditorUtility.SetDirty(config);
            }
        }

        /// <summary>A clear morning in spring: the coast's look with a softer, bluer haze, thin enough to see from one end to the other.</summary>
        static void Air()
        {
            AtmosphereBuilder.ApplyCoast();
            var haze = new Color(0.7f, 0.77f, 0.94f);
            Light sun = AtmosphereBuilder.Sun();
            sun.color = new Color(1f, 0.94f, 0.84f);
            sun.intensity = 1.45f;
            sun.transform.rotation = Quaternion.Euler(46f, 42f, 0f);
            RenderSettings.fogColor = haze;
            RenderSettings.ambientSkyColor = new Color(0.54f, 0.58f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.46f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.33f, 0.32f);
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.backgroundColor = haze;
            camera.farClipPlane = 1500f;
            Set(camera.GetComponent<CameraHaze>(), ("_start", 9f), ("_depth", 74f), ("_ground", -1f));

            ParticleSystem.MinMaxCurve Between(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
            ParticleSystem petals = Flakes("Petals", camera.transform, 14f, Between(0.07f, 0.15f), Between(0.4f, 1.2f), Between(-0.9f, -0.35f));
            var renderer = petals.GetComponent<ParticleSystemRenderer>();
            Material petal = MillToSaltcoastBuilder.ModelMaterial("TG_petal", "Universal Render Pipeline/Particles/Unlit", Folder);
            petal.CopyPropertiesFromMaterial(renderer.sharedMaterial);
            petal.SetColor("_BaseColor", new Color(1.4f, 1.08f, 1.2f));
            petal.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            renderer.sharedMaterial = petal;
            EditorUtility.SetDirty(petal);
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

        // ---- The land ----------------------------------------------------------------------------------------------------

        /// <summary>Brings the land in with its paints and says what it is made of.</summary>
        static string[] Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["TG_painted"] = MillToSaltcoastBuilder.PaintedMaterial("TG_painted", outlined: true, Folder),
                ["TG_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("TG_leafy", outlined: false, Folder),
                ["TG_far"] = MillToSaltcoastBuilder.PaintedMaterial("TG_far", outlined: false, Folder),
                ["TG_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("TG_cloud", outlined: false, Folder),
                ["TG_ground"] = MillToSaltcoastBuilder.PaintedMaterial("TG_ground", outlined: false, Folder),
                ["TG_sky"] = Unshaded("TG_sky", Color.white, Folder),
                ["TG_water"] = Water("TG_water", new Color(0.2f, 0.52f, 0.7f), new Color(0.42f, 0.74f, 0.86f), 1.6f, 0.8f),
                ["TG_falls"] = Water("TG_falls", new Color(0.56f, 0.78f, 0.9f), new Color(0.8f, 0.92f, 0.98f), 5f, 0.9f),
            };
            materials["TG_unseen"] = materials["TG_ground"];
            foreach (string name in new[] { "TG_painted", "TG_leafy", "TG_far", "TG_ground" })
            {
                materials[name].SetFloat("_ShadowTint", 0.7f);
                materials[name].SetColor("_ShadowHue", new Color(0.88f, 0.88f, 1.08f)); // blue shade on a clear morning
            }

            // The pads are pale and the sun is strong: figures have to stand out from them.
            materials["TG_ground"].SetColor("_Albedo", new Color(0.9f, 0.89f, 0.87f));
            materials["TG_far"].SetFloat("_Haze", 0f);
            materials["TG_sky"].SetFloat("_Haze", 0f);
            Material cloud = materials["TG_cloud"];
            cloud.SetFloat("_ShadowTint", 0.93f);
            cloud.SetColor("_ShadowHue", new Color(0.93f, 0.95f, 1.06f));
            cloud.SetFloat("_Threshold", 0.12f);
            cloud.SetFloat("_Haze", 0.35f);
            foreach (Material material in materials.Values)
            {
                EditorUtility.SetDirty(material);
            }

            string[] all = Directory.GetFiles(Source, "TG_*.fbx").Select(Path.GetFileNameWithoutExtension).OrderBy(name => name)
                .Where(name => Lit.Contains(name) || name == "TG_Rail" || name == "TG_Cloth" || Tiled.Any(tile => name.StartsWith(tile + "_"))).ToArray();
            foreach (string module in all)
            {
                var own = new Dictionary<string, Material>(materials);
                if (module.StartsWith("TG_Cliff"))
                {
                    own["TG_painted"] = materials["TG_ground"]; // its shade is painted on
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }

            return all;
        }

        static Material Water(string name, Color deep, Color bright, float speed, float shadowTint)
        {
            Material water = MillToSaltcoastBuilder.ModelMaterial(name, "Echo/Water", Folder);
            water.SetColor("_Deep", deep);
            water.SetColor("_Bright", bright);
            water.SetColor("_Foam", new Color(0.95f, 0.98f, 1f));
            water.SetFloat("_Speed", speed);
            water.SetFloat("_ShadowTint", shadowTint);
            return water;
        }
    }
}
