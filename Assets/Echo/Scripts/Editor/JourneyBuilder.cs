using System;
using System.Linq;
using Echo.Menus;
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

        /// <summary>
        /// The journey in its order. A stage that isn't in the build yet is stepped over, and the last one that is there is an
        /// end: the pages, then the title screen.
        /// </summary>
        static readonly string[] Stages =
        {
            SceneNames.Awakening, SceneNames.WarFront, SceneNames.SaltPans, SceneNames.Greenwood, SceneNames.Highmarch,
            SceneNames.BuriedPass, SceneNames.Ashforge, SceneNames.Fenlight, SceneNames.LostValley, SceneNames.OldCapital,
        };

        /// <summary>The road to a stage. Without a stage of its own (a test's exit) it is the first one.</summary>
        internal static StageTravelConfig TravelTo(string scene)
        {
            return string.IsNullOrEmpty(scene) || scene == SceneNames.WarFront
                ? WarFrontSceneBuilder.TravelConfig($"{ConfigFolder}/WarFrontTravel.asset")
                : WarFrontSceneBuilder.TravelConfig($"{ConfigFolder}/{scene}Travel.asset", $"{scene}/");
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
