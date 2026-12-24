using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Echo.Awakening;
using Echo.CameraRig;
using Echo.Greenwood;
using Echo.Level;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Generates Greenwood's settlement road (D60) on one sculpted land (D51): over the ridge with its view of the Root
    /// Hall, down to the stream and the log court, up the main rise or round by the mill, to the stump court with the
    /// woodcutter's echo, and the barred gate; behind it, by <see cref="GreenwoodUpperBuilder"/>, on to the Root Hall. The land, what
    /// stands on it and where everything happens come from <see cref="GreenwoodKit"/>. Opened from the title screen. Run with
    /// -executeMethod Echo.Editor.GreenwoodSceneBuilder.Build.
    /// </summary>
    public static class GreenwoodSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Greenwood.unity";
        const string LevelConfigPath = "Assets/Echo/Config/GreenwoodLevel.asset";
        const string WoodcutterConfigPath = "Assets/Echo/Config/Woodcutter.asset";
        const string LookoutConfigPath = "Assets/Echo/Config/GreenwoodLookout.asset";
        const string LookPath = "Assets/Echo/Config/GreenwoodLook.asset";
        static readonly string[] BackdropShadowExclusions = { "Far Cedars", "GD_Plants", "GU_Plants" };
        static readonly string[] InstancedFolders = { "Assets/Echo/Art/Environments/Greenwood/" };

        [MenuItem("Echo/Build Greenwood")]
        public static void Build()
        {
            GreenwoodKit.Import();
            GreenwoodFoeBuilder.Build();
            GreenwoodKit.Placement placement = GreenwoodKit.ReadPlacement();
            GreenwoodKit.Places places = placement.places;
            Vector3 spawn = places.spawn + Vector3.up * 0.05f;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, spawn);
            var rig = Object.FindAnyObjectByType<SharedCameraRig>();
            var camera = ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath);
            AwakeningSceneBuilder.AimCampaignCamera(rig, camera, spawn);

            GreenwoodKit.Upper upper = GreenwoodKit.ReadUpper();
            GreenwoodKit.Placed placed = GreenwoodKit.Place(placement, upper);
            Turn(placed.Wheel);
            var ground = new List<Collider> { placed.Land };
            BuildSolids(new GameObject("Greenwood Solids").transform, placement, upper, ground);
            BuildLookout(joinManager, rig, places.lookout, camera.CameraDistance);
            BuildCheckpoints(joinManager, places);
            Transform parts = new GameObject("Hall Road").transform;
            Caption words = WarFrontSceneBuilder.CreateCaption(hud.transform, "Greenwood Message", 1f, -225f);
            StageNotes notes = GreenwoodUpperBuilder.BuildNotes(parts, joinManager, words, upper);
            Timber bar = GreenwoodUpperBuilder.BuildGate(parts, joinManager, upper, notes);
            BuildWoodcutter(joinManager, "Woodcutter", places.work, places.stump, placement.hunt, ground, bar, onlyTogether: false);
            GreenwoodUpperBuilder.BuildHall(parts, placed.Whole, joinManager);
            GreenwoodUpperBuilder.BuildLift(parts, joinManager, upper, notes, GreenwoodUpperBuilder.PostGuards(parts, joinManager, upper));
            GreenwoodUpperBuilder.BuildPond(parts, joinManager, upper, notes);
            Timber tree = GreenwoodUpperBuilder.BuildRingedTree(parts, joinManager, upper, notes);
            GreenwoodUpperBuilder.BuildCutters(joinManager, upper, placed.UpperLand, tree);
            FenlightSceneBuilder.Set(notes, ("_ground", BelfryStagBuilder.Build(joinManager, hud, words, upper)));
            GreenwoodUpperBuilder.BuildCheckpoints(joinManager, upper, LevelConfigPath);
            placed.Scenery.Add(tree.transform);
            TutorialStretchBuilder.FadeOccluders(joinManager, placed.Scenery);
            Vector3 on = upper["onward"];
            // Invisible safety floor extension beyond the open mossy arch trail so players walk off into the continuing forest.
            GameObject trail = new GameObject("Continuing Forest Trail");
            trail.transform.SetParent(parts, false);
            trail.transform.position = new Vector3(on.x, on.y - 0.35f, on.z + 9.0f);
            var trailCol = trail.AddComponent<BoxCollider>();
            trailCol.size = new Vector3(6.6f, 0.5f, 20.0f);

            GoldenHareBuilder.PlaceForScene(Echo.Menus.SceneNames.Greenwood, joinManager);
            WarFrontSceneBuilder.CreateExit(null, joinManager, hud, Blockout.Area(on.x - 3f, on.x + 3f, on.z - 0.6f, on.z + 10f),
                Echo.Menus.SceneNames.LostValley, null,
                travel: WarFrontSceneBuilder.TravelConfig("Assets/Echo/Config/LostValleyTravel.asset", "LostValley/", "The Lost Valley"));
            hud.AddComponent<SceneFadeIn>();
            ApplyForestLight();
            OptimizeScene(scene);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Greenwood written to {ScenePath}");
        }

        static void OptimizeScene(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            Transform[] rootTransforms = System.Array.ConvertAll(roots, go => go.transform);
            int shadowsOff = ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            int deduped = ScenePerfOptimizer.DeduplicateIdenticalMaterials(rootTransforms);
            int instanced = ScenePerfOptimizer.EnableGpuInstancing(rootTransforms, InstancedFolders);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            int batched = 0;
            foreach (Transform root in rootTransforms)
            {
                batched += ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots);
            }

            Debug.Log($"[EchoPerf] Greenwood optimized: shadowsOff={shadowsOff}, dedupedMatSlots={deduped}, instancedMats={instanced}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        // ---- The road ---------------------------------------------------------------------------------------------

        /// <summary>Bridge decks, goods and the stump. The land itself is solid already.</summary>
        static void BuildSolids(Transform parent, GreenwoodKit.Placement placement, GreenwoodKit.Upper upper, List<Collider> ground)
        {
            foreach (GreenwoodKit.Solid[] solids in new[] { placement.solids, upper.solids })
            {
                foreach (GreenwoodKit.Solid solid in solids)
                {
                    Blockout.Box(parent, "Solid", new Vector3(solid.x, solid.y, solid.z), new Vector3(solid.w, solid.h, solid.d), Quaternion.Euler(solid.pitch, solid.yaw, 0f));
                }
            }

            // Low enough to step onto. Round enough: twelve corners.
            for (int turn = 0; turn < 3; turn++)
            {
                ground.Add(Blockout.Box(parent, "Stump", placement.places.stump + Vector3.up * 0.13f, new Vector3(2.8f, 0.26f, 1.5f), Quaternion.Euler(0f, 60f * turn, 0f)).GetComponent<Collider>());
            }
        }

        static void BuildLookout(PlayerJoinManager joinManager, SharedCameraRig rig, Vector3 place, float usualDistance)
        {
            var lookout = new GameObject("Lookout").AddComponent<LookoutFraming>();
            lookout.transform.position = place;
            var framing = new SerializedObject(lookout);
            framing.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<LookoutConfig>(LookoutConfigPath);
            framing.FindProperty("_joinManager").objectReferenceValue = joinManager;
            framing.FindProperty("_rig").objectReferenceValue = rig;
            framing.FindProperty("_usualDistance").floatValue = usualDistance;
            framing.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Turn(Transform wheel)
        {
            var turning = new SerializedObject(wheel.gameObject.AddComponent<Waterwheel>());

            // The flume pours onto its right side as the camera sees it.
            turning.FindProperty("_speed").floatValue = -26f;
            turning.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildCheckpoints(PlayerJoinManager joinManager, GreenwoodKit.Places places)
        {
            bool made = AssetDatabase.LoadAssetAtPath<LevelConfig>(LevelConfigPath) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<LevelConfig>(LevelConfigPath);
            if (made)
            {
                // Low, so that the upper one waits until somebody is really up there.
                config.CheckpointRadius = 4.6f;
                config.CheckpointHeight = 0.5f;
                EditorUtility.SetDirty(config);
            }

            // On this side of the bridge: what lives in the log court is out of sight from there.
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Bridge Checkpoint", new Vector3(0.2f, places.lower.y, 7.4f), 0, LevelConfigPath);
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Stump Court Checkpoint", places.upper, 1, LevelConfigPath);
        }

        // ---- The woodcutter ---------------------------------------------------------------------------------------

        internal static Woodcutter BuildWoodcutter(PlayerJoinManager joinManager, string name, Vector3 place, Vector3 work, GreenwoodKit.Disc[] hunt, List<Collider> ground, Timber wood, bool onlyTogether)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<WoodcutterConfig>(WoodcutterConfigPath);
            Transform root = new GameObject(name).transform;
            Vector3 toWork = work - place;
            toWork.y = 0f;
            root.SetPositionAndRotation(place, Quaternion.LookRotation(toWork));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GreenwoodKit.CutterPath), root);
            model.name = "Woodcutter Model";
            Animator animator = model.GetComponent<Animator>();
            if (animator == null)
            {
                animator = model.AddComponent<Animator>();
            }

            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.updateWhenOffscreen = true;
            var solid = root.gameObject.AddComponent<CapsuleCollider>();
            solid.center = Vector3.up * 0.95f;
            solid.radius = 0.42f;
            solid.height = 1.9f;

            Transform edge = AxeEdge(root, model, config);
            var trail = edge.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = ArenaSceneBuilder.GlowMaterial("AxeTrail", new Color(0.8f, 0.6f, 1f), 0.6f);
            trail.time = 0.24f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.8f, 1f, 0.1f);
            trail.minVertexDistance = 0.08f;
            trail.emitting = false;
            trail.shadowCastingMode = ShadowCastingMode.Off;

            var woodcutter = new SerializedObject(root.gameObject.AddComponent<Woodcutter>());
            woodcutter.FindProperty("_config").objectReferenceValue = config;
            woodcutter.FindProperty("_joinManager").objectReferenceValue = joinManager;
            woodcutter.FindProperty("_body").objectReferenceValue = solid;
            woodcutter.FindProperty("_animator").objectReferenceValue = animator;
            woodcutter.FindProperty("_skin").objectReferenceValue = skin;
            woodcutter.FindProperty("_memory").objectReferenceValue = GreenwoodKit.Memory();
            foreach (string take in new[] { "Remember", "Hone", "Fell", "Break", "Release" })
            {
                woodcutter.FindProperty("_" + take.ToLowerInvariant()).objectReferenceValue = WarFrontSceneBuilder.Clip(GreenwoodKit.CutterPath, take);
            }

            foreach (string take in new[] { "Stalk", "Back", "StepLeft", "StepRight" })
            {
                woodcutter.FindProperty("_" + char.ToLowerInvariant(take[0]) + take.Substring(1)).objectReferenceValue = WarFrontSceneBuilder.Clip(GreenwoodKit.CutterStepsPath, take);
            }

            SerializedProperty roams = woodcutter.FindProperty("_roams");
            roams.arraySize = hunt.Length;
            for (int i = 0; i < hunt.Length; i++)
            {
                roams.GetArrayElementAtIndex(i).vector3Value = new Vector3(hunt[i].x, hunt[i].z, hunt[i].r);
            }

            SerializedProperty floor = woodcutter.FindProperty("_ground");
            floor.arraySize = ground.Count;
            for (int i = 0; i < ground.Count; i++)
            {
                floor.GetArrayElementAtIndex(i).objectReferenceValue = ground[i];
            }

            woodcutter.FindProperty("_edge").objectReferenceValue = edge;
            woodcutter.FindProperty("_trail").objectReferenceValue = trail;
            woodcutter.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            woodcutter.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            woodcutter.FindProperty("_healthFill").objectReferenceValue = HealthBar(root);
            woodcutter.FindProperty("_wood").objectReferenceValue = wood;
            woodcutter.FindProperty("_onlyTogether").boolValue = onlyTogether;
            woodcutter.ApplyModifiedPropertiesWithoutUndo();
            return (Woodcutter)woodcutter.targetObject;
        }

        /// <summary>Over his hat, like the other enemies' bars. Returns the part that shrinks.</summary>
        static Transform HealthBar(Transform root)
        {
            Transform bar = new GameObject("Health Bar").transform;
            bar.SetParent(root, false);
            bar.localPosition = Vector3.up * 2.35f;
            bar.localScale = new Vector3(1.2f, 0.14f, 0.06f);
            ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Back", bar, ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarBack", new Color(0.12f, 0.12f, 0.12f)));
            Transform fill = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Fill", bar,
                ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarFill", new Color(0.4f, 0.9f, 0.4f))).transform;
            fill.localPosition = new Vector3(0f, 0f, -0.6f);
            fill.localScale = new Vector3(1f, 0.75f, 0.2f);
            return fill;
        }

        /// <summary>
        /// An empty on the axe's bone at the middle of its edge, placed from the measured path (frame, lateral, height,
        /// forward). Checks it against every take, and the config's swing against the same path, so that a changed rig
        /// can't put the blow somewhere else than the picture.
        /// </summary>
        static Transform AxeEdge(Transform root, GameObject model, WoodcutterConfig config)
        {
            Transform axe = null;
            foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
            {
                axe = bone.name == "Axe" ? bone : axe;
            }

            Transform edge = new GameObject("Axe Edge").transform;
            edge.SetParent(axe, false);
            bool placed = false;
            float worst = 0f, turned = 0f, reach = 0f;
            foreach ((string take, List<Vector4> path) in Contacts())
            {
                AnimationClip clip = WarFrontSceneBuilder.Clip(GreenwoodKit.CutterPath, take);
                foreach (Vector4 sample in path)
                {
                    float time = (sample.x - 1f) / 30f;
                    clip.SampleAnimation(model, time);

                    // The model's left is Blender's +X and Unity's -X.
                    var local = new Vector3(-sample.y, sample.z, sample.w);
                    if (!placed)
                    {
                        placed = true;
                        edge.position = root.TransformPoint(local);
                    }

                    worst = Mathf.Max(worst, Vector3.Distance(edge.position, root.TransformPoint(local)));
                    float frame = (time - config.SwingFrom) * config.SwingRate;
                    if (take == "Fell" && frame > -0.01f && frame < config.SwingAngles.Length - 0.99f)
                    {
                        turned = Mathf.Max(turned, Mathf.Abs(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg - config.SwingAngles[Mathf.RoundToInt(frame)]));
                        reach = Mathf.Max(reach, new Vector2(local.x, local.z).magnitude);
                    }
                }
            }

            WarFrontSceneBuilder.Clip(GreenwoodKit.CutterPath, "Hone").SampleAnimation(model, 0f);
            string report = $"[Echo] The woodcutter's axe follows its measured path to within {worst * 100f:0.0} cm, and the config's swing to within {turned:0.0} degrees; it reaches {reach:0.00} m.";
            if (!placed || worst > 0.05f || turned > 1f)
            {
                Debug.LogError(report);
            }
            else
            {
                Debug.Log(report);
            }

            return edge;
        }

        /// <summary>{"Take": [[frame, lateral, height, forward], ...], ...}: lists in lists, which JsonUtility can't read.</summary>
        static IEnumerable<(string Take, List<Vector4> Path)> Contacts()
        {
            foreach (Match take in Regex.Matches(File.ReadAllText(GreenwoodKit.ContactPath), "\"(\\w+)\"\\s*:\\s*\\[((?:\\s*\\[[^\\]]*\\]\\s*,?)*)\\s*\\]"))
            {
                var path = new List<Vector4>();
                foreach (Match row in Regex.Matches(take.Groups[2].Value, "\\[([^\\]]*)\\]"))
                {
                    float[] n = System.Array.ConvertAll(row.Groups[1].Value.Split(','), text => float.Parse(text, CultureInfo.InvariantCulture));
                    path.Add(new Vector4(n[0], n[1], n[2], n[3]));
                }

                yield return (take.Groups[1].Value, path);
            }
        }

        // ---- Light ------------------------------------------------------------------------------------------------

        /// <summary>After docs/gameplay/greenwood/01-lift.png: warm sun through leaves, pale green depth, cool shade.</summary>
        static void ApplyForestLight()
        {
            AtmosphereBuilder.Apply();
            var haze = new Color(0.68f, 0.82f, 0.74f);
            Light sun = Object.FindAnyObjectByType<Light>();
            sun.color = new Color(1f, 0.9f, 0.68f);
            sun.intensity = 1.6f;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.fogColor = haze;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.58f, 0.6f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.44f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.22f);

            GameObject camera = GameObject.FindWithTag("MainCamera");
            camera.GetComponent<Camera>().backgroundColor = haze;
            var depth = new SerializedObject(camera.GetComponent<CameraHaze>());
            depth.FindProperty("_start").floatValue = 7f;
            depth.FindProperty("_depth").floatValue = 58f;
            depth.ApplyModifiedPropertiesWithoutUndo();

            // The campaign's look with green edges instead of violet ones.
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(LookPath) == null)
            {
                AssetDatabase.CopyAsset("Assets/Echo/Config/AwakeningLook.asset", LookPath);
            }

            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LookPath);
            if (look.TryGet(out Vignette vignette))
            {
                vignette.color.Override(new Color(0.05f, 0.12f, 0.09f));
                vignette.intensity.Override(0.2f);
                EditorUtility.SetDirty(vignette);
            }

            Object.FindAnyObjectByType<Volume>().sharedProfile = look;
        }
    }
}
