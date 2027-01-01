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
    public class PlantedEchoTests : SteadyInput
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
            Assert.That(_caster.Phase, Is.EqualTo(EchoPhase.Recording), "From the press on (N354).");
            yield return Tap(_keyboard.jKey);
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
        public IEnumerator AnEchoCostsACharge_WithThePress_AndNoneMeansNoEcho()
        {
            yield return LoadFacingDummy();
            Assert.That(_caster.Charges.Ready, Is.EqualTo(1));
            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.Charges.Ready, Is.Zero);
            yield return Tap(_keyboard.jKey);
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
        public IEnumerator PressingAgain_MakesASecondOne_AndTheFirstGoesOn()
        {
            yield return LoadFacingDummy();
            _caster.Charges.Fill();
            yield return Tap(_keyboard.eKey);
            yield return Tap(_keyboard.jKey);
            yield return new WaitForSeconds(0.8f);
            yield return WaitFor(() => _caster.Phase == EchoPhase.Idle, 1f, "ends by itself soon after the blow");
            EchoGhost first = _caster.Ghost;
            Assert.That(first.IsReplaying, Is.True);

            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.Phase, Is.EqualTo(EchoPhase.Recording));
            Assert.That(_caster.Ghost, Is.Not.SameAs(first), "Several at once (N425).");
            Assert.That(first.IsVisible, Is.True);
            yield return WaitFor(() => _dummy.HitCount == 2, 1.5f, "the first one strikes all the same");
        }

        [UnityTest]
        public IEnumerator Echo_GoesAfterAFoeThatHasMoved_AndStrikesIt()
        {
            yield return LoadFacingDummy();
            foreach (TrainingDummy other in Object.FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None))
            {
                other.gameObject.SetActive(other == _dummy); // It goes for the nearest.
            }

            yield return Tap(_keyboard.eKey);
            yield return Tap(_keyboard.jKey);
            yield return WaitFor(() => _dummy.HitCount == 1, 1f, "their own blow");
            _dummy.transform.position += new Vector3(4f, 0f, 3f);
            Physics.SyncTransforms();
            yield return WaitFor(() => _caster.Ghost.IsReplaying, 2f, "replays");
            Assert.That(_caster.Ghost.IsSeeking, Is.True);
            yield return WaitFor(() => _dummy.HitCount == 2, 1.2f, "strikes it where it is now (N427)");
            Vector3 apart = _caster.Ghost.transform.position - _dummy.transform.position;
            apart.y = 0f;
            Assert.That(apart.magnitude, Is.LessThan(2.5f));
        }

        // ---- an echo that lends a hand (N419) ---------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator InTheAir_ItPushesThemOn_OnceForEachJump()
        {
            yield return LoadFacingDummy();
            _caster.Charges.Fill();
            int parts = _caster.Charges.Parts;
            MovePlayer(_dummy.transform.position + new Vector3(3f, 0.05f, -3f));
            yield return new WaitForSeconds(0.2f);
            Press(_keyboard.sKey, queueEventOnly: true);
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return new WaitForSeconds(0.25f);
            Assert.That(_player.IsGrounded, Is.False);
            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.LastHelp, Is.EqualTo(EchoHelpKind.Push));
            Assert.That(_caster.Helper.IsVisible, Is.True);
            Assert.That(_caster.Phase, Is.EqualTo(EchoPhase.Idle), "Nothing is recorded.");
            Assert.That(_caster.Charges.Parts, Is.EqualTo(parts - 1));
            float from = _player.transform.position.z;
            yield return new WaitForSeconds(0.12f);
            Assert.That((from - _player.transform.position.z) / 0.12f, Is.GreaterThan(8f), "Faster than anybody runs.");
            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.Helps, Is.EqualTo(1), "Only once.");
            Release(_keyboard.sKey, queueEventOnly: true);
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return WaitFor(() => _player.IsGrounded, 3f, "lands");
            yield return WaitFor(() => !_caster.Helper.IsVisible, 3f, "fades");
        }

        [UnityTest]
        public IEnumerator OutOfAMissedParry_ItHoldsItsBladeUp_AndCatchesTheNextBlow()
        {
            yield return LoadFacingDummy();
            yield return Tap(_keyboard.lKey);
            yield return new WaitForSeconds(0.3f);
            Assert.That(_player.Parry.Phase, Is.EqualTo(ParryPhase.Recovering));
            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.LastHelp, Is.EqualTo(EchoHelpKind.Guard));
            Assert.That(_player.Parry.IsBusy, Is.False, "They are free again.");
            Assert.That(_caster.Charges.Parts, Is.EqualTo(1));

            float health = _player.Life.Health.Current;
            bool parried = false;
            yield return new WaitForSeconds(0.3f);
            Assert.That(_caster.Helper.IsHeld, Is.True);
            _player.ReceiveHit(new IncomingHit(5f, Vector3.back, 4f, parryable: true, parried: () => parried = true));
            Assert.That(parried, Is.True);
            Assert.That(_player.Life.Health.Current, Is.EqualTo(health));
            yield return null;
            Assert.That(_caster.Helper.IsVisible, Is.False);
            Assert.That(_caster.Charges.Parts, Is.EqualTo(1), "It earns nothing by itself.");
            _player.ReceiveHit(new IncomingHit(5f, Vector3.back, 4f, parryable: true));
            Assert.That(_player.Life.Health.Current, Is.LessThan(health), "Only one.");
        }

        [UnityTest]
        public IEnumerator OutOfARoll_ItStaysBehind_AndTakesTheBlow()
        {
            yield return LoadFacingDummy();
            Press(_keyboard.sKey, queueEventOnly: true);
            yield return null;
            yield return Tap(_keyboard.leftShiftKey);
            yield return WaitFor(() => _player.IsRolling, 0.5f, "rolls");
            Vector3 at = _player.transform.position;
            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.LastHelp, Is.EqualTo(EchoHelpKind.Dodge));
            float health = _player.Life.Health.Current;
            _player.ReceiveHit(new IncomingHit(30f, Vector3.back, 4f));
            Assert.That(_player.Life.Health.Current, Is.EqualTo(health));
            Assert.That(_caster.Charges.Parts, Is.EqualTo(3), "It took a blow: that was free.");
            Release(_keyboard.sKey, queueEventOnly: true);
            yield return WaitFor(() => !_player.IsRolling, 2f, "comes to an end");
            Assert.That(Vector3.Distance(at, _player.transform.position), Is.GreaterThan(3f), "They rolled on.");
        }

        [UnityTest]
        public IEnumerator OnARaisedHeavy_ItStrikesTheBlade_AndTheBlowIsFull()
        {
            yield return LoadFacingDummy();
            Press(_keyboard.kKey, queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.That(_player.CurrentAttack, Is.EqualTo(AttackKind.Heavy));
            yield return Tap(_keyboard.eKey);
            Assert.That(_caster.LastHelp, Is.EqualTo(EchoHelpKind.Strike));
            Release(_keyboard.kKey, queueEventOnly: true);
            yield return WaitFor(() => _dummy.HitCount == 1, 1f, "strikes soon");
            Assert.That(_player.GetComponent<PlayerCombat>().Combo.ChargeLevel, Is.EqualTo(2));
        }
    }
}
