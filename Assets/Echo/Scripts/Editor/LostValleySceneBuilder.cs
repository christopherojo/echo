using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Awakening;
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
    /// Generates the Lost Valley (docs/design/levels/lost-valley.md): three homes round a deep whose last morning can't end, each
    /// giving a stretch of the bridge back once it has what it is missing. The land is Art/Blender/Claude/LostValleyLand, at Unity's own
    /// coordinates; its places.json says where things go. Run with -executeMethod Echo.Editor.LostValleySceneBuilder.Build.
    /// </summary>
    public static class LostValleySceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/LostValley.unity";
        public const string Stage = "LostValley";
        const string Source = "Art/Blender/Claude/LostValleyLand/FBX";
        const string Folder = "Assets/Echo/Art/Environments/LostValleyLand";
        const string LandName = "Lost Valley Land";
        const string LevelPath = "Assets/Echo/Config/LostValleyLevel.asset";

        static readonly string[] Tiled = { "LV_Land", "LV_Cliff", "LV_Stone", "LV_Plants" };
        static readonly string[] Lit = { "LV_Far", "LV_Sky", "LV_Cloud", "LV_Glow", "LV_Water", "LV_Falls" };

        // From Art/Blender/Claude/LostValleyLand/land.py.
        const float BridgeHalfWide = 2.4f, BridgeHeight = 12f;
        static readonly Vector3 Mill = new Vector3(-46f, 5f, 65f), Washing = new Vector3(49f, 14f, 66f), Market = new Vector3(23f, 0f, 103f);
        internal static readonly Vector3 Court = new Vector3(4f, 19f, 204f);

        public static readonly Vector3 SpawnPosition = new Vector3(-0.6f, 17.05f, -20f);

        [Serializable]
        sealed class Spot
        {
            public float[] at;
            public float[] home;
            public float yaw;
            public float reach;
            public int seats;
        }

        [Serializable]
        sealed class Places
        {
            public SolidPlace[] solids;
            public float[] bell;
            public Spot wheel;
            public Spot brake;
            public Spot crank;
            public Spot line;
            public Spot pole;
            public float[] oven;
            public float[] guest;
            public float[] loaf;
            public float[] kite;
        }

        /// <summary>Where the bridge's piers stand (z).</summary>
        static readonly float[] Piers = { 45f, 53f, 61f, 69f, 77f, 108f, 115.5f, 123f, 130.5f, 138f, 143f, 148f, 153f };

        static Vector3 Land(float x, float z) => OnLand(x, z, LandName);

        [MenuItem("Echo/Build Lost Valley")]
        public static void Build()
        {
            string[] modules = Import();
            Bendable("LV_Cloths");
            ImportPeople();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            Places places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, modules, "LV_Land", "LV_Rail", Lit, places.solids, Folder);
            foreach (MeshFilter boards in land.Find("LV_Boards").GetComponentsInChildren<MeshFilter>())
            {
                boards.gameObject.AddComponent<MeshCollider>().sharedMesh = boards.sharedMesh;
                boards.GetComponent<Renderer>().enabled = false;
            }

            Physics.SyncTransforms();
            View("PearRoad", joinManager, Land(-6.4f, -9f), 14f, 26f, 0.3f, Stage);
            View("Bell", joinManager, Land(0f, 35f), 12f, 24f, 0.42f, Stage);
            View("NorthBank", joinManager, Land(0f, 162f), 10f, 24f, 0.5f, Stage);
            WarFrontSceneBuilder.CreateExit(null, joinManager, hud, Rect.MinMaxRect(-1f, 237f, 13f, 247f), "", null);
            Checkpoints(joinManager);

            AtmosphereBuilder.ApplyValley();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1500f;
            // Thin, pale air: one sees the whole valley from the pear road.
            Set(camera.GetComponent<CameraHaze>(), ("_ground", -2f), ("_depth", 72f));
            Set(new GameObject("Deep Mist").AddComponent<GorgeMist>(), ("_color", new Color(0.8f, 0.73f, 0.96f)), ("_top", -6.6f), ("_depth", 10f));

            BuildValley(places, joinManager);
            Petals(camera.transform);
            ValleyHoundsBuilder.Place(joinManager, hud, Court, Object.FindAnyObjectByType<ValleyMorning>());
            ValleyHoundsBuilder.PlaceRuns(joinManager, ArenaSceneBuilder.LoadOrCreateAsset<ValleyConfig>("Assets/Echo/Config/LostValley.asset"),
                Unshaded("LV_mote", new Color(1.7f, 1.6f, 1.9f), Folder), LandName);
            LamplighterStages.LostValley(joinManager);
            hud.AddComponent<SceneFadeIn>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Lost Valley written to {ScenePath}");
        }

        static string[] Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["LV_painted"] = MillToSaltcoastBuilder.PaintedMaterial("LV_painted", outlined: true, Folder),
                ["LV_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("LV_leafy", outlined: false, Folder),
                ["LV_cloth"] = MillToSaltcoastBuilder.PaintedMaterial("LV_cloth", outlined: false, Folder),
                ["LV_far"] = MillToSaltcoastBuilder.PaintedMaterial("LV_far", outlined: false, Folder),
                ["LV_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("LV_cloud", outlined: false, Folder),
                ["LV_sky"] = Unshaded("LV_sky", Color.white, Folder),
                ["LV_glow"] = Unshaded("LV_glow", new Color(1.6f, 1.4f, 1.9f), Folder),
                ["LV_water"] = Water(),
            };
            Material ground = MillToSaltcoastBuilder.PaintedMaterial("LV_ground", outlined: false, Folder);
            materials["LV_unseen"] = ground;
            foreach (Material shaded in new[] { materials["LV_painted"], materials["LV_leafy"], materials["LV_cloth"], materials["LV_far"], ground })
            {
                shaded.SetFloat("_ShadowTint", 0.66f);
                shaded.SetColor("_ShadowHue", new Color(0.92f, 0.82f, 1.16f));
                shaded.SetFloat("_Tangled", 1f);
                shaded.SetColor("_Albedo", new Color(0.88f, 0.86f, 0.86f));
            }

            // The bridge comes back with its colours.
            Material given = MillToSaltcoastBuilder.PaintedMaterial("LV_given", outlined: true, Folder);
            given.SetFloat("_ShadowTint", 0.66f);
            given.SetColor("_ShadowHue", new Color(0.92f, 0.82f, 1.16f));
            materials["LV_far"].SetFloat("_Haze", 0f);
            materials["LV_far"].SetFloat("_Tangled", 0.6f);
            materials["LV_sky"].SetFloat("_Haze", 0f);
            Material cloud = materials["LV_cloud"];
            cloud.SetFloat("_ShadowTint", 0.92f);
            cloud.SetColor("_ShadowHue", new Color(0.94f, 0.88f, 1.1f));
            cloud.SetFloat("_Threshold", 0.12f);
            cloud.SetFloat("_Haze", 0.35f);
            ground.SetColor("_Albedo", new Color(0.6f, 0.61f, 0.54f)); // pale guards and pale creatures have to stand out from it
            foreach (Material material in materials.Values.Append(given))
            {
                EditorUtility.SetDirty(material);
            }

            string[] all = Directory.GetFiles(Source, "LV_*.fbx").Select(Path.GetFileNameWithoutExtension).OrderBy(name => name).ToArray();
            foreach (string module in all)
            {
                var own = new Dictionary<string, Material>(materials);
                if (module.StartsWith("LV_Land") || module.StartsWith("LV_Cliff"))
                {
                    own["LV_painted"] = ground; // its shade is painted on
                }
                else if (module.StartsWith("LV_Arch"))
                {
                    own["LV_painted"] = given;
                }
                else if (module == "LV_Falls")
                {
                    own["LV_water"] = Falls();
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }

            return all.Where(name => Lit.Contains(name) || name == "LV_Rail" || name == "LV_Boards" || Tiled.Any(tile => name.StartsWith(tile + "_"))).ToArray();
        }

        /// <summary>The game bends this one itself.</summary>
        static void Bendable(string module)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{module}.fbx");
            importer.isReadable = true;
            importer.SaveAndReimport();
        }

        static Material Water()
        {
            Material water = MillToSaltcoastBuilder.ModelMaterial("LV_water", "Echo/Water", Folder);
            water.SetColor("_Deep", new Color(0.3f, 0.5f, 0.74f));
            water.SetColor("_Bright", new Color(0.52f, 0.72f, 0.9f));
            water.SetColor("_Foam", new Color(0.95f, 0.93f, 1f));
            water.SetFloat("_Speed", 1.8f);
            water.SetFloat("_ShadowTint", 0.8f);
            water.SetFloat("_Tangled", 1f);
            return water;
        }

        static Material Falls()
        {
            Material falls = MillToSaltcoastBuilder.ModelMaterial("LV_falls", "Echo/Water", Folder);
            falls.CopyPropertiesFromMaterial(Water());
            falls.SetColor("_Deep", new Color(0.56f, 0.68f, 0.92f));
            falls.SetColor("_Bright", new Color(0.78f, 0.86f, 1f));
            falls.SetFloat("_Speed", 5f);
            EditorUtility.SetDirty(falls);
            return falls;
        }

        // ---- What the valley does ------------------------------------------------------------------------------------

        static void Checkpoints(PlayerJoinManager joinManager)
        {
            void Rest(string name, float x, float z, int order) =>
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, $"{name} Checkpoint", Land(x, z), order, LevelPath, 7f, again: true);
            Rest("Bell", 0f, 33f, 0);
            Rest("North Bank", 0f, 160f, 1);
        }

        static void BuildValley(Places places, PlayerJoinManager joinManager)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<ValleyConfig>("Assets/Echo/Config/LostValley.asset");
            Material debris = ArenaSceneBuilder.DebrisMaterial();
            Material mote = Unshaded("LV_mote", new Color(1.7f, 1.6f, 1.9f), Folder);
            Transform valley = new GameObject("Valley").transform;

            ValleyMorning morning = BuildBridge(places, valley, joinManager, config, debris, mote);
            Dictionary<string, GuardPost> called = PostGuards(new GameObject("Valley Guards").transform, joinManager);
            var deep = Child("Deep", valley, SpawnPosition).AddComponent<ValleyDeep>();
            BuildMill(places, valley, joinManager, config, morning, mote, deep, called);
            BuildWashing(places, valley, joinManager, config, morning, debris, mote, deep, called);
            BuildMarket(places, valley, joinManager, config, morning, mote, called);

            BuildKiteMaker(valley, joinManager, config, morning);

            // Below the bridge, and in every water, nobody gets any further.
            // Nor beside the mill's wheel: a jump off its boards, or off the jetty's open end, led up into the hills. The boards' round, the
            // shoal and the way between them are left out.
            Vector3[] from = { new Vector3(-24f, -30f, 46f), new Vector3(8f, -30f, 46f), new Vector3(-16f, -30f, 108.6f), new Vector3(10f, -30f, 117f),
                new Vector3(-76f, -30f, 28f), new Vector3(-60.3f, -30f, 28f), new Vector3(-57.5f, -30f, 28f), new Vector3(-56f, -30f, 28f), new Vector3(-56f, -30f, 35f),
                new Vector3(-47.4f, -30f, 35f), new Vector3(-46.1f, -30f, 28f), new Vector3(-45.6f, -30f, 45f), new Vector3(-57.5f, -30f, 45.7f), new Vector3(-60.3f, -30f, 49.2f) };
            Vector3[] to = { new Vector3(8f, 8f, 98f), new Vector3(24f, 8f, 88f), new Vector3(10f, 9f, 150f), new Vector3(16f, 9f, 150f),
                new Vector3(-60.3f, 20f, 57f), new Vector3(-57.5f, 20f, 46.3f), new Vector3(-56f, 20f, 41.6f), new Vector3(-46.1f, 3.9f, 35f), new Vector3(-54.8f, 3.9f, 36.5f),
                new Vector3(-46.1f, 3.9f, 36.5f), new Vector3(-30f, 3.9f, 45f), new Vector3(-30f, 3.9f, 53f), new Vector3(-56.6f, 3f, 46.3f), new Vector3(-45.7f, 3.9f, 57f) };
            Set(deep, ("_joinManager", joinManager), ("_config", config), ("_from", from), ("_to", to));
        }

        static ValleyMorning BuildBridge(Places places, Transform valley, PlayerJoinManager joinManager, ValleyConfig config, Material debris, Material mote)
        {
            Transform bridge = Child("Bridge", valley, Vector3.zero).transform;
            Material memory = MillToSaltcoastBuilder.ModelMaterial("LV_memory", "Echo/Memory", Folder);
            memory.SetColor("_Deep", new Color(0.5f, 0.34f, 0.9f));
            memory.SetColor("_Bright", new Color(0.66f, 0.5f, 0.98f));
            memory.SetColor("_Rim", new Color(0.9f, 0.8f, 1f));
            memory.SetFloat("_Alpha", 0.09f);
            memory.SetFloat("_RimStrength", 0.45f);
            EditorUtility.SetDirty(memory);
            var arches = new List<Object>();
            var ghosts = new List<Object>();
            var decks = new List<Object>();
            for (int i = 0; i + 1 < Piers.Length; i++)
            {
                GameObject arch = Child($"Arch {i}", bridge, Vector3.zero);
                Model($"LV_Arch{i}", arch.transform, Folder);
                arches.Add(arch.transform);
                GameObject ghost = Child($"Memory {i}", bridge, Vector3.zero);
                Model($"LV_Arch{i}", ghost.transform, Folder);
                foreach (Renderer part in ghost.GetComponentsInChildren<Renderer>())
                {
                    part.sharedMaterials = Enumerable.Repeat(memory, part.sharedMaterials.Length).ToArray();
                    part.shadowCastingMode = ShadowCastingMode.Off;
                }

                ghosts.Add(ghost);
                var deck = Child($"Deck {i}", bridge, new Vector3(0f, BridgeHeight - 0.5f, (Piers[i] + Piers[i + 1]) / 2f)).AddComponent<BoxCollider>();
                deck.size = new Vector3(BridgeHalfWide * 2f, 1f, Piers[i + 1] - Piers[i] + 0.1f);
                decks.Add(deck);
                foreach (int side in new[] { -1, 1 })
                {
                    // As tall as the rail everywhere else.
                    var wall = Child("Side", deck.transform, deck.transform.position + new Vector3(side * (BridgeHalfWide + 0.15f), 2.5f, 0f)).AddComponent<BoxCollider>();
                    wall.size = new Vector3(0.3f, 5f, deck.size.z);
                }
            }

            GameObject bell = Child("Bell", valley, At(places.bell));
            Model("LV_Bell", bell.transform, Folder);
            GameObject kite = Child("Kite", valley, At(places.kite));
            Model("LV_Kite", kite.transform, Folder);
            var ribbons = new List<Object>();
            Color[] dyes = { new Color(0.96f, 0.52f, 0.5f), new Color(1f, 0.84f, 0.5f), new Color(0.62f, 0.84f, 0.86f) };
            for (int i = 0; i < 3; i++)
            {
                GameObject ribbon = Child($"Ribbon {i}", kite.transform, kite.transform.position + new Vector3((i - 1) * 0.12f, -1.3f, 0f));
                Material dyed = Unshaded($"LV_ribbon{i}", dyes[i], Folder);
                foreach (Renderer part in Model("LV_Ribbon", ribbon.transform, Folder).GetComponentsInChildren<Renderer>())
                {
                    part.sharedMaterial = dyed;
                }

                ribbons.Add(ribbon.transform);
            }

            var morning = valley.gameObject.AddComponent<ValleyMorning>();
            Set(morning, ("_joinManager", joinManager), ("_config", config),
                ("_homes", new[] { Mill, Washing, Market }), ("_arches", arches.ToArray()), ("_ghosts", ghosts.ToArray()), ("_decks", decks.ToArray()),
                ("_kite", kite.transform), ("_ribbons", ribbons.ToArray()), ("_debrisMaterial", debris), ("_moteMaterial", mote));
            return morning;
        }

        // ---- Whoever is in the way -----------------------------------------------------------------------------------

        /// <summary>
        /// Small groups: never more than four at a time, and nobody on the bridge itself or on the way up to the Hounds. The Snareblooms lie
        /// in beds of their own, there from the start: they keep nobody of a group from coming, and no group has to be beaten for them.
        /// </summary>
        static Dictionary<string, GuardPost> PostGuards(Transform guards, PlayerJoinManager joinManager)
        {
            (Enemy g, Enemy s, Enemy p) = LostValleyFoeBuilder.Load();
            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo, bool called = false) =>
                HighmarchSceneBuilder.PostGuard(name, guards, joinManager, always, forTwo, called, Land, ArenaSceneBuilder.DebrisMaterial());

            // On every road and in some of the squares, for two about half as many again. They dig and come up elsewhere, up to 8 m from here.
            void Bed(string name, (float x, float z)[] always, params (float x, float z)[] forTwo)
            {
                (Enemy, float, float, float)[] Lie((float x, float z)[] places) => places.Select((at, i) => (s, at.x, at.z, 47f * i + at.x * 31f)).ToArray();
                GuardPost bed = Post($"{name} Flowers", Lie(always), Lie(forTwo));
                Set(bed, ("_maxActiveTogether", 5));
            }

            Bed("Orchard", new[] { (-12.6f, 7.4f), (-4f, 17f) }, (-8.6f, 13.4f));
            Bed("Mill Road", new[] { (-24.6f, 39.4f), (-36f, 47f) }, (-30f, 42f));
            Bed("Mill", new[] { (-41f, 60f) }, (-47f, 70f));
            Bed("Arch", new[] { (-30f, 98.6f), (-18f, 102f) }, (-24f, 100.4f));
            Bed("Market Road", new[] { (43f, 103f), (54f, 101f) }, (47.6f, 103f));
            Bed("Steps", new[] { (65.2f, 86.4f), (62.6f, 79.6f) }, (65.6f, 90f));
            Bed("Washing", new[] { (52f, 70f) }, (46f, 62f));
            Bed("Home Road", new[] { (26.6f, 43.8f), (33f, 47.5f) }, (20f, 40.6f));
            Bed("North Bank", new[] { (-3f, 164.4f) }, (2.6f, 162f));
            Bed("Hill", new[] { (-14.8f, 175.4f), (-9.6f, 186.8f) }, (-13.4f, 181f));

            // Down the pear road, once whoever flies the kite is well behind.
            Post("Orchard", new[] { (p, -5f, 17f, 220f) }, new[] { (p, -2f, 21f, 200f), (g, -1f, 24.6f, 200f) });
            Post("Bell Bank", new[] { (p, 3.6f, 38f, 200f) }, new[] { (p, -5f, 37f, 160f) });
            Post("Mill Road", new[] { (g, -28.6f, 41.4f, 110f), (p, -33f, 45f, 120f) }, new[] { (p, -37.4f, 48.6f, 130f) });
            Post("Mill", new[] { (g, -43.6f, 69.6f, 200f) }, new[] { (p, -50.6f, 67.6f, 160f), (p, -40f, 63f, 230f) });

            // Under the great arch, where there is a wall to roll them against. The last of them comes when two have fallen.
            Post("Arch", new[] { (p, -28f, 99f, 300f), (p, -21f, 101.6f, 290f) }, new[] { (g, -24.4f, 100.6f, 300f), (p, -33f, 96.4f, 310f), (g, -17f, 102.4f, 280f) });
            Post("Market Road", new[] { (g, 53.6f, 101.2f, 270f) }, new[] { (p, 50.4f, 101.4f, 270f), (p, 44f, 103.4f, 270f) });

            // Between the stones on the way up, and whoever watches them has this one rolling at their feet.
            Post("Steps", new[] { (p, 65.2f, 82.4f, 20f) }, new[] { (p, 60.6f, 77f, 60f) });

            // Few: whoever carries the pole up may have the pole's own guards behind them.
            Post("Washing", new[] { (g, 44.6f, 62f, 40f) }, new[] { (p, 48f, 60f, 20f) });
            Post("Home Road", new[] { (p, 30.6f, 46.6f, 50f) }, new[] { (g, 34.4f, 49f, 50f), (p, 23f, 41.8f, 60f) });

            // At the far end of the bridge, on firm ground, and far enough in that the last arch doesn't stand before them.
            Post("North Bank", new[] { (g, 2.8f, 165f, 190f), (p, -1f, 163f, 180f) }, new[] { (g, -3.6f, 165.6f, 170f), (p, -7.4f, 166.4f, 150f) });
            Post("Hill", new[] { (p, -13.6f, 180f, 190f), (g, -13.4f, 184f, 190f) }, new[] { (p, -10.6f, 186.4f, 210f), (p, -14f, 178f, 180f) });

            return new Dictionary<string, GuardPost>
            {
                ["Crank"] = Post("Crank", new[] { (p, -41.6f, 68f, 230f) }, new[] { (g, -47f, 72f, 180f), (p, -38.4f, 63.6f, 260f) }, called: true),
                ["Pole"] = Post("Pole", new[] { (p, 56f, 69f, 60f) }, new[] { (g, 52f, 60f, 40f) }, called: true),
                ["Queue"] = Post("Queue", new[] { (p, 15f, 104f, 90f), (p, 31f, 101f, 270f) }, new[] { (g, 24f, 95.4f, 0f) }, called: true),
                ["Queue Again"] = Post("Queue Again", new[] { (g, 31.6f, 104.6f, 260f) }, new[] { (p, 16f, 98f, 60f) }, called: true),
            };
        }

        // ---- The valley's people -------------------------------------------------------------------------------------

        const string PeopleSource = "Art/Blender/Claude/ValleyPeople";
        const string PeopleFolder = "Assets/Echo/Art/Characters/ValleyPeople";
        const string PeopleClips = PeopleFolder + "/People_Animations.fbx";

        static void ImportPeople()
        {
            ArenaSceneBuilder.EnsureFolder(PeopleFolder);
            // They have kept their colours: only the land has lost them.
            Material painted = MillToSaltcoastBuilder.PaintedMaterial("VP_painted", outlined: true, PeopleFolder);
            painted.SetFloat("_ShadowTint", 0.66f);
            EditorUtility.SetDirty(painted);
            Material light = Unshaded("VP_glow", new Color(0.91f, 0.86f, 1f) * 1.7f, PeopleFolder);
            foreach ((string name, string prefix) in new[] { ("KiteMaker", "KM"), ("Washer", "WA"), ("Miller", "MI"), ("Baker", "BA") })
            {
                WarFrontSceneBuilder.ImportPerson(PeopleSource, PeopleFolder, name, prefix, painted, light);
            }

            WarFrontSceneBuilder.ImportPersonClips($"{PeopleSource}/People_Animations.fbx", PeopleClips);
        }

        static AnimationClip Gesture(string name) => WarFrontSceneBuilder.Clip(PeopleClips, name);

        /// <param name="missing">What they do over and over, in vain.</param>
        static ValleyPerson Person(string name, string prefix, Transform parent, Vector3 at, float yaw, string missing, string finish, bool once)
        {
            GameObject root = Child(name, parent, at, Quaternion.Euler(0f, yaw, 0f));
            Animator animator = WarFrontSceneBuilder.PlacePerson(PeopleFolder, name, root.transform, Vector3.zero, true, Gesture(missing));
            var person = root.AddComponent<ValleyPerson>();
            Set(person, ("_animator", animator), ("_missing", Gesture(missing)), ("_fade", Gesture("Fade")), ("_once", once), ("_head", Bone(animator.transform, "head")));
            if (finish != null)
            {
                Set(person, ("_finish", Gesture(finish)));
            }

            return person;
        }

        static Transform Bone(Transform body, string name)
        {
            Transform bone = body.GetComponentsInChildren<Transform>().FirstOrDefault(one => one.name == name);
            if (bone == null)
            {
                Debug.LogError($"[Echo] {body.name} has no bone called {name}.");
            }

            return bone;
        }

        static GameObject InHand(ValleyPerson person, string bone, string model, Quaternion turn, float size)
        {
            Transform hand = Bone(person.transform, bone);
            GameObject held = Child(model, hand, hand.position);
            Model(model, held.transform, Folder);
            // The bone's own scale (from Blender's metres) must not make it bigger or smaller.
            held.transform.localRotation = turn;
            held.transform.localScale = Vector3.one * (size / hand.lossyScale.x);
            return held;
        }

        /// <summary>At the beginning beside the pear road, and again where the valley ends.</summary>
        static void BuildKiteMaker(Transform valley, PlayerJoinManager joinManager, ValleyConfig config, ValleyMorning morning)
        {
            KiteMaker Place(string name, Vector3 at, float yaw, string waits, params (string clip, float lasts)[] gestures)
            {
                ValleyPerson person = Person("KiteMaker", "KM", Child(name, valley, at).transform, at, yaw, waits, null, once: false);
                GameObject kite = InHand(person, "hold_l", "LV_Kite", Quaternion.identity, 0.22f);
                var maker = person.transform.parent.gameObject.AddComponent<KiteMaker>();
                Set(maker, ("_joinManager", joinManager), ("_config", config), ("_person", person), ("_kite", kite.transform));
                var serialized = new SerializedObject(maker);
                SerializedProperty list = serialized.FindProperty("_gestures");
                list.arraySize = gestures.Length;
                for (int i = 0; i < gestures.Length; i++)
                {
                    list.GetArrayElementAtIndex(i).FindPropertyRelative("Clip").objectReferenceValue = Gesture(gestures[i].clip);
                    list.GetArrayElementAtIndex(i).FindPropertyRelative("Lasts").floatValue = gestures[i].lasts;
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
                return maker;
            }

            KiteMaker first = Place("First Morning", Land(-5.24f, -6.68f), 233f, "KiteMaker_TieTail",
                ("KiteMaker_LookUp", 1.5f), ("KiteMaker_HoldOut", 2.4f), ("KiteMaker_LookPast", 3f), ("KiteMaker_LetFly", 3f));
            Set(first, ("_morning", morning), ("_letsGo", 3));

            KiteMaker last = Place("Last Morning", Land(10.8f, 231f), 190f, "KiteMaker_Stand", ("KiteMaker_HoldOut", 2.4f), ("KiteMaker_LookPast", 4f));
            var lantern = Child("Somebody's Lantern", valley, Land(8.6f, 221f) + Vector3.up * 1.5f).AddComponent<SmallLight>();
            Set(lantern, ("_color", new Color(2.6f, 1.7f, 0.7f)), ("_reach", 8f));
            Set(last, ("_letsGo", 1), ("_lantern", lantern));
        }

        static GameObject Glint(Transform on)
        {
            GameObject glint = Child("Glint", on, on.position + Vector3.up * 0.35f);
            Set(glint.AddComponent<SmallLight>(), ("_color", new Color(1.2f, 0.95f, 0.5f)), ("_reach", 3.2f));
            return glint;
        }

        /// <summary>The one ring of light for everything that wants somebody to stand still.</summary>
        static Material RingMaterial() => ArenaSceneBuilder.GlowMaterial("StandRing", new Color(1f, 0.74f, 0.26f), 0.9f);

        static void BuildMill(Places places, Transform valley, PlayerJoinManager joinManager, ValleyConfig config, ValleyMorning morning, Material mote, ValleyDeep deep, Dictionary<string, GuardPost> called)
        {
            GameObject root = Child("Mill Home", valley, Mill);
            GameObject wheel = Child("Wheel", root.transform, At(places.wheel.at));
            Model("LV_Wheel", wheel.transform, Folder);
            var seats = new List<Object>();
            for (int i = 0; i < places.wheel.seats; i++)
            {
                float angle = Mathf.PI * 2f * i / places.wheel.seats;
                GameObject seat = Child($"Seat {i}", root.transform, wheel.transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * places.wheel.reach);
                Model("LV_Seat", seat.transform, Folder);
                var boards = seat.AddComponent<BoxCollider>();
                boards.center = new Vector3(0f, -0.7f, 0f);
                boards.size = new Vector3(2.2f, 0.3f, 2.1f);
                seat.AddComponent<Rigidbody>().isKinematic = true;
                seats.Add(seat.transform);
            }

            GameObject brake = Child("Brake", root.transform, At(places.brake.at), Quaternion.Euler(0f, places.brake.yaw, 0f));
            Model("LV_Brake", brake.transform, Folder);
            GameObject crank = Child("Crank", root.transform, At(places.crank.at));
            GameObject thing = Child("Thing", crank.transform, crank.transform.position, Quaternion.Euler(0f, 40f, 0f));
            Model("LV_Crank", thing.transform, Folder);
            var missing = crank.AddComponent<MissingThing>();
            Set(missing, ("_config", config), ("_model", thing.transform), ("_glint", Glint(thing.transform)), ("_deep", deep), ("_moteMaterial", mote), ("_ringMaterial", RingMaterial()));
            var mill = root.AddComponent<MillHome>();
            // He reaches for the crank from in front of it.
            Vector3 hub = At(places.crank.home);
            ValleyPerson miller = Person("Miller", "MI", root.transform, Land(hub.x - 0.2f, hub.z - 0.96f), 0f, "Miller_ReachCrank", "Miller_TurnCrank", once: false);
            Set(mill, ("_ringMaterial", RingMaterial()), ("_brakeFoot", brake.transform.position.y - Mill.y));
            Set(mill, ("_called", new Object[] { called["Crank"] }), ("_miller", miller), ("_joinManager", joinManager), ("_config", config), ("_morning", morning), ("_home", 0), ("_wheel", wheel.transform), ("_seats", seats.ToArray()),
                ("_reach", places.wheel.reach), ("_brake", brake.transform), ("_crank", missing), ("_place", At(places.crank.home)));
        }

        static void BuildWashing(Places places, Transform valley, PlayerJoinManager joinManager, ValleyConfig config, ValleyMorning morning, Material debris, Material mote, ValleyDeep deep, Dictionary<string, GuardPost> called)
        {
            GameObject root = Child("Washing Home", valley, Washing);
            GameObject pole = Child("Pole", root.transform, At(places.pole.at), Quaternion.Euler(0f, places.pole.yaw, 0f));
            Model("LV_Pole", pole.transform, Folder);
            GameObject line = Child("Line", root.transform, At(places.line.at), Quaternion.Euler(0f, places.line.yaw, 0f));
            Model("LV_Cloths", line.transform, Folder);
            // It lies in the grass, but for the bit she holds on to. She waves to her right with the other hand: there the pole is.
            ValleyPerson washer = Person("Washer", "WA", root.transform, Land(46.3f, 73.17f), places.line.yaw, "Washer_HoldLine", "KiteMaker_Stand", once: false);
            Vector3 hand = line.transform.InverseTransformPoint(washer.transform.TransformPoint(new Vector3(-0.2f, 1.98f, 0.2f)));
            var washingLine = line.AddComponent<WashingLine>();
            Set(washingLine, ("_hand", hand.x), ("_held", hand.y), ("_height", line.transform.position.y - Washing.y));

            // One end of the pole leans in a forked stake, with a sheet that the wind has blown there.
            const float Lean = 1.5f, StakeAt = 1.5f;
            Vector3 stakeAt = pole.transform.position + pole.transform.right * StakeAt;
            Model("LV_Stake", Child("Stake", root.transform, Land(stakeAt.x, stakeAt.z), pole.transform.rotation).transform, Folder);
            Material cloth = MillToSaltcoastBuilder.PaintedMaterial("LV_sheet", outlined: false, Folder);
            cloth.SetFloat("_Cull", 0f);
            cloth.SetFloat("_ShadowTint", 0.72f);
            cloth.SetColor("_Albedo", new Color(1f, 0.56f, 0.5f));
            EditorUtility.SetDirty(cloth);
            GameObject sheet = Child("Blown Sheet", pole.transform, pole.transform.position + pole.transform.right * 1.85f + Vector3.up * 0.12f);
            sheet.AddComponent<BlownSheet>();
            sheet.GetComponent<MeshRenderer>().sharedMaterial = cloth;
            var holds = new List<Object>();
            for (int end = 0; end < 2; end++)
            {
                GameObject hold = Child($"Hold {end}", pole.transform, pole.transform.position + pole.transform.right * ((end == 1 ? 1f : -1f) * config.Grip), pole.transform.rotation);
                Model("LV_Hold", hold.transform, Folder);
                holds.Add(hold.transform);
            }

            Vector3 place = At(places.pole.home);
            Model("LV_Foot", Child("Foot", root.transform, place + Vector3.up * 0.36f).transform, Folder);
            var washing = root.AddComponent<WashingHome>();
            Set(washing, ("_lean", Lean), ("_holds", holds.ToArray()), ("_ringMaterial", RingMaterial()), ("_moteMaterial", mote), ("_deep", deep));
            Set(washing, ("_called", new Object[] { called["Pole"] }), ("_washer", washer), ("_joinManager", joinManager), ("_config", config), ("_morning", morning), ("_home", 1), ("_pole", pole.transform),
                ("_place", place), ("_line", washingLine), ("_glint", Glint(pole.transform)), ("_debrisMaterial", debris));
        }

        static void BuildMarket(Places places, Transform valley, PlayerJoinManager joinManager, ValleyConfig config, ValleyMorning morning, Material mote, Dictionary<string, GuardPost> called)
        {
            GameObject root = Child("Market Home", valley, Market);
            GameObject guest = Child("Guest", root.transform, At(places.guest));
            Material outline = MillToSaltcoastBuilder.ModelMaterial("LV_guest", "Echo/Memory", Folder);
            outline.SetFloat("_Alpha", 0.7f);
            outline.SetFloat("_RimStrength", 1.2f);
            EditorUtility.SetDirty(outline);
            AnimationClip waits = WarFrontSceneBuilder.Clip($"{SaltcoastMarketBuilder.PeopleFolder}/Resident_Animations.fbx", "ShopIdle");
            Animator person = WarFrontSceneBuilder.PlacePerson(SaltcoastMarketBuilder.PeopleFolder, "Customer", guest.transform, Vector3.zero, false, waits);
            foreach (Renderer part in person.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterials = Enumerable.Repeat(outline, part.sharedMaterials.Length).ToArray();
            }

            Set(guest.AddComponent<LoopingActor>(), ("_animator", person), ("_clip", waits));

            // She holds it out over the table, again and again.
            ValleyPerson baker = Person("Baker", "BA", root.transform, Land(places.loaf[0], places.loaf[2] + 1.01f), 180f, "Baker_OfferBread", "Baker_Give", once: true);
            GameObject loaf = InHand(baker, "hold_r", "LV_Loaf", Quaternion.LookRotation(Vector3.up, Vector3.forward), 0.8f);
            Material crust = Unshaded("LV_crust", Color.white, Folder);
            crust.SetFloat("_ShadowTint", 0.8f);
            foreach (Renderer part in loaf.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterials = Enumerable.Repeat(crust, part.sharedMaterials.Length).ToArray();
            }

            var shine = Child("Shine", loaf.transform, loaf.transform.position + Vector3.up * 0.4f).AddComponent<SmallLight>();
            Set(shine, ("_color", new Color(2.2f, 1.4f, 0.6f)), ("_reach", 4.5f));
            GameObject fire = Child("Fire", root.transform, At(places.oven));
            Model("LV_Fire", fire.transform, Folder);
            var glow = Child("Oven Glow", root.transform, fire.transform.position + Vector3.back * 1.2f).AddComponent<SmallLight>();
            Set(glow, ("_color", new Color(2.4f, 1.2f, 0.5f)), ("_reach", 6f));

            var market = root.AddComponent<MarketHome>();
            Set(market, ("_called", new Object[] { called["Queue"], called["Queue Again"] }), ("_baker", baker), ("_joinManager", joinManager), ("_config", config), ("_morning", morning), ("_home", 2), ("_guest", guest.transform), ("_loaf", loaf.transform),
                ("_loafLight", shine), ("_fire", fire.transform), ("_fireLight", glow), ("_moteMaterial", mote), ("_ringMaterial", RingMaterial()));
        }

        /// <summary>Blossom on the wind, wherever the camera goes.</summary>
        static void Petals(Transform camera)
        {
            ParticleSystem.MinMaxCurve Between(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
            ParticleSystem petals = Flakes("Petals", camera, 16f, Between(0.07f, 0.15f), Between(0.5f, 1.4f), Between(-0.9f, -0.35f));
            Material petal = MillToSaltcoastBuilder.ModelMaterial("LV_petal", "Universal Render Pipeline/Particles/Unlit", Folder);
            var renderer = petals.GetComponent<ParticleSystemRenderer>();
            petal.CopyPropertiesFromMaterial(renderer.sharedMaterial);
            petal.SetColor("_BaseColor", new Color(1.35f, 1.05f, 1.25f));
            petal.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            renderer.sharedMaterial = petal;
            EditorUtility.SetDirty(petal);
        }
    }
}
