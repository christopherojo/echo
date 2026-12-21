using System.Collections;
using Echo.Combat;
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
    /// <summary>Attacks a training dummy in the arena with virtual devices.</summary>
    public class CombatTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerController _player;
        TrainingDummy _dummy;

        IEnumerator LoadArenaFacingDummy(float distance)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;

            _player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];
            _dummy = Object.FindAnyObjectByType<TrainingDummy>();
            Assert.That(_dummy, Is.Not.Null, "Arena needs a training dummy.");

            // Stand south of the dummy, facing it (+z).
            var characterController = _player.GetComponent<CharacterController>();
            characterController.enabled = false;
            _player.transform.SetPositionAndRotation(_dummy.transform.position + new Vector3(0f, 0.05f, -distance), Quaternion.identity);
            characterController.enabled = true;
            yield return new WaitForSeconds(0.2f);
        }

        /// <summary>Queued so it is handled in the normal frame update, where WasPressedThisFrame is evaluated.</summary>
        IEnumerator Tap(ButtonControl button)
        {
            Press(button, queueEventOnly: true);
            yield return null;
            Release(button, queueEventOnly: true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SingleAttack_HitsDummyOnce()
        {
            yield return LoadArenaFacingDummy(1.5f);

            yield return Tap(_keyboard.jKey);
            yield return new WaitForSeconds(0.8f);

            Assert.That(_dummy.HitCount, Is.EqualTo(1), "One swing should hit exactly once.");
            Assert.That(_dummy.LastStepIndex, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator GamepadX_Attacks()
        {
            yield return LoadArenaFacingDummy(1.5f);

            yield return Tap(_gamepad.buttonWest);
            yield return new WaitForSeconds(0.8f);

            Assert.That(_dummy.HitCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TimedPresses_LandFullCombo()
        {
            yield return LoadArenaFacingDummy(1.5f);

            // Each press lands just after the previous swing's chain window opens (0.42 s); earlier counts as mashing.
            yield return Tap(_keyboard.jKey);
            yield return new WaitForSeconds(0.5f);
            yield return Tap(_keyboard.jKey);
            yield return new WaitForSeconds(0.5f);
            yield return Tap(_keyboard.jKey);
            yield return new WaitForSeconds(1f);

            Assert.That(_dummy.HitCount, Is.EqualTo(3));
            Assert.That(_dummy.LastStepIndex, Is.EqualTo(2), "The last hit should be the finisher.");
        }

        [UnityTest]
        public IEnumerator Mashing_LandsOnlyOneHit()
        {
            yield return LoadArenaFacingDummy(1.5f);

            float end = Time.time + 0.45f;
            while (Time.time < end)
            {
                yield return Tap(_keyboard.jKey);
            }

            yield return new WaitForSeconds(0.6f);

            Assert.That(_dummy.HitCount, Is.EqualTo(1), "Mashing should drop the combo after the first swing.");
        }

        [UnityTest]
        public IEnumerator HeavyAttack_KeyboardK_HitsOnceAsHeavy()
        {
            yield return LoadArenaFacingDummy(1.5f);

            yield return Tap(_keyboard.kKey);
            yield return new WaitForSeconds(1.2f);

            Assert.That(_dummy.HitCount, Is.EqualTo(1));
            Assert.That(_dummy.LastKind, Is.EqualTo(AttackKind.Heavy));
        }

        [UnityTest]
        public IEnumerator HeavyAttack_GamepadY_Attacks()
        {
            yield return LoadArenaFacingDummy(1.5f);

            yield return Tap(_gamepad.buttonNorth);
            yield return new WaitForSeconds(1.2f);

            Assert.That(_dummy.LastKind, Is.EqualTo(AttackKind.Heavy));
        }

        [UnityTest]
        public IEnumerator AerialAttack_JumpThenAttack_HitsAsAerial()
        {
            yield return LoadArenaFacingDummy(1.3f);

            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return new WaitForSeconds(0.15f);
            Assume.That(_player.GetComponent<CharacterController>().isGrounded, Is.False);
            yield return Tap(_keyboard.jKey);
            yield return new WaitForSeconds(0.3f);
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return new WaitForSeconds(1f);

            Assert.That(_dummy.HitCount, Is.EqualTo(1));
            Assert.That(_dummy.LastKind, Is.EqualTo(AttackKind.Aerial));
        }

        [UnityTest]
        public IEnumerator DashSlash_RollThenAttack_HitsAsDash()
        {
            yield return LoadArenaFacingDummy(5f);

            yield return Tap(_keyboard.leftShiftKey);
            yield return new WaitForSeconds(0.05f);
            yield return Tap(_keyboard.jKey);
            yield return new WaitForSeconds(1f);

            Assert.That(_dummy.HitCount, Is.EqualTo(1));
            Assert.That(_dummy.LastKind, Is.EqualTo(AttackKind.Dash));
        }

        [UnityTest]
        public IEnumerator Attack_OutOfRange_Misses()
        {
            yield return LoadArenaFacingDummy(5f);

            yield return Tap(_keyboard.jKey);
            yield return new WaitForSeconds(0.8f);

            Assert.That(_dummy.HitCount, Is.EqualTo(0));
        }
    }
}
