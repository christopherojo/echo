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
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Generates Ashforge's cold works (docs/design/levels/ashforge.md): over a lake of slag to the casting yard, where the party
    /// casts the gear the hoist lacks, after it under the presses and through the bath, and up on the hoist to the Kiln Pangolin.
    /// The land is Art/Blender/Claude/AshforgeLand, at Unity's own coordinates; its places.json says where the moving parts go.
    /// Run with -executeMethod Echo.Editor.AshforgeSceneBuilder.Build.
    /// </summary>
    public static class AshforgeSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Ashforge.unity";
        public const string Stage = "Ashforge";
        const string Source = "Art/Blender/Claude/AshforgeLand/FBX";
        const string P0FixSource = "Art/Blender/Antigravity/p0_fixes/FBX";
        internal const string Folder = "Assets/Echo/Art/Environments/AshforgeLand";
        const string LandName = "Ashforge Land";

        /// <summary>Ground, cliffs, stone and plants come in tiles, so that what is far off screen isn't drawn.</summary>
        static readonly string[] Tiled = { "AF_Land", "AF_Cliff", "AF_Stone", "AF_Plants" };
        static readonly string[] Whole = { "AF_Light", "AF_Far", "AF_Sky", "AF_Cloud", "AF_Glow", "AF_Slag", "AF_Water", "AF_Rail" };
        static readonly string[] BackdropShadowExclusions =
        {
            "AF_Cliff", "AF_Land", "AF_Plants", "AF_Far", "AF_Sky", "AF_Cloud",
            "AF_Glow", "AF_Light", "AF_Slag", "AF_Water", "AF_BannerCrests",
        };
        static readonly string[] InstancedFolders = { "Assets/Echo/Art/Environments/AshforgeLand/" };

        public static readonly Vector3 SpawnPosition = new Vector3(-1f, 0.05f, 0f);

        // From Art/Blender/Claude/AshforgeLand/land.py.
        static readonly Vector3 Crane = new Vector3(54f, 9f, 92f);
        static readonly Vector3 QuayWheel = new Vector3(-17.4f, -3.2f, 14.6f);
        static readonly Vector3 SmithyWheel = new Vector3(20.4f, 7.4f, 81.4f);
        static readonly Rect Lake = Rect.MinMaxRect(18f, 18f, 72f, 70f);
        const float RingRadius = 8.5f, Tap = 90f, Slag = 0.95f, BarsZ = 58.5f;
        const int SideStation = 4;

        [Serializable]
        internal sealed class Places
        {
            public SolidPlace[] solids;
            public float[] tap;
            public MouldPlace[] moulds;
            public Triple[] presses;
            public float[] bath;
            public RailPlace[] rails;
            public float[] hub;
            public Triple[] sled;
            public Triple[] valves;
            public ChannelPlace[] channels;
        }

        [Serializable]
        internal sealed class MouldPlace
        {
            public int spokes;
            public float bearing;
            public float[] at;
        }

        [Serializable]
        internal sealed class RailPlace
        {
            public float[] at;
        }

        /// <summary>JsonUtility knows no lists of lists; <see cref="ReadPlaces"/> gives each inner one a name.</summary>
        [Serializable]
        internal sealed class Triple
        {
            public float[] at;
        }

        [Serializable]
        internal sealed class ChannelPlace
        {
            public int from;
            public int to;
            public float[] at;
            public float @long;
            public float yaw;
        }

        static Vector3 Land(float x, float z) => OnLand(x, z, LandName);

        [MenuItem("Echo/Build Ashforge")]
        public static void Build()
        {
            string[] modules = Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            Places places = ReadPlaces();
            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, modules, "AF_Land", "AF_Rail", new[] { "AF_Sky", "AF_Cloud", "AF_Far", "AF_Light", "AF_Glow", "AF_Slag", "AF_Water" }, places.solids, Folder);
            PlaceBannerCrests(land);
            Physics.SyncTransforms();

            View("Terrace", joinManager, SpawnPosition, 6f, 22f, 0.58f, Stage);
            View("Bank", joinManager, Land(22f, 44.4f), 24f, 23f, 0.4f, Stage);
            View("Landing", joinManager, Land(-38f, 91f), 6f, 22f, 0.56f, Stage);
            int order = 0;
            foreach ((string name, float x, float z) in new[] { ("Exchange", 0f, 41f), ("East Bank", 62f, 60.4f), ("Yard", 55f, 84.4f), ("Bath", 1.6f, 99f), ("Relief Track", -3f, 65f), ("Landing", -38f, 91f) })
            {
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, $"{name} Checkpoint", Land(x, z), ++order);
            }

            WarFrontSceneBuilder.CreateExit(null, joinManager, hud, Rect.MinMaxRect(-44.4f, 149.0f, -39.6f, 154.6f), Echo.Menus.SceneNames.Fenlight, null,
                travel: WarFrontSceneBuilder.TravelConfig("Assets/Echo/Config/FenlightTravel.asset", "Fenlight/", "Fenlight"));

            Transform guards = new GameObject("Ashforge Guards").transform;
            StageNotes notes = BuildWorks(places, joinManager, hud, guards);
            KilnArena court = KilnPangolinBuilder.Build(joinManager, hud, WarFrontSceneBuilder.CreateCaption(hud.transform, "Kiln Court Message", 1f, -225f), Molten(), StreamMesh());
            var silent = new SerializedObject(notes);
            silent.FindProperty("_ground").objectReferenceValue = court;
            silent.ApplyModifiedPropertiesWithoutUndo();
            BuildDarkTunnel(null, "Fenlight Exit Tunnel", new Vector3(-42f, 23.6f, 145.4f), width: 5.2f, height: 5.6f, length: 9.8f,
                AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/AF_far.mat"), $"{Folder}/AF_ExitTunnel.asset");

            hud.AddComponent<SceneFadeIn>();
            AtmosphereBuilder.ApplyForge();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1500f;
            var haze = new SerializedObject(camera.GetComponent<CameraHaze>());
            haze.FindProperty("_ground").floatValue = -4f;
            haze.ApplyModifiedPropertiesWithoutUndo();
            var mist = new SerializedObject(new GameObject("Gorge Mist").AddComponent<GorgeMist>());
            mist.FindProperty("_top").floatValue = -7f;
            mist.FindProperty("_depth").floatValue = 8f;
            mist.ApplyModifiedPropertiesWithoutUndo();
            Embers(camera.transform);
            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Ashforge written to {ScenePath}");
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

            // Log AF_Stone tile bounds for verification against playable extents.
            GameObject landRoot = roots.FirstOrDefault(go => go.name == LandName);
            if (landRoot != null)
            {
                foreach (Renderer r in landRoot.GetComponentsInChildren<Renderer>(false))
                {
                    if (r.name.StartsWith("AF_Stone_"))
                    {
                        Bounds b = r.bounds;
                        Debug.Log($"[EchoPerfTile] {r.name}: center=({b.center.x:F1},{b.center.y:F1},{b.center.z:F1}) size=({b.size.x:F1},{b.size.y:F1},{b.size.z:F1}) cast={r.shadowCastingMode}");
                    }
                }
            }

            Debug.Log($"[EchoPerf] Ashforge optimized: shadowsOff={shadowsOff}, dedupedMatSlots={deduped}, instancedMats={instanced}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static Places ReadPlaces()
        {
            string text = File.ReadAllText($"{Source}/places.json");
            foreach (string list in new[] { "presses", "sled", "valves" })
            {
                int from = text.IndexOf($"\"{list}\": [", StringComparison.Ordinal);
                int start = text.IndexOf('[', from) + 1, end = text.IndexOf("]\n ]", start, StringComparison.Ordinal);
                if (end < 0)
                {
                    end = text.IndexOf("]\r\n ]", start, StringComparison.Ordinal);
                }

                string inner = text.Substring(start, end + 1 - start).Replace("[", "{\"at\": [").Replace("]", "]}");
                text = text.Substring(0, start) + inner + text.Substring(end + 1);
            }

            return JsonUtility.FromJson<Places>(text);
        }

        static string[] Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["AF_painted"] = MillToSaltcoastBuilder.PaintedMaterial("AF_painted", outlined: true, Folder),
                ["AF_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("AF_leafy", outlined: false, Folder),
                ["AF_far"] = MillToSaltcoastBuilder.PaintedMaterial("AF_far", outlined: false, Folder),
                ["AF_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("AF_cloud", outlined: false, Folder),
                ["AF_sky"] = Unshaded("AF_sky", Color.white, Folder),
                ["AF_light"] = Unshaded("AF_light", new Color(2.3f, 1.15f, 0.5f), Folder),
                ["AF_glow"] = Unshaded("AF_glow", new Color(1.7f, 1.35f, 2.2f), Folder),
                ["AF_molten"] = Molten(),
                ["AF_water"] = MillToSaltcoastBuilder.ModelMaterial("AF_water", "Echo/Water", Folder),
            };
            Material ground = MillToSaltcoastBuilder.PaintedMaterial("AF_ground", outlined: false, Folder);
            materials["AF_unseen"] = ground;
            foreach (string name in new[] { "AF_glow", "AF_light", "AF_sky" })
            {
                materials[name].SetFloat("_Gloom", 0f);
            }

            foreach (Material dry in new[] { materials["AF_painted"], materials["AF_leafy"], materials["AF_far"], ground })
            {
                // Shade on red brick goes to plum, never to black.
                dry.SetFloat("_ShadowTint", 0.62f);
                dry.SetColor("_ShadowHue", new Color(0.9f, 0.8f, 1.16f));
            }

            Material cloud = materials["AF_cloud"];
            cloud.SetFloat("_ShadowTint", 0.92f);
            cloud.SetColor("_ShadowHue", new Color(0.98f, 0.88f, 1.08f));
            cloud.SetFloat("_Threshold", 0.12f);
            cloud.SetFloat("_Haze", 0.35f);
            materials["AF_far"].SetFloat("_Haze", 0f);
            materials["AF_sky"].SetFloat("_Haze", 0f);
            materials["AF_water"].SetFloat("_Painted", 1f);
            materials["AF_water"].SetFloat("_Calm", 1f);
            materials["AF_water"].SetFloat("_Speed", 0.16f);

            string[] modules = Directory.GetFiles(Source, "AF_*.fbx").Select(Path.GetFileNameWithoutExtension)
                .Where(name => Whole.Contains(name) || Tiled.Any(tile => name.StartsWith(tile + "_"))).OrderBy(name => name).ToArray();
            foreach (string module in Directory.GetFiles(Source, "AF_*.fbx").Select(Path.GetFileNameWithoutExtension))
            {
                var own = new Dictionary<string, Material>(materials);
                if (module.StartsWith("AF_Land") || module.StartsWith("AF_Cliff"))
                {
                    own["AF_painted"] = ground; // its shade is painted on
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }

            string crestSrc = $"{P0FixSource}/AF_BannerCrests.fbx";
            string crestDst = $"{Folder}/AF_BannerCrests.fbx";
            if (File.Exists(crestSrc) || File.Exists(crestDst))
            {
                MillToSaltcoastBuilder.ImportModel(crestSrc, crestDst, materials);
            }

            return modules;
        }

        /// <summary>Places bold royal-violet branching-tree crests covering the sub-pixel vertical slivers on Ashforge's linen banners.</summary>
        static void PlaceBannerCrests(Transform land)
        {
            GameObject crests = MillToSaltcoastBuilder.Place("AF_BannerCrests", land, Vector3.zero, 0f, Folder);
            if (crests == null)
            {
                return;
            }

            foreach (Renderer r in crests.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.gameObject.isStatic = true;
            }
        }

        /// <summary>Molten metal: orange that runs bright, under a dark skin. It is its own light.</summary>
        internal static Material Molten()
        {
            Material molten = MillToSaltcoastBuilder.ModelMaterial("AF_molten", "Echo/Water", Folder);
            molten.SetColor("_Deep", new Color(0.86f, 0.26f, 0.07f));
            molten.SetColor("_Bright", new Color(1.25f, 0.58f, 0.14f));
            molten.SetColor("_Foam", new Color(0.25f, 0.13f, 0.16f));
            molten.SetFloat("_Speed", 1.5f);
            molten.SetFloat("_ShadowTint", 1f);
            return molten;
        }

        // ---- The works ---------------------------------------------------------------------------------------------

        /// <summary>Returns what speaks in the stage.</summary>
        static StageNotes BuildWorks(Places places, PlayerJoinManager joinManager, GameObject hud, Transform guards)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<AshforgeConfig>("Assets/Echo/Config/Ashforge.asset");
            Transform works = new GameObject("Works").transform;
            StageNotes notes = BuildNotes(places, works, joinManager, hud);
            HandWheel pressure = BuildWheel("Quay Main", QuayWheel, works, joinManager, config, notes,
                "Water runs up to the valves. The channels stay hard longer.", new Vector3(34f, 2f, 44f));
            HandWheel weight = BuildWheel("Counterweight", SmithyWheel, works, joinManager, config, notes,
                "A weight hangs on the hoist's chain. It will not drag so much.", new Vector3(-22.9f, 5.5f, 46.6f));
            BuildSlag(places, works, joinManager, config, notes, pressure);
            GuardPost[] called = PostGuards(guards, joinManager);
            PressWalk presses = BuildPresses(places, works, joinManager, config);
            Hoist hoist = BuildHoist(places, works, joinManager, config, notes, weight);
            CastGear gear = BuildGear(places, works, joinManager, config, notes, presses, hoist, called[4]);
            BuildYard(places, works, joinManager, config, notes, gear, called);
            return notes;
        }

        static void Wire(SerializedObject part, PlayerJoinManager joinManager, AshforgeConfig config, StageNotes notes = null)
        {
            part.FindProperty("_joinManager").objectReferenceValue = joinManager;
            part.FindProperty("_config").objectReferenceValue = config;
            if (part.FindProperty("_debrisMaterial") != null)
            {
                part.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            }

            if (notes != null)
            {
                part.FindProperty("_notes").objectReferenceValue = notes;
            }
        }

        static StageNotes BuildNotes(Places places, Transform works, PlayerJoinManager joinManager, GameObject hud)
        {
            (Vector3 at, float reach, string words)[] lines =
            {
                (At(places.hub) + Vector3.back * 4f, 7f, "The hoist's drive has lost a wheel. It had five spokes."),
                (At(places.valves[0].at), 4.6f, "Stay at a valve, and the channels beside it turn hard."),
                (Crane, 11f, "Strike the ladle round its ring. It fills under the tap, and pours where it stands still."),
                (QuayWheel, 4f, "A water main. Stay to turn it."),
                (SmithyWheel, 4f, "A counterweight. Stay to turn it."),
                (At(places.valves[4].at), 3.4f, "The field's main. Stay to turn it."),
            };
            var notes = Child("Notes", works, Vector3.zero).AddComponent<StageNotes>();
            var serialized = new SerializedObject(notes);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_message").objectReferenceValue = WarFrontSceneBuilder.CreateCaption(hud.transform, "Works Message", 1f, -225f);
            Fill(serialized.FindProperty("_places"), lines.Length, (item, i) => item.vector3Value = lines[i].at);
            Fill(serialized.FindProperty("_reaches"), lines.Length, (item, i) => item.floatValue = lines[i].reach);
            Fill(serialized.FindProperty("_words"), lines.Length, (item, i) => item.stringValue = lines[i].words);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return notes;
        }

        /// <summary>A pipe with a hand wheel on it. Returns the wheel.</summary>
        static Transform StandValve(Transform parent)
        {
            Model("AF_Valve", parent, Folder);
            var solid = parent.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0.02f, 0.06f, 0.31f);
            solid.size = new Vector3(0.96f, 2.52f, 1.56f);
            GameObject wheel = Child("Wheel", parent, parent.position + Vector3.up * 1.2f);
            Model("AF_Wheel", wheel.transform, Folder);
            return wheel.transform;
        }

        static HandWheel BuildWheel(string name, Vector3 at, Transform works, PlayerJoinManager joinManager, AshforgeConfig config, StageNotes notes, string words, Vector3 focusTarget = default)
        {
            GameObject root = Child(name, works, at);
            return Handle(root, StandValve(root.transform), joinManager, config, notes, words, focusTarget);
        }

        static HandWheel Handle(GameObject root, Transform wheel, PlayerJoinManager joinManager, AshforgeConfig config, StageNotes notes, string words, Vector3 focusTarget = default)
        {
            var hand = root.AddComponent<HandWheel>();
            var serialized = new SerializedObject(hand);
            Wire(serialized, joinManager, config, notes);
            serialized.FindProperty("_wheel").objectReferenceValue = wheel;
            serialized.FindProperty("_words").stringValue = words;
            if (focusTarget != default)
            {
                serialized.FindProperty("_hasFocusTarget").boolValue = true;
                serialized.FindProperty("_focusTarget").vector3Value = focusTarget;
                serialized.FindProperty("_focusDuration").floatValue = 1.3f;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return hand;
        }

        static void BuildSlag(Places places, Transform works, PlayerJoinManager joinManager, AshforgeConfig config, StageNotes notes, HandWheel pressure)
        {
            GameObject root = Child("Slag Field", works, Vector3.zero);
            var wheels = new List<Object>();
            var lavaMains = new List<Object>();
            HandWheel main = null;
            for (int i = 0; i < places.valves.Length; i++)
            {
                GameObject valve = Child($"Valve {i}", root.transform, At(places.valves[i].at));
                Transform wheel = StandValve(valve.transform);
                wheels.Add(wheel);
                if (i == SideStation)
                {
                    main = Handle(valve, wheel, joinManager, config, notes, "The main is open. The channels will not melt again.", new Vector3(45f, 2f, 42f));
                }
            }

            // Animated rising/falling capped molten main pillars around the slag pool (closed glowing dome top!).
            Material molten = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/AF_molten.mat");
            Mesh moltenPillarMesh = CappedMoltenPillarMesh();
            Vector3[] mainSpots =
            {
                new Vector3(40f, 0.1f, 31f), new Vector3(48f, 0.1f, 36f),
                new Vector3(33f, 0.1f, 52f), new Vector3(60f, 0.1f, 34f),
            };
            for (int m = 0; m < mainSpots.Length; m++)
            {
                GameObject pillar = new GameObject($"Lava Main {m + 1}");
                pillar.transform.SetParent(root.transform, false);
                pillar.transform.position = mainSpots[m];
                pillar.transform.localScale = new Vector3(2.1f, 1.4f, 2.1f);
                pillar.AddComponent<MeshFilter>().sharedMesh = moltenPillarMesh;
                var mr = pillar.AddComponent<MeshRenderer>();
                if (molten != null)
                {
                    mr.sharedMaterial = molten;
                }

                mr.shadowCastingMode = ShadowCastingMode.Off;
                lavaMains.Add(pillar.transform);
            }

            // Place Golden Hares across Ashforge; the 3rd hare sits on Main Stone as the bottom-main Easter Egg!
            List<GoldenHare> hares = GoldenHareBuilder.PlaceForScene(Echo.Menus.SceneNames.Ashforge, joinManager);
            GameObject secretReward = hares.Count >= 3 ? hares[2].gameObject : null;

            var crusts = new List<Object>();
            for (int i = 0; i < places.channels.Length; i++)
            {
                ChannelPlace place = places.channels[i];
                GameObject model = MillToSaltcoastBuilder.Place($"AF_Crust{i}", root.transform, Vector3.zero, 0f, Folder);
                GameObject crust = Child($"Channel {i}", root.transform, At(place.at), Quaternion.Euler(0f, place.yaw, 0f));
                model.transform.SetParent(crust.transform, true);
                var solid = crust.AddComponent<BoxCollider>();
                solid.center = Vector3.down * 0.3f;
                solid.size = new Vector3(3.5f, 0.6f, place.@long);
                crusts.Add(solid);
            }

            var field = root.AddComponent<SlagField>();
            var serialized = new SerializedObject(field);
            Wire(serialized, joinManager, config, notes);
            Fill(serialized.FindProperty("_wheels"), wheels);
            Fill(serialized.FindProperty("_channels"), places.channels.Length, (item, i) => item.vector2IntValue = new Vector2Int(places.channels[i].from, places.channels[i].to));
            Fill(serialized.FindProperty("_crusts"), crusts);
            Fill(serialized.FindProperty("_lavaMains"), lavaMains);
            if (secretReward != null)
            {
                serialized.FindProperty("_bottomMainReward").objectReferenceValue = secretReward;
            }

            serialized.FindProperty("_pressure").objectReferenceValue = pressure;
            serialized.FindProperty("_main").objectReferenceValue = main;
            serialized.FindProperty("_area").rectValue = Lake;
            serialized.FindProperty("_surface").floatValue = Slag;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static PressWalk BuildPresses(Places places, Transform works, PlayerJoinManager joinManager, AshforgeConfig config)
        {
            GameObject root = Child("Press Walk", works, Vector3.zero);
            var presses = new List<Object>();
            foreach (Triple place in places.presses)
            {
                GameObject press = Child("Press", root.transform, At(place.at));
                Model("AF_Hammer", Child("Hammer", press.transform, press.transform.position).transform, Folder);
                presses.Add(press.transform);
            }

            var walk = root.AddComponent<PressWalk>();
            var serialized = new SerializedObject(walk);
            Wire(serialized, joinManager, config);
            Fill(serialized.FindProperty("_presses"), presses);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return walk;
        }

        static void BuildYard(Places places, Transform works, PlayerJoinManager joinManager, AshforgeConfig config, StageNotes notes, CastGear gear, GuardPost[] called)
        {
            GameObject root = Child("Casting Yard", works, Crane);
            GameObject arm = Child("Arm", root.transform, Crane);
            Model("AF_Arm", arm.transform, Folder);
            GameObject ladle = Child("Ladle", root.transform, Crane + Vector3.forward * RingRadius);
            Model("AF_Ladle", ladle.transform, Folder);
            GameObject metal = Child("Metal", ladle.transform, ladle.transform.position);
            Model("AF_Brim", metal.transform, Folder);
            var struck = ladle.AddComponent<CapsuleCollider>();
            struck.isTrigger = true;
            struck.center = Vector3.up * 1.5f;
            struck.radius = 1.15f;
            struck.height = 3f;

            var stream = new GameObject("Stream");
            stream.transform.SetParent(root.transform, false);
            stream.AddComponent<MeshFilter>().sharedMesh = StreamMesh();
            var running = stream.AddComponent<MeshRenderer>();
            running.sharedMaterial = Molten();
            running.shadowCastingMode = ShadowCastingMode.Off;
            stream.SetActive(false);

            var moulds = new List<Object>();
            foreach (MouldPlace place in places.moulds)
            {
                GameObject mould = Child($"Mould {place.spokes}", root.transform, At(place.at));
                Model($"AF_Mould{place.spokes}", mould.transform, Folder);
                moulds.Add(mould);
            }

            var yard = root.AddComponent<CastingYard>();
            var serialized = new SerializedObject(yard);
            Wire(serialized, joinManager, config, notes);
            serialized.FindProperty("_gear").objectReferenceValue = gear;
            serialized.FindProperty("_radius").floatValue = RingRadius;
            serialized.FindProperty("_tapBearing").floatValue = Tap;
            Fill(serialized.FindProperty("_mouldBearings"), places.moulds.Length, (item, i) => item.floatValue = places.moulds[i].bearing);
            Fill(serialized.FindProperty("_mouldSpokes"), places.moulds.Length, (item, i) => item.intValue = places.moulds[i].spokes);
            serialized.FindProperty("_hubNoteAt").vector3Value = At(places.hub) + Vector3.back * 4f;
            serialized.FindProperty("_right").intValue = Array.FindIndex(places.moulds, place => place.spokes == 5);
            serialized.FindProperty("_randomizeMould").boolValue = true;
            serialized.FindProperty("_arm").objectReferenceValue = arm.transform;
            serialized.FindProperty("_ladle").objectReferenceValue = ladle.transform;
            serialized.FindProperty("_metal").objectReferenceValue = metal;
            serialized.FindProperty("_stream").objectReferenceValue = stream.transform;
            serialized.FindProperty("_tap").vector3Value = At(places.tap);
            Fill(serialized.FindProperty("_moulds"), moulds);
            Fill(serialized.FindProperty("_calls"), called.Take(3).ToArray());
            serialized.FindProperty("_spoiled").objectReferenceValue = called[3];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A pillar two metres high whose colours tell the water shader that it runs fast and has no skin.</summary>
        static Mesh StreamMesh()
        {
            string path = $"{Folder}/AF_Stream.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
            {
                return mesh;
            }

            const int sides = 12;
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                foreach (float y in new[] { 1f, -1f })
                {
                    points.Add(new Vector3(Mathf.Cos(angle) * 0.5f, y, Mathf.Sin(angle) * 0.5f));
                    uvs.Add(new Vector2(i * 0.3f, 1f - y));
                    colors.Add(new Color(0.05f, 1f, 0f));
                }

                if (i < sides)
                {
                    int a = i * 2;
                    triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }

            mesh = new Mesh { name = "AF_Stream", vertices = points.ToArray(), uv = uvs.ToArray(), colors = colors.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Closed glowing molten pillar with a domed top cap so Lava Mains look solid from elevated camera angles.</summary>
        static Mesh CappedMoltenPillarMesh()
        {
            string path = $"{Folder}/AF_MoltenPillar.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            const int sides = 14;
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                float c = Mathf.Cos(angle) * 0.5f, s = Mathf.Sin(angle) * 0.5f;
                points.Add(new Vector3(c, 1f, s));
                uvs.Add(new Vector2(i * 0.3f, 0f));
                colors.Add(new Color(0.06f, 1f, 0f));

                points.Add(new Vector3(c, -1f, s));
                uvs.Add(new Vector2(i * 0.3f, 2f));
                colors.Add(new Color(0.08f, 1f, 0f));

                if (i < sides)
                {
                    int a = i * 2;
                    triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }

            int centerIdx = points.Count;
            points.Add(new Vector3(0f, 1.16f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            colors.Add(new Color(0.02f, 0.85f, 0f));
            int ringStart = points.Count;
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                points.Add(new Vector3(Mathf.Cos(angle) * 0.5f, 1f, Mathf.Sin(angle) * 0.5f));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(angle) * 0.5f, 0.5f + Mathf.Sin(angle) * 0.5f));
                colors.Add(new Color(0.06f, 0.95f, 0f));
                if (i < sides)
                {
                    // Winding order facing +Y upward
                    triangles.AddRange(new[] { centerIdx, ringStart + i + 1, ringStart + i });
                }
            }

            var mesh = new Mesh { name = "AF_MoltenPillar", vertices = points.ToArray(), uv = uvs.ToArray(), colors = colors.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static CastGear BuildGear(Places places, Transform works, PlayerJoinManager joinManager, AshforgeConfig config, StageNotes notes, PressWalk presses, Hoist hoist, GuardPost ambush)
        {
            GameObject root = Child("Cast Gear", works, Vector3.zero);
            GameObject model = Child("Gear", root.transform, At(places.hub));
            Model("AF_Gear", model.transform, Folder);
            Vector3[] way = places.rails.Select(point => At(point.at)).ToArray();

            Vector3 across = Land(-3f, BarsZ);
            GameObject bars = Child("Relief Bars", root.transform, across);
            Model("AF_Bars", bars.transform, Folder);
            var wall = bars.AddComponent<BoxCollider>();
            wall.center = Vector3.up * 1.75f;
            wall.size = new Vector3(8.6f, 3.5f, 0.4f);

            var gear = root.AddComponent<CastGear>();
            var serialized = new SerializedObject(gear);
            Wire(serialized, joinManager, config, notes);
            serialized.FindProperty("_presses").objectReferenceValue = presses;
            serialized.FindProperty("_model").objectReferenceValue = model.transform;
            Fill(serialized.FindProperty("_way"), way.Length, (item, i) => item.vector3Value = way[i]);
            serialized.FindProperty("_bath").vector3Value = At(places.bath);
            serialized.FindProperty("_hub").vector3Value = At(places.hub);
            serialized.FindProperty("_bars").objectReferenceValue = bars.transform;
            serialized.FindProperty("_hoist").objectReferenceValue = hoist;
            serialized.FindProperty("_ambush").objectReferenceValue = ambush;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return gear;
        }

        static Hoist BuildHoist(Places places, Transform works, PlayerJoinManager joinManager, AshforgeConfig config, StageNotes notes, HandWheel weight)
        {
            Vector3 below = At(places.sled[0].at), above = At(places.sled[1].at);
            const float wide = 7.6f, deep = 6.6f, high = 4f;
            GameObject root = Child("Hoist", works, Vector3.zero);
            GameObject sled = Child("Sled", root.transform, below);
            Model("AF_Sled", sled.transform, Folder);
            var floor = sled.AddComponent<BoxCollider>();
            floor.center = Vector3.down * 0.25f;
            floor.size = new Vector3(wide, 0.5f, deep);
            sled.AddComponent<Rigidbody>().isKinematic = true;

            // Visible stylized iron safety bars & solid under-hoist curb (eliminates invisible fake-wall feel near hoist).
            Material paintedMat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/AF_painted.mat");
            Material glowMat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/AF_light.mat");
            Mesh barMesh = CreateVertexColoredBox("HoistBarMesh", new Color(0.24f, 0.19f, 0.19f), $"{Folder}/AF_HoistBar.asset");

            GameObject Wall(string name, Vector3 at, bool showRail, params (Vector3 centre, Vector3 size)[] walls)
            {
                GameObject wall = Child(name, root.transform, at);
                foreach ((Vector3 centre, Vector3 size) in walls)
                {
                    var box = wall.AddComponent<BoxCollider>();
                    box.center = centre + Vector3.up * (high / 2f);
                    box.size = new Vector3(size.x, high, size.z);
                    if (showRail)
                    {
                        bool alongX = size.x > size.z;
                        GameObject bar = new GameObject("Safety Bar");
                        bar.transform.SetParent(wall.transform, false);
                        bar.transform.localPosition = centre + Vector3.up * 0.72f;
                        bar.transform.localScale = new Vector3(alongX ? wide - 0.35f : 0.11f, 0.12f, alongX ? 0.11f : deep - 0.35f);
                        bar.AddComponent<MeshFilter>().sharedMesh = barMesh;
                        var mr = bar.AddComponent<MeshRenderer>();
                        if (paintedMat != null) mr.sharedMaterial = paintedMat;
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }

                return wall;
            }

            // Solid base skirt under the lower hoist dock so players never walk underneath the sled rails (07_ashforge_hoist_air_suspension.jpg).
            GameObject underSkirt = new GameObject("Hoist Under-Dock Blocker");
            underSkirt.transform.SetParent(root.transform, false);
            underSkirt.transform.position = below + Vector3.down * 1.6f;
            var skirtCol = underSkirt.AddComponent<BoxCollider>();
            skirtCol.size = new Vector3(wide + 0.2f, 3.0f, deep + 0.2f);

            // Stylized iron lantern posts perched cleanly atop the AF_Stone* brick parapet caps flanking the hoist entry.
            Transform landRoot = GameObject.Find(LandName)?.transform;
            var stoneFilters = new List<MeshFilter>();
            if (landRoot != null)
            {
                foreach (MeshFilter mf in landRoot.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.name.StartsWith("AF_Stone") && mf.sharedMesh != null)
                    {
                        stoneFilters.Add(mf);
                    }
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 probe = below + new Vector3(wide * 0.5f + 1.0f, 0f, side * (deep * 0.44f));
                float baseY = below.y + 1.42f;
                float best = float.NegativeInfinity;
                foreach (MeshFilter mf in stoneFilters)
                {
                    Vector3[] sv = mf.sharedMesh.vertices;
                    Transform st = mf.transform;
                    for (int vi = 0; vi < sv.Length; vi++)
                    {
                        Vector3 wv = st.TransformPoint(sv[vi]);
                        if (Mathf.Abs(wv.x - probe.x) < 0.6f && Mathf.Abs(wv.z - probe.z) < 0.6f && wv.y > below.y && wv.y < below.y + 2.5f && wv.y > best)
                        {
                            best = wv.y;
                        }
                    }
                }

                if (!float.IsNegativeInfinity(best))
                {
                    baseY = best;
                }

                GameObject post = new GameObject($"Hoist Guide Post {(side < 0 ? "South" : "North")}");
                post.transform.SetParent(root.transform, false);
                post.transform.position = new Vector3(probe.x, baseY + 0.42f, probe.z);
                post.transform.localScale = new Vector3(0.16f, 0.84f, 0.16f);
                post.AddComponent<MeshFilter>().sharedMesh = barMesh;
                var pr = post.AddComponent<MeshRenderer>();
                if (paintedMat != null) pr.sharedMaterial = paintedMat;
                pr.shadowCastingMode = ShadowCastingMode.Off;

                GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lamp.name = "Lamp Top";
                Object.DestroyImmediate(lamp.GetComponent<Collider>());
                lamp.transform.SetParent(post.transform, false);
                lamp.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                lamp.transform.localScale = new Vector3(1.8f, 0.44f, 1.8f);
                var lr = lamp.GetComponent<Renderer>();
                if (glowMat != null) lr.sharedMaterial = glowMat;
                lr.shadowCastingMode = ShadowCastingMode.Off;
            }

            (Vector3, Vector3) West = (Vector3.left * (wide / 2f + 0.2f), new Vector3(0.4f, 0f, deep + 0.8f)), East = (Vector3.right * (wide / 2f + 0.2f), new Vector3(0.4f, 0f, deep + 0.8f)),
                South = (Vector3.back * (deep / 2f + 0.2f), new Vector3(wide + 0.8f, 0f, 0.4f)), North = (Vector3.forward * (deep / 2f + 0.2f), new Vector3(wide + 0.8f, 0f, 0.4f));

            GameObject gateBelow = Wall("Gate Below", below, true, East);
            GameObject gateAbove = Wall("Gate Above", above, true, North);
            GameObject railsBelow = Wall("Rails Below", below, true, West, South, North);
            GameObject railsAbove = Wall("Rails Above", above, true, West, South, East);
            gateBelow.SetActive(false); // open at dock rest (matches Hoist.Present!)
            railsAbove.SetActive(false);

            (Enemy c, Enemy h, Enemy t) = LoadFoes();
            (Enemy prefab, float share, float x, float z, bool forTwo)[] boarders =
            {
                (c, 0.12f, -2.6f, 2.2f, false), (c, 0.12f, 2.6f, 2.2f, false), (h, 0.14f, 0f, 2.6f, true),
                (h, 0.38f, 2.8f, -2.2f, false), (t, 0.4f, -2.8f, 2.2f, false), (c, 0.4f, -2.8f, -2.2f, true), (h, 0.42f, 0f, 2.6f, true),
                (h, 0.66f, -2.6f, 0f, false), (h, 0.66f, 2.6f, 0f, false), (t, 0.68f, 0f, 2.6f, true), (c, 0.68f, 0f, -2.4f, true),
            };
            var hoist = root.AddComponent<Hoist>();
            var serialized = new SerializedObject(hoist);
            Wire(serialized, joinManager, config, notes);
            serialized.FindProperty("_sled").objectReferenceValue = sled.transform;
            serialized.FindProperty("_below").vector3Value = below;
            serialized.FindProperty("_above").vector3Value = above;
            serialized.FindProperty("_half").vector2Value = new Vector2(wide / 2f + 0.1f, deep / 2f + 0.1f);
            serialized.FindProperty("_gateBelow").objectReferenceValue = gateBelow;
            serialized.FindProperty("_gateAbove").objectReferenceValue = gateAbove;
            serialized.FindProperty("_railsBelow").objectReferenceValue = railsBelow;
            serialized.FindProperty("_railsAbove").objectReferenceValue = railsAbove;
            serialized.FindProperty("_counterweight").objectReferenceValue = weight;
            Fill(serialized.FindProperty("_boarders"), boarders.Length, (item, i) => item.objectReferenceValue = boarders[i].prefab);
            Fill(serialized.FindProperty("_boardAt"), boarders.Length, (item, i) => item.floatValue = boarders[i].share);
            Fill(serialized.FindProperty("_boardPlace"), boarders.Length, (item, i) => item.vector2Value = new Vector2(boarders[i].x, boarders[i].z));
            Fill(serialized.FindProperty("_boardForTwo"), boarders.Length, (item, i) => item.boolValue = boarders[i].forTwo);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return hoist;
        }

        // ---- Who is in the way -------------------------------------------------------------------------------------

        static (Enemy cinderfin, Enemy hookhand, Enemy slagtoad) LoadFoes() => AshforgeFoeBuilder.Load();

        /// <summary>
        /// First those who are always there, then those who join them while two play. Returns those who are called: when somebody
        /// comes into the yard, when the ladle is first full, when it has first poured, when it poured wrongly, and at the bath.
        /// </summary>
        static GuardPost[] PostGuards(Transform guards, PlayerJoinManager joinManager)
        {
            (Enemy c, Enemy h, Enemy t) = LoadFoes();
            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo, bool called = false) =>
                PostGuard(name, guards, joinManager, always, forTwo, called, Land, called ? ArenaSceneBuilder.DebrisMaterial() : null);

            Post("Bend", new[] { (c, 6.4f, 18.4f, 190f), (c, 3.6f, 22.6f, 180f) }, new[] { (h, 5.4f, 24f, 185f), (c, 7.8f, 14.4f, 200f) });
            Post("Quay", new[] { (h, -18.8f, 14.8f, 150f), (c, -15.4f, 11.4f, 140f) }, new[] { (t, -17.2f, 16.8f, 160f), (c, -20f, 11.4f, 100f), (h, -16.6f, 22f, 190f) });
            Post("Exchange", new[] { (c, 3.4f, 43f, 200f), (h, 6.2f, 40.6f, 230f), (t, -5f, 46.4f, 165f) },
                new[] { (h, -2.4f, 46f, 180f), (c, -6.2f, 42f, 130f), (c, 8f, 44.6f, 230f), (t, 5f, 48f, 200f) });

            // On the stones in the slag. They come over the channels while those are hard, and go with them when they melt.
            Post("South Stone", new[] { (c, 38.8f, 36.4f, 280f) }, new[] { (h, 36.4f, 35.6f, 310f) });
            Post("North Stone", new[] { (t, 39f, 53.4f, 220f) }, new[] { (c, 36.6f, 52.6f, 230f) });
            Post("Middle Stone", new[] { (h, 53.4f, 47.4f, 240f), (c, 50.6f, 44.6f, 260f) }, new[] { (t, 54.6f, 44.6f, 260f), (h, 51.4f, 48.4f, 220f) });
            Post("Main Stone", new[] { (t, 56.6f, 30.6f, 340f), (t, 53f, 30.4f, 10f) }, new[] { (h, 55f, 31.6f, 350f) });

            Post("Ascent", new[] { (h, 65.6f, 71.6f, 180f), (c, 64f, 77f, 150f) }, new[] { (c, 66.8f, 75.4f, 185f), (t, 60.6f, 80f, 130f) });
            Post("Smithy", new[] { (h, 19.6f, 79.4f, 270f), (c, 15.6f, 83.4f, 265f) }, new[] { (t, 21.8f, 81.8f, 265f), (h, 17.8f, 80.4f, 270f), (c, 14.6f, 80.8f, 270f) });
            Post("Press Walk", new[] { (h, 30.8f, 102.4f, 90f), (c, 23.2f, 101.6f, 90f), (t, 15.8f, 102.6f, 90f) }, new[] { (c, 30.8f, 100.8f, 90f), (h, 23.2f, 103.4f, 90f), (h, 7f, 101f, 90f) });
            Post("Relief Track", new[] { (c, 1.6f, 82f, 0f), (h, -1.4f, 72f, 10f) }, new[] { (h, 2f, 79.6f, 0f), (c, -3.4f, 70.2f, 10f), (t, -3f, 66f, 10f) });
            return new[]
            {
                Post("Yard", new[] { (c, 47f, 98.6f, 140f), (c, 61.4f, 98.8f, 220f) }, new[] { (h, 45f, 92f, 90f), (c, 63.4f, 91f, 270f) }, called: true),
                Post("First Metal", new[] { (h, 62.6f, 97f, 220f), (h, 46f, 96f, 130f) }, new[] { (t, 57.6f, 81.6f, 340f), (c, 49.4f, 82.6f, 20f), (c, 63f, 88f, 270f) }, called: true),
                Post("Second Metal", new[] { (h, 45.4f, 93.4f, 100f), (c, 49.6f, 101.4f, 150f), (t, 60.4f, 100.8f, 210f) }, new[] { (h, 62.8f, 88.4f, 280f), (c, 58.6f, 101.8f, 200f), (h, 47f, 87.6f, 60f) }, called: true),
                Post("Spoiled Metal", new[] { (c, 50f, 95f, 140f), (c, 58f, 95f, 220f) }, new[] { (h, 54f, 97.4f, 180f) }, called: true),
                Post("Bath", new[] { (h, 3.4f, 97f, 330f), (c, -4f, 100f, 60f), (c, 4.4f, 100.6f, 290f) }, new[] { (h, -3f, 96f, 20f), (t, 0f, 94.6f, 0f), (c, 5f, 98f, 310f) }, called: true),
            };
        }

        /// <summary>Sparks that float up and go where the camera goes.</summary>
        static void Embers(Transform camera)
        {
            ParticleSystem.MinMaxCurve Between(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
            ParticleSystem embers = Flakes("Embers", camera, 34f, Between(0.05f, 0.1f), Between(-0.5f, 0.5f), Between(0.5f, 1.5f));
            Material spark = MillToSaltcoastBuilder.ModelMaterial("AF_spark", "Universal Render Pipeline/Particles/Unlit", Folder);
            var renderer = embers.GetComponent<ParticleSystemRenderer>();
            spark.CopyPropertiesFromMaterial(renderer.sharedMaterial);
            spark.SetColor("_BaseColor", new Color(2.4f, 1.1f, 0.3f));
            spark.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            renderer.sharedMaterial = spark;
        }
    }
}
