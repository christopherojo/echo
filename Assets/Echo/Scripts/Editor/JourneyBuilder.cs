using System;
using System.IO;
using System.Linq;
using Echo.Bosses;
using Echo.Menus;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// The road through the whole journey: a travel config for every stage, and every stage's way out leading to the next one.
    /// <see cref="Build"/> touches only the exits in the scenes that are there, so no stage has to be built again for it.
    /// Run with -executeMethod Echo.Editor.JourneyBuilder.Build.
    /// </summary>
    public static class JourneyBuilder
    {
        const string ConfigFolder = "Assets/Echo/Config";
        const string RoadSource = "Art/Blender/Claude/TravelCard";

        /// <summary>
        /// The journey in its order. A stage that isn't in the build yet is stepped over, and the last one that is there is an
        /// end: the pages, then the title screen.
        /// </summary>
        static readonly string[] Stages =
        {
            SceneNames.Awakening, SceneNames.WarFront, SceneNames.SaltPans, SceneNames.Greenwood, SceneNames.Highmarch, SceneNames.MusterGround,
            SceneNames.BuriedPass, SceneNames.TangledMile, SceneNames.Ashforge, SceneNames.LastSpan, SceneNames.Fenlight, SceneNames.FenFerry, SceneNames.LostValley, SceneNames.OldCapital,
        };

        /// <summary>The stage that comes after this one; empty after the last.</summary>
        public static string After(string stage)
        {
            int next = Array.IndexOf(Stages, stage) + 1;
            return next > 0 && next < Stages.Length ? Stages[next] : "";
        }

        /// <summary>
        /// The road to a stage. Without a stage of its own (a test's exit) it is the first one. As long as a stage's road isn't
        /// painted its page stays dark: another land's road would be a lie.
        /// </summary>
        internal static StageTravelConfig TravelTo(string scene)
        {
            if (string.IsNullOrEmpty(scene) || scene == SceneNames.WarFront)
            {
                return WarFrontSceneBuilder.TravelConfig($"{ConfigFolder}/WarFrontTravel.asset");
            }

            string path = $"{ConfigFolder}/{scene}Travel.asset";
            if (File.Exists($"{RoadSource}/{scene}/road.png") && File.Exists($"{RoadSource}/{scene}/road.json"))
            {
                return WarFrontSceneBuilder.TravelConfig(path, $"{scene}/");
            }

            var dark = ArenaSceneBuilder.LoadOrCreateAsset<StageTravelConfig>(path);
            dark.Picture = null;
            dark.Runner = dark.Standing = Array.Empty<Texture2D>();
            dark.Path = Array.Empty<Vector3>();
            EditorUtility.SetDirty(dark);
            return dark;
        }

        /// <summary>
        /// The way out of a stage between two lands: shut until its guard has fallen and the party has the clasp of the crown that the
        /// guard kept, then on to the next stage, walking by themselves while it gets dark, and the light that shows it to them (<see cref="OnwardLight"/>).
        /// </summary>
        /// <param name="guard">Has to be there already.</param>
        /// <param name="area">Where the party has to stand to go on (x, z).</param>
        /// <param name="ground">The middle of it on the ground, or a place on the way there: the light flies to it.</param>
        /// <param name="onward">The way they walk on (x, z; length 0 to 1).</param>
        internal static StageExit WayPastAGuard(string stage, BossGround guard, PlayerJoinManager joinManager, GameObject hud, Rect area, Vector3 ground, Vector2 onward)
        {
            StageExit exit = WarFrontSceneBuilder.CreateExit(null, joinManager, hud, area, After(stage), null);
            var way = new SerializedObject(exit);
            way.FindProperty("_onward").vector2Value = onward;
            way.FindProperty("_fade").floatValue = 1.3f;
            way.FindProperty("_guard").objectReferenceValue = guard;
            way.ApplyModifiedPropertiesWithoutUndo();

            var light = new SerializedObject(new GameObject("Onward Light").AddComponent<OnwardLight>());
            light.FindProperty("_exit").objectReferenceValue = exit;
            light.FindProperty("_joinManager").objectReferenceValue = joinManager;
            light.FindProperty("_to").vector3Value = ground;
            light.ApplyModifiedPropertiesWithoutUndo();
            return exit;
        }

        /// <summary>A way out behind a boss's court stays shut until that boss has fallen, whichever way anybody got round the court's own gate.</summary>
        internal static void Guard(StageExit exit)
        {
            var way = new SerializedObject(exit);
            way.FindProperty("_guard").objectReferenceValue = UnityEngine.Object.FindObjectsByType<BossGround>(FindObjectsSortMode.None).Single();
            way.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Echo/Build Journey (roads and exits)")]
        public static void Build()
        {
            foreach (string stage in Stages.Skip(1))
            {
                TravelTo(stage);
            }

            string[] there = Stages.Where(InBuild).ToArray();
            for (int i = 0; i < there.Length; i++)
            {
                Connect(there[i], i + 1 < there.Length ? there[i + 1] : "");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Echo] The journey is connected.");
        }

        static bool InBuild(string stage)
        {
            return Array.Exists(EditorBuildSettings.scenes, scene => scene.enabled && scene.path == ScenePath(stage));
        }

        static string ScenePath(string stage) => $"Assets/Echo/Scenes/{stage}.unity";

        static void Connect(string stage, string next)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath(stage), OpenSceneMode.Single);
            var exit = UnityEngine.Object.FindAnyObjectByType<StageExit>(FindObjectsInactive.Include);
            if (exit == null)
            {
                if (next.Length > 0)
                {
                    Debug.LogWarning($"[Echo] {stage} has no way out.");
                }

                return;
            }

            StageTravelConfig road = AssetDatabase.LoadAssetAtPath<StageTravelConfig>($"{ConfigFolder}/{(next.Length > 0 ? next : stage)}Travel.asset");
            var serialized = new SerializedObject(exit);
            SerializedProperty to = serialized.FindProperty("_nextScene");
            SerializedProperty config = serialized.FindProperty("_config");
            if (to.stringValue == next && config.objectReferenceValue == road)
            {
                return;
            }

            to.stringValue = next;
            config.objectReferenceValue = road;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
