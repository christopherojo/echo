using System.Collections;
using System.Linq;
using Echo.CameraRig;
using Echo.Menus;
using Echo.Session;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Verifies the lighting, shader, drift, overlook and visual EchoVignette pass on the early stages.</summary>
    public class EarlyZonesVfxTests : InputTestFixture
    {
        [UnityTest]
        public IEnumerator Awakening_HasToonMaterials_AndAtmosphere()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return null;

            Assert.That(Object.FindAnyObjectByType<GorgeMist>(), Is.Not.Null, "Awakening should have chasm GorgeMist.");
            Assert.That(Object.FindAnyObjectByType<LocalLampRig>(), Is.Not.Null, "Awakening should drive daytime SmallLights via LocalLampRig.");
            Assert.That(SmallLight.Everywhere.Count, Is.GreaterThanOrEqualTo(6), "Awakening should place network and village SmallLight pools.");
            Assert.That(Object.FindObjectsByType<LoopingActor>(FindObjectsSortMode.None).Length, Is.EqualTo(5), "Forgotten Village should keep its 5 looping villagers.");

            GameObject layout = GameObject.Find("Awakening Land");
            Assert.That(layout, Is.Not.Null);
            var shaders = layout.GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials)
                .Where(m => m != null && m.shader != null)
                .Select(m => m.shader.name)
                .Distinct()
                .ToArray();
            Assert.That(shaders, Does.Contain("Echo/Toon"), "The land is painted with Echo/Toon.");
            Assert.That(shaders, Does.Contain("Echo/Water"), "The brook and the river move.");
            Assert.That(Object.FindObjectsByType<CameraOverlook>(FindObjectsSortMode.None).Length, Is.GreaterThanOrEqualTo(4), "Places from which one sees far.");

            Caption storyCaption = Object.FindObjectsByType<Caption>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(c => c.name == "Story Notes");
            Assert.That(storyCaption, Is.Null, "Prose Story Notes caption is gone.");

            Assert.That(Object.FindObjectsByType<EchoVignette>(FindObjectsSortMode.None), Is.Empty, "No scenes of echoes on the way (N009).");
        }

        [UnityTest]
        public IEnumerator WarFront_HasOverlooks_WithoutStoryNotes()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.WarFront, LoadSceneMode.Single);
            yield return null;

            Assert.That(Object.FindAnyObjectByType<CameraOverlook>(), Is.Not.Null, "Saltcoast Overlook should have a CameraOverlook.");

            Caption storyCaption = Object.FindObjectsByType<Caption>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(c => c.name == "Story Notes");
            Assert.That(storyCaption, Is.Null, "Prose Story Notes caption is gone.");
        }
    }
}
