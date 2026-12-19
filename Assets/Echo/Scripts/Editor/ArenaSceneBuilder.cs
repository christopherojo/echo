using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the placeholder arena scene so its contents are reviewable in code and reproducible.
    /// Usage: Unity.exe -batchmode -quit -projectPath . -executeMethod Echo.Editor.ArenaSceneBuilder.Build
    /// </summary>
    public static class ArenaSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Arena.unity";
        public const string GroundName = "Ground";

        const float ArenaSize = 30f;

        // Fixed elevated three-quarter view (see D4 in docs/DECISIONS.md). Cinemachine replaces this in M1.
        static readonly Vector3 CameraPosition = new Vector3(0f, 16f, -14f);
        static readonly Vector3 CameraEuler = new Vector3(50f, 0f, 0f);

        [MenuItem("Echo/Build Arena Scene")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLight();
            CreateCamera();
            CreateGround();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();

            Debug.Log($"[Echo] Arena scene written to {ScenePath}");
        }

        static void CreateLight()
        {
            var lightObject = new GameObject("Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 40f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.transform.SetPositionAndRotation(CameraPosition, Quaternion.Euler(CameraEuler));
        }

        static void CreateGround()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = GroundName;
            ground.transform.localScale = new Vector3(ArenaSize, 1f, ArenaSize);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.BatchingStatic | StaticEditorFlags.NavigationStatic);
        }
    }
}
