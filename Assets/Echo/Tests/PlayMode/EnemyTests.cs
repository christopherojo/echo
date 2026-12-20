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
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Enemies, player damage, death and respawn in the arena.</summary>
    public class EnemyTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;
        WaveArena _arena;
        PlayerController _player;

        IEnumerator LoadArena()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            _arena = Object.FindAnyObjectByType<WaveArena>();
            _player = _manager.Players[0];
            Assert.That(_arena.Alive.Count, Is.EqualTo(0), "Nothing spawns until the encounter starts.");
        }

        /// <summary>Spawns one enemy outside the encounter, facing south, so a test sees one enemy at a time.</summary>
        Enemy SpawnEnemy(Enemy prefab, Vector3 position)
        {
            Enemy enemy = Object.Instantiate(prefab, position, Quaternion.Euler(0f, 180f, 0f));
            enemy.Initialize(_manager.Players);
            return enemy;
        }

        static void Teleport(Component target, Vector3 position, Quaternion rotation)
        {
            var characterController = target.GetComponent<CharacterController>();
            characterController.enabled = false;
            target.transform.SetPositionAndRotation(position, rotation);
            characterController.enabled = true;
        }

        /// <summary>Joining needs Start held (a tap pauses instead).</summary>
        IEnumerator HoldStartToJoin()
        {
            Press(_gamepad.startButton);
            yield return new WaitForSecondsRealtime(1f);
            Release(_gamepad.startButton);
            yield return null;
        }

        IEnumerator Tap(ButtonControl button)
        {
            Press(button, queueEventOnly: true);
            yield return null;
            Release(button, queueEventOnly: true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Lunger_AttacksIdlePlayer()
        {
            yield return LoadArena();
            Enemy lunger = SpawnEnemy(_arena.LungerPrefab, new Vector3(-6f, 0.05f, 13f));
            Teleport(_player, lunger.transform.position + new Vector3(0f, 0.05f, -1.8f), Quaternion.identity);

            Assert.That(lunger.StrikeZone, Is.Not.Null, "The Lunger has a pink attack-zone box.");
            Assert.That(lunger.StrikeZone.activeSelf, Is.False, "Hidden until it winds up.");
            bool zoneShown = false;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                zoneShown |= lunger.StrikeZone.activeSelf;
                yield return null;
            }

            Assert.That(zoneShown, Is.True, "The box shows during the wind-up and strike.");

            var config = (MeleeEnemyConfig)lunger.Config;
            Assert.That(_player.Life.Health.Current, Is.EqualTo(_player.Life.Health.Max - config.Damage),
                "One telegraphed lunge should land once.");
        }

        [UnityTest]
        public IEnumerator Spitter_ShotHitsPlayerInRange()
        {
            yield return LoadArena();
            Enemy spitter = SpawnEnemy(_arena.SpitterPrefab, new Vector3(0f, 0.05f, 16f));
            Teleport(_player, spitter.transform.position + new Vector3(0f, 0.05f, -8f), Quaternion.identity);

            yield return new WaitForSeconds(3.5f);

            var config = (RangedEnemyConfig)spitter.Config;
            Assert.That(_player.Life.Health.Current, Is.LessThanOrEqualTo(_player.Life.Health.Max - config.ProjectileDamage));
        }

        [UnityTest]
        public IEnumerator TimedCombo_KillsLunger()
        {
            yield return LoadArena();
            Enemy lunger = SpawnEnemy(_arena.LungerPrefab, new Vector3(-6f, 0.05f, 13f));
            yield return null;
            Teleport(_player, lunger.transform.position + new Vector3(0f, 0.05f, -1.5f), Quaternion.identity);
            yield return new WaitForSeconds(0.1f);

            // Press at each chain window (not after fixed waits), so frame hitches cannot make a press early.
            ComboState combo = _player.GetComponent<PlayerCombat>().Combo;
            yield return Tap(_keyboard.jKey);
            for (int i = 0; i < 2; i++)
            {
                yield return new WaitUntil(() => combo.IsAttacking && combo.Elapsed >= combo.CurrentStep.ChainWindowOpen + 0.02f);
                yield return Tap(_keyboard.jKey);
            }

            yield return new WaitForSeconds(0.6f);

            Assert.That(lunger == null || lunger.IsDead, Is.True,
                $"Light combo (42 damage) should kill a 40 HP Lunger; {(lunger != null ? lunger.Health.Current : 0f)} left, {(lunger != null ? Vector3.Distance(lunger.transform.position, _player.transform.position) : 0f):F2} m away.");
            Assert.That(_player.Life.Health.Fraction, Is.EqualTo(1f), "Each hit staggers it, so it never lands its lunge.");

            yield return new WaitForSeconds(0.6f);
            Assert.That(lunger == null, Is.True, "A dead enemy shrinks away and is removed.");
        }

        [UnityTest]
        public IEnumerator PlayerDeath_IgnoresInput_ThenRespawnsAtSpawnPointWithFullHealth()
        {
            yield return LoadArena();
            Teleport(_player, new Vector3(4f, 0.05f, -2f), Quaternion.identity);
            yield return null;

            _player.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            Assert.That(_player.IsDead, Is.True);

            yield return Tap(_keyboard.jKey);
            Assert.That(_player.IsAttacking, Is.False, "Dead players cannot act.");

            var bars = Object.FindAnyObjectByType<PlayerHealthBars>();
            yield return null;
            Assert.That(bars.ShownFraction(0), Is.EqualTo(0f));

            yield return new WaitForSeconds(4.5f);

            Assert.That(_player.IsDead, Is.False);
            Assert.That(_player.Life.Health.Fraction, Is.EqualTo(1f));
            Assert.That(Vector3.Distance(_player.transform.position, Vector3.zero), Is.LessThan(1f), "No partner alive: spawn point.");
            Assert.That(bars.ShownFraction(0), Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator Coop_DeadPlayerRespawnsNextToLivingPartner()
        {
            yield return LoadArena();
            yield return HoldStartToJoin();
            Assume.That(_manager.Players.Count, Is.EqualTo(2));
            PlayerController partner = _manager.Players[0];
            PlayerController fallen = _manager.Players[1];
            Teleport(partner, new Vector3(-6f, 0.05f, -3f), Quaternion.identity);

            fallen.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            Assert.That(partner.IsDead, Is.False, "Only the hit player dies.");
            yield return new WaitForSeconds(4.5f);

            Assert.That(fallen.IsDead, Is.False);
            Assert.That(Vector3.Distance(fallen.transform.position, partner.transform.position), Is.LessThan(3f));
        }

        [UnityTest]
        public IEnumerator EnemyHit_InterruptsPlayerAttack()
        {
            yield return LoadArena();
            yield return Tap(_keyboard.jKey);
            Assume.That(_player.IsAttacking, Is.True);

            _player.ReceiveHit(new IncomingHit(10f, Vector3.back, 5f));
            yield return null;

            Assert.That(_player.IsAttacking, Is.False);
            Assert.That(_player.IsStunned, Is.True);
        }
    }
}
