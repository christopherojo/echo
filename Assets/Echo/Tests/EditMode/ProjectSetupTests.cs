using System;
using System.Linq;
using Echo.Editor;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Echo.Tests.EditMode
{
    public class ProjectSetupTests
    {
        [Test]
        public void BuildScenes_TitleLevelArenaTraining()
        {
            string[] enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();

            Assert.That(enabled, Is.EqualTo(new[] { MenuSceneBuilder.ScenePath, LevelSceneBuilder.ScenePath, ArenaSceneBuilder.ScenePath, TrainingSceneBuilder.ScenePath }));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(TrainingSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.Training));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(MenuSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.MainMenu));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(LevelSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.Level01));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(ArenaSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.Arena));
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelSceneBuilder.ScenePath), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(ArenaSceneBuilder.ScenePath), Is.Not.Null);
        }

        [TestCase(typeof(PlayerJoinManager))]
        [TestCase(typeof(Echo.CameraRig.SharedCameraRig))]
        [TestCase(typeof(Echo.UI.PlayerHealthBars))]
        [TestCase(typeof(Echo.Menus.PauseMenu))]
        [TestCase(typeof(Echo.Training.TrainingSpawner))]
        [TestCase(typeof(Echo.Combat.TrainingDummy))]
        public void TrainingScene_ComponentReferencesAreAllAssigned(Type componentType)
        {
            Scene scene = EditorSceneManager.OpenScene(TrainingSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Component[] components = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren(componentType, true))
                    .ToArray();
                Assert.That(components, Is.Not.Empty, $"Training ground has no {componentType.Name}.");
                foreach (Component component in components)
                {
                    AssertAllReferencesAssigned(component);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void MainMenuScene_HasTitleMenuAndCamera()
        {
            Scene scene = EditorSceneManager.OpenScene(MenuSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                Assert.That(roots.Any(root => root.GetComponentInChildren<Echo.Menus.TitleMenu>() != null), Is.True);
                Assert.That(roots.Any(root => root.GetComponentInChildren<Camera>() != null), Is.True);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [TestCase(typeof(PlayerJoinManager))]
        [TestCase(typeof(OffscreenPlayerIndicators))]
        [TestCase(typeof(Echo.CameraRig.SharedCameraRig))]
        [TestCase(typeof(Echo.Arena.WaveArena))]
        [TestCase(typeof(Echo.UI.ArenaHud))]
        [TestCase(typeof(Echo.UI.PlayerHealthBars))]
        [TestCase(typeof(Echo.Level.Checkpoint))]
        [TestCase(typeof(Echo.Menus.PauseMenu))]
        public void LevelScene_ComponentReferencesAreAllAssigned(Type componentType)
        {
            Scene scene = EditorSceneManager.OpenScene(LevelSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Component[] components = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren(componentType, true))
                    .ToArray();
                Assert.That(components, Is.Not.Empty, $"Level has no {componentType.Name}.");
                foreach (Component component in components)
                {
                    AssertAllReferencesAssigned(component);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [TestCase(typeof(PlayerJoinManager))]
        [TestCase(typeof(OffscreenPlayerIndicators))]
        [TestCase(typeof(Echo.Combat.TrainingDummy))]
        [TestCase(typeof(Echo.CameraRig.SharedCameraRig))]
        [TestCase(typeof(Echo.Arena.WaveArena))]
        [TestCase(typeof(Echo.UI.ArenaHud))]
        [TestCase(typeof(Echo.UI.PlayerHealthBars))]
        [TestCase(typeof(Echo.Menus.PauseMenu))]
        public void ArenaScene_ComponentReferencesAreAllAssigned(Type componentType)
        {
            Scene scene = EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Component component = scene.GetRootGameObjects()
                    .Select(root => root.GetComponentInChildren(componentType))
                    .FirstOrDefault(found => found != null);
                Assert.That(component, Is.Not.Null, $"Arena has no {componentType.Name}.");
                AssertAllReferencesAssigned(component);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void PlayerPrefab_ReferencesAreAllAssigned()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.PlayerPrefabPath);
            Assert.That(prefab, Is.Not.Null);

            AssertAllReferencesAssigned(prefab.GetComponent<Echo.Player.PlayerController>());
            AssertAllReferencesAssigned(prefab.GetComponent<Echo.Combat.PlayerCombat>());
            AssertAllReferencesAssigned(prefab.GetComponent<Echo.Echoes.EchoCaster>());
        }

        [Test]
        public void PlayerPrefab_CharacterControllerKeepsTinyMoves()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.PlayerPrefabPath);

            // A non-zero minimum drops the per-frame ground-stick move at high frame rates, so grounding flickers.
            Assert.That(prefab.GetComponent<CharacterController>().minMoveDistance, Is.EqualTo(0f));
        }

        [Test]
        public void EnemyPrefabs_HaveConfigVisualsAndHealthBar()
        {
            var lunger = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.LungerPrefabPath).GetComponent<Echo.Enemies.Enemy>();
            var spitter = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.SpitterPrefabPath).GetComponent<Echo.Enemies.Enemy>();

            Assert.That(lunger.Config, Is.InstanceOf<Echo.Enemies.MeleeEnemyConfig>());
            Assert.That(spitter.Config, Is.InstanceOf<Echo.Enemies.RangedEnemyConfig>());
            foreach (string field in new[] { "_config", "_visual", "_healthBarFill" })
            {
                Assert.That(new SerializedObject(lunger).FindProperty(field).objectReferenceValue, Is.Not.Null, $"Lunger {field}");
            }

            foreach (string field in new[] { "_config", "_visual", "_healthBarFill", "_muzzle", "_aimLine", "_projectileMaterial" })
            {
                Assert.That(new SerializedObject(spitter).FindProperty(field).objectReferenceValue, Is.Not.Null, $"Spitter {field}");
            }

            var boss = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.BossPrefabPath).GetComponent<Echo.Enemies.Enemy>();
            Assert.That(boss.Config, Is.InstanceOf<Echo.Enemies.BossConfig>());
            foreach (string field in new[] { "_config", "_visual", "_healthBarFill", "_slamMarker", "_chargeMarker" })
            {
                Assert.That(new SerializedObject(boss).FindProperty(field).objectReferenceValue, Is.Not.Null, $"Bulwark {field}");
            }
        }

        static void AssertAllReferencesAssigned(Component component)
        {
            SerializedProperty property = new SerializedObject(component).GetIterator();
            for (bool enterChildren = true; property.NextVisible(enterChildren); enterChildren = false)
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "m_Script")
                {
                    Assert.That(property.objectReferenceValue, Is.Not.Null, $"{component.GetType().Name}.{property.name} is not assigned.");
                }
            }
        }

        [Test]
        public void RenderPipeline_IsUniversal()
        {
            Assert.That(GraphicsSettings.defaultRenderPipeline, Is.InstanceOf<UniversalRenderPipelineAsset>());
        }

        [Test]
        public void ActiveInputHandling_IsInputSystemOnly()
        {
            // Legacy UnityEngine.Input must stay disabled so gameplay cannot read global device state.
            // 0 = legacy, 1 = Input System, 2 = both.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            Assert.That(settings.FindProperty("activeInputHandler").intValue, Is.EqualTo(1));
        }
    }
}
