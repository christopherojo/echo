using System.Collections;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>The floor stays where it is and the world leans round it, together with the camera.</summary>
    public class LeaningWorldTests
    {
        GameObject _root;
        Transform _world, _far, _floor;
        Camera _camera;
        LeaningWorld _leaning;

        [SetUp]
        public void SetUp()
        {
            foreach (Camera one in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                one.gameObject.SetActive(false);
            }

            _root = new GameObject("Leaning Test");
            _world = Child("World", Vector3.zero);
            _far = Child("Horizon", new Vector3(0f, 0f, 300f));
            _far.SetParent(_world, true);
            _floor = Child("Floor", new Vector3(3f, 1f, -2f));
            _camera = Child("Eye", new Vector3(3f, 14f, -20f)).gameObject.AddComponent<Camera>();
            _camera.tag = "MainCamera";
            _camera.transform.rotation = Quaternion.Euler(36f, 0f, 0f);
            _leaning = _root.AddComponent<LeaningWorld>();
            _leaning.Set(_world, _floor);
        }

        Transform Child(string name, Vector3 at)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(_root.transform, false);
            child.position = at;
            return child;
        }

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        [UnityTest]
        public IEnumerator On_screen_the_world_stays_and_the_floor_goes_down_where_it_leans()
        {
            yield return null;
            Vector3 far = _camera.WorldToViewportPoint(_far.position), east = _camera.WorldToViewportPoint(_floor.position + Vector3.right * 10f);
            Vector3 middle = _camera.WorldToViewportPoint(_floor.position);

            _leaning.Lean = new Vector2(5f, 0f);
            for (int i = 0; i < 30; i++)
            {
                yield return null; // nobody else moves this camera: it must not turn further and further
            }

            Assert.That(Vector3.Distance(_camera.WorldToViewportPoint(_far.position), far), Is.LessThan(0.002f), "the far shore");
            Assert.That(Vector3.Distance(_camera.WorldToViewportPoint(_floor.position), middle), Is.LessThan(0.002f), "the floor's middle");
            Assert.That(_camera.WorldToViewportPoint(_floor.position + Vector3.right * 10f).y, Is.LessThan(east.y - 0.01f), "its eastern end is lower");
            Assert.That(_floor.position, Is.EqualTo(new Vector3(3f, 1f, -2f)), "and nothing on it has moved");

            _leaning.Lean = new Vector2(0f, 5f);
            yield return null;
            Assert.That((_leaning.Tilt * Vector3.forward).y, Is.LessThan(-0.08f), "north down");
            _leaning.Lean = Vector2.zero;
            yield return null;
            Assert.That(_world.position.magnitude + Quaternion.Angle(_world.rotation, Quaternion.identity), Is.LessThan(0.01f), "back where it was");
        }

        [UnityTest]
        public IEnumerator The_world_goes_past_a_floor_that_travels()
        {
            _leaning.Travelled = new Vector3(12f, 0f, 0f);
            yield return null;
            Assert.That(_far.position.x, Is.EqualTo(-12f).Within(0.001f));
            Assert.That(_floor.position.x, Is.EqualTo(3f));
        }
    }
}
