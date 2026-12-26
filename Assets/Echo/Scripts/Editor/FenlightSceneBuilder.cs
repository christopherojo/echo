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
    /// Generates Fenlight (docs/design/levels/fenlight.md): the party's one light goes from the market over broken boardwalks to the net
    /// yard, through the lagoon's bed to the sluice, over the floats to the gate, and lights the great lantern there; behind it the
    /// Lantern Heron's court. The land is Art/Blender/Claude/FenlightLand, at Unity's own coordinates; its places.json says where
    /// things go. Run with -executeMethod Echo.Editor.FenlightSceneBuilder.Build.
    /// </summary>
    public static class FenlightSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Fenlight.unity";
        public const string Stage = "Fenlight";
        const string Source = "Art/Blender/Claude/FenlightLand/FBX";
        internal const string Folder = "Assets/Echo/Art/Environments/FenlightLand";
        const string LandName = "Fenlight Land";

        /// <summary>What stands high over the gate and its dam: from the heron's court the camera looks through it, so it has to fade by itself.</summary>
        static readonly Bounds GateRoofs = BuriedPassSceneBuilder.Within(new Vector3(-20f, 5.2f, 138f), new Vector3(24f, 20f, 146f));

        /// <summary>
        /// The parapet that is drawn right across the place where one jumps from the last float to the gate's terrace. The land has no collider
        /// for it there, so one went through a wall: it is taken out.
        /// </summary>
        static readonly Bounds LandingWall = BuriedPassSceneBuilder.Within(new Vector3(8.8f, 1.05f, 125.2f), new Vector3(12.4f, 2.8f, 130.2f));

        /// <summary>Where boards are missing on the way to the net yard: middle (x, z), half as long as this along the way, and its bearing (degrees from east).</summary>
        static readonly Vector4[] Gaps = { new Vector4(-11.4f, 38.3f, 1.8f, 180f), new Vector4(-22.6f, 39.5f, 1.8f, 158f) };

        /// <summary>Broken boards stick out over each gap. They look as if they carried, so the last of them does (m).</summary>
        const float Splinter = 0.1f;

        /// <summary>The two old roads down into the lagoon's bed: x and z of one corner, then of the other.</summary>
        static readonly Vector4[] Ramps = { new Vector4(-42f, 50f, -30f, 64f), new Vector4(5f, 76f, 17f, 90f) };

        /// <summary>The footbridge's leaf is as long as its gap (m), and hinged on the side the party comes from.</summary>
        const float LeafLong = 4.8f;

        /// <summary>Ground, cliffs, stone and plants come in tiles, so that what is far off screen isn't drawn.</summary>
        static readonly string[] Tiled = { "FL_Land", "FL_Cliff", "FL_Stone", "FL_Plants" };
        static readonly string[] Whole = { "FL_Light0", "FL_Light1", "FL_Light2", "FL_Light3", "FL_Far", "FL_Sky", "FL_Cloud", "FL_Glow", "FL_Water", "FL_Pool", "FL_Falls", "FL_Afloat", "FL_Deck", "FL_Rail" };
        static readonly string[] BackdropShadowExclusions =
        {
            "FL_Far", "FL_Sky", "FL_Cloud", "FL_Glow",
            "FL_Water", "FL_Pool", "FL_Falls", "FL_Afloat",
            "FL_Cliff", "FL_Plants",
        };
        static readonly string[] InstancedFolders = { "Assets/Echo/Art/Environments/FenlightLand/" };

        // From Art/Blender/Claude/FenlightLand/land.py.
        const float Deck = 1f, Bank = 0.74f;

        /// <summary>The lagoon's deepest mud, under the floats. It lies too deep to be seen, so the land has no model of it.</summary>
        const float Bed = -4.9f;
        internal static readonly Vector3 Court = new Vector3(2f, 0f, 168f);
        internal const float CourtRadius = 17.5f, CourtWater = 0.13f;

        /// <summary>Behind the round place at the end of the court's way.</summary>
        static readonly Vector3 WayOut = new Vector3(-1f, 2.2f, 201.6f);
        public static readonly Vector3 SpawnPosition = new Vector3(0f, Deck + 0.05f, 0f);

        [Serializable]
        internal sealed class Places
        {
            public SolidPlace[] solids;
            public LampPlace[] lamps;
            public float[] shrine;
            public Place[] beacons;
            public Place[] wheels;
            public Place[] floats;
            public Place[] reeds;
            public Place leaf;
            public float[] gate;
            public float[] great;
            public Place[] posts;
        }

        [Serializable]
        internal sealed class Place
        {
            public float[] at;
            public float size;
            public float yaw;
        }

        [Serializable]
        internal sealed class LampPlace
        {
            public float[] at;
            public float reach;
            public int quarter;
        }

        internal static Vector3 Land(float x, float z) => OnLand(x, z, LandName);

        [MenuItem("Echo/Build Fenlight")]
        public static void Build()
        {
            string[] modules = Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            Places places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, modules, "FL_Land", "FL_Rail", Whole.Where(name => name != "FL_Deck" && name != "FL_Rail").ToArray(), places.solids, Folder);
            foreach (MeshFilter boards in land.Find("FL_Deck").GetComponentsInChildren<MeshFilter>())
            {
                boards.gameObject.AddComponent<MeshCollider>().sharedMesh = boards.sharedMesh;
                boards.GetComponent<Renderer>().enabled = false;
            }

            foreach (Transform stone in land.Cast<Transform>().Where(one => one.name.StartsWith("FL_Stone")).ToArray())
            {
                BuriedPassSceneBuilder.StandAlone(stone, $"Gate Roofs {stone.name.Substring("FL_Stone".Length).Trim('_')}".Trim(), GateRoofs, default, Folder);
                string wall = $"Landing Wall {stone.name.Substring("FL_Stone".Length).Trim('_')}".Trim();
                BuriedPassSceneBuilder.StandAlone(stone, wall, LandingWall, default, Folder);
                GameObject cut = GameObject.Find(wall);
                if (cut != null)
                {
                    Object.DestroyImmediate(cut.transform.root.gameObject);
                }
            }

            foreach (Vector4 gap in Gaps)
            {
                EdgeBoards(land, gap);
            }

            Physics.SyncTransforms();
            View("Landing", joinManager, SpawnPosition, 8f, 23f, 0.56f, Stage);
            View("Gate", joinManager, Land(2f, 129f), 22f, 19.5f, 0.2f, Stage);
            CaveWay.WalkOn(WarFrontSceneBuilder.CreateExit(null, joinManager, hud, CaveWay.Leave(WayOut, 5f, 14f), Echo.Menus.SceneNames.LostValley, null));

            AtmosphereBuilder.ApplyFen();
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 108f;
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1500f;
            Set(camera.GetComponent<CameraHaze>(), ("_start", 13f), ("_depth", 66f), ("_ground", -3f));
            MirrorView mirror = null; // Detached floating planar reflections disabled on Fenlight water (08_fenlight_floating_reflections.jpg).

            BuildTown(places, land, joinManager, hud, camera, mirror);
            CaveWay.Build(land, "Fen Cave", WayOut, width: 5f, height: 4.4f, length: 14f, AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/FL_painted.mat"), Folder);
            hud.AddComponent<SceneFadeIn>();
            Fireflies(camera.transform);
            OptimizeScene(scene);
            LamplighterStages.Fenlight(joinManager);
            Transform hinge = GameObject.Find("Footbridge").transform;
            FenlightSignsBuilder.Build(joinManager, Object.FindAnyObjectByType<LanternTown>(), Object.FindAnyObjectByType<Lagoon>(),
                new[] { GameObject.Find("Beacon 0").GetComponent<FireSpot>(), GameObject.Find("Beacon 1").GetComponent<FireSpot>() }, hinge, hinge.Find("Leaf"));

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Fenlight written to {ScenePath}");
        }

        static void OptimizeScene(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            Transform[] rootTransforms = Array.ConvertAll(roots, go => go.transform);
            int shadowsOff = ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            int instanced = ScenePerfOptimizer.EnableGpuInstancing(rootTransforms, InstancedFolders);
            int deduped = ScenePerfOptimizer.DeduplicateIdenticalMaterials(rootTransforms);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            int batched = 0;
            foreach (Transform root in rootTransforms)
            {
                batched += ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots);
            }

            Debug.Log($"[EchoPerf] Fenlight optimized: shadowsOff={shadowsOff}, dedupedMatSlots={deduped}, instancedMats={instanced}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static string[] Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["FL_painted"] = MillToSaltcoastBuilder.PaintedMaterial("FL_painted", outlined: true, Folder),
                ["FL_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("FL_leafy", outlined: false, Folder),
                ["FL_far"] = MillToSaltcoastBuilder.PaintedMaterial("FL_far", outlined: false, Folder),
                ["FL_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("FL_cloud", outlined: false, Folder),
                ["FL_sky"] = Unshaded("FL_sky", Color.white, Folder),
                ["FL_glow"] = Unshaded("FL_glow", new Color(1.7f, 1.35f, 2.2f), Folder),
                ["FL_fire"] = Unshaded("FL_fire", new Color(1.55f, 1.12f, 0.75f), Folder),
                ["FL_water"] = Water(),
            };
            for (int i = 0; i < 4; i++)
            {
                materials[$"FL_light{i}"] = Unshaded("FL_light", Color.white, Folder);
            }

            Material ground = MillToSaltcoastBuilder.PaintedMaterial("FL_ground", outlined: false, Folder);
            materials["FL_unseen"] = ground;
            foreach (string name in new[] { "FL_glow", "FL_light0", "FL_sky", "FL_fire", "FL_cloud", "FL_far" })
            {
                materials[name].SetFloat("_Gloom", 0f);
            }

            foreach (Material dry in new[] { materials["FL_painted"], materials["FL_leafy"], materials["FL_far"], ground })
            {
                dry.SetFloat("_ShadowTint", 0.68f);
                dry.SetColor("_ShadowHue", new Color(0.88f, 0.84f, 1.18f));
            }

            Material cloud = materials["FL_cloud"];
            cloud.SetFloat("_ShadowTint", 0.92f);
            cloud.SetColor("_ShadowHue", new Color(0.92f, 0.88f, 1.12f));
            cloud.SetFloat("_Threshold", 0.12f);
            cloud.SetFloat("_Haze", 0.35f);
            materials["FL_far"].SetFloat("_Haze", 0f);
            materials["FL_sky"].SetFloat("_Haze", 0f);
            foreach (Material material in materials.Values)
            {
                EditorUtility.SetDirty(material);
            }

            string[] all = Directory.GetFiles(Source, "FL_*.fbx").Select(Path.GetFileNameWithoutExtension).OrderBy(name => name).ToArray();
            foreach (string module in all)
            {
                var own = new Dictionary<string, Material>(materials);
                if (module.StartsWith("FL_Land") || module.StartsWith("FL_Cliff"))
                {
                    own["FL_painted"] = ground; // its shade is painted on
                }
                else if (module == "FL_Pool" || module == "FL_Falls")
                {
                    own["FL_water"] = module == "FL_Pool" ? Pool() : Falls();
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }

            return all.Where(name => Whole.Contains(name) || Tiled.Any(tile => name.StartsWith(tile + "_"))).ToArray();
        }

        /// <summary>Clear, non-reflective marsh water so submerged stone paths remain inviting and free of detached reflections.</summary>
        static Material Water()
        {
            Material water = MillToSaltcoastBuilder.ModelMaterial("FL_water", "Echo/Water", Folder);
            water.SetColor("_Deep", new Color(0.14f, 0.22f, 0.48f));
            water.SetColor("_Bright", new Color(0.28f, 0.42f, 0.72f));
            water.SetColor("_Foam", new Color(0.74f, 0.80f, 1f));
            water.SetFloat("_Speed", 0.75f);
            water.SetFloat("_Calm", 1f);
            water.SetFloat("_Mirror", 0f);
            water.SetFloat("_Cover", 0.54f);
            water.SetFloat("_ShadowTint", 0.88f);
            water.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return water;
        }

        /// <summary>The court's: crystal-clear, ankle-deep, non-reflective so gold inlays and the Heron read cleanly.</summary>
        static Material Pool()
        {
            Material pool = MillToSaltcoastBuilder.ModelMaterial("FL_pool", "Echo/Water", Folder);
            pool.CopyPropertiesFromMaterial(Water());
            pool.SetColor("_Deep", new Color(0.19f, 0.24f, 0.52f));
            pool.SetColor("_Bright", new Color(0.25f, 0.31f, 0.62f));
            pool.SetColor("_Foam", new Color(0.68f, 0.74f, 0.96f));
            pool.SetFloat("_Speed", 0.3f);
            pool.SetFloat("_Calm", 0f);
            pool.SetFloat("_Mirror", 0f);
            pool.SetFloat("_Cover", 0.28f);
            pool.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(pool);
            return pool;
        }

        static Material Falls()
        {
            Material falls = MillToSaltcoastBuilder.ModelMaterial("FL_falls", "Echo/Water", Folder);
            falls.SetColor("_Deep", new Color(0.46f, 0.5f, 0.86f));
            falls.SetColor("_Bright", new Color(0.66f, 0.7f, 0.98f));
            falls.SetColor("_Foam", new Color(0.86f, 0.88f, 1f));
            falls.SetFloat("_Speed", 5f);
            falls.SetFloat("_ShadowTint", 0.9f);
            EditorUtility.SetDirty(falls);
            return falls;
        }

        // ---- The town ----------------------------------------------------------------------------------------------

        internal static void Set(Object part, params (string Field, object Value)[] values)
        {
            var serialized = new SerializedObject(part);
            foreach ((string field, object value) in values)
            {
                SerializedProperty property = serialized.FindProperty(field) ?? throw new InvalidOperationException($"{part.GetType().Name} has no {field}.");
                switch (value)
                {
                    case float number: property.floatValue = number; break;
                    case int number: property.intValue = number; break;
                    case bool yes: property.boolValue = yes; break;
                    case Vector2 at: property.vector2Value = at; break;
                    case Vector3 at: property.vector3Value = at; break;
                    case Vector4 at: property.vector4Value = at; break;
                    case Color color: property.colorValue = color; break;
                    case string words: property.stringValue = words; break;
                    case float[] list: Fill(property, list.Length, (item, i) => item.floatValue = list[i]); break;
                    case int[] list: Fill(property, list.Length, (item, i) => item.intValue = list[i]); break;
                    case Vector3[] list: Fill(property, list.Length, (item, i) => item.vector3Value = list[i]); break;
                    case Vector4[] list: Fill(property, list.Length, (item, i) => item.vector4Value = list[i]); break;
                    case string[] list: Fill(property, list.Length, (item, i) => item.stringValue = list[i]); break;
                    case Object[] list: Fill(property, list); break;
                    case Object thing: property.objectReferenceValue = thing; break;
                    default: throw new InvalidOperationException($"{part.GetType().Name}.{field}: nothing to put there.");
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildTown(Places places, Transform land, PlayerJoinManager joinManager, GameObject hud, Camera camera, MirrorView mirror)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<FenlightConfig>("Assets/Echo/Config/Fenlight.asset");
            Material debris = ArenaSceneBuilder.DebrisMaterial();
            Transform town = new GameObject("Town").transform;
            StageNotes notes = BuildNotes(town, joinManager, hud);
            GuardPost[] called = PostGuards(new GameObject("Fenlight Guards").transform, joinManager);
            Lagoon lagoon = BuildLagoon(places, land, town, joinManager, config, notes, mirror, called[2]);

            // The light, and what it is lit at.
            GameObject light = Child("Flame", town, At(places.shrine));
            GameObject lantern = Child("Lantern", light.transform, light.transform.position);
            Model("FL_Hand", lantern.transform, Folder);
            Transform inside = Fire(lantern.transform, new Vector3(0f, -0.7f, 0f), 0.44f);
            var flame = light.AddComponent<Flame>();
            Set(flame, ("_joinManager", joinManager), ("_config", config), ("_model", lantern.transform), ("_fire", inside), ("_debrisMaterial", debris), ("_lagoon", lagoon), ("_ringMaterial", RingMaterial()));

            BuildFire("Shrine", "FL_Shrine", At(places.shrine), 1.2f, 1.15f, 1.25f, town, joinManager, burns: true, lanternAt: InFront(places.shrine, 1.25f));
            Vector3[] back = { Land(-36f, 43f), Land(14f, 92.6f), Land(2f, 130.6f) };
            var beacons = new FireSpot[3];
            for (int i = 0; i < 3; i++)
            {
                beacons[i] = BuildFire($"Beacon {i}", "FL_Beacon", At(places.beacons[i].at), 1.36f, 1.35f, 1f, town, joinManager, burns: false, checkpoint: i + 1, comeBackAt: back[i] + Vector3.up * 0.05f, lanternAt: InFront(places.beacons[i].at, 1f));
            }

            foreach (Place place in places.reeds)
            {
                BuildReeds(place, town, config, flame, debris);
            }

            BuildSpare(new Vector3(-23.4f, Deck, 15.4f), town, joinManager, flame, debris);

            GameObject great = Child("Great Lantern", town, At(places.great));
            Renderer paper = Model("FL_Great", great.transform, Folder).GetComponentInChildren<Renderer>();
            Model("FL_GreatCage", great.transform, Folder);
            Dusk dusk = BuildDusk(places, land, town, camera, flame, paper);

            // Up, it stands like a wall right before whoever comes from the market: nobody takes that for a gap to jump.
            Quaternion turned = Quaternion.Euler(0f, places.leaf.yaw + 180f, 0f);
            GameObject leaf = Child("Footbridge", town, At(places.leaf.at) + turned * Vector3.forward * LeafLong, turned);
            GameObject turns = Child("Leaf", leaf.transform, leaf.transform.position, leaf.transform.rotation);
            Model("FL_Leaf", turns.transform, Folder);
            Floor(turns, new Vector3(0f, -0.15f, -2.4f), new Vector3(4.9f, 0.3f, 4.8f));
            GameObject gate = Child("Gate", town, At(places.gate));
            Model("FL_Gate", gate.transform, Folder);
            Floor(gate, new Vector3(0f, 2.3f, 0f), new Vector3(6f, 4.6f, 0.6f)); // no higher than it sinks
            Set(town.gameObject.AddComponent<LanternTown>(), ("_beacons", beacons), ("_dusk", dusk), ("_leaf", turns.transform), ("_gate", gate.transform),
                ("_posts", new Object[] { called[0], called[1] }));

            var posts = new List<FireSpot>();
            foreach (Place place in places.posts)
            {
                // Toward the middle, and its foot out of the water.
                Vector3 inward = (new Vector3(Court.x, 0f, Court.z) - new Vector3(place.at[0], 0f, place.at[2])).normalized * (0.6f + BesideFire);
                FireSpot post = BuildFire("Court Lantern", "FL_Post", At(place.at), 1.9f, 0.85f, 0.6f, town, joinManager, burns: true,
                    lanternAt: new Vector3(place.at[0], CourtWater + 0.02f, place.at[2]) + inward);
                var solid = post.gameObject.AddComponent<CapsuleCollider>();
                solid.center = Vector3.up;
                solid.radius = 0.5f;
                solid.height = 3f;
                posts.Add(post);
            }

            var words = (Caption)new SerializedObject(notes).FindProperty("_message").objectReferenceValue;
            Set(notes, ("_ground", LanternHeronBuilder.Build(joinManager, hud, words, posts.ToArray(), dusk, flame)));
        }

        /// <summary>The party's lantern waits so far from the foot of a fire (m).</summary>
        const float BesideFire = 0.95f;

        /// <summary>On the ground before a fire, a little to one side: whoever stands there doesn't hide it.</summary>
        static Vector3 InFront(float[] fire, float foot)
        {
            Vector3 off = new Vector3(0.35f, 0f, -0.94f) * (foot + BesideFire);
            return Land(fire[0] + off.x, fire[2] + off.z);
        }

        /// <summary>Gold light that lets the ground through: every ring round something that is taken by standing still.</summary>
        static Material RingMaterial() => ArenaSceneBuilder.GlowMaterial("StandRing", new Color(1f, 0.74f, 0.26f), 0.9f);

        /// <summary>A narrow floor along both sides of a gap, under the broken boards.</summary>
        static void EdgeBoards(Transform land, Vector4 gap)
        {
            Vector3 way = Quaternion.Euler(0f, -gap.w, 0f) * Vector3.right;
            foreach (float side in new[] { -1f, 1f })
            {
                GameObject edge = Child("Broken Board", land, new Vector3(gap.x, Deck, gap.y) + way * (side * (gap.z - Splinter * 0.5f)), Quaternion.Euler(0f, -gap.w, 0f));
                var box = edge.AddComponent<BoxCollider>();
                box.center = Vector3.down * 0.17f;
                box.size = new Vector3(Splinter, 0.3f, 4.8f);
            }
        }

        static void Floor(GameObject host, Vector3 center, Vector3 size)
        {
            var box = host.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            host.AddComponent<Rigidbody>().isKinematic = true;
        }

        static Transform Fire(Transform parent, Vector3 at, float size)
        {
            GameObject fire = Child("Fire", parent, parent.TransformPoint(at));
            Model("FL_Fire", fire.transform, Folder);
            fire.transform.localScale = Vector3.one * size;
            foreach (Renderer part in fire.GetComponentsInChildren<Renderer>())
            {
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            return fire.transform;
        }

        static FireSpot BuildFire(string name, string module, Vector3 at, float height, float size, float foot, Transform town, PlayerJoinManager joinManager,
            bool burns, int checkpoint = -1, Vector3 comeBackAt = default, Vector3 lanternAt = default)
        {
            GameObject root = Child(name, town, at);
            Model(module, root.transform, Folder);
            var spot = root.AddComponent<FireSpot>();
            Set(spot, ("_fire", Fire(root.transform, Vector3.up * height, size)), ("_burnsFirst", burns), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()),
                ("_checkpoint", checkpoint), ("_comeBackAt", comeBackAt), ("_joinManager", joinManager), ("_foot", foot), ("_lanternAt", lanternAt));
            return spot;
        }

        static void BuildReeds(Place place, Transform town, FenlightConfig config, Flame flame, Material debris)
        {
            GameObject root = Child("Dry Reeds", town, At(place.at), Quaternion.Euler(0f, place.yaw, 0f));
            GameObject model = Child("Reeds", root.transform, root.transform.position, root.transform.rotation);
            Model("FL_Reeds", model.transform, Folder);
            var wall = root.AddComponent<BoxCollider>();
            wall.center = new Vector3(0f, 2f, 0f);
            wall.size = new Vector3(7f, 4f, 1f);
            var fires = new Object[5];
            for (int i = 0; i < fires.Length; i++)
            {
                fires[i] = Fire(root.transform, new Vector3((i - 2) * 1.25f, 0f, 0.1f * (i % 2)), 1f);
            }

            Set(root.AddComponent<DryReeds>(), ("_config", config), ("_flame", flame), ("_model", model.transform), ("_wall", wall), ("_fires", fires), ("_debrisMaterial", debris));
        }

        static void BuildSpare(Vector3 at, Transform town, PlayerJoinManager joinManager, Flame flame, Material debris)
        {
            GameObject root = Child("Spare Lantern", town, at);
            GameObject model = Child("Lantern", root.transform, at + Vector3.up * 1.7f);
            Model("FL_Hand", model.transform, Folder).transform.localScale *= 1.35f;
            Set(root.AddComponent<SpareLantern>(), ("_joinManager", joinManager), ("_flame", flame), ("_model", model.transform), ("_debrisMaterial", debris));
            Set(Child("Glint", model.transform, model.transform.position + Vector3.down * 0.5f).AddComponent<SmallLight>(), ("_color", new Color(0.8f, 0.7f, 0.5f)), ("_reach", 3.5f));
        }

        static Lagoon BuildLagoon(Places places, Transform land, Transform town, PlayerJoinManager joinManager, FenlightConfig config, StageNotes notes, MirrorView mirror, GuardPost ambush)
        {
            GameObject root = Child("Lagoon", town, SpawnPosition);
            var wheels = new List<Object>();
            var lights = new List<Object>();
            foreach (Place place in places.wheels)
            {
                GameObject wheel = Child("Sluice Wheel", root.transform, At(place.at));
                Model("FL_Stand", wheel.transform, Folder);
                GameObject turn = Child("Turn", wheel.transform, wheel.transform.position + Vector3.up * 1.25f);
                Model("FL_Turn", turn.transform, Folder);
                wheels.Add(turn.transform);
                var light = Child("Wheel Light", wheel.transform, turn.transform.position + new Vector3(0f, 0.4f, -0.8f)).AddComponent<SmallLight>();
                Set(light, ("_color", new Color(1.6f, 1.05f, 0.45f)), ("_reach", 6f));
                lights.Add(light);
            }

            var floats = new List<Object>();
            var beds = new List<float>();
            foreach (Place place in places.floats)
            {
                Vector3 at = At(place.at);
                GameObject boards = Child("Float", root.transform, new Vector3(at.x, Bed + Bank, at.z), Quaternion.Euler(0f, place.yaw, 0f));
                Model("FL_Float", boards.transform, Folder);
                boards.transform.localScale = new Vector3(place.size / 4f, 1f, place.size / 4f);
                Floor(boards, new Vector3(0f, -0.2f, 0f), new Vector3(4.1f, 0.4f, 4.1f));
                floats.Add(boards.transform);
                beds.Add(Bed);
            }

            var lagoon = root.AddComponent<Lagoon>();
            Set(lagoon, ("_joinManager", joinManager), ("_config", config), ("_notes", notes), ("_afloat", new Object[] { land.Find("FL_Water"), land.Find("FL_Afloat") }),
                ("_floats", floats.ToArray()), ("_beds", beds.ToArray()), ("_wheels", wheels.ToArray()), ("_ambush", new Object[] { ambush }),
                // Under the landing and beside the first boardwalk, where there is no way up again.
                ("_sinks", new[] { new Vector4(-8f, -7f, 10.5f, 11f), new Vector4(14f, 17f, 25.5f, 42f) }),
                ("_shallows", Ramps), ("_ringMaterial", RingMaterial()), ("_wheelLights", lights.ToArray()),
                ("_pool", new Vector4(Court.x, Court.z, 26f, CourtWater)), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()));
            return lagoon;
        }

        static Dusk BuildDusk(Places places, Transform land, Transform town, Camera camera, Flame flame, Renderer great)
        {
            Vector3 hangs = At(places.great) + Vector3.down * 2.3f;
            var papers = new List<Object>();
            var whose = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                foreach (Renderer part in land.Find($"FL_Light{i}").GetComponentsInChildren<Renderer>())
                {
                    papers.Add(part);
                    whose.Add(i);
                }
            }

            papers.Add(great);
            whose.Add(3);
            var dusk = Child("Dusk", town, Vector3.zero).AddComponent<Dusk>();
            Set(dusk, ("_lamps", places.lamps.Select(lamp => new Vector4(lamp.at[0], lamp.at[1], lamp.at[2], lamp.reach)).Append(new Vector4(hangs.x, hangs.y, hangs.z - 2f, 19f)).ToArray()),
                ("_quarters", places.lamps.Select(lamp => lamp.quarter).Append(3).ToArray()), ("_papers", papers.ToArray()), ("_paperQuarters", whose.ToArray()), ("_camera", camera), ("_flame", flame));
            return dusk;
        }

        /// <summary>No place says anything: the stage shows what it wants. Only the court needs the caption.</summary>
        static StageNotes BuildNotes(Transform town, PlayerJoinManager joinManager, GameObject hud)
        {
            var notes = Child("Notes", town, Vector3.zero).AddComponent<StageNotes>();
            Set(notes, ("_joinManager", joinManager), ("_message", WarFrontSceneBuilder.CreateCaption(hud.transform, "Town Message", 1f, -225f)));
            return notes;
        }

        // ---- Who is in the way -------------------------------------------------------------------------------------

        /// <summary>Returns those who are called: at the first beacon, at the second, and when the sluice opens.</summary>
        static GuardPost[] PostGuards(Transform guards, PlayerJoinManager joinManager)
        {
            (Enemy w, Enemy s, Enemy f) = FenlightFoeBuilder.Load();
            Vector3 OverWater(float x, float z) => new Vector3(x, Deck, z);
            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo, bool called = false, bool air = false) =>
                PostGuard(name, guards, joinManager, always, forTwo, called, air ? OverWater : (Func<float, float, Vector3>)Land, called ? ArenaSceneBuilder.DebrisMaterial() : null);

            Post("Market", new[] { (w, 16.4f, 33.4f, 200f), (s, 6.6f, 32.6f, 170f), (s, 18f, 27.4f, 230f) }, new[] { (w, 8.4f, 34f, 170f), (s, 14.6f, 34.6f, 190f), (s, 4.6f, 28.6f, 120f) });
            Post("Broken Walk", new[] { (s, -16.4f, 38.4f, 90f) }, new[] { (w, -18f, 37f, 90f), (s, -17.6f, 39f, 90f) });
            Post("Boat House", new[] { (w, -21f, 14.6f, 130f) }, new[] { (w, -24f, 12.6f, 110f), (s, -20.6f, 11.6f, 130f) });
            Post("Boat Walk", new[] { (s, -29.4f, 25f, 160f) }, new[] { (s, -28f, 22.8f, 160f) });
            Post("Net Yard", new[] { (w, -34f, 46f, 140f), (w, -39.4f, 41f, 100f), (s, -36f, 49f, 170f) }, new[] { (w, -36.6f, 39.6f, 60f), (s, -31.6f, 48f, 160f), (s, -41.4f, 44.6f, 110f) });

            // Under the town. A few of its lanterns are none.
            Post("False Lights", new[] { (f, -29.6f, 71.4f, 150f), (f, -14f, 72f, 230f), (f, -6.6f, 61.4f, 330f), (f, 8.8f, 70.4f, 230f) }, Array.Empty<(Enemy, float, float, float)>()); // the two groups beside them come as well
            Post("Old Road", new[] { (w, -19.4f, 71.6f, 270f), (s, -22.4f, 72.4f, 260f) }, new[] { (w, -18.4f, 68.2f, 280f), (s, -16.6f, 70.4f, 270f) });
            Post("Old Square", new[] { (w, 1.6f, 65.4f, 260f), (w, 2.6f, 61.8f, 280f) }, new[] { (w, -2f, 60.8f, 300f), (s, 4f, 64f, 270f) });
            Post("Sluice", new[] { (w, 14f, 92f, 190f), (s, 9.4f, 95f, 160f) }, new[] { (w, 18f, 94.4f, 210f), (s, 18.6f, 90.6f, 210f) });
            Post("Gate", new[] { (w, -1.4f, 131.6f, 110f), (w, 5f, 133.6f, 130f), (s, 1.6f, 134f, 140f) }, new[] { (w, -3.4f, 127.4f, 90f), (s, 7.6f, 131f, 130f), (s, -4f, 134f, 120f) });

            // Moths over the open water, on the way across the floats. Few: whoever they hit there mostly goes in, and that costs a help.
            Post("Near Water", new[] { (s, 41.6f, 113f, 200f) }, new[] { (s, 34f, 111f, 160f) }, air: true);
            Post("Far Water", new[] { (s, 20.8f, 123.6f, 110f) }, new[] { (s, 14.4f, 121.4f, 100f) }, air: true);
            return new[]
            {
                Post("First Beacon", new[] { (s, -42f, 44f, 60f), (s, -32f, 41f, 320f) }, new[] { (w, -34f, 49.6f, 220f), (s, -38f, 38.4f, 0f) }, called: true),
                Post("Second Beacon", new[] { (w, 8.6f, 92f, 60f), (s, 19.6f, 97f, 260f) }, new[] { (w, 20f, 92.4f, 290f), (s, 7f, 97f, 90f), (s, 14f, 88f, 0f) }, called: true),
                Post("Open Sluice", new[] { (w, 20.4f, 95.6f, 90f), (w, 5.8f, 97f, 270f), (s, 14f, 99f, 180f) }, new[] { (w, 17f, 90f, 0f), (s, 24f, 96f, 90f), (w, 11f, 90f, 0f) }, called: true),
            };
        }

        /// <summary>Sparks over the reeds that go where the camera goes.</summary>
        static void Fireflies(Transform camera)
        {
            ParticleSystem.MinMaxCurve Between(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
            ParticleSystem flies = Flakes("Fireflies", camera, 14f, Between(0.04f, 0.08f), Between(-0.4f, 0.4f), Between(-0.15f, 0.3f));
            Material spark = MillToSaltcoastBuilder.ModelMaterial("FL_firefly", "Universal Render Pipeline/Particles/Unlit", Folder);
            var renderer = flies.GetComponent<ParticleSystemRenderer>();
            spark.CopyPropertiesFromMaterial(renderer.sharedMaterial);
            spark.SetColor("_BaseColor", new Color(2.2f, 1.8f, 0.7f));
            spark.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            renderer.sharedMaterial = spark;
        }
    }
}
