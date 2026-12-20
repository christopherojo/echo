using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>M11's heavy variants against the training-ground dummies.</summary>
    public class AttackPolishTests : InputTestFixture
    {
        Keyboard _keyboard;
        PlayerController _player;
        TrainingDummy _dummy;

        public override void Setup()
        {
            base.Setup();

            // Batch-mode runs can lose window focus mid-test, which makes the Input System drop keyboard events.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        IEnumerator LoadFacingTheMiddleDummy(float distance)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Training, LoadSceneMode.Single);
            yield return null;
            _player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];
            _dummy = Object.FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None).OrderBy(d => Mathf.Abs(d.transform.position.x)).First();

            // Stand north of the middle dummy, facing it (south).
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.SetPositionAndRotation(_dummy.transform.position + Vector3.forward * distance + Vector3.up * 0.05f,
                Quaternion.LookRotation(Vector3.back));
            controller.enabled = true;
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator Tap(ButtonControl button)
        {
            Press(button, queueEventOnly: true);
            yield return null;
            Release(button, queueEventOnly: true);
            yield return null;
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float seconds, string what)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, what);
        }

        [UnityTest]
        public IEnumerator JumpThenHeavy_PlungesAndSmashesTheDummyOnLanding()
        {
            yield return LoadFacingTheMiddleDummy(1.8f);

            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return new WaitForSeconds(0.2f);
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Tap(_keyboard.kKey);
            Assert.That(_player.CurrentAttack, Is.EqualTo(AttackKind.AerialHeavy));

            yield return WaitUntil(() => _dummy.LastKind == AttackKind.AerialHeavy, 2f, "The smash hit the dummy.");
            Assert.That(_player.GetComponent<CharacterController>().isGrounded, Is.True, "It hit on landing.");
        }

        [UnityTest]
        public IEnumerator RollThenHeavy_LungesIntoTheDummy()
        {
            yield return LoadFacingTheMiddleDummy(5.5f);
            Vector3 start = _player.transform.position;

            Press(_keyboard.sKey, queueEventOnly: true);
            yield return Tap(_keyboard.leftShiftKey);
            yield return Tap(_keyboard.kKey);
            Release(_keyboard.sKey, queueEventOnly: true);

            yield return WaitUntil(() => _player.CurrentAttack == AttackKind.DashHeavy, 1f, "The roll turned into a lunge.");
            yield return WaitUntil(() => _dummy.LastKind == AttackKind.DashHeavy, 2f, "The lunge hit the dummy.");
            Assert.That(start.z - _player.transform.position.z, Is.GreaterThan(3f), "Covered ground: roll plus lunge.");
        }
    }
}
