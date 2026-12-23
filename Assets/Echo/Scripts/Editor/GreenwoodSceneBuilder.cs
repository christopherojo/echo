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
    /// Generates Greenwood's settlement road (D60): the entry, the log court, the main rise and the loop past the
    /// waterwheel, the stump court with the woodcutter's echo, and the shut way to the Root Hall. The art comes from
    /// <see cref="GreenwoodKit"/>; the floors, walls and slopes here are the rules. Not part of the campaign: opened from
    /// the title screen. Run with -executeMethod Echo.Editor.GreenwoodSceneBuilder.Build.
    /// </summary>
    public static class GreenwoodSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Greenwood.unity";
        const string LevelConfigPath = "Assets/Echo/Config/GreenwoodLevel.asset";
        const string WoodcutterConfigPath = "Assets/Echo/Config/Woodcutter.asset";
        const string LookPath = "Assets/Echo/Config/GreenwoodLook.asset";

        /// <summary>Height of everything past the rises.</summary>
        public const float Upper = 2f;

        public static readonly Vector3 SpawnPosition = new Vector3(0f, 0.05f, 1.2f);
        public static readonly Vector3 LowerCheckpoint = new Vector3(0f, 0f, 11.5f);

        /// <summary>At the head of the stairs, near enough to the east loop's end that either way up reaches it.</summary>
        public static readonly Vector3 UpperCheckpoint = new Vector3(0f, Upper, 25.4f);

        /// <summary>East of his stump. The way past him is along the court's east side.</summary>
        public static readonly Vector3 WoodcutterPosition = new Vector3(-0.5f, Upper, 29f);
        public static readonly Vector3 StumpPosition = new Vector3(-2.42f, Upper, 29f);

        /// <summary>Before the shut gate to the Root Hall.</summary>
        public static readonly Rect ExitArea = Blockout.Area(-2f, 2f, 36.4f, 39.4f);

        /// <summary>One piece of the road: its footprint, and its height at the south and the north end.</summary>
        readonly struct Pad
        {
            public readonly string Name;
            public readonly Rect Area;
            public readonly float South;
            public readonly float North;

            public Pad(string name, Rect area, float south, float north)
            {
                Name = name;
                Area = area;
                South = south;
                North = north;
            }
        }

        static readonly Pad[] Road =
        {
            new Pad("Entry", Blockout.Area(-2f, 2f, 0f, 8f), 0f, 0f),
            new Pad("Log Court", Blockout.Area(-4f, 4f, 8f, 16f), 0f, 0f),
            new Pad("Main Rise", Blockout.Area(-2f, 2f, 16f, 24f), 0f, Upper),
            new Pad("Mill Spur", Blockout.Area(4f, 14f, 10f, 14f), 0f, 0f),
            new Pad("Mill Landing", Blockout.Area(10f, 14f, 14f, 16f), 0f, 0f),
            new Pad("Mill Rise", Blockout.Area(10f, 14f, 16f, 24f), 0f, Upper),
            new Pad("Upper Landing", Blockout.Area(10f, 14f, 24f, 26f), Upper, Upper),
            new Pad("Return", Blockout.Area(4f, 14f, 26f, 30f), Upper, Upper),
            new Pad("Stump Court", Blockout.Area(-4f, 4f, 24f, 32f), Upper, Upper),
            new Pad("Root Hall Road", Blockout.Area(-2f, 2f, 32f, 40f), Upper, Upper),
        };

        /// <summary>The walls stand this far inside the edge, where the rails are.</summary>
        const float RailInset = 0.2f;
        const float FloorDepth = 0.4f;

        [MenuItem("Echo/Build Greenwood")]
        public static void Build()
        {
            GreenwoodKit.Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            var scenery = new List<Object>();
            Transform wheel = GreenwoodKit.Place(scenery);
            Turn(wheel);
            BuildCollision(new GameObject("Greenwood Collision").transform);
            BuildCheckpoints(joinManager);
            BuildWoodcutter(joinManager);
            TutorialStretchBuilder.FadeOccluders(joinManager, scenery);
            WarFrontSceneBuilder.CreateExit(null, joinManager, hud, ExitArea, "", null, "The way to the Root Hall is shut. This is the end of the build.");
            hud.AddComponent<SceneFadeIn>();
            ApplyForestLight();

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Greenwood written to {ScenePath}");
        }

        // ---- The road ---------------------------------------------------------------------------------------------

        static void BuildCollision(Transform parent)
        {
            foreach (Pad pad in Road)
            {
                Rect area = pad.Area;
                if (Mathf.Approximately(pad.South, pad.North))
                {
                    Blockout.Box(parent, pad.Name, new Vector3(area.center.x, pad.South - FloorDepth * 0.5f, area.center.y),
                        new Vector3(area.width, FloorDepth, area.height), Quaternion.identity);
                }
                else
                {
                    Vector3 from = new Vector3(area.center.x, pad.South, area.yMin), to = new Vector3(area.center.x, pad.North, area.yMax);
                    Quaternion slope = Quaternion.LookRotation(to - from);
                    Blockout.Box(parent, pad.Name, (from + to) * 0.5f + slope * Vector3.down * (FloorDepth * 0.5f),
                        new Vector3(area.width, FloorDepth, (to - from).magnitude), slope);
                }

                Wall(parent, pad, Vector2.left, area.xMin, area.yMin, area.yMax);
                Wall(parent, pad, Vector2.right, area.xMax, area.yMin, area.yMax);
                Wall(parent, pad, Vector2.down, area.yMin, area.xMin, area.xMax);
                Wall(parent, pad, Vector2.up, area.yMax, area.xMin, area.xMax);
            }

            Blockout.Solid(parent, "Logs", Blockout.Area(-3.8f, -1.6f, 12.55f, 15.45f), 2f);
            Blockout.Box(parent, "Gate", new Vector3(0f, Upper + 2f, 39.6f), new Vector3(4.4f, 4f, 0.6f), Quaternion.identity);

            // Low enough to step onto. Round enough: twelve corners.
            for (int turn = 0; turn < 3; turn++)
            {
                Blockout.Box(parent, "Stump", StumpPosition + Vector3.up * 0.13f, new Vector3(2.8f, 0.26f, 1.5f), Quaternion.Euler(0f, 60f * turn, 0f));
            }
        }

        /// <summary>Invisible walls along one edge of a pad, open wherever another pad continues it.</summary>
        static void Wall(Transform parent, Pad pad, Vector2 outward, float edge, float from, float to)
        {
            bool alongZ = outward.x != 0f;
            var gaps = new List<Vector2>();
            foreach (Pad other in Road)
            {
                Rect next = other.Area;
                float touching = outward.x > 0f ? next.xMin : outward.x < 0f ? next.xMax : outward.y > 0f ? next.yMin : next.yMax;
                var span = alongZ ? new Vector2(next.yMin, next.yMax) : new Vector2(next.xMin, next.xMax);
                if (other.Name != pad.Name && Mathf.Approximately(touching, edge) && span.x < to && span.y > from)
                {
                    gaps.Add(new Vector2(Mathf.Max(from, span.x), Mathf.Min(to, span.y)));
                }
            }

            gaps.Sort((a, b) => a.x.CompareTo(b.x));
            gaps.Add(new Vector2(to, to));
            float at = from;
            foreach (Vector2 gap in gaps)
            {
                if (gap.x > at + 0.01f)
                {
                    // Beside an opening it ends where the next pad's own wall starts: no lip in the way.
                    float start = at > from ? at - RailInset : at, end = gap.x < to ? gap.x + RailInset : gap.x;
                    float bottom = pad.South - 0.5f, top = pad.North + AwakeningSceneBuilder.RailHeight;
                    float side = edge - (outward.x + outward.y) * (RailInset - Blockout.RailThickness * 0.5f);
                    float middle = (start + end) * 0.5f, height = (bottom + top) * 0.5f;
                    Blockout.Box(parent, pad.Name + " Rail", alongZ ? new Vector3(side, height, middle) : new Vector3(middle, height, side),
                        alongZ ? new Vector3(Blockout.RailThickness, top - bottom, end - start) : new Vector3(end - start, top - bottom, Blockout.RailThickness),
                        Quaternion.identity);
                }

                at = Mathf.Max(at, gap.y);
            }
        }

        static void Turn(Transform wheel)
        {
            var turning = new SerializedObject(wheel.gameObject.AddComponent<Waterwheel>());

            // The flume pours onto its right side as the camera sees it.
            turning.FindProperty("_speed").floatValue = -26f;
            turning.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildCheckpoints(PlayerJoinManager joinManager)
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

            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Lower Court Checkpoint", LowerCheckpoint, 0, LevelConfigPath);
            WarFrontSceneBuilder.CreateCheckpoint(joinManager, "Upper Court Checkpoint", UpperCheckpoint, 1, LevelConfigPath);
        }

        // ---- The woodcutter ---------------------------------------------------------------------------------------

        static void BuildWoodcutter(PlayerJoinManager joinManager)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<WoodcutterConfig>(WoodcutterConfigPath);
            Transform root = new GameObject("Woodcutter").transform;
            root.SetPositionAndRotation(WoodcutterPosition, Quaternion.LookRotation(Vector3.left));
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

            woodcutter.FindProperty("_edge").objectReferenceValue = edge;
            woodcutter.FindProperty("_trail").objectReferenceValue = trail;
            woodcutter.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            woodcutter.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            woodcutter.FindProperty("_healthFill").objectReferenceValue = HealthBar(root);
            woodcutter.ApplyModifiedPropertiesWithoutUndo();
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
