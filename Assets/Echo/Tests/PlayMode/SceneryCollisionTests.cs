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
            yield return RunInto("Tree Trunk", new Vector3(-3f, 0f, 0.8f), Vector2.left, new Vector3(-5.48f, 0f, 0.8f));
            yield return RunInto("Solid", new Vector3(5.5f, 0f, 59f), Vector2.up, new Vector3(5.5f, 0f, 62.3f));     // a gate's post
            yield return RunInto("Solid", new Vector3(-0.4f, 0f, 75f), Vector2.up, new Vector3(-0.4f, 0f, 78.2f));   // the broken wall in the third garden
            yield return RunInto("Solid", new Vector3(14f, 0f, 129.2f), Vector2.right, new Vector3(17.6f, 0f, 129.2f)); // the baker's stall
            yield return RunInto("Solid", new Vector3(12f, 0f, 128.9f), Vector2.left, new Vector3(8.7f, 0f, 128.9f));   // the pears'
            yield return RunInto("Solid", new Vector3(13.3f, 0f, 130f), Vector2.up, new Vector3(13.3f, 0f, 133.4f));    // the well
        }

        /// <summary>Each open stretch, walked with the stick from one gate to the next (the lessons keep those shut).</summary>
        [UnityTest]
        public IEnumerator TheWayThrough_IsOpen_EveryStretch()
        {
            yield return Load();
            LessonsInTheWay.Clear();
            Object.Destroy(GameObject.Find("Stage Breakable Crates")); // a player strikes them or goes round
            yield return null;
            (string name, Vector3[] way)[] legs =
            {
                ("From the garden over the rise, up to the hurdle", new[] { new Vector3(0f, 0f, 9f), new Vector3(1.5f, 1f, 18f), new Vector3(0f, 0f, 26.6f) }), // it has to be jumped (PT-15)
                ("Behind the hurdle to the first gate", new[] { new Vector3(0f, 0f, 29.4f), new Vector3(0f, 0f, 38f), new Vector3(-8f, 0f, 42f), new Vector3(-8f, 0f, 43.4f) }),
                ("Second garden, gate to gate", new[] { new Vector3(-8f, 0f, 47f), new Vector3(-5f, 0f, 50.5f), new Vector3(9f, 0f, 60f) }),
                ("Third garden, gate to gate", new[] { new Vector3(9f, 0f, 64.5f), new Vector3(5f, 0f, 70f), new Vector3(-9f, 0f, 78f) }),
                ("The ring of the pear, to the fork", new[] { new Vector3(-9f, 0f, 82.5f), new Vector3(-3f, 0f, 86f), new Vector3(0f, 0f, 92f), new Vector3(3f, 0f, 98.5f) }),
                ("Bridge and village road", new[] { new Vector3(3f, 0f, 100.6f), new Vector3(13f, 0f, 120.6f) }),
                ("Market street to the orchard", new[] { new Vector3(13f, 0f, 121f), new Vector3(13f, 0f, 128f), new Vector3(11.2f, 0f, 132.5f), new Vector3(13f, 0f, 146f), new Vector3(13f, 0f, 150f), new Vector3(16f, 0.5f, 154f), new Vector3(14f, 0f, 160.5f) }),
            };

            foreach ((string name, Vector3[] way) in legs)
            {
                Teleport(_player, way[0]);
                yield return null;
                for (int i = 1; i < way.Length; i++)
                {
                    Vector3 place = way[i];
                    Vector2 Away() => new Vector2(place.x - Position.x, place.z - Position.z);
                    for (float t = 0f; t < 6f && Away().magnitude > 0.5f; t += Time.deltaTime)
                    {
                        Set(_gamepad.leftStick, Away().normalized);
                        yield return null;
                    }

                    Set(_gamepad.leftStick, Vector2.zero);
                    yield return null;
                    Assert.That(Away().magnitude, Is.LessThan(0.9f), $"{name}: blocked at {Position} on the way to {place}.");
                }
            }
        }
    }
}
