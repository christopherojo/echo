using System.Collections;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Drives the arena with virtual devices to check solo shared control, joining and leaving.</summary>
    public class CoopSessionTests : SteadyInput
    {
        const float MoveSeconds = 0.4f;
        const float MovedThreshold = 0.5f;
        const float SettleSeconds = 0.3f;

        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;

        IEnumerator LoadArena()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(_manager, Is.Not.Null);
        }

        IEnumerator HoldKey(UnityEngine.InputSystem.Controls.KeyControl key)
        {
            Press(key);
            yield return new WaitForSeconds(MoveSeconds);
            Release(key);
            yield return new WaitForSeconds(SettleSeconds);
        }

        IEnumerator HoldStick(Vector2 value)
        {
            Set(_gamepad.leftStick, value);
            yield return new WaitForSeconds(MoveSeconds);
            Set(_gamepad.leftStick, Vector2.zero);
            yield return new WaitForSeconds(SettleSeconds);
        }

        /// <summary>Joining needs Start held (a tap pauses instead).</summary>
        IEnumerator HoldStartToJoin()
        {
            Press(_gamepad.startButton);
            yield return new WaitForSecondsRealtime(1f);
            Release(_gamepad.startButton);
            yield return null;
        }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EachPlayer_StandsInARingOfTheirOwnColour()
        {
            yield return LoadArena();
            yield return HoldStartToJoin();
            Assume.That(_manager.Players.Count, Is.EqualTo(2));

            foreach (PlayerController player in _manager.Players)
            {
                Transform ring = player.transform.Find("Player Ring");
                Assert.That(ring, Is.Not.Null, $"{player.name} has no ring");
                Assert.That(Vector3.Dot(ring.forward, Vector3.down), Is.GreaterThan(0.99f), "The ring must lie flat on the ground");

                var block = new MaterialPropertyBlock();
                ring.GetComponent<LineRenderer>().GetPropertyBlock(block);
                Color shown = block.GetColor("_BaseColor");
                Assert.That(((Vector4)(shown - player.Color)).magnitude, Is.LessThan(0.01f), $"{player.name}'s ring is {shown}, not {player.Color}");
            }

            Assert.That(_manager.Players[0].Color, Is.Not.EqualTo(_manager.Players[1].Color));
        }

        [UnityTest]
        public IEnumerator Solo_KeyboardAndGamepad_BothMoveTheSamePlayer()
        {
            yield return LoadArena();
            Assert.That(_manager.Players.Count, Is.EqualTo(1));
            Transform player = _manager.Players[0].transform;

            float start = player.position.x;
            yield return HoldKey(_keyboard.dKey);
            Assert.That(player.position.x, Is.GreaterThan(start + MovedThreshold), "Keyboard did not move player 1.");

            start = player.position.x;
            yield return HoldStick(Vector2.left);
            Assert.That(player.position.x, Is.LessThan(start - MovedThreshold), "Gamepad did not move player 1.");
        }

        [UnityTest]
        public IEnumerator Join_WithGamepad_SecondPlayerIsIndependent()
        {
            yield return LoadArena();

            yield return HoldStartToJoin();

            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            Assert.That(Object.FindAnyObjectByType<CinemachineTargetGroup>().Targets.Count, Is.EqualTo(2));

            Transform playerOne = _manager.Players[0].transform;
            Transform playerTwo = _manager.Players[1].transform;

            Vector3 oneStart = playerOne.position;
            Vector3 twoStart = playerTwo.position;
            yield return HoldKey(_keyboard.wKey);
            Assert.That(playerOne.position.z, Is.GreaterThan(oneStart.z + MovedThreshold), "Keyboard should move player 1.");
            Assert.That(Vector3.Distance(playerTwo.position, twoStart), Is.LessThan(0.05f), "Keyboard must not move player 2.");

            oneStart = playerOne.position;
            twoStart = playerTwo.position;
            yield return HoldStick(Vector2.down);
            Assert.That(playerTwo.position.z, Is.LessThan(twoStart.z - MovedThreshold), "Gamepad should move player 2.");
            Assert.That(Vector3.Distance(playerOne.position, oneStart), Is.LessThan(0.05f), "Gamepad must not move player 1.");
        }

        [UnityTest]
        public IEnumerator Leave_RemovesSecondPlayer_AndGamepadControlsPlayerOneAgain()
        {
            yield return LoadArena();
            yield return HoldStartToJoin();
            Assume.That(_manager.Players.Count, Is.EqualTo(2));

            yield return Tap(_gamepad.selectButton);
            Assert.That(_manager.Players.Count, Is.EqualTo(2), "A button pressed by mistake sends nobody away.");
            Press(_gamepad.selectButton);
            yield return new WaitForSecondsRealtime(PlayerJoinManager.LeaveHold * 0.5f);
            Assert.That(_manager.LeaveShare, Is.GreaterThan(0.1f), "It can be seen coming.");
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            yield return new WaitForSecondsRealtime(PlayerJoinManager.LeaveHold * 0.5f + 0.3f);
            Release(_gamepad.selectButton);
            yield return null;

            Assert.That(_manager.Players.Count, Is.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<CinemachineTargetGroup>().Targets.Count, Is.EqualTo(1));

            Transform player = _manager.Players[0].transform;
            float start = player.position.x;
            yield return HoldStick(Vector2.right);
            Assert.That(player.position.x, Is.GreaterThan(start + MovedThreshold));
        }

        [UnityTest]
        public IEnumerator OffscreenBubble_ShowsOnlyForPlayerOutsideCameraView()
        {
            yield return LoadArena();
            yield return HoldStartToJoin();
            var indicators = Object.FindAnyObjectByType<OffscreenPlayerIndicators>();
            Assert.That(indicators, Is.Not.Null);
            Assert.That(indicators.IsShowing(0), Is.False);
            Assert.That(indicators.IsShowing(1), Is.False);

            // Stop framing player 2 and move them far outside the camera's view.
            PlayerController playerTwo = _manager.Players[1];
            Object.FindAnyObjectByType<CinemachineTargetGroup>().RemoveMember(playerTwo.transform);
            // Off the arena floor, so give them ground (otherwise they fall into the pit and come back to the spawn).
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(60f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            var characterController = playerTwo.GetComponent<CharacterController>();
            characterController.enabled = false;
            playerTwo.transform.position = new Vector3(60f, 0.05f, 0f);
            characterController.enabled = true;
            yield return new WaitForSeconds(1.5f);

            Assert.That(indicators.IsShowing(1), Is.True, "Off-screen player 2 should have a bubble.");
            Assert.That(indicators.IsShowing(0), Is.False, "On-screen player 1 should not.");
        }

        [UnityTest]
        public IEnumerator Dodge_KeyboardAndGamepad_BothRollPlayerOne()
        {
            yield return LoadArena();
            PlayerController player = _manager.Players[0];

            // Queue the press so it is handled in the normal frame update, where WasPressedThisFrame is evaluated.
            Press(_keyboard.leftShiftKey, queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.That(player.IsRolling, Is.True, "Left Shift should start a roll.");
            Release(_keyboard.leftShiftKey, queueEventOnly: true);
            yield return new WaitForSeconds(0.7f);
            Assert.That(player.IsRolling, Is.False, "The roll should have ended.");

            Vector3 start = player.transform.position;
            Press(_gamepad.leftTrigger, queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.That(player.IsRolling, Is.True, "Controller B should start a roll.");
            Release(_gamepad.leftTrigger, queueEventOnly: true);
            yield return new WaitForSeconds(0.7f);
            Assert.That(Vector3.Distance(start, player.transform.position), Is.GreaterThan(2.5f), "A roll should cover ground.");
        }

        [UnityTest]
        public IEnumerator SoloCamera_StaysAtLeastTheClosestDistanceAway()
        {
            yield return LoadArena();
            yield return new WaitForSeconds(1.5f);

            var party = UnityEditor.AssetDatabase.LoadAssetAtPath<PartyConfig>("Assets/Echo/Config/Party.asset");
            float distance = Vector3.Distance(Camera.main.transform.position, _manager.Players[0].transform.position);

            Assert.That(distance, Is.GreaterThanOrEqualTo(party.CameraClosestDistance - 1f));
        }

        [UnityTest]
        public IEnumerator Coop_PlayersFarApartInArena_BothStayOnScreen()
        {
            yield return LoadArena();
            yield return HoldStartToJoin();
            Assume.That(_manager.Players.Count, Is.EqualTo(2));

            Teleport(_manager.Players[0], new Vector3(-14f, 0.05f, -2f));
            Teleport(_manager.Players[1], new Vector3(14f, 0.05f, 2f));
            yield return new WaitForSeconds(2.5f);

            var indicators = Object.FindAnyObjectByType<OffscreenPlayerIndicators>();
            for (int i = 0; i < 2; i++)
            {
                Vector3 viewport = Camera.main.WorldToViewportPoint(_manager.Players[i].transform.position + Vector3.up);
                Assert.That(viewport.x, Is.InRange(0f, 1f), $"Player {i + 1} should be on screen horizontally.");
                Assert.That(viewport.y, Is.InRange(0f, 1f), $"Player {i + 1} should be on screen vertically.");
                Assert.That(indicators.IsShowing(i), Is.False);
            }
        }

        static void Teleport(PlayerController player, Vector3 position)
        {
            var characterController = player.GetComponent<CharacterController>();
            characterController.enabled = false;
            player.transform.position = position;
            characterController.enabled = true;
        }

        [UnityTest]
        public IEnumerator Join_WithKeyboardWhenItIsTheOnlyDevice_IsRefused()
        {
            yield return LoadArena();
            InputSystem.RemoveDevice(_gamepad);
            yield return null;

            Press(_keyboard.enterKey);
            yield return new WaitForSecondsRealtime(1.3f);
            Release(_keyboard.enterKey);
            yield return null;

            Assert.That(_manager.Players.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Coop_SoftLeashKeepsPlayersTogetherAndCameraReadable()
        {
            yield return LoadArena();
            yield return HoldStartToJoin();
            Assume.That(_manager.Players.Count, Is.EqualTo(2));

            PlayerController p1 = _manager.Players[0];
            PlayerController p2 = _manager.Players[1];
            var party = UnityEditor.AssetDatabase.LoadAssetAtPath<PartyConfig>("Assets/Echo/Config/Party.asset");

            // Give both a long flat runway so neither hits an arena wall before the soft limit.
            GameObject runway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            runway.transform.position = new Vector3(0f, 19.5f, 0f);
            runway.transform.localScale = new Vector3(120f, 1f, 10f);
            Physics.SyncTransforms();

            Teleport(p1, new Vector3(-12f, 20.05f, 0f));
            Teleport(p2, new Vector3(12f, 20.05f, 0f));
            yield return new WaitForSeconds(0.2f);

            // Walk both players outward in opposite directions past the soft limit.
            Press(_keyboard.aKey);
            Set(_gamepad.leftStick, Vector2.right);
            yield return new WaitForSeconds(1.8f);
            Release(_keyboard.aKey);
            Set(_gamepad.leftStick, Vector2.zero);
            yield return new WaitForSeconds(0.5f);

            float separation = Vector2.Distance(
                new Vector2(p1.transform.position.x, p1.transform.position.z),
                new Vector2(p2.transform.position.x, p2.transform.position.z));
            float cameraDistance = Vector3.Distance(
                Camera.main.transform.position,
                (p1.transform.position + p2.transform.position) * 0.5f);

            Object.DestroyImmediate(runway);

            Assert.That(separation, Is.LessThanOrEqualTo(party.SoftSeparationStop + 0.5f),
                "Soft leash should keep the two players from separating endlessly.");
            Assert.That(cameraDistance, Is.LessThanOrEqualTo(party.CameraFarthestDistance + 2f),
                "Camera should stay within its tightened farthest distance so both players stay readable.");
        }
    }
}
