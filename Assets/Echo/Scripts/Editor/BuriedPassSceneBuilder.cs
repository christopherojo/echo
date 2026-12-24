using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Awakening;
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
    /// Generates the Buried Pass (docs/design/levels/buried-pass.md): behind Highmarch's keep, over a hollow full of Ramkins, up
    /// a road where only a wagon gives shelter from the gale, and into the Clockhorn Ram's court. The land is
    /// Art/Blender/Claude/BuriedPassLand, at Unity's own coordinates; its places.json says where the moving parts go.
    /// Run with -executeMethod Echo.Editor.BuriedPassSceneBuilder.Build.
    /// </summary>
    public static class BuriedPassSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/BuriedPass.unity";
        const string Source = "Art/Blender/Claude/BuriedPassLand/FBX";
        const string P0FixSource = "Art/Blender/Antigravity/p0_fixes/FBX";
        const string Folder = "Assets/Echo/Art/Environments/BuriedPassLand";
        const string LandName = "Buried Pass Land";

        static readonly string[] Modules = { "BP_Land", "BP_Cliff", "BP_Stone", "BP_Plants", "BP_Light", "BP_Far", "BP_Sky", "BP_Cloud", "BP_Glow", "BP_Rail" };
        static readonly string[] BackdropShadowExclusions =
        {
            "BP_Land", "BP_Cliff", "BP_Plants", "BP_Light", "BP_Far",
            "BP_Sky", "BP_Cloud", "BP_Glow", "BP_BannerCleanCloth",
        };
        static readonly string[] InstancedFolders = { "Assets/Echo/Art/Environments/BuriedPassLand/" };
        static readonly string[] P0Fixes = { "BP_KeepFoundation", "BP_BannerCleanStone", "BP_BannerCleanCloth" };
        static readonly string[] Parts = { "BP_Wagon", "BP_Wall", "BP_Rubble", "BP_Lump", "BP_Bars" };

        public static readonly Vector3 SpawnPosition = new Vector3(-4.2f, 0.05f, 2f);

        /// <summary>The wagon's way ends here (x): before the road opens out into the lee.</summary>
        const float WagonStops = 19.4f;

        [Serializable]
        sealed class Places
        {
            public SolidPlace[] solids;
            public ClockhornRamBuilder.WallPlace[] walls;
            public Point[] gale;
        }

        [Serializable]
        sealed class Point
        {
            public float[] at;
        }

        static Vector3 Land(float x, float z) => OnLand(x, z, LandName);

        [MenuItem("Echo/Build Buried Pass")]
        public static void Build()
        {
            Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            var places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, Modules, "BP_Land", "BP_Rail", new[] { "BP_Sky", "BP_Cloud", "BP_Far", "BP_Light", "BP_Glow" }, places.solids, Folder);
            ApplyP0VisualFixes(land);
            Physics.SyncTransforms();

            View("Door", joinManager, SpawnPosition, 0.5f, 22f, 0.6f, "BuriedPass");
            View("Windbreak", joinManager, Land(7f, 49.4f), 2f, 22f, 0.58f, "BuriedPass");
            View("Causeway", joinManager, Land(30.8f, 112f), 3f, 21f, 0.56f, "BuriedPass");
            int order = 0;
            foreach ((string name, float x, float z) in new[] { ("Door", -3f, 2f), ("Windbreak", 8f, 49f), ("Lee", 27.4f, 99.4f), ("Causeway", 31f, 112f) })
            {
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, $"{name} Checkpoint", Land(x, z), ++order);
            }

            WarFrontSceneBuilder.CreateExit(null, joinManager, hud, Rect.MinMaxRect(-2.6f, 166.8f, 2.6f, 174.0f), Echo.Menus.SceneNames.Ashforge, null,
                travel: WarFrontSceneBuilder.TravelConfig("Assets/Echo/Config/AshforgeTravel.asset", "Ashforge/", "Ashforge"));

            Caption words = WarFrontSceneBuilder.CreateCaption(hud.transform, "Pass Message", 1f, -225f);
            Transform guards = new GameObject("Buried Pass Guards").transform;
            GuardPost[] called = PostGuards(guards, joinManager);
            BuildGale(places, joinManager, words, called);
            ClockhornRamBuilder.Build(joinManager, hud, words, places.walls, Folder, Land);
            BuildDarkTunnel(guards.parent, "Ashforge Cave Tunnel", new Vector3(0f, 16f, 167.2f), width: 4.8f, height: 5.4f, length: 9.0f,
                AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/BP_ground.mat"), $"{Folder}/BP_ExitTunnel.asset");
            GoldenHareBuilder.PlaceForScene(Echo.Menus.SceneNames.BuriedPass, joinManager);

            hud.AddComponent<SceneFadeIn>();
            AtmosphereBuilder.ApplyPass();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1500f;
            var haze = new SerializedObject(camera.GetComponent<CameraHaze>());
            haze.FindProperty("_ground").floatValue = -4f;
            haze.ApplyModifiedPropertiesWithoutUndo();
            var mist = new SerializedObject(new GameObject("Gorge Mist").AddComponent<GorgeMist>());
            mist.FindProperty("_top").floatValue = -6f;
            mist.FindProperty("_depth").floatValue = 7f;
            mist.ApplyModifiedPropertiesWithoutUndo();
            RisingSnow(camera.transform);
            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] The Buried Pass written to {ScenePath}");
        }

        static void OptimizeScene(Scene scene)
        {
            Transform[] roots = System.Array.ConvertAll(scene.GetRootGameObjects(), go => go.transform);
            int shadowsOff = ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            int instanced = ScenePerfOptimizer.EnableGpuInstancing(roots, InstancedFolders);
            int deduped = ScenePerfOptimizer.DeduplicateIdenticalMaterials(roots);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            int cleared = ScenePerfOptimizer.ClearBatchingStatic(dynamicRoots);
            int batched = 0;
            foreach (Transform root in roots)
            {
                batched += ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots);
            }

            Debug.Log($"[EchoPerf] BuriedPass optimized: shadowsOff={shadowsOff}, instancedMats={instanced}, dedupedMatSlots={deduped}, staticCleared={cleared}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["BP_painted"] = MillToSaltcoastBuilder.PaintedMaterial("BP_painted", outlined: true, Folder),
                ["BP_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("BP_leafy", outlined: false, Folder),
                ["BP_far"] = MillToSaltcoastBuilder.PaintedMaterial("BP_far", outlined: false, Folder),
                ["BP_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("BP_cloud", outlined: false, Folder),
                ["BP_sky"] = Unshaded("BP_sky", Color.white, Folder),
                ["BP_light"] = Unshaded("BP_light", new Color(2.1f, 1.15f, 0.62f), Folder),
                ["BP_glow"] = Unshaded("BP_glow", new Color(1.7f, 1.35f, 2.2f), Folder),
            };
            Material ground = MillToSaltcoastBuilder.PaintedMaterial("BP_ground", outlined: false, Folder);
            materials["BP_unseen"] = ground;
            foreach (string name in new[] { "BP_glow", "BP_light", "BP_sky" })
            {
                materials[name].SetFloat("_Gloom", 0f);
            }

            foreach (Material snowy in new[] { materials["BP_painted"], materials["BP_leafy"], materials["BP_far"], ground })
            {
                // In the evening the shade on snow is violet.
                snowy.SetFloat("_ShadowTint", 0.7f);
                snowy.SetColor("_ShadowHue", new Color(0.84f, 0.84f, 1.2f));
            }

            Material cloud = materials["BP_cloud"];
            cloud.SetFloat("_ShadowTint", 0.92f);
            cloud.SetColor("_ShadowHue", new Color(0.93f, 0.9f, 1.1f));
            cloud.SetFloat("_Threshold", 0.12f);
            foreach (string name in new[] { "BP_far", "BP_sky" })
            {
                materials[name].SetFloat("_Haze", 0f);
            }

            cloud.SetFloat("_Haze", 0.35f);
            foreach (string module in Modules.Concat(Parts))
            {
                var own = new Dictionary<string, Material>(materials);
                if (module == "BP_Land" || module == "BP_Cliff" || module == "BP_Lump")
                {
                    own["BP_painted"] = ground; // its shade is painted on
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }

            foreach (string fix in P0Fixes)
            {
                string src = $"{P0FixSource}/{fix}.fbx";
                string dst = $"{Folder}/{fix}.fbx";
                if (File.Exists(src) || File.Exists(dst))
                {
                    MillToSaltcoastBuilder.ImportModel(src, dst, materials);
                }
            }
        }

        /// <summary>
        /// Places P0 visual fixes (zero collider, checkpoint, wagon, or RamArena changes):
        /// BP_KeepFoundation grounds the west keep wall and south tower deep into the snow slope, and BP_BannerClean
        /// stands clear of the parapet/lanterns (the colliding banner at (-4.6, -3.6) and hard rock/snow checkerboard
        /// were fixed directly in Art/Blender/Claude/BuriedPassLand/build.py).
        /// </summary>
        static void ApplyP0VisualFixes(Transform land)
        {
            foreach (string fix in P0Fixes)
            {
                GameObject placed = MillToSaltcoastBuilder.Place(fix, land, Vector3.zero, 0f, Folder);
                if (placed == null)
                {
                    continue;
                }

                bool isCloth = fix == "BP_BannerCleanCloth";
                foreach (Renderer r in placed.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = isCloth ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                    r.gameObject.isStatic = true;
                }
            }
        }

        // ---- The gale road -----------------------------------------------------------------------------------------

        static void BuildGale(Places places, PlayerJoinManager joinManager, Caption words, GuardPost[] called)
        {
            Vector3[] road = places.gale.Select(point => At(point.at)).TakeWhile(at => at.x < WagonStops || at.z < 90f).ToArray();
            GameObject root = Child("Gale Road", null, Vector3.zero);
            GameObject wagon = Child("Wagon", root.transform, road[0]);
            ClockhornRamBuilder.Part("BP_Wagon", wagon.transform, Folder);
            var solid = wagon.AddComponent<BoxCollider>();
            solid.center = new Vector3(-0.16f, 1.6f, 0f);
            solid.size = new Vector3(2.8f, 3.2f, 3.8f);
            wagon.AddComponent<Rigidbody>().isKinematic = true;

            // Snow across the whole road, just beyond where the wagon stops.
            Vector3 last = road[road.Length - 1], way = last - road[road.Length - 2];
            GameObject block = Child("Snow Block", root.transform, last + way.normalized * 0.9f, Quaternion.LookRotation(new Vector3(way.x, 0f, way.z)));
            var wall = block.AddComponent<BoxCollider>();
            wall.center = Vector3.up * 2.1f;
            wall.size = new Vector3(11f, 4.2f, 3.0f);
            for (int i = 0; i < 9; i++)
            {
                GameObject lump = Child("Lump", block.transform, block.transform.TransformPoint(new Vector3((i - 4) * 1.15f, -0.25f, 0.35f * Mathf.Sin(i * 2.4f))), Quaternion.Euler(0f, i * 67f, 0f));
                ClockhornRamBuilder.Part("BP_Lump", lump.transform, Folder);
                lump.transform.localScale = Vector3.one * (1.25f + 0.3f * Mathf.Sin(i * 1.9f));
            }

            var serialized = new SerializedObject(root.AddComponent<GaleWagon>());
            serialized.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<GaleConfig>("Assets/Echo/Config/Gale.asset");
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            Fill(serialized.FindProperty("_road"), road.Length, (point, i) => point.vector3Value = road[i]);
            serialized.FindProperty("_wagon").objectReferenceValue = wagon.transform;
            Fill(serialized.FindProperty("_guards"), called);
            serialized.FindProperty("_block").objectReferenceValue = block;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_streaks").objectReferenceValue = Streaks(root.transform);
            serialized.FindProperty("_message").objectReferenceValue = words;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The wind drawn as long thin strokes; the wagon throws them.</summary>
        static ParticleSystem Streaks(Transform parent)
        {
            ParticleSystem streaks = Flakes("Gale Streaks", parent, 0f, 0.05f, 0f, 0f);
            streaks.transform.localPosition = Vector3.zero;
            ParticleSystem.MainModule main = streaks.main;
            main.loop = false;
            main.prewarm = false;
            ParticleSystem.EmissionModule emission = streaks.emission;
            emission.enabled = false;
            ParticleSystem.VelocityOverLifetimeModule fall = streaks.velocityOverLifetime;
            fall.enabled = false;
            ParticleSystem.NoiseModule drift = streaks.noise;
            drift.enabled = false;
            var renderer = streaks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1f;
            renderer.velocityScale = 0.11f;
            renderer.maxParticleSize = 0.6f;
            Material streak = MillToSaltcoastBuilder.ModelMaterial("BP_streak", "Universal Render Pipeline/Particles/Unlit", Folder);
            streak.CopyPropertiesFromMaterial(renderer.sharedMaterial);
            streak.SetColor("_BaseColor", new Color(1.25f, 1.25f, 1.25f, 0.85f));
            streak.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            renderer.sharedMaterial = streak;
            return streaks;
        }

        // ---- Who is in the way -------------------------------------------------------------------------------------

        /// <summary>First those who are always there, then those who join them while two play. Returns the posts the wagon calls.</summary>
        static GuardPost[] PostGuards(Transform guards, PlayerJoinManager joinManager)
        {
            (Enemy r, Enemy w, Enemy b) = HighmarchFoeBuilder.Load();
            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo, bool called = false) =>
                PostGuard(name, guards, joinManager, always, forTwo, called, Land, called ? ArenaSceneBuilder.DebrisMaterial() : null);

            // The hollow: Ramkins, and stones to stand behind.
            Post("Hollow", new[] { (r, 33.6f, 37.4f, 190f), (r, 36.4f, 35.6f, 200f), (w, 29f, 37.2f, 180f), (b, 41f, 30.6f, 250f) },
                new[] { (r, 24.4f, 29.4f, 130f), (r, 40.4f, 22.6f, 280f), (w, 34.6f, 33.4f, 210f), (b, 40.2f, 35f, 230f), (r, 30.6f, 38.6f, 190f) });
            Post("Shoulder", new[] { (w, 17.6f, 45.6f, 110f), (b, 12.8f, 48f, 110f) }, new[] { (w, 20.6f, 44.4f, 120f), (r, 14.8f, 46.8f, 110f) });
            return new[]
            {
                Post("First Gale", new[] { (r, -1.4f, 71f, 180f), (r, -3f, 73f, 175f) }, new[] { (w, 0.6f, 72.4f, 180f), (b, -1f, 76f, 180f), (r, 3.2f, 57f, 330f) }, called: true),
                Post("Second Gale", new[] { (w, 1.6f, 85.4f, 200f), (b, 4.4f, 88.4f, 210f), (r, 0f, 84f, 190f) }, new[] { (w, 3.4f, 84.6f, 210f), (r, -2f, 67f, 0f), (b, 6f, 87f, 220f) }, called: true),
                Post("Third Gale", new[] { (r, 14f, 95.6f, 250f), (r, 15f, 93.6f, 260f) }, new[] { (w, 12.6f, 93.6f, 240f), (w, 13f, 95.4f, 240f), (b, 16.6f, 95.4f, 250f), (r, 2.4f, 84f, 40f) }, called: true),
                // They wait beyond the snow until the wagon goes through it, or they would strike across it.
                Post("Lee", new[] { (w, 25.6f, 98.4f, 250f), (r, 26.6f, 95f, 270f), (b, 30.6f, 100.4f, 240f) }, new[] { (w, 28.6f, 96.6f, 260f), (r, 26.8f, 102f, 240f), (b, 31.2f, 97f, 260f), (w, 29.4f, 98.8f, 250f) }, called: true),
            };
        }

        /// <summary>Thin snow that floats upward and goes where the camera goes.</summary>
        static void RisingSnow(Transform camera)
        {
            ParticleSystem.MinMaxCurve Between(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
            Flakes("Rising Snow", camera, 90f, Between(0.05f, 0.12f), Between(-0.4f, 0.4f), Between(0.35f, 1.1f));
        }
    }
}
