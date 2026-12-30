using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Awakening;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Session;
using Echo.UI;
using Echo.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the great ferry on Fenlight's marsh and the guard who steers it (docs/gameplay/guard-boss-ferry/DESIGN.md): a stage
    /// that is only its guard, from Fenlight over to the lost valley. The land and the ferry are Art/Blender/Claude/FenFerry.
    /// The ferry never moves: the marsh is carried past it and leaned about it (<see cref="LeaningWorld"/>), so nothing of the marsh is static.
    /// Run with -executeMethod Echo.Editor.FenFerrySceneBuilder.Build.
    /// </summary>
    public static class FenFerrySceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/FenFerry.unity";
        const string Source = "Art/Blender/Claude/FenFerry/FBX";
        const string Folder = "Assets/Echo/Art/Environments/FenFerry";
        const string Stage = Echo.Menus.SceneNames.FenFerry;

        static readonly string[] Marsh = { "FF_Land", "FF_Cliff", "FF_Stone", "FF_Plants", "FF_Light", "FF_Far", "FF_Sky", "FF_Cloud", "FF_Water", "FF_Afloat" };
        static readonly string[] Unshadowed = { "FF_Light", "FF_Far", "FF_Sky", "FF_Cloud" };
        static readonly string[] BackdropShadowExclusions = { "FF_Land", "FF_Cliff", "FF_Plants", "FF_Light", "FF_Far", "FF_Sky", "FF_Cloud", "FF_Water", "FF_Afloat" };
        static readonly string[] Boat =
        {
            "FF_Ferry", "FF_FerryLight", "FF_Wake", "FF_Lamp", "FF_LampLight", "FF_RailA", "FF_RailB", "FF_RailC", "FF_StumpA", "FF_StumpB", "FF_StumpC", "FF_Ramp", "FF_LoadA", "FF_LoadB", "FF_Lash",
        };

        // From Art/Blender/Claude/FenFerry/build.py: the planks lie this high over the water, the landing it goes to begins this far east.
        const float DeckHeight = 1.6f, Crossing = 60f, LandingFrom = 79.2f, LandingTo = 88.2f;
        const float RampLength = 5.2f, RampWidth = 5f, RampUp = 80f;

        /// <summary>The rail stands this far in from the deck's edge.</summary>
        const float RailIn = 0.22f;
        static readonly Vector3 Middle = new Vector3(0f, DeckHeight, 0f), Post = new Vector3(11.3f, DeckHeight, 0f);
        internal static readonly Vector3 SpawnPosition = new Vector3(-11.4f, DeckHeight + 0.05f, 0f);
        static readonly Vector2[] Loads =
        {
            new Vector2(-8f, 5.5f), new Vector2(0f, 7.4f), new Vector2(8f, 5.5f), new Vector2(8f, -5.5f), new Vector2(0f, -7.4f), new Vector2(-8f, -5.5f),
        };

        [MenuItem("Echo/Build Fen Ferry")]
        public static void Build()
        {
            Import();
            FerryWardenBuilder.Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            Transform marsh = new GameObject("Marsh").transform;
            PlaceModules(marsh, Marsh, "", "", Unshadowed, Array.Empty<SolidPlace>(), Folder);
            Landing(marsh);

            Transform ferry = Child("Ferry", null, Middle).transform;
            Hull(ferry);
            FerryWardenConfig config = FerryWardenBuilder.Config();
            var deck = new FerryDeck(config.DeckHalf, config.DeckCut, config.MastRadius, RampWidth);
            FerryRailBody[] rails = deck.Rails.Select((rail, i) => Rail(ferry, rail, i)).ToArray();
            FerryLoadBody[] loads = Loads.Select((at, i) => Load(ferry, at, i, config)).ToArray();
            Transform lamp = Child("Mast Lamp", ferry, Middle + new Vector3(0f, 5.65f, -1.35f)).transform;
            Put("FF_Lamp", lamp);
            Unshade(Put("FF_LampLight", lamp));

            AtmosphereBuilder.ApplyFen();
            // The sun belongs to the sky, not to the deck: shadows creep over the planks as it leans.
            AtmosphereBuilder.Sun().transform.SetParent(marsh, true);
            Transform wake = Child("Wake", ferry, Vector3.zero).transform;
            Unshade(Put("FF_Wake", wake));
            LeaningWorld leaning = Leaning(ferry, marsh, lamp, wake);
            GameObject ballast = FerryWardenBuilder.Ballast(ferry, Middle + new Vector3(0f, 2.75f, 0.5f), Quaternion.identity);
            FerryWarden warden = FerryWardenBuilder.Build(ferry, Middle, DeckHeight, Post, joinManager, hud, leaning, rails, loads, ballast);
            Arena(warden, rails[Array.FindLastIndex(deck.Rails.ToArray(), rail => rail.IsRamp && rail.Side == 2)].transform, joinManager, hud);

            WayInAndOut(ferry, config, joinManager, hud);

            hud.AddComponent<SceneFadeIn>();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1500f;
            var haze = new SerializedObject(camera.GetComponent<CameraHaze>());
            haze.FindProperty("_start").floatValue = 15f;
            haze.FindProperty("_depth").floatValue = 95f;
            haze.FindProperty("_ground").floatValue = 0f;
            haze.ApplyModifiedPropertiesWithoutUndo();
            Fireflies(camera.transform);
            SceneCollisionSanitizer.Sanitize(scene);
            Optimize(scene, marsh, ferry);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] The fen ferry written to {ScenePath}");
        }

        // ---- the way in and out -------------------------------------------------------------------------------------------------

        /// <summary>
        /// They come aboard at the western ramp, which is drawn up behind them, and the fire there is where they come back to: nearer to
        /// the mast the fight begins. They leave over the eastern ramp and up the landing, once it is down. Beside that ramp nothing
        /// holds them but these ropes, nor at the landing's edge.
        /// </summary>
        static void WayInAndOut(Transform ferry, FerryWardenConfig config, PlayerJoinManager joinManager, GameObject hud)
        {
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Ferry Checkpoint", new Vector3(-12.2f, DeckHeight, 0f), 1);
            float edge = config.DeckHalf.x, shore = LandingFrom - Crossing, beside = RampWidth * 0.5f + 0.15f;
            foreach (float side in new[] { -1f, 1f })
            {
                Block("Ramp Rope", ferry, new Vector3(edge + 0.1f, DeckHeight, side * beside - 0.1f), new Vector3(shore + 0.1f, DeckHeight + 3f, side * beside + 0.1f));
                Block("Shore Rope", ferry, new Vector3(shore - 0.1f, DeckHeight, side > 0f ? beside : -5.2f), new Vector3(shore + 0.1f, DeckHeight + 3f, side > 0f ? 5.2f : -beside));
            }

            JourneyBuilder.WayPastAGuard(Stage, Object.FindAnyObjectByType<BossGround>(), joinManager, hud,
                Rect.MinMaxRect(shore + 3.4f, -4.8f, LandingTo - Crossing + 3f, 4.8f), new Vector3(shore + 5f, DeckHeight, 0f), new Vector2(0.55f, 0f));
        }

        // ---- the marsh ----------------------------------------------------------------------------------------------------------

        /// <summary>The boards of the landing it comes to, and what keeps people on them.</summary>
        static void Landing(Transform marsh)
        {
            Transform landing = Child("Far Landing", marsh, Vector3.zero).transform;
            Block("Raft Boards", landing, new Vector3(LandingFrom - 0.2f, DeckHeight - 0.6f, -5f), new Vector3(LandingTo + 8f, DeckHeight, 5f));
            foreach (float side in new[] { -1f, 1f })
            {
                Block("Rope", landing, new Vector3(LandingFrom - 0.2f, DeckHeight, side * 5.2f - 0.15f), new Vector3(LandingTo + 8f, DeckHeight + 3f, side * 5.2f + 0.15f));
            }

            Block("End", landing, new Vector3(LandingTo + 5f, DeckHeight, -5f), new Vector3(LandingTo + 5.4f, DeckHeight + 3f, 5f));
        }

        // ---- the ferry ----------------------------------------------------------------------------------------------------------

        static GameObject Put(string module, Transform holder)
        {
            ClockhornRamBuilder.Part(module, holder, Folder);
            return holder.GetChild(holder.childCount - 1).gameObject;
        }

        static void Unshade(GameObject light)
        {
            foreach (Renderer renderer in light.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        /// <summary>
        /// The deck: a floor with cut corners, all of one height, and the mast. On a "raft" nobody puts crates and barrels, as on every
        /// other stage (<see cref="StageBreakableCratePlacer"/>): here everything that stands about has to slide.
        /// </summary>
        static void Hull(Transform ferry)
        {
            Put("FF_Ferry", ferry);
            Unshade(Put("FF_FerryLight", ferry));
            FerryWardenConfig config = FerryWardenBuilder.Config();
            float x = config.DeckHalf.x, z = config.DeckHalf.y, cut = config.DeckCut, low = DeckHeight - 1f;
            Block("Raft Deck Along", ferry, new Vector3(-x, low, cut - z), new Vector3(x, DeckHeight, z - cut));
            Block("Raft Deck Across", ferry, new Vector3(cut - x, low, -z), new Vector3(x - cut, DeckHeight, z));
            float side = cut * Mathf.Sqrt(2f), deep = 5f;
            foreach (int east in new[] { -1, 1 })
            {
                foreach (int north in new[] { -1, 1 })
                {
                    Vector3 outward = new Vector3(east, 0f, north).normalized;
                    Vector3 edge = new Vector3(east * (x - cut * 0.5f), DeckHeight - 0.5f, north * (z - cut * 0.5f));
                    GameObject corner = Child("Raft Deck Corner", ferry, edge - outward * (deep * 0.5f), Quaternion.LookRotation(outward));
                    corner.AddComponent<BoxCollider>().size = new Vector3(side, 1f, deep);
                }
            }

            var mast = Child("Mast", ferry, Middle).AddComponent<CapsuleCollider>();
            mast.radius = config.MastRadius;
            mast.height = 7.6f;
            mast.center = Vector3.up * 3f;
        }

        /// <summary>One piece of the rail, at the place the fight knows it by.</summary>
        static FerryRailBody Rail(Transform ferry, FerryRail rail, int index)
        {
            Vector2 at = rail.Middle - rail.Out * RailIn, along = (rail.To - rail.From).normalized;
            var outward = new Vector3(rail.Out.x, 0f, rail.Out.y);
            float length = Vector2.Distance(rail.From, rail.To);
            GameObject holder, whole, stumps;
            BoxCollider solid;
            if (rail.IsRamp)
            {
                // Turned so that +X looks outward from its hinge at the deck's edge, and drawn up.
                holder = Child($"Ramp {(rail.Out.x > 0f ? "East" : "West")}", ferry, Middle + new Vector3(rail.Middle.x, 0f, rail.Middle.y),
                    Quaternion.LookRotation(Vector3.Cross(outward, Vector3.up)) * Quaternion.Euler(0f, 0f, RampUp));
                whole = Child("Whole", holder.transform, holder.transform.position, holder.transform.rotation);
                Put("FF_Ramp", whole.transform);
                stumps = Child("Nothing", holder.transform, holder.transform.position);
                solid = holder.AddComponent<BoxCollider>();
                solid.center = new Vector3(RampLength * 0.5f, -0.15f, 0f);
                solid.size = new Vector3(RampLength, 0.3f, RampWidth);
            }
            else
            {
                string kind = Mathf.Abs(length - 4.75f) < 0.2f ? "A" : length > 5f ? "B" : "C";
                holder = Child($"Rail {index}", ferry, Middle + new Vector3(at.x, 0f, at.y), Quaternion.LookRotation(Vector3.Cross(new Vector3(along.x, 0f, along.y), Vector3.up)));
                whole = Child("Whole", holder.transform, holder.transform.position, holder.transform.rotation);
                Put($"FF_Rail{kind}", whole.transform);
                stumps = Child("Stumps", holder.transform, holder.transform.position, holder.transform.rotation);
                Put($"FF_Stump{kind}", stumps.transform);
                solid = holder.AddComponent<BoxCollider>();
                solid.center = Vector3.up * 0.6f;
                solid.size = new Vector3(length, 1.2f, 0.24f);
            }

            stumps.SetActive(false);
            var body = holder.AddComponent<FerryRailBody>();
            var serialized = new SerializedObject(body);
            serialized.FindProperty("_whole").objectReferenceValue = whole;
            serialized.FindProperty("_stumps").objectReferenceValue = stumps;
            serialized.FindProperty("_solid").objectReferenceValue = solid;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return body;
        }

        static FerryLoadBody Load(Transform ferry, Vector2 at, int index, FerryWardenConfig config)
        {
            GameObject holder = Child($"Load {index}", ferry, Middle + new Vector3(at.x, 0f, at.y));
            GameObject model = Child("Bale", holder.transform, holder.transform.position);
            Put(index % 2 == 0 ? "FF_LoadA" : "FF_LoadB", model.transform);
            model.transform.GetChild(0).localRotation = Quaternion.Euler(0f, index * 40f, 0f) * model.transform.GetChild(0).localRotation;
            GameObject lashing = Child("Lashing", holder.transform, holder.transform.position);
            Put("FF_Lash", lashing.transform);
            var solid = holder.AddComponent<BoxCollider>();
            solid.center = Vector3.up * (config.LoadHeight * 0.5f);
            solid.size = new Vector3(config.LoadRadius * 1.7f, config.LoadHeight, config.LoadRadius * 1.7f);
            var body = holder.AddComponent<FerryLoadBody>();
            var serialized = new SerializedObject(body);
            serialized.FindProperty("_model").objectReferenceValue = model;
            serialized.FindProperty("_lashing").objectReferenceValue = lashing;
            serialized.FindProperty("_solid").objectReferenceValue = solid;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return body;
        }

        static LeaningWorld Leaning(Transform ferry, Transform marsh, Transform lamp, Transform wake)
        {
            var leaning = ferry.gameObject.AddComponent<LeaningWorld>();
            var serialized = new SerializedObject(leaning);
            serialized.FindProperty("_world").objectReferenceValue = marsh;
            serialized.FindProperty("_pivot").objectReferenceValue = ferry;
            Fill(serialized.FindProperty("_hanging"), new Object[] { lamp });
            Fill(serialized.FindProperty("_beside"), new Object[] { wake });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return leaning;
        }

        // ---- the fight ----------------------------------------------------------------------------------------------------------

        static void Arena(FerryWarden warden, Transform ramp, PlayerJoinManager joinManager, GameObject hud)
        {
            Transform court = new GameObject("Ferry Court").transform;
            var arena = new SerializedObject(court.gameObject.AddComponent<FerryArena>());
            arena.FindProperty("_joinManager").objectReferenceValue = joinManager;
            arena.FindProperty("_warden").objectReferenceValue = warden;
            arena.FindProperty("_startZ").floatValue = -100f; // it starts along the deck, not across it
            arena.FindProperty("_crossing").floatValue = Crossing;
            arena.FindProperty("_ramp").objectReferenceValue = ramp;
            arena.FindProperty("_rampDown").floatValue = -RampUp;
            // Nothing has to be shut: there is water all round until it lands.
            arena.FindProperty("_wayBack").objectReferenceValue = Child("Way Back", court, SpawnPosition);
            arena.FindProperty("_wayOn").objectReferenceValue = Child("Way On", court, Middle + Vector3.right * 14f);
            View("Boarding", joinManager, Middle, 38f, 24.5f, 0.12f, Stage);
            View("Deck", joinManager, Middle, 38f, 24.5f, 0.12f, Stage);
            foreach (string name in new[] { "Boarding", "Deck" })
            {
                var config = AssetDatabase.LoadAssetAtPath<OverlookConfig>($"Assets/Echo/Config/{Stage}{name}View.asset");
                if (config.Outer < 20f)
                {
                    config.Inner = 40f;
                    config.Outer = 60f;
                    config.Smoothing = 0.7f;
                    EditorUtility.SetDirty(config);
                }
            }

            arena.FindProperty("_view").objectReferenceValue = GameObject.Find("Deck Overlook").GetComponent<CameraOverlook>();
            arena.FindProperty("_entryView").objectReferenceValue = GameObject.Find("Boarding Overlook").GetComponent<CameraOverlook>();
            arena.FindProperty("_group").objectReferenceValue = Object.FindAnyObjectByType<CinemachineTargetGroup>();
            arena.FindProperty("_middleWeight").floatValue = 2.5f; // wherever they stand, nearly all of the deck is in the picture
            arena.FindProperty("_words").objectReferenceValue = WarFrontSceneBuilder.CreateCaption(hud.transform, "Ferry Message", 1f, -225f);
            arena.FindProperty("_hint").stringValue = "";
            arena.FindProperty("_endTime").floatValue = 4.6f;
            arena.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- looks --------------------------------------------------------------------------------------------------------------

        static void Fireflies(Transform camera)
        {
            ParticleSystem.MinMaxCurve Between(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
            ParticleSystem flies = Flakes("Fireflies", camera, 12f, Between(0.04f, 0.08f), Between(-0.5f, -0.1f), Between(-0.15f, 0.3f));
            Material spark = MillToSaltcoastBuilder.ModelMaterial("FF_firefly", "Universal Render Pipeline/Particles/Unlit", Folder);
            var renderer = flies.GetComponent<ParticleSystemRenderer>();
            spark.CopyPropertiesFromMaterial(renderer.sharedMaterial);
            spark.SetColor("_BaseColor", new Color(2.2f, 1.8f, 0.7f));
            spark.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            renderer.sharedMaterial = spark;
        }

        static void Optimize(Scene scene, params Transform[] moving)
        {
            Transform[] roots = Array.ConvertAll(scene.GetRootGameObjects(), go => go.transform);
            ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            ScenePerfOptimizer.EnableGpuInstancing(roots, new[] { $"{Folder}/" });
            ScenePerfOptimizer.DeduplicateIdenticalMaterials(roots);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            foreach (Transform one in moving)
            {
                dynamicRoots.UnionWith(one.GetComponentsInChildren<Transform>(true));
                foreach (Transform part in one.GetComponentsInChildren<Transform>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
                }
            }

            ScenePerfOptimizer.ClearBatchingStatic(dynamicRoots);
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            Material Painted(string name, bool outlined) => MillToSaltcoastBuilder.PaintedMaterial(name, outlined, Folder);
            Material ground = Painted("FF_ground", false);
            var materials = new Dictionary<string, Material>
            {
                ["FF_painted"] = Painted("FF_painted", true),
                ["FF_leafy"] = Painted("FF_leafy", false),
                ["FF_far"] = Painted("FF_far", false),
                ["FF_cloud"] = Painted("FF_cloud", false),
                ["FF_sky"] = Unshaded("FF_sky", Color.white, Folder),
                ["FF_light"] = Unshaded("FF_light", new Color(1.35f, 1.2f, 1f), Folder),
                ["FF_water"] = Water(),
            };
            // Only the foam of it.
            Material wake = MillToSaltcoastBuilder.ModelMaterial("FF_wake", "Echo/Water", Folder);
            wake.CopyPropertiesFromMaterial(materials["FF_water"]);
            wake.SetFloat("_Cover", 0f);
            wake.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 1;
            materials["FF_wake"] = wake;
            foreach (string name in new[] { "FF_light", "FF_sky", "FF_cloud", "FF_far" })
            {
                materials[name].SetFloat("_Gloom", 0f);
            }

            foreach (Material dry in new[] { materials["FF_painted"], materials["FF_leafy"], materials["FF_far"], ground })
            {
                // Fenlight's dusk: what lies in the shade turns violet.
                dry.SetFloat("_ShadowTint", 0.68f);
                dry.SetColor("_ShadowHue", new Color(0.88f, 0.84f, 1.18f));
            }

            Material cloud = materials["FF_cloud"];
            cloud.SetFloat("_ShadowTint", 0.92f);
            cloud.SetColor("_ShadowHue", new Color(0.92f, 0.88f, 1.12f));
            cloud.SetFloat("_Threshold", 0.12f);
            cloud.SetFloat("_Haze", 0.35f);
            materials["FF_far"].SetFloat("_Haze", 0f);
            materials["FF_sky"].SetFloat("_Haze", 0f);
            foreach (string module in Marsh.Concat(Boat))
            {
                var own = new Dictionary<string, Material>(materials);
                if (module == "FF_Land" || module == "FF_Cliff")
                {
                    own["FF_painted"] = ground; // its shade is painted on
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }
        }

        /// <summary>
        /// Fenlight's water, but with the ripples that lie on the model: the calm lines are drawn by place in the scene, and here the
        /// water moves through the scene while the ferry stands still.
        /// </summary>
        static Material Water()
        {
            Material water = MillToSaltcoastBuilder.ModelMaterial("FF_water", "Echo/Water", Folder);
            water.SetColor("_Deep", new Color(0.14f, 0.22f, 0.48f));
            water.SetColor("_Bright", new Color(0.2f, 0.31f, 0.6f));
            water.SetColor("_Foam", new Color(0.74f, 0.80f, 1f));
            water.SetFloat("_Speed", 0.35f);
            water.SetFloat("_Calm", 0f);
            water.SetFloat("_Mirror", 0f);
            water.SetFloat("_Cover", 0.82f);
            water.SetFloat("_ShadowTint", 0.88f);
            water.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return water;
        }
    }
}
