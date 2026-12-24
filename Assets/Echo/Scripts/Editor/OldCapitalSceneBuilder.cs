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
using Echo.Valley;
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
            BuildCapitalArchitecture(land);
            GuardPost drownedHandGuards = BuildGuardianEncounters(joinManager);
            BuildDrownedHandGates(land, joinManager, hud, drownedHandGuards);
            BuildEchoBellPuzzle(joinManager, hud);
            PlaceGoldenHares(joinManager);
            (SmallLight[] hallLamps, Renderer[] hallFlames) = BuildPhysicalLanterns(places);

            AtmosphereBuilder.ApplyOldCapital();
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 240f;
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1800f;
            Set(camera.GetComponent<CameraHaze>(), ("_start", 14f), ("_depth", 110f), ("_ground", -26f));
            Set(new GameObject("Abyss Mist").AddComponent<GorgeMist>(), ("_color", new Color(0.46f, 0.38f, 0.70f)), ("_top", -24f), ("_depth", 48f));
            new GameObject("Local Lamp Rig").AddComponent<LocalLampRig>();

            OldCapitalBossCourt bossCourt = BuildBossCourt(joinManager, hud, hallLamps, hallFlames);
            BuildFinaleAltar(joinManager, bossCourt);
            BuildEmbers(camera.transform);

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

        /// <summary>
        /// Builds physical sculpted stone-and-brass Capital Lantern Pillars across approach landmarks AND all 15
        /// physical Grand Hall Lanterns evenly ringing the Lantern Keeper's court whose emissive flame cores shift
        /// warm amber -> dusk violet -> abyssal violet (Phase 2) -> radiant victory gold.
        /// </summary>
        static (SmallLight[] hallLamps, Renderer[] hallFlames) BuildPhysicalLanterns(Places places)
        {
            Transform lampsRoot = new GameObject("Capital Lanterns").transform;
            var warm = new Color(2.4f, 1.65f, 0.72f);
            var softViolet = new Color(1.5f, 0.92f, 2.3f);

            Material stoneMat = LoadOrCreateCapitalStoneMaterial("OC_pillarStone", new Color(0.84f, 0.80f, 0.88f));
            Material brassMat = LoadOrCreateCapitalStoneMaterial("OC_lanternBrass", new Color(0.86f, 0.68f, 0.32f));
            Material flameMat = MillToSaltcoastBuilder.ModelMaterial("OC_lanternFlame", "Echo/Glow", Folder);
            flameMat.SetColor("_BaseColor", new Color(1f, 0.76f, 0.30f));
            flameMat.SetFloat("_Strength", 2.1f);
            EditorUtility.SetDirty(flameMat);

            Material violetFlameMat = MillToSaltcoastBuilder.ModelMaterial("OC_lanternFlameViolet", "Echo/Glow", Folder);
            violetFlameMat.SetColor("_BaseColor", new Color(0.76f, 0.48f, 1f));
            violetFlameMat.SetFloat("_Strength", 2.1f);
            EditorUtility.SetDirty(violetFlameMat);

            // Physical approach & landmark lantern pillars (never invisible floating lights!).
            (string label, Vector3 pos, float scale, Color col, float reach, bool violet)[] approachLanterns =
            {
                ("Hollow Root Lantern", OnCapitalGround(5.2f, -18.5f), 0.95f, warm, 14f, false),
                ("Broken Bridge West Lantern", OnCapitalGround(-4.5f, 2.5f), 1.0f, warm, 16f, false),
                ("Broken Bridge East Lantern", OnCapitalGround(3.5f, 2.5f), 1.0f, warm, 16f, false),
                ("Scale Terrace Lantern West", OnCapitalGround(-52.5f, 27.5f), 1.0f, warm, 15f, false),
                ("Scale Terrace Lantern East", OnCapitalGround(-39.5f, 32.5f), 1.0f, warm, 15f, false),
                ("King Square Lantern SW", OnCapitalGround(-9.6f, 47.2f), 1.05f, warm, 16f, false),
                ("King Square Lantern SE", OnCapitalGround(9.2f, 47.2f), 1.05f, warm, 16f, false),
                ("King Square Lantern NW", OnCapitalGround(-9.4f, 61.2f), 1.05f, warm, 16f, false),
                ("King Square Lantern NE", OnCapitalGround(8.4f, 63.2f), 1.05f, warm, 16f, false),
                ("Hanging Garden Lantern", OnCapitalGround(-2.2f, 84.5f), 0.95f, warm, 14f, false),
                ("Hand Court Lantern SW", OnCapitalGround(-11.2f, 111.5f), 1.0f, softViolet, 16f, true),
                ("Hand Court Lantern SE", OnCapitalGround(11.2f, 111.5f), 1.0f, softViolet, 16f, true),
                ("Hand Court Lantern NW", OnCapitalGround(-11.2f, 124.5f), 1.0f, softViolet, 16f, true),
                ("Hand Court Lantern NE", OnCapitalGround(11.2f, 124.5f), 1.0f, softViolet, 16f, true),
                ("Night Walk Lantern 1", new Vector3(-23.8f, 0f, 149.0f), 0.92f, softViolet, 14f, true),
                ("Night Walk Lantern 2", new Vector3(4.6f, 0f, 161.6f), 0.92f, softViolet, 14f, true),
                ("Night Walk Lantern 3", new Vector3(17.6f, 0f, 168.6f), 0.92f, softViolet, 14f, true),
            };

            foreach (var l in approachLanterns)
            {
                BuildSculptedLantern(lampsRoot, l.label, l.pos, l.scale, l.col, l.reach, stoneMat, brassMat, l.violet ? violetFlameMat : flameMat);
            }

            // ALL 15 physical sculpted stone-and-brass lanterns symmetrically ringing the Lantern Keeper's Grand Hall
            // (7 along the east rim -72°..+72°, 8 along the west rim +108°..+252°) so both the south entry (270°)
            // and north Step of Choice bridge (90°) remain completely unobstructed and ceremonially framed.
            Transform hallRing = Child("Grand Hall 15 Lanterns", lampsRoot, Vector3.zero).transform;
            var hallLamps = new SmallLight[15];
            var hallFlames = new Renderer[15];
            float[] hallAngles = new float[15];
            for (int i = 0; i < 7; i++)
            {
                hallAngles[i] = Mathf.Lerp(-72f, 72f, i / 6f);
            }

            for (int i = 0; i < 8; i++)
            {
                hallAngles[7 + i] = Mathf.Lerp(108f, 252f, i / 7f);
            }

            for (int i = 0; i < 15; i++)
            {
                float rad = hallAngles[i] * Mathf.Deg2Rad;
                Vector3 at = HallCentre + new Vector3(Mathf.Cos(rad) * (HallRadius + 0.9f), 0f, Mathf.Sin(rad) * (HallRadius + 0.9f));
                (SmallLight light, Renderer flame) = BuildSculptedLantern(
                    hallRing, $"Grand Hall Lantern {i + 1:00}", at, 1.15f, warm, 15f, stoneMat, brassMat, flameMat);
                hallLamps[i] = light;
                hallFlames[i] = flame;
            }

            return (hallLamps, hallFlames);
        }

        static (SmallLight light, Renderer flame) BuildSculptedLantern(
            Transform parent, string label, Vector3 groundPos, float scale, Color lightColor, float reach,
            Material stoneMat, Material brassMat, Material flameMat)
        {
            Transform root = Child(label, parent, groundPos).transform;
            root.localScale = Vector3.one * scale;

            // Carved stone pedestal base & slender fluted column (reusing sculpted Greenwood/Fenlight post if available, else stepped masonry plinth).
            GameObject plinth = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Stone Plinth", root, stoneMat);
            plinth.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            plinth.transform.localScale = new Vector3(0.76f, 0.22f, 0.76f);

            GameObject shaft = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Fluted Shaft", root, stoneMat);
            shaft.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            shaft.transform.localScale = new Vector3(0.40f, 0.92f, 0.40f);

            GameObject collar = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Brass Collar", root, brassMat);
            collar.transform.localPosition = new Vector3(0f, 2.04f, 0f);
            collar.transform.localScale = new Vector3(0.62f, 0.08f, 0.62f);

            // Four corner brass mullions framing the glowing lantern flame core.
            for (int m = 0; m < 4; m++)
            {
                float a = (m * 90f + 45f) * Mathf.Deg2Rad;
                GameObject bar = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, $"Mullion {m}", root, brassMat);
                bar.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.24f, 2.38f, Mathf.Sin(a) * 0.24f);
                bar.transform.localScale = new Vector3(0.055f, 0.64f, 0.055f);
            }

            // Tiered brass lantern cap & finial spire.
            GameObject cap = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Brass Cap", root, brassMat);
            cap.transform.localPosition = new Vector3(0f, 2.74f, 0f);
            cap.transform.localScale = new Vector3(0.68f, 0.09f, 0.68f);

            GameObject finial = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Finial", root, brassMat);
            finial.transform.localPosition = new Vector3(0f, 2.94f, 0f);
            finial.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            finial.transform.localScale = new Vector3(0.18f, 0.28f, 0.18f);

            // Glowing faceted flame core inside the brass cage (driven by OldCapitalBossCourt on the 15 Hall lanterns).
            GameObject core = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Lantern Flame Core", root, flameMat);
            core.transform.localPosition = new Vector3(0f, 2.38f, 0f);
            core.transform.localRotation = Quaternion.Euler(22f, 45f, 18f);
            core.transform.localScale = new Vector3(0.32f, 0.44f, 0.32f);
            Renderer flameRenderer = core.GetComponent<Renderer>();
            flameRenderer.shadowCastingMode = ShadowCastingMode.Off;
            flameRenderer.receiveShadows = false;

            var light = Child("Lantern Light", root, groundPos + Vector3.up * (2.4f * scale)).AddComponent<SmallLight>();
            Set(light, ("_color", lightColor), ("_reach", reach));
            return (light, flameRenderer);
        }

        static Material LoadOrCreateCapitalStoneMaterial(string name, Color albedo)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/{name}.mat");
            if (mat == null)
            {
                mat = MillToSaltcoastBuilder.PaintedMaterial(name, outlined: true, Folder);
            }

            mat.SetFloat("_UseShade", 0f);
            mat.SetColor("_Albedo", albedo);
            mat.SetFloat("_ShadowTint", 0.66f);
            mat.SetColor("_ShadowHue", new Color(0.84f, 0.72f, 1.18f));
            mat.SetFloat("_Gloom", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Dresses Broken Bridge, Scale Terrace, King's Square, Hanging Garden, Drowned Hand, and Grand Hall with
        /// sculpted Echo architecture props: royal gold &amp; violet banners, carved stone columns, masonry rubble,
        /// weathered capital urns, and translucent inlaid floor halos (never blocking combat space).
        /// </summary>
        static void BuildCapitalArchitecture(Transform land)
        {
            Transform decor = new GameObject("Capital Architecture Props").transform;
            Material stoneMat = LoadOrCreateCapitalStoneMaterial("OC_pillarStone", new Color(0.84f, 0.80f, 0.88f));
            Material goldMat = LoadOrCreateCapitalStoneMaterial("OC_lanternBrass", new Color(0.88f, 0.72f, 0.36f));
            Material urnMat = LoadOrCreateCapitalStoneMaterial("OC_capitalUrn", new Color(0.68f, 0.58f, 0.82f));

            // Translucent inlaid sanctuary halo rings for King's Square fountain, Drowned Hand well, and Grand Hall center.
            const string cleanedDir = Folder + "/Cleaned";
            ArenaSceneBuilder.EnsureFolder(cleanedDir);
            string haloPath = $"{cleanedDir}/OC_SanctuaryHalo.asset";
            Mesh haloMesh = ValleyQuestPrompts.CreateHaloRingMesh(innerRadius: 0.86f, outerRadius: 1.0f, segments: 48);
            haloMesh.hideFlags = HideFlags.None;
            if (AssetDatabase.LoadAssetAtPath<Mesh>(haloPath) != null)
            {
                AssetDatabase.DeleteAsset(haloPath);
            }

            AssetDatabase.CreateAsset(haloMesh, haloPath);
            haloMesh = AssetDatabase.LoadAssetAtPath<Mesh>(haloPath);

            Material goldHalo = MillToSaltcoastBuilder.ModelMaterial("OC_floorHaloGold", "Echo/Memory", Folder);
            goldHalo.SetColor("_Deep", new Color(0.86f, 0.62f, 0.22f));
            goldHalo.SetColor("_Bright", new Color(1f, 0.86f, 0.48f));
            goldHalo.SetColor("_Rim", new Color(1f, 0.95f, 0.76f));
            goldHalo.SetFloat("_RimStrength", 1.5f);
            goldHalo.SetFloat("_Alpha", 0.24f);
            goldHalo.SetFloat("_Fade", 1f);
            EditorUtility.SetDirty(goldHalo);

            void FloorHalo(string label, Vector3 at, float radius)
            {
                GameObject h = Child(label, decor, at + Vector3.up * 0.06f);
                h.transform.localScale = Vector3.one * radius;
                h.AddComponent<MeshFilter>().sharedMesh = haloMesh;
                var mr = h.AddComponent<MeshRenderer>();
                mr.sharedMaterial = goldHalo;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            FloorHalo("King Square Rune Ring", OnCapitalGround(0f, 53f), 7.8f);
            FloorHalo("Drowned Hand Rune Ring", new Vector3(0f, 0.05f, 118f), 9.6f);
            FloorHalo("Grand Hall Inner Rune Ring", HallCentre, 11.4f);

            // Helper to place sculpted FBX props safely if present in Assets/Echo/Art/Environments.
            GameObject PlaceProp(string fbxPath, string label, Vector3 pos, float yaw, float scale = 1f)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (asset == null)
                {
                    return null;
                }

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, decor);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.name = label;
                inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
                inst.transform.localScale *= scale;
                foreach (Collider c in inst.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(c);
                }

                return inst;
            }

            const string BannerGold = "Assets/Echo/Art/Environments/WarFront/WF_BannerGold.fbx";
            const string BannerRoyal = "Assets/Echo/Art/Environments/WarFront/WF_BannerTide.fbx";
            const string GatePost = "Assets/Echo/Art/Environments/MillCourt/MC_GatePost.fbx";
            const string Rubble = "Assets/Echo/Art/Environments/BuriedPassLand/BP_Rubble.fbx";

            // Royal golden & tide-violet banners flanking King's Square approaches, Scale Terrace, Drowned Hand, and Grand Hall entry.
            (Vector3 at, float yaw, float scale)[] banners =
            {
                (OnCapitalGround(-4.2f, -6.5f), 0f, 1.05f),
                (OnCapitalGround(4.2f, -6.5f), 180f, 1.05f),
                (OnCapitalGround(-11.2f, 51.5f), 90f, 1.15f),
                (OnCapitalGround(-11.2f, 57.5f), 90f, 1.15f),
                (OnCapitalGround(11.4f, 49.0f), -90f, 1.15f),
                (OnCapitalGround(11.4f, 56.5f), -90f, 1.15f),
                (OnCapitalGround(-4.8f, 64.2f), 180f, 1.1f),
                (OnCapitalGround(4.8f, 64.2f), 180f, 1.1f),
                (OnCapitalGround(-4.8f, 179.5f), 0f, 1.25f),
                (OnCapitalGround(4.8f, 179.5f), 180f, 1.25f),
                (HallCentre + new Vector3(-8.5f, 0f, 16.5f), 155f, 1.3f),
                (HallCentre + new Vector3(8.5f, 0f, 16.5f), -155f, 1.3f),
            };
            for (int i = 0; i < banners.Length; i++)
            {
                var b = banners[i];
                PlaceProp(i % 2 == 0 ? BannerGold : BannerRoyal,
                    i % 2 == 0 ? $"Capital Gold Banner {i + 1}" : $"Capital Royal Banner {i + 1}",
                    b.at, b.yaw, b.scale);
            }

            // Fluted carved stone gateposts & broken columns framing King's Square, Hanging Garden, and Grand Hall perimeter.
            (Vector3 at, float yaw, float scale)[] columns =
            {
                (OnCapitalGround(-10.5f, 45.2f), 35f, 1.05f),
                (OnCapitalGround(10.5f, 45.2f), -35f, 1.05f),
                (OnCapitalGround(-10.2f, 63.0f), 145f, 1.05f),
                (OnCapitalGround(9.8f, 63.5f), -145f, 1.05f),
                (OnCapitalGround(-4.8f, 89.5f), 40f, 0.95f),
                (OnCapitalGround(10.2f, 84.5f), -40f, 0.95f),
                (OnCapitalGround(-57.5f, 26.5f), 25f, 1.0f),
                (OnCapitalGround(-36.5f, 25.0f), -25f, 1.0f),
                (HallCentre + new Vector3(-16.2f, 0f, -10.5f), 32f, 1.25f),
                (HallCentre + new Vector3(16.2f, 0f, -10.5f), -32f, 1.25f),
                (HallCentre + new Vector3(-17.8f, 0f, 7.5f), 115f, 1.25f),
                (HallCentre + new Vector3(17.8f, 0f, 7.5f), -115f, 1.25f),
            };
            for (int i = 0; i < columns.Length; i++)
            {
                GameObject col = PlaceProp(GatePost, $"Capital Column {i + 1}", columns[i].at, columns[i].yaw, columns[i].scale);
                if (col == null)
                {
                    // Graceful sculpted fallback pillar if FBX is missing.
                    GameObject fallback = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, $"Capital Column {i + 1}", decor, stoneMat);
                    fallback.transform.position = columns[i].at + Vector3.up * 1.8f;
                    fallback.transform.localScale = new Vector3(0.9f, 1.8f, 0.9f);
                }
            }

            // Weathered masonry rubble clusters along plaza edges (strictly clear of combat centers).
            (Vector3 at, float yaw, float scale)[] rubbleSpots =
            {
                (OnCapitalGround(-10.8f, 54.5f), 22f, 0.72f),
                (OnCapitalGround(8.2f, 44.5f), 130f, 0.68f),
                (OnCapitalGround(-5.5f, 92.2f), 75f, 0.65f),
                (OnCapitalGround(-54.5f, 38.2f), 15f, 0.75f),
                (HallCentre + new Vector3(-16.8f, 0f, -4.2f), 45f, 0.75f),
                (HallCentre + new Vector3(16.8f, 0f, 2.8f), 210f, 0.75f),
            };
            for (int i = 0; i < rubbleSpots.Length; i++)
            {
                PlaceProp(Rubble, $"Capital Rubble {i + 1}", rubbleSpots[i].at, rubbleSpots[i].yaw, rubbleSpots[i].scale);
            }

            // Weathered capital urns on carved plinths decorating King's Square & Grand Hall margins.
            Vector3[] urnSpots =
            {
                OnCapitalGround(-8.2f, 44.2f),
                OnCapitalGround(6.4f, 44.0f),
                OnCapitalGround(-8.4f, 62.6f),
                OnCapitalGround(-4.2f, 81.8f),
                HallCentre + new Vector3(-13.8f, 0f, -13.6f),
                HallCentre + new Vector3(13.8f, 0f, -13.6f),
            };
            for (int i = 0; i < urnSpots.Length; i++)
            {
                Transform urn = Child($"Capital Urn {i + 1}", decor, urnSpots[i]).transform;
                GameObject basePed = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Plinth", urn, stoneMat);
                basePed.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                basePed.transform.localScale = new Vector3(0.75f, 0.5f, 0.75f);
                GameObject vessel = ArenaSceneBuilder.CreateVisual(PrimitiveType.Sphere, "Vessel", urn, urnMat);
                vessel.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                vessel.transform.localScale = new Vector3(0.58f, 0.72f, 0.58f);
                GameObject rim = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Gold Rim", urn, goldMat);
                rim.transform.localPosition = new Vector3(0f, 1.24f, 0f);
                rim.transform.localScale = new Vector3(0.46f, 0.06f, 0.46f);
            }
        }

        /// <summary>Drifting warm gold &amp; pale ash embers over the Old Capital mirroring Lost Valley's blossom petals.</summary>
        static void BuildEmbers(Transform camera)
        {
            ParticleSystem.MinMaxCurve Between(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
            ParticleSystem embers = Flakes("Capital Embers", camera, 14f, Between(0.06f, 0.14f), Between(0.35f, 0.95f), Between(-0.25f, 0.35f));
            Material mat = MillToSaltcoastBuilder.ModelMaterial("OC_ember", "Universal Render Pipeline/Particles/Unlit", Folder);
            var renderer = embers.GetComponent<ParticleSystemRenderer>();
            mat.CopyPropertiesFromMaterial(renderer.sharedMaterial);
            mat.SetColor("_BaseColor", new Color(1.3f, 1.05f, 0.62f));
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            renderer.sharedMaterial = mat;
            EditorUtility.SetDirty(mat);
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
        /// Six distinct escalating guardian encounter zones across the Old Capital (Broken Bridge vanguard, Scale Terrace,
        /// King's Square, Hanging Garden ambush, Drowned Hand court, Night Walk echo sentries), all arriving in violet
        /// echo smoke on approach. Returns the Drowned Hand court post so its locked lake gates shatter on clear.
        /// </summary>
        static GuardPost BuildGuardianEncounters(PlayerJoinManager joinManager)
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
                return null;
            }

            Transform guards = new GameObject("Capital Guardians").transform;
            Material shards = ArenaSceneBuilder.DebrisMaterial();

            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo) =>
                HighmarchSceneBuilder.PostGuard(name, guards, joinManager, always, forTwo, called: false, OnCapitalGround, shards);

            // Zone 1: Broken Bridge Vanguard overlooking the sunken city.
            Post("Broken Bridge Vanguard",
                new[] { (primaryMelee, -3.2f, -2.5f, 180f), (fastMelee, -14.8f, -4.0f, 95f) },
                new[] { (ranged, -23.5f, -1.8f, 105f) });

            // Zone 2: Bluff Terrace overlooking the Scales.
            Post("Scale Terrace Guardians",
                new[] { (primaryMelee, -43.5f, 27.5f, 165f), (fastMelee, -50.5f, 33.5f, 145f) },
                new[] { (ranged, -41.5f, 35.5f, 195f) });

            // Zone 3: King's Square mirrored plaza around the sunken fountain.
            Post("King's Square Guardians",
                new[] { (heavyMelee, -4.8f, 49.5f, 165f), (gleaner ?? primaryMelee, 5.2f, 49.2f, 200f), (ranged, 1.5f, 61.0f, 180f) },
                new[] { (primaryMelee, -5.2f, 59.5f, 150f) });

            // Zone 4: Hanging Garden overgrown terrace ambush.
            Post("Hanging Garden Ambush",
                new[] { (gleaner ?? primaryMelee, 1.8f, 84.8f, 170f), (trap, 7.6f, 88.4f, 210f) },
                new[] { (ranged, -2.2f, 89.2f, 145f) });

            // Zone 5: Drowned Hand court on the glass lake (clearing this shatters the locked OC_Gate0..4 lake gates!).
            GuardPost drownedHand = Post("Drowned Hand Guardians",
                new[] { (gleaner ?? primaryMelee, -6.2f, 114.8f, 140f), (trap, 6.2f, 115.2f, 220f), (pipback ?? fastMelee, 0f, 124.2f, 180f) },
                new[] { (heavyMelee, -4.8f, 123.0f, 155f) });

            // Zone 6: Night Walk echo sentries standing watch on the three glass-lake contemplation plazas.
            Post("Night Walk Sentries",
                new[] { (gleaner ?? primaryMelee, -20.6f, 149.0f, 180f), (primaryMelee, 1.0f, 161.6f, 260f), (heavyMelee, 14.8f, 168.6f, 230f) },
                new[] { (ranged, -10.5f, 160.8f, 270f) });

            return drownedHand;
        }

        /// <summary>
        /// Locks the Drowned Hand's northern lake gates (<c>OC_Gate0..4</c>) with solid colliders and shimmering ward
        /// barriers that shatter open once the Drowned Hand guardian court is cleared.
        /// </summary>
        static void BuildDrownedHandGates(Transform land, PlayerJoinManager joinManager, GameObject hud, GuardPost drownedHandGuards)
        {
            Transform gateRoot = Child("Drowned Hand Lake Gate", null, new Vector3(0f, 0f, 118f)).transform;
            Material glow = TideLockSceneBuilder.Glow();

            var gateObjects = new List<Object>();
            var gateColliders = new List<Object>();

            // Add solid blocking seal across the north Night Walk mouth (0, 0, 130.4) plus link the OC_Gate0..4 meshes.
            GameObject northLock = SaltcoastUpperBuilder.Barrier("Night Walk Gate Seal", gateRoot, new Vector3(0f, 0f, 130.4f), 8.2f, 0f, glow);
            gateObjects.Add(northLock);
            foreach (Collider c in northLock.GetComponentsInChildren<Collider>(true))
            {
                gateColliders.Add(c);
            }

            // Lock OC_Gate0..4 visually & physically around the Drowned Hand court so clearing the court shatters them!
            for (int i = 0; i < 5; i++)
            {
                Transform gateModel = land.Find($"OC_Gate{i}");
                if (gateModel == null)
                {
                    continue;
                }

                // Only add collider on the northern Night Walk mouth gate (OC_Gate0) so the east entry from TO_PALM stays open.
                if (i == 0)
                {
                    var box = gateModel.gameObject.AddComponent<BoxCollider>();
                    Bounds b = new Bounds(new Vector3(0f, 1.4f, 130.5f), new Vector3(7.6f, 3.2f, 1.2f));
                    Renderer firstR = gateModel.GetComponentInChildren<Renderer>();
                    if (firstR != null)
                    {
                        b = firstR.bounds;
                    }

                    box.center = gateModel.InverseTransformPoint(b.center);
                    box.size = new Vector3(Mathf.Max(2f, b.size.x), Mathf.Max(2.6f, b.size.y), Mathf.Max(0.8f, b.size.z));
                    gateColliders.Add(box);
                }

                gateObjects.Add(gateModel.gameObject);
            }

            Caption gateCaption = WarFrontSceneBuilder.CreateCaption(hud.transform, "Drowned Hand Gate Prompt", 1f, -152f);
            var controller = gateRoot.gameObject.AddComponent<OldCapitalDrownedGate>();
            Set(controller,
                ("_joinManager", joinManager),
                ("_courtGuards", drownedHandGuards),
                ("_gates", gateObjects.ToArray()),
                ("_gateColliders", gateColliders.ToArray()),
                ("_caption", gateCaption),
                ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()));
        }

        /// <summary>
        /// Interactive Twin Echo Bell bridge-unlock puzzle on King's Square using the real sculpted TideLock
        /// <c>TL_Stand</c>, <c>TL_Bell</c>, and <c>TL_Conduit</c> models (matching TideLock/Saltcoast craft!).
        /// </summary>
        static void BuildEchoBellPuzzle(PlayerJoinManager joinManager, GameObject hud)
        {
            const string TideFolder = "Assets/Echo/Art/Environments/TideLock";
            Transform root = Child("King's Square Echo Gate", null, new Vector3(0f, 12f, 54f)).transform;
            Material glow = TideLockSceneBuilder.Glow();

            Vector3 eastSealPos = OnCapitalGround(10.8f, 52.3f);
            Vector3 stairSealPos = OnCapitalGround(8.4f, 61.6f);
            Vector3[] bellSpots = { OnCapitalGround(-7.6f, 56.4f), OnCapitalGround(7.6f, 56.4f) };
            Vector3[] conduitTargets = { stairSealPos, eastSealPos };

            var bells = new Object[2];
            var lights = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                Vector3 standPos = bellSpots[i];
                float yaw = i == 0 ? 15f : -15f;

                // Real sculpted TideLock bell stand & hanging bronze StrikeBell!
                GameObject stand = MillToSaltcoastBuilder.Place("TL_Stand", root, standPos, yaw, TideFolder);
                if (stand != null)
                {
                    stand.name = i == 0 ? "West Echo Bell Stand" : "East Echo Bell Stand";
                }

                StrikeBell strikeBell = TideLockSceneBuilder.Bell(root, standPos, i == 0 ? "West Echo Bell" : "East Echo Bell");
                strikeBell.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                bells[i] = strikeBell;

                // Carved stone conduit + glowing Echo/Glow strip linking each bell to the sealed bridges.
                Vector3 from = standPos + Vector3.up * 0.04f;
                Vector3 to = conduitTargets[i] + Vector3.up * 0.04f;
                Vector3 along = to - from;
                float conduitYaw = Quaternion.LookRotation(along).eulerAngles.y;
                GameObject conduit = MillToSaltcoastBuilder.Place("TL_Conduit", root, (from + to) * 0.5f, conduitYaw, TideFolder);
                if (conduit != null)
                {
                    conduit.transform.localScale = Vector3.Scale(conduit.transform.localScale, new Vector3(1f, 1f, Mathf.Max(0.5f, along.magnitude / 4.69f)));
                }

                TideLockSceneBuilder.LitLine(root, from, to, glow);

                var light = Child($"Bell Beacon {i + 1}", root, standPos + Vector3.up * 2.55f).AddComponent<SmallLight>();
                Set(light, ("_color", new Color(1.55f, 0.85f, 2.35f)), ("_reach", 10f));
                lights[i] = light;
            }

            // Shimmering seal barriers guarding King's Bridge East and Hanging Garden Staircase until both bells chime together.
            GameObject eastSeal = SaltcoastUpperBuilder.Barrier("King Bridge Seal", root, eastSealPos, 7.2f, 82f, glow);
            GameObject stairSeal = SaltcoastUpperBuilder.Barrier("Hanging Garden Seal", root, stairSealPos, 6.8f, 34f, glow);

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

        static OldCapitalBossCourt BuildBossCourt(PlayerJoinManager joinManager, GameObject hud, SmallLight[] hallLamps, Renderer[] hallFlames)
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
                ("_hallFlameRenderers", hallFlames.Cast<Object>().ToArray()),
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
            return bossCourt;
        }

        /// <summary>
        /// Builds the interactive Step of Choice grand finale altar behind the Lantern Keeper's Hall:
        /// sculpted floating golden Crown Pedestal flanked by royal Throne banners &amp; lanterns (left) and the
        /// glowing Morning Sapling blossom tree (right), illuminating with ascending light motes on completion.
        /// </summary>
        static void BuildFinaleAltar(PlayerJoinManager joinManager, OldCapitalBossCourt court)
        {
            Vector3 pedestalPos = new Vector3(0f, 2.2f, 226.5f);
            Transform altarRoot = Child("Step of Choice Altar", null, pedestalPos).transform;

            Material stoneMat = LoadOrCreateCapitalStoneMaterial("OC_pillarStone", new Color(0.86f, 0.82f, 0.90f));
            Material goldMat = LoadOrCreateCapitalStoneMaterial("OC_lanternBrass", new Color(0.92f, 0.76f, 0.36f));
            Material crownGlow = MillToSaltcoastBuilder.ModelMaterial("OC_altarCrownGlow", "Echo/Glow", Folder);
            crownGlow.SetColor("_BaseColor", new Color(1f, 0.86f, 0.38f));
            crownGlow.SetFloat("_Strength", 2.3f);
            EditorUtility.SetDirty(crownGlow);

            // Stepped circular altar dais at the center of the Step of Choice.
            GameObject step1 = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Dais Step 1", altarRoot, stoneMat);
            step1.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            step1.transform.localScale = new Vector3(4.2f, 0.1f, 4.2f);
            GameObject step2 = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Dais Trim", altarRoot, goldMat);
            step2.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            step2.transform.localScale = new Vector3(2.8f, 0.08f, 2.8f);

            // Floating sculpted golden Crown above the pedestal (reusing MillRun/MH_Shard.fbx in a radiant 3-shard crown).
            Transform floatingCrown = Child("Floating Finale Crown", altarRoot, pedestalPos + Vector3.up * 1.9f).transform;
            var shardFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Art/Environments/MillRun/MH_Shard.fbx");
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                Vector3 off = new Vector3(Mathf.Cos(a) * 0.32f, i == 0 ? 0.18f : 0f, Mathf.Sin(a) * 0.32f);
                GameObject piece;
                if (shardFbx != null)
                {
                    piece = (GameObject)PrefabUtility.InstantiatePrefab(shardFbx, floatingCrown);
                    PrefabUtility.UnpackPrefabInstance(piece, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    piece.transform.localPosition = off;
                    piece.transform.localRotation = Quaternion.Euler(0f, i * 120f, 14f);
                    piece.transform.localScale = Vector3.one * 0.85f;
                    foreach (Collider c in piece.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                }
                else
                {
                    piece = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, $"Crown Shard {i}", floatingCrown, crownGlow);
                    piece.transform.localPosition = off;
                    piece.transform.localRotation = Quaternion.Euler(0f, i * 120f, 16f);
                    piece.transform.localScale = new Vector3(0.28f, 0.72f, 0.28f);
                }

                foreach (Renderer r in piece.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterials = Enumerable.Repeat(crownGlow, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            // Translucent golden sanctuary halo ring around the pedestal.
            Mesh haloMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{Folder}/Cleaned/OC_SanctuaryHalo.asset");
            Material haloMat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/OC_floorHaloGold.mat");
            Transform altarHalo = Child("Altar Halo", altarRoot, pedestalPos + Vector3.up * 0.32f).transform;
            if (haloMesh != null && haloMat != null)
            {
                altarHalo.localScale = Vector3.one * 2.4f;
                altarHalo.gameObject.AddComponent<MeshFilter>().sharedMesh = haloMesh;
                var mr = altarHalo.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial = haloMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            // Left: Royal gold banners & sculpted sanctuary lanterns framing the Ancient Throne (-12.5, 2.2, 228.5).
            var bannerFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Art/Environments/WarFront/WF_BannerGold.fbx");
            if (bannerFbx != null)
            {
                foreach (Vector3 pos in new[] { new Vector3(-16.2f, 2.2f, 228.5f), new Vector3(-8.8f, 2.2f, 228.5f) })
                {
                    var b = (GameObject)PrefabUtility.InstantiatePrefab(bannerFbx, altarRoot);
                    PrefabUtility.UnpackPrefabInstance(b, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    b.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 180f, 0f));
                    b.transform.localScale *= 1.3f;
                    foreach (Collider c in b.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                }
            }

            Material altarFlame = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/OC_lanternFlame.mat") ?? crownGlow;
            BuildSculptedLantern(altarRoot, "Altar Lantern West", new Vector3(-6.2f, 2.2f, 224.2f), 1.05f, new Color(2.6f, 1.95f, 0.8f), 14f, stoneMat, goldMat, altarFlame);
            BuildSculptedLantern(altarRoot, "Altar Lantern East", new Vector3(6.2f, 2.2f, 224.2f), 1.05f, new Color(2.2f, 2.25f, 1.15f), 14f, stoneMat, goldMat, altarFlame);

            // Right: Sculpted Morning Blossom Sapling (12.5, 2.2, 228.5) offering renewal.
            var saplingFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Art/Environments/OrchardCrossing/OC_PearTree.fbx")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Art/Environments/MillCourt/MC_Blossom.fbx");
            if (saplingFbx != null)
            {
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(saplingFbx, altarRoot);
                PrefabUtility.UnpackPrefabInstance(tree, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                tree.name = "Morning Memory Sapling";
                tree.transform.SetPositionAndRotation(new Vector3(12.5f, 2.2f, 228.5f), Quaternion.Euler(0f, 25f, 0f));
                tree.transform.localScale *= 0.82f;
                foreach (Collider c in tree.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            }

            // Dramatic contrast lights: Golden Throne (left), Radiant Crown (center), Morning Sapling (right).
            SmallLight MakeAltarLight(string label, Vector3 pos, Color col, float reach)
            {
                var l = Child(label, altarRoot, pos).AddComponent<SmallLight>();
                Set(l, ("_color", col), ("_reach", reach));
                return l;
            }

            SmallLight throneLight = MakeAltarLight("Throne Gold Light", new Vector3(-12.5f, 5.2f, 228.5f), new Color(2.6f, 1.85f, 0.7f), 16f);
            SmallLight crownLight = MakeAltarLight("Crown Altar Light", new Vector3(0f, 5.0f, 226.5f), new Color(2.5f, 2.1f, 1.35f), 16f);
            SmallLight saplingLight = MakeAltarLight("Sapling Morning Light", new Vector3(12.5f, 5.2f, 228.5f), new Color(1.75f, 2.35f, 1.55f), 16f);

            Material mote = Unshaded("OC_altarMote", new Color(1.8f, 1.6f, 0.9f), Folder);
            var altar = altarRoot.gameObject.AddComponent<OldCapitalFinaleAltar>();
            Set(altar,
                ("_joinManager", joinManager),
                ("_court", court),
                ("_floatingCrown", floatingCrown),
                ("_altarHalo", altarHalo),
                ("_altarLights", new Object[] { throneLight, crownLight, saplingLight }),
                ("_moteMaterial", mote),
                ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()));
        }
    }
}
