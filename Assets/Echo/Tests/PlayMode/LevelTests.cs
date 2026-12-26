using System.Collections;
using System.Linq;
using Echo.Arena;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Pits, checkpoints, one-time encounters and the boss room gate, on the old Level 01 map. It is no longer a build
    /// scene (Awakening replaced it as the campaign entry), so it is loaded by path as a test setup until these checks
    /// move to small dedicated setups.
    /// </summary>
    public class LevelTests : InputTestFixture
    {
        PlayerJoinManager _manager;
        ArenaHud _hud;
        PlayerController _player;

        IEnumerator LoadLevel()
        {
            InputSystem.AddDevice<Keyboard>();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(LevelScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            _hud = Object.FindAnyObjectByType<ArenaHud>();
            _player = _manager.Players[0];
        }

        static void Teleport(Component target, Vector3 position)
        {
            var characterController = target.GetComponent<CharacterController>();
            characterController.enabled = false;
            target.transform.SetPositionAndRotation(position + Vector3.up * 0.05f, Quaternion.identity);
            characterController.enabled = true;
        }

        static WaveArena Encounter(string name) =>
            Object.FindObjectsByType<WaveArena>(FindObjectsSortMode.None).Single(arena => arena.name == name);

        static Checkpoint CheckpointNumber(int number) => GameObject.Find($"Checkpoint {number}").GetComponent<Checkpoint>();

        static IEnumerator WaitUntil(System.Func<bool> condition, float maxSeconds, string what)
        {
            float end = Time.time + maxSeconds;
            while (!condition() && Time.time < end)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, what);
        }

        static void KillAll(WaveArena arena)
        {
            foreach (Enemy enemy in arena.Alive.ToArray())
            {
                enemy.ReceiveHit(new HitInfo(100000f, AttackKind.Light, 0, Vector3.forward, 0f));
            }
        }

        [UnityTest]
        public IEnumerator FallingIntoThePit_ReturnsToTheStartWithDamage()
        {
            yield return LoadLevel();
            float before = _player.Life.Health.Current;

            Teleport(_player, LevelSceneBuilder_PitPosition);
            yield return WaitUntil(() => _player.Life.Health.Current < before, 6f, "Fell and took damage.");
            yield return null;

            Assert.That(_player.IsDead, Is.False);
            Assert.That(Vector3.Distance(_player.transform.position, Vector3.zero), Is.LessThan(1f), "Back at the start.");
        }

        [UnityTest]
        public IEnumerator ReachingACheckpoint_MakesItTheReturnPointAfterAFall()
        {
            yield return LoadLevel();
            Checkpoint first = CheckpointNumber(1);

            Teleport(_player, first.transform.position);
            yield return WaitUntil(() => first.IsReached, 1f, "Checkpoint reached.");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(0));
            yield return new WaitForSeconds(1f); // it is safe ground once they have stood there

            // Step off the plateau's east edge into the pit.
            Teleport(_player, first.transform.position + new Vector3(12f, 0f, 0f));
            yield return WaitUntil(() => _player.transform.position.y > first.transform.position.y - 0.5f
                && Vector3.Distance(_player.transform.position, first.transform.position) < 1f, 8f, "Returned to the checkpoint.");
        }

        [UnityTest]
        public IEnumerator EarlierCheckpoint_DoesNotOverrideALaterOne()
        {
            yield return LoadLevel();
            Checkpoint second = CheckpointNumber(2);
            Checkpoint first = CheckpointNumber(1);

            Teleport(_player, second.transform.position);
            yield return WaitUntil(() => second.IsReached, 1f, "Second checkpoint reached.");
            Teleport(_player, first.transform.position);
            yield return WaitUntil(() => first.IsReached, 1f, "First checkpoint touched.");

            Assert.That(_manager.CheckpointOrder, Is.EqualTo(1), "Still at the second checkpoint.");
        }

        [UnityTest]
        public IEnumerator Ambush_StartsOnEntry_AndStaysClearedForGood()
        {
            yield return LoadLevel();
            WaveArena ambush = Encounter("Ambush");

            Teleport(_player, ambush.transform.position);
            yield return WaitUntil(() => ambush.State.Phase == EncounterPhase.Fighting, 5f, "Ambush started.");
            yield return null;
            Assert.That(ambush.Alive.Count, Is.EqualTo(2));
            Assert.That(_hud.StatusText, Does.Contain("2 left"));

            KillAll(ambush);
            yield return WaitUntil(() => ambush.State.Phase == EncounterPhase.Cleared, 2f, "Ambush cleared.");
            yield return null;
            Assert.That(_hud.BannerText, Is.EqualTo("Area cleared"));
            yield return WaitUntil(() => ambush.State.Phase == EncounterPhase.Completed, ambush.Config.ResultTime + 1f, "Completed.");

            yield return new WaitForSeconds(1f);
            Assert.That(ambush.State.Phase, Is.EqualTo(EncounterPhase.Completed), "Standing in the area again does not restart it.");
            Assert.That(ambush.Alive.Count, Is.Zero);
        }

        [UnityTest]
        public IEnumerator BossRoom_GateClosesBehindTheParty_AndOpensWhenTheBulwarkFalls()
        {
            yield return LoadLevel();
            WaveArena room = Encounter("Boss Room");
            Assert.That(room.GatesClosed, Is.False);

            Teleport(_player, room.transform.position);
            yield return WaitUntil(() => room.State.Phase == EncounterPhase.Fighting, 5f, "Boss fight started.");
            yield return null;
            Assert.That(room.GatesClosed, Is.True);
            Assert.That(room.ActiveBoss, Is.Not.Null);
            Assert.That(_hud.BossBarVisible, Is.True);

            KillAll(room);
            yield return WaitUntil(() => room.State.Phase == EncounterPhase.Cleared, 3f, "Boss defeated.");
            yield return null;
            Assert.That(room.GatesClosed, Is.False);
            Assert.That(_hud.BannerText, Is.EqualTo("Level complete!"));
        }

        // The PlayMode assembly cannot reference Echo.Editor; mirrors LevelSceneBuilder.ScenePath and PitPosition.
        const string LevelScenePath = "Assets/Echo/Scenes/Level01.unity";
        static readonly Vector3 LevelSceneBuilder_PitPosition = new Vector3(0f, 0.05f, 11.25f);
    }
}
