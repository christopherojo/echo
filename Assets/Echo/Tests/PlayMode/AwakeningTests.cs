using System.Collections;
using System.Linq;
using Echo.Awakening;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Awakening opening: first control, the past guard, joining, leaving, falling, replay and restart.</summary>
    public class AwakeningTests : SteadyInput
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;
        AwakeningDirector _director;
        PlayerController _player;

        public override void TearDown()
        {
            Time.timeScale = 1f;
            GamePause.Resume();
            base.TearDown();
        }

        IEnumerator LoadAwakening()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            _director = Object.FindAnyObjectByType<AwakeningDirector>();
            _player = _manager.Players[0];
        }

        static void Teleport(Component target, Vector3 position)
        {
            var characterController = target.GetComponent<CharacterController>();
            characterController.enabled = false;
            target.transform.SetPositionAndRotation(position + Vector3.up * 0.05f, Quaternion.identity);
            characterController.enabled = true;
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float maxSeconds, string what)
        {
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (!condition() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, what);
        }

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
        public IEnumerator Spawn_UnderTheTree_GuideReadableAtTheSeal_OneLand_AndNobodySleeps()
        {
            yield return LoadAwakening();

            Assert.That(Vector3.Distance(_player.transform.position, new Vector3(-3f, 0f, -2f)), Is.LessThan(0.3f));
            Assert.That(_player.transform.position.y, Is.EqualTo(0f).Within(0.15f), "Standing on the plaza.");
            Assert.That(_director.Waking.IsPlaying, Is.False, "A stage that is loaded again doesn't begin with the waking.");
            Assert.That(_director.Guide.IsVisible, Is.True, "The past guard is readable from the first frame.");
            Assert.That(Vector3.Distance(_director.Guide.transform.position, new Vector3(0f, 0f, 1.5f)), Is.LessThan(0.01f));
            Assert.That(Object.FindObjectsByType<AwakeningDirector>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<AwakeningGuide>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(SceneManager.GetActiveScene().GetRootGameObjects().Count(root => root.name == "Awakening Land"), Is.EqualTo(1));
            Assert.That(SceneManager.GetActiveScene().GetRootGameObjects().Count(root => root.name == "Awakening Houses"), Is.EqualTo(1));

            // Only real players are framed.
            Assert.That(Object.FindAnyObjectByType<CinemachineTargetGroup>().Targets.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator HoldForward_MovesAtOnce_AndStartsTheGuide()
        {
            yield return LoadAwakening();
            Vector3 start = _player.transform.position;

            Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.3f);
            Release(_keyboard.wKey);

            Assert.That(_player.transform.position.z, Is.GreaterThan(start.z + 0.5f), "Immediate control.");
            Assert.That(_director.Progress.CueStarted, Is.True);
            Assert.That(_director.Progress.Mode, Is.EqualTo(GuideMode.Running));
        }

        [UnityTest]
        public IEnumerator SprintingAhead_ThroughTheArch_CompletesOnce_WithNoBarrier()
        {
            yield return LoadAwakening();
            Teleport(_player, new Vector3(0f, 0f, 3f));
            yield return null;

            Press(_keyboard.wKey);
            yield return WaitUntil(() => _player.transform.position.z > 12f, 5f, "Ran through the arch without an invisible barrier.");
            yield return WaitUntil(() => _player.transform.position.z > 17f, 3f, "Reached the landing.");
            yield return WaitUntil(() => _player.transform.position.z > 21f, 3f, "The road runs on into the street (no temporary end at Z 19).");
            Release(_keyboard.wKey);

            Assert.That(_director.IsComplete, Is.True);
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(0), "Checkpoint on the landing.");
            Assert.That(_player.Life.Health.Fraction, Is.EqualTo(0.5f).Within(0.001f), "They wake hurt (N282), and nothing in the opening hurts them more.");
        }

        [UnityTest]
        public IEnumerator OvertakingTheGuide_DissolvesItToTheArch_NotBehindTheLeader()
        {
            yield return LoadAwakening();
            // Start well ahead of the guide at the seal, then sprint on.
            Teleport(_player, new Vector3(0f, 0f, 4f));
            Press(_keyboard.wKey);
            yield return WaitUntil(() => _player.transform.position.z > 7f, 3f, "Ran up the road.");
            Release(_keyboard.wKey);

            Assert.That(_director.Progress.Mode, Is.EqualTo(GuideMode.Holding).Or.EqualTo(GuideMode.Done));
            Assert.That(_director.Guide.transform.position.z, Is.GreaterThanOrEqualTo(_player.transform.position.z - 0.5f),
                "The guide waits at the arch, never trailing the leader.");
        }

        [UnityTest]
        public IEnumerator TheyWakeHurt_WithoutADrink_AndSoonSeeTheKeys_EachTheirOwn()
        {
            yield return LoadAwakening();
            yield return HoldStartToJoin();
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            foreach (PlayerController player in _manager.Players)
            {
                Assert.That(player.Life.Health.Fraction, Is.EqualTo(0.5f).Within(0.001f));
                Assert.That(player.Flask.Charges, Is.Zero);
            }

            yield return WaitUntil(() => _director.MoveSign(0).Shown == Echo.Tutorial.SignAct.Move && _director.MoveSign(1).Shown == Echo.Tutorial.SignAct.Move, 9f, "Both see how to walk.");
            Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.5f);
            Release(_keyboard.wKey);
            Assert.That(_director.MoveSign(0).Shown, Is.Null);
            Assert.That(_director.MoveSign(1).Shown, Is.EqualTo(Echo.Tutorial.SignAct.Move), "The other one still stands there.");
        }

        [UnityTest]
        public IEnumerator StandingStill_ReplaysAndShowsTheHint_ButNeverCompletes()
        {
            yield return LoadAwakening();

            // Two missed passes take about 18 s at normal speed.
            yield return WaitUntil(() => _director.Progress.Repeats >= 2, 25f, "Two missed passes.");
            Assert.That(_director.Progress.HintVisible, Is.True);
            Assert.That(_director.MoveSign().Shown, Is.EqualTo(Echo.Tutorial.SignAct.Move));
            Assert.That(_director.IsComplete, Is.False);

            // Progress hides the hint.
            Press(_keyboard.wKey);
            Press(_keyboard.dKey);
            yield return new WaitForSeconds(0.6f);
            Release(_keyboard.wKey);
            Release(_keyboard.dKey);
            Assert.That(_director.Progress.HintVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator LateJoin_AtTheRoadEdge_LandsOnTheRoad()
        {
            yield return LoadAwakening();
            Teleport(_player, new Vector3(-2.6f, 0.6f, 14f));
            yield return null;

            yield return HoldStartToJoin();
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            PlayerController second = _manager.Players[1];
            yield return new WaitForSeconds(0.3f);

            Vector3 position = second.transform.position;
            Assert.That(position.x, Is.InRange(-3.4f, 7.6f), "On the road, not in the bushes beside it.");
            Assert.That(position.y, Is.InRange(-0.1f, 1.3f), "On the rise, not under it.");
            Assert.That(Object.FindObjectsByType<AwakeningGuide>(FindObjectsSortMode.None).Length, Is.EqualTo(1), "No duplicate guide.");
        }

        [UnityTest]
        public IEnumerator LateJoin_BesideTheGardensWall_LandsInsideTheGarden()
        {
            yield return LoadAwakening();
            Teleport(_player, new Vector3(6f, 0f, -5f));
            yield return null;

            yield return HoldStartToJoin();
            Vector3 position = _manager.Players[1].transform.position;
            Assert.That(new Vector2(position.x, position.z).magnitude, Is.LessThan(11f));
            Assert.That(position.y, Is.GreaterThan(-0.2f));
        }

        [UnityTest]
        public IEnumerator OneCrosses_PartnerLags_ThenLeaves_TheOpeningCompletes_AndSoloStillWorks()
        {
            yield return LoadAwakening();
            yield return HoldStartToJoin();
            Assume.That(_manager.Players.Count, Is.EqualTo(2));

            Teleport(_player, new Vector3(0f, 0f, 9f));
            yield return null;
            Teleport(_player, new Vector3(0f, 0f, 12f));
            yield return null;
            yield return null;
            Assert.That(_director.IsComplete, Is.False, "No early transition while the partner is behind.");
            Assert.That(_director.Progress.HasCrossed(_player.GetInstanceID()), Is.True);

            Press(_gamepad.selectButton);
            yield return new WaitForSecondsRealtime(PlayerJoinManager.LeaveHold + 0.3f);
            Release(_gamepad.selectButton);
            yield return null;
            yield return null;
            Assert.That(_manager.Players.Count, Is.EqualTo(1));
            Assert.That(_director.IsComplete, Is.True, "Re-evaluated on leave.");

            // Joining after completion never resets it.
            yield return HoldStartToJoin();
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            yield return new WaitForSeconds(0.2f);
            Assert.That(_director.IsComplete, Is.True);
        }

        [UnityTest]
        public IEnumerator Fall_BeforeCompletion_ClearsThatCrossing()
        {
            yield return LoadAwakening();
            yield return HoldStartToJoin();
            Assume.That(_manager.Players.Count, Is.EqualTo(2));

            Teleport(_player, new Vector3(0f, 0f, 9f));
            yield return new WaitForSeconds(0.4f);
            // Over the line, but never on firm ground there.
            Teleport(_player, new Vector3(0f, 5f, 12f));
            yield return null;
            Assume.That(_director.Progress.HasCrossed(_player.GetInstanceID()), Is.True);

            // Out of the world: with a partner on their feet they lie where they last stood, on this side of the line.
            Teleport(_player, new Vector3(0f, -60f, 12f));
            yield return WaitUntil(() => _player.transform.position.y > -1f, 6f, "Recovered from the fall.");
            yield return null;

            Assert.That(_player.IsDead && _player.LiesAfterFall, Is.True, "Until they are helped up.");
            Assert.That(_player.transform.position.z, Is.EqualTo(9f).Within(1f));
            Assert.That(_director.Progress.HasCrossed(_player.GetInstanceID()), Is.False);
            Assert.That(_director.IsComplete, Is.False);
        }

        [UnityTest]
        public IEnumerator Restart_StartsTheOpeningAgain_WithOneOfEverything()
        {
            yield return LoadAwakening();
            Teleport(_player, new Vector3(0f, 0f, 9f));
            yield return null;
            Teleport(_player, new Vector3(0f, 0f, 12f));
            yield return null;
            Assume.That(_director.IsComplete, Is.True);

            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            yield return null;
            var button = (UnityEngine.UI.Button)pause.Stack.Current.Find("Restart");
            button.onClick.Invoke();
            yield return null;
            Assert.That(SceneManager.GetActiveScene().isLoaded && _director != null, Is.True, "It asks first.");
            ((UnityEngine.UI.Button)pause.Stack.Current.Find(PauseMenu.BeginAgainLabel)).onClick.Invoke();
            yield return null;
            yield return null;

            var director = Object.FindAnyObjectByType<AwakeningDirector>();
            Assert.That(director, Is.Not.SameAs(_director));
            Assert.That(director.IsComplete, Is.False);
            Assert.That(director.Progress.Mode, Is.EqualTo(GuideMode.Waiting).Or.EqualTo(GuideMode.Running));
            Assert.That(Object.FindObjectsByType<AwakeningGuide>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<PlayerJoinManager>().Players.Count, Is.EqualTo(1));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator Pause_FreezesTheGuide()
        {
            yield return LoadAwakening();
            Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.2f);
            Release(_keyboard.wKey);
            Assume.That(_director.Progress.Mode, Is.EqualTo(GuideMode.Running));

            Object.FindAnyObjectByType<PauseMenu>().Open();
            float distance = _director.Progress.Distance;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(_director.Progress.Distance, Is.EqualTo(distance));
        }

        [UnityTest]
        public IEnumerator Camera_HoldsTheTreeAndArch_AtSpawn_AndFollowsUpTheRoad()
        {
            yield return LoadAwakening();
            yield return new WaitForSeconds(1f);
            Camera camera = Camera.main;

            Vector3 tree = camera.WorldToViewportPoint(new Vector3(-5.48f, 1.5f, 0.8f));
            Vector3 arch = camera.WorldToViewportPoint(new Vector3(0f, 2f, 10f));
            Vector3 player = camera.WorldToViewportPoint(_player.transform.position + Vector3.up);
            Assert.That(InView(tree), Is.True, $"Tree in view at spawn ({tree}).");
            Assert.That(InView(arch), Is.True, $"Arch in view at spawn ({arch}).");
            Assert.That(InView(player), Is.True);
            Assert.That(player.x, Is.LessThan(0.5f), "The waking guard sits low left...");
            Assert.That(player.y, Is.LessThan(0.5f));
            Assert.That(arch.y, Is.GreaterThan(0.6f), "...with the arch above the seal.");

            Teleport(_player, new Vector3(0f, 0.8f, 16f));
            yield return new WaitForSeconds(2.5f);
            Assert.That(InView(camera.WorldToViewportPoint(_player.transform.position + Vector3.up)), Is.True, "Followed up the road.");
        }

        [UnityTest]
        public IEnumerator Camera_MovesInTheSameDirectionAsThePlayer_NotOpposite()
        {
            yield return LoadAwakening();
            yield return new WaitForSeconds(0.5f);
            Camera camera = Camera.main;

            // Walk RIGHT (+X) from spawn: camera must move RIGHT (+X), never opposite!
            Vector3 playerBefore = _player.transform.position;
            Vector3 camBefore = camera.transform.position;
            Press(_keyboard.dKey);
            yield return new WaitForSeconds(0.45f);
            Release(_keyboard.dKey);
            yield return new WaitForSeconds(0.25f);
            Assert.That(_player.transform.position.x - playerBefore.x, Is.GreaterThan(1.0f), "Player walked right.");
            Assert.That(camera.transform.position.x - camBefore.x, Is.GreaterThan(0.2f), "PT-13: Camera must follow right (+X), not opposite.");

            // Walk LEFT (-X): camera must move LEFT (-X)!
            playerBefore = _player.transform.position;
            camBefore = camera.transform.position;
            Press(_keyboard.aKey);
            yield return new WaitForSeconds(0.45f);
            Release(_keyboard.aKey);
            yield return new WaitForSeconds(0.25f);
            Assert.That(_player.transform.position.x - playerBefore.x, Is.LessThan(-1.0f), "Player walked left.");
            Assert.That(camera.transform.position.x - camBefore.x, Is.LessThan(-0.2f), "PT-13: Camera must follow left (-X), not opposite.");

            // Walk FORWARD (+Z): camera must move FORWARD (+Z)!
            playerBefore = _player.transform.position;
            camBefore = camera.transform.position;
            Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.55f);
            Release(_keyboard.wKey);
            yield return new WaitForSeconds(0.25f);
            Assert.That(_player.transform.position.z - playerBefore.z, Is.GreaterThan(1.5f), "Player walked north.");
            Assert.That(camera.transform.position.z - camBefore.z, Is.GreaterThan(0.2f), "PT-13: Camera must follow north (+Z), not opposite.");
        }

        [UnityTest]
        public IEnumerator Waking_TheFogGathersIntoTheFigure_ItStandsUp_AndThenTheyWalk()
        {
            yield return LoadAwakening();
            Waking waking = _director.Waking;
            float haze = RenderSettings.fogEndDistance;
            waking.Begin();
            yield return new WaitForSeconds(1f);
            Assert.That(waking.Holding, Is.True);
            Assert.That(waking.Gathered, Is.InRange(0.01f, 0.4f), "Hardly there yet.");
            Assert.That(RenderSettings.fogEndDistance, Is.LessThan(haze), "Thick fog.");
            Assert.That(_director.Guide.IsVisible, Is.False, "The past guard waits until somebody is awake.");
            Assert.That(_player.InputSource.Scripted, Is.EqualTo((Vector2?)Vector2.zero), "Nobody walks yet.");

            yield return WaitUntil(() => !waking.Holding, 9f, "They stand.");
            yield return null;
            yield return null;
            Assert.That(waking.Gathered, Is.EqualTo(1f));
            Assert.That(_player.InputSource.Scripted, Is.Null, "In control.");
            float z = _player.transform.position.z;
            Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.4f);
            Release(_keyboard.wKey);
            Assert.That(_player.transform.position.z, Is.GreaterThan(z + 0.5f), "While the fog still lies there.");
            yield return WaitUntil(() => !waking.IsPlaying, 8f, "The fog has gone.");
            Assert.That(RenderSettings.fogEndDistance, Is.EqualTo(haze).Within(8f));
        }

        [UnityTest]
        public IEnumerator Waking_AnyButtonEndsIt_ForBothOfThem()
        {
            yield return LoadAwakening();
            yield return HoldStartToJoin();
            Assume.That(_manager.Players.Count, Is.EqualTo(2));
            Waking waking = _director.Waking;
            waking.Begin();
            yield return new WaitForSeconds(0.4f);
            Assert.That(_manager.Players.All(player => player.InputSource.Scripted != null), Is.True, "Both kneel.");

            yield return Tap(_gamepad.buttonWest);
            yield return null;
            Assert.That(_manager.Players.Any(player => player.IsAttacking), Is.False, "The press that woke them swings no sword.");
            Assert.That(waking.Holding, Is.False);
            Assert.That(waking.Gathered, Is.EqualTo(1f), "Nobody walks about half made.");
            Assert.That(_manager.Players.All(player => player.InputSource.Scripted == null), Is.True, "Both may go.");
            Assert.That(_manager.Players.SelectMany(player => player.GetComponentsInChildren<Renderer>()).Any(part => part.forceRenderingOff), Is.False);
            yield return WaitUntil(() => !waking.IsPlaying, 4f, "The fog hurries off.");
        }

        static bool InView(Vector3 viewport) => viewport.z > 0f && viewport.x > 0.02f && viewport.x < 0.98f && viewport.y > 0.02f && viewport.y < 0.98f;
    }
}
