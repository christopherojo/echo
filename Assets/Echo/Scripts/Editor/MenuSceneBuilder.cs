using Echo.Menus;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the title screen scene (the first build scene). The menu itself is built in code by <see cref="TitleMenu"/>.
    /// Run with -executeMethod Echo.Editor.MenuSceneBuilder.Build.
    /// </summary>
    public static class MenuSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/MainMenu.unity";

        [MenuItem("Echo/Build Main Menu Scene")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.06f, 0.07f, 0.09f);
            cameraObject.AddComponent<AudioListener>();

            new GameObject("Title Menu").AddComponent<TitleMenu>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Main menu scene written to {ScenePath}");
        }
    }
}
