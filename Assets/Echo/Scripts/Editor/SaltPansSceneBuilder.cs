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
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Generates Saltcoast's salt pans (docs/design/levels/saltpans.md): one sculpted field that a tide still runs over, with
    /// three seals to break in any order and the Mirror Ray's pool behind the gate they hold. The land is
    /// Art/Blender/Claude/SaltPansLand, at Unity's own coordinates; its places.json says where the moving parts go.
    /// Run with -executeMethod Echo.Editor.SaltPansSceneBuilder.Build.
    /// </summary>
    public static class SaltPansSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/SaltPans.unity";
        const string Source = "Art/Blender/Claude/SaltPansLand/FBX";
        const string Folder = "Assets/Echo/Art/Environments/SaltPansLand";
        const string PolishSource = "Art/Blender/Antigravity/SaltHighPolish/FBX";
        const string PolishFolder = "Assets/Echo/Art/Environments/SaltHighPolish";
        const string PolishStone = "SP_Polish_Stone";
        const string PolishFoam = "SP_Polish_Foam";
        const string LandName = "Salt Pans Land";

        static readonly string[] Modules = { "SP_Land", "SP_Salt", "SP_Stone", "SP_Plants", "SP_Light", "SP_Glow", "SP_Water", "SP_Far", "SP_Sky", "SP_Cloud", "SP_Rail", "SP_GateHouse", "SP_GateGlow" };
        static readonly string[] BackdropShadowExclusions =
        {
            "SP_Land", "SP_Salt", "SP_Plants", "SP_Light", "SP_Glow",
            "SP_Water", "SP_Far", "SP_Sky", "SP_Cloud", "SP_GateGlow", "SP_Polish_Foam",
            "SP_Float", "SP_Seal", "SP_Valve",
        };
        static readonly string[] InstancedFolders =
        {
            "Assets/Echo/Art/Environments/SaltPansLand/",
            "Assets/Echo/Art/Environments/SaltHighPolish/",
        };
        const string Gate = "SP_Gate", SealLight = "SP_Seal", Basket = "SP_Basket", Sails = "SP_Sails", Bell = "SP_Bell", Valve = "SP_Valve", Lever = "SP_Lever", Float = "SP_Float";
        static readonly string[] Parts = { Gate, SealLight, Basket, Sails, Bell, Valve, Lever, Float };

        public static readonly Vector3 SpawnPosition = new Vector3(-0.4f, 6.05f, 0f);

        /// <summary>The tide's ground: all of it this side of the gate.</summary>
        static readonly Rect Field = Rect.MinMaxRect(-50f, 11f, 47f, 83.6f);

        [Serializable]
        sealed class Places
        {
            public SolidPlace[] solids;
            public Spot[] seals, valves;
            public Rope[] ropes;
            public Spot bell;
            public float[] sails, lever;
        }

        [Serializable]
        sealed class Spot
        {
            public float[] at;
            public float yaw;
        }

        [Serializable]
        sealed class Rope
        {
            public float[] from, to;
        }

        static Vector3 Land(float x, float z) => OnLand(x, z, LandName);

        [MenuItem("Echo/Build Salt Pans")]
        public static void Build()
        {
            Import();
            PansFoeBuilder.Build();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            var places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            var config = ArenaSceneBuilder.LoadOrCreateAsset<SaltPansConfig>("Assets/Echo/Config/SaltPans.asset");
            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, Modules, "SP_Land", "SP_Rail", new[] { "SP_Sky", "SP_Cloud", "SP_Far", "SP_Light", "SP_Glow", "SP_Water", "SP_GateGlow" }, places.solids, Folder);
            Physics.SyncTransforms();
            PlacePolishOverlays(land);

            View("Landing", joinManager, SpawnPosition, 2f, 23f, 0.6f, "SaltPans");
            View("Refuge", joinManager, Land(6f, 90.4f), 4f, 21f, 0.56f, "SaltPans");
            foreach ((string name, float x, float z, int order, bool again) in new[]
            {
                ("Tide House", 0f, 43f, 2, true), ("Refuge", 6f, 89.4f, 3, false),
            })
            {
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, $"{name} Checkpoint", Land(x, z), order, again: again);
            }

            // Continuous open stone causeway leading off-screen to the left (PT-29).
            WarFrontSceneBuilder.CreateExit(null, joinManager, hud, Rect.MinMaxRect(-44f, 119.5f, -35f, 126.5f), Echo.Menus.SceneNames.Greenwood, null);

            Caption words = WarFrontSceneBuilder.CreateCaption(hud.transform, "Pans Message", 1f, -225f);
            Transform parts = new GameObject("Salt Pans Parts").transform;
            var posts = new Guards(new GameObject("Salt Pans Guards").transform, joinManager);
            posts.PostAll();
            Ropeway ropeway = BuildRopeway(parts, places, joinManager, config);
            SealedGate gate = BuildGate(parts, land, places, joinManager, config,
                BuildBell(parts, places, joinManager, config, posts.Boarders), BuildValves(parts, places, joinManager, config, posts.Roused), BuildLever(parts, places, joinManager, config));
            BuildTide(parts, joinManager, config, gate);
            MirrorRayBuilder.Build(joinManager, hud, words);

            var deep = new SerializedObject(Child("Deep Water", parts, Land(6.6f, 18f)).AddComponent<DeepWater>());
            deep.FindProperty("_joinManager").objectReferenceValue = joinManager;
            deep.FindProperty("_config").objectReferenceValue = config;
            deep.FindProperty("_ropeway").objectReferenceValue = ropeway;
            deep.ApplyModifiedPropertiesWithoutUndo();

            hud.AddComponent<SceneFadeIn>();
            AtmosphereBuilder.ApplyPans();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1400f;
            BuildMirror(camera);

            // Over the open field one should see further than between walls.
            var haze = new SerializedObject(camera.GetComponent<CameraHaze>());
            haze.FindProperty("_start").floatValue = 12f;
            haze.FindProperty("_depth").floatValue = 105f;
            haze.ApplyModifiedPropertiesWithoutUndo();
            OptimizeScene(scene);
            MoveDoorBuilder.BuildWedge(joinManager);
            LamplighterStages.SaltPans(joinManager);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] The salt pans written to {ScenePath}");
        }

        static void OptimizeScene(Scene scene)
        {
            Transform[] roots = System.Array.ConvertAll(scene.GetRootGameObjects(), go => go.transform);
            int shadowsOff = ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            int instanced = ScenePerfOptimizer.EnableGpuInstancing(roots, InstancedFolders);
            int deduped = ScenePerfOptimizer.DeduplicateIdenticalMaterials(roots);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            int cleared = ScenePerfOptimizer.ClearBatchingStatic(dynamicRoots);
            int batched = 0;
            foreach (Transform root in roots)
            {
                batched += ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots);
            }

            Debug.Log($"[EchoPerf] SaltPans optimized: shadowsOff={shadowsOff}, instancedMats={instanced}, dedupedMatSlots={deduped}, staticCleared={cleared}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["SP_painted"] = MillToSaltcoastBuilder.PaintedMaterial("SP_painted", outlined: true, Folder),
                ["SP_ground"] = MillToSaltcoastBuilder.PaintedMaterial("SP_ground", outlined: false, Folder),
                ["SP_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("SP_leafy", outlined: false, Folder),
                ["SP_far"] = MillToSaltcoastBuilder.PaintedMaterial("SP_far", outlined: false, Folder),
                ["SP_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("SP_cloud", outlined: false, Folder),
                ["SP_sky"] = Unshaded("SP_sky", Color.white, Folder),
                ["SP_light"] = Unshaded("SP_light", new Color(2.1f, 1.3f, 0.75f), Folder),
                ["SP_glow"] = Unshaded("SP_glow", new Color(1.9f, 1.5f, 2.3f), Folder),
                ["SP_water"] = MillToSaltcoastBuilder.ModelMaterial("SP_water", "Echo/Water", Folder),
            };
            materials["SP_unseen"] = materials["SP_ground"];
            foreach (string name in new[] { "SP_painted", "SP_ground", "SP_leafy", "SP_far" })
            {
                // Shade out here is lilac, and never dark.
                materials[name].SetFloat("_ShadowTint", 0.66f);
                materials[name].SetColor("_ShadowHue", new Color(0.86f, 0.82f, 1.14f));
            }

            materials["SP_cloud"].SetFloat("_ShadowTint", 0.92f);
            materials["SP_cloud"].SetColor("_ShadowHue", new Color(0.96f, 0.9f, 1.08f));
            foreach (string name in new[] { "SP_far", "SP_sky" })
            {
                materials[name].SetFloat("_Haze", 0f);
            }

            materials["SP_cloud"].SetFloat("_Haze", 0.3f);
            materials["SP_water"].SetFloat("_Painted", 1f);
            materials["SP_water"].SetFloat("_Speed", 0.12f);
            materials["SP_water"].SetFloat("_Calm", 1f);
            materials["SP_water"].SetFloat("_Mirror", 0.62f);
            foreach (string module in Modules.Concat(Parts))
            {
                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", materials);
            }

            ImportPolish(materials["SP_painted"]);
        }

        static void ImportPolish(Material spPainted)
        {
            ArenaSceneBuilder.EnsureFolder(PolishFolder);
            Material foam = MillToSaltcoastBuilder.PaintedMaterial("SP_polish_foam", outlined: false, PolishFolder);
            foam.SetFloat("_Cull", 0f); // the sheet looks down: shown from both sides, or nobody sees it
            foam.SetFloat("_ShadowTint", 0.96f);
            foam.SetColor("_ShadowHue", new Color(0.92f, 0.90f, 1.08f));
            MillToSaltcoastBuilder.ImportModel(
                $"{PolishSource}/{PolishStone}.fbx",
                $"{PolishFolder}/{PolishStone}.fbx",
                new Dictionary<string, Material> { ["SP_painted"] = spPainted });
            MillToSaltcoastBuilder.ImportModel(
                $"{PolishSource}/{PolishFoam}.fbx",
                $"{PolishFolder}/{PolishFoam}.fbx",
                new Dictionary<string, Material> { ["SP_polish_foam"] = foam });
        }

        static void PlacePolishOverlays(Transform land)
        {
            WarFrontSceneBuilder.PlaceGround(PolishStone, land, PolishFolder);
            WarFrontSceneBuilder.PlaceGround(PolishFoam, land, PolishFolder);
            Transform foam = land.Find(PolishFoam);
            if (foam != null)
            {
                foreach (Renderer renderer in foam.GetComponentsInChildren<Renderer>())
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
            }
        }

        /// <summary>
        /// Rebuilds both SaltPans and Highmarch with Wave 5 P1 visual fixes and captures pixel-aligned URP after screenshots
        /// into <c>docs/playtests/p1-fixes/</c> matching CampaignVisualAudit framing (1280x720, FOV 40, offset (0, 11, -18)).
        /// Run in batchmode WITHOUT <c>-nographics</c>: <c>-executeMethod Echo.Editor.SaltPansSceneBuilder.RebuildAndCaptureP1Fixes</c>.
        /// </summary>
        public static void RebuildAndCaptureP1Fixes()
        {
            Build();
            HighmarchSceneBuilder.Build();
            CaptureP1Fixes();
        }

        /// <summary>Captures only the SaltPans & Highmarch P1 after screenshots into <c>docs/playtests/p1-fixes/</c>.</summary>
        public static void CaptureP1Fixes()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(root, "docs", "playtests", "p1-fixes");
            Directory.CreateDirectory(outDir);

            CaptureSceneShots(ScenePath, outDir, new[]
            {
                ("03_saltpans_spawn_after.png", new Vector3(-0.4f, 6.1f, 0.0f)),
                ("03_saltpans_landmark_after.png", new Vector3(6.0f, 0.0f, 107.0f)),
            });
            CaptureSceneShots(HighmarchSceneBuilder.ScenePath, outDir, new[]
            {
                ("04_highmarch_landmark_after.png", new Vector3(32.0f, 25.5f, 123.0f)),
            });
            Debug.Log($"[Echo] P1 after screenshots saved to {outDir}");
        }

        static void CaptureSceneShots(string scenePath, string outDir, (string file, Vector3 target)[] shots)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                canvas.enabled = false;
            }

            foreach (GorgeMist mist in Object.FindObjectsByType<GorgeMist>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                mist.enabled = false;
                mist.enabled = true;
            }

            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>() ?? Object.FindAnyObjectByType<Camera>();
            foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name.Contains("Cinemachine"))
                {
                    mb.enabled = false;
                }
            }

            cam.fieldOfView = 40f;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 1200f);
            CameraHaze haze = cam.GetComponent<CameraHaze>();
            float origFogStart = RenderSettings.fogStartDistance;
            float origFogEnd = RenderSettings.fogEndDistance;
            Vector3 offset = new Vector3(0f, 11f, -18f);

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            try
            {
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                for (int w = 0; w < 2 && shots.Length > 0; w++)
                {
                    AimAndHaze(cam, shots[0].target, offset, haze, origFogStart, origFogEnd);
                    cam.Render();
                }

                foreach ((string file, Vector3 target) in shots)
                {
                    AimAndHaze(cam, target, offset, haze, origFogStart, origFogEnd);
                    cam.Render();
                    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    tex.Apply();
                    string path = Path.Combine(outDir, file);
                    File.WriteAllBytes(path, tex.EncodeToPNG());
                    Debug.Log($"[Echo] Saved P1 after shot {path} (pitch={cam.transform.eulerAngles.x:F1})");
                }
            }
            finally
            {
                RenderSettings.fogStartDistance = origFogStart;
                RenderSettings.fogEndDistance = origFogEnd;
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }

        static void AimAndHaze(Camera cam, Vector3 target, Vector3 offset, CameraHaze haze, float origFogStart, float origFogEnd)
        {
            Vector3 pos = target + offset;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
            if (haze != null)
            {
                var so = new SerializedObject(haze);
                float start = so.FindProperty("_start")?.floatValue ?? 3f;
                float depth = so.FindProperty("_depth")?.floatValue ?? 46f;
                float groundLevel = so.FindProperty("_ground")?.floatValue ?? 0f;
                float down = -cam.transform.forward.y;
                if (down > 0.1f && cam.transform.position.y > groundLevel)
                {
                    float ground = (cam.transform.position.y - groundLevel) / down;
                    RenderSettings.fogStartDistance = ground + start;
                    RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + depth;
                    return;
                }
            }

            RenderSettings.fogStartDistance = origFogStart;
            RenderSettings.fogEndDistance = origFogEnd;
        }

        static void Wire(SerializedObject part, PlayerJoinManager joinManager, SaltPansConfig config)
        {
            part.FindProperty("_joinManager").objectReferenceValue = joinManager;
            part.FindProperty("_config").objectReferenceValue = config;
        }

        /// <summary>The light on whatever wants to be struck or held, and its sparks.</summary>
        static void Shine(SerializedObject part)
        {
            // What is held shines pale, and has no yellow light.
            SerializedProperty glow = part.FindProperty("_glow");
            if (glow != null)
            {
                glow.objectReferenceValue = TideLockSceneBuilder.Glow();
            }

            part.FindProperty("_sparks").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
        }

        /// <summary>The ring of teeth that shows how far something is: old brass, and alight.</summary>
        static void Teeth(SerializedObject part)
        {
            part.FindProperty("_tooth").objectReferenceValue = SaltcoastUpperBuilder.Painted("SP_tooth", "7d6238", Folder);
            part.FindProperty("_toothLit").objectReferenceValue = Unshaded("SP_tooth_lit", new Color(2f, 1.25f, 0.42f), Folder);
        }

        // ---- The three seals ---------------------------------------------------------------------------------------

        static Seal BuildBell(Transform parts, Places places, PlayerJoinManager joinManager, SaltPansConfig config, GuardPost[] boarders)
        {
            GameObject root = Child("Wreck Bell", parts, At(places.bell.at), Quaternion.Euler(0f, places.bell.yaw, 0f));
            GameObject swing = Child("Bell", root.transform, root.transform.position, root.transform.rotation);
            Model(Bell, swing.transform, Folder);
            var solid = root.AddComponent<BoxCollider>();
            solid.center = Vector3.down * 1.1f;
            solid.size = new Vector3(1.3f, 2f, 1.3f);
            var bell = root.AddComponent<StrikeBell>();
            var swings = new SerializedObject(bell);
            swings.FindProperty("_bell").objectReferenceValue = swing.transform;
            swings.FindProperty("_settleTime").floatValue = 6.5f;
            swings.ApplyModifiedPropertiesWithoutUndo();

            var seal = root.AddComponent<BellSeal>();
            var serialized = new SerializedObject(seal);
            Wire(serialized, joinManager, config);
            serialized.FindProperty("_bell").objectReferenceValue = bell;
            Fill(serialized.FindProperty("_boarders"), boarders);

            // The light sits in the bell's mouth and swings with it; the teeth stand on the deck, which falls toward the bow.
            serialized.FindProperty("_mouth").objectReferenceValue = Child("Mouth", swing.transform, root.transform.position + Vector3.down * 1.35f).transform;
            serialized.FindProperty("_ringAt").objectReferenceValue = Child("Tolls", root.transform, root.transform.position + Vector3.down * 2.54f, Quaternion.Euler(3.3f, places.bell.yaw, 0f)).transform;
            Teeth(serialized);
            Shine(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return seal;
        }

        static Seal BuildValves(Transform parts, Places places, PlayerJoinManager joinManager, SaltPansConfig config, GuardPost[] roused)
        {
            GameObject root = Child("Pump Mill", parts, At(places.sails));
            GameObject sails = Child("Sails", root.transform, root.transform.position);
            Model(Sails, sails.transform, Folder);
            var valves = new List<Object>();
            foreach (Spot place in places.valves)
            {
                GameObject valve = Child("Valve", root.transform, At(place.at));
                Model(Valve, valve.transform, Folder);
                valves.Add(valve.transform);
            }

            var seal = root.AddComponent<ValveSeal>();
            var serialized = new SerializedObject(seal);
            Wire(serialized, joinManager, config);
            Fill(serialized.FindProperty("_valves"), valves);
            serialized.FindProperty("_sails").objectReferenceValue = sails.transform;
            Fill(serialized.FindProperty("_roused"), roused);
            Teeth(serialized);
            Shine(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return seal;
        }

        static Seal BuildLever(Transform parts, Places places, PlayerJoinManager joinManager, SaltPansConfig config)
        {
            GameObject root = Child("Store Lever", parts, At(places.lever));
            GameObject arm = Child("Arm", root.transform, root.transform.position, Quaternion.Euler(-48f, 0f, 0f));
            Model(Lever, arm.transform, Folder);
            root.AddComponent<BoxCollider>().size = new Vector3(1.4f, 2.6f, 1.3f);
            var lever = root.AddComponent<WinchLever>();
            var arms = new SerializedObject(lever);
            Transform knob = Child("Knob", arm.transform, arm.transform.TransformPoint(Vector3.up * 1.6f)).transform;
            arms.FindProperty("_arm").objectReferenceValue = arm.transform;
            arms.FindProperty("_knob").objectReferenceValue = knob;
            arms.FindProperty("_sparks").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            arms.ApplyModifiedPropertiesWithoutUndo();

            var seal = root.AddComponent<LeverSeal>();
            var serialized = new SerializedObject(seal);
            Wire(serialized, joinManager, config);
            serialized.FindProperty("_lever").objectReferenceValue = lever;
            serialized.FindProperty("_knob").objectReferenceValue = knob;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return seal;
        }

        static SealedGate BuildGate(Transform parts, Transform land, Places places, PlayerJoinManager joinManager, SaltPansConfig config, params Seal[] seals)
        {
            GameObject root = Child("Sealed Gate", parts, Vector3.zero);
            GameObject holder = Child("Gate Leaf", root.transform, Vector3.zero);
            Model(Gate, holder.transform, Folder);
            GameObject block = Block("Gate Block", root.transform, new Vector3(3.2f, 0f, 84.2f), new Vector3(8.8f, 9f, 85f));
            LiftGate slide = SaltcoastUpperBuilder.Gate(Child("Gate Slide", root.transform, Vector3.zero), holder.transform, block.GetComponent<Collider>(), Vector3.down * 6.4f);
            var lights = new List<Object>();
            var hidden = new List<Object>(holder.GetComponentsInChildren<Renderer>());
            foreach (Spot place in places.seals)
            {
                GameObject light = Child("Seal Light", root.transform, At(place.at));
                Model(SealLight, light.transform, Folder);
                lights.Add(light);
                hidden.AddRange(light.GetComponentsInChildren<Renderer>());
            }

            foreach (string module in new[] { "SP_GateHouse", "SP_GateGlow" })
            {
                hidden.AddRange(land.Find(module).GetComponentsInChildren<Renderer>());
            }

            var gate = root.AddComponent<SealedGate>();
            var serialized = new SerializedObject(gate);
            Wire(serialized, joinManager, config);
            Fill(serialized.FindProperty("_seals"), seals);
            Fill(serialized.FindProperty("_lights"), lights);
            serialized.FindProperty("_gate").objectReferenceValue = slide;
            serialized.FindProperty("_before").rectValue = Rect.MinMaxRect(2.4f, 79f, 9.6f, 84.4f);
            serialized.FindProperty("_lookAt").vector3Value = new Vector3(6f, 3.4f, 83f);
            Shine(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var reveal = new SerializedObject(root.AddComponent<InteriorReveal>());
            reveal.FindProperty("_joinManager").objectReferenceValue = joinManager;
            reveal.FindProperty("_interior").boundsValue = new Bounds(new Vector3(6f, 0f, 104f), new Vector3(90f, 30f, 38.4f));
            Fill(reveal.FindProperty("_hideWhileInside"), hidden);
            reveal.ApplyModifiedPropertiesWithoutUndo();
            return gate;
        }

        /// <summary>The camera that sees what the pans mirror. It needs no shadows and no grade: the water has its own, and the picture is graded once.</summary>
        internal static MirrorView BuildMirror(Camera main)
        {
            var camera = new GameObject("Mirror Camera").AddComponent<Camera>();
            camera.depth = main.depth - 1f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            var view = new SerializedObject(camera.gameObject.AddComponent<MirrorView>());
            view.FindProperty("_main").objectReferenceValue = main;
            view.FindProperty("_level").floatValue = 0.1f;
            view.ApplyModifiedPropertiesWithoutUndo();
            return camera.GetComponent<MirrorView>();
        }

        // ---- Water and rope ----------------------------------------------------------------------------------------

        static void BuildTide(Transform parts, PlayerJoinManager joinManager, SaltPansConfig config, SealedGate gate)
        {
            var serialized = new SerializedObject(Child("Pans Tide", parts, Vector3.zero).AddComponent<PansTide>());
            Wire(serialized, joinManager, config);
            serialized.FindProperty("_gate").objectReferenceValue = gate;
            serialized.FindProperty("_field").rectValue = Field;
            serialized.FindProperty("_water").objectReferenceValue = SaltcoastUpperBuilder.Painted("SP_tide", "8f74e6", Folder, sheet: true);
            serialized.FindProperty("_foam").objectReferenceValue = SaltcoastUpperBuilder.Painted("SP_foam", "fbf3ff", Folder, sheet: true);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Ropeway BuildRopeway(Transform parts, Places places, PlayerJoinManager joinManager, SaltPansConfig config)
        {
            GameObject root = Child("Ropeway", parts, Vector3.zero);
            var corners = new[] { At(places.ropes[0].from), At(places.ropes[0].to), At(places.ropes[1].to), At(places.ropes[1].from) };
            var baskets = new List<Object>();
            for (int i = 0; i < 4; i++)
            {
                GameObject basket = Child("Basket", root.transform, corners[i]);
                Model(Basket, basket.transform, Folder);
                foreach (Transform part in basket.GetComponentsInChildren<Transform>())
                {
                    Blockout.ClearStatic(part.gameObject);
                }

                var floor = basket.AddComponent<BoxCollider>();
                floor.center = Vector3.down * 0.15f;
                floor.size = new Vector3(2.3f, 0.3f, 2.3f);
                basket.AddComponent<Rigidbody>().isKinematic = true;
                baskets.Add(basket.transform);
            }

            var ropeway = root.AddComponent<Ropeway>();
            var serialized = new SerializedObject(ropeway);
            Wire(serialized, joinManager, config);
            Fill(serialized.FindProperty("_corners"), corners.Length, (corner, i) => corner.vector3Value = corners[i]);
            Fill(serialized.FindProperty("_baskets"), baskets);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return ropeway;
        }

        // ---- Who is in the way -------------------------------------------------------------------------------------

        /// <summary>
        /// Everybody in the pans. Crabs and skates keep to the low ground, rakers to what stays dry, and shooters stand on the
        /// floes and towers around both. Each list has those who are always there, then those who join them while two play.
        /// The field is open, so each group comes only once somebody is really at its place, and nobody stands within 2 m of an edge.
        /// </summary>
        sealed class Guards
        {
            readonly Transform _parent;
            readonly PlayerJoinManager _joinManager;

            public Guards(Transform parent, PlayerJoinManager joinManager)
            {
                _parent = parent;
                _joinManager = joinManager;
            }

            // How near somebody has to be to one of a group's places before it comes (m). The tide house in the middle lies
            // beside every way: its group waits until somebody has climbed up to it.
            const float Near = 10f, NearCauseway = 8f, NearHouse = 5.5f;

            public GuardPost[] Boarders { get; private set; }
            public GuardPost[] Roused { get; private set; }

            public void PostAll()
            {
                (Enemy r, Enemy k, Enemy c, Enemy s, Enemy l) = PansFoeBuilder.Load();
                var none = new (Enemy, float, float, float)[0];
                Post("Apron", new[] { (c, -1.6f, 23.4f, 130f), (c, -6.4f, 20.8f, 110f) }, new[] { (s, 13.2f, 32.4f, 200f), (c, -3.2f, 34f, 170f), (k, 3.6f, 31.4f, 180f) });
                Post("Causeway", new[] { (r, -1.6f, 30.4f, 170f), (s, -12.6f, 35.6f, 120f) }, new[] { (r, -1.6f, 39.4f, 180f), (k, 6f, 37.6f, 200f) }, near: NearCauseway);
                Post("Tide House", new[] { (r, 2.8f, 50.2f, 190f), (r, -3f, 49.6f, 170f), (s, 0.2f, 50.8f, 180f) }, new[] { (r, 4.4f, 46f, 200f), (k, 8.8f, 44.6f, 220f), (k, -7.7f, 45f, 140f), (s, 13.4f, 43.6f, 250f) }, near: NearHouse);
                Post("South Flats", new[] { (s, -21.4f, 28.6f, 110f), (c, -17f, 31f, 110f) }, new[] { (k, -16f, 24f, 100f), (c, -25f, 26f, 90f) });
                Post("West Flats", new[] { (k, -14f, 42f, 90f), (k, -19.4f, 46.4f, 90f) }, new[] { (s, -20f, 52f, 130f), (c, -20f, 41f, 90f), (k, -14.4f, 53f, 120f) }, near: NearCauseway);
                Post("Wreck", new[] { (r, -32.4f, 40.9f, 120f), (l, -29.4f, 43.2f, 140f) }, new[] { (r, -25f, 36.4f, 130f), (s, -27.2f, 44.9f, 150f), (l, -34.4f, 39.3f, 120f) });
                Post("Mill Flats", new[] { (c, -26.4f, 66f, 150f), (c, -21f, 70f, 140f), (s, -22f, 62f, 140f) }, new[] { (k, -24.4f, 75f, 150f), (s, -30.6f, 57f, 130f), (k, -34.4f, 64f, 130f) });
                Post("North Flats", new[] { (k, 12.6f, 62.4f, 200f), (c, 17f, 61f, 220f) }, new[] { (k, 6.4f, 64.4f, 190f), (s, 15.4f, 56f, 230f), (c, 2.6f, 73f, 180f) }, near: NearCauseway);
                Post("Crane", new[] { (r, 27.2f, 28.6f, 220f) }, new[] { (r, 28.6f, 26.2f, 240f) });
                Post("Racks", new[] { (s, 27.3f, 40f, 160f), (s, 29.7f, 51.6f, 170f) }, none);
                Post("Store", new[] { (r, 35f, 66f, 190f), (r, 39.8f, 67f, 200f), (s, 38.9f, 70f, 200f) }, new[] { (l, 37.4f, 64.6f, 180f), (l, 33.4f, 68.4f, 170f), (s, 34.6f, 69.8f, 170f), (r, 37f, 68.6f, 180f) });
                Post("Gate", new[] { (r, 3.8f, 78f, 170f), (r, 8.4f, 78.4f, 190f), (s, 6f, 81.4f, 180f) }, new[] { (l, 6f, 76f, 180f), (r, 6.4f, 79.4f, 180f), (s, 4.1f, 80f, 170f), (k, 13f, 75f, 200f) }, near: NearCauseway);

                Boarders = new[]
                {
                    Post("First Boarders", new[] { (l, -27.8f, 44.2f, 230f), (l, -29.6f, 43.4f, 230f) }, new[] { (r, -30.8f, 41.6f, 230f), (l, -34.6f, 39.2f, 60f) }, called: true),
                    Post("Second Boarders", new[] { (r, -28.9f, 43.6f, 230f), (s, -26.8f, 45f, 230f) }, new[] { (r, -30.8f, 41.6f, 230f), (l, -34.6f, 39.2f, 60f), (l, -32.2f, 42.2f, 180f) }, called: true),
                    Post("Third Boarders", new[] { (r, -28.9f, 43.6f, 230f), (r, -30.8f, 41.6f, 230f) }, new[] { (s, -26.8f, 45f, 230f), (l, -34.6f, 39.2f, 60f), (l, -32.2f, 42.2f, 180f) }, called: true),
                };
                Roused = new[]
                {
                    Post("First Roused", new[] { (k, -36.6f, 71f, 90f), (k, -11.4f, 69.6f, 270f) }, new[] { (c, -22.4f, 78f, 170f), (k, -36f, 61.4f, 60f) }, called: true),
                    Post("Second Roused", new[] { (c, -38f, 73f, 90f), (c, -14f, 79.6f, 200f) }, new[] { (c, -25f, 63f, 20f), (k, -20f, 82f, 180f), (s, -11.4f, 76.6f, 260f) }, called: true),
                    Post("Third Roused", new[] { (k, -36.6f, 71f, 90f), (c, -22.4f, 78f, 170f) }, new[] { (k, -11.4f, 69.6f, 270f), (c, -36f, 62f, 60f), (k, -25f, 63f, 20f), (s, -25.6f, 79.4f, 180f) }, called: true),
                };
            }

            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo, bool called = false, float near = Near)
            {
                GuardPost post = PostGuard(name, _parent, _joinManager, always, forTwo, called, Land, called ? ArenaSceneBuilder.DebrisMaterial() : null);
                var serialized = new SerializedObject(post);
                serialized.FindProperty("_arriveRange").floatValue = near;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return post;
            }
        }
    }
}
