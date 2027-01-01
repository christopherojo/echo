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
    /// Generates the First War Front, the stage after the mill (docs/production/tasks/003-stage-flow.md): a walk without a
    /// fight over the downs, from whose brow the front is seen, and through the army's old camp down to it; two remembered
    /// armies charging across a ruined gate's field, the Silent Road along the cliffs and Saltcoast Overlook with its
    /// living sentry, through its gate the market (<see cref="SaltcoastMarketBuilder"/>), and past the salt gate the upper
    /// quay and the Guard-lord's court. The land under all of it, from the walk to the way on, is one model that
    /// <see cref="SaltcoastUpperBuilder"/> puts out. The soldiers on the field are <see cref="WarFrontArmyBuilder"/>'s. The gate's
    /// pieces come from Art/Blender/Claude/WarFront and Soldiers. The coordinates continue Awakening's. Run with -executeMethod
    /// Echo.Editor.WarFrontSceneBuilder.Build.
    /// </summary>
    public static class WarFrontSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/WarFront.unity";
        const string FieldSource = "Art/Blender/Claude/WarFront";
        public const string FieldFolder = "Assets/Echo/Art/Environments/WarFront";
        const string SoldierSource = "Art/Blender/Claude/Soldiers";
        public const string SoldierFolder = "Assets/Echo/Art/Characters/Soldiers";
        internal const string ClipsPath = SoldierFolder + "/Soldier_Animations.fbx";
        const string LevelConfigPath = "Assets/Echo/Config/WarFrontLevel.asset";
        const string PictureSource = "Art/Blender/Claude/TravelCard";
        const string PictureFolder = "Assets/Echo/Art/UI/Travel";

        /// <summary>The party comes in here, a walk of half a minute before the front.</summary>
        public static readonly Vector3 SpawnPosition = new Vector3(-12f, 4.15f, 92f);

        /// <summary>The muster ground before the first strip, as wide as the way there: a fall at the front doesn't cost the walk.</summary>
        public static readonly Vector3 MusterCheckpoint = new Vector3(13f, 0f, 222f);
        const string MusterConfigPath = "Assets/Echo/Config/WarFrontMuster.asset";

        /// <summary>The Silent Road's far end, where the road is narrow enough that nobody walks past it.</summary>
        public static readonly Vector3 OverlookCheckpoint = new Vector3(10f, 0f, 288f);

        /// <summary>Beside the open gate, out of the way through it.</summary>
        public static readonly Vector3 SentryPosition = new Vector3(13.3f, 0f, 306f);

        /// <summary>Saltcoast Overlook, the last of the land before the market's gate.</summary>
        static readonly Rect Overlook = Blockout.Area(-1.5f, 21.5f, 288f, 307.2f);

        /// <summary>The market's own floors; everywhere else people walk on the land itself.</summary>
        static readonly Rect[] Floors = { SaltcoastMarketBuilder.Passage, SaltcoastMarketBuilder.Street };

        /// <summary>What still stands of the old field: the ruined gate, and the lighthouse out at sea.</summary>
        static readonly string[] Ground = { "WF_Arch", "WF_Lighthouse", "WF_GateWest", "WF_GateEast" };
        static readonly string[] Pieces = { "WF_BannerGold", "WF_BannerTide", "WF_Stakes", "WF_CartWheel", "WF_HouseA", "WF_HouseB", "WF_Ship" };
        static readonly string[] BackdropShadowExclusions =
        {
            "SM_Plants", "SM_GatePlants", "SM_Town",
            "SC2_Plants", "SC2_Pave", "SC2_Sea", "SC2_Far", "SC2_Town", "SC2_RockC",
            // With this sun the southern and middle ground throws no shadow on any way, the street hardly more than its own
            // curbs', and what stands across the harbour or out at sea none that anybody sees.
            "SC2_GroundA", "SC2_GroundB", "SM_Street", "WF_House", "WF_Ship", "WF_Lighthouse",
        };
        static readonly string[] InstancedFolders =
        {
            "Assets/Echo/Art/Environments/Saltcoast/",
            "Assets/Echo/Art/Environments/SaltcoastLand2/",
            "Assets/Echo/Art/Environments/SaltcoastMarket/",
            "Assets/Echo/Art/Environments/TideLock/",
            "Assets/Echo/Art/Characters/Saltcoast/",
        };

        /// <summary>One rank inside its hit box: metres ahead of the middle (x) and to its right (y) — 7 spear soldiers per rank (PT-23).</summary>
        internal static readonly Vector2[] Rank =
        {
            new Vector2(0.32f, 0f),
            new Vector2(0.05f, 0.92f),
            new Vector2(-0.02f, -0.92f),
            new Vector2(-0.52f, 0.45f),
            new Vector2(-0.58f, -0.48f),
            new Vector2(-1.05f, 1.02f),
            new Vector2(-1.10f, -1.00f),
        };

        [MenuItem("Echo/Build War Front")]
        public static void Build()
        {
            ImportField();
            ImportSoldiers();
            WarFrontArmyBuilder.Import();
            SaltcoastMarketBuilder.Import();
            TideLockSceneBuilder.Import();
            SaltcoastUpperBuilder.Import();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            // Before anything that brings a lamp of its own: the look goes to whichever light the scene has.
            AtmosphereBuilder.ApplyCoast();

            SaltcoastUpperBuilder.BuildLand(); // first: what comes after it stands on it
            var field = new GameObject("War Front Field").transform;
            foreach (string module in Ground)
            {
                PlaceGround(module, field);
            }

            var pieces = new GameObject("War Front Pieces");
            PlacePieces(pieces.transform, _ => true);
            MoveToTheCoast(pieces.transform);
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

            WarFrontArmyBuilder.BuildFront(joinManager);
            WarFrontArmyBuilder.PostGuards(joinManager);
            SaltcoastMarketBuilder.BuildPeople(joinManager);
            BuildOceanHazard(joinManager);
            CreateCheckpoint(joinManager, "Muster Checkpoint", MusterCheckpoint, 0, MusterConfigPath, radius: 9.5f);
            // Overlook first checkpoint removed per PT-23 (zero-threat stretch); Market + Post-Customs checkpoints remain.
            CreateCheckpoint(joinManager, "Market Checkpoint", SaltcoastMarketBuilder.Checkpoint, 1);
            BuildCoastAtmosphereAndNotes(joinManager, hud);
            hud.AddComponent<Echo.UI.SceneFadeIn>();
            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene);
            MoveDoorBuilder.BuildBoard(joinManager);
            LamplighterStages.WarFront(joinManager);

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

                Vista("Saltcoast Overlook Vista", new Vector3(10f, 0f, 297f), overlookCfg);

                // On the walk's brow: the two armies, the gate and the sea behind them, seen from afar.
                Vista("Brow Vista", new Vector3(-4f, 10.5f, 154f), ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>("Assets/Echo/Config/WarFrontBrow.asset", created =>
                {
                    created.Inner = 5f;
                    created.Outer = 11f;
                    created.Pitch = 13f;
                    created.Distance = 25f;
                    created.Below = 0.36f;
                    created.ClearAir = 120f; // the gate is 130 m away: a third haze, not half
                    created.Smoothing = 0.55f;
                }));

                void Vista(string name, Vector3 at, OverlookConfig config)
                {
                    var vista = new GameObject(name);
                    vista.transform.SetParent(root, false);
                    vista.transform.position = at;
                    var overSo = new SerializedObject(vista.AddComponent<CameraOverlook>());
                    overSo.FindProperty("_joinManager").objectReferenceValue = joinManager;
                    overSo.FindProperty("_rig").objectReferenceValue = rig;
                    overSo.FindProperty("_config").objectReferenceValue = config;
                    overSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Local lamp rig (confusing opening & overlook placeholder EchoVignettes removed per PT-23).
            root.gameObject.AddComponent<LocalLampRig>();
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
            foreach (string[] set in new[] { Ground, Pieces })
            {
                foreach (string module in set)
                {
                    MillToSaltcoastBuilder.ImportModel($"{FieldSource}/FBX/{module}.fbx", $"{FieldFolder}/{module}.fbx", materials);
                }
            }
        }

        /// <summary>
        /// The way out of a stage, over the road that belongs to the next one. What it has to say it shows as a picture of its
        /// own; <paramref name="hud"/> and <paramref name="endText"/> are not used any more.
        /// </summary>
        internal static StageExit CreateExit(Transform parent, PlayerJoinManager joinManager, GameObject hud, Rect area, string nextScene,
            Echo.Bosses.MillHareArena arena, string endText = "", StageTravelConfig travel = null)
        {
            var exit = new GameObject("Stage Exit").AddComponent<StageExit>();
            exit.transform.SetParent(parent, false);
            exit.transform.position = new Vector3(area.center.x, 0f, area.center.y);
            var serialized = new SerializedObject(exit);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = travel != null ? travel : JourneyBuilder.TravelTo(nextScene);
            serialized.FindProperty("_area").rectValue = area;
            serialized.FindProperty("_nextScene").stringValue = nextScene;
            serialized.FindProperty("_arena").objectReferenceValue = arena;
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

        /// <summary>
        /// The road to a stage: its picture and way, or the War Front's as long as that stage has none of its own yet. The
        /// silhouettes are the same everywhere, and so is how they run (<see cref="StageTravelConfig.RunAt"/>).
        /// </summary>
        /// <param name="stage">Folder of the picture and its road, with a slash; empty for the first.</param>
        /// <param name="title">Not shown any more.</param>
        internal static StageTravelConfig TravelConfig(string path, string stage = "", string title = "")
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<StageTravelConfig>(path);
            if (!File.Exists($"{PictureSource}/{stage}road.png") || !File.Exists($"{PictureSource}/{stage}road.json"))
            {
                stage = "";
            }

            ArenaSceneBuilder.EnsureFolder(PictureFolder);
            if (stage.Length > 0)
            {
                ArenaSceneBuilder.EnsureFolder($"{PictureFolder}/{stage}".TrimEnd('/'));
            }

            config.Picture = ImportPicture($"{stage}road.png", 2048);
            config.Runner = ImportFrames("run");
            config.Standing = ImportFrames("stand");
            config.Path = JsonUtility.FromJson<Road>(File.ReadAllText($"{PictureSource}/{stage}road.json")).path;
            EditorUtility.SetDirty(config);
            return config;
        }

        static Texture2D[] ImportFrames(string name)
        {
            var frames = new List<Texture2D>();
            for (int i = 0; File.Exists($"{PictureSource}/{name}_{i:00}.png"); i++)
            {
                frames.Add(ImportPicture($"{name}_{i:00}.png", 512));
            }

            return frames.ToArray();
        }

        [System.Serializable]
        sealed class Road
        {
            public Vector3[] path;
        }

        static Texture2D ImportPicture(string file, int size)
        {
            return InterfaceKitBuilder.ImportPicture($"{PictureSource}/{file}", $"{PictureFolder}/{file}", size);
        }

        // ---- The field --------------------------------------------------------------------------------------------

        internal static void PlaceGround(string module, Transform parent, string folder = FieldFolder)
        {
            GameObject placed = MillToSaltcoastBuilder.Place(module, parent, Vector3.zero, 0f, folder);
            if (placed == null)
            {
                return;
            }

            // Grass and water light up but cast nothing: their shadows only make noise.
            bool casts = !module.Contains("Plants") && !module.EndsWith("Sea");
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

        /// <summary>
        /// The far houses and ships, which Awakening's end sees from the same list of places: here the ships lie on the coast's
        /// one sea, clear of its cliffs, and the houses a little further up the hill, as solid as they look.
        /// </summary>
        static void MoveToTheCoast(Transform pieces)
        {
            foreach (Transform piece in pieces)
            {
                Vector3 at = piece.position;
                if (piece.name.StartsWith("WF_Ship"))
                {
                    piece.position = new Vector3(at.x - 16f, SaltcoastUpperBuilder.SeaHeight, at.z);
                }
                else if (piece.name.StartsWith("WF_House"))
                {
                    piece.position = at + new Vector3(1.5f, 0.6f, 0f);
                    foreach (MeshFilter filter in piece.GetComponentsInChildren<MeshFilter>())
                    {
                        var box = filter.gameObject.AddComponent<BoxCollider>();
                        box.center = filter.sharedMesh.bounds.center;
                        box.size = filter.sharedMesh.bounds.size;
                    }
                }
            }
        }

        static void BuildCollision(Transform collision)
        {
            foreach (Rect floor in Floors)
            {
                Blockout.Floor(collision, floor);
            }

            Blockout.Outline(collision, Floors, Overlook, SaltcoastMarketBuilder.Steps);

            // Beside the market's gate the land's own rail stops where the street begins.
            Blockout.Edge(collision, Blockout.Area(SaltcoastMarketBuilder.Street.xMin - 0.4f, SaltcoastMarketBuilder.Street.xMax + 0.4f, Overlook.yMin, Overlook.yMax), Overlook.yMax,
                new[] { new Vector2(SaltcoastMarketBuilder.Passage.xMin, SaltcoastMarketBuilder.Passage.xMax) });
            SaltcoastMarketBuilder.BuildCollision(collision);

            // The ruined gate: open between its jambs, with the stumps of its outer posts in front.
            Blockout.Solid(collision, "Gate West", Blockout.Area(3.6f, 9.05f, 257.1f, 260f));
            Blockout.Solid(collision, "Gate East", Blockout.Area(16.95f, 22.4f, 257.1f, 260f));
            Blockout.Solid(collision, "Stump West", Blockout.Area(5.4f, 6.6f, 255.75f, 256.85f));
            Blockout.Solid(collision, "Stump East", Blockout.Area(19.5f, 20.7f, 255.75f, 256.85f));

            // The rail along the market's east quay (x ~ 18) is a low walk curb, so that players can jump into the lethal deep
            // water on purpose (PT-25) while walking stays grounded.
            foreach (BoxCollider box in collision.GetComponentsInChildren<BoxCollider>())
            {
                if (!box.name.Contains("Rail"))
                {
                    continue;
                }

                Vector3 pos = box.transform.position;
                if (pos.x > 17.6f && pos.z >= 308.5f && pos.z <= 333.5f)
                {
                    box.transform.position = new Vector3(pos.x, 0.46f, pos.z);
                    box.center = Vector3.zero;
                    box.size = new Vector3(box.size.x, 0.92f, box.size.z);
                }
            }

            // Oil jars on the overlook.
            Blockout.Solid(collision, "Jars East", Blockout.Area(19.4f, 21.4f, 304.7f, 306.7f), 1.2f);
            Blockout.Solid(collision, "Jars West", Blockout.Area(-1.3f, 0.7f, 305.3f, 307.2f), 1.2f);
        }

        /// <param name="configPath">Decides how near is near enough. The default suits the wide road and the market's steps.</param>
        internal static Checkpoint CreateCheckpoint(PlayerJoinManager joinManager, string name, Vector3 position, int order, string configPath = LevelConfigPath, float radius = 4.5f, bool again = false, MonoBehaviour after = null)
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
            serialized.FindProperty("_after").objectReferenceValue = after;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return checkpoint;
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
        internal static void ImportPerson(string source, string folder, string name, string prefix, Material material, Material light = null)
        {
            string path = $"{folder}/{name}.fbx";
            MillToSaltcoastBuilder.ImportModel($"{source}/{name}.fbx", path,
                new Dictionary<string, Material> { [prefix + "_painted"] = material, [prefix + "_echo"] = material, [prefix + "_glow"] = light != null ? light : material });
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

        internal static Animator PlaceSoldier(string name, Transform parent, Vector3 localPosition, bool shadows) =>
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

        static void BuildOceanHazard(PlayerJoinManager joinManager)
        {
            var hazard = new GameObject("Ocean Water Hazard").AddComponent<OceanWaterHazard>();
            var so = new SerializedObject(hazard);
            so.FindProperty("_joinManager").objectReferenceValue = joinManager;
            so.FindProperty("_splitZ").floatValue = 307f;
            so.FindProperty("_warFrontWaterY").floatValue = -1.35f; // one sea everywhere
            so.FindProperty("_saltcoastWaterY").floatValue = -1.35f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void MakeSolid(GameObject person)
        {
            var solid = person.AddComponent<CapsuleCollider>();
            solid.center = new Vector3(0f, 1f, 0f);
            solid.radius = 0.4f;
            solid.height = 2f;
        }
    }
}
