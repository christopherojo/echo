using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.World;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Tiny golden hares (D63) in Awakening: spawning, fleeing, solo catch, co-op cornering and sword tap.</summary>
    public class GoldenHarePlayTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;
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
            _player = _manager.Players[0];
        }

        static void Teleport(Component target, Vector3 position)
        {
            var characterController = target.GetComponent<CharacterController>();
            characterController.enabled = false;
            target.transform.SetPositionAndRotation(position + Vector3.up * 0.05f, Quaternion.identity);
            characterController.enabled = true;
        }

        IEnumerator HoldStartToJoin()
        {
            Press(_gamepad.startButton);
            yield return new WaitForSecondsRealtime(1f);
            Release(_gamepad.startButton);
            yield return new WaitForSeconds(0.2f);
        }

        static GoldenHare FindPlazaHare()
        {
            Vector3 plazaSpot = GoldenHareStageCatalog.SpotsFor(SceneNames.Awakening)[0];
            return Object.FindObjectsByType<GoldenHare>(FindObjectsSortMode.None)
                .OrderBy(h => Vector3.Distance(h.transform.position, plazaSpot))
                .First();
        }

        [UnityTest]
        public IEnumerator Awakening_SpawnsThreeGoldenHares_WithGoldVisuals_NotInCameraTargetGroup()
        {
            yield return LoadAwakening();

            GoldenHare[] hares = Object.FindObjectsByType<GoldenHare>(FindObjectsSortMode.None);
            Assert.That(hares.Length, Is.EqualTo(3));
            Assert.That(GoldenHareTracker.TotalInStage, Is.EqualTo(3));
            Assert.That(GoldenHareTracker.TotalCaught, Is.EqualTo(0));

            CinemachineTargetGroup targetGroup = Object.FindAnyObjectByType<CinemachineTargetGroup>();
            Assert.That(targetGroup.Targets.Count, Is.EqualTo(1), "Golden hares are never added to the camera target group.");

            foreach (GoldenHare hare in hares)
            {
                Assert.That(hare.State, Is.EqualTo(GoldenHareState.Idle), $"{hare.name} starts calm away from spawn.");
                Renderer[] renderers = hare.GetComponentsInChildren<Renderer>(true);
                Assert.That(renderers.Length, Is.GreaterThan(0), $"{hare.name} has visible MillHare geometry.");
                Assert.That(renderers.Any(r => r.sharedMaterial != null && r.sharedMaterial.name.Contains("Gold")),
                    Is.True, $"{hare.name} uses a golden material.");
            }
        }

        [UnityTest]
        public IEnumerator ApproachingHare_SpooksItIntoFleeing()
        {
            yield return LoadAwakening();
            GoldenHare hare = FindPlazaHare();
            Vector3 startPos = hare.transform.position;
            Assert.That(hare.State, Is.EqualTo(GoldenHareState.Idle));

            // Place player inside SightRadius (7.5 m) but outside CatchRadius (1.15 m).
            Teleport(_player, startPos + new Vector3(-3.5f, 0f, 0f));
            yield return new WaitForSeconds(0.45f);

            Assert.That(hare.State, Is.EqualTo(GoldenHareState.Fleeing));
            Assert.That(Vector3.Distance(hare.transform.position, startPos), Is.GreaterThan(0.5f),
                $"Spooked hare runs away from the approaching player (start={startPos}, end={hare.transform.position}).");
        }

        [UnityTest]
        public IEnumerator SoloPlayer_ChasesAndCatchesHare_CreditsPlayerOne()
        {
            yield return LoadAwakening();
            GoldenHare hare = FindPlazaHare();
            Teleport(_player, hare.transform.position + new Vector3(-3.5f, 0f, 0f));
            yield return null;

            float end = Time.realtimeSinceStartup + 8f;
            while (!hare.IsCaught && Time.realtimeSinceStartup < end)
            {
                Vector3 delta = hare.transform.position - _player.transform.position;
                Vector2 stick = new Vector2(delta.x, delta.z);
                Set(_gamepad.leftStick, stick.sqrMagnitude > 1e-4f ? stick.normalized : Vector2.zero);
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;

            Assert.That(hare.IsCaught, Is.True, "Solo player can run down and catch a golden hare.");
            Assert.That(hare.CaughtByPlayerIndex, Is.EqualTo(0));
            Assert.That(GoldenHareTracker.CountFor(0), Is.EqualTo(1));
            Assert.That(GoldenHareTracker.CountFor(1), Is.EqualTo(0));
            Assert.That(GoldenHareTracker.TotalCaught, Is.EqualTo(1));
            Assert.That(GoldenHareTracker.TotalInStage, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator TwoPlayers_CornerHare_CreditsCatchingPlayer()
        {
            yield return LoadAwakening();
            yield return HoldStartToJoin();
            Assume.That(_manager.Players.Count, Is.EqualTo(2));

            PlayerController p1 = _manager.Players[0];
            PlayerController p2 = _manager.Players[1];
            GoldenHare hare = FindPlazaHare();
            Vector3 hareStart = hare.transform.position;

            // Player 1 flanks from the west (pushing the hare into the east rail); Player 2 closes in from the north
            // on the gamepad to corner it against the south-east plaza corner.
            Teleport(p1, hareStart + new Vector3(-3.4f, 0f, 0f));
            Teleport(p2, hareStart + new Vector3(0.2f, 0f, 2.0f));
            yield return null;

            float end = Time.realtimeSinceStartup + 8f;
            while (!hare.IsCaught && Time.realtimeSinceStartup < end)
            {
                Vector3 delta = hare.transform.position - p2.transform.position;
                Vector2 stick = new Vector2(delta.x, delta.z);
                Set(_gamepad.leftStick, stick.sqrMagnitude > 1e-4f ? stick.normalized : Vector2.zero);
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;

            Assert.That(hare.IsCaught, Is.True, "Two players can corner and catch a golden hare.");
            Assert.That(hare.CaughtByPlayerIndex, Is.EqualTo(1), "Player 2 caught the hare and earns the point.");
            Assert.That(GoldenHareTracker.CountFor(1), Is.EqualTo(1));
            Assert.That(GoldenHareTracker.CountFor(0), Is.EqualTo(0));
            Assert.That(GoldenHareTracker.TotalCaught, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator SwordHit_CatchesHare_AndDoesNotCountAsFoe()
        {
            yield return LoadAwakening();
            GoldenHare hare = FindPlazaHare();

            IHittable hittable = hare;
            Assert.That(hittable.IsFoe, Is.False);

            Teleport(_player, hare.transform.position + new Vector3(-2.0f, 0f, 0f));
            yield return null;

            hittable.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.right, 0.05f));
            yield return null;

            Assert.That(hare.IsCaught, Is.True);
            Assert.That(hare.CaughtByPlayerIndex, Is.EqualTo(0));
            Assert.That(GoldenHareTracker.CountFor(0), Is.EqualTo(1));
        }
    }
}
