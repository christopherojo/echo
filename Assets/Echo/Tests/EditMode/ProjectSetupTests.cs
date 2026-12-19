using System.Linq;
using Echo.Editor;
using NUnit.Framework;
using UnityEditor;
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
