using System.Collections;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Echo.Tests.PlayMode
{
    /// <summary>Title screen, settings and the in-game pause menu.</summary>
    public class MenuTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        string _savedSettings;

        public override void Setup()
        {
            base.Setup();
            _savedSettings = PlayerPrefs.GetString(SettingsService.PrefsKey, null);
        }

        public override void TearDown()
        {
            if (_savedSettings == null)
            {
                PlayerPrefs.DeleteKey(SettingsService.PrefsKey);
            }
            else
            {
                PlayerPrefs.SetString(SettingsService.PrefsKey, _savedSettings);
            }

            SettingsService.Set(SettingsService.Load());
            GamePause.Resume();
            base.TearDown();
        }

        IEnumerator Load(string scene)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
        }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        static IEnumerator WaitForScene(string name)
        {
            float end = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
        }

        static void Click(MenuStack stack, string label)
        {
            var button = (Button)stack.Current.Find(label);
            Assert.That(button, Is.Not.Null, $"No '{label}' on {stack.Current.Name}.");
            button.onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator Title_ShowsMenuWithBeginSelected_AndBeginLoadsAwakening()
        {
            yield return Load(SceneNames.MainMenu);
            var title = Object.FindAnyObjectByType<TitleMenu>();
            Assert.That(title.Stack.Current.Name, Is.EqualTo("Title"));
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo(TitleMenu.BeginLabel));

            Click(title.Stack, TitleMenu.BeginLabel);
            yield return WaitForScene(SceneNames.Awakening);
            Assert.That(Object.FindAnyObjectByType<PlayerJoinManager>().Players.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator BeginWithTheGamepad_DoesNotSwingOrJump_InAwakening()
        {
            yield return Load(SceneNames.MainMenu);
            Assume.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo(TitleMenu.BeginLabel));

            // Submit on the gamepad's south button, held through the load.
            Press(_gamepad.buttonSouth);
            yield return WaitForScene(SceneNames.Awakening);
            PlayerController player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];
            float startY = player.transform.position.y;
            for (int i = 0; i < 20; i++)
            {
                Assert.That(player.IsAttacking, Is.False, "The menu confirm must not swing the sword.");
                yield return null;
            }

            Release(_gamepad.buttonSouth);
            Assert.That(player.transform.position.y, Is.LessThan(startY + 0.2f), "Nor jump.");
        }

        [UnityTest]
        public IEnumerator Title_SettingsVolume_AppliesSavesAndEscGoesBack()
        {
            yield return Load(SceneNames.MainMenu);
            var title = Object.FindAnyObjectByType<TitleMenu>();
            SettingsService.Set(new GameSettings { MasterVolume = 50 });

            Click(title.Stack, SettingsPanel.Name);
            Assert.That(title.Stack.Current.Name, Is.EqualTo(SettingsPanel.Name));
            var volume = (CycleRow)title.Stack.Current.Find("Master volume");
            volume.Step(1);

            Assert.That(volume.ValueText, Does.Contain("60%"));
            Assert.That(AudioListener.volume, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(SettingsService.Load().MasterVolume, Is.EqualTo(60), "Saved.");

            yield return Tap(_keyboard.escapeKey);
            Assert.That(title.Stack.Current.Name, Is.EqualTo("Title"));
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo(SettingsPanel.Name), "Back on the button that opened it.");
        }

        [UnityTest]
        public IEnumerator Esc_PausesEveryone_AndEscAgainResumes()
        {
            yield return Load(SceneNames.Awakening);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            PlayerController player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];

            yield return Tap(_keyboard.escapeKey);
            Assert.That(pause.IsOpen, Is.True);
            Assert.That(Time.timeScale, Is.Zero);

            Vector3 before = player.transform.position;
            Press(_keyboard.wKey);
            yield return new WaitForSecondsRealtime(0.3f);
            Release(_keyboard.wKey);
            Assert.That(Vector3.Distance(player.transform.position, before), Is.LessThan(0.01f), "No movement while paused.");

            yield return Tap(_keyboard.escapeKey);
            Assert.That(pause.IsOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator TapStart_Pauses_WithoutJoiningPlayerTwo()
        {
            yield return Load(SceneNames.Arena);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            var manager = Object.FindAnyObjectByType<PlayerJoinManager>();

            yield return Tap(_gamepad.startButton);
            yield return null;

            Assert.That(pause.IsOpen, Is.True);
            Assert.That(manager.Players.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Pause_QuitToTitle_ReturnsToTheTitleUnpaused()
        {
            yield return Load(SceneNames.Arena);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            yield return null;

            Click(pause.Stack, "Quit to title");
            yield return WaitForScene(SceneNames.MainMenu);

            Assert.That(GamePause.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(Object.FindAnyObjectByType<TitleMenu>(), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator Pause_Restart_ReloadsTheScene()
        {
            yield return Load(SceneNames.Awakening);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            yield return null;

            Click(pause.Stack, "Restart");
            yield return null;
            yield return null;

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.Awakening));
            Assert.That(Object.FindAnyObjectByType<PauseMenu>(), Is.Not.SameAs(pause));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }
    }
}
