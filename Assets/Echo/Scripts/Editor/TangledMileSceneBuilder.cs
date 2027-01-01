using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Awakening;
using Echo.Capital;
using Echo.CameraRig;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Level;
using Echo.Menus;
using Echo.Mile;
using Echo.Session;
using Echo.Training;
using Echo.Tutorial;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;
using static Echo.Editor.TrainingShapes;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the Tangled Mile (docs/gameplay/tangled-mile/DESIGN.md): the four lessons of the couriers' road, the fights in the court of
    /// the post house, and the race for the medals. The land is Art/Blender/Claude/TangledMileLand, at Unity's own coordinates; every place
    /// comes out of docs/gameplay/tangled-mile/layout.json (<see cref="MileLayout"/>).
    /// Run with -executeMethod Echo.Editor.TangledMileSceneBuilder.Build.
    /// </summary>
    public static class TangledMileSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/TangledMile.unity";
        const string Stage = "TangledMile";
        const string Source = "Art/Blender/Claude/TangledMileLand/FBX";
        const string Folder = "Assets/Echo/Art/Environments/TangledMileLand";
        const string LandName = "Tangled Mile Land";
        const string ConfigPath = "Assets/Echo/Config/TangledMile.asset";
        const string LevelPath = "Assets/Echo/Config/TangledMileLevel.asset";

        static readonly string[] Lit = { "TM_Light", "TM_Glow", "TM_Far", "TM_Sky", "TM_Cloud" };
        static readonly string[] Modules = new[] { "TM_Land", "TM_Land_Road", "TM_Cliff", "TM_Stone", "TM_Root", "TM_Plants", "TM_Rail" }.Concat(Lit).ToArray();
        static readonly string[] Parts =
        {
            "TM_SnatcherBase", "TM_SnatcherArm", "TM_SnatcherTip", "TM_Knot", "TM_KnotBent", "TM_KnotBroken", "TM_KnotPiece", "TM_KnotCore", "TM_HammerPost", "TM_Hammer", "TM_Plate",
            "TM_HammerGate", "TM_StartGate", "TM_StartLamp", "TM_ExitGate", "TM_SealBronze", "TM_SealSilver", "TM_SealGold", "TM_Moving", "TM_BellPost", "TM_Bell", "TM_MarkPost", "TM_ClockBoard",
            "TM_RootBridge", "TM_Hurdle", "TM_SlideLight",
        };

        /// <summary>As long as they are modelled (m); they are stretched to where they lie.</summary>
        const float BridgeLong = 6.7f, HurdleLong = 4.8f;

        static readonly string[] BackdropShadowExclusions = { "TM_Land", "TM_Cliff", "TM_Plants", "TM_Light", "TM_Glow", "TM_Far", "TM_Sky", "TM_Cloud" };
        static readonly string[] InstancedFolders = { Folder + "/" };

        /// <summary>No jump goes over what is so high, not even a pushed one (m).</summary>
        const float TooHigh = 5.6f;

        /// <summary>The checkpoints, in their order.</summary>
        const int HollowPoint = 1, CourtPoint = 2, StartPoint = 3;

        /// <summary>So far round the middle of its ground does the last one count: over the whole opening of the court (m).</summary>
        public const float StartReach = 7f;

        /// <summary>How fast the courier of the course runs at their own pace (m/s); the medals' times stretch it.</summary>
        const float CourierRuns = 6.4f;

        static readonly Color Violet = new Color(0.68f, 0.38f, 1f);

        /// <summary>What every part is built with.</summary>
        sealed class Kit
        {
            public MileLayout Layout;
            public PlayerJoinManager Party;
            public TangledMileConfig Config;

            /// <summary>Holds everything that moves, is struck or lights up; nothing of it is melted together.</summary>
            public Transform Live;

            /// <summary>Plain light whose colour its own script says.</summary>
            public Material Light;
        }

        [MenuItem("Echo/Build Tangled Mile")]
        public static void Build()
        {
            MileLayout layout = MileLayout.Load();
            Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            Vector3 spawn = layout.arrival.at.At + Vector3.up * 0.05f;
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, spawn);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), spawn);

            var places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, Modules, "TM_Land", "TM_Rail", Lit, places.solids, Folder);
            Physics.SyncTransforms();

            var kit = new Kit
            {
                Layout = layout,
                Party = joinManager,
                Config = ArenaSceneBuilder.LoadOrCreateAsset<TangledMileConfig>(ConfigPath),
                Live = new GameObject("Tangled Mile").transform,
                Light = ArenaSceneBuilder.GlowMaterial("MileLight", Color.white, 1f),
            };

            foreach (MileLayout.View view in layout.camera.views)
            {
                Look(kit, view.name, view.at.At, view.pitch, view.distance, view.below, view.inner, view.outer);
            }

            LookFurther(kit, layout.camera.pull_back[0], layout.camera.views.Single(view => view.name == "Fork"));

            EchoGap gap = BuildGap(kit);
            BuildHollow(kit, gap);
            BuildSnatchers(kit);
            BuildKnot(kit);
            BuildHammers(kit);
            PostCourt court = BuildCourt(kit);
            (MileCourse course, GuardPost[] posts) = (BuildCourse(kit), court.GetComponentsInChildren<GuardPost>());
            BuildFalls(kit, course, posts);

            Point(kit, "Hollow", HollowPoint, null);
            Point(kit, "Court", CourtPoint, null);
            Point(kit, "Start", StartPoint, court, StartReach);
            BuildExit(kit, hud);
            // One can fall off the road everywhere but where one comes in and goes out. Under the gap and the course it is MileFalls that counts.
            CliffEdgeBuilder.Open(land, "TM_Rail", new[] { "TM_Cliff", "TM_Stone" }, new[]
            {
                Rect.MinMaxRect(-64f, -14f, -48f, 4f), Rect.MinMaxRect(-100f, 27f, 30f, 63f), Rect.MinMaxRect(10f, 63f, 40f, 84f),
            }, joinManager, ArenaSceneBuilder.LoadOrCreateAsset<HighmarchConfig>("Assets/Echo/Config/Highmarch.asset"), posts, Folder);
            BuildLamps(kit);

            hud.AddComponent<SceneFadeIn>();
            AtmosphereBuilder.ApplyMile();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1500f;
            Set(camera.GetComponent<CameraHaze>(), ("_ground", -8f));
            Set(new GameObject("Basin Mist").AddComponent<GorgeMist>(), ("_top", -7f), ("_depth", 9f));
            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene, kit.Live);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] The Tangled Mile written to {ScenePath}");
        }

        [Serializable]
        sealed class Places
        {
            public SolidPlace[] solids;
        }

        static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            Material painted = MillToSaltcoastBuilder.PaintedMaterial("TM_painted", outlined: true, Folder), ground = MillToSaltcoastBuilder.PaintedMaterial("TM_ground", outlined: false, Folder);
            var materials = new Dictionary<string, Material>
            {
                ["TM_painted"] = painted,
                ["TM_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("TM_leafy", outlined: false, Folder),
                ["TM_far"] = MillToSaltcoastBuilder.PaintedMaterial("TM_far", outlined: false, Folder),
                ["TM_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("TM_cloud", outlined: false, Folder),
                ["TM_sky"] = Unshaded("TM_sky", Color.white, Folder),
                ["TM_light"] = Unshaded("TM_light", new Color(2.1f, 1.3f, 0.66f), Folder),
                ["TM_glow"] = Unshaded("TM_glow", new Color(1.5f, 1.25f, 2.1f), Folder),
                ["TM_core"] = Unshaded("TM_core", new Color(1.2f, 2.1f, 1.3f), Folder),
                ["TM_unseen"] = ground,
            };
            foreach (string name in new[] { "TM_sky", "TM_light", "TM_glow", "TM_core" })
            {
                materials[name].SetFloat("_Gloom", 0f);
            }

            foreach (Material shaded in new[] { painted, ground, materials["TM_leafy"], materials["TM_far"] })
            {
                shaded.SetFloat("_ShadowTint", 0.7f);
                shaded.SetColor("_ShadowHue", new Color(0.86f, 0.84f, 1.18f));
            }

            Material cloud = materials["TM_cloud"];
            cloud.SetFloat("_ShadowTint", 0.92f);
            cloud.SetColor("_ShadowHue", new Color(0.92f, 0.9f, 1.12f));
            cloud.SetFloat("_Threshold", 0.12f);
            cloud.SetFloat("_Haze", 0.35f);
            materials["TM_far"].SetFloat("_Haze", 0f);
            materials["TM_sky"].SetFloat("_Haze", 0f);
            foreach (string module in Modules.Concat(Parts))
            {
                var own = new Dictionary<string, Material>(materials);
                if (module.StartsWith("TM_Land") || module == "TM_Cliff")
                {
                    own["TM_painted"] = ground; // its shade is painted on
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }
        }

        // ---- What they share -------------------------------------------------------------------------------------------------------

        static void Look(Kit kit, string name, Vector3 at, float pitch, float distance, float below, float inner, float outer, float clearAir = 90f)
        {
            string path = $"Assets/Echo/Config/{Stage}{name}View.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(path) == null;
            HighmarchSceneBuilder.View(name, kit.Party, at, pitch, distance, below, Stage);
            if (made)
            {
                var config = AssetDatabase.LoadAssetAtPath<OverlookConfig>(path);
                (config.Inner, config.Outer, config.ClearAir) = (inner, outer, clearAir);
                EditorUtility.SetDirty(config);
            }
        }

        /// <summary>
        /// While everybody runs on the course the camera stands further off. Round the fork, where a view of its own shows both ways, it is left
        /// out: in the same picture each of the two would be worth only half.
        /// </summary>
        static void LookFurther(Kit kit, MileLayout.Farther ground, MileLayout.View fork)
        {
            float pitch = ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath).CameraPitch;
            float east = fork.at.At.x + fork.outer - 1f, north = fork.at.At.z + fork.outer - 1f;
            Stretch("Course", Rect.MinMaxRect(east, ground.min.Flat.y, ground.max.Flat.x, ground.max.Flat.y));
            Stretch("Far Course", Rect.MinMaxRect(ground.min.Flat.x, north, east, ground.max.Flat.y));
            void Stretch(string name, Rect over)
            {
                Look(kit, name, new Vector3(over.center.x, 0f, over.center.y), pitch, ground.distance, 0f, 0f, 6f, clearAir: 0f);
                Set(GameObject.Find($"{name} Overlook").GetComponent<CameraOverlook>(), ("_half", over.size * 0.5f));
            }
        }

        /// <summary>A checkpoint stands beside the way; what counts is the ground the whole way leads over.</summary>
        /// <param name="reach">How far that reaches at least (m).</param>
        static void Point(Kit kit, string name, int order, MonoBehaviour after, float reach = 0f)
        {
            MileLayout.Rest place = kit.Layout.checkpoints[order - 1];
            Checkpoint point = WarFrontSceneBuilder.CreateCheckpoint(kit.Party, $"{name} Checkpoint", place.at.At, order, LevelPath, after: after);
            Set(point, ("_passedAt", place.area.at.At), ("_passedReach", Mathf.Max(reach, place.area.radius)));
        }

        static EchoSpring Spring(Kit kit, MileLayout.Spot at)
        {
            Transform spring = TideLockSceneBuilder.BuildSpring(at.At, TideLockSceneBuilder.Config(), kit.Party);
            spring.SetParent(kit.Live, true);
            return spring.GetComponent<EchoSpring>();
        }

        static BoxCollider Box(GameObject on, Vector3 size, Vector3 middle)
        {
            var box = on.AddComponent<BoxCollider>();
            box.size = size;
            box.center = middle;
            return box;
        }

        static Renderer Ball(Transform parent, Material light, Vector3 at, float wide)
        {
            GameObject ball = ArenaSceneBuilder.CreateVisual(PrimitiveType.Sphere, "Glow", parent, light);
            ball.transform.localPosition = at;
            ball.transform.localScale = Vector3.one * wide;
            var renderer = ball.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        /// <summary>A lesson: its spring, its drawn sign on a board with a light behind it, and the way it opens.</summary>
        static void Lesson(Kit kit, int step, EchoHelpKind move, PlayerAbility sign, MileLayout.Spot spring, MileLayout.Spot signAt, LessonWay way, params EchoSpring[] others)
        {
            Vector3 middle = signAt.At;
            float high = Physics.Raycast(middle, Vector3.down, out RaycastHit ground, 6f) ? ground.distance : 2.4f;
            Transform board = TrainingCourseBuilder.Board(kit.Live, sign, middle + Vector3.down * high, high);
            Renderer halo = Light(board, "Halo", Block("BoardHalo", new Vector3(1.6f, 1.4f, 0.03f), 0.01f), kit.Light,
                Vector3.up * high + Quaternion.Euler(TrainingCourseBuilder.BoardLean, 0f, 0f) * Vector3.forward * 0.1f, new Vector3(TrainingCourseBuilder.BoardLean, 0f, 0f));
            Set(Child($"Lesson {step}", kit.Live, spring.At).AddComponent<EchoLesson>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_move", (int)move), ("_sign", (int)sign),
                ("_spring", Spring(kit, spring)), ("_way", way), ("_others", others.Cast<Object>().ToArray()), ("_checkpointBeyond", CourtPoint), ("_step", step), ("_board", halo));
        }

        // ---- The hollow and the gap ------------------------------------------------------------------------------------------------

        static EchoGap BuildGap(Kit kit)
        {
            const float over = 0.5f;
            MileLayout.Gap gap = kit.Layout.gap;
            Vector3 near = gap.near.At, far = gap.far.At, way = far - near;
            GameObject root = Child("Gap", kit.Live, near);
            // It grows out of the near edge, a little under the paving of both sides.
            Transform bridge = Child("Root Bridge", root.transform, near - way.normalized * over + Vector3.up * 0.02f, Quaternion.LookRotation(way)).transform;
            float length = way.magnitude + over * 2f;
            Transform look = Child("Roots", bridge, bridge.position, bridge.rotation).transform;
            look.localScale = new Vector3(1f, 1f, length / BridgeLong);
            Model("TM_RootBridge", look, Folder);
            BoxCollider solid = Box(bridge.gameObject, new Vector3(2.6f, 0.3f, length), new Vector3(0f, -0.15f, length * 0.5f));
            var one = root.AddComponent<EchoGap>();
            Set(one, ("_joinManager", kit.Party), ("_config", kit.Config), ("_near", near), ("_beyond", gap.done.at.At), ("_beyondReach", gap.done.radius), ("_bridge", bridge), ("_bridgeSolid", solid));
            Lesson(kit, 1, EchoHelpKind.Push, PlayerAbility.EchoPush, gap.spring, gap.sign, one, Spring(kit, gap.side_ledge.spring));
            return one;
        }

        static void BuildHollow(Kit kit, EchoGap gap)
        {
            MileLayout.Hollow hollow = kit.Layout.hollow;
            var route = new CourierRoute(MileLayout.All(hollow.courier));
            MileLayout.Leap leap = hollow.courier_jump;
            route.Do(route.MetresOf(leap.from), route.MetresOf(leap.lands), CourierMove.Pushed, 0.85f);
            GameObject root = Child("Courier of the Hollow", kit.Live, hollow.at.At);
            var scene = root.AddComponent<CourierScene>();
            Set(scene, ("_joinManager", kit.Party), ("_config", kit.Config), ("_courier", BuildCourier(root.transform, hollow.courier[0].At)), ("_watchedFrom", hollow.at.At), ("_watchReach", hollow.starts_when_within),
                ("_until", gap));
            SetKeys(scene, "_keys", route.Keys(7f));
        }

        /// <summary>Somebody in the players' own shape, in violet, with an echo of their own.</summary>
        static Courier BuildCourier(Transform parent, Vector3 at)
        {
            Material memory = Memory();
            NightFigure Figure(string name)
            {
                NightFigure figure = OldCapitalSceneBuilder.Figure(name, parent, at, 90f, dark: false, 0.82f, lamp: false);
                foreach (Renderer part in figure.GetComponentsInChildren<Renderer>(true))
                {
                    part.sharedMaterials = Enumerable.Repeat(memory, part.sharedMaterials.Length).ToArray();
                }

                return figure;
            }

            var courier = Child("Courier", parent, at).AddComponent<Courier>();
            AnimationClip Clip(string name) => OldCapitalSceneBuilder.GuardClip(name);
            Set(courier, ("_figure", Figure("Runner")), ("_echo", Figure("Runner's Echo")), ("_run", Clip("Sprint_Loop")), ("_air", Clip("Jump_Loop")), ("_roll", Clip("Roll")), ("_strike", Clip("Heavy")), ("_stand", Clip("Guard_Idle")));
            return courier;
        }

        /// <summary>What the road remembers: runners and foes.</summary>
        static Material Memory()
        {
            Material memory = MillToSaltcoastBuilder.ModelMaterial("TM_memory", "Echo/Memory", Folder);
            memory.SetColor("_Deep", new Color(0.36f, 0.18f, 0.78f));
            memory.SetColor("_Bright", new Color(0.72f, 0.5f, 1f));
            memory.SetColor("_Rim", new Color(0.95f, 0.88f, 1f));
            memory.SetFloat("_Alpha", 0.84f);
            memory.SetFloat("_RimStrength", 1.1f);
            return memory;
        }

        static void SetKeys(Object on, string field, CourierKey[] keys)
        {
            var serialized = new SerializedObject(on);
            Fill(serialized.FindProperty(field), keys.Length, (item, i) =>
            {
                item.FindPropertyRelative("At").vector3Value = keys[i].At;
                item.FindPropertyRelative("Time").floatValue = keys[i].Time;
                item.FindPropertyRelative("Move").intValue = (int)keys[i].Move;
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- The snatchers ---------------------------------------------------------------------------------------------------------

        static void BuildSnatchers(Kit kit)
        {
            MileLayout.Snatchers lane = kit.Layout.snatchers;
            RootSnatchers snatchers = Snatch(kit, "Snatchers", lane.pairs, onCourse: false, 1.4f, lane.half_width + 0.5f);
            MileLayout.Thing last = lane.pairs[lane.pairs.Length - 1];
            BoxCollider bar = Box(Child("Bar", snatchers.transform, last.at.At, Quaternion.Euler(0f, last.yaw, 0f)), new Vector3(lane.half_width * 2f + 1.6f, TooHigh, 0.5f), Vector3.up * (TooHigh * 0.5f));
            Set(snatchers, ("_bar", bar), ("_beyond", lane.done.at.At), ("_beyondReach", lane.done.radius));
            Lesson(kit, 2, EchoHelpKind.Dodge, PlayerAbility.EchoDodge, lane.spring, lane.sign, snatchers);
        }

        static RootSnatchers Snatch(Kit kit, string name, MileLayout.Thing[] pairs, bool onCourse, float along, float aside)
        {
            GameObject root = Child(name, kit.Live, pairs[0].at.At, Quaternion.Euler(0f, pairs[0].yaw, 0f));
            var arms = new List<(Transform Root, Transform Tip, int Pair)>();
            for (int i = 0; i < pairs.Length; i++)
            {
                foreach ((MileLayout.Spot foot, float turn) in new[] { (pairs[i].left, 0f), (pairs[i].right, 180f) })
                {
                    // Both turn their x to the middle of the way.
                    Transform stump = Child("Snatcher", root.transform, foot.At, Quaternion.Euler(0f, pairs[i].yaw + turn, 0f)).transform;
                    Model("TM_SnatcherBase", stump, Folder);
                    Box(stump.gameObject, new Vector3(0.8f, 1.1f, 0.8f), Vector3.up * 0.55f);
                    Transform arm = Child("Arm", stump, stump.position + Vector3.up * 0.35f, stump.rotation).transform;
                    Model("TM_SnatcherArm", arm, Folder);
                    Transform tip = Child("Tip", arm, arm.TransformPoint(0f, 1.45f, 0f), arm.rotation).transform;
                    Model("TM_SnatcherTip", tip, Folder);
                    arms.Add((arm, tip, i));
                }
            }

            var snatchers = root.AddComponent<RootSnatchers>();
            Set(snatchers, ("_joinManager", kit.Party), ("_config", kit.Config), ("_onCourse", onCourse), ("_pairs", pairs.Select(pair => pair.at.At).ToArray()), ("_reachAlong", along), ("_reachAside", aside));
            var serialized = new SerializedObject(snatchers);
            Fill(serialized.FindProperty("_arms"), arms.Count, (item, i) =>
            {
                item.FindPropertyRelative("Root").objectReferenceValue = arms[i].Root;
                item.FindPropertyRelative("Tip").objectReferenceValue = arms[i].Tip;
                item.FindPropertyRelative("Pair").intValue = arms[i].Pair;
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return snatchers;
        }

        // ---- The knot --------------------------------------------------------------------------------------------------------------

        static void BuildKnot(Kit kit) => Lesson(kit, 3, EchoHelpKind.Strike, PlayerAbility.EchoStrike, kit.Layout.knot.spring, kit.Layout.knot.sign, Knot(kit, "Knot", kit.Layout.knot, onCourse: false));

        static RootKnot Knot(Kit kit, string name, MileLayout.Knot place, bool onCourse)
        {
            GameObject root = Child(name, kit.Live, place.at.At, Quaternion.Euler(0f, place.yaw, 0f));
            BoxCollider solid = Box(root, new Vector3(place.solid.size.At.x, TooHigh, place.solid.size.At.z), Vector3.up * (TooHigh * 0.5f));
            GameObject whole = Model("TM_Knot", root.transform, Folder), bent = Model("TM_KnotBent", root.transform, Folder), broken = Model("TM_KnotBroken", root.transform, Folder);
            Transform heart = Child("Core", root.transform, root.transform.TransformPoint(0f, 1.35f, -0.15f), root.transform.rotation).transform;
            Model("TM_KnotCore", heart, Folder);
            Renderer core = Light(heart, "Shine", Ball(), ArenaSceneBuilder.GlowMaterial("KnotCore", new Color(0.45f, 1f, 0.5f), 0.8f), Vector3.zero);
            var pieces = new Object[5];
            for (int i = 0; i < pieces.Length; i++)
            {
                Transform piece = Child("Piece", root.transform, root.transform.TransformPoint((i - 2) * 0.7f, 0.9f + 0.35f * (i % 3), 0f), root.transform.rotation * Quaternion.Euler(0f, 0f, i * 67f)).transform;
                Model("TM_KnotPiece", piece, Folder);
                pieces[i] = piece;
            }

            var knot = root.AddComponent<RootKnot>();
            Set(knot, ("_joinManager", kit.Party), ("_config", kit.Config), ("_onCourse", onCourse), ("_whole", whole), ("_bent", bent), ("_broken", broken), ("_heart", heart.gameObject), ("_core", core), ("_solid", solid), ("_pieces", pieces));
            return knot;

            Mesh Ball() => Turned("KnotShine", 14, new Vector2(0f, -0.45f), new Vector2(0.3f, -0.34f), new Vector2(0.45f, 0f), new Vector2(0.3f, 0.34f), new Vector2(0f, 0.45f));
        }

        // ---- The two hammers -------------------------------------------------------------------------------------------------------

        static void BuildHammers(Kit kit)
        {
            const float axle = 1.05f;
            MileLayout.Hammers place = kit.Layout.hammers;
            Vector3 middle = place.plate.At;
            GameObject root = Child("Two Hammers", kit.Live, middle);
            Transform plate = Child("Plate", root.transform, middle).transform;
            Model("TM_Plate", plate, Folder);
            Box(plate.gameObject, new Vector3(1.9f, 0.12f, 1.9f), Vector3.up * 0.06f);
            var hammers = new Object[2];
            var from = new Vector3[2];
            for (int i = 0; i < 2; i++)
            {
                MileLayout.Thing one = place.pair[i];
                Transform post = Child($"Hammer {i + 1}", root.transform, one.at.At, Quaternion.Euler(0f, one.yaw, 0f)).transform;
                Model("TM_HammerPost", post, Folder);
                Box(post.gameObject, new Vector3(1.9f, 1.3f, 2.1f), new Vector3(0f, 0.65f, -0.1f));
                Transform hammer = Child("Swings", post, post.position + Vector3.up * axle, post.rotation).transform;
                Model("TM_Hammer", hammer, Folder);
                hammers[i] = hammer;
                from[i] = middle + (one.at.At - middle).normalized * 1.2f;
            }

            MileLayout.Thing gate = place.gate;
            (Transform leaf, Collider solid) = Gate("Hammer Gate", root.transform, gate, "TM_HammerGate");
            var two = root.AddComponent<TwoHammers>();
            Set(two, ("_joinManager", kit.Party), ("_config", kit.Config), ("_plate", plate), ("_plateReach", place.plate_radius + 0.15f), ("_hammers", hammers), ("_from", from), ("_raised", place.up_degrees), ("_struck", place.down_degrees),
                ("_gate", leaf), ("_gateSolid", solid), ("_gateSinks", gate.sinks), ("_glint", ArenaSceneBuilder.ParryGlintMaterial()));
            Lesson(kit, 4, EchoHelpKind.Guard, PlayerAbility.EchoGuard, place.spring, place.sign, two);
        }

        /// <summary>A leaf that sinks, and what one runs into, which stays.</summary>
        static (Transform Leaf, Collider Solid) Gate(string name, Transform parent, MileLayout.Thing gate, string module)
        {
            Transform root = Child(name, parent, gate.at.At, Quaternion.Euler(0f, gate.yaw, 0f)).transform;
            Transform leaf = Child("Leaf", root, root.position, root.rotation).transform;
            Model(module, leaf, Folder);
            return (leaf, Box(root.gameObject, new Vector3(gate.wide + 0.4f, TooHigh, 0.5f), Vector3.up * (TooHigh * 0.5f)));
        }

        // ---- The court of the post house -------------------------------------------------------------------------------------------

        static PostCourt BuildCourt(Kit kit)
        {
            MileLayout.Court place = kit.Layout.court;
            GameObject root = Child("Post House Court", kit.Live, place.begins.at.At);
            GameObject barrier = SaltcoastUpperBuilder.Barrier("Court Barrier", root.transform, place.ways.on.at.At, place.ways.on.wide, place.ways.on.yaw, MistGateBuilder.Valley);
            GameObject back = SaltcoastUpperBuilder.Barrier("Court Way Back", root.transform, place.ways.@in.at.At, place.ways.@in.wide, place.ways.@in.yaw, MistGateBuilder.Valley);
            GuardPost Post(string name, Enemy[] always, Enemy[] forTwo)
            {
                (Enemy, float, float, float) Stand(Enemy foe, int i) => (foe, place.foes_stand[i].At.x, place.foes_stand[i].At.z, 180f);
                return PostGuard(name, root.transform, kit.Party, always.Select(Stand).ToArray(), forTwo.Select((foe, i) => Stand(foe, always.Length + i)).ToArray(), called: true,
                    (x, z) => new Vector3(x, place.begins.at.At.y, z), ArenaSceneBuilder.DebrisMaterial());
            }

            (Enemy ramkin, Enemy wayguard, Enemy rimebell) = HighmarchFoeBuilder.Load();
            (Enemy stumplash, Enemy leafwing, _) = GreenwoodFoeBuilder.Load();
            GuardPost first = Post("First Fight", new[] { ramkin, ramkin, stumplash }, new[] { leafwing, wayguard });
            // The first two of the second fight carry the lights.
            GuardPost second = Post("Second Fight", new[] { wayguard, stumplash, leafwing }, new[] { rimebell, ramkin });
            var lamps = new Object[2];
            for (int i = 0; i < lamps.Length; i++)
            {
                GameObject lamp = Child($"Echo Lamp {i + 1}", root.transform, root.transform.position);
                var reach = lamp.AddComponent<SphereCollider>();
                reach.isTrigger = true;
                reach.radius = 0.6f;
                lamps[i] = lamp.AddComponent<EchoLamp>();
                Set(lamps[i], ("_core", Ball(lamp.transform, kit.Light, Vector3.zero, 0.34f)), ("_halo", Ball(lamp.transform, kit.Light, Vector3.zero, 0.95f)), ("_reach", reach));
            }

            var court = root.AddComponent<PostCourt>();
            Set(court, ("_joinManager", kit.Party), ("_config", kit.Config), ("_middle", place.begins.at.At), ("_begins", place.begins.radius), ("_first", first), ("_second", second), ("_lamps", lamps),
                ("_spring", Spring(kit, place.spring)), ("_barrier", barrier), ("_wayBack", back), ("_onWide", place.ways.on.wide), ("_backWide", place.ways.@in.wide), ("_courtAt", place.middle.At), ("_courtReach", place.radius), ("_checkpointBeyond", StartPoint), ("_memory", Memory()));
            return court;
        }

        // ---- The course ------------------------------------------------------------------------------------------------------------

        static MileCourse BuildCourse(Kit kit)
        {
            MileLayout.Course place = kit.Layout.course;
            GameObject root = Child("Course", kit.Live, place.start.area.at.At);

            (Transform startGate, Collider startSolid) = Gate("Start Gate", root.transform, place.start.gate, "TM_StartGate");
            Object[] lamps = place.start.lamps.Select(at =>
            {
                Renderer lamp = Model("TM_StartLamp", Child("Start Lamp", root.transform, at.At).transform, Folder).GetComponentInChildren<Renderer>();
                lamp.sharedMaterial = kit.Light;
                lamp.shadowCastingMode = ShadowCastingMode.Off;
                return (Object)lamp;
            }).ToArray();

            GameObject post = Child("Bell", root.transform, place.bell.at.At);
            Model("TM_BellPost", post.transform, Folder);
            Transform swings = Child("Swings", post.transform, post.transform.position + Vector3.up * 2.55f).transform;
            Model("TM_Bell", swings, Folder);
            var reach = post.AddComponent<SphereCollider>();
            reach.isTrigger = true;
            reach.center = Vector3.up * 1.5f;
            reach.radius = 0.95f;
            foreach (float side in new[] { -1.05f, 1.05f })
            {
                Box(Child("Leg", post.transform, post.transform.position), new Vector3(0.5f, 2.8f, 0.6f), new Vector3(side, 1.4f, 0f));
            }

            foreach (MileLayout.Thing pair in place.snatchers)
            {
                Snatch(kit, "Course Snatchers", new[] { pair }, onCourse: true, 0.7f, Vector3.Distance(pair.left.At, pair.at.At));
            }

            foreach (MileLayout.Thing hurdle in place.hurdles)
            {
                // A root across the road.
                GameObject low = Child("Hurdle", root.transform, hurdle.at.At, Quaternion.Euler(0f, hurdle.yaw, 0f));
                Transform look = Child("Root", low.transform, low.transform.position, low.transform.rotation).transform;
                look.localScale = new Vector3(hurdle.@long / HurdleLong, 1f, 1f);
                Model("TM_Hurdle", look, Folder);
                Box(low, new Vector3(hurdle.@long, hurdle.tall, hurdle.tall), Vector3.up * (hurdle.tall * 0.5f));
            }

            RootKnot knot = Knot(kit, "Course Knot", place.knot, onCourse: true);
            RoadPieces road = BuildRoad(kit, place.moving);
            SealGate gate = BuildSealGate(kit);
            RaceMarks marks = BuildMarks(kit, place.start.mark_post.At);
            MileClock[] clocks =
            {
                Clock(kit, "Clock at the Start", new[] { place.clock.main.At }, 0.78f, board: true),
                Clock(kit, "Clock at the Bell", new[] { place.clock.at_bell.At }, 0.78f, board: true),
                Clock(kit, "Clock on the Way", MileLayout.All(place.clock.along), 1.15f, board: false),
            };

            // What lies on both ways of the fork counts for everybody; what lies on one is only somewhere to come back to.
            List<MileLayout.CoursePlace> shared = place.places.Where(one => one.@short && one.@long).ToList();
            int fork = shared.FindIndex(one => one.name == "fork");
            Vector3[] rests = place.places.Where(one => one.@short != one.@long).Select(one => one.at.At).ToArray();

            var course = root.AddComponent<MileCourse>();
            Vector2 area = place.start.area.size.Flat;
            Set(course, ("_joinManager", kit.Party), ("_config", kit.Config), ("_places", shared.Select(one => one.at.At).ToArray()), ("_startAt", place.start.area.at.At), ("_startHalf", area * 0.5f),
                ("_startPlaces", MileLayout.All(place.start.waits_at)), ("_startGate", startGate), ("_startSolid", startSolid), ("_startSinks", place.start.gate.sinks), ("_lamps", lamps),
                ("_bell", post.AddComponent<StrikePlate>()), ("_bellSwings", swings), ("_clocks", clocks.Cast<Object>().ToArray()), ("_courier", BuildCourier(root.transform, place.ways.@short[0].At)),
                ("_knot", knot), ("_road", road), ("_gate", gate), ("_marks", marks), ("_springs", place.springs.Append(place.start.spring).Select(at => (Object)Spring(kit, at)).ToArray()));
            var serialized = new SerializedObject(course);
            Fill(serialized.FindProperty("_rests"), rests.Length, (item, i) =>
            {
                item.FindPropertyRelative("After").intValue = fork;
                item.FindPropertyRelative("At").vector3Value = rests[i];
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SetKeys(course, "_courierWay", CourseRoute(place).Keys(CourierRuns));
            BuildSlide(kit, course, gate);
            return course;
        }

        /// <summary>What the courier does on the short way.</summary>
        public static CourierRoute CourseRoute(MileLayout.Course place)
        {
            const float roll = 1.25f, rollTakes = 0.36f, hurdle = 1.6f, hurdleTakes = 0.5f, strikeTakes = 0.55f, strikeFrom = 1.5f;
            var route = new CourierRoute(MileLayout.All(place.ways.@short));
            foreach (MileLayout.Thing gap in place.gaps)
            {
                route.Leap(gap.from.At, gap.to.At);
            }

            foreach (MileLayout.Thing pair in place.snatchers)
            {
                float at = route.Along(pair.at.At);
                route.Do(at - roll, at + roll, CourierMove.Roll, rollTakes);
            }

            foreach (MileLayout.Thing one in place.hurdles)
            {
                float at = route.Along(one.at.At);
                route.Do(at - hurdle, at + hurdle, CourierMove.Jump, hurdleTakes);
            }

            float knot = route.Along(place.knot.at.At) - strikeFrom;
            route.Do(knot, knot, CourierMove.Strike, strikeTakes);
            return route;
        }

        static RoadPieces BuildRoad(Kit kit, MileLayout.Thing[] moving)
        {
            GameObject root = Child("Moving Road", kit.Live, Vector3.zero);
            var road = root.AddComponent<RoadPieces>();
            var serialized = new SerializedObject(road);
            serialized.FindProperty("_joinManager").objectReferenceValue = kit.Party;
            Vector3 size = moving[0].size.At;
            serialized.FindProperty("_half").vector2Value = new Vector2(size.x, size.z) * 0.5f;
            Fill(serialized.FindProperty("_pieces"), moving.Length, (item, i) =>
            {
                Transform body = Child(moving[i].name, root.transform, moving[i].from.At).transform;
                Model("TM_Moving", body, Folder);
                Box(body.gameObject, size, Vector3.down * (size.y * 0.5f));
                item.FindPropertyRelative("Body").objectReferenceValue = body;
                item.FindPropertyRelative("From").vector3Value = moving[i].from.At;
                item.FindPropertyRelative("To").vector3Value = moving[i].to.At;
                item.FindPropertyRelative("Takes").floatValue = moving[i].seconds;
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return road;
        }

        static MileClock Clock(Kit kit, string name, Vector3[] at, float high, bool board)
        {
            Transform root = Child(name, kit.Live, at[0]).transform;
            if (board)
            {
                Model("TM_ClockBoard", root, Folder);
            }

            Transform front = Child("Front", root, root.position + Vector3.back * 0.3f).transform;
            WorldNumber Line(string line, float tall)
            {
                var number = Child(line, front, front.position).AddComponent<WorldNumber>();
                Set(number, ("_height", tall));
                return number;
            }

            var clock = front.gameObject.AddComponent<MileClock>();
            Set(clock, ("_courier", Line("Courier", high * 0.72f)), ("_lines", Enumerable.Range(1, PlayerDeviceRoster.MaxPlayers).Select(i => (Object)Line($"Player {i}", high)).ToArray()), ("_along", at.Length > 1 ? at : Array.Empty<Vector3>()), ("_apart", new Vector2(high * 3.2f, high * 1.16f)));
            return clock;
        }

        static RaceMarks BuildMarks(Kit kit, Vector3 at)
        {
            GameObject root = Child("Mark Post", kit.Live, at);
            Model("TM_MarkPost", root.transform, Folder);
            Box(root, new Vector3(1.6f, 2.6f, 0.6f), Vector3.up * 1.3f);
            // As on the model: three pegs in each row, bronze below; two marks go on a peg.
            var pegs = new List<Object>();
            Mesh ring = Disc("RaceMark", 0.1f, 0.05f, 12);
            foreach (float row in new[] { 0.98f, 1.52f, 2.06f })
            {
                foreach (float deep in new[] { -0.1f, -0.19f })
                {
                    foreach (float peg in new[] { -0.12f, 0.14f, 0.4f })
                    {
                        pegs.Add(Light(root.transform, "Mark", ring, kit.Light, new Vector3(peg, row + 0.02f, deep), new Vector3(90f, 0f, 0f)));
                    }
                }
            }

            var wreath = Child("Wreath", root.transform, at + Vector3.up * 3f).AddComponent<SpriteRenderer>();
            wreath.sprite = ThingsToFindConfig.Load().Wreath;
            if (wreath.sprite != null)
            {
                wreath.transform.localScale = Vector3.one * (0.95f / wreath.sprite.bounds.size.x);
            }

            var marks = root.AddComponent<RaceMarks>();
            Set(marks, ("_joinManager", kit.Party), ("_config", kit.Config), ("_pegs", pegs.ToArray()), ("_wreath", wreath));
            return marks;
        }

        static void BuildSlide(Kit kit, MileCourse course, SealGate gate)
        {
            MileLayout.Slide slide = kit.Layout.course.slide;
            Vector3[] path = MileLayout.All(slide.path);
            Vector3 foot = path[path.Length - 1];
            GameObject root = Child("Root Slide", kit.Live, path[0]);
            // Hangs over the foot once the roots carry up.
            GameObject light = Child("Carries Up", root.transform, foot + Vector3.up * 2.2f);
            Model("TM_SlideLight", light.transform, Folder);
            Set(light.AddComponent<SmallLight>(), ("_color", new Color(0.5f, 1.3f, 0.75f)), ("_reach", 5f));
            Set(root.AddComponent<RootSlide>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_course", course), ("_gate", gate), ("_path", path), ("_topReach", slide.on.radius), ("_footLight", light));
        }

        // ---- The way on ------------------------------------------------------------------------------------------------------------

        static SealGate BuildSealGate(Kit kit)
        {
            MileLayout.Exit place = kit.Layout.exit;
            (Transform leaf, Collider solid) = Gate("Seal Gate", kit.Live, place.gate, "TM_ExitGate");
            var lights = new List<Object>();
            var marks = new List<Object>();
            Mesh glow = Disc("SealGlow", 0.86f, 0.04f, 26), mark = Disc("SealMark", 0.17f, 0.05f, 14);
            var faces = new Vector3(90f, 0f, 0f);
            foreach (MileLayout.Thing seal in place.seals)
            {
                // Its face is to the south: the light hangs behind it, the winner's mark under it.
                Transform holder = Child($"Seal {seal.name}", leaf.parent, seal.at.At, Quaternion.Euler(0f, seal.yaw, 0f)).transform;
                Model(seal.fbx, holder, Folder);
                lights.Add(Light(holder, "Light", glow, kit.Light, Vector3.forward * 0.16f, faces));
                marks.Add(Light(holder, "Mark", mark, kit.Light, new Vector3(0f, -0.98f, -0.05f), faces));
            }

            var gate = leaf.parent.gameObject.AddComponent<SealGate>();
            Set(gate, ("_leaf", leaf), ("_solid", solid), ("_sinks", place.gate.sinks), ("_lights", lights.ToArray()), ("_marks", marks.ToArray()));
            return gate;
        }

        static void BuildExit(Kit kit, GameObject hud)
        {
            const float slow = 0.55f, fade = 1.3f;
            MileLayout.Thing trigger = kit.Layout.exit.trigger;
            float turn = trigger.yaw * Mathf.Deg2Rad;
            Vector3 middle = trigger.at.At, size = trigger.size.At;
            // The area of an exit lies along the map: as large as the turned one at its middle.
            var half = new Vector2(size.x * Mathf.Abs(Mathf.Cos(turn)) + size.z * Mathf.Abs(Mathf.Sin(turn)), size.x * Mathf.Abs(Mathf.Sin(turn)) + size.z * Mathf.Abs(Mathf.Cos(turn))) * 0.45f;
            StageExit exit = WarFrontSceneBuilder.CreateExit(null, kit.Party, hud, Rect.MinMaxRect(middle.x - half.x, middle.z - half.y, middle.x + half.x, middle.z + half.y), SceneNames.Ashforge, null);
            Set(exit, ("_onward", new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * slow), ("_fade", fade));
        }

        static void BuildFalls(Kit kit, MileCourse course, GuardPost[] posts)
        {
            const float courseFrom = 27f;
            var falls = Child("Falls", kit.Live, Vector3.zero).AddComponent<MileFalls>();
            Set(falls, ("_joinManager", kit.Party), ("_config", kit.Config), ("_course", course), ("_guards", posts.Cast<Object>().ToArray()));
            MileLayout.Box[] boxes = kit.Layout.falls.boxes;
            var serialized = new SerializedObject(falls);
            Fill(serialized.FindProperty("_depths"), boxes.Length, (item, i) =>
            {
                item.FindPropertyRelative("Min").vector2Value = boxes[i].min.Flat;
                item.FindPropertyRelative("Max").vector2Value = boxes[i].max.Flat;
                item.FindPropertyRelative("Under").floatValue = boxes[i].y;
                item.FindPropertyRelative("IsCourse").boolValue = boxes[i].min.Flat.y >= courseFrom;
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildLamps(Kit kit)
        {
            Transform root = Child("Lamps", kit.Live, Vector3.zero).transform;
            foreach ((MileLayout.Spot[] spots, Color color, float far) in new[] { (kit.Layout.lamps.warm, new Color(1.6f, 0.95f, 0.46f), 6.5f), (kit.Layout.lamps.violet, Violet * 1.6f, 7f) })
            {
                foreach (MileLayout.Spot spot in spots)
                {
                    Set(Child("Lamp", root, spot.At).AddComponent<SmallLight>(), ("_color", color), ("_reach", far));
                }
            }
        }

        static void OptimizeScene(Scene scene, Transform live)
        {
            Transform[] roots = Array.ConvertAll(scene.GetRootGameObjects(), go => go.transform);
            int shadowsOff = ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            int instanced = ScenePerfOptimizer.EnableGpuInstancing(roots, InstancedFolders);
            int deduped = ScenePerfOptimizer.DeduplicateIdenticalMaterials(roots);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            dynamicRoots.UnionWith(live.GetComponentsInChildren<Transform>(true));
            int cleared = ScenePerfOptimizer.ClearBatchingStatic(dynamicRoots);
            int batched = roots.Sum(root => ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots));
            Debug.Log($"[EchoPerf] TangledMile optimized: shadowsOff={shadowsOff}, instancedMats={instanced}, dedupedMatSlots={deduped}, staticCleared={cleared}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }
    }
}
