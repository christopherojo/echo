using System.Collections;
using Echo.Combat;
using Echo.Echoes;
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
    /// <summary>Records and replays an echo against a training dummy.</summary>
    public class PlantedEchoTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerController _player;
        EchoCaster _caster;
        TrainingDummy _dummy;

        IEnumerator LoadFacingDummy()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;
            _player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];
            _caster = _player.GetComponent<EchoCaster>();
            _dummy = Object.FindAnyObjectByType<TrainingDummy>();
            Assert.That(_caster.Charges.Parts, Is.Zero, "Nobody begins with an echo (N223).");
            _caster.Charges.Refill();
            MovePlayer(_dummy.transform.position + new Vector3(0f, 0.05f, -1.5f));
            yield return new WaitForSeconds(0.2f);
        }

        void MovePlayer(Vector3 position)
        {
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.SetPositionAndRotation(position, Quaternion.identity);
            controller.enabled = true;
        }

        IEnumerator Tap(ButtonControl button)
        {
            Press(button, queueEventOnly: true);
            yield return null;
            Release(button, queueEventOnly: true);
            yield return null;
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float timeout, string what)
        {
            for (float t = 0f; t < timeout && !condition(); t += Time.deltaTime)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, $"Timed out: {what}");
        }

        [UnityTest]
        public IEnumerator Echo_RepeatsTheAttackFromWhereItHappened_ThenFades()
        {
            yield return LoadFacingDummy();
            Vector3 start = _player.transform.position;
            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.Phase, Is.EqualTo(EchoPhase.Armed));
            yield return Tap(_keyboard.jKey);
            Assert.That(_caster.Phase, Is.EqualTo(EchoPhase.Recording));
            Assert.That(_caster.Ghost.IsVisible, Is.True, "A faint marker shows where the echo will start.");
            yield return new WaitForSeconds(0.8f);
            Assert.That(_dummy.HitCount, Is.EqualTo(1), "The player's own hit.");

            // Walk away while the recording runs out: the echo must strike without the player there.
            Press(_keyboard.sKey, queueEventOnly: true);
            yield return WaitFor(() => _caster.Ghost.IsReplaying, 3f, "replays by itself");
            Assert.That(Vector3.Distance(_caster.Ghost.transform.position, start), Is.LessThan(0.3f));
            yield return WaitFor(() => _dummy.HitCount == 2, 2f, "the echo hits");
            Release(_keyboard.sKey, queueEventOnly: true);
            Assert.That(Vector3.Distance(_player.transform.position, _dummy.transform.position), Is.GreaterThan(2.5f));

            yield return WaitFor(() => !_caster.Ghost.IsVisible, 4f, "fades away");
            Assert.That(_dummy.HitCount, Is.EqualTo(2), "One replay only.");
        }

        [UnityTest]
        public IEnumerator Stagger_CutsTheRecordingShort_AndTheEchoStillPlays()
        {
            yield return LoadFacingDummy();
            yield return Tap(_gamepad.rightShoulder);
            yield return Tap(_keyboard.jKey);
            yield return new WaitForSeconds(0.3f);
            _player.ReceiveHit(new IncomingHit(5f, Vector3.back, 4f));
            yield return null;
            yield return null;

            Assert.That(_player.IsStunned, Is.True);
            Assert.That(_caster.Phase, Is.EqualTo(EchoPhase.Idle));
            Assert.That(_caster.Ghost.IsReplaying, Is.True);
            Assert.That(_caster.Recording.Duration, Is.LessThan(0.6f));
        }

        [UnityTest]
        public IEnumerator AnEchoCostsACharge_OnTheFirstMove_AndNoneMeansNoEcho()
        {
            yield return LoadFacingDummy();
            Assert.That(_caster.Charges.Ready, Is.EqualTo(1));
            yield return Tap(_keyboard.eKey);
            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.Charges.Ready, Is.EqualTo(1), "Cancelling before moving is free.");

            yield return Tap(_keyboard.eKey);
            yield return Tap(_keyboard.jKey);
            Assert.That(_caster.Charges.Ready, Is.Zero);
            yield return WaitFor(() => _caster.Ghost.IsReplaying, 4f, "replays");
            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.Phase, Is.EqualTo(EchoPhase.Idle), "No charge left.");
            Assert.That(_caster.Ghost.IsReplaying, Is.True, "The running echo carries on.");
            yield return WaitFor(() => !_caster.Ghost.IsVisible, 5f, "fades");
            Assert.That(_caster.Charges.Parts, Is.Zero, "Light hits and echo hits earn nothing.");
        }

        [UnityTest]
        public IEnumerator Finisher_EarnsAThird_AndAParryAWholeCharge()
        {
            yield return LoadFacingDummy();
            _caster.Charges.TrySpend();
            for (int i = 0; i < 3; i++)
            {
                yield return Tap(_keyboard.jKey);
                yield return new WaitForSeconds(0.5f);
            }

            yield return new WaitForSeconds(0.8f);
            Assert.That(_dummy.HitCount, Is.EqualTo(3));
            Assert.That(_caster.Charges.Parts, Is.EqualTo(1));

            yield return Tap(_keyboard.lKey);
            _player.ReceiveHit(new IncomingHit(5f, Vector3.back, 4f, parryable: true));
            yield return null;
            Assert.That(_caster.Charges.Parts, Is.EqualTo(4));
            Assert.That(_caster.Charges.Ready, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator PressingAgain_ReplacesTheEcho()
        {
            yield return LoadFacingDummy();
            _caster.Charges.Fill();
            yield return Tap(_keyboard.eKey);
            yield return Tap(_keyboard.jKey);
            yield return new WaitForSeconds(0.8f);
            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.Ghost.IsReplaying, Is.True, "Pressing while recording ends it early.");

            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.Ghost.IsReplaying, Is.False);
            Assert.That(_caster.Phase, Is.EqualTo(EchoPhase.Armed));
            yield return new WaitForSeconds(1f);
            Assert.That(_dummy.HitCount, Is.EqualTo(1), "The replaced echo never strikes.");
        }
    }
}
