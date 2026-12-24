using System.Collections;
using Echo.Arena;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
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
            Assert.That(_player.Life.Health.Current, Is.LessThanOrEqualTo(_player.Life.Health.Max - config.LaserDamage));
        }

        [UnityTest]
        public IEnumerator Spitter_StarGlintsThenFlares_AndTheLaserStopsAtAWall()
        {
            yield return LoadArena();
            Enemy spitter = SpawnEnemy(_arena.SpitterPrefab, new Vector3(0f, 0.05f, 16f));
            Teleport(_player, spitter.transform.position + new Vector3(0f, 0.05f, -8f), Quaternion.identity);
            var config = (RangedEnemyConfig)spitter.Config;
            Assert.That(spitter.Star, Is.Not.Null);
            yield return WaitFor(() => spitter.Ranged.IsTelegraphing, 3f, "aims");
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = spitter.transform.position + new Vector3(0f, 1f, -4f);
            wall.transform.localScale = new Vector3(6f, 3f, 0.4f);

            float glint = 0f, flare = 0f;
            LaserBeam beam = null;
            for (float t = 0f; t < 2f && beam == null; t += Time.deltaTime)
            {
                if (spitter.Ranged.IsTelegraphing && spitter.Star.gameObject.activeSelf)
                {
                    float size = spitter.Star.transform.localScale.x / config.StarSize;
                    bool late = config.AimTime - spitter.Ranged.AimElapsed <= config.FlareTime;
                    glint = late ? glint : Mathf.Max(glint, size);
                    flare = late ? Mathf.Max(flare, size) : flare;
                }

                yield return null;
                beam = Object.FindAnyObjectByType<LaserBeam>();
            }

            Assert.That(beam, Is.Not.Null, "It fired.");
            Assert.That(glint, Is.InRange(0.25f, 0.45f), "A small glint first, big enough to see from the wide camera.");
            Assert.That(flare, Is.GreaterThan(0.6f), "Then a large star.");
            Assert.That(beam.Length, Is.LessThan(4f), "Stopped by the wall.");
            yield return new WaitForSeconds(0.5f);
            Assert.That(beam == null, Is.True, "The beam is gone.");
            Assert.That(spitter.Star.gameObject.activeSelf, Is.False, "So is the star.");
            Assert.That(_player.Life.Health.Current, Is.EqualTo(_player.Life.Health.Max), "Cover protects.");
        }

        /// <summary>Waits for a condition, failing the test instead of hanging if it never comes.</summary>
        static IEnumerator WaitFor(System.Func<bool> condition, float timeout, string what)
        {
            for (float t = 0f; t < timeout && !condition(); t += Time.deltaTime)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, $"Timed out: {what}");
        }

        [UnityTest]
        public IEnumerator LightHit_HurtsButDoesNotStopItsAttack()
        {
            yield return LoadArena();
            Enemy lunger = SpawnEnemy(_arena.LungerPrefab, new Vector3(-6f, 0.05f, 13f));
            Teleport(_player, lunger.transform.position + new Vector3(0f, 0.05f, -1.5f), Quaternion.identity);
            yield return WaitFor(() => lunger.Melee.IsAttacking, 2f, "winds up");

            Assert.That(lunger.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f)), Is.False);
            Assert.That(lunger.Health.Current, Is.EqualTo(lunger.Health.Max - 10f));
            Assert.That(lunger.Melee.IsAttacking, Is.True);

            Assert.That(lunger.ReceiveHit(new HitInfo(10f, AttackKind.Light, 2, Vector3.forward, 0f, isFinisher: true)), Is.True, "Reports that it stopped the attack.");
            Assert.That(lunger.Melee.State, Is.EqualTo(MeleeState.Stagger), "The combo finisher stops it.");
        }

        [UnityTest]
        public IEnumerator TimedCombo_PunishingARecovery_KillsLunger()
        {
            yield return LoadArena();
            Enemy lunger = SpawnEnemy(_arena.LungerPrefab, new Vector3(-6f, 0.05f, 13f));
            Teleport(_player, lunger.transform.position + new Vector3(0f, 0.05f, -2f), Quaternion.identity);
            yield return WaitFor(() => lunger.Melee.WindupProgress > 0.5f, 2f, "winds up");

            // Get out of the way, then step in while it recovers.
            Teleport(_player, lunger.transform.position + new Vector3(5f, 0.05f, 0f), Quaternion.identity);
            yield return WaitFor(() => lunger.Melee.State == MeleeState.Recover, 2f, "misses");
            Teleport(_player, lunger.transform.position + new Vector3(0f, 0.05f, -1.5f), Quaternion.identity);
            yield return new WaitForSeconds(0.1f); // Land first, or the press is an air attack.

            // Press at each chain window (not after fixed waits), so frame hitches cannot make a press early.
            ComboState combo = _player.GetComponent<PlayerCombat>().Combo;
            yield return Tap(_keyboard.jKey);
            for (int i = 0; i < 2; i++)
            {
                yield return WaitFor(() => combo.IsAttacking && combo.Elapsed >= combo.CurrentStep.ChainWindowOpen + 0.02f, 2f, "chain window");
                yield return Tap(_keyboard.jKey);
            }

            yield return new WaitForSeconds(0.6f);

            Assert.That(lunger == null || lunger.IsDead, Is.True,
                $"Light combo (42 damage) should kill a 40 HP Lunger; {(lunger != null ? lunger.Health.Current : 0f)} left, {(lunger != null ? Vector3.Distance(lunger.transform.position, _player.transform.position) : 0f):F2} m away.");
            Assert.That(_player.Life.Health.Fraction, Is.EqualTo(1f), "A full combo fits in its recovery.");

            // With a model it plays its death animation (1.8 s in all) before it is removed.
            yield return new WaitForSeconds(1.8f);
            Assert.That(lunger == null, Is.True, "A dead enemy falls, shrinks away and is removed.");
        }

        /// <summary>Each attack must hurt a player standing in it exactly once, however long its hitbox is live.</summary>
        [UnityTest]
        public IEnumerator Lunger_EachAttackLandsOnce([Values(MeleeAttackKind.Lunge, MeleeAttackKind.Cut)] MeleeAttackKind kind)
        {
            yield return LoadArena();
            Enemy lunger = SpawnEnemy(_arena.LungerPrefab, new Vector3(-6f, 0.05f, 13f));
            float distance = kind == MeleeAttackKind.Cut ? 1.2f : 2f;
            Teleport(_player, lunger.transform.position + new Vector3(0f, 0.05f, -distance), Quaternion.identity);

            yield return WaitFor(() => lunger.Melee.IsAttacking, 2f, "attacks");
            Assert.That(lunger.Melee.Attack, Is.EqualTo(kind));
            yield return WaitFor(() => !lunger.Melee.IsAttacking, 2f, "attack ends");

            float damage = ((MeleeEnemyConfig)lunger.Config).Attack(kind).Damage;
            Assert.That(_player.Life.Health.Current, Is.EqualTo(_player.Life.Health.Max - damage));
        }

        [UnityTest]
        public IEnumerator TwoLungers_TakeTurns()
        {
            yield return LoadArena();
            var center = new Vector3(-6f, 0.05f, 13f);
            Teleport(_player, center, Quaternion.identity);
            Enemy first = SpawnEnemy(_arena.LungerPrefab, center + new Vector3(-1.8f, 0f, 0f));
            Enemy second = SpawnEnemy(_arena.LungerPrefab, center + new Vector3(1.8f, 0f, 0f));

            int attacksByFirst = 0;
            int attacksBySecond = 0;
            for (float t = 0f; t < 6f && !_player.IsDead; t += Time.deltaTime)
            {
                Assert.That(first.Melee.IsAttacking && second.Melee.IsAttacking, Is.False, "Never both at once.");
                attacksByFirst = first.Melee.AttackId;
                attacksBySecond = second.Melee.AttackId;
                yield return null;
            }

            Assert.That(attacksByFirst, Is.GreaterThan(0));
            Assert.That(attacksBySecond, Is.GreaterThan(0), "The waiting one gets its turn.");
        }

        [UnityTest]
        public IEnumerator ThreeSpitters_TwoAimAtOnce_AndAllGetATurn()
        {
            yield return LoadArena();
            var center = new Vector3(-6f, 0.05f, 8f);
            Teleport(_player, center, Quaternion.identity);
            var spitters = new Enemy[3];
            for (int i = 0; i < spitters.Length; i++)
            {
                spitters[i] = SpawnEnemy(_arena.SpitterPrefab, center + new Vector3(i * 2f - 2f, 0f, 7.5f));
            }

            int most = 0;
            var hasAimed = new bool[3];
            for (float t = 0f; t < 5f && !_player.IsDead; t += Time.deltaTime)
            {
                int aiming = 0;
                for (int i = 0; i < spitters.Length; i++)
                {
                    if (spitters[i].Ranged.IsTelegraphing)
                    {
                        aiming++;
                        hasAimed[i] = true;
                    }
                }

                most = Mathf.Max(most, aiming);
                yield return null;
            }

            Assert.That(most, Is.EqualTo(2));
            Assert.That(hasAimed, Is.All.True, "The waiting one gets its turn.");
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
            GameSettings before = SettingsService.Current.Clone();
            try
            {
                GameSettings enabled = before.Clone();
                enabled.AutoReturnOnDown = true;
                SettingsService.Set(enabled);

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
            finally
            {
                SettingsService.Set(before);
            }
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
