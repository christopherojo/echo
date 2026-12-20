using System.Collections;
using Echo.Arena;
using Echo.Combat;
using Echo.Enemies;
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
    /// <summary>The wave encounter and the Bulwark in the arena.</summary>
    public class WaveArenaTests : InputTestFixture
    {
        PlayerJoinManager _manager;
        WaveArena _arena;
        ArenaHud _hud;
        PlayerController _player;

        IEnumerator LoadArena()
        {
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            _arena = Object.FindAnyObjectByType<WaveArena>();
            _hud = Object.FindAnyObjectByType<ArenaHud>();
            _player = _manager.Players[0];
        }

        static void Teleport(Component target, Vector3 position)
        {
            var characterController = target.GetComponent<CharacterController>();
            characterController.enabled = false;
            target.transform.SetPositionAndRotation(position, Quaternion.identity);
            characterController.enabled = true;
        }

        static void Kill(Enemy enemy)
        {
            enemy.ReceiveHit(new HitInfo(100000f, AttackKind.Light, 0, Vector3.forward, 0f));
        }

        IEnumerator WaitForPhase(EncounterPhase phase, float maxSeconds = 10f)
        {
            float end = Time.time + maxSeconds;
            while (_arena.State.Phase != phase && Time.time < end)
            {
                yield return null;
            }

            Assert.That(_arena.State.Phase, Is.EqualTo(phase));
        }

        [UnityTest]
        public IEnumerator SteppingIntoStartCircle_StartsFirstWave()
        {
            yield return LoadArena();
            Assert.That(_hud.StatusText, Does.Contain("circle"));

            Teleport(_player, _arena.StartPad.position + Vector3.up * 0.05f);
            yield return WaitForPhase(EncounterPhase.Fighting);
            yield return null;

            Assert.That(_arena.Alive.Count, Is.EqualTo(2), "Wave 1 is two Lungers.");
            Assert.That(_hud.StatusText, Does.Contain("Wave 1/4"));
        }

        [UnityTest]
        public IEnumerator DefeatingEveryWave_ClearsTheArena()
        {
            yield return LoadArena();
            Teleport(_player, new Vector3(-12f, 0.05f, -12f));
            _arena.Begin();

            for (int wave = 0; wave < _arena.State.WaveCount; wave++)
            {
                yield return WaitForPhase(EncounterPhase.Fighting);
                yield return null;
                Assert.That(_arena.Alive.Count, Is.GreaterThan(0), $"Wave {wave + 1} spawned enemies.");
                if (_arena.State.CurrentWave.Boss)
                {
                    Assert.That(_hud.BossBarVisible, Is.True);
                }

                foreach (Enemy enemy in new System.Collections.Generic.List<Enemy>(_arena.Alive))
                {
                    Kill(enemy);
                }

                yield return null;
                yield return null;
            }

            Assert.That(_arena.State.Phase, Is.EqualTo(EncounterPhase.Cleared));
            Assert.That(_hud.BannerText, Is.EqualTo("Arena cleared!"));
        }

        [UnityTest]
        public IEnumerator PartyWipe_FailsAndRemovesEnemies()
        {
            yield return LoadArena();
            Teleport(_player, new Vector3(-12f, 0.05f, -12f));
            _arena.Begin();
            yield return WaitForPhase(EncounterPhase.Fighting);
            yield return null;

            _player.ReceiveHit(new IncomingHit(10000f, Vector3.forward, 0f));
            yield return null;
            yield return null;

            Assert.That(_arena.State.Phase, Is.EqualTo(EncounterPhase.Failed));
            Assert.That(_arena.Alive.Count, Is.EqualTo(0));
            Assert.That(_hud.BannerText, Is.EqualTo("Defeated"));
        }

        [UnityTest]
        public IEnumerator Boss_PhaseTwoSummonsTwoLungers()
        {
            yield return LoadArena();
            Teleport(_player, new Vector3(-15f, 0.05f, -15f));
            _arena.Begin(_arena.State.WaveCount - 1);
            yield return WaitForPhase(EncounterPhase.Fighting);
            yield return null;
            Enemy boss = _arena.ActiveBoss;
            Assert.That(boss, Is.Not.Null);

            boss.ReceiveHit(new HitInfo(boss.Health.Max * 0.6f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return null;
            yield return null;

            Assert.That(boss.Boss.IsPhaseTwo, Is.True);
            Assert.That(_arena.Alive.Count, Is.EqualTo(3), "Boss plus two summoned Lungers.");
        }

        [UnityTest]
        public IEnumerator Boss_SweepHitsPlayerInFront()
        {
            yield return LoadArena();
            Teleport(_player, new Vector3(-15f, 0.05f, -15f));
            _arena.Begin(_arena.State.WaveCount - 1);
            yield return WaitForPhase(EncounterPhase.Fighting);
            yield return null;
            Enemy boss = _arena.ActiveBoss;

            // The boss faces south; stand just in front of it.
            Teleport(_player, boss.transform.position + new Vector3(0f, 0.05f, -2.6f));
            yield return new WaitForSeconds(1.6f);

            var config = (BossConfig)boss.Config;
            Assert.That(_player.Life.Health.Current, Is.LessThanOrEqualTo(_player.Life.Health.Max - config.SweepDamage));
        }

        [UnityTest]
        public IEnumerator Boss_ChargingIntoAWall_StunsIt()
        {
            yield return LoadArena();
            Teleport(_player, new Vector3(-14f, 0.05f, -6f));

            // A temporary wall between the boss and a far-away player, so it charges straight into it.
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(-14f, 1.5f, 1f);
            wall.transform.localScale = new Vector3(8f, 3f, 1f);
            Enemy boss = Object.Instantiate(_arena.BossPrefab, new Vector3(-14f, 0.05f, 11f), Quaternion.Euler(0f, 180f, 0f));
            boss.Initialize(_manager.Players, alert: true);

            float end = Time.time + 3f;
            while (!boss.Boss.IsStunned && Time.time < end)
            {
                yield return null;
            }

            Assert.That(boss.Boss.IsStunned, Is.True);
            Assert.That(_player.Life.Health.Fraction, Is.EqualTo(1f), "The wall stopped it before it reached the player.");
        }
    }
}
