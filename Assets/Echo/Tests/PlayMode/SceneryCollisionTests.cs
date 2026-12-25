using System.Collections;
using System.Linq;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Blender scenery is solid where it looks solid, and the way through Awakening stays open.</summary>
    public class SceneryCollisionTests : InputTestFixture
    {
        Gamepad _gamepad;
        PlayerController _player;

        IEnumerator Load()
        {
            InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return null;
            _player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];
        }

        Vector3 Position => _player.transform.position;

        static void Teleport(Component target, Vector3 position)
        {
            var characterController = target.GetComponent<CharacterController>();
            characterController.enabled = false;
            target.transform.SetPositionAndRotation(position + Vector3.up * 0.05f, Quaternion.identity);
            characterController.enabled = true;
        }

        /// <summary>Holds the stick (re-applied every frame: in very fast batch frames one change is sometimes lost).</summary>
        IEnumerator Walk(Vector2 stick, float seconds, System.Func<bool> until = null)
        {
            for (float t = 0f; t < seconds && (until == null || !until()); t += Time.deltaTime)
            {
                Set(_gamepad.leftStick, stick);
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;
        }

        /// <summary>
        /// Walks straight at a prop for two seconds from a clear spot. Sliding round it is fine; being inside it on any
        /// frame is not.
        /// </summary>
        IEnumerator RunInto(string module, Vector3 from, Vector2 direction, Vector3 prop)
        {
            Collider solid = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                .Where(c => c.name.StartsWith(module) && !c.isTrigger)
                .OrderBy(c => Vector3.Distance(c.bounds.center, prop + Vector3.up * c.bounds.extents.y)).FirstOrDefault();
            Assert.That(solid, Is.Not.Null, $"{module} has collision.");
            Assert.That(Vector3.Distance(new Vector3(solid.bounds.center.x, 0f, solid.bounds.center.z), prop), Is.LessThan(1.5f),
                $"{module} near {prop} has collision (nearest at {solid.bounds.center}).");

            Teleport(_player, from);
            yield return null;
            bool touched = false;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                Set(_gamepad.leftStick, direction);
                yield return null;
                foreach (float height in new[] { 0.3f, 0.9f })
                {
                    Vector3 point = Position + Vector3.up * height;
                    Assert.That(solid.ClosestPoint(point), Is.Not.EqualTo(point), $"{module}: the player is inside it (at {Position}).");
                    touched |= Vector3.Distance(solid.ClosestPoint(point), point) < 1.3f; // the plaza tree also has a wider hand-placed trunk
                }
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;
            Assert.That(touched, Is.True, $"{module}: the player reached it (at {Position}).");
            Assert.That(Position.y, Is.LessThan(0.3f), $"{module}: not climbed onto.");
        }

        [UnityTest]
        public IEnumerator Props_StopThePlayer_InEveryArea()
        {
            yield return Load();
            yield return RunInto("AX_Handcart", new Vector3(3.5f, 0f, 3.8f), Vector2.right, new Vector3(6.3f, 0f, 3.8f));
            yield return RunInto("AW_PearTree", new Vector3(-3f, 0f, 0.8f), Vector2.left, new Vector3(-5.48f, 0f, 0.8f));
            yield return RunInto("FB_MemoryPost", new Vector3(0.5f, 0f, 39f), Vector2.right, new Vector3(3.34f, 0f, 39f));
            yield return RunInto("FV_Counter", new Vector3(12.5f, 0f, 127f), Vector2.left, new Vector3(8.96f, 0f, 127f));
            yield return RunInto("AW_PearTree", new Vector3(16.5f, 0f, 131.4f), Vector2.right, new Vector3(20f, 0f, 131.4f));
            yield return RunInto("FV_Supper", new Vector3(19.5f, 0f, 137f), Vector2.right, new Vector3(22f, 0f, 137f));
        }

        /// <summary>Each open stretch, walked with the stick from one end to the other (the lesson seams close the rest).</summary>
        [UnityTest]
        public IEnumerator TheWayThrough_IsOpen_EveryStretch()
        {
            yield return Load();
            (string name, Vector3 from, Vector2 stick, System.Func<Vector3, bool> arrived, float seconds)[] legs =
            {
                ("Pursuit street, up to the hurdle", new Vector3(1.8f, 0f, 21f), Vector2.up, p => p.z > 27f, 4f), // it has to be jumped (PT-15)
                ("Pursuit street, behind the hurdle", new Vector3(1.8f, 0f, 29.2f), Vector2.up, p => p.z > 43f, 6f),
                ("Dodge court", new Vector3(0f, 0f, 45f), Vector2.up, p => p.z > 61f, 6f),
                ("Parry court", new Vector3(0f, 0f, 63f), Vector2.up, p => p.z > 79f, 6f),
                ("Death neck to the fork", new Vector3(0f, 0f, 81f), Vector2.up, p => p.z > 98.5f, 6f),
                ("Village road", new Vector3(3f, 0f, 101f), new Vector2(0.447f, 0.894f), p => p.z > 121f, 8f),
                ("Market street to the orchard", new Vector3(13f, 0f, 121f), Vector2.up, p => p.z > 160f, 12f),
            };

            foreach (var leg in legs)
            {
                Teleport(_player, leg.from);
                yield return null;
                yield return Walk(leg.stick, leg.seconds, () => leg.arrived(Position));
                Assert.That(leg.arrived(Position), Is.True, $"{leg.name}: blocked at {Position}.");
            }
        }
    }
}
