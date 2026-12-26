using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.Training;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Echo.Tests.PlayMode
{
    /// <summary>The training ground: dummies and click-to-place enemies.</summary>
    public class TrainingTests : InputTestFixture
    {
        Mouse _mouse;
        TrainingSpawner _spawner;
        PlayerController _player;

        /// <summary>The way there from the title may still be on the screen, and nobody could join in the next test.</summary>
        public override void TearDown()
        {
            Echo.World.StageTravel.Abandon();
            base.TearDown();
        }

        IEnumerator LoadTraining()
        {
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Training, LoadSceneMode.Single);
            yield return null;
            _spawner = Object.FindAnyObjectByType<TrainingSpawner>();
            _player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];
        }

        [UnityTest]
        public IEnumerator Title_TrainingGroundButton_LoadsTheTrainingGround()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu, LoadSceneMode.Single);
            yield return null;
            var title = Object.FindAnyObjectByType<TitleMenu>();

            ((Button)title.Stack.Current.Find(LevelsPanel.Name)).onClick.Invoke();
            ((Button)title.Stack.Current.Find("Training Ground")).onClick.Invoke();
            float end = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != SceneNames.Training && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.Training));
            Assert.That(Object.FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None).Length, Is.EqualTo(4), "Three in the open, one behind a shield.");
        }

        [UnityTest]
        public IEnumerator EveryEnemyKind_CanBePlaced_AndClearRemovesThem()
        {
            yield return LoadTraining();

            _spawner.Spawn(TrainingEnemy.Lunger, new Vector3(-6f, 0f, 6f));
            _spawner.Spawn(TrainingEnemy.Spitter, new Vector3(6f, 0f, 6f));
            Enemy boss = _spawner.Spawn(TrainingEnemy.Bulwark, new Vector3(0f, 0f, 10f));
            yield return null;

            Assert.That(_spawner.Alive.Count, Is.EqualTo(3));
            Assert.That(boss.Boss, Is.Not.Null);
            Assert.That(_spawner.Alive.Select(enemy => enemy.name), Is.EquivalentTo(new[] { "Lunger", "Spitter", "Bulwark" }));

            _spawner.ClearAll();
            yield return null;
            Assert.That(_spawner.Alive.Count, Is.Zero);
            Assert.That(Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ClickingTheGround_PlacesTheChosenEnemy_WithoutSwinging_AndRightClickStops()
        {
            yield return LoadTraining();
            yield return new WaitForSeconds(0.5f);
            Vector3 target = _player.transform.position + new Vector3(3f, 0f, 3f);
            target.y = 0f;
            Vector3 screen = Camera.main.WorldToScreenPoint(target);

            _spawner.TogglePlacing(TrainingEnemy.Spitter);
            Assert.That(PointerGameplayBlock.Captured, Is.True);
            Set(_mouse.position, new Vector2(screen.x, screen.y));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Assert.That(_player.IsAttacking, Is.False, "The click placed an enemy; it didn't attack.");
            Release(_mouse.leftButton);
            yield return null;

            Assert.That(_spawner.Alive.Count, Is.EqualTo(1));
            Assert.That(_spawner.Alive[0].name, Is.EqualTo("Spitter"));
            Vector3 placed = _spawner.Alive[0].transform.position;
            Assert.That(Vector2.Distance(new Vector2(placed.x, placed.z), new Vector2(target.x, target.z)), Is.LessThan(0.5f));

            Press(_mouse.rightButton);
            yield return null;
            Release(_mouse.rightButton);
            yield return null;
            Assert.That(_spawner.Placing, Is.Null);
            Assert.That(PointerGameplayBlock.Captured, Is.False);
        }
    }
}
