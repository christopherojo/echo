using Echo.Combat;
using Echo.Session;
using Echo.Training;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the training ground: a walled floor with training dummies, one behind a turning shield, pillars to bait the Bulwark's charge into,
    /// and the click-to-place enemy panel (<see cref="TrainingSpawner"/>).
    /// Run with -executeMethod Echo.Editor.TrainingSceneBuilder.Build (it also rebuilds the shared prefabs).
    /// </summary>
    public static class TrainingSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Training.unity";
        internal const string ShieldConfigPath = "Assets/Echo/Config/Shield.asset";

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

            CreateShieldedDummy(joinManager, new Vector3(10f, 0f, -7f), dummyMaterial);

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

        /// <summary>A dummy behind a shield that turns to face you: something to strike from behind, or to break.</summary>
        static void CreateShieldedDummy(PlayerJoinManager joinManager, Vector3 position, Material material)
        {
            var root = new GameObject("Shielded Dummy");
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, -90f, 0f));
            TrainingDummy dummy = ArenaSceneBuilder.CreateTrainingDummy("Dummy", position, material);
            Object.DestroyImmediate(dummy.GetComponent<Collider>());
            dummy.transform.SetParent(root.transform, true);
            var body = root.AddComponent<CapsuleCollider>();
            body.radius = 0.5f;
            body.height = 1.8f;
            body.center = new Vector3(0f, 0.9f, 0f);

            Material plate = ArenaSceneBuilder.LoadOrCreateMaterial("Dummy Shield", new Color(0.2f, 0.32f, 0.6f));
            GameObject shield = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Shield", root.transform, plate);
            shield.transform.localPosition = new Vector3(0f, 0.85f, 0.6f);
            shield.transform.localScale = new Vector3(1.15f, 1.3f, 0.12f);

            var serialized = new SerializedObject(root.AddComponent<ShieldedDummy>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_dummy").objectReferenceValue = dummy;
            serialized.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<ShieldConfig>(ShieldConfigPath);
            serialized.FindProperty("_shield").objectReferenceValue = shield.transform;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
