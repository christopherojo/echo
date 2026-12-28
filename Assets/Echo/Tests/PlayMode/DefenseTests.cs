using System.Collections;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.Training;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The M10 defense rules in the training ground: when hits stagger, and parrying.</summary>
    public class DefenseTests : SteadyInput
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerController _player;
        TrainingSpawner _spawner;

        public override void Setup()
        {
            base.Setup();

            // Batch-mode runs can lose window focus mid-test, which makes the Input System drop keyboard events.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        IEnumerator LoadTraining()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Training, LoadSceneMode.Single);
            yield return null;
            _player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];
            _spawner = Object.FindAnyObjectByType<TrainingSpawner>();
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
        public IEnumerator HitWhileIdle_HurtsButDoesNotStagger()
        {
            yield return LoadTraining();
            float before = _player.Life.Health.Current;

            _player.ReceiveHit(new IncomingHit(10f, Vector3.back, 5f));
            yield return null;

            Assert.That(_player.Life.Health.Current, Is.EqualTo(before - 10f));
            Assert.That(_player.IsStunned, Is.False);
        }

        /// <summary>While the camera shows them something they can't get out of the way.</summary>
        [UnityTest]
        public IEnumerator WhoeverIsHeldStill_IsNotStruck_UntilTheyCanMoveAgain()
        {
            yield return LoadTraining();
            float before = _player.Life.Health.Current;
            _player.InputSource.Scripted = Vector2.zero;
            _player.ReceiveHit(new IncomingHit(10f, Vector3.back, 5f));
            yield return null;
            Assert.That(_player.Life.Health.Current, Is.EqualTo(before));

            _player.InputSource.Scripted = null;
            _player.ReceiveHit(new IncomingHit(10f, Vector3.back, 5f));
            yield return null;
            Assert.That(_player.Life.Health.Current, Is.EqualTo(before - 10f));
        }

        [UnityTest]
        public IEnumerator HitMidAttack_Staggers_ThenTheNextHitMisses()
        {
            yield return LoadTraining();
            yield return Tap(_keyboard.jKey);
            Assume.That(_player.IsAttacking, Is.True);
            float before = _player.Life.Health.Current;

            _player.ReceiveHit(new IncomingHit(10f, Vector3.back, 5f));
            _player.ReceiveHit(new IncomingHit(10f, Vector3.back, 5f));
            yield return null;

            Assert.That(_player.IsStunned, Is.True);
            Assert.That(_player.Life.IsProtected, Is.True);
            Assert.That(_player.Life.Health.Current, Is.EqualTo(before - 10f), "The second hit missed.");
        }

        [UnityTest]
        public IEnumerator ParryButtons_OpenTheWindow_OnKeyboardAndController()
        {
            yield return LoadTraining();

            yield return Tap(_keyboard.lKey);
            Assert.That(_player.Parry.IsBusy, Is.True, "L parries.");
            yield return WaitUntil(() => !_player.Parry.IsBusy, 2f, "Recovered.");

            yield return new WaitForSeconds(0.1f);
            Press(_gamepad.buttonEast, queueEventOnly: true);
            yield return WaitUntil(() => _player.Parry.IsBusy, 0.3f, "B parries.");
            Release(_gamepad.buttonEast, queueEventOnly: true);
        }

        [UnityTest]
        public IEnumerator ParryingALunger_NegatesTheHit_AndStaggersIt()
        {
            yield return LoadTraining();
            Vector3 front = _player.transform.position + _player.transform.forward * 1.6f;
            Enemy lunger = _spawner.Spawn(TrainingEnemy.Lunger, front);
            float before = _player.Life.Health.Current;

            // Parry just before its lunge connects (the buttons are covered by ParryButtons_OpenTheWindow_...).
            yield return WaitUntil(() => lunger.Melee.WindupProgress >= 0.95f, 6f, "Lunger winds up.");
            Assume.That(_player.Parry.TryStart(), Is.True);
            yield return WaitUntil(() => _player.Parry.Succeeded || _player.Life.Health.Current < before, 2f, "The lunge resolved.");

            Assert.That(_player.Parry.Succeeded, Is.True, "Parried.");
            Assert.That(_player.Life.Health.Current, Is.EqualTo(before));
            Assert.That(lunger.Melee.State, Is.EqualTo(MeleeState.Stagger));
        }

        [UnityTest]
        public IEnumerator ParryingWhileFacingAway_FailsAndTakesHit()
        {
            yield return LoadTraining();
            float before = _player.Life.Health.Current;

            Assume.That(_player.Parry.TryStart(), Is.True);
            Assert.That(_player.Parry.Phase, Is.EqualTo(ParryPhase.Active));

            // Hit arrives from behind the player (travelling in the same direction the player is facing).
            _player.ReceiveHit(new IncomingHit(12f, _player.transform.forward, 4f, parryable: true));
            yield return null;

            Assert.That(_player.Parry.Succeeded, Is.False, "Parry must NOT succeed when facing away from the incoming blow.");
            Assert.That(_player.Life.Health.Current, Is.EqualTo(before - 12f).Within(0.01f), "Facing away must take the hit.");
        }

        [UnityTest]
        public IEnumerator JumpingOnMovingPlatform_RisesAndLandsCleanly_WithoutMidAirSuspension()
        {
            yield return LoadTraining();

            // Build a moving platform deck right below the player and ride it smoothly upward.
            GameObject deckObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deckObj.name = "Test Moving Platform";
            deckObj.transform.localScale = new Vector3(4f, 0.4f, 4f);
            Vector3 startDeckPos = _player.transform.position + Vector3.up * 0.5f;
            deckObj.transform.position = startDeckPos;
            Physics.SyncTransforms();

            try
            {
                // Place player cleanly on the deck top and settle grounded.
                float deckTop = startDeckPos.y + 0.2f;
                _player.PlaceAt(new Vector3(startDeckPos.x, deckTop + 0.02f, startDeckPos.z));
                yield return new WaitForSeconds(0.25f);
                Assert.That(_player.IsGrounded, Is.True, "Player must stand grounded on the moving platform.");

                const float liftSpeed = 2.6f;

                // Ride upward smoothly for 0.35 s before jumping: must remain grounded the entire time.
                for (float t = 0f; t < 0.35f; t += Time.deltaTime)
                {
                    float dt = Time.deltaTime;
                    float dy = liftSpeed * dt;
                    float oldTop = deckObj.transform.position.y + 0.2f;
                    float newTop = oldTop + dy;
                    Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                        _player, Vector3.up * dy, oldTop, newTop, carryHorizontalWhileAirborne: false, out bool settle);
                    if (carry.sqrMagnitude > 1e-10f)
                    {
                        _player.Ride(carry);
                    }

                    deckObj.transform.position += Vector3.up * dy;
                    Physics.SyncTransforms();
                    if (settle)
                    {
                        _player.SettleOnPlatform(MovingPlatformPhysics.SettleDepthFor(dy));
                    }

                    yield return null;
                }

                Assert.That(_player.IsGrounded, Is.True, "Riding an ascending platform must stay grounded.");

                // Trigger jump while the platform keeps moving upward!
                Press(_keyboard.spaceKey, queueEventOnly: true);
                float maxClearanceAboveDeck = 0f;
                bool becameAirborne = false;
                bool landedBackOnDeck = false;

                for (float t = 0f; t < 1.8f; t += Time.deltaTime)
                {
                    if (t > 0.22f)
                    {
                        Release(_keyboard.spaceKey, queueEventOnly: true);
                    }

                    float dt = Time.deltaTime;
                    float dy = liftSpeed * dt;
                    float oldTop = deckObj.transform.position.y + 0.2f;
                    float newTop = oldTop + dy;

                    Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(
                        _player, Vector3.up * dy, oldTop, newTop, carryHorizontalWhileAirborne: false, out bool settle);
                    if (carry.sqrMagnitude > 1e-10f)
                    {
                        _player.Ride(carry);
                    }

                    deckObj.transform.position += Vector3.up * dy;
                    Physics.SyncTransforms();
                    if (settle)
                    {
                        _player.SettleOnPlatform(MovingPlatformPhysics.SettleDepthFor(dy));
                    }

                    float clearance = _player.transform.position.y - newTop;
                    if (clearance > maxClearanceAboveDeck)
                    {
                        maxClearanceAboveDeck = clearance;
                    }

                    if (!_player.IsGrounded && clearance > 0.35f)
                    {
                        becameAirborne = true;
                    }

                    if (becameAirborne && _player.IsGrounded && Mathf.Abs(clearance) < 0.25f)
                    {
                        landedBackOnDeck = true;
                        break;
                    }

                    yield return null;
                }

                Release(_keyboard.spaceKey, queueEventOnly: true);
                Assert.That(becameAirborne, Is.True, "Player must lift off cleanly when jumping on a moving platform.");
                Assert.That(maxClearanceAboveDeck, Is.GreaterThan(0.75f), "Jump must achieve a full clear arc above the moving deck.");
                Assert.That(landedBackOnDeck, Is.True, "Player must land cleanly back onto the moving deck without mid-air suspension.");
            }
            finally
            {
                if (deckObj != null)
                {
                    Object.Destroy(deckObj);
                }
            }
        }

        [UnityTest]
        public IEnumerator HitDuringWhiffRecovery_Staggers()
        {
            yield return LoadTraining();
            yield return Tap(_keyboard.lKey);
            yield return WaitUntil(() => _player.Parry.Phase == ParryPhase.Recovering, 1f, "Whiffed.");

            _player.ReceiveHit(new IncomingHit(10f, Vector3.back, 5f, parryable: true));
            yield return null;

            Assert.That(_player.IsStunned, Is.True);
            Assert.That(_player.Parry.IsBusy, Is.False);
        }

        [UnityTest]
        public IEnumerator Gamepad_LeftTrigger_Rolls()
        {
            yield return LoadTraining();
            Set(_gamepad.leftStick, Vector2.up);
            yield return new WaitForSeconds(0.2f);
            yield return Tap(_gamepad.leftTrigger);
            yield return null;
            Set(_gamepad.leftStick, Vector2.zero);

            Assert.That(_player.IsRolling, Is.True);
        }

        [UnityTest]
        public IEnumerator Roll_BreaksOffHeavyRecovery_AndRemembersEarlyPress()
        {
            yield return LoadTraining();
            yield return Tap(_keyboard.kKey);
            Assume.That(_player.CurrentAttack, Is.EqualTo(AttackKind.Heavy));

            // Press roll slightly before the active hit finishes; it must wait through the hit, then roll at once.
            yield return new WaitForSeconds(0.26f);
            Assume.That(_player.IsAttacking, Is.True);
            yield return Tap(_keyboard.leftShiftKey);

            yield return WaitUntil(() => _player.IsRolling, 0.3f, "Buffered roll breaks off heavy recovery once hit lands.");
            Assert.That(_player.IsAttacking, Is.False);
        }

        [UnityTest]
        public IEnumerator Parry_BreaksOffHeavyRecovery_AndRemembersEarlyPress()
        {
            yield return LoadTraining();
            yield return Tap(_keyboard.kKey);
            Assume.That(_player.CurrentAttack, Is.EqualTo(AttackKind.Heavy));

            yield return new WaitForSeconds(0.26f);
            Assume.That(_player.IsAttacking, Is.True);
            yield return Tap(_keyboard.lKey);

            yield return WaitUntil(() => _player.Parry.Phase == ParryPhase.Active, 0.3f, "Buffered parry breaks off heavy recovery once hit lands.");
            Assert.That(_player.IsAttacking, Is.False);
        }

        [UnityTest]
        public IEnumerator Walking_ResumesSoonerAfterHeavyHit()
        {
            yield return LoadTraining();
            Vector3 start = _player.transform.position;
            yield return Tap(_keyboard.kKey);
            Assume.That(_player.CurrentAttack, Is.EqualTo(AttackKind.Heavy));

            // Hold forward throughout; movement should return well before the old 0.95 s lock.
            Press(_keyboard.wKey, queueEventOnly: true);
            yield return new WaitForSeconds(0.65f);
            Release(_keyboard.wKey, queueEventOnly: true);

            Assert.That(_player.IsAttacking, Is.False, "Walking cancelled late recovery.");
            Assert.That(_player.transform.position.z - start.z, Is.GreaterThan(1.4f), "Player already walked onward.");
        }
    }
}
