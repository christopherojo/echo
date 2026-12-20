using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    public class ArenaSceneTests
    {
        const string ArenaSceneName = "Arena";

        [UnityTest]
        public IEnumerator ArenaScene_LoadsWithCameraAndGround()
        {
            yield return SceneManager.LoadSceneAsync(ArenaSceneName, LoadSceneMode.Single);

            Assert.That(Camera.main, Is.Not.Null, "Arena needs a MainCamera.");

            GameObject ground = GameObject.Find("Ground");
            Assert.That(ground, Is.Not.Null, "Arena needs a Ground object.");
            Assert.That(ground.GetComponent<Collider>(), Is.Not.Null, "Ground must have a collider.");
        }

        [UnityTest]
        public IEnumerator ArenaScene_ObjectDroppedAboveGround_LandsOnIt()
        {
            yield return SceneManager.LoadSceneAsync(ArenaSceneName, LoadSceneMode.Single);

            GameObject probe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            // Clear patch of ground away from the player spawn and obstacles.
            probe.transform.position = new Vector3(3f, 3f, -8f);
            probe.AddComponent<Rigidbody>();

            yield return new WaitForSeconds(1.5f);

            Assert.That(probe.transform.position.y, Is.EqualTo(0.5f).Within(0.05f), "Physics collision with the ground is not working.");
        }
    }
}
