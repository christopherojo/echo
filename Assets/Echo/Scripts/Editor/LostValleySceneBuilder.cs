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
            public float[] rest;
        }

        /// <summary>Where the bridge's piers stand (z).</summary>
        static readonly float[] Piers = { 45f, 53f, 61f, 69f, 77f, 108f, 115.5f, 123f, 130.5f, 138f, 143f, 148f, 153f };

        static Vector3 Land(float x, float z) => OnLand(x, z, LandName);

        [MenuItem("Echo/Build Lost Valley")]
        public static void Build()
        {
            string[] modules = Import();
            ImportPeople();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            Places places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, modules, "LV_Land", "LV_Rail", Lit, places.solids, Folder);
            ClearBridgeAndCourtWalls(land);
            foreach (MeshFilter boards in land.Find("LV_Boards").GetComponentsInChildren<MeshFilter>())
            {
                boards.gameObject.AddComponent<MeshCollider>().sharedMesh = boards.sharedMesh;
                boards.GetComponent<Renderer>().enabled = false;
            }

            Physics.SyncTransforms();
            View("PearRoad", joinManager, Land(-6.4f, -9f), 14f, 26f, 0.3f, Stage);
            View("Bell", joinManager, Land(0f, 35f), 12f, 24f, 0.42f, Stage);
            View("NorthBank", joinManager, Land(0f, 162f), 10f, 24f, 0.5f, Stage);
            WarFrontSceneBuilder.CreateExit(null, joinManager, hud, Rect.MinMaxRect(1f, 241f, 11f, 247f), Echo.Menus.SceneNames.OldCapital, null,
                travel: WarFrontSceneBuilder.TravelConfig("Assets/Echo/Config/OldCapitalTravel.asset", "OldCapital/", "The Old Capital"));
            BuildExitBeacons(Land);
            Checkpoints(joinManager);

            AtmosphereBuilder.ApplyValley();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1500f;
            // Thin, pale air: one sees the whole valley from the pear road.
            Set(camera.GetComponent<CameraHaze>(), ("_ground", -2f), ("_depth", 72f));
            Set(new GameObject("Deep Mist").AddComponent<GorgeMist>(), ("_color", new Color(0.8f, 0.73f, 0.96f)), ("_top", -6.6f), ("_depth", 10f));

            BuildValley(places, joinManager, hud);
            PlaceGoldenHares(joinManager);
            ValleyHoundsBuilder.Build(joinManager, hud, At(places.rest), Unshaded("LV_mote", new Color(1.7f, 1.6f, 1.9f), Folder),
                ArenaSceneBuilder.LoadOrCreateAsset<ValleyConfig>("Assets/Echo/Config/LostValley.asset"), Land);
            Petals(camera.transform);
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
            ground.SetColor("_Albedo", new Color(0.74f, 0.7f, 0.72f)); // pale paving: the sun would bleach it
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
            Rest("Mill", -41f, 63f, 0);
            Rest("Market", 14f, 101f, 0);
            Rest("Washing", 53f, 71f, 0);
            Rest("North Bank", 0f, 160f, 1);
        }

        static void BuildValley(Places places, PlayerJoinManager joinManager, GameObject hud)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<ValleyConfig>("Assets/Echo/Config/LostValley.asset");
            Material debris = ArenaSceneBuilder.DebrisMaterial();
            Material mote = Unshaded("LV_mote", new Color(1.7f, 1.6f, 1.9f), Folder);
            Transform valley = new GameObject("Valley").transform;

            ValleyMorning morning = BuildBridge(places, valley, joinManager, config, debris, mote);
            Dictionary<string, GuardPost> called = PostGuards(new GameObject("Valley Guards").transform, joinManager);
            MillHome mill = BuildMill(places, valley, joinManager, config, morning, called);
            WashingHome washing = BuildWashing(places, valley, joinManager, config, morning, debris, called);
            MarketHome market = BuildMarket(places, valley, joinManager, config, morning, mote, called);

            Caption questCaption = WarFrontSceneBuilder.CreateCaption(hud.transform, "Valley Quest Prompt", 1f, -152f);
            Vector3 crankSocket = At(places.crank.home);
            (Transform crankRing, Transform crankInner, SmallLight crankLight) = BuildCrankSocketBeacon(valley, crankSocket, mote);
            var prompts = valley.gameObject.AddComponent<ValleyQuestPrompts>();
            Set(prompts,
                ("_joinManager", joinManager),
                ("_morning", morning),
                ("_mill", mill),
                ("_washing", washing),
                ("_market", market),
                ("_caption", questCaption),
                ("_debrisMaterial", debris),
                ("_moteMaterial", mote),
                ("_crankSocket", crankSocket),
                ("_poleSocket", At(places.pole.home)),
                ("_guestSpot", At(places.guest)),
                ("_bridgeMouth", new Vector3(0f, BridgeHeight, Piers[0])),
                ("_crankRing", crankRing),
                ("_crankInnerRing", crankInner),
                ("_crankBeaconLight", crankLight));

            BuildKiteMaker(valley, joinManager, config, morning);

            // Below the bridge, and in every water, nobody gets any further.
            Vector3[] from = { new Vector3(-24f, -30f, 46f), new Vector3(8f, -30f, 46f), new Vector3(-16f, -30f, 108.6f), new Vector3(10f, -30f, 117f) };
            Vector3[] to = { new Vector3(8f, 8f, 98f), new Vector3(24f, 8f, 88f), new Vector3(10f, 9f, 150f), new Vector3(16f, 9f, 150f) };
            Set(Child("Deep", valley, SpawnPosition).AddComponent<ValleyDeep>(), ("_joinManager", joinManager), ("_config", config), ("_from", from), ("_to", to));
        }

        /// <summary>
        /// Removes the erroneous parapet stones and invisible <c>LV_Rail</c> wall generated across the north mouth of the
        /// aqueduct bridge (<c>PT-46</c>, <c>09_lostvalley_boss_bridge_wall.jpg</c>), preserving the flanking gate pillars
        /// and overhead arch while saving clean serialized mesh assets so the fix persists in <c>LostValley.unity</c>.
        /// </summary>
        static void ClearBridgeAndCourtWalls(Transform land)
        {
            const string cleanedDir = Folder + "/Cleaned";
            ArenaSceneBuilder.EnsureFolder(cleanedDir);

            // North bridge mouth: LV_Rail spans z=148.5..154.5 across x=-3.1..3.1; also guard south mouth z=42.5..47.5.
            int railRemoved = 0;
            Transform railRoot = land.Find("LV_Rail");
            if (railRoot != null)
            {
                foreach (MeshFilter mf in railRoot.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh cleaned = PruneMesh(mf.transform, mf.sharedMesh, centroid =>
                        (Mathf.Abs(centroid.x) <= 3.3f && centroid.z >= 147.2f && centroid.z <= 156.2f && centroid.y >= 9.0f && centroid.y <= 18.5f)
                        || (Mathf.Abs(centroid.x) <= 3.3f && centroid.z >= 42.0f && centroid.z <= 48.0f && centroid.y >= 9.0f && centroid.y <= 18.5f),
                        out int removed);
                    if (removed > 0)
                    {
                        railRemoved += removed;
                        string assetPath = $"{cleanedDir}/{mf.gameObject.name}_RailClean.asset";
                        SaveCleanedMesh(cleaned, assetPath);
                        mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
                        MeshCollider mc = mf.GetComponent<MeshCollider>();
                        if (mc != null)
                        {
                            mc.sharedMesh = mf.sharedMesh;
                        }
                    }
                }
            }

            // Visual mossy parapet stones blocking the north bridge mouth between the two gate pillars.
            // Drop any triangle whose centroid OR vertices intrude into the parapet mouth band so no jagged half-stones remain.
            int stoneRemoved = 0;
            foreach (Transform child in land)
            {
                if (!child.name.StartsWith("LV_Stone"))
                {
                    continue;
                }

                foreach (MeshFilter mf in child.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh cleaned = PruneMeshByTriangle(mf.transform, mf.sharedMesh, (a, b, c, mid) =>
                    {
                        bool InMouth(Vector3 p) =>
                            Mathf.Abs(p.x) <= 2.95f && p.z >= 148.2f && p.z <= 152.55f && p.y >= 11.7f && p.y <= 13.75f;
                        bool InInnerOpening(Vector3 p) =>
                            Mathf.Abs(p.x) <= 2.68f && p.z >= 148.0f && p.z <= 154.6f && p.y >= 11.7f && p.y <= 14.35f;
                        return InMouth(mid) || InMouth(a) || InMouth(b) || InMouth(c) || InInnerOpening(mid);
                    }, out int removed);
                    if (removed > 0)
                    {
                        stoneRemoved += removed;
                        string assetPath = $"{cleanedDir}/{child.name}_{mf.gameObject.name}_Clean.asset";
                        SaveCleanedMesh(cleaned, assetPath);
                        mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
                    }
                }
            }

            CapBridgeMouthEnds(land);
            Debug.Log($"[Echo] Lost Valley bridge mouth cleared: {railRemoved} LV_Rail tris and {stoneRemoved} LV_Stone parapet tris removed.");
        }

        /// <summary>
        /// Places sculpted mossy stone masonry end-cap piers flush over the left and right carved parapet cut ends
        /// where the aqueduct bridge meets North Bank so zero open-backface tears appear (<c>PT-46</c>).
        /// </summary>
        static void CapBridgeMouthEnds(Transform land)
        {
            Material stoneMat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/LV_capStone.mat");
            if (stoneMat == null)
            {
                stoneMat = MillToSaltcoastBuilder.PaintedMaterial("LV_capStone", outlined: true, Folder);
            }

            stoneMat.SetFloat("_UseShade", 0f);
            stoneMat.SetColor("_Albedo", new Color(0.84f, 0.80f, 0.81f));
            stoneMat.SetFloat("_ShadowTint", 0.66f);
            stoneMat.SetColor("_ShadowHue", new Color(0.92f, 0.82f, 1.16f));
            stoneMat.SetFloat("_Tangled", 1f);
            EditorUtility.SetDirty(stoneMat);

            Material mossMat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/LV_capMoss.mat");
            if (mossMat == null)
            {
                mossMat = MillToSaltcoastBuilder.PaintedMaterial("LV_capMoss", outlined: true, Folder);
            }

            mossMat.SetFloat("_UseShade", 0f);
            mossMat.SetColor("_Albedo", new Color(0.64f, 0.68f, 0.44f));
            mossMat.SetFloat("_ShadowTint", 0.66f);
            mossMat.SetColor("_ShadowHue", new Color(0.92f, 0.82f, 1.16f));
            mossMat.SetFloat("_Tangled", 1f);
            EditorUtility.SetDirty(mossMat);

            Transform caps = Child("Bridge Mouth End Caps", land, Vector3.zero).transform;
            foreach (float side in new[] { -1f, 1f })
            {
                string label = side < 0f ? "West Parapet Cap Pier" : "East Parapet Cap Pier";
                Transform pier = Child(label, caps, new Vector3(side * 3.16f, 11.75f, 150.55f)).transform;

                // Lower ashlar footing covering the lower stone courses cleanly down to the wall skirt.
                GameObject footing = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Footing", pier, stoneMat);
                footing.transform.localPosition = new Vector3(side * 0.08f, -0.55f, 0.05f);
                footing.transform.localScale = new Vector3(1.18f, 1.65f, 1.48f);

                // Mid pier body flush against the bridge balustrade and curved parapet end.
                GameObject body = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Pier Body", pier, stoneMat);
                body.transform.localPosition = new Vector3(side * 0.04f, 0.55f, 0.0f);
                body.transform.localScale = new Vector3(1.06f, 0.96f, 1.32f);

                // Mossy bevelled capstone matching the adjacent parapet capstones.
                GameObject crown = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Moss Capstone", pier, mossMat);
                crown.transform.localPosition = new Vector3(side * 0.04f, 1.12f, 0.0f);
                crown.transform.localScale = new Vector3(1.22f, 0.24f, 1.44f);
            }
        }

        static (Transform ring, Transform inner, SmallLight light) BuildCrankSocketBeacon(Transform valley, Vector3 crankSocket, Material mote)
        {
            const string cleanedDir = Folder + "/Cleaned";
            ArenaSceneBuilder.EnsureFolder(cleanedDir);

            // Remove old opaque debug materials if left over from an earlier build.
            AssetDatabase.DeleteAsset($"{Folder}/LV_crankBeam.mat");
            AssetDatabase.DeleteAsset($"{Folder}/LV_crankRing.mat");

            // Serialize a clean hollow halo ring mesh + translucent Echo/Memory golden-amber & soft-violet materials.
            string haloMeshPath = $"{cleanedDir}/LV_HaloRing.asset";
            Mesh haloMesh = ValleyQuestPrompts.CreateHaloRingMesh(innerRadius: 0.72f, outerRadius: 1.0f, segments: 36);
            haloMesh.hideFlags = HideFlags.None;
            SaveCleanedMesh(haloMesh, haloMeshPath);
            haloMesh = AssetDatabase.LoadAssetAtPath<Mesh>(haloMeshPath);

            Material goldHalo = MillToSaltcoastBuilder.ModelMaterial("LV_crankHaloGold", "Echo/Memory", Folder);
            goldHalo.SetColor("_Deep", new Color(0.92f, 0.62f, 0.18f));
            goldHalo.SetColor("_Bright", new Color(1f, 0.86f, 0.44f));
            goldHalo.SetColor("_Rim", new Color(1f, 0.96f, 0.78f));
            goldHalo.SetFloat("_RimStrength", 1.85f);
            goldHalo.SetFloat("_Alpha", 0.30f);
            goldHalo.SetFloat("_Fade", 1f);
            EditorUtility.SetDirty(goldHalo);

            Material violetHalo = MillToSaltcoastBuilder.ModelMaterial("LV_crankHaloViolet", "Echo/Memory", Folder);
            violetHalo.SetColor("_Deep", new Color(0.56f, 0.36f, 0.88f));
            violetHalo.SetColor("_Bright", new Color(0.84f, 0.66f, 1f));
            violetHalo.SetColor("_Rim", new Color(0.98f, 0.90f, 1f));
            violetHalo.SetFloat("_RimStrength", 1.75f);
            violetHalo.SetFloat("_Alpha", 0.26f);
            violetHalo.SetFloat("_Fade", 1f);
            EditorUtility.SetDirty(violetHalo);

            Transform beaconRoot = Child("Crank Socket Beacon", valley, crankSocket).transform;

            // Grounded warm golden-amber rune halo encircling the mill crank hub.
            GameObject ring = Child("Crank Socket Halo", beaconRoot, crankSocket + Vector3.down * 0.92f);
            ring.transform.localScale = Vector3.one * 1.18f;
            ring.AddComponent<MeshFilter>().sharedMesh = haloMesh;
            var ringMr = ring.AddComponent<MeshRenderer>();
            ringMr.sharedMaterial = goldHalo;
            ringMr.shadowCastingMode = ShadowCastingMode.Off;
            ringMr.receiveShadows = false;

            // Delicate floating translucent golden-violet socket halo hovering around the brass crank axle.
            GameObject inner = Child("Crank Socket Inner Halo", beaconRoot, crankSocket + Vector3.up * 0.05f, Quaternion.Euler(0f, 0f, 90f));
            inner.transform.localScale = Vector3.one * 0.58f;
            inner.AddComponent<MeshFilter>().sharedMesh = haloMesh;
            var innerMr = inner.AddComponent<MeshRenderer>();
            innerMr.sharedMaterial = violetHalo;
            innerMr.shadowCastingMode = ShadowCastingMode.Off;
            innerMr.receiveShadows = false;

            // Subtle ambient golden motes drifting upward from the crank socket.
            var motesGo = Child("Crank Socket Motes", beaconRoot, crankSocket + Vector3.down * 0.3f);
            var ps = motesGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.86f, 0.44f, 0.85f), new Color(0.86f, 0.68f, 1f, 0.75f));
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.65f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var psRenderer = ps.GetComponent<ParticleSystemRenderer>();
            if (mote != null)
            {
                psRenderer.sharedMaterial = mote;
            }

            psRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var light = Child("Crank Beacon Light", beaconRoot, crankSocket + Vector3.up * 0.35f).AddComponent<SmallLight>();
            Set(light, ("_color", new Color(2.35f, 1.78f, 0.72f)), ("_reach", 7.5f));
            return (ring.transform, inner.transform, light);
        }

        static Mesh PruneMesh(Transform owner, Mesh source, Func<Vector3, bool> shouldDropWorldCentroid, out int removedTriangles) =>
            PruneMeshByTriangle(owner, source, (_, __, ___, mid) => shouldDropWorldCentroid(mid), out removedTriangles);

        static Mesh PruneMeshByTriangle(Transform owner, Mesh source, Func<Vector3, Vector3, Vector3, Vector3, bool> shouldDrop, out int removedTriangles)
        {
            removedTriangles = 0;
            if (source == null)
            {
                return null;
            }

            Vector3[] verts = source.vertices;
            Matrix4x4 l2w = owner.localToWorldMatrix;
            int subCount = source.subMeshCount;
            var keptPerSub = new List<int>[subCount];
            for (int s = 0; s < subCount; s++)
            {
                int[] tris = source.GetTriangles(s);
                var kept = new List<int>(tris.Length);
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    Vector3 a = l2w.MultiplyPoint3x4(verts[tris[i]]);
                    Vector3 b = l2w.MultiplyPoint3x4(verts[tris[i + 1]]);
                    Vector3 c = l2w.MultiplyPoint3x4(verts[tris[i + 2]]);
                    Vector3 mid = (a + b + c) * (1f / 3f);
                    if (shouldDrop(a, b, c, mid))
                    {
                        removedTriangles++;
                        continue;
                    }

                    kept.Add(tris[i]);
                    kept.Add(tris[i + 1]);
                    kept.Add(tris[i + 2]);
                }

                keptPerSub[s] = kept;
            }

            if (removedTriangles == 0)
            {
                return source;
            }

            Mesh copy = Object.Instantiate(source);
            copy.name = source.name + "_Clean";
            for (int s = 0; s < subCount; s++)
            {
                copy.SetTriangles(keptPerSub[s], s, true);
            }

            copy.RecalculateBounds();
            return copy;
        }

        static void SaveCleanedMesh(Mesh mesh, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            AssetDatabase.CreateAsset(mesh, assetPath);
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
                Land(7.2f, 34.5f),     // Bell Bank eastern blossom ledge
                Land(-5.2f, 161.5f),   // North Bank western ruin nook before the Ring Tower climb
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                instance.name = $"Golden Hare {i + 1}";
                instance.transform.SetPositionAndRotation(spots[i] + Vector3.up * 0.05f, Quaternion.Euler(0f, 170f + i * 55f, 0f));
                GoldenHare hare = instance.GetComponent<GoldenHare>();
                if (hare != null && joinManager != null)
                {
                    Set(hare, ("_joinManager", joinManager));
                }
            }
        }

        static void BuildExitBeacons(Func<float, float, Vector3> land)
        {
            Transform root = new GameObject("Old Capital Road Waymarkers").transform;
            var warm = new Color(2.4f, 1.85f, 0.9f);
            var violet = new Color(1.5f, 0.95f, 2.35f);
            foreach ((string label, float x, float z, Color col) in new[]
            {
                ("Road Beacon South", 9.0f, 234.0f, warm),
                ("Road Beacon North West", 2.8f, 243.5f, violet),
                ("Road Beacon North East", 9.6f, 243.5f, warm),
            })
            {
                var light = Child(label, root, land(x, z) + Vector3.up * 1.9f).AddComponent<SmallLight>();
                Set(light, ("_color", col), ("_reach", 10f));
            }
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
                bool isLast = i + 2 == Piers.Length;
                float zStart = Piers[i];
                float zEnd = isLast ? Piers[i + 1] + 2.4f : Piers[i + 1];
                var deck = Child($"Deck {i}", bridge, new Vector3(0f, BridgeHeight - 0.5f, (zStart + zEnd) / 2f)).AddComponent<BoxCollider>();
                deck.size = new Vector3(BridgeHalfWide * 2f, 1f, zEnd - zStart + 0.15f);
                decks.Add(deck);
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
            Set(morning, ("_joinManager", joinManager), ("_config", config), ("_group", Object.FindAnyObjectByType<CinemachineTargetGroup>()),
                ("_homes", new[] { Mill, Washing, Market }), ("_arches", arches.ToArray()), ("_ghosts", ghosts.ToArray()), ("_decks", decks.ToArray()),
                ("_kite", kite.transform), ("_ribbons", ribbons.ToArray()), ("_debrisMaterial", debris), ("_moteMaterial", mote));
            return morning;
        }

        // ---- Whoever is in the way -----------------------------------------------------------------------------------

        /// <summary>Richer mixed packs of Gleaners, Snareblooms, and Pipbacks across Lost Valley's approaches and bridge flanks, staying fair in 1P and 2P.</summary>
        static Dictionary<string, GuardPost> PostGuards(Transform guards, PlayerJoinManager joinManager)
        {
            (Enemy g, Enemy s, Enemy p) = LostValleyFoeBuilder.Load();
            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo, bool called = false) =>
                HighmarchSceneBuilder.PostGuard(name, guards, joinManager, always, forTwo, called, Land, ArenaSceneBuilder.DebrisMaterial());

            // Bell Bank & west road toward the Mill.
            Post("Bell Bank", new[] { (p, 3.6f, 38f, 200f), (g, -3.5f, 36.5f, 165f) }, new[] { (p, -6.5f, 34f, 155f) });
            Post("West Orchard", new[] { (s, -22f, 38.5f, 110f), (p, -29.5f, 41.5f, 125f) }, new[] { (g, -33.5f, 45.5f, 130f) });
            Post("Mill", new[] { (g, -43.6f, 69.6f, 200f), (p, -49.5f, 66.5f, 175f) }, new[] { (p, -40f, 63f, 230f), (s, -46.5f, 60.5f, 190f) });

            // Under the great aqueduct arch on the road to Market.
            Post("Under Arch", new[] { (g, -13f, 102.5f, 270f), (s, 0.5f, 103.5f, 250f) }, new[] { (p, -6.5f, 103.2f, 265f) });

            // East steps and Washing terrace.
            Post("Steps", new[] { (s, 65.2f, 86.4f, 180f), (p, 62.6f, 79.6f, 200f) }, new[] { (g, 58.2f, 75.5f, 210f) });
            Post("Washing", new[] { (g, 44.6f, 62f, 40f), (p, 52.5f, 63.5f, 320f) }, new[] { (s, 47.5f, 68.5f, 180f) });
            Post("East Return", new[] { (p, 27.5f, 44.2f, 65f), (g, 19.5f, 40.5f, 55f) }, new[] { (s, 33.0f, 48.2f, 70f) });

            // North Bank bridgehead & Ring Tower hill ascent.
            Post("North Bank", new[] { (g, 1.8f, 161f, 180f), (p, -3.4f, 162.5f, 165f) }, new[] { (g, 4.6f, 162.8f, 195f) });
            Post("Hill Ascent", new[] { (g, -14.2f, 174.5f, 175f), (s, -12.5f, 182.2f, 190f) }, new[] { (p, -7.8f, 187.5f, 210f) });

            return new Dictionary<string, GuardPost>
            {
                ["Crank"] = Post("Crank", new[] { (p, -41.6f, 68f, 230f), (g, -47f, 72f, 180f) }, new[] { (p, -38.4f, 63.6f, 260f) }, called: true),
                ["Pole"] = Post("Pole", new[] { (p, 56f, 69f, 60f), (g, 52f, 60f, 40f) }, new[] { (s, 58f, 65f, 290f) }, called: true),
                ["Queue"] = Post("Queue", new[] { (p, 15f, 104f, 90f), (p, 31f, 101f, 270f) }, new[] { (g, 24f, 95.4f, 0f) }, called: true),
                ["Queue Again"] = Post("Queue Again", new[] { (g, 31.6f, 104.6f, 260f), (p, 16f, 98f, 60f) }, new[] { (s, 23.5f, 98.5f, 10f) }, called: true),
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
                ImportValleyPerson(PeopleSource, PeopleFolder, name, prefix, painted, light);
            }

            WarFrontSceneBuilder.ImportPersonClips($"{PeopleSource}/People_Animations.fbx", PeopleClips);
        }

        static void ImportValleyPerson(string source, string folder, string name, string prefix, Material material, Material light)
        {
            string path = $"{folder}/{name}.fbx";
            MillToSaltcoastBuilder.ImportModel($"{source}/{name}.fbx", path,
                new Dictionary<string, Material> { [prefix + "_painted"] = material, [prefix + "_echo"] = material, [prefix + "_glow"] = light != null ? light : material });
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.animationType != ModelImporterAnimationType.Generic || importer.avatarSetup != ModelImporterAvatarSetup.NoAvatar || !importer.preserveHierarchy)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.preserveHierarchy = true;
                importer.SaveAndReimport();
            }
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

        static MillHome BuildMill(Places places, Transform valley, PlayerJoinManager joinManager, ValleyConfig config, ValleyMorning morning, Dictionary<string, GuardPost> called)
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
                boards.center = new Vector3(0f, -0.775f, 0f);
                boards.size = new Vector3(2.5f, 0.45f, 2.4f);
                seat.AddComponent<Rigidbody>().isKinematic = true;
                seats.Add(seat.transform);
            }

            GameObject brake = Child("Brake", root.transform, At(places.brake.at), Quaternion.Euler(0f, places.brake.yaw, 0f));
            Model("LV_Brake", brake.transform, Folder);
            GameObject crank = Child("Crank", root.transform, At(places.crank.at));
            GameObject thing = Child("Thing", crank.transform, crank.transform.position, Quaternion.Euler(0f, 40f, 0f));
            Model("LV_Crank", thing.transform, Folder);
            var missing = crank.AddComponent<MissingThing>();
            Set(missing, ("_config", config), ("_model", thing.transform), ("_glint", Glint(thing.transform)));
            var mill = root.AddComponent<MillHome>();
            // He reaches for the crank from in front of it.
            Vector3 hub = At(places.crank.home);
            ValleyPerson miller = Person("Miller", "MI", root.transform, Land(hub.x - 0.2f, hub.z - 0.96f), 0f, "Miller_ReachCrank", "Miller_TurnCrank", once: false);
            Set(mill, ("_called", new Object[] { called["Crank"] }), ("_miller", miller), ("_joinManager", joinManager), ("_config", config), ("_morning", morning), ("_home", 0), ("_wheel", wheel.transform), ("_seats", seats.ToArray()),
                ("_reach", places.wheel.reach), ("_brake", brake.transform), ("_crank", missing), ("_place", At(places.crank.home)));
            return mill;
        }

        static WashingHome BuildWashing(Places places, Transform valley, PlayerJoinManager joinManager, ValleyConfig config, ValleyMorning morning, Material debris, Dictionary<string, GuardPost> called)
        {
            GameObject root = Child("Washing Home", valley, Washing);
            GameObject pole = Child("Pole", root.transform, At(places.pole.at), Quaternion.Euler(0f, places.pole.yaw, 0f));
            Model("LV_Pole", pole.transform, Folder);
            GameObject line = Child("Line", root.transform, At(places.line.at), Quaternion.Euler(0f, places.line.yaw, 0f));
            Model("LV_Cloths", line.transform, Folder);
            var washing = root.AddComponent<WashingHome>();
            // The line has sunk to where she can just touch it, and what she hangs there slips off again.
            ValleyPerson washer = Person("Washer", "WA", root.transform, Land(46.3f, 73.17f), places.line.yaw, "Washer_ReachLine", "KiteMaker_Stand", once: false);
            GameObject cloth = InHand(washer, "hold_r", "LV_Cloth", Quaternion.identity, 1f);
            Set(washer, ("_held", cloth));
            Set(washing, ("_called", new Object[] { called["Pole"] }), ("_washer", washer), ("_sag", 1.78f), ("_joinManager", joinManager), ("_config", config), ("_morning", morning), ("_home", 1), ("_pole", pole.transform),
                ("_place", At(places.pole.home)), ("_line", line.transform), ("_glint", Glint(pole.transform)), ("_debrisMaterial", debris));
            return washing;
        }

        static MarketHome BuildMarket(Places places, Transform valley, PlayerJoinManager joinManager, ValleyConfig config, ValleyMorning morning, Material mote, Dictionary<string, GuardPost> called)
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
                ("_loafLight", shine), ("_fire", fire.transform), ("_fireLight", glow), ("_moteMaterial", mote));
            return market;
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
