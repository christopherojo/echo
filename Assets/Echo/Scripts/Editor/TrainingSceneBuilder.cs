using Echo.Session;
using Echo.Training;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the training ground: a walled floor with training dummies, pillars to bait the Bulwark's charge into,
    /// and the click-to-place enemy panel (<see cref="TrainingSpawner"/>).
    /// Run with -executeMethod Echo.Editor.TrainingSceneBuilder.Build (it also rebuilds the shared prefabs).
    /// </summary>
    public static class TrainingSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Training.unity";

        const float Size = 36f;
        const float WallHeight = 2f;

        public static readonly Vector3 SpawnPosition = new Vector3(0f, 0.05f, -4f);

        [MenuItem("Echo/Build Training Ground")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets();
            Material dummyMaterial = ArenaSceneBuilder.LoadOrCreateMaterial("Dummy", new Color(0.78f, 0.62f, 0.42f));

            (PlayerJoinManager joinManager, GameObject _) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);

            Transform ground = new GameObject("Training Ground").transform;
            ArenaSceneBuilder.CreateBlock(ArenaSceneBuilder.GroundName, ground, new Vector3(0f, -0.5f, 0f), new Vector3(Size, 1f, Size), assets.Ground);
            float half = Size * 0.5f;
            ArenaSceneBuilder.CreateBlock("Wall North", ground, new Vector3(0f, WallHeight * 0.5f, half), new Vector3(Size, WallHeight, 1f), assets.Obstacle);
            ArenaSceneBuilder.CreateBlock("Wall South", ground, new Vector3(0f, WallHeight * 0.5f, -half), new Vector3(Size, WallHeight, 1f), assets.Obstacle);
            ArenaSceneBuilder.CreateBlock("Wall East", ground, new Vector3(half, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, Size), assets.Obstacle);
            ArenaSceneBuilder.CreateBlock("Wall West", ground, new Vector3(-half, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, Size), assets.Obstacle);
            ArenaSceneBuilder.CreateBlock("Pillar West", ground, new Vector3(-9f, 1.5f, 8f), new Vector3(2f, 3f, 2f), assets.Obstacle);
            ArenaSceneBuilder.CreateBlock("Pillar East", ground, new Vector3(9f, 1.5f, 8f), new Vector3(2f, 3f, 2f), assets.Obstacle);

            ArenaSceneBuilder.CreateTrainingDummy("Training Dummy A", new Vector3(-4f, 0f, -10f), dummyMaterial);
            ArenaSceneBuilder.CreateTrainingDummy("Training Dummy B", new Vector3(0f, 0f, -10f), dummyMaterial);
            ArenaSceneBuilder.CreateTrainingDummy("Training Dummy C", new Vector3(4f, 0f, -10f), dummyMaterial);

            var spawnerObject = new GameObject("Training Spawner");
            GameObject marker = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Placement Marker", spawnerObject.transform, assets.StartCircle);
            marker.transform.localScale = new Vector3(1.4f, 0.02f, 1.4f);
            marker.SetActive(false);
            var spawner = spawnerObject.AddComponent<TrainingSpawner>();
            var serialized = new SerializedObject(spawner);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_lungerPrefab").objectReferenceValue = assets.LungerPrefab;
            serialized.FindProperty("_spitterPrefab").objectReferenceValue = assets.SpitterPrefab;
            serialized.FindProperty("_bossPrefab").objectReferenceValue = assets.BossPrefab;
            serialized.FindProperty("_placementMarker").objectReferenceValue = marker.transform;
            serialized.FindProperty("_party").objectReferenceValue = assets.Party;
            serialized.FindProperty("_echo").objectReferenceValue = assets.PlantedEcho;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Training ground written to {ScenePath}");
        }
    }
}
