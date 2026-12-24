using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Echo.Awakening;
using Echo.CameraRig;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Editor
{
    /// <summary>
    /// Generates Awakening, the campaign's first scene (docs/gameplay/opening/AWAKENING.md): the plaza and the road to
    /// the broken arch from the two Blender layouts (Art/Blender/Awakening), invisible collision blockout, the usual
    /// party, shared camera and HUD, and the harmless past guard that runs to the arch.
    /// Run with -executeMethod Echo.Editor.AwakeningSceneBuilder.Build (it also rebuilds the shared prefabs). Existing
    /// config, look and material assets are kept, so tuning and a swapped guide look survive a rebuild.
    /// </summary>
    public static class AwakeningSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Awakening.unity";
        public const string ConfigPath = "Assets/Echo/Config/Awakening.asset";
        public const string GuideLookPath = "Assets/Echo/Config/AwakeningGuideLook.asset";
        public const string Folder = "Assets/Echo/Art/Environments/Awakening";
        public const string LayoutPath = Folder + "/AwakeningLayout.fbx";
        public const string SceneryPath = Folder + "/AwakeningScenery.fbx";
        public const string GuideMaterialPath = Folder + "/Guide/AwakeningGuide.mat";
        public const string GuideControllerPath = Folder + "/Guide/AwakeningGuide.controller";
        const string MaterialsFolder = Folder + "/Materials";

        const string LayoutSource = "Art/Blender/Awakening/AwakeningLayout.fbx";
        const string ScenerySource = "Art/Blender/Awakening/Expansion/Scenery.fbx";
        static readonly string[] PaletteSources =
        {
            "Art/Blender/Awakening/modules.json", "Art/Blender/Awakening/Expansion/modules.json", "Art/Blender/FracturedBridge/modules.json",
            "Art/Blender/ForgottenVillage/modules.json", "Art/Blender/OrchardCrossing/modules.json",
            "Art/Blender/OrchardCrossing/MillRun/modules.json",
        };

        public const string LayoutRootName = "Awakening Layout";
        public const string SceneryRootName = "Awakening Scenery";
        public const string CollisionRootName = "Awakening Collision";

        /// <summary>Player 1's feet: below the tree, left of the seal.</summary>
        public static readonly Vector3 SpawnPosition = new Vector3(-3f, 0.05f, -2f);

        // Spatial contract (AWAKENING.md), Unity metres, +Z toward the arch.
        public static readonly Vector3 PlazaCentre = new Vector3(0f, -0.2f, 0f);
        public static readonly Vector3 PlazaSize = new Vector3(16f, 0.4f, 12f);
        public static readonly Vector3 RoadCentre = new Vector3(0f, -0.2f, 13f);
        public static readonly Vector3 RoadSize = new Vector3(4f, 0.4f, 14f);
        public static readonly Vector3 TreeTrunk = new Vector3(-5.48f, 0f, 0.8f);
        public const float TrunkRadius = 0.8f;
        /// <summary>The first arch's road, as a floor rectangle (x, z). The tutorial street continues from its north end.</summary>
        public static Rect RoadArea => Rect.MinMaxRect(RoadCentre.x - RoadSize.x * 0.5f, RoadCentre.z - RoadSize.z * 0.5f,
            RoadCentre.x + RoadSize.x * 0.5f, RoadCentre.z + RoadSize.z * 0.5f);

        /// <summary>Invisible rails along every edge; taller than any jump.</summary>
        public const float RailHeight = 4f;
        const float RailThickness = 0.5f;

        // Materials that read as memory rather than matter: luminous pale violet-white Echo/Memory glow, no shadows.
        static readonly HashSet<string> MemoryPalette = new HashSet<string> { "ghost", "mist", "faint", "lilac" };
        static readonly HashSet<string> NoOutlinePalette = new HashSet<string> { "grass", "leaf", "leaves", "petal", "petals", "blossom", "ground", "soil", "path", "flagstone", "paving", "earth", "moss" };
        static readonly Color MemoryColor = new Color(0.78f, 0.66f, 1f, 0.28f);

        static readonly (string Name, Vector3 Position, float Yaw)[] PlazaMemories =
        {
            ("Carrier", new Vector3(-3.39f, -1f, 8.81f), 29.2f),
            ("Merchant", new Vector3(6.55f, -1f, 8.41f), 11.5f),
            ("Pipback", new Vector3(-4.05f, 0f, -1.32f), 168.4f),
            ("Bellwing", new Vector3(-3.41f, 2.04f, 0.65f), 30.4f),
        };
        const string PlazaActorsSource = "Art/Blender/Awakening/Expansion/Actors";
        const string PlazaActorsFolder = Folder + "/Actors";
        const string P0FixSource = "Art/Blender/Antigravity/p0_fixes/FBX";
        const string P0FixFolder = "Assets/Echo/Art/Environments/AwakeningLand";

        static readonly string[] BackdropShadowExclusions =
        {
            "FB_Daisies", "FV_Roses", "AX_NetworkFlower", "MC_Plants",
            "AW_Petals", "AW_ApronPlants", "AW_SculptedPlants", "AW_SculptedWater",
            "AW_EarlyDressing_Flags", "AW_EarlyDressing_Backdrop", "AW_EarlyDressing_Plants", "AW_EarlyDressing_Water",
            "FB_ValleyHouse", "AX_Undercroft", "AX_Aqueduct", "AX_Splinters",
            "AW_SculptedGround",
        };

        static readonly string[] InstancedFolders =
        {
            "Assets/Echo/Art/Environments/Awakening/",
            "Assets/Echo/Art/Environments/AwakeningLand/",
            "Assets/Echo/Art/Environments/FracturedBridge/",
            "Assets/Echo/Art/Environments/MillCourt/",
        };

        [MenuItem("Echo/Build Awakening")]
        public static void Build()
        {
            // Import before the scene exists: NewScene unloads unused assets, which would invalidate references.
            UpgradeAllPaletteMaterials();
            ImportLayout(LayoutSource, LayoutPath);
            ImportLayout(ScenerySource, SceneryPath);
            ImportPlazaMemories();
            BuildGuideAssets();
            TutorialStretchBuilder.ImportAssets();
            SculptedEarlyLandBuilder.ImportAwakening();
            ImportApronTrim();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            var config = ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(ConfigPath);
            AwakeningGuideLook look = LoadOrCreateGuideLook();

            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            SharedCameraRig rig = Object.FindAnyObjectByType<SharedCameraRig>();
            AimCampaignCamera(rig, config, config.OpeningFocus);

            GameObject layout = PlaceLayout(LayoutPath, LayoutRootName);
            GameObject scenery = PlaceLayout(SceneryPath, SceneryRootName);
            OrientLayouts(layout, scenery);
            CutAqueductOverTheRoad(layout, scenery);
            GameObject sculpted = SculptedEarlyLandBuilder.PlaceAwakening();
            PlaceApronTrim(sculpted.transform);
            FixRuinedRoofMaterials(layout);
            CreateCollision(assets);

            var guideObject = new GameObject("Awakening Guide");
            var guide = guideObject.AddComponent<AwakeningGuide>();
            Set(guide, "_look", look);

            var director = new GameObject("Awakening Director").AddComponent<AwakeningDirector>();
            Set(director, "_config", config);
            Set(director, "_joinManager", joinManager);
            Set(director, "_guide", guide);
            Set(director, "_cameraRig", rig);
            Set(director, "_hint", CreateHint(hud.transform));
            TutorialStretchBuilder.Build(assets, joinManager, director, hud, MemoryMaterial(),
                AssetDatabase.LoadAssetAtPath<Material>(GuideMaterialPath), new[] { layout, scenery });
            SculptedEarlyLandBuilder.HideLegacyAwakeningGround(
                layout,
                scenery,
                GameObject.Find(TutorialStretchBuilder.DuelStreetRootName),
                GameObject.Find(TutorialStretchBuilder.BridgeRootName),
                GameObject.Find(VillageOrchardBuilder.VillageRootName),
                GameObject.Find("Mill Pit"));
            GoldenHareBuilder.PlaceForScene(Echo.Menus.SceneNames.Awakening, joinManager);
            PlacePlazaMemories(layout.transform);
            BuildTangleAtmosphere(joinManager, hud);
            hud.AddComponent<Echo.UI.SceneFadeIn>();
            AtmosphereBuilder.Apply();
            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            if (cam != null)
            {
                cam.farClipPlane = 1200f;
            }

            OptimizeScene(scene);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Awakening scene written to {ScenePath}");
        }

        static void OptimizeScene(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            Transform[] rootTransforms = System.Array.ConvertAll(roots, go => go.transform);
            int shadowsOff = ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            int deduped = ScenePerfOptimizer.DeduplicateIdenticalMaterials(rootTransforms);
            int instanced = ScenePerfOptimizer.EnableGpuInstancing(rootTransforms, InstancedFolders);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            int batched = 0;
            foreach (Transform root in rootTransforms)
            {
                batched += ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots);
            }

            Debug.Log($"[EchoPerf] Awakening optimized: shadowsOff={shadowsOff}, dedupedMatSlots={deduped}, instancedMats={instanced}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static void ImportPlazaMemories()
        {
            if (!Directory.Exists(PlazaActorsSource))
            {
                return;
            }

            ArenaSceneBuilder.EnsureFolder(PlazaActorsFolder);
            foreach ((string name, Vector3 _, float _) in PlazaMemories)
            {
                string source = $"{PlazaActorsSource}/{name}.fbx";
                string destination = $"{PlazaActorsFolder}/{name}.fbx";
                if (File.Exists(source) && TutorialStretchBuilder.CopyIfChanged(source, destination))
                {
                    TutorialStretchBuilder.ImportClips(destination, loop: true);
                }
            }
        }

        static void ImportApronTrim()
        {
            var mats = new Dictionary<string, Material>
            {
                ["AW_painted"] = AssetDatabase.LoadAssetAtPath<Material>($"{P0FixFolder}/AW_painted.mat"),
                ["AW_leafy"] = AssetDatabase.LoadAssetAtPath<Material>($"{P0FixFolder}/AW_leafy.mat"),
            };
            foreach (string module in new[] { "AW_ApronProps", "AW_ApronPlants" })
            {
                string src = $"{P0FixSource}/{module}.fbx";
                string dst = $"{P0FixFolder}/{module}.fbx";
                if (File.Exists(src) || File.Exists(dst))
                {
                    MillToSaltcoastBuilder.ImportModel(src, dst, mats);
                }
            }
        }

        static void PlaceApronTrim(Transform sculptedRoot)
        {
            foreach (string module in new[] { "AW_ApronProps", "AW_ApronPlants" })
            {
                GameObject placed = MillToSaltcoastBuilder.Place(module, sculptedRoot, Vector3.zero, 0f, P0FixFolder);
                if (placed == null)
                {
                    continue;
                }

                bool isPlants = module.Contains("Plants");
                foreach (Renderer r in placed.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = isPlants ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    r.gameObject.isStatic = true;
                }
            }
        }

        /// <summary>
        /// AW_HouseRuin mixes dark AW_root slots across its roof shingles, which render nearly pitch-black against
        /// AW_tile and read as broken cutout patches. Remap AW_root ONLY on AW_HouseRuin to weathered plum-slate shingles.
        /// </summary>
        static void FixRuinedRoofMaterials(GameObject layout)
        {
            const string darkTilePath = MaterialsFolder + "/AW_tile_dark.mat";
            var darkTile = AssetDatabase.LoadAssetAtPath<Material>(darkTilePath);
            bool created = darkTile == null;
            if (created)
            {
                ArenaSceneBuilder.EnsureFolder(MaterialsFolder);
                darkTile = new Material(Shader.Find("Echo/Toon")) { name = "AW_tile_dark" };
            }

            darkTile.shader = Shader.Find("Echo/Toon");
            darkTile.SetColor("_Albedo", new Color(0.36f, 0.25f, 0.34f, 1f));
            darkTile.SetFloat("_ShadowTint", 0.64f);
            darkTile.SetColor("_ShadowHue", new Color(0.78f, 0.72f, 0.94f, 1f));
            darkTile.SetFloat("_Threshold", 0.22f);
            darkTile.SetFloat("_UseShade", 0f);
            darkTile.SetFloat("_OutlineWidth", 0.004f);
            darkTile.SetColor("_OutlineColor", new Color(0.11f, 0.08f, 0.16f, 1f));
            darkTile.SetFloat("_Haze", 1f);
            darkTile.SetFloat("_Gloom", 1f);
            darkTile.SetFloat("_RimStrength", 0.1f);
            darkTile.SetColor("_RimColor", new Color(0.88f, 0.8f, 1f, 1f));
            darkTile.SetShaderPassEnabled("SRPDefaultUnlit", true);
            darkTile.renderQueue = (int)RenderQueue.Geometry;
            if (created)
            {
                AssetDatabase.CreateAsset(darkTile, darkTilePath);
            }
            else
            {
                EditorUtility.SetDirty(darkTile);
            }

            foreach (Renderer renderer in layout.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.name.StartsWith("AW_HouseRuin"))
                {
                    continue;
                }

                Material[] mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name == "AW_root")
                    {
                        mats[i] = darkTile;
                        changed = true;
                    }
                }

                if (changed)
                {
                    renderer.sharedMaterials = mats;
                }
            }
        }

        static void PlacePlazaMemories(Transform parent)
        {
            Material memory = MemoryMaterial();
            var group = new GameObject("Plaza Memories").transform;
            group.SetParent(parent, false);
            for (int i = 0; i < PlazaMemories.Length; i++)
            {
                (string name, Vector3 position, float yaw) = PlazaMemories[i];
                string path = $"{PlazaActorsFolder}/{name}.fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                AnimationClip[] clips = TutorialStretchBuilder.LoadClips(path);
                if (model == null || clips.Length == 0)
                {
                    continue;
                }

                var wrapper = new GameObject(name + " Memory").transform;
                wrapper.SetParent(group, false);
                wrapper.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                var axis = new GameObject(name + " Axis").transform;
                axis.SetParent(wrapper, false);
                axis.localRotation = Quaternion.Euler(0f, 180f, 0f);
                GameObject instance = TutorialStretchBuilder.InstantiateVisual(model, axis, name + " Model", memory);
                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }

                Animator animator = instance.AddComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var actor = wrapper.gameObject.AddComponent<MemoryEchoActor>();
                var serialized = new SerializedObject(actor);
                serialized.FindProperty("_animator").objectReferenceValue = animator;
                serialized.FindProperty("_clip").objectReferenceValue = clips[0];
                serialized.FindProperty("_phase").floatValue = 0.27f * i % 1f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void UpgradeAllPaletteMaterials()
        {
            if (!Directory.Exists(MaterialsFolder))
            {
                return;
            }

            Dictionary<string, Color> palette = LoadPalette();
            foreach (string file in Directory.GetFiles(MaterialsFolder, "AW_*.mat"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                if (name == "AW_Memory")
                {
                    continue;
                }

                PaletteMaterial(name, palette);
            }
        }

        static void BuildTangleAtmosphere(PlayerJoinManager joinManager, GameObject hud)
        {
            var root = new GameObject("Tangle Atmosphere").transform;

            // PT-14: Stronger atmospheric violet chasm mist curling up around Awakening's cliffs, bridge & mill flanks.
            var mist = root.gameObject.AddComponent<GorgeMist>();
            var mistSo = new SerializedObject(mist);
            mistSo.FindProperty("_color").colorValue = new Color(0.46f, 0.34f, 0.66f, 1f);
            mistSo.FindProperty("_top").floatValue = -2.0f;
            mistSo.FindProperty("_depth").floatValue = 4.8f;
            mistSo.ApplyModifiedPropertiesWithoutUndo();

            // Local violet network pools & warm village hearth pools driven into Echo/Toon.
            root.gameObject.AddComponent<LocalLampRig>();
            AddLamp(root, "Plaza Seal Glow", new Vector3(0f, 1.2f, 0f), new Color(0.85f, 0.6f, 1.4f), 8f);
            AddLamp(root, "Pear Root Glow", new Vector3(-5.2f, 1.4f, 1.2f), new Color(0.8f, 0.55f, 1.35f), 7f);
            AddLamp(root, "Death Tree Glow", new Vector3(0f, 1.8f, 88f), new Color(0.9f, 0.62f, 1.45f), 9f);
            AddLamp(root, "Village Hearth", new Vector3(22.5f, 1.5f, 137f), new Color(1.6f, 0.95f, 0.42f), 9f);
            AddLamp(root, "Village Stall Lamp", new Vector3(10.5f, 1.8f, 129f), new Color(1.45f, 0.9f, 0.45f), 8f);
            AddLamp(root, "Mill Ring Glow", new Vector3(13f, 1.4f, 208f), new Color(0.85f, 0.58f, 1.4f), 11f);
            Color warmLantern = new Color(1.48f, 0.92f, 0.44f);
            AddLamp(root, "Pursuit Lantern W", new Vector3(-3.45f, 1.65f, 21f), warmLantern, 7.5f);
            AddLamp(root, "Pursuit Lantern E", new Vector3(3.45f, 1.65f, 31f), warmLantern, 7.5f);
            AddLamp(root, "Combo Court Lantern W", new Vector3(-7.45f, 1.75f, 36f), warmLantern, 8.5f);
            AddLamp(root, "Combo Court Lantern E", new Vector3(7.45f, 1.75f, 43f), warmLantern, 8.5f);
            AddLamp(root, "Dodge Court Lantern", new Vector3(-7.45f, 1.75f, 54f), warmLantern, 8.5f);
            AddLamp(root, "Parry Court Lantern", new Vector3(7.45f, 1.75f, 72f), warmLantern, 8.5f);
            AddLamp(root, "Bridge Departure Lantern", new Vector3(5.4f, 1.85f, 101f), warmLantern, 9f);
            AddLamp(root, "Bridge Village Lantern", new Vector3(10.8f, 1.85f, 118.5f), warmLantern, 9f);

            // Camera-following pale violet memory motes & soft pear petals.
            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            if (cam != null)
            {
                ParticleSystem motes = HighmarchSceneBuilder.Flakes("Tangle Motes", cam.transform, 28f,
                    new ParticleSystem.MinMaxCurve(0.05f, 0.11f),
                    new ParticleSystem.MinMaxCurve(-0.22f, 0.22f),
                    new ParticleSystem.MinMaxCurve(0.18f, 0.55f));
                ParticleSystem.MainModule main = motes.main;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.72f, 1f, 0.65f), new Color(1f, 0.88f, 0.96f, 0.55f));
            }

            // Walk-through visual EchoVignettes (pure visual storytelling — zero prose text).
            Material memoryMat = MemoryMaterial();
            AddVignette(root, "Plaza Crown Vignette", new Vector3(0f, 0.1f, 0f), EchoVignette.VignetteKind.ShatteredCrown,
                joinManager, memoryMat, 7.5f, new Color(0.76f, 0.54f, 1f), new Color(1f, 0.86f, 0.54f), 9f);
            AddVignette(root, "Fractured Bridge Vignette", new Vector3(0f, 0.2f, 99f), EchoVignette.VignetteKind.SplitCrest,
                joinManager, memoryMat, 7f, new Color(0.74f, 0.52f, 1f), new Color(0.92f, 0.78f, 1f), 8.5f);
            AddVignette(root, "Village Hearth Vignette", new Vector3(21.5f, 0.1f, 137f), EchoVignette.VignetteKind.EmptyTable,
                joinManager, memoryMat, 6f, new Color(0.76f, 0.56f, 1f), new Color(1f, 0.78f, 0.36f), 8f);
            AddVignette(root, "Mill Entrance Vignette", new Vector3(13f, 0.2f, 193f), EchoVignette.VignetteKind.CrownShard,
                joinManager, memoryMat, 6.5f, new Color(0.78f, 0.58f, 1f), new Color(1f, 0.86f, 0.44f), 9.5f);
        }

        internal static EchoVignette AddVignette(Transform parent, string name, Vector3 at, EchoVignette.VignetteKind kind,
            PlayerJoinManager joinManager, Material memoryMaterial, float triggerRadius, Color primary, Color secondary, float lightReach)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;

            var lightObj = new GameObject("Vignette Light");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = Vector3.up * 1.4f;
            var lamp = lightObj.AddComponent<SmallLight>();
            var lampSo = new SerializedObject(lamp);
            lampSo.FindProperty("_color").colorValue = new Color(
                Mathf.Lerp(primary.r, secondary.r, 0.35f) * 1.15f,
                Mathf.Lerp(primary.g, secondary.g, 0.35f) * 1.15f,
                Mathf.Lerp(primary.b, secondary.b, 0.35f) * 1.25f);
            lampSo.FindProperty("_reach").floatValue = lightReach;
            lampSo.ApplyModifiedPropertiesWithoutUndo();

            var vignette = go.AddComponent<EchoVignette>();
            var so = new SerializedObject(vignette);
            so.FindProperty("_joinManager").objectReferenceValue = joinManager;
            so.FindProperty("_kind").enumValueIndex = (int)kind;
            so.FindProperty("_triggerRadius").floatValue = triggerRadius;
            so.FindProperty("_fadeSpeed").floatValue = 2.4f;
            so.FindProperty("_primaryColor").colorValue = primary;
            so.FindProperty("_secondaryColor").colorValue = secondary;
            so.FindProperty("_lightReach").floatValue = lightReach;
            so.FindProperty("_light").objectReferenceValue = lamp;
            so.FindProperty("_memoryMaterial").objectReferenceValue = memoryMaterial;
            so.ApplyModifiedPropertiesWithoutUndo();
            return vignette;
        }

        static void AddLamp(Transform parent, string name, Vector3 at, Color color, float reach)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var lamp = go.AddComponent<SmallLight>();
            var so = new SerializedObject(lamp);
            so.FindProperty("_color").colorValue = color;
            so.FindProperty("_reach").floatValue = reach;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The campaign's view, lower than the arena's: about 29 degrees down, as in the gameplay mockups. In Awakening it
        /// opens like the Blender view, from (0, 10, -14) toward (0, 0, 3.9).
        /// </summary>
        internal static void AimCampaignCamera(SharedCameraRig rig, AwakeningConfig config, Vector3 focus)
        {
            Quaternion rotation = Quaternion.Euler(config.CameraPitch, 0f, 0f);
            Vector3 position = focus - rotation * Vector3.forward * config.CameraDistance;
            rig.transform.SetPositionAndRotation(position, rotation);
            GameObject.FindWithTag("MainCamera").transform.SetPositionAndRotation(position, rotation);
            var serialized = new SerializedObject(rig);
            serialized.FindProperty("_closestOverride").floatValue = config.CameraDistance;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- Layouts ---------------------------------------------------------------------------------------------

        /// <summary>Copies a Blender layout into the project (when it changed) and imports it in metres, without colliders.</summary>
        internal static void ImportLayout(string source, string destination)
        {
            ArenaSceneBuilder.EnsureFolder(Path.GetDirectoryName(destination));
            if (File.Exists(source))
            {
                if (!File.Exists(destination) || !SameBytes(source, destination))
                {
                    File.Copy(source, destination, true);
                    AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceUpdate);
                }
            }
            else if (!File.Exists(destination))
            {
                throw new FileNotFoundException($"Awakening layout not found at {source}");
            }

            var importer = (ModelImporter)AssetImporter.GetAtPath(destination);
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.addCollider = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.isReadable = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.SaveAndReimport();

            // Flat URP materials by palette name instead of the Blender preview shading.
            Dictionary<string, Color> palette = LoadPalette();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(destination))
            {
                if (asset is Material embedded)
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name),
                        PaletteMaterial(embedded.name, palette));
                }
            }

            importer.SaveAndReimport();
        }

        static bool SameBytes(string a, string b)
        {
            var infoA = new FileInfo(a);
            var infoB = new FileInfo(b);
            if (infoA.Length != infoB.Length)
            {
                return false;
            }

            byte[] bytesA = File.ReadAllBytes(a);
            byte[] bytesB = File.ReadAllBytes(b);
            for (int i = 0; i < bytesA.Length; i++)
            {
                if (bytesA[i] != bytesB[i])
                {
                    return false;
                }
            }

            return true;
        }

        static Dictionary<string, Color> LoadPalette()
        {
            var palette = new Dictionary<string, Color>();
            foreach (string path in PaletteSources)
            {
                if (!File.Exists(path))
                {
                    continue;
                }

                // "palette": { "stone": "a08c92", ... } (Orchard Crossing calls it "colors_sRGB"). The first kit to name a colour wins.
                Match block = Regex.Match(File.ReadAllText(path), "\"(?:palette|colors_sRGB)\"\\s*:\\s*\\{([^}]*)\\}");
                foreach (Match entry in Regex.Matches(block.Groups[1].Value, "\"(\\w+)\"\\s*:\\s*\"([0-9a-fA-F]{6})\""))
                {
                    if (!palette.ContainsKey(entry.Groups[1].Value) && ColorUtility.TryParseHtmlString("#" + entry.Groups[2].Value, out Color color))
                    {
                        palette[entry.Groups[1].Value] = color;
                    }
                }
            }

            return palette;
        }

        /// <summary>AW_stone, AX_stone and so on all share one material per palette name, unified on Echo/Toon & Echo/Memory.</summary>
        static Material PaletteMaterial(string blenderName, Dictionary<string, Color> palette)
        {
            string key = Regex.Replace(blenderName, "^(A[WX]|FB|FV|OC|MH)_", "");
            key = Regex.Replace(key, "\\.\\d+$", "");
            string path = $"{MaterialsFolder}/AW_{key}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = material == null;
            Color color;
            if (palette.TryGetValue(key, out Color found))
            {
                color = found;
            }
            else if (!created && material.HasProperty("_Albedo"))
            {
                color = material.GetColor("_Albedo");
            }
            else if (!created && material.HasProperty("_BaseColor"))
            {
                color = material.GetColor("_BaseColor");
            }
            else
            {
                color = new Color(0.6f, 0.6f, 0.6f);
            }

            if (created)
            {
                ArenaSceneBuilder.EnsureFolder(MaterialsFolder);
                material = new Material(Shader.Find("Echo/Toon"));
                material.name = $"AW_{key}";
            }

            if (MemoryPalette.Contains(key))
            {
                ConfigureMemoryMaterial(material, new Color(color.r * 0.55f, color.g * 0.42f, color.b * 0.9f), color, 0.42f);
            }
            else if (key == "water")
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                material.shader = lit;
                material.SetColor("_BaseColor", new Color(color.r, color.g, color.b, 0.58f));
                material.SetFloat("_Smoothness", 0.35f);
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                Shader toon = Shader.Find("Echo/Toon");
                if (toon != null)
                {
                    material.shader = toon;
                    material.SetColor("_Albedo", color);
                    material.SetFloat("_ShadowTint", 0.56f);
                    material.SetColor("_ShadowHue", new Color(0.76f, 0.7f, 0.94f, 1f));
                    material.SetFloat("_Threshold", 0.24f);
                    material.SetFloat("_UseShade", 0f);
                    bool outline = !NoOutlinePalette.Contains(key.ToLowerInvariant());
                    material.SetFloat("_OutlineWidth", outline ? 0.004f : 0f);
                    material.SetColor("_OutlineColor", new Color(0.11f, 0.08f, 0.16f, 1f));
                    material.SetFloat("_Haze", 1f);
                    material.SetFloat("_Gloom", 1f);
                    material.SetFloat("_RimStrength", outline ? 0.1f : 0.04f);
                    material.SetColor("_RimColor", new Color(0.88f, 0.8f, 1f, 1f));
                    material.SetShaderPassEnabled("SRPDefaultUnlit", outline);
                    material.renderQueue = (int)RenderQueue.Geometry;
                }
            }

            if (created)
            {
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        internal static void ConfigureMemoryMaterial(Material material, Color deep, Color bright, float alpha)
        {
            Shader mem = Shader.Find("Echo/Memory");
            if (mem != null)
            {
                material.shader = mem;
                material.SetColor("_Deep", deep);
                material.SetColor("_Bright", bright);
                material.SetColor("_Rim", new Color(0.95f, 0.9f, 1f, 1f));
                material.SetFloat("_RimStrength", 1.35f);
                material.SetFloat("_Alpha", alpha);
                material.SetFloat("_Fade", 1f);
                material.renderQueue = (int)RenderQueue.Transparent;
            }
        }

        internal static Material TransparentLit(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.1f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        internal static Material MemoryMaterial()
        {
            string path = $"{MaterialsFolder}/AW_Memory.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = material == null;
            if (created)
            {
                ArenaSceneBuilder.EnsureFolder(MaterialsFolder);
                material = new Material(Shader.Find("Echo/Memory"));
                material.name = "AW_Memory";
            }

            ConfigureMemoryMaterial(material, new Color(0.38f, 0.2f, 0.68f), new Color(0.84f, 0.72f, 1f), 0.52f);
            if (created)
            {
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        /// <summary>One instance of a layout at the origin. Memory architecture turns translucent; small drifting bits cast no shadow.</summary>
        /// <summary>
        /// The expansion's aqueduct crosses the street at Z 29 with its tops above the paving: a false wall in the
        /// pursuit lane (tutorial review R02). The two spans over the road (centres within 4 m of X 0) go; the outer
        /// arches stay. No collider or second jump replaces them.
        /// </summary>
        static void CutAqueductOverTheRoad(params GameObject[] roots)
        {
            var cut = new List<GameObject>();
            foreach (GameObject root in roots)
            {
                foreach (Transform piece in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!piece.name.StartsWith("AX_Aqueduct") || !piece.TryGetComponent(out Renderer renderer))
                    {
                        continue;
                    }

                    Vector3 centre = renderer.bounds.center;
                    if (Mathf.Abs(centre.x) < 4f && Mathf.Abs(centre.z - 29f) < 3f)
                    {
                        cut.Add(piece.gameObject);
                    }
                }
            }

            foreach (GameObject piece in cut)
            {
                Object.DestroyImmediate(piece);
            }

            Debug.Log($"[Echo] Aqueduct spans cut over the road: {cut.Count}.");
        }

        internal static GameObject PlaceLayout(string path, string name)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = name;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Material memory = MemoryMaterial();
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                string objectName = renderer.name;
                bool isMemory = objectName.StartsWith("AW_HouseMemory") || objectName.StartsWith("AX_Memory");
                if (isMemory)
                {
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i] = memory;
                    }

                    renderer.sharedMaterials = materials;
                }

                bool castsNoShadow = isMemory || objectName.StartsWith("AW_Drift") || objectName.StartsWith("AW_Drop")
                    || objectName.StartsWith("AW_Petals") || objectName.StartsWith("AX_MemoryThread") || objectName.StartsWith("AX_RisingWater");
                foreach (Material material in renderer.sharedMaterials)
                {
                    castsNoShadow |= material != null && material.renderQueue >= (int)RenderQueue.Transparent;
                }

                if (castsNoShadow)
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }

                bool drifts = objectName.StartsWith("AW_Drift") || objectName.StartsWith("AX_RisingWater")
                    || objectName.StartsWith("AW_HouseMemory") || objectName.StartsWith("FB_OldSpan")
                    || objectName.StartsWith("FB_FloodSpan") || objectName.StartsWith("FB_SpiralSpan");
                if (drifts && renderer.GetComponent<TangleDrift>() == null)
                {
                    TangleDrift drift = renderer.gameObject.AddComponent<TangleDrift>();
                    bool big = objectName.StartsWith("AW_HouseMemory") || objectName.StartsWith("FB_");
                    drift.Configure(big ? 0.06f : 0.16f, big ? 0.65f : 1.15f, big ? 0.4f : 1.8f);
                }
            }

            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            return instance;
        }

        /// <summary>
        /// The tree belongs on the left and the arch ahead. If the importer turned the layouts round on both axes, turn
        /// their visual roots 180 degrees about Y (collision is built separately, in Unity coordinates).
        /// </summary>
        static void OrientLayouts(GameObject layout, GameObject scenery)
        {
            Bounds? tree = BoundsOf(layout, "AW_PearTree");
            Bounds? arch = BoundsOf(layout, "AW_ArchLeft");
            if (tree == null || arch == null)
            {
                Debug.LogWarning("[Echo] Awakening layout has no AW_PearTree or AW_ArchLeft; orientation not checked.");
                return;
            }

            if (tree.Value.center.x > 0f && arch.Value.center.z < 0f)
            {
                layout.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                scenery.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                Debug.Log("[Echo] Awakening layouts turned 180 degrees to put the tree left and the arch ahead.");
            }
        }

        public static Bounds? BoundsOf(GameObject root, string prefix)
        {
            Bounds? bounds = null;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.name.StartsWith(prefix))
                {
                    continue;
                }

                if (bounds == null)
                {
                    bounds = renderer.bounds;
                }
                else
                {
                    Bounds grown = bounds.Value;
                    grown.Encapsulate(renderer.bounds);
                    bounds = grown;
                }
            }

            return bounds;
        }

        // ---- Collision ---------------------------------------------------------------------------------------------

        /// <summary>
        /// Two continuous floors, rails along every edge (open only into the 4 m road), the trunk, and a visible
        /// temporary end at Z 19. Floors and rails are invisible: the layout is the picture.
        /// </summary>
        static void CreateCollision(SharedAssets assets)
        {
            Transform root = new GameObject(CollisionRootName).transform;
            Collider("Plaza Floor", root, PlazaCentre, PlazaSize);
            Collider("Road Floor", root, RoadCentre, RoadSize);

            float plazaWest = PlazaCentre.x - PlazaSize.x * 0.5f;
            float plazaEast = PlazaCentre.x + PlazaSize.x * 0.5f;
            float plazaSouth = PlazaCentre.z - PlazaSize.z * 0.5f;
            float plazaNorth = PlazaCentre.z + PlazaSize.z * 0.5f;
            float roadWest = RoadCentre.x - RoadSize.x * 0.5f;
            float roadEast = RoadCentre.x + RoadSize.x * 0.5f;
            float roadNorth = RoadCentre.z + RoadSize.z * 0.5f;
            float half = RailThickness * 0.5f;
            float railY = RailHeight * 0.5f;

            Collider("Rail West", root, new Vector3(plazaWest - half, railY, PlazaCentre.z), new Vector3(RailThickness, RailHeight, PlazaSize.z + RailThickness * 2f));
            Collider("Rail East", root, new Vector3(plazaEast + half, railY, PlazaCentre.z), new Vector3(RailThickness, RailHeight, PlazaSize.z + RailThickness * 2f));
            Collider("Rail South", root, new Vector3(PlazaCentre.x, railY, plazaSouth - half), new Vector3(PlazaSize.x, RailHeight, RailThickness));

            // North edge: shoulders either side of the road's opening.
            float westShoulder = roadWest - plazaWest;
            float eastShoulder = plazaEast - roadEast;
            Collider("Rail North West", root, new Vector3(plazaWest + westShoulder * 0.5f, railY, plazaNorth + half), new Vector3(westShoulder, RailHeight, RailThickness));
            Collider("Rail North East", root, new Vector3(roadEast + eastShoulder * 0.5f, railY, plazaNorth + half), new Vector3(eastShoulder, RailHeight, RailThickness));

            float roadLength = roadNorth - plazaNorth;
            float roadMid = (roadNorth + plazaNorth) * 0.5f;
            Collider("Road Rail West", root, new Vector3(roadWest - half, railY, roadMid), new Vector3(RailThickness, RailHeight, roadLength + RailThickness));
            Collider("Road Rail East", root, new Vector3(roadEast + half, railY, roadMid), new Vector3(RailThickness, RailHeight, roadLength + RailThickness));

            // The road continues into the tutorial street (TutorialStretchBuilder); the old temporary end at Z 19 is gone.

            var trunk = new GameObject("Tree Trunk");
            trunk.transform.SetParent(root, false);
            trunk.transform.position = TreeTrunk;
            var capsule = trunk.AddComponent<CapsuleCollider>();
            capsule.radius = TrunkRadius;
            capsule.height = 4f;
            capsule.center = new Vector3(0f, 2f, 0f);
            trunk.isStatic = true;
        }

        static void Collider(string name, Transform parent, Vector3 centre, Vector3 size)
        {
            var block = new GameObject(name);
            block.transform.SetParent(parent, false);
            block.transform.position = centre;
            block.AddComponent<BoxCollider>().size = size;
            block.isStatic = true;
        }

        // ---- Guide ---------------------------------------------------------------------------------------------

        /// <summary>
        /// The guide's own material and animator, made once from the current guard's clips. Kept apart from the player's
        /// controller and the combat echo's material, so either can change without the other.
        /// </summary>
        static void BuildGuideAssets()
        {
            ArenaSceneBuilder.EnsureFolder(Path.GetDirectoryName(GuideMaterialPath));
            if (AssetDatabase.LoadAssetAtPath<Material>(GuideMaterialPath) == null)
            {
                var material = new Material(Shader.Find("Echo/Glow")) { name = "AwakeningGuide" };
                material.SetColor("_BaseColor", new Color(0.97f, 0.93f, 0.82f));
                material.SetFloat("_Strength", 1.2f);
                material.SetFloat("_Alpha", 0.6f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.renderQueue = (int)RenderQueue.Transparent;
                AssetDatabase.CreateAsset(material, GuideMaterialPath);
            }

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(GuideControllerPath) != null)
            {
                return;
            }

            var clips = new Dictionary<string, AnimationClip>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(CharacterBuilder.AnimationsPath))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    clips[clip.name] = clip;
                }
            }

            if (clips.Count == 0)
            {
                Debug.LogWarning($"[Echo] No guard clips at {CharacterBuilder.AnimationsPath}; the guide will stand still.");
                return;
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(GuideControllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AddState(machine, "Idle", clips, "Guard_Idle", true);
            AddState(machine, "Jog", clips, "Jog_Fwd_Loop", false);
            AddState(machine, "Hold", clips, "Parry", false);
            AddState(machine, "Strike", clips, "Parry_Deflect", false);
        }

        static void AddState(AnimatorStateMachine machine, string name, Dictionary<string, AnimationClip> clips, string clip, bool isDefault)
        {
            AnimatorState state = machine.AddState(name);
            clips.TryGetValue(clip, out AnimationClip motion);
            state.motion = motion;
            if (isDefault)
            {
                machine.defaultState = state;
            }
        }

        static AwakeningGuideLook LoadOrCreateGuideLook()
        {
            return ArenaSceneBuilder.LoadOrCreateAsset<AwakeningGuideLook>(GuideLookPath, look =>
            {
                look.Model = CharacterBuilder.LoadModel();
                look.Controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(GuideControllerPath);
                look.Material = AssetDatabase.LoadAssetAtPath<Material>(GuideMaterialPath);
            });
        }

        // ---- HUD ---------------------------------------------------------------------------------------------

        static Text CreateHint(Transform hud)
        {
            var text = new GameObject("Movement Hint", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(hud, false);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 34;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.97f, 0.9f, 0.9f);
            text.raycastTarget = false;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(2f, -2f);
            var rect = (RectTransform)text.transform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 90f);
            rect.sizeDelta = new Vector2(900f, 60f);
            text.text = "";
            return text;
        }
    }
}
