using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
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
    /// <summary>Issue 4: GuardPost enemies arrive visibly when the party comes near, leave when a boss fight begins, and shatter into pieces on defeat.</summary>
    public class EnemyLifecycleTests : InputTestFixture
    {
        Keyboard _keyboard;
        PlayerJoinManager _manager;

        public override void Setup()
        {
            base.Setup();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        IEnumerator LoadScene(string scene)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(_manager, Is.Not.Null);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator DistantGuardPost_WaitsHidden_ThenArrivesWhenPartyApproaches_AndLeavesOnBossStart()
        {
            yield return LoadScene(SceneNames.Highmarch);
            yield return new WaitForSeconds(0.2f);

            PlayerController player = _manager.Players[0];
            GuardPost[] posts = Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None);

            // Pick a non-on-call post far from the landing (> 30 m).
            GuardPost farPost = posts.FirstOrDefault(p => p.Alive.Count > 0 && !p.Arrived
                && Vector3.Distance(player.transform.position, p.Alive[0].transform.position) > 30f);
            Assert.That(farPost, Is.Not.Null, "Expected at least one distant GuardPost waiting pending arrival.");
            Assert.That(farPost.Alive.All(e => e.IsPendingArrival), Is.True, "Distant guards should start pending arrival.");

            // Pick another distant post to verify boss fight dismissal clears all remaining road guards.
            GuardPost otherPost = posts.FirstOrDefault(p => p != farPost && p.Alive.Count > 0);
            Assert.That(otherPost, Is.Not.Null);

            // Walk/move within arrival range (15 m away, not right beside them).
            Vector3 target = farPost.Alive[0].transform.position;
            Vector3 approach = target + (player.transform.position - target).normalized * 15f;
            if (Physics.Raycast(approach + Vector3.up * 8f, Vector3.down, out RaycastHit hit, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                approach = hit.point + Vector3.up * 0.05f;
            }

            player.PlaceAt(approach);
            float end = Time.time + 2f;
            while (!farPost.Arrived && Time.time < end)
            {
                yield return null;
            }

            Assert.That(farPost.Arrived, Is.True, "GuardPost should trigger arrival as the party approaches.");
            yield return new WaitForSeconds(0.85f);
            Assert.That(farPost.Alive.Any(e => e != null && e.HasArrived), Is.True, "Guards should finish arriving within ~0.7 s.");

            // Starting a boss fight must dismiss leftover road guards without marking the post cleared.
            BossGround.NotifyFightStarted();
            yield return null;

            Assert.That(farPost.Alive.Count, Is.EqualTo(0), "Arrived road guards leave when a boss fight starts.");
            Assert.That(farPost.Cleared, Is.False, "Boss dismissal must not permanently mark the post cleared.");
            Assert.That(otherPost.Alive.Count, Is.EqualTo(0), "All leftover road guards leave when a boss fight starts.");
        }

        [UnityTest]
        public IEnumerator DefeatedEnemy_ShattersIntoPiecesBeforeRemoval()
        {
            yield return LoadScene(SceneNames.Training);
            yield return new WaitForSeconds(0.2f);

            var spawner = Object.FindAnyObjectByType<Echo.Training.TrainingSpawner>();
            PlayerController player = _manager.Players[0];
            Enemy lunger = spawner.Spawn(Echo.Training.TrainingEnemy.Lunger, player.transform.position + Vector3.forward * 4f);
            yield return null;

            int beforeBursts = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length;
            lunger.ReceiveHit(new HitInfo(500f, AttackKind.Heavy, -1, Vector3.forward, 0f));
            Assert.That(lunger.IsDead, Is.True);

            float end = Time.time + 2.2f;
            bool shattered = false;
            bool spawnedPieces = false;
            while (Time.time < end)
            {
                if (lunger != null && lunger.HasShattered)
                {
                    shattered = true;
                }

                if (Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length > beforeBursts)
                {
                    spawnedPieces = true;
                }

                if (shattered && spawnedPieces)
                {
                    break;
                }

                yield return null;
            }

            Assert.That(shattered, Is.True, "Defeated enemy should shatter into pieces.");
            Assert.That(spawnedPieces, Is.True, "Shattering should spawn debris particle systems.");
        }
    }
}
