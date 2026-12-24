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
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the Old Capital finale stage (docs/design/levels/old-capital.md): the sunken capital mirrored in a still lake,
    /// the bluff approach, the Scales, King's Square, Hanging Garden, Round Bridge, the Hand, Night Walk, the grand Hall housing
    /// the Lantern Keeper final boss, and the Step of Choice ending.
    /// Run with -executeMethod Echo.Editor.OldCapitalSceneBuilder.Build.
    /// </summary>
    public static class OldCapitalSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/OldCapital.unity";
        public const string Stage = "OldCapital";
        const string Source = "Art/Blender/Claude/OldCapitalLand/FBX";
        const string Folder = "Assets/Echo/Art/Environments/OldCapitalLand";
        const string KeeperSource = "Art/Blender/Claude/LanternKeeper";
        const string KeeperFolder = "Assets/Echo/Art/Characters/LanternKeeper";
        const string KeeperClips = KeeperFolder + "/LanternKeeper_Animations.fbx";
        const string KeeperConfigPath = "Assets/Echo/Config/LanternKeeper.asset";
        const string LevelPath = "Assets/Echo/Config/OldCapitalLevel.asset";
        const string LandName = "Old Capital Land";

        /// <summary>Spawn inside the mouth of the hollow root looking out onto the broken bridge and mirror lake.</summary>
        public static readonly Vector3 SpawnPosition = new Vector3(3.0f, 20.85f, -20.0f);

        /// <summary>Grand Hall centre atop the crown's isle (from places.json).</summary>
        public static readonly Vector3 HallCentre = new Vector3(0f, 1.0f, 198f);
        public const float HallRadius = 18f;

        /// <summary>Celebratory finale message shown on the Step of Choice when the Lantern Keeper is defeated.</summary>
        public const string FinaleMessage = "The Lantern is quiet. Thank you for playing Echo.";

        static readonly string[] CoreModules =
        {
            "OC_Land", "OC_Bridge", "OC_Root", "OC_City", "OC_Night", "OC_Gold", "OC_Water", "OC_Sky",
            "OC_Isle", "OC_Ropes", "OC_Coil0", "OC_Coil1", "OC_Coil2",
            "OC_Pillar0", "OC_Pillar1", "OC_Pillar2", "OC_Pillar3", "OC_Pillar4",
            "OC_Gate0", "OC_Gate1", "OC_Gate2", "OC_Gate3", "OC_Gate4",
        };

        static readonly string[] ColliderModules = { "OC_Land", "OC_Bridge", "OC_Isle" };
        static readonly string[] MirroredModules = { "OC_Land", "OC_Bridge", "OC_Root", "OC_Isle" };
        static readonly string[] ShadowlessModules =
        {
            "OC_Night", "OC_Sky", "OC_Water", "OC_Gold",
            "OC_Pillar0", "OC_Pillar1", "OC_Pillar2", "OC_Pillar3", "OC_Pillar4",
            "OC_Gate0", "OC_Gate1", "OC_Gate2", "OC_Gate3", "OC_Gate4",
        };

        // Night Walk waypoints across the glass-still lake from the Hand (0, 118) to the Isle steps (0, 176).
        static readonly Vector2[] NightWalkPoints =
        {
            new Vector2(0f, 130f), new Vector2(-4f, 137.4f), new Vector2(-13f, 141.6f), new Vector2(-21.4f, 147.6f),
            new Vector2(-21f, 156f), new Vector2(-11.6f, 160.8f), new Vector2(0f, 161.4f), new Vector2(10.6f, 162.6f),
            new Vector2(17f, 168.4f), new Vector2(12.6f, 172.6f), new Vector2(5.4f, 172.8f), new Vector2(0f, 175.4f),
        };

        [Serializable]
        sealed class Places
        {
            public float[] hangs;
            public float pan_radius;
            public float[] well;
            public float[] hall;
            public float[] throne;
            public float[] sapling;
            public float[] crown;
        }

        /// <summary>Builds Lost Valley foes, Lost Valley, Old Capital, and re-wires Greenwood in one pass.</summary>
        public static void BuildAllFinalStages()
        {
            LostValleyFoeBuilder.Build();
            LostValleySceneBuilder.Build();
            Build();
            GreenwoodSceneBuilder.Build();
        }

        [MenuItem("Echo/Build Old Capital")]
        public static void Build()
        {
            ImportLand();
            ImportLanternKeeper();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            Places places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            Transform land = new GameObject(LandName).transform;
            PlaceCapitalLand(land);
            BuildGlassLakeWalk(land);
            Physics.SyncTransforms();

            BuildOverlooks(joinManager);
            BuildCheckpoints(joinManager);
            BuildGuardianEncounters(joinManager);
            BuildEchoBellPuzzle(joinManager, hud);
            PlaceGoldenHares(joinManager);
            SmallLight[] hallLamps = BuildLamps(places);

            AtmosphereBuilder.ApplyOldCapital();
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 240f;
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1800f;
            Set(camera.GetComponent<CameraHaze>(), ("_start", 14f), ("_depth", 110f), ("_ground", -26f));
            Set(new GameObject("Abyss Mist").AddComponent<GorgeMist>(), ("_color", new Color(0.46f, 0.38f, 0.70f)), ("_top", -24f), ("_depth", 48f));
            new GameObject("Local Lamp Rig").AddComponent<LocalLampRig>();

            BuildBossCourt(joinManager, hud, hallLamps);

            // Grand campaign finale exit at the Step of Choice (behind the defeated Lantern Keeper's hall).
            WarFrontSceneBuilder.CreateExit(null, joinManager, hud,
                Rect.MinMaxRect(-15f, 223.5f, 15f, 234f), "", null, FinaleMessage);

            hud.AddComponent<SceneFadeIn>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Old Capital written to {ScenePath}");
        }

        static void ImportLand()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            Material painted = MillToSaltcoastBuilder.PaintedMaterial("OC_painted", outlined: true, Folder);
            painted.SetFloat("_ShadowTint", 0.64f);
            painted.SetColor("_ShadowHue", new Color(0.84f, 0.72f, 1.18f));
            painted.SetFloat("_Gloom", 0f);
            EditorUtility.SetDirty(painted);

            Material soft = MillToSaltcoastBuilder.PaintedMaterial("OC_soft", outlined: false, Folder);
            soft.SetFloat("_ShadowTint", 0.68f);
            soft.SetColor("_ShadowHue", new Color(0.86f, 0.74f, 1.16f));
            EditorUtility.SetDirty(soft);

            Material gold = MillToSaltcoastBuilder.PaintedMaterial("OC_gold", outlined: false, Folder);
            gold.SetColor("_Albedo", new Color(1.06f, 0.98f, 0.84f));
            gold.SetFloat("_ShadowTint", 0.78f);
            EditorUtility.SetDirty(gold);

            Material night = Unshaded("OC_night", new Color(0.86f, 0.78f, 0.98f), Folder);
            night.SetFloat("_Haze", 0.35f);
            EditorUtility.SetDirty(night);

            Material sky = Unshaded("OC_sky", Color.white, Folder);
            sky.SetFloat("_Haze", 0f);
            EditorUtility.SetDirty(sky);

            Material water = MillToSaltcoastBuilder.ModelMaterial("OC_water", "Echo/Memory", Folder);
            water.SetColor("_Deep", new Color(0.42f, 0.34f, 0.68f));
            water.SetColor("_Bright", new Color(0.72f, 0.60f, 0.92f));
            water.SetColor("_Rim", new Color(0.92f, 0.84f, 1.0f));
            water.SetFloat("_Alpha", 0.24f);
            water.SetFloat("_RimStrength", 0.35f);
            EditorUtility.SetDirty(water);

            var materials = new Dictionary<string, Material>
            {
                ["OC_painted"] = painted,
                ["OC_soft"] = soft,
                ["OC_gold"] = gold,
                ["OC_night"] = night,
                ["OC_sky"] = sky,
                ["OC_water"] = water,
            };

            string[] all = CoreModules.Concat(new[] { "OC_Pan" }).Distinct().ToArray();
            foreach (string module in all)
            {
                string srcPath = $"{Source}/{module}.fbx";
                if (File.Exists(srcPath))
                {
                    MillToSaltcoastBuilder.ImportModel(srcPath, $"{Folder}/{module}.fbx", materials);
                }
            }
        }

        static void PlaceCapitalLand(Transform land)
        {
            Material mirrorMat = Unshaded("OC_mirror", new Color(0.72f, 0.62f, 0.88f), Folder);
            mirrorMat.SetFloat("_Haze", 0.45f);
            EditorUtility.SetDirty(mirrorMat);

            foreach (string module in CoreModules)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{module}.fbx") == null)
                {
                    continue;
                }

                GameObject go = Model(module, land, Folder);
                bool noShadow = ShadowlessModules.Contains(module);
                bool solid = ColliderModules.Contains(module);

                foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    if (solid)
                    {
                        mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    }

                    Renderer r = mf.GetComponent<Renderer>();
                    if (r != null && noShadow)
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }
                }

                if (MirroredModules.Contains(module))
                {
                    GameObject reflection = Model(module, land, Folder);
                    reflection.name = $"{module}_Mirror";
                    reflection.transform.localScale = new Vector3(1f, -1f, 1f);
                    foreach (Renderer r in reflection.GetComponentsInChildren<Renderer>())
                    {
                        r.sharedMaterials = Enumerable.Repeat(mirrorMat, r.sharedMaterials.Length).ToArray();
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }
                }
            }

            // Place the two Scale Pans at their level coordinates from land.py/places.json.
            Vector3[] panSpots = { new Vector3(-58.5f, 13f, 53f), new Vector3(-36.8f, 13f, 53f) };
            for (int i = 0; i < panSpots.Length; i++)
            {
                GameObject pan = Model("OC_Pan", land, Folder);
                pan.name = $"Scale Pan {i + 1}";
                pan.transform.position = panSpots[i];
                foreach (MeshFilter mf in pan.GetComponentsInChildren<MeshFilter>())
                {
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                }

                GameObject panMirror = Model("OC_Pan", land, Folder);
                panMirror.name = $"Scale Pan {i + 1} Mirror";
                panMirror.transform.position = new Vector3(panSpots[i].x, -panSpots[i].y, panSpots[i].z);
                panMirror.transform.localScale = new Vector3(1f, -1f, 1f);
                foreach (Renderer r in panMirror.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterials = Enumerable.Repeat(mirrorMat, r.sharedMaterials.Length).ToArray();
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }
        }

        /// <summary>Invisible walkable colliders at y=0 across the drowned Hand court and Night Walk S-curve to the Isle.</summary>
        static void BuildGlassLakeWalk(Transform land)
        {
            Transform glass = Child("Glass Lake Walk", land, Vector3.zero).transform;

            // Drowned Hand court (0, 0, 118), radius 15 m.
            GameObject palm = Child("Palm Floor", glass, new Vector3(0f, -0.5f, 118f));
            var palmBox = palm.AddComponent<BoxCollider>();
            palmBox.size = new Vector3(30f, 1f, 30f);

            // Night Walk S-curve segments from (0, 130) to (0, 175.4).
            for (int i = 0; i + 1 < NightWalkPoints.Length; i++)
            {
                Vector2 a = NightWalkPoints[i];
                Vector2 b = NightWalkPoints[i + 1];
                Vector2 mid = (a + b) * 0.5f;
                Vector2 diff = b - a;
                float len = diff.magnitude + 2.5f;
                float yaw = Mathf.Atan2(diff.x, diff.y) * Mathf.Rad2Deg;
                GameObject seg = Child($"Night Walk {i}", glass, new Vector3(mid.x, -0.5f, mid.y), Quaternion.Euler(0f, yaw, 0f));
                var box = seg.AddComponent<BoxCollider>();
                box.size = new Vector3(7.6f, 1f, len);
            }

            // Three Night Walk contemplation plazas.
            (float x, float z, float r)[] stations = { (-20.6f, 149f, 7f), (1f, 161.6f, 7.4f), (14.8f, 168.6f, 6.8f) };
            for (int i = 0; i < stations.Length; i++)
            {
                GameObject st = Child($"Night Station {i}", glass, new Vector3(stations[i].x, -0.5f, stations[i].z));
                var box = st.AddComponent<BoxCollider>();
                box.size = new Vector3(stations[i].r * 2f, 1f, stations[i].r * 2f);
            }
        }

        static void BuildOverlooks(PlayerJoinManager joinManager)
        {
            View("BrokenBridge", joinManager, new Vector3(-1f, 20f, 2f), 14f, 28f, 0.35f, Stage);
            View("KingsSquare", joinManager, new Vector3(0f, 12f, 53f), 18f, 25f, 0.35f, Stage);
            View("NightWalk", joinManager, new Vector3(0f, 0.2f, 160f), 20f, 24f, 0.28f, Stage);
        }

        static void BuildCheckpoints(PlayerJoinManager joinManager)
        {
            void Rest(string name, Vector3 pos, int order) =>
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, $"{name} Checkpoint", pos, order, LevelPath, 6.5f, again: true);

            Rest("Terrace", new Vector3(-47f, 13f, 31f), 0);
            Rest("King's Square", new Vector3(0f, 12f, 53f), 1);
            Rest("Spur", new Vector3(36.4f, 8f, 58f), 2);
            Rest("The Hand", new Vector3(0f, 0.05f, 118f), 3);
            Rest("Hall Approach", new Vector3(0f, 1.05f, 180.5f), 4);
        }

        static SmallLight[] BuildLamps(Places places)
        {
            Transform lampsRoot = new GameObject("Capital Lamps").transform;
            var warm = new Color(2.4f, 1.65f, 0.72f);
            var softViolet = new Color(1.5f, 0.92f, 2.3f);

            void Lamp(string label, Vector3 at, Color col, float reach)
            {
                var light = Child(label, lampsRoot, at).AddComponent<SmallLight>();
                Set(light, ("_color", col), ("_reach", reach));
            }

            // Guiding approach lamps.
            Lamp("Hollow Root Lamp", new Vector3(4f, 22.8f, -18f), warm, 14f);
            Lamp("Broken Bridge Lamp", new Vector3(-1f, 22.2f, 4f), warm, 16f);
            Lamp("Terrace Lamp", new Vector3(-47f, 15.2f, 31f), warm, 14f);
            Lamp("King's Square Lamp", new Vector3(0f, 14.5f, 53f), warm, 16f);
            Lamp("Hanging Garden Lamp", new Vector3(4f, 8.8f, 87f), warm, 12f);
            Lamp("Hand Well Lamp", new Vector3(0f, 2.0f, 118f), softViolet, 16f);

            // Step of Choice dramatic contrast: golden Throne (left) vs morning Sapling (right) + Crown Pedestal (centre).
            Lamp("Throne Gold", new Vector3(-12.5f, 5.2f, 228.5f), new Color(2.6f, 1.85f, 0.7f), 16f);
            Lamp("Crown Light", new Vector3(0f, 5.0f, 226.5f), new Color(2.4f, 2.05f, 1.4f), 14f);
            Lamp("Sapling Morning", new Vector3(12.5f, 5.2f, 228.5f), new Color(1.75f, 2.25f, 1.55f), 16f);

            // Ring of 15 lamps every 24 degrees around the Lantern Keeper's Hall (docs/design/levels/old-capital.md).
            var hallLamps = new SmallLight[15];
            for (int i = 0; i < 15; i++)
            {
                float rad = i * 24f * Mathf.Deg2Rad;
                Vector3 at = HallCentre + new Vector3(Mathf.Cos(rad) * (HallRadius + 0.9f), 2.8f, Mathf.Sin(rad) * (HallRadius + 0.9f));
                var lamp = Child($"Hall Lamp {i + 1}", lampsRoot, at).AddComponent<SmallLight>();
                Set(lamp, ("_color", warm), ("_reach", 14f));
                hallLamps[i] = lamp;
            }

            return hallLamps;
        }

        static void ImportLanternKeeper()
        {
            ArenaSceneBuilder.EnsureFolder(KeeperFolder);
            CharacterBuilder.CopyModel(KeeperSource, KeeperFolder, "LanternKeeper");
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials(
                $"{KeeperFolder}/LanternKeeper.materials.json", $"{KeeperFolder}/Materials");

            var importer = (ModelImporter)AssetImporter.GetAtPath($"{KeeperFolder}/LanternKeeper.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            HighmarchFoeBuilder.ImportShape(importer, materials);

            File.Copy($"{KeeperSource}/LanternKeeper_Animations.fbx", KeeperClips, true);
            AssetDatabase.ImportAsset(KeeperClips, ImportAssetOptions.ForceUpdate);
            TutorialStretchBuilder.ImportClips(KeeperClips, loop: false);
        }

        static Vector3 OnCapitalGround(float x, float z)
        {
            Vector3 best = new Vector3(x, float.MinValue, z);
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 60f, z), Vector3.down, 90f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.root.name == LandName && hit.normal.y > 0.5f && hit.point.y > best.y)
                {
                    best = hit.point;
                }
            }

            if (best.y > -20f)
            {
                return best;
            }

            return new Vector3(x, 0f, z);
        }

        static Enemy LoadEnemyPrefab(string name)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Echo/Prefabs/{name}.prefab");
            return go != null ? go.GetComponent<Enemy>() : null;
        }

        /// <summary>
        /// Three distinct guardian encounter zones across the Old Capital (Scale Terrace, King's Square, Drowned Hand)
        /// with proximity violet echo-smoke arrival so every fight escalates cleanly toward the Grand Hall.
        /// </summary>
        static void BuildGuardianEncounters(PlayerJoinManager joinManager)
        {
            Enemy wayguard = LoadEnemyPrefab("Wayguard");
            Enemy lunger = LoadEnemyPrefab("Lunger");
            Enemy bulwark = LoadEnemyPrefab("Bulwark");
            Enemy spitter = LoadEnemyPrefab("Spitter");
            Enemy tollbell = LoadEnemyPrefab("Tollbell");
            (Enemy gleaner, Enemy snarebloom, Enemy pipback) = LostValleyFoeBuilder.Load();

            // Fallback gracefully if any early-stage enemy prefab is absent.
            Enemy primaryMelee = wayguard ?? gleaner ?? lunger;
            Enemy heavyMelee = bulwark ?? gleaner ?? primaryMelee;
            Enemy fastMelee = lunger ?? pipback ?? primaryMelee;
            Enemy ranged = spitter ?? tollbell ?? primaryMelee;
            Enemy trap = snarebloom ?? pipback ?? primaryMelee;

            if (primaryMelee == null)
            {
                Debug.LogWarning("[Echo] No enemy prefabs found for Old Capital encounters.");
                return;
            }

            Transform guards = new GameObject("Capital Guardians").transform;
            Material shards = ArenaSceneBuilder.DebrisMaterial();

            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo) =>
                HighmarchSceneBuilder.PostGuard(name, guards, joinManager, always, forTwo, called: false, OnCapitalGround, shards);

            // Zone 1: Bluff Terrace overlooking the Scales.
            Post("Scale Terrace Guardians",
                new[] { (primaryMelee, -43.5f, 27.5f, 165f), (fastMelee, -50.5f, 33.5f, 145f) },
                new[] { (ranged, -41.5f, 35.5f, 195f) });

            // Zone 2: King's Square mirrored plaza around the sunken fountain.
            Post("King's Square Guardians",
                new[] { (heavyMelee, -4.8f, 49.5f, 165f), (gleaner ?? primaryMelee, 5.2f, 49.2f, 200f), (ranged, 1.5f, 61.0f, 180f) },
                new[] { (primaryMelee, -5.2f, 59.5f, 150f) });

            // Zone 3: Drowned Hand court on the glass lake before the Night Walk.
            Post("Drowned Hand Guardians",
                new[] { (gleaner ?? primaryMelee, -6.2f, 114.8f, 140f), (trap, 6.2f, 115.2f, 220f), (pipback ?? fastMelee, 0f, 124.2f, 180f) },
                new[] { (heavyMelee, -4.8f, 123.0f, 155f) });
        }

        /// <summary>
        /// Interactive Twin Echo Bell bridge-unlock puzzle on King's Square: strike both flanking bells within 5.2 s
        /// (using Planted Echo solo or coordinating in 2P) to shatter the shimmering seals guarding King's Bridge and the Hanging Garden stairs.
        /// </summary>
        static void BuildEchoBellPuzzle(PlayerJoinManager joinManager, GameObject hud)
        {
            Transform root = Child("King's Square Echo Gate", null, new Vector3(0f, 12f, 54f)).transform;
            Material glow = TideLockSceneBuilder.Glow();
            Material goldMat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/OC_gold.mat") ?? ArenaSceneBuilder.LoadOrCreateMaterial("OC_BellGold", new Color(0.95f, 0.78f, 0.34f));
            Material stoneMat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/OC_painted.mat") ?? ArenaSceneBuilder.LoadOrCreateMaterial("OC_BellStone", new Color(0.76f, 0.72f, 0.82f));

            Vector3[] bellSpots = { OnCapitalGround(-7.6f, 56.4f), OnCapitalGround(7.6f, 56.4f) };
            var bells = new Object[2];
            var lights = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                GameObject pedestal = Child(i == 0 ? "West Echo Bell" : "East Echo Bell", root, bellSpots[i]);
                GameObject baseCol = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Plinth", pedestal.transform, stoneMat);
                baseCol.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                baseCol.transform.localScale = new Vector3(1.1f, 0.45f, 1.1f);

                GameObject arch = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Bell Frame", pedestal.transform, stoneMat);
                arch.transform.localPosition = new Vector3(0f, 1.85f, 0f);
                arch.transform.localScale = new Vector3(1.15f, 0.16f, 0.24f);

                GameObject pivot = Child("Bell Pivot", pedestal.transform, bellSpots[i] + Vector3.up * 1.78f);
                GameObject bellBody = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Bell Body", pivot.transform, goldMat);
                bellBody.transform.localPosition = new Vector3(0f, -0.42f, 0f);
                bellBody.transform.localScale = new Vector3(0.68f, 0.42f, 0.68f);

                var hitZone = pedestal.AddComponent<BoxCollider>();
                hitZone.isTrigger = true;
                hitZone.center = new Vector3(0f, 1.25f, 0f);
                hitZone.size = new Vector3(1.6f, 2.2f, 1.6f);

                var strikeBell = pedestal.AddComponent<StrikeBell>();
                Set(strikeBell, ("_bell", pivot.transform), ("_swing", 30f), ("_rate", 1.8f), ("_settleTime", 2.6f));
                bells[i] = strikeBell;

                var light = Child("Bell Beacon", pedestal.transform, bellSpots[i] + Vector3.up * 2.25f).AddComponent<SmallLight>();
                Set(light, ("_color", new Color(1.55f, 0.85f, 2.35f)), ("_reach", 9f));
                lights[i] = light;
            }

            // Shimmering seal barriers guarding King's Bridge East and Hanging Garden Staircase until both bells chime together.
            GameObject eastSeal = SaltcoastUpperBuilder.Barrier("King Bridge Seal", root, OnCapitalGround(10.8f, 52.3f), 7.2f, 82f, glow);
            GameObject stairSeal = SaltcoastUpperBuilder.Barrier("Hanging Garden Seal", root, OnCapitalGround(8.4f, 61.6f), 6.8f, 34f, glow);

            Caption puzzleCaption = WarFrontSceneBuilder.CreateCaption(hud.transform, "Capital Echo Gate Prompt", 1f, -152f);
            var gate = root.gameObject.AddComponent<OldCapitalEchoGate>();
            Set(gate,
                ("_joinManager", joinManager),
                ("_bells", bells),
                ("_bellLights", lights),
                ("_barriers", new Object[] { eastSeal, stairSeal }),
                ("_caption", puzzleCaption),
                ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()),
                ("_ringWindow", 5.2f));
        }

        static void PlaceGoldenHares(PlayerJoinManager joinManager)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GoldenHareBuilder.PrefabPath);
            if (prefab == null)
            {
                GoldenHareBuilder.Build();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GoldenHareBuilder.PrefabPath);
            }

            if (prefab == null)
            {
                return;
            }

            Transform root = new GameObject("Golden Hares").transform;
            Vector3[] spots =
            {
                OnCapitalGround(-58.5f, 53.0f),   // West suspended Scale Pan overlooking the mirror lake
                OnCapitalGround(2.0f, 88.0f),     // Overgrown Hanging Garden side plaza
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                instance.name = $"Golden Hare {i + 1}";
                instance.transform.SetPositionAndRotation(spots[i] + Vector3.up * 0.05f, Quaternion.Euler(0f, 160f + i * 70f, 0f));
                GoldenHare hare = instance.GetComponent<GoldenHare>();
                if (hare != null && joinManager != null)
                {
                    Set(hare, ("_joinManager", joinManager));
                }
            }
        }

        static void BuildBossCourt(PlayerJoinManager joinManager, GameObject hud, SmallLight[] hallLamps)
        {
            const float keeperScale = 1.22f;
            Transform court = new GameObject("Lantern Keeper Court").transform;
            GameObject holder = Child("Lantern Keeper", court, HallCentre + new Vector3(0f, 0f, 6f), Quaternion.Euler(0f, 180f, 0f));

            var model = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>($"{KeeperFolder}/LanternKeeper.fbx"), holder.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale *= keeperScale;

            Transform[] bones = model.GetComponentsInChildren<Transform>(true);
            Transform FindBone(string boneName) => bones.FirstOrDefault(b => b.name == boneName);
            Transform lampBone = FindBone("lamp");
            Transform heartBone = FindBone("heart");
            // Ensure Lantern Keeper faces holder +Z (toward players on arrival); Blender +Y exports as Unity -Z.
            if (lampBone != null && heartBone != null && holder.transform.InverseTransformPoint(lampBone.position).z < holder.transform.InverseTransformPoint(heartBone.position).z)
            {
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            }

            Animator animator = model.TryGetComponent(out Animator existing) ? existing : model.AddComponent<Animator>();
            foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = true;
            }

            // Trigger collider so players' swords connect cleanly with the Lantern Keeper.
            var hitBody = holder.AddComponent<CapsuleCollider>();
            hitBody.isTrigger = true;
            hitBody.center = new Vector3(0f, 1.35f, 0f);
            hitBody.radius = 0.92f;
            hitBody.height = 2.7f;

            var config = ArenaSceneBuilder.LoadOrCreateAsset<LanternKeeperConfig>(KeeperConfigPath);
            BossBar bar = SaltcoastUpperBuilder.Bar(hud, "The Lantern Keeper");
            var keeper = holder.AddComponent<LanternKeeper>();
            Set(keeper,
                ("_config", config),
                ("_joinManager", joinManager),
                ("_middle", new Vector2(HallCentre.x, HallCentre.z)),
                ("_radius", HallRadius - 0.5f),
                ("_animator", animator),
                ("_clips", TutorialStretchBuilder.LoadClips(KeeperClips).Cast<Object>().ToArray()),
                ("_lanternBone", lampBone),
                ("_heartBone", heartBone),
                ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()),
                ("_glintMaterial", ArenaSceneBuilder.ParryGlintMaterial()),
                ("_bar", bar));

            GameObject crownObj = Child("Final Crown Piece", court, HallCentre);
            var crownDrop = crownObj.AddComponent<BossCrownDrop>();
            Set(crownDrop,
                ("_joinManager", joinManager),
                ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()),
                ("_pieceTitle", "THE CROWN IS WHOLE"),
                ("_pieceSubtitle", "All 9 crown fragments unite — step onto the Step of Choice."),
                ("_filledShards", 9),
                ("_totalShards", 9));

            Material glow = TideLockSceneBuilder.Glow();
            GameObject back = SaltcoastUpperBuilder.Barrier("Way Back", court, HallCentre + new Vector3(0f, 0f, -17.6f), 8f, 0f, glow);
            GameObject on = SaltcoastUpperBuilder.Barrier("Way On", court, HallCentre + new Vector3(0f, 0f, 17.6f), 10f, 0f, glow);

            const string viewPath = "Assets/Echo/Config/OldCapitalCourtView.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(viewPath) == null;
            var viewConfig = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(viewPath);
            if (made)
            {
                viewConfig.Pitch = 40f;
                viewConfig.Distance = 28f;
                viewConfig.Below = 0f;
                viewConfig.ClearAir = 40f;
                viewConfig.Inner = 40f;
                viewConfig.Outer = 60f;
                viewConfig.Smoothing = 0.7f;
                EditorUtility.SetDirty(viewConfig);
            }

            var courtView = new GameObject("Court View").AddComponent<CameraOverlook>();
            courtView.transform.SetParent(court, false);
            courtView.transform.position = HallCentre;
            Set(courtView, ("_joinManager", joinManager), ("_rig", Object.FindAnyObjectByType<SharedCameraRig>()), ("_config", viewConfig));

            Caption words = WarFrontSceneBuilder.CreateCaption(hud.transform, "Capital Message", 1f, -225f);
            var bossCourt = court.gameObject.AddComponent<OldCapitalBossCourt>();
            Set(bossCourt,
                ("_joinManager", joinManager),
                ("_keeper", keeper),
                ("_crownDrop", crownDrop),
                ("_hallLamps", hallLamps.Cast<Object>().ToArray()),
                ("_startZ", 184f),
                ("_wayBack", back),
                ("_wayOn", on),
                ("_view", courtView),
                ("_entryView", GameObject.Find("NightWalk Overlook").GetComponent<CameraOverlook>()),
                ("_group", Object.FindAnyObjectByType<CinemachineTargetGroup>()),
                ("_words", words),
                ("_hint", ""),
                ("_hintTime", 0f),
                ("_endTime", 2.2f));
        }
    }
}
