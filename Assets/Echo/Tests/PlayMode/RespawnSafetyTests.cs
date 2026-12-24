using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Combat;
using Echo.Greenwood;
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
    /// <summary>
    /// Verifies that a returning co-op player always respawns on walkable ground (never off a cliff, behind a wall,
    /// off a narrow bridge, in the river beside a Greenwood raft, or in mid-air).
    /// </summary>
    public class RespawnSafetyTests : InputTestFixture
    {
        readonly List<GameObject> _created = new List<GameObject>();
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;
        GameSettings _savedSettings;

        public override void Setup()
        {
            base.Setup();
            _savedSettings = SettingsService.Current.Clone();
            GameSettings autoReturn = _savedSettings.Clone();
            autoReturn.AutoReturnOnDown = true;
            SettingsService.Set(autoReturn);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        public override void TearDown()
        {
            SettingsService.Set(_savedSettings);
            foreach (GameObject item in _created)
            {
                if (item != null)
                {
                    Object.DestroyImmediate(item);
                }
            }

            _created.Clear();
            base.TearDown();
        }

        IEnumerator LoadTwoPlayers(string scene)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(_manager, Is.Not.Null);

            Press(_gamepad.startButton);
            yield return new WaitForSecondsRealtime(1f);
            Release(_gamepad.startButton);
            yield return null;
            Assert.That(_manager.Players.Count, Is.EqualTo(2), "Expected two players in co-op.");
        }

        GameObject Box(string name, Vector3 center, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = center;
            box.transform.localScale = size;
            _created.Add(box);
            return box;
        }

        static void Put(PlayerController player, Vector3 at)
        {
            player.PlaceAt(at);
        }

        static IEnumerator KillAndWaitForRespawn(PlayerController player)
        {
            player.ReceiveHit(new IncomingHit(1000f, Vector3.back, 0f));
            Assume.That(player.IsDead, Is.True);
            float end = Time.time + 6f;
            while (player.IsDead && Time.time < end)
            {
                yield return null;
            }

            Assert.That(player.IsDead, Is.False, "Player should have respawned.");
            // Let gravity and CharacterController settle for a few frames.
            yield return new WaitForSeconds(0.25f);
        }

        static void AssertStandingOnGround(PlayerController player, string context)
        {
            Assert.That(player.IsDead, Is.False, $"{context}: respawned dead.");
            bool hit = Physics.Raycast(player.transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit ground, 1.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Assert.That(hit, Is.True, $"{context}: no ground beneath respawned player at {player.transform.position}.");
            Assert.That(ground.normal.y, Is.GreaterThanOrEqualTo(0.7f), $"{context}: ground not walkable.");
        }

        [UnityTest]
        public IEnumerator BesideACliffEdge_RespawnsInlandOnWalkableGround()
        {
            yield return LoadTwoPlayers(SceneNames.Arena);
            PlayerController p1 = _manager.Players[0];
            PlayerController p2 = _manager.Players[1];

            // Elevated platform high above the arena; right edge (+X) is a sheer cliff at x = 85.
            Box("CliffDeck", new Vector3(80f, 19.5f, 0f), new Vector3(10f, 1f, 10f));
            Physics.SyncTransforms();

            Put(p1, new Vector3(84.2f, 20.05f, 0f));
            yield return new WaitForSeconds(0.2f);
            Assume.That(p1.IsGrounded, Is.True);

            yield return KillAndWaitForRespawn(p2);

            AssertStandingOnGround(p2, "Beside cliff edge");
            Assert.That(p2.transform.position.x, Is.LessThan(84.8f), "Must respawn inland, not over the cliff.");
            Assert.That(p2.transform.position.y, Is.EqualTo(20f).Within(0.4f));
        }

        [UnityTest]
        public IEnumerator BesideAWall_NeverRespawnsThroughTheWall()
        {
            yield return LoadTwoPlayers(SceneNames.Arena);
            PlayerController p1 = _manager.Players[0];
            PlayerController p2 = _manager.Players[1];

            // Floor on both sides of a solid wall at x = 85.
            Box("WallFloor", new Vector3(85f, 19.5f, 0f), new Vector3(20f, 1f, 12f));
            Box("DividerWall", new Vector3(85f, 22f, 0f), new Vector3(0.6f, 4f, 12f));
            Physics.SyncTransforms();

            // Partner stands right beside the west side of the wall; +X would put p2 through the wall.
            Put(p1, new Vector3(84.1f, 20.05f, 0f));
            yield return new WaitForSeconds(0.2f);
            Assume.That(p1.IsGrounded, Is.True);

            yield return KillAndWaitForRespawn(p2);

            AssertStandingOnGround(p2, "Beside wall");
            Assert.That(p2.transform.position.x, Is.LessThan(84.7f), "Must respawn on the partner's side of the wall.");
        }

        [UnityTest]
        public IEnumerator OnANarrowBridge_RespawnsAlongTheBridge()
        {
            yield return LoadTwoPlayers(SceneNames.Arena);
            PlayerController p1 = _manager.Players[0];
            PlayerController p2 = _manager.Players[1];

            // Narrow bridge along Z: 2.2 m wide (x in [78.9, 81.1]), 16 m long, high in the air.
            Box("NarrowBridge", new Vector3(80f, 19.5f, 0f), new Vector3(2.2f, 1f, 16f));
            Physics.SyncTransforms();

            Put(p1, new Vector3(80f, 20.05f, 0f));
            yield return new WaitForSeconds(0.2f);
            Assume.That(p1.IsGrounded, Is.True);

            yield return KillAndWaitForRespawn(p2);

            AssertStandingOnGround(p2, "Narrow bridge");
            Assert.That(p2.transform.position.x, Is.InRange(79f, 81f), "Must stay on the bridge width.");
            Assert.That(p2.transform.position.y, Is.EqualTo(20f).Within(0.4f));
        }

        [UnityTest]
        public IEnumerator PartnerInTheAir_RespawnsOnLastSafeGround()
        {
            yield return LoadTwoPlayers(SceneNames.Arena);
            PlayerController p1 = _manager.Players[0];
            PlayerController p2 = _manager.Players[1];

            // Solid take-off ledge at (80, 20, 0), nothing under x > 84.
            Box("Ledge", new Vector3(80f, 19.5f, 0f), new Vector3(8f, 1f, 8f));
            Physics.SyncTransforms();

            Put(p1, new Vector3(80f, 20.05f, 0f));
            yield return new WaitForSeconds(0.25f);
            Assume.That(p1.IsGrounded, Is.True);
            Vector3 recordedSafe = p1.LastSafeGround;

            // Kill p2 and keep p1 suspended over the pit at the moment p2 respawns.
            p2.ReceiveHit(new IncomingHit(1000f, Vector3.back, 0f));
            Assume.That(p2.IsDead, Is.True);
            float end = Time.time + 6f;
            while (p2.IsDead && Time.time < end)
            {
                Put(p1, new Vector3(92f, 24f, 0f));
                yield return null;
            }

            Assert.That(p2.IsDead, Is.False);
            yield return new WaitForSeconds(0.25f);

            AssertStandingOnGround(p2, "Partner in air");
            Assert.That(Vector3.Distance(p2.transform.position, recordedSafe), Is.LessThan(2f),
                "Should respawn on the partner's last safe ground, not in mid-air.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator OnMovingRaftInGreenwood_RespawnsAshoreNotInRiver()
        {
            yield return LoadTwoPlayers(SceneNames.Greenwood);
            PlayerController p1 = _manager.Players[0];
            PlayerController p2 = _manager.Players[1];
            LogPond pond = Object.FindAnyObjectByType<LogPond>();
            Assert.That(pond, Is.Not.Null, "Greenwood needs a LogPond.");

            // Stand p1 firmly on the west bank first so their LastSafeGround is ashore.
            bool bankHit = Physics.Raycast(new Vector3(26.5f, 15f, 152f), Vector3.down, out RaycastHit bank, 15f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Assert.That(bankHit, Is.True, "Expected solid west bank in Greenwood.");
            Put(p1, bank.point + Vector3.up * 0.05f);
            yield return new WaitForSeconds(0.3f);
            Assume.That(p1.IsGrounded, Is.True);
            Assume.That(p1.IsRidingPlatform, Is.False);
            Vector3 shoreSpot = p1.LastSafeGround;

            // Kill p2, then place p1 onto a moving raft while p2 counts down to respawn.
            p2.ReceiveHit(new IncomingHit(1000f, Vector3.back, 0f));
            Assume.That(p2.IsDead, Is.True);

            Transform raft = pond.Rafts.Where(r => r.position.z > 152f && r.position.z < 164f)
                .OrderByDescending(r => r.position.z)
                .First();
            Put(p1, raft.position + Vector3.up * 0.1f);

            float end = Time.time + 6f;
            while (p2.IsDead && Time.time < end)
            {
                if (!p1.IsRidingPlatform)
                {
                    Put(p1, raft.position + Vector3.up * 0.1f);
                }

                yield return null;
            }

            Assert.That(p2.IsDead, Is.False, "Player 2 should respawn.");
            yield return new WaitForSeconds(0.35f);

            AssertStandingOnGround(p2, "Greenwood moving raft");
            Assert.That(pond.Falls(p2), Is.EqualTo(0), "Returning player must not fall into the river.");
            Assert.That(Vector3.Distance(p2.transform.position, shoreSpot), Is.LessThan(2.5f),
                "Returning player should land on the partner's last safe ground ashore.");
        }
    }
}
