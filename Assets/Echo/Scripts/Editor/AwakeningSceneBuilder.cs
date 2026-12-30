using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Echo.Awakening;
using Echo.CameraRig;
using Echo.Session;
using Echo.Tutorial;
using Echo.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Generates Awakening, the campaign's first scene (docs/gameplay/opening/AWAKENING.md): the land from the waking garden to
    /// the coast's pass (Art/Blender/Claude/AwakeningLand, at Unity's own coordinates; WIRING.md there says what stands where),
    /// the usual party, shared camera and HUD, the waking in the fog, and the harmless past guard who runs ahead.
    /// Run with -executeMethod Echo.Editor.AwakeningSceneBuilder.Build (it also rebuilds the shared prefabs). Existing
    /// config, look and material assets are kept, so tuning and a swapped guide look survive a rebuild.
    /// </summary>
    public static class AwakeningSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Awakening.unity";
        public const string ConfigPath = "Assets/Echo/Config/Awakening.asset";
        public const string GuideLookPath = "Assets/Echo/Config/AwakeningGuideLook.asset";
        public const string Folder = "Assets/Echo/Art/Environments/Awakening";
        public const string GuideMaterialPath = Folder + "/Guide/AwakeningGuide.mat";
        public const string GuideControllerPath = Folder + "/Guide/AwakeningGuide.controller";
        const string MaterialsFolder = Folder + "/Materials";

        const string LandSource = "Art/Blender/Claude/AwakeningLand/FBX";

        /// <summary>What stands in the gaps of the walls, before the hidden rail, and the fallen wall of the jump (verge.py). Only to be seen: no solids.</summary>
        const string VergeSource = "Art/Blender/Claude/AwakeningLand/Verge";
        const string HurdleModule = "WK_Hurdle";
        const string LandFolder = "Assets/Echo/Art/Environments/AwakeningLand";
        static readonly string[] Tiled = { "WK_Land", "WK_Cliff", "WK_Stone", "WK_Plants", "WK_Verge", "WK_Hedge" };
        static readonly string[] Lit = { "WK_Far", "WK_Sky", "WK_Cloud", "WK_Glow", "WK_Water", "WK_Falls" };

        static readonly string[] PaletteSources =
        {
            "Art/Blender/Awakening/modules.json", "Art/Blender/Awakening/Expansion/modules.json", "Art/Blender/FracturedBridge/modules.json",
            "Art/Blender/ForgottenVillage/modules.json", "Art/Blender/OrchardCrossing/modules.json",
            "Art/Blender/OrchardCrossing/MillRun/modules.json",
        };

        /// <summary>Everything one walks on. A root called "... Land" never turns see-through.</summary>
        public const string LandName = "Awakening Land";

        /// <summary>What does turn see-through before a player: the two open houses, the tent and the fire by the brook.</summary>
        public const string HousesName = "Awakening Houses";
        public const string CollisionRootName = "Awakening Collision";

        /// <summary>Player 1's feet: below the tree, left of the seal.</summary>
        public static readonly Vector3 SpawnPosition = new Vector3(-3f, 0.05f, -2f);

        /// <summary>The great pear in the waking garden; its trunk is not among the land's own solids.</summary>
        public static readonly Vector3 TreeTrunk = new Vector3(-5.48f, 0f, 0.8f);
        public const float TrunkRadius = 0.8f;

        /// <summary>Invisible rails; taller than any jump.</summary>
        public const float RailHeight = 4f;

        // Materials that read as memory rather than matter: luminous pale violet-white Echo/Memory glow, no shadows.
        static readonly HashSet<string> MemoryPalette = new HashSet<string> { "ghost", "mist", "faint", "lilac" };
        static readonly HashSet<string> NoOutlinePalette = new HashSet<string> { "grass", "leaf", "leaves", "petal", "petals", "blossom", "ground", "soil", "path", "flagstone", "paving", "earth", "moss" };
        static readonly Color MemoryColor = new Color(0.78f, 0.66f, 1f, 0.28f);

        // The guard on their knees over the sword, and getting up; the same skeleton as the players'.
        const string WakingSource = "Art/Blender/OpeningCast/FBX";
        const string WakingFolder = Folder + "/Waking";

        /// <summary>The ground and the rock have their shade painted on; that leaves the shadows' budget to walls, trees and people.</summary>
        static readonly string[] BackdropShadowExclusions = { "WK_Land", "WK_Cliff", "WK_Verge", "WK_Hedge", "MC_Plants" };

        /// <summary>WIRING.md, places.json: the lamps that stand modelled in the land.</summary>
        static readonly (string Name, Vector3 At)[] Lanterns =
        {
            ("Road Lantern", new Vector3(-1.8f, 1.91f, 18.6f)), ("Herb Garden Lantern", new Vector3(-15.6f, 1.71f, 43.25f)),
            ("Training Ring Lantern", new Vector3(15.15f, 0.36f, 59.4f)), ("Water Garden Lantern", new Vector3(-17.65f, 1.98f, 77.85f)),
            ("Bridge Lantern", new Vector3(8f, -1.07f, 98.2f)), ("Village Lantern W", new Vector3(9.2f, 1.33f, 122f)),
            ("Village Lantern E", new Vector3(17f, 1.33f, 121.25f)), ("Lane Lantern", new Vector3(22.85f, 1.86f, 151.15f)),
            ("Orchard Lantern", new Vector3(8.15f, 1.33f, 162.75f)), ("Knoll Lantern", new Vector3(4.5f, 2.97f, 186.85f)),
            ("Climb Lantern", new Vector3(20.6f, 3.13f, 227.1f)), ("Pass Lantern", new Vector3(25.4f, 6.77f, 246.25f)),
        };

        [System.Serializable]
        sealed class Piece
        {
            public string module;
            public float[] at;
            public float yaw;
        }

        [System.Serializable]
        sealed class Places
        {
            public HighmarchSceneBuilder.SolidPlace[] solids;
            public Piece[] pieces;
        }

        static readonly string[] InstancedFolders =
        {
            "Assets/Echo/Art/Environments/Awakening/",
            "Assets/Echo/Art/Environments/AwakeningLand/",
            "Assets/Echo/Art/Environments/MillCourt/",
        };

        [MenuItem("Echo/Build Awakening")]
        public static void Build()
        {
            // Import before the scene exists: NewScene unloads unused assets, which would invalidate references.
            UpgradeAllPaletteMaterials();
            SculptedEarlyLandBuilder.ImportAwakening();
            string[] modules = ImportLand();
            ImportWaking();
            BuildGuideAssets();
            TutorialStretchBuilder.ImportAssets();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            var config = ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(ConfigPath);
            AwakeningGuideLook look = LoadOrCreateGuideLook();

            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            SharedCameraRig rig = Object.FindAnyObjectByType<SharedCameraRig>();
            AimCampaignCamera(rig, config, config.OpeningFocus);

            var places = JsonUtility.FromJson<Places>(File.ReadAllText($"{LandSource}/places.json"));
            PlaceLand(modules, places);
            GameObject houses = PlaceHouses(places);
            StandTrunk();
            Physics.SyncTransforms();
            PlaceLookouts(joinManager);

            var guideObject = new GameObject("Awakening Guide");
            var guide = guideObject.AddComponent<AwakeningGuide>();
            Set(guide, "_look", look);

            var director = new GameObject("Awakening Director").AddComponent<AwakeningDirector>();
            Set(director, "_config", config);
            Set(director, "_joinManager", joinManager);
            Set(director, "_guide", guide);
            Set(director, "_cameraRig", rig);
            Set(director, "_waking", BuildWaking(config, joinManager));
            TutorialStretchBuilder.Build(assets, joinManager, director, hud,
                AssetDatabase.LoadAssetAtPath<Material>(GuideMaterialPath), houses);
            BridgeWinchBuilder.Build(joinManager);
            BuildTangleAtmosphere();
            hud.AddComponent<Echo.UI.SceneFadeIn>();
            AtmosphereBuilder.Apply();
            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            if (cam != null)
            {
                cam.farClipPlane = 1200f;
            }

            OptimizeScene(scene);
            LamplighterStages.Awakening(joinManager);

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
            // Instancing first: it counts when materials are compared, and one that is new in this build doesn't have it yet.
            int instanced = ScenePerfOptimizer.EnableGpuInstancing(rootTransforms, InstancedFolders);
            int deduped = ScenePerfOptimizer.DeduplicateIdenticalMaterials(rootTransforms);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            foreach (ExpandedMechanicsTrials lessons in Object.FindObjectsByType<ExpandedMechanicsTrials>(FindObjectsSortMode.None))
            {
                // What breaks, sways and sinks must not become part of the still scenery.
                dynamicRoots.Add(lessons.transform);
            }

            foreach (BridgeWinch winch in Object.FindObjectsByType<BridgeWinch>(FindObjectsSortMode.None))
            {
                dynamicRoots.Add(winch.transform);
            }

            int batched = 0;
            foreach (Transform root in rootTransforms)
            {
                batched += ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots);
            }

            Debug.Log($"[EchoPerf] Awakening optimized: shadowsOff={shadowsOff}, dedupedMatSlots={deduped}, instancedMats={instanced}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static void ImportWaking()
        {
            ArenaSceneBuilder.EnsureFolder(WakingFolder);
            foreach (string take in new[] { "WakeHold", "WakeRise" })
            {
                string destination = $"{WakingFolder}/{take}.fbx";
                if (TutorialStretchBuilder.CopyIfChanged($"{WakingSource}/{take}.fbx", destination))
                {
                    TutorialStretchBuilder.ImportClips(destination, loop: take == "WakeHold");
                }
            }
        }

        /// <summary>The fog at the start of a journey (<see cref="Waking"/>); it begins by itself when one is due.</summary>
        static Waking BuildWaking(AwakeningConfig config, PlayerJoinManager joinManager)
        {
            var waking = new GameObject("Waking").AddComponent<Waking>();
            Set(waking, "_config", config);
            Set(waking, "_joinManager", joinManager);
            Set(waking, "_kneel", TutorialStretchBuilder.LoadClips($"{WakingFolder}/WakeHold.fbx").FirstOrDefault());
            Set(waking, "_rise", TutorialStretchBuilder.LoadClips($"{WakingFolder}/WakeRise.fbx").FirstOrDefault());

            // Motes from all round that fly together where a figure comes to be.
            var motes = new GameObject("Gathering Motes").AddComponent<ParticleSystem>();
            motes.transform.SetParent(waking.transform, false);
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = motes.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 1.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(-1.9f, -1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.72f, 0.52f, 1f, 0.8f), new Color(0.96f, 0.9f, 1f, 0.9f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            ParticleSystem.EmissionModule emission = motes.emission;
            emission.rateOverTime = 110f;
            ParticleSystem.ShapeModule shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 2.8f;
            shape.radiusThickness = 0.2f;
            ParticleSystem.NoiseModule swirl = motes.noise;
            swirl.enabled = true;
            swirl.strength = 0.5f;
            swirl.frequency = 0.4f;
            ParticleSystem.SizeOverLifetimeModule size = motes.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.5f)));
            var renderer = motes.GetComponent<ParticleSystemRenderer>();
            Material mote = MillToSaltcoastBuilder.ModelMaterial("WakingMote", "Universal Render Pipeline/Particles/Unlit", WakingFolder);
            mote.SetColor("_BaseColor", new Color(1.7f, 1.55f, 1.9f));
            mote.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            mote.SetFloat("_Surface", 1f);
            mote.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mote.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mote.SetFloat("_ZWrite", 0f);
            mote.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mote.renderQueue = (int)RenderQueue.Transparent;
            renderer.sharedMaterial = mote;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            motes.gameObject.SetActive(false);
            Set(waking, "_motes", motes);
            return waking;
        }

        // ---- The land ----------------------------------------------------------------------------------------------

        /// <summary>Brings the land in with its materials. Returns what is part of the ground; the pieces with a place of their own are left out.</summary>
        static string[] ImportLand()
        {
            ArenaSceneBuilder.EnsureFolder(LandFolder);
            Material Painted(string name, bool outlined = false) => MillToSaltcoastBuilder.PaintedMaterial(name, outlined, LandFolder);
            Material ground = Painted("WK_ground");
            var materials = new Dictionary<string, Material>
            {
                ["WK_ground"] = ground,
                ["WK_unseen"] = ground,
                ["WK_painted"] = Painted("WK_painted", outlined: true),
                ["WK_leafy"] = Painted("WK_leafy"),
                ["WK_far"] = Painted("WK_far"),
                ["WK_cloud"] = Painted("WK_cloud"),
                ["WK_sky"] = HighmarchSceneBuilder.Unshaded("WK_sky", Color.white, LandFolder),
                ["WK_glow"] = HighmarchSceneBuilder.Unshaded("WK_glow", new Color(1.5f, 1.42f, 1.5f), LandFolder),
                ["WK_water"] = LandWater("WK_water", new Color(0.29f, 0.5f, 0.62f), new Color(0.48f, 0.74f, 0.8f), 1.8f),
                ["WK_falls"] = LandWater("WK_falls", new Color(0.6f, 0.76f, 0.88f), new Color(0.84f, 0.92f, 0.98f), 5f),
            };
            // Painted with their own distance: the haze would lie on them twice.
            materials["WK_sky"].SetFloat("_Haze", 0f);
            materials["WK_far"].SetFloat("_Haze", 0f);
            Material cloud = materials["WK_cloud"];
            cloud.SetFloat("_Haze", 0.35f);
            cloud.SetFloat("_ShadowTint", 0.92f);
            cloud.SetColor("_ShadowHue", new Color(0.94f, 0.88f, 1.1f));
            cloud.SetFloat("_Threshold", 0.12f);
            foreach (Material material in materials.Values)
            {
                EditorUtility.SetDirty(material);
            }

            string[] sources = new[] { LandSource, VergeSource }.SelectMany(folder => Directory.GetFiles(folder, "WK_*.fbx")).OrderBy(Path.GetFileName).ToArray();
            foreach (string source in sources)
            {
                string module = Path.GetFileNameWithoutExtension(source);
                var own = new Dictionary<string, Material>(materials);
                if (module.StartsWith("WK_Land") || module.StartsWith("WK_Cliff"))
                {
                    own["WK_painted"] = ground; // its shade is painted on, and an ink line round every tile would show
                }

                MillToSaltcoastBuilder.ImportModel(source, $"{LandFolder}/{module}.fbx", own);
            }

            return sources.Select(Path.GetFileNameWithoutExtension).Where(name => Lit.Contains(name) || name == "WK_Rail" || Tiled.Any(tile => name.StartsWith(tile + "_"))).ToArray();
        }

        static Material LandWater(string name, Color deep, Color bright, float speed)
        {
            Material water = MillToSaltcoastBuilder.ModelMaterial(name, "Echo/Water", LandFolder);
            water.SetColor("_Deep", deep);
            water.SetColor("_Bright", bright);
            water.SetColor("_Foam", new Color(0.95f, 0.95f, 1f));
            water.SetFloat("_Speed", speed);
            water.SetFloat("_ShadowTint", 0.8f);
            return water;
        }

        static void PlaceLand(string[] modules, Places places)
        {
            Transform land = new GameObject(LandName).transform;
            HighmarchSceneBuilder.PlaceModules(land, modules, "WK_Land", "WK_Rail", Lit, places.solids, LandFolder);

            // The west house's roof: from its cupboard one got onto the walls, through the tiles and over the rail behind it.
            Blockout.Box(land, "Solid", new Vector3(4.4f, 4.4f, 125f), new Vector3(6.4f, 1.9f, 6.4f), Quaternion.identity);

            // The jump's solid is TutorialStretchBuilder's; without this there is nothing to see of it.
            HighmarchSceneBuilder.Model(HurdleModule, land, LandFolder);

            // Trees along the way throw their shadow on it. Those far out don't: nobody sees it, and it would be most of the budget.
            foreach (Transform plants in land)
            {
                if (!plants.name.StartsWith("WK_Plants"))
                {
                    continue;
                }

                foreach (Renderer renderer in plants.GetComponentsInChildren<Renderer>())
                {
                    if (Mathf.Abs(renderer.bounds.center.x - 8f) < 24f)
                    {
                        renderer.shadowCastingMode = ShadowCastingMode.On;
                    }
                }
            }
        }

        static GameObject PlaceHouses(Places places)
        {
            var houses = new GameObject(HousesName);
            foreach (Piece piece in places.pieces)
            {
                var at = new Vector3(piece.at[0], piece.at[1], piece.at[2]);
                GameObject holder = HighmarchSceneBuilder.Child(piece.module, houses.transform, at, Quaternion.Euler(0f, piece.yaw, 0f));
                HighmarchSceneBuilder.Model(piece.module, holder.transform, LandFolder);
            }

            return houses;
        }

        static void StandTrunk()
        {
            Transform root = new GameObject(CollisionRootName).transform;
            var trunk = new GameObject("Tree Trunk") { isStatic = true };
            trunk.transform.SetParent(root, false);
            trunk.transform.position = TreeTrunk;
            var capsule = trunk.AddComponent<CapsuleCollider>();
            capsule.radius = TrunkRadius;
            capsule.height = 4f;
            capsule.center = new Vector3(0f, 2f, 0f);
        }

        /// <summary>Places from which one sees far: the camera sinks and looks out while everybody stands there.</summary>
        static void PlaceLookouts(PlayerJoinManager joinManager)
        {
            void Look(string name, float x, float z, float pitch, float distance) =>
                HighmarchSceneBuilder.View(name, joinManager, HighmarchSceneBuilder.OnLand(x, z, LandName), pitch, distance, 0.4f, "Awakening");
            Look("Valley", 4.2f, 18.2f, 13f, 25f);
            Look("Belvedere", 18f, 71.8f, 12f, 24f);
            Look("Brook", 3f, 97f, 16f, 26f);
            Look("Mill", 7.8f, 188.8f, 13f, 25f);
            Look("Coast", 28.5f, 253f, 13f, 29f);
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

        static void BuildTangleAtmosphere()
        {
            var root = new GameObject("Tangle Atmosphere").transform;

            // Violet mist in the ravine, over the river (-9) and below the brook, where one walks (-4.4).
            var mist = root.gameObject.AddComponent<GorgeMist>();
            var mistSo = new SerializedObject(mist);
            mistSo.FindProperty("_color").colorValue = new Color(0.46f, 0.34f, 0.66f, 1f);
            mistSo.FindProperty("_top").floatValue = -7f;
            mistSo.FindProperty("_depth").floatValue = 6f;
            mistSo.ApplyModifiedPropertiesWithoutUndo();

            // Local violet network pools & warm village hearth pools driven into Echo/Toon.
            root.gameObject.AddComponent<LocalLampRig>();
            AddLamp(root, "Plaza Seal Glow", new Vector3(0f, 1.2f, 0f), new Color(0.85f, 0.6f, 1.4f), 8f);
            AddLamp(root, "Pear Root Glow", new Vector3(-5.2f, 1.4f, 1.2f), new Color(0.8f, 0.55f, 1.35f), 7f);
            AddLamp(root, "Death Tree Glow", new Vector3(0f, 1.8f, 88f), new Color(0.9f, 0.62f, 1.45f), 9f);
            AddLamp(root, "Village Hearth", new Vector3(20.4f, 1.2f, 139f), new Color(1.6f, 0.95f, 0.42f), 9f);
            AddLamp(root, "Village Stall Lamp", new Vector3(8.7f, 1.8f, 128.9f), new Color(1.45f, 0.9f, 0.45f), 8f);
            AddLamp(root, "Mill Ring Glow", new Vector3(13f, 1.4f, 208f), new Color(0.85f, 0.58f, 1.4f), 11f);
            Color warmLantern = new Color(1.48f, 0.92f, 0.44f);
            foreach ((string name, Vector3 at) in Lanterns)
            {
                AddLamp(root, name, at, warmLantern, 8.5f);
            }

            AddLamp(root, "Brook Fire", new Vector3(-15.7f, -3.6f, 105.2f), new Color(1.7f, 0.86f, 0.36f), 9f);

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

        /// <summary>One instance of a layout at the origin; what is see-through throws no shadow.</summary>
        internal static GameObject PlaceLayout(string path, string name)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = name;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.sharedMaterials.Any(material => material != null && material.renderQueue >= (int)RenderQueue.Transparent))
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            return instance;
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
    }
}
