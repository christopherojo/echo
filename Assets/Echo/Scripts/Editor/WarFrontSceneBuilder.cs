using System.Collections.Generic;
using System.IO;
using Echo.Awakening;
using Echo.CameraRig;
using Echo.Level;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the First War Front, the stage after the mill (docs/production/tasks/003-stage-flow.md): two remembered
    /// armies charging across a ruined gate's field, the Silent Road along the cliffs and Saltcoast Overlook with its
    /// living sentry, through its gate the market (<see cref="SaltcoastMarketBuilder"/>), and past the salt gate the upper
    /// quay and the Guard-lord's court (<see cref="SaltcoastUpperBuilder"/>). Art from Art/Blender/Claude/WarFront and Soldiers; floors and rails are invisible and simple. The
    /// coordinates continue Awakening's, which ends at a landing in front of the same field
    /// (<see cref="PlaceApproach"/>) and travels here. Run with -executeMethod Echo.Editor.WarFrontSceneBuilder.Build.
    /// </summary>
    public static class WarFrontSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/WarFront.unity";
        const string FieldSource = "Art/Blender/Claude/WarFront";
        public const string FieldFolder = "Assets/Echo/Art/Environments/WarFront";
        const string SoldierSource = "Art/Blender/Claude/Soldiers";
        public const string SoldierFolder = "Assets/Echo/Art/Characters/Soldiers";
        const string ClipsPath = SoldierFolder + "/Soldier_Animations.fbx";
        const string LevelConfigPath = "Assets/Echo/Config/WarFrontLevel.asset";
        const string TravelConfigPath = "Assets/Echo/Config/WarFrontTravel.asset";
        const string PictureSource = "Art/Blender/Claude/TravelCard";
        const string PictureFolder = "Assets/Echo/Art/UI/Travel";

        /// <summary>The party runs in from here; a wipe before the first checkpoint also returns here.</summary>
        public static readonly Vector3 SpawnPosition = new Vector3(13f, 0.05f, 225f);

        /// <summary>The Silent Road's far end, where the road is narrow enough that nobody walks past it.</summary>
        public static readonly Vector3 OverlookCheckpoint = new Vector3(10f, 0f, 288f);

        /// <summary>Beside the open gate, out of the way through it.</summary>
        public static readonly Vector3 SentryPosition = new Vector3(13.3f, 0f, 306f);

        /// <summary>The road in, the field, the Silent Road, its bend and Saltcoast Overlook (mill-to-saltcoast.json).</summary>
        static readonly Rect[] Floors =
        {
            Blockout.Area(9f, 17f, 219f, 228f),
            Blockout.Area(5f, 21f, 228f, 260f),
            Blockout.Area(9f, 17f, 260f, 274f),
            Blockout.Area(6f, 14f, 274f, 290f),
            Blockout.Area(2f, 18f, 290f, 307.2f),
            SaltcoastMarketBuilder.Passage,
            SaltcoastMarketBuilder.Street,
        };

        static readonly string[] Ground = { "WF_Land", "WF_Stones", "WF_Arch", "WF_Timber", "WF_Terrace", "WF_Lighthouse", "WF_GateWest", "WF_GateEast", "WF_Plants", "WF_Straw", "WF_Sea" };
        static readonly string[] Pieces = { "WF_BannerGold", "WF_BannerTide", "WF_Stakes", "WF_CartWheel", "WF_HouseA", "WF_HouseB", "WF_Ship" };
        static readonly string[] Approach = { "WF_Approach", "WF_ApproachPlants" };
        static readonly string[] BackdropShadowExclusions =
        {
            "WF_SculptedPlants", "WF_SculptedWater",
            "WF_Plants", "WF_Straw", "WF_Sea",
            "SM_Plants", "SM_GatePlants", "SM_Water", "SM_Town",
            "SL_Plants", "SL_Sea", "SL_Cliff", "SL_Town",
        };
        static readonly string[] InstancedFolders = { "Assets/Echo/Art/Environments/" };

        /// <summary>One rank inside its hit box: metres ahead of the middle (x) and to its right (y).</summary>
        static readonly Vector2[] Rank =
        {
            new Vector2(0.25f, 0f), new Vector2(-0.05f, 1.05f), new Vector2(-0.15f, -1.05f), new Vector2(-1.1f, 0.5f), new Vector2(-1.2f, -0.55f),
        };

        [MenuItem("Echo/Build War Front")]
        public static void Build()
        {
            ImportField();
            ImportSoldiers();
            SaltcoastMarketBuilder.Import();
            TideLockSceneBuilder.Import();
            SaltcoastUpperBuilder.Import();
            SculptedEarlyLandBuilder.ImportWarFront();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            var field = new GameObject("War Front Field").transform;
            foreach (string module in Ground)
            {
                PlaceGround(module, field);
            }

            var pieces = new GameObject("War Front Pieces");
            PlacePieces(pieces.transform, _ => true);
            SculptedEarlyLandBuilder.PlaceWarFront();
            SculptedEarlyLandBuilder.HideLegacyWarFrontGround(field.gameObject);
            Transform town = new GameObject("Saltcoast Market").transform;
            var goods = new GameObject("Saltcoast Market Pieces");
            SaltcoastMarketBuilder.Place(town, goods.transform);
            Transform collision = new GameObject("War Front Collision").transform;
            BuildCollision(collision);
            SceneryCollision.Add(new[] { pieces, goods });
            var scenery = new List<Object> { field, pieces.transform, goods.transform };
            scenery.AddRange(SaltcoastMarketBuilder.MayHide(town));
            scenery.AddRange(SaltcoastUpperBuilder.Build(joinManager, hud, assets));
            TutorialStretchBuilder.FadeOccluders(joinManager, scenery);

            BuildFront(joinManager);
            BuildSentry(joinManager, hud);
            SaltcoastMarketBuilder.BuildPeople(joinManager);
            CreateCheckpoint(joinManager, "Overlook Checkpoint", OverlookCheckpoint, 0);
            CreateCheckpoint(joinManager, "Market Checkpoint", SaltcoastMarketBuilder.Checkpoint, 1);
            BuildCoastAtmosphereAndNotes(joinManager, hud);
            hud.AddComponent<Echo.UI.SceneFadeIn>();
            AtmosphereBuilder.ApplyCoast();
            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] War Front scene written to {ScenePath}");
        }

        static void OptimizeScene(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            Transform[] rootTransforms = System.Array.ConvertAll(roots, go => go.transform);
            int shadowsOff = ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            int instanced = ScenePerfOptimizer.EnableGpuInstancing(rootTransforms, InstancedFolders);
            int deduped = ScenePerfOptimizer.DeduplicateIdenticalMaterials(rootTransforms);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            int batched = 0;
            foreach (Transform root in rootTransforms)
            {
                batched += ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots);
            }

            Debug.Log($"[EchoPerf] WarFront optimized: shadowsOff={shadowsOff}, dedupedMatSlots={deduped}, instancedMats={instanced}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static void BuildCoastAtmosphereAndNotes(PlayerJoinManager joinManager, GameObject hud)
        {
            var root = new GameObject("WarFront Atmosphere").transform;

            // Sea-air mist below the War Front headland drop.
            var mist = root.gameObject.AddComponent<GorgeMist>();
            var mistSo = new SerializedObject(mist);
            mistSo.FindProperty("_color").colorValue = new Color(0.46f, 0.68f, 0.8f, 1f);
            mistSo.FindProperty("_top").floatValue = -3.8f;
            mistSo.FindProperty("_depth").floatValue = 5.5f;
            mistSo.ApplyModifiedPropertiesWithoutUndo();

            // Gentle coastal wind motes following the camera.
            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            if (cam != null)
            {
                ParticleSystem breeze = HighmarchSceneBuilder.Flakes("Coast Breeze", cam.transform, 18f,
                    new ParticleSystem.MinMaxCurve(0.04f, 0.09f),
                    new ParticleSystem.MinMaxCurve(0.9f, 1.8f),
                    new ParticleSystem.MinMaxCurve(-0.12f, 0.15f));
                ParticleSystem.MainModule main = breeze.main;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.92f, 0.96f, 1f, 0.45f), new Color(0.84f, 0.92f, 0.98f, 0.35f));
            }

            // Saltcoast Overlook vista framing: tilts up to frame the harbour, Market, and headland across the water.
            SharedCameraRig rig = Object.FindAnyObjectByType<SharedCameraRig>();
            if (rig != null)
            {
                var overlookCfg = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>("Assets/Echo/Config/WarFrontOverlook.asset", created =>
                {
                    created.Inner = 4.5f;
                    created.Outer = 10.5f;
                    created.Pitch = 16f;
                    created.Distance = 24f;
                    created.Below = 0.22f;
                    created.ClearAir = 35f;
                    created.Smoothing = 0.55f;
                });

                var vista = new GameObject("Saltcoast Overlook Vista");
                vista.transform.SetParent(root, false);
                vista.transform.position = new Vector3(10f, 0f, 297f);
                var overlook = vista.AddComponent<CameraOverlook>();
                var overSo = new SerializedObject(overlook);
                overSo.FindProperty("_joinManager").objectReferenceValue = joinManager;
                overSo.FindProperty("_rig").objectReferenceValue = rig;
                overSo.FindProperty("_config").objectReferenceValue = overlookCfg;
                overSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Local lamp rig + walk-through visual EchoVignettes (pure visual storytelling — zero prose text).
            root.gameObject.AddComponent<LocalLampRig>();
            Material memoryMat = AwakeningSceneBuilder.MemoryMaterial();
            AwakeningSceneBuilder.AddVignette(root, "War Front Banner Vignette", new Vector3(13f, 0.1f, 231f), EchoVignette.VignetteKind.ShatteredCrown,
                joinManager, memoryMat, 7.5f, new Color(0.76f, 0.56f, 1f), new Color(1f, 0.84f, 0.45f), 9f);
            AwakeningSceneBuilder.AddVignette(root, "Saltcoast Overlook Vignette", new Vector3(10f, 0.2f, 297f), EchoVignette.VignetteKind.CrownShard,
                joinManager, memoryMat, 7.5f, new Color(0.74f, 0.62f, 1f), new Color(1f, 0.9f, 0.56f), 9.5f);
        }

        // ---- Shared with the end of Awakening ---------------------------------------------------------------------

        internal static void ImportField()
        {
            ArenaSceneBuilder.EnsureFolder(FieldFolder);
            var materials = new Dictionary<string, Material>
            {
                ["WF_painted"] = MillToSaltcoastBuilder.PaintedMaterial("WF_painted", outlined: true, FieldFolder),
                ["WF_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("WF_leafy", outlined: false, FieldFolder),
                ["WF_sea"] = MillToSaltcoastBuilder.ModelMaterial("WF_sea", "Echo/Water", FieldFolder),
            };
            materials["WF_sea"].SetColor("_Deep", new Color(0.13f, 0.45f, 0.56f));
            materials["WF_sea"].SetColor("_Bright", new Color(0.3f, 0.66f, 0.72f));
            foreach (string[] set in new[] { Ground, Pieces, Approach })
            {
                foreach (string module in set)
                {
                    MillToSaltcoastBuilder.ImportModel($"{FieldSource}/FBX/{module}.fbx", $"{FieldFolder}/{module}.fbx", materials);
                }
            }
        }

        /// <summary>The field as seen from the mill's exit: the same ground, cut to fit against the court, and its nearest banners.</summary>
        internal static void PlaceApproach(Transform parent)
        {
            foreach (string module in Approach)
            {
                PlaceGround(module, parent);
            }

            PlacePieces(parent, piece => piece.z < 245f);
        }

        /// <summary>The way out of a stage, with its message at the top of the HUD.</summary>
        internal static StageExit CreateExit(Transform parent, PlayerJoinManager joinManager, GameObject hud, Rect area, string nextScene,
            Echo.Bosses.MillHareArena arena, string endText = "", StageTravelConfig travel = null)
        {
            var exit = new GameObject("Stage Exit").AddComponent<StageExit>();
            exit.transform.SetParent(parent, false);
            exit.transform.position = new Vector3(area.center.x, 0f, area.center.y);
            var serialized = new SerializedObject(exit);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = travel != null ? travel : TravelConfig(TravelConfigPath);
            serialized.FindProperty("_area").rectValue = area;
            serialized.FindProperty("_nextScene").stringValue = nextScene;
            serialized.FindProperty("_arena").objectReferenceValue = arena;
            serialized.FindProperty("_endText").stringValue = endText;
            serialized.FindProperty("_message").objectReferenceValue = CreateCaption(hud.transform, "Stage Exit Message", 1f, -150f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return exit;
        }

        /// <summary>One centred line of the HUD, <paramref name="offset"/> from the top (1) or bottom (0) edge. Hidden until used.</summary>
        internal static Echo.UI.Caption CreateCaption(Transform hud, string name, float edge, float offset)
        {
            Image strip = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            strip.transform.SetParent(hud, false);
            strip.color = new Color(0.09f, 0.06f, 0.1f, 0.72f);
            strip.raycastTarget = false;
            RectTransform place = strip.rectTransform;
            place.anchorMin = place.anchorMax = place.pivot = new Vector2(0.5f, edge);
            place.anchoredPosition = new Vector2(0f, offset);

            Text caption = new GameObject("Words", typeof(RectTransform)).AddComponent<Text>();
            caption.transform.SetParent(strip.transform, false);
            caption.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            caption.fontSize = 36;
            caption.fontStyle = FontStyle.Bold;
            caption.alignment = TextAnchor.MiddleCenter;
            caption.color = new Color(1f, 0.96f, 0.88f);
            caption.raycastTarget = false;
            caption.rectTransform.sizeDelta = new Vector2(1400f, 80f);

            var line = strip.gameObject.AddComponent<Echo.UI.Caption>();
            var serialized = new SerializedObject(line);
            serialized.FindProperty("_text").objectReferenceValue = caption;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            strip.gameObject.SetActive(false);
            return line;
        }

        /// <param name="stage">Folder of the picture and its road, for every stage after the first. The runners are the same.</param>
        internal static StageTravelConfig TravelConfig(string path, string stage = "", string title = "")
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<StageTravelConfig>(path);
            string road = $"{stage}road.png";
            if (!File.Exists($"{PictureSource}/{road}"))
            {
                return config;
            }

            ArenaSceneBuilder.EnsureFolder(PictureFolder);
            if (stage.Length > 0)
            {
                ArenaSceneBuilder.EnsureFolder($"{PictureFolder}/{stage}".TrimEnd('/'));
                config.Title = title;
            }

            config.Picture = ImportPicture(road, 2048);
            var frames = new List<Texture2D>();
            for (int i = 0; File.Exists($"{PictureSource}/run_{i:00}.png"); i++)
            {
                frames.Add(ImportPicture($"run_{i:00}.png", 256));
            }

            config.Runner = frames.ToArray();
            config.Path = JsonUtility.FromJson<Road>(File.ReadAllText($"{PictureSource}/{stage}road.json")).path;
            EditorUtility.SetDirty(config);
            return config;
        }

        [System.Serializable]
        sealed class Road
        {
            public Vector3[] path;
        }

        static Texture2D ImportPicture(string file, int size)
        {
            string path = $"{PictureFolder}/{file}";
            File.Copy($"{PictureSource}/{file}", path, true);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.GUI;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = size;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---- The field --------------------------------------------------------------------------------------------

        internal static void PlaceGround(string module, Transform parent, string folder = FieldFolder)
        {
            GameObject placed = MillToSaltcoastBuilder.Place(module, parent, Vector3.zero, 0f, folder);
            if (placed == null)
            {
                return;
            }

            // Grass, straw and water light up but cast nothing: their shadows only make noise.
            bool casts = !module.Contains("Plants") && module != "WF_Straw" && module != "WF_Sea" && module != "SM_Water";
            foreach (Renderer renderer in placed.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.gameObject.isStatic = true;
            }
        }

        [System.Serializable]
        sealed class Placement
        {
            public Piece[] pieces;
        }

        [System.Serializable]
        internal sealed class Piece
        {
            public string kind;
            public float x;
            public float y;
            public float z;
            public float yaw;
            public float pitch;
            public float roll;
            public float scale = 1f;
        }

        internal static void PlacePieces(Transform parent, System.Predicate<Piece> wanted, string source = FieldSource, string folder = FieldFolder)
        {
            foreach (Piece piece in JsonUtility.FromJson<Placement>(File.ReadAllText($"{source}/placement.json")).pieces)
            {
                if (!wanted(piece))
                {
                    continue;
                }

                GameObject placed = MillToSaltcoastBuilder.Place(piece.kind, parent, new Vector3(piece.x, piece.y, piece.z), piece.yaw, folder);
                if (placed != null)
                {
                    placed.transform.rotation = Quaternion.Euler(piece.pitch, piece.yaw, piece.roll);
                    placed.transform.localScale *= piece.scale;
                }
            }
        }

        static void BuildCollision(Transform collision)
        {
            foreach (Rect floor in Floors)
            {
                Blockout.Floor(collision, floor);
            }

            Blockout.Outline(collision, Floors, null, SaltcoastMarketBuilder.Steps);
            SaltcoastMarketBuilder.BuildCollision(collision);

            // The ruined gate: open between its jambs, with the stumps of its outer posts in front.
            Blockout.Solid(collision, "Gate West", Blockout.Area(5f, 9.05f, 257.1f, 260f));
            Blockout.Solid(collision, "Gate East", Blockout.Area(16.95f, 21f, 257.1f, 260f));
            Blockout.Solid(collision, "Stump West", Blockout.Area(5.4f, 6.6f, 255.75f, 256.85f));
            Blockout.Solid(collision, "Stump East", Blockout.Area(19.5f, 20.7f, 255.75f, 256.85f));

            // Oil jars on the overlook.
            Blockout.Solid(collision, "Jars East", Blockout.Area(16.4f, 18f, 302.8f, 304.9f), 1.2f);
            Blockout.Solid(collision, "Jar West", Blockout.Area(2f, 3.6f, 303.5f, 304.3f), 1.2f);
        }

        /// <param name="configPath">Decides how near is near enough. The default suits the wide road and the market's steps.</param>
        internal static void CreateCheckpoint(PlayerJoinManager joinManager, string name, Vector3 position, int order, string configPath = LevelConfigPath, float radius = 4.5f, bool again = false)
        {
            bool made = AssetDatabase.LoadAssetAtPath<LevelConfig>(configPath) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<LevelConfig>(configPath);
            if (made)
            {
                config.CheckpointRadius = radius;
                EditorUtility.SetDirty(config);
            }

            var checkpoint = new GameObject(name).AddComponent<Checkpoint>();
            checkpoint.transform.position = position;
            var serialized = new SerializedObject(checkpoint);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_order").intValue = order;
            serialized.FindProperty("_again").boolValue = again;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- Soldiers ---------------------------------------------------------------------------------------------

        static void ImportSoldiers()
        {
            ArenaSceneBuilder.EnsureFolder(SoldierFolder);
            Material sentry = MillToSaltcoastBuilder.PaintedMaterial("SD_painted", outlined: true, SoldierFolder);
            sentry.SetFloat("_OutlineWidth", 0.006f);
            ImportPerson(SoldierSource, SoldierFolder, "FrontGold", "SD", MemoryOf("MemoryGold", new Color(0.72f, 0.34f, 0.05f), new Color(1f, 0.83f, 0.42f), new Color(1f, 0.86f, 0.5f)));
            ImportPerson(SoldierSource, SoldierFolder, "FrontTide", "SD", MemoryOf("MemoryTide", new Color(0.08f, 0.2f, 0.55f), new Color(0.55f, 0.82f, 1f), new Color(0.6f, 0.85f, 1f)));
            ImportPerson(SoldierSource, SoldierFolder, "Sentry", "SD", sentry);
            ImportPersonClips($"{SoldierSource}/Soldier_Animations.fbx", ClipsPath);
        }

        internal static void ImportPersonClips(string source, string destination)
        {
            if (File.Exists(source))
            {
                File.Copy(source, destination, true);
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceUpdate);
            }

            if (File.Exists(destination))
            {
                TutorialStretchBuilder.ImportClips(destination, loop: false);
            }
        }

        static Material MemoryOf(string name, Color deep, Color bright, Color rim)
        {
            Material material = MillToSaltcoastBuilder.ModelMaterial(name, "Echo/Memory", SoldierFolder);
            material.SetColor("_Deep", deep);
            material.SetColor("_Bright", bright);
            material.SetColor("_Rim", rim);
            material.SetFloat("_Alpha", 0.8f);
            material.SetFloat("_RimStrength", 0.7f);
            return material;
        }

        /// <summary>One of my people, all in one material; <paramref name="prefix"/> starts its material names in Blender.</summary>
        internal static void ImportPerson(string source, string folder, string name, string prefix, Material material)
        {
            string path = $"{folder}/{name}.fbx";
            MillToSaltcoastBuilder.ImportModel($"{source}/{name}.fbx", path,
                new Dictionary<string, Material> { [prefix + "_painted"] = material, [prefix + "_echo"] = material });
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            importer.importAnimation = false;
            importer.SaveAndReimport();
        }

        static AnimationClip Clip(string name) => Clip(ClipsPath, name);

        internal static AnimationClip Clip(string path, string name)
        {
            foreach (AnimationClip clip in TutorialStretchBuilder.LoadClips(path))
            {
                if (clip.name == name)
                {
                    return clip;
                }
            }

            Debug.LogError($"[Echo] {path} has no clip called {name}.");
            return null;
        }

        static Animator PlaceSoldier(string name, Transform parent, Vector3 localPosition, bool shadows) =>
            PlacePerson(SoldierFolder, name, parent, localPosition, shadows, Clip("Ready"));

        /// <summary>
        /// Someone with a bare Animator, checked against one of their clips: a renamed bone would leave them standing still.
        /// </summary>
        internal static Animator PlacePerson(string folder, string name, Transform parent, Vector3 localPosition, bool shadows, AnimationClip check)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{name}.fbx");
            // Exported facing -Z, like the memories: turned on a wrapper the clips never touch.
            var axis = new GameObject(name + " Axis").transform;
            axis.SetParent(parent, false);
            axis.localPosition = localPosition;
            axis.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, axis);
            instance.name = name;
            var animator = instance.GetComponent<Animator>();
            if (animator == null)
            {
                animator = instance.AddComponent<Animator>();
            }

            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (renderer is SkinnedMeshRenderer skin)
                {
                    skin.updateWhenOffscreen = true;
                }
            }

            foreach (EditorCurveBinding binding in check != null ? AnimationUtility.GetCurveBindings(check) : new EditorCurveBinding[0])
            {
                if (binding.path.Length > 0 && instance.transform.Find(binding.path) == null)
                {
                    Debug.LogError($"[Echo] {name} has no bone at {binding.path}; its animations will not play.");
                    break;
                }
            }

            return animator;
        }

        static void BuildFront(PlayerJoinManager joinManager)
        {
            (string army, float z, float from, float to, float delay)[] bands = { ("Gold", 238f, 5f, 21f, 0f), ("Tide", 250f, 21f, 5f, 2.4f) };
            var front = new GameObject("First War Front").AddComponent<WarFront>();
            var serialized = new SerializedObject(front);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_ready").objectReferenceValue = Clip("Ready");
            serialized.FindProperty("_charge").objectReferenceValue = Clip("Charge");
            SerializedProperty list = serialized.FindProperty("_strips");
            list.arraySize = bands.Length;
            Mesh chevron = Chevron();
            for (int i = 0; i < bands.Length; i++)
            {
                (string army, float z, float from, float to, float delay) = bands[i];
                Quaternion heading = Quaternion.LookRotation(new Vector3(Mathf.Sign(to - from), 0f, 0f));
                var formation = new GameObject($"{army} Rank").transform;
                formation.SetParent(front.transform, false);
                formation.SetPositionAndRotation(new Vector3(from, 0f, z), heading);
                var soldiers = new List<Object>();
                foreach (Vector2 spot in Rank)
                {
                    soldiers.Add(PlaceSoldier($"Front{army}", formation, new Vector3(spot.y, 0f, spot.x), shadows: false));
                }

                formation.gameObject.SetActive(false);

                // Which way they will come: arrows along the strip, lit one after another through the warning.
                var arrows = new List<Object>();
                Material light = AssetDatabase.LoadAssetAtPath<Material>($"{SoldierFolder}/Memory{army}.mat");
                const int count = 6;
                for (int k = 0; k < count; k++)
                {
                    var arrow = new GameObject($"{army} Arrow {k + 1}", typeof(MeshFilter), typeof(MeshRenderer));
                    arrow.transform.SetParent(front.transform, false);
                    arrow.transform.SetPositionAndRotation(new Vector3(Mathf.Lerp(from, to, (k + 0.75f) / (count + 0.5f)), 0.07f, z), heading);
                    arrow.GetComponent<MeshFilter>().sharedMesh = chevron;
                    var renderer = arrow.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = light;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    arrows.Add(renderer);
                }

                SerializedProperty strip = list.GetArrayElementAtIndex(i);
                strip.FindPropertyRelative("Z").floatValue = z;
                strip.FindPropertyRelative("Depth").floatValue = 3f;
                strip.FindPropertyRelative("FromX").floatValue = from;
                strip.FindPropertyRelative("ToX").floatValue = to;
                strip.FindPropertyRelative("Delay").floatValue = delay;
                strip.FindPropertyRelative("Formation").objectReferenceValue = formation;
                TutorialStretchBuilder.SetArray(strip.FindPropertyRelative("Soldiers"), soldiers);
                TutorialStretchBuilder.SetArray(strip.FindPropertyRelative("Arrows"), arrows);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A broad flat arrowhead pointing +Z, 2.3 m across.</summary>
        internal static Mesh Chevron()
        {
            const string path = FieldFolder + "/ChargeArrow.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made)
            {
                mesh = new Mesh();
            }

            const float half = 1.15f, reach = 0.75f, thick = 0.42f;
            mesh.Clear();
            mesh.vertices = new[]
            {
                new Vector3(-half, 0f, -reach * 0.5f - thick * 0.5f), new Vector3(-half, 0f, -reach * 0.5f + thick * 0.5f),
                new Vector3(0f, 0f, reach * 0.5f - thick * 0.5f), new Vector3(0f, 0f, reach * 0.5f + thick * 0.5f),
                new Vector3(half, 0f, -reach * 0.5f - thick * 0.5f), new Vector3(half, 0f, -reach * 0.5f + thick * 0.5f),
            };
            mesh.triangles = new[] { 0, 1, 3, 0, 3, 2, 2, 3, 5, 2, 5, 4 };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white, Color.white, Color.white };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (made)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }

            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        internal static void MakeSolid(GameObject person)
        {
            var solid = person.AddComponent<CapsuleCollider>();
            solid.center = new Vector3(0f, 1f, 0f);
            solid.radius = 0.4f;
            solid.height = 2f;
        }

        static void BuildSentry(PlayerJoinManager joinManager, GameObject hud)
        {
            // Looking out to sea until the party arrives.
            var sentry = new GameObject("Saltcoast Sentry").transform;
            sentry.SetPositionAndRotation(SentryPosition, Quaternion.LookRotation(Vector3.left));
            Animator animator = PlaceSoldier("Sentry", sentry, Vector3.zero, shadows: true);
            MakeSolid(sentry.gameObject);

            var cue = sentry.gameObject.AddComponent<SentryCue>();
            var serialized = new SerializedObject(cue);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_sentry").objectReferenceValue = sentry;
            serialized.FindProperty("_subtitle").objectReferenceValue = CreateCaption(hud.transform, "Subtitle", 0f, 210f);
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            serialized.FindProperty("_watch").objectReferenceValue = Clip("Watch");
            serialized.FindProperty("_notice").objectReferenceValue = Clip("Notice");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
