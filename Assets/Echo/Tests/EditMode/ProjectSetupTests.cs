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
        public void ArenaScene_IsFirstEnabledBuildScene()
        {
            EditorBuildSettingsScene first = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.enabled);

            Assert.That(first, Is.Not.Null, "No enabled scenes in build settings.");
            Assert.That(first.path, Is.EqualTo(ArenaSceneBuilder.ScenePath));
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(ArenaSceneBuilder.ScenePath), Is.Not.Null);
        }

        [TestCase(typeof(PlayerJoinManager))]
        [TestCase(typeof(OffscreenPlayerIndicators))]
        public void ArenaScene_ComponentReferencesAreAllAssigned(Type componentType)
        {
            Scene scene = EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Component component = scene.GetRootGameObjects()
                    .Select(root => root.GetComponentInChildren(componentType))
                    .FirstOrDefault(found => found != null);
                Assert.That(component, Is.Not.Null, $"Arena has no {componentType.Name}.");

                SerializedProperty property = new SerializedObject(component).GetIterator();
                for (bool enterChildren = true; property.NextVisible(enterChildren); enterChildren = false)
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "m_Script")
                    {
                        Assert.That(property.objectReferenceValue, Is.Not.Null, $"{componentType.Name}.{property.name} is not assigned.");
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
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
