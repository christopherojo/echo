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
    /// <summary>Verifies the lighting, shader, drift, memory-actor, overlook and visual EchoVignette pass on the early stages.</summary>
    public class EarlyZonesVfxTests : InputTestFixture
    {
        [UnityTest]
        public IEnumerator Awakening_HasToonMaterials_Atmosphere_Memories_AndVisualVignettes()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return null;

            Assert.That(Object.FindAnyObjectByType<GorgeMist>(), Is.Not.Null, "Awakening should have chasm GorgeMist.");
            Assert.That(Object.FindAnyObjectByType<LocalLampRig>(), Is.Not.Null, "Awakening should drive daytime SmallLights via LocalLampRig.");
            Assert.That(SmallLight.Everywhere.Count, Is.GreaterThanOrEqualTo(6), "Awakening should place network and village SmallLight pools.");
            Assert.That(Object.FindObjectsByType<TangleDrift>(FindObjectsSortMode.None).Length, Is.GreaterThan(0), "Awakening should animate tangled drift pieces.");
            Assert.That(Object.FindObjectsByType<MemoryEchoActor>(FindObjectsSortMode.None).Length, Is.GreaterThanOrEqualTo(4), "Awakening Plaza should include the looping memory actors.");
            Assert.That(Object.FindObjectsByType<LoopingActor>(FindObjectsSortMode.None).Length, Is.EqualTo(5), "Forgotten Village should keep its 5 looping villagers.");

            GameObject layout = GameObject.Find("Awakening Layout");
            Assert.That(layout, Is.Not.Null);
            var shaders = layout.GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials)
                .Where(m => m != null && m.shader != null)
                .Select(m => m.shader.name)
                .Distinct()
                .ToArray();
            Assert.That(shaders, Does.Contain("Echo/Toon"), "Awakening palette materials should use Echo/Toon.");
            Assert.That(shaders, Does.Contain("Echo/Memory"), "Awakening memory palette materials should use Echo/Memory.");

            Caption storyCaption = Object.FindObjectsByType<Caption>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(c => c.name == "Story Notes");
            Assert.That(storyCaption, Is.Null, "Prose Story Notes caption should be replaced by visual EchoVignettes.");

            EchoVignette[] vignettes = Object.FindObjectsByType<EchoVignette>(FindObjectsSortMode.None);
            Assert.That(vignettes.Length, Is.GreaterThanOrEqualTo(4), "Awakening should place 4 visual EchoVignettes.");

            // Move player onto the Plaza seal and verify the shattered-crown EchoVignette activates cleanly.
            var manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            var player = manager.Players[0];
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = new Vector3(0f, 0.05f, 1.5f);
            cc.enabled = true;
            yield return null;
            yield return null;

            EchoVignette plazaVignette = vignettes.FirstOrDefault(v => v.Kind == EchoVignette.VignetteKind.ShatteredCrown);
            Assert.That(plazaVignette, Is.Not.Null, "Plaza ShatteredCrown EchoVignette should exist.");
            Assert.That(plazaVignette.IsActive, Is.True, "Walking onto the Plaza seal should activate the visual EchoVignette.");
        }

        [UnityTest]
        public IEnumerator WarFront_HasGorgeMist_Overlook_AndVisualVignettes()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.WarFront, LoadSceneMode.Single);
            yield return null;

            Assert.That(Object.FindAnyObjectByType<GorgeMist>(), Is.Not.Null, "War Front should have cliff GorgeMist.");
            Assert.That(Object.FindAnyObjectByType<CameraOverlook>(), Is.Not.Null, "Saltcoast Overlook should have a CameraOverlook.");

            Caption storyCaption = Object.FindObjectsByType<Caption>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(c => c.name == "Story Notes");
            Assert.That(storyCaption, Is.Null, "Prose Story Notes caption should be replaced by visual EchoVignettes.");

            EchoVignette[] vignettes = Object.FindObjectsByType<EchoVignette>(FindObjectsSortMode.None);
            Assert.That(vignettes.Length, Is.GreaterThanOrEqualTo(2), "War Front should place 2 visual EchoVignettes.");
        }
    }
}
