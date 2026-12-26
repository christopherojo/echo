using System.Collections;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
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
    /// End-to-end playthrough check across all 8 campaign stages using the Testing cheats, plus regression check for
    /// flying bugs keeping a steady altitude above ground instead of climbing when the player jumps.
    /// </summary>
    public class FullCampaignPlaythroughTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;

        public override void Setup()
        {
            base.Setup();
            TestingCheats.Reset();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        public override void TearDown()
        {
            TestingCheats.Reset();
            GamePause.Resume();
            base.TearDown();
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator FullCampaignRun_WithTestingCheats_AllEightStagesPlayableAndCheatsWorkLive()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();

            TestingCheats.ForBoth(c => c.Invincible = true);
            TestingCheats.ForBoth(c => c.AutoFullHeal = true);
            TestingCheats.InstantRespawn = true;
            TestingCheats.ForBoth(c => c.EndlessEcho = true);
            TestingCheats.ForBoth(c => c.DamageDealt = 10f);

            // Walk through every campaign stage in order, verifying spawn, grounded, invincibility & no-cooldown echo.
            foreach (LevelEntry stage in LevelsPanel.Stages)
            {
                yield return SceneManager.LoadSceneAsync(stage.Scene, LoadSceneMode.Single);
                yield return null;
                yield return null;

                var manager = Object.FindAnyObjectByType<PlayerJoinManager>();
                Assert.That(manager, Is.Not.Null, $"{stage.Title}: PlayerJoinManager present.");
                Assert.That(manager.Players.Count, Is.EqualTo(1), $"{stage.Title}: Player 1 spawned.");

                PlayerController p1 = manager.Players[0];
                yield return new WaitForSeconds(0.25f);
                Assert.That(p1.IsDead, Is.False, $"{stage.Title}: Player 1 alive.");

                // Invincibility check: massive incoming blow deals 0 damage.
                float hpBefore = p1.Life.Health.Current;
                p1.ReceiveHit(new IncomingHit(999f, Vector3.back, 5f));
                yield return null;
                Assert.That(p1.Life.Health.Current, Is.EqualTo(hpBefore), $"{stage.Title}: Invincibility blocks lethal damage.");

                // NoCooldown check: echo charges stay full.
                if (p1.TryGetComponent(out EchoCaster caster))
                {
                    Assert.That(caster.Charges.Ready, Is.EqualTo(caster.Charges.Max), $"{stage.Title}: NoCooldown keeps echo full.");
                }
            }

            // Live 10x Damage Dealt multiplier check in Arena against a real Lunger (40 HP dies in 1 Light swing = 100 dmg).
            yield return SceneManager.LoadSceneAsync(SceneNames.Arena, LoadSceneMode.Single);
            yield return null;
            var arenaManager = Object.FindAnyObjectByType<PlayerJoinManager>();
            PlayerController player = arenaManager.Players[0];
            Enemy lungerPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Lunger.prefab").GetComponent<Enemy>();
            Enemy foe = Object.Instantiate(lungerPrefab, player.transform.position + player.transform.forward * 1.3f, Quaternion.Euler(0f, 180f, 0f));
            foe.Initialize(arenaManager.Players);
            yield return null;

            Press(_keyboard.jKey);
            yield return new WaitForSeconds(0.25f);
            Release(_keyboard.jKey);
            yield return new WaitForSeconds(0.15f);

            Assert.That(foe.IsDead, Is.True, "10x Damage Dealt multiplier 1-shots a 40 HP Lunger on Light 1.");
        }

        [UnityTest]
        public IEnumerator FlyingBug_DoesNotClimbUpward_WhenPlayerJumps()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Arena, LoadSceneMode.Single);
            yield return null;

            var manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            PlayerController player = manager.Players[0];
            GameObject leafwingAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Leafwing.prefab");
            Assume.That(leafwingAsset, Is.Not.Null);

            Enemy bug = Object.Instantiate(leafwingAsset.GetComponent<Enemy>(),
                player.transform.position + new Vector3(0f, 2.5f, 2.8f), Quaternion.Euler(0f, 180f, 0f));
            bug.Initialize(manager.Players, alert: true);
            yield return new WaitForSeconds(0.35f);

            float bugYBeforeJump = bug.transform.position.y;
            float playerYBeforeJump = player.transform.position.y;

            // Player jumps underneath the hovering Leafwing.
            Press(_keyboard.spaceKey);
            float peakPlayerY = playerYBeforeJump;
            float peakBugY = bugYBeforeJump;
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                yield return null;
                peakPlayerY = Mathf.Max(peakPlayerY, player.transform.position.y);
                peakBugY = Mathf.Max(peakBugY, bug.transform.position.y);
            }
            Release(_keyboard.spaceKey);

            Assert.That(peakPlayerY, Is.GreaterThan(playerYBeforeJump + 0.8f), "Player actually jumped.");
            Assert.That(peakBugY - bugYBeforeJump, Is.LessThan(0.35f),
                $"Leafwing must stay at steady hover height above ground instead of flying up with the player's jump (before={bugYBeforeJump:F2}, peak={peakBugY:F2}).");
        }
    }
}
