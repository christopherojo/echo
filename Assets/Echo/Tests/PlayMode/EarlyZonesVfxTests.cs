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
    /// <summary>Verifies the lighting, shader, drift, memory-actor, overlook and story-note pass on the early stages.</summary>
    public class EarlyZonesVfxTests : InputTestFixture
    {
        [UnityTest]
        public IEnumerator Awakening_HasToonMaterials_Atmosphere_Memories_AndStoryNotes()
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

            var notes = Object.FindAnyObjectByType<StageNotes>();
            Assert.That(notes, Is.Not.Null, "Awakening should include atmospheric StageNotes.");

            // Move player onto the Plaza seal and verify the dedicated Story Notes caption triggers.
            var manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            var player = manager.Players[0];
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = new Vector3(0f, 0.05f, 2f);
            cc.enabled = true;
            yield return null;
            yield return null;

            Caption storyCaption = Object.FindObjectsByType<Caption>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(c => c.name == "Story Notes");
            Assert.That(storyCaption, Is.Not.Null, "Dedicated Story Notes caption should exist.");
            Assert.That(storyCaption.Shown, Does.Contain("network remembers"), "Opening story beat should display near the seal.");
        }

        [UnityTest]
        public IEnumerator WarFront_HasGorgeMist_Overlook_AndStoryNotes()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.WarFront, LoadSceneMode.Single);
            yield return null;

            Assert.That(Object.FindAnyObjectByType<GorgeMist>(), Is.Not.Null, "War Front should have cliff GorgeMist.");
            Assert.That(Object.FindAnyObjectByType<CameraOverlook>(), Is.Not.Null, "Saltcoast Overlook should have a CameraOverlook.");
            Assert.That(Object.FindAnyObjectByType<StageNotes>(), Is.Not.Null, "War Front should include atmospheric StageNotes.");
        }
    }
}
