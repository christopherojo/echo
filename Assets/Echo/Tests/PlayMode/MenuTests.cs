using System.Collections;
using System.Linq;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.World;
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
            StageTravel.Abandon();
            TestingCheats.Reset();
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

        static string Selected => EventSystem.current.currentSelectedGameObject.name;

        static void Click(MenuStack stack, string label)
        {
            var button = (Button)stack.Current.Find(label);
            Assert.That(button, Is.Not.Null, $"No '{label}' on {stack.Current.Name}.");
            button.onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator Title_PlayIsSelected_AndTheLevelsAreThere_TheUnseenOnesDark()
        {
            yield return Load(SceneNames.MainMenu);
            var title = Object.FindAnyObjectByType<TitleMenu>();
            Assert.That(title.Stack.Current.Name, Is.EqualTo("Title"));
            Assert.That(Selected, Is.EqualTo(TitleMenu.PlayLabel));
            Assert.That(GameObject.Find("Title Splash Art"), Is.Not.Null, "Painted hero splash art is mounted on the title screen.");

            Click(title.Stack, LevelsPanel.Name);
            Assert.That(title.Stack.Current.Name, Is.EqualTo(LevelsPanel.Name));
            Assert.That(title.Stack.Current.Find(LevelsPanel.Stages[0].Title).interactable, Is.True, "Where it begins.");
            Assert.That(title.Stack.Current.Find(LevelsPanel.Stages[LevelsPanel.Stages.Count - 1].Title).interactable, Is.False, "Nobody has been there.");
            yield return Tap(_keyboard.escapeKey);
            Assert.That(title.Stack.Current.Name, Is.EqualTo("Title"));

            TestingCheats.AllStages = true;
            Click(title.Stack, LevelsPanel.Name);
            Assert.That(Selected, Is.EqualTo(LevelsPanel.Stages[0].Title), "Level selector opens on the first stage.");

            yield return Tap(_keyboard.downArrowKey);
            Assert.That(Selected, Is.EqualTo(LevelsPanel.Stages[1].Title));
            yield return Tap(_keyboard.escapeKey);
            Assert.That(title.Stack.Current.Name, Is.EqualTo("Title"));
        }

        static readonly string[] AllLevels = LevelsPanel.Stages.Concat(LevelsPanel.Practice).Select(level => level.Title).ToArray();

        [UnityTest]
        public IEnumerator EveryLevel_StartsWithOnePlayer([ValueSource(nameof(AllLevels))] string level)
        {
            yield return Load(SceneNames.MainMenu);
            var title = Object.FindAnyObjectByType<TitleMenu>();
            TestingCheats.AllStages = true;
            Click(title.Stack, LevelsPanel.Name);
            Click(title.Stack, level);
            string scene = LevelsPanel.Stages.Concat(LevelsPanel.Practice).Single(entry => entry.Title == level).Scene;
            yield return OnTheWay.GoOn(() => SceneManager.GetActiveScene().name == scene && !StageTravel.IsTravelling, 40f, "Past its story, into the stage", _keyboard);
            PlayerController player = Object.FindAnyObjectByType<PlayerJoinManager>().Players.Single();
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                yield return null;
            }

            Assert.That(player.IsGrounded, Is.True, "On their feet.");
            Assert.That(player.IsDead, Is.False);
        }

        [UnityTest]
        public IEnumerator StartingALevelWithTheGamepad_DoesNotSwingOrJump()
        {
            yield return Load(SceneNames.MainMenu);
            Assume.That(Selected, Is.EqualTo(TitleMenu.PlayLabel));

            // Submit on the gamepad's south button, held on into the story: that skips nothing.
            Press(_gamepad.buttonSouth);
            for (float end = Time.realtimeSinceStartup + 10f; StageTravel.Showing != StageTravel.Part.Story && Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(StageTravel.Showing, Is.EqualTo(StageTravel.Part.Story));
            Release(_gamepad.buttonSouth);
            yield return null;

            // A fresh hold does, and is held through the load.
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

            Click(pause.Stack, PauseMenu.QuitLabel);
            yield return null;
            Assert.That(Selected, Is.EqualTo(PauseMenu.StayLabel), "It asks, and staying comes first.");
            yield return Tap(_keyboard.spaceKey);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo("Paused"), "Space confirms.");
            Click(pause.Stack, PauseMenu.QuitLabel);
            Click(pause.Stack, PauseMenu.LeaveLabel);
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

            Click(pause.Stack, PauseMenu.RestartLabel);
            yield return null;
            Assert.That(Selected, Is.EqualTo(PauseMenu.StayLabel));
            yield return Tap(_keyboard.escapeKey);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo("Paused"));
            Click(pause.Stack, PauseMenu.RestartLabel);
            Click(pause.Stack, PauseMenu.BeginAgainLabel);
            yield return null;
            yield return null;

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.Awakening));
            Assert.That(Object.FindAnyObjectByType<PauseMenu>(), Is.Not.SameAs(pause));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator Pause_StageStatsButton_AndQuickStatsToggle_ShowLiveStageStatsWithoutTabCollision()
        {
            yield return Load(SceneNames.Awakening);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            Assert.That(pause.IsStatsOverlayOpen, Is.False);

            // Tab belongs to ProgressionHud, so Tab must NOT open Quick Stage Stats.
            yield return Tap(_keyboard.tabKey);
            Assert.That(pause.IsStatsOverlayOpen, Is.False, "Tab must remain reserved for ProgressionHud.");

            // I (Keyboard) and L3 (Gamepad leftStickButton) toggle the centered non-blocking live Stage Stats HUD.
            yield return Tap(_keyboard.iKey);
            Assert.That(pause.IsStatsOverlayOpen, Is.True, "I opens live Stage Stats HUD.");
            Assert.That(GamePause.IsPaused, Is.False, "Quick stats HUD does not pause gameplay.");
            yield return Tap(_gamepad.leftStickButton);
            Assert.That(pause.IsStatsOverlayOpen, Is.False, "L3 closes live Stage Stats HUD.");

            // Pause menu Stage Stats button opens full Stage Stats screen and Esc returns to Pause root.
            pause.Open();
            yield return null;
            Click(pause.Stack, PauseMenu.StageStatsLabel);
            yield return null;
            Assert.That(pause.Stack.Current.Name, Is.EqualTo(PauseMenu.StageStatsLabel));

            yield return Tap(_keyboard.escapeKey);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo("Paused"));

            // MenuStack J key submit works on CycleRow across Pause/Title Settings menus.
            Click(pause.Stack, SettingsPanel.Name);
            yield return null;
            SettingsService.Set(new GameSettings { MasterVolume = 50 });
            EventSystem.current.SetSelectedGameObject(pause.Stack.Current.Find("Master volume").gameObject);
            yield return null;
            yield return Tap(_keyboard.jKey);
            Assert.That(SettingsService.Current.MasterVolume, Is.EqualTo(60), "J submits CycleRow in MenuStack.");
            pause.Close();
        }

        [UnityTest]
        public IEnumerator TestingPanel_ArrowsStepBothWays_AndNewCheatsApplyLive()
        {
            yield return Load(SceneNames.Arena);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            PlayerController player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];

            // Open Pause -> Testing & Cheats.
            pause.Open();
            yield return null;
            Click(pause.Stack, TestingPanel.Name);
            yield return null;
            Assert.That(pause.Stack.Current.Name, Is.EqualTo(TestingPanel.Name));

            var walkRow = (CycleRow)pause.Stack.Current.Find("Walking Speed");
            var atkRow = (CycleRow)pause.Stack.Current.Find("Attack Speed");
            var capRow = (CycleRow)pause.Stack.Current.Find("Level Cap");
            var luckyRow = (CycleRow)pause.Stack.Current.Find("Lucky (Attacks Miss)");
            Assert.That(walkRow, Is.Not.Null);
            Assert.That(atkRow, Is.Not.Null);
            Assert.That(capRow, Is.Not.Null);
            Assert.That(luckyRow, Is.Not.Null);

            // Dedicated < and > arrow click targets must step backward (-1) and forward (+1) respectively.
            Transform leftArrow = walkRow.transform.Find("Left Arrow");
            Transform rightArrow = walkRow.transform.Find("Right Arrow");
            Assert.That(leftArrow, Is.Not.Null, "CycleRow exposes dedicated clickable Left Arrow.");
            Assert.That(rightArrow, Is.Not.Null, "CycleRow exposes dedicated clickable Right Arrow.");

            var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(leftArrow.gameObject, click, ExecuteEvents.pointerClickHandler);
            Assert.That(TestingCheats.MoveSpeedMultiplier, Is.EqualTo(0.75f), "Clicking < decreases Walking Speed.");
            Assert.That(walkRow.ValueText, Does.Contain("0.75x"));

            ExecuteEvents.Execute(rightArrow.gameObject, click, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(rightArrow.gameObject, click, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(rightArrow.gameObject, click, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(rightArrow.gameObject, click, ExecuteEvents.pointerClickHandler);
            Assert.That(TestingCheats.MoveSpeedMultiplier, Is.EqualTo(2f), "Clicking > increases Walking Speed.");
            Assert.That(walkRow.ValueText, Does.Contain("2x"));

            // Keyboard LeftArrow / RightArrow on Attack Speed and Level Cap.
            EventSystem.current.SetSelectedGameObject(atkRow.gameObject);
            yield return null;
            yield return Tap(_keyboard.rightArrowKey);
            Assert.That(TestingCheats.AttackSpeedMultiplier, Is.EqualTo(1.25f));
            yield return Tap(_keyboard.leftArrowKey);
            yield return Tap(_keyboard.leftArrowKey);
            Assert.That(TestingCheats.AttackSpeedMultiplier, Is.EqualTo(0.75f));

            EventSystem.current.SetSelectedGameObject(capRow.gameObject);
            yield return null;
            yield return Tap(_keyboard.leftArrowKey);
            Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(-1), "Left arrow wraps Level Cap to Unlimited.");
            Assert.That(capRow.ValueText, Does.Contain("Unlimited"));

            // Enable Lucky and verify every incoming attack & drain misses completely.
            ExecuteEvents.Execute(luckyRow.transform.Find("Right Arrow").gameObject, click, ExecuteEvents.pointerClickHandler);
            Assert.That(TestingCheats.Lucky, Is.True);
            Assert.That(luckyRow.ValueText, Does.Contain("On"));

            pause.Close();
            yield return null;

            float startHp = player.Life.Health.Current;
            player.ReceiveHit(new Echo.Combat.IncomingHit(45f, Vector3.back, 8f, throws: true));
            player.Drain(25f);
            Assert.That(player.Life.Health.Current, Is.EqualTo(startHp), "Lucky causes incoming hits and drains to miss.");
            Assert.That(player.HitsTaken, Is.Zero, "Lucky prevents HitsTaken increments.");
            Assert.That(player.IsStunned, Is.False, "Lucky prevents hit-stun/knockback.");
            Assert.That(player.LuckyMisses, Is.EqualTo(2), "LuckyMisses counts dodged incoming attacks.");

            // Walking Speed 2x runs noticeably faster than 1x.
            TestingCheats.MoveSpeedMultiplier = 1f;
            Vector3 start1x = player.transform.position;
            Press(_keyboard.wKey);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) yield return null;
            Release(_keyboard.wKey);
            float dist1x = Vector3.Distance(start1x, player.transform.position);

            TestingCheats.MoveSpeedMultiplier = 2f;
            Vector3 start2x = player.transform.position;
            Press(_keyboard.wKey);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) yield return null;
            Release(_keyboard.wKey);
            float dist2x = Vector3.Distance(start2x, player.transform.position);
            Assert.That(dist2x, Is.GreaterThan(dist1x * 1.45f), "2x Walking Speed covers significantly more distance.");

            // Reset Cheats refreshes all CycleRow labels immediately.
            pause.Open();
            yield return null;
            Click(pause.Stack, TestingPanel.Name);
            yield return null;
            Click(pause.Stack, "Reset Cheats");
            Assert.That(TestingCheats.Lucky, Is.False);
            Assert.That(TestingCheats.MoveSpeedMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.AttackSpeedMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(0));
            Assert.That(walkRow.ValueText, Does.Contain("1x"));
            Assert.That(luckyRow.ValueText, Does.Contain("Off"));
            Assert.That(capRow.ValueText, Does.Contain("Default"));
            pause.Close();
        }
    }
}
