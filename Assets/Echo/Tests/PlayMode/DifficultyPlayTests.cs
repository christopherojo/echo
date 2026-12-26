using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Arena;
using Echo.Combat;
using Echo.Enemies;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>One alone at each level: how many foes there are, and how many at a time.</summary>
    public class DifficultyPlayTests : HandsOnTests
    {
        DifficultyLevel _before;
        bool _loaded;

        public override void Setup()
        {
            base.Setup();
            _before = Difficulty.Level;
            _loaded = false;
        }

        public override void TearDown()
        {
            Difficulty.Level = _before;
            base.TearDown();
        }

        /// <summary>The scene from its beginning, always with the same keyboard and pad.</summary>
        IEnumerator Alone(string scene)
        {
            if (!_loaded)
            {
                _loaded = true;
                yield return Load(scene);
            }
            else
            {
                yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            }

            yield return null;
            Assert.That(Object.FindAnyObjectByType<PlayerJoinManager>().Players.Count, Is.EqualTo(1), "Alone.");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Arena_FirstWave_GetsLonger_ButNeverFuller()
        {
            foreach ((DifficultyLevel level, int all) in new[] { (DifficultyLevel.AsMany, 2), (DifficultyLevel.ForTwo, 2), (DifficultyLevel.Evil, 3), (DifficultyLevel.Impossible, 4) })
            {
                Difficulty.Level = level;
                yield return Alone("Arena");
                var arena = Object.FindAnyObjectByType<WaveArena>();
                arena.Begin();
                for (float t = 0f; t < 10f && arena.State.Phase != EncounterPhase.Fighting; t += Time.deltaTime)
                {
                    yield return null;
                }

                var seen = new HashSet<Enemy>();
                int most = 0;
                for (float t = 0f; t < 10f && arena.State.WaveIndex == 0; t += Time.deltaTime)
                {
                    yield return null;
                    Enemy[] now = arena.Alive.Where(enemy => enemy != null && !enemy.IsDead).ToArray();
                    most = Mathf.Max(most, now.Length);
                    seen.UnionWith(now);
                    foreach (Enemy enemy in now)
                    {
                        enemy.ReceiveHit(new HitInfo(100000f, AttackKind.Light, 0, Vector3.forward, 0f));
                    }
                }

                Assert.That(arena.State.WaveIndex, Is.EqualTo(1), $"{level}: the wave ends once those who waited are beaten too.");
                Assert.That(seen.Count, Is.EqualTo(all), $"{level}: foes in the first wave.");
                Assert.That(most, Is.EqualTo(2), $"{level}: at a time.");
            }
        }

        /// <summary>The posts of a whole stage. Needs the difficulty in <see cref="GuardPost"/>.</summary>
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Stage_HasMoreGuards_WithEachLevel_ButNoMoreAtATimeThanForTwo()
        {
            var planned = new List<int>();
            var standing = new List<int>();
            foreach (DifficultyLevel level in new[] { DifficultyLevel.AsMany, DifficultyLevel.ForTwo, DifficultyLevel.Evil, DifficultyLevel.Impossible })
            {
                Difficulty.Level = level;
                yield return Alone("Highmarch");
                GuardPost[] posts = Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None);
                planned.Add(posts.Sum(post => post.PlannedCount));
                standing.Add(posts.Sum(post => post.Alive.Count));
            }

            Assert.That(planned, Is.Ordered.Ascending);
            Assert.That(planned.Distinct().Count(), Is.EqualTo(4), $"Each level has more than the one before: {string.Join(", ", planned)}.");
            Assert.That(standing[2], Is.EqualTo(standing[1]), "As for three: no more at a time than for two.");
            Assert.That(standing[3], Is.EqualTo(standing[1]), "As for four: no more at a time than for two.");
        }
    }
}
