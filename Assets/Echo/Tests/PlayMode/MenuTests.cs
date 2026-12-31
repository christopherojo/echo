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
    public class MenuTests : SteadyInput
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
            yield return Load(SceneNames.Arena);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            Assert.That(pause.IsStatsOverlayOpen, Is.False);

            // Tab belongs to ProgressionHud, so Tab must NOT open Quick Stage Stats.
            yield return Tap(_keyboard.tabKey);
            Assert.That(pause.IsStatsOverlayOpen, Is.False, "Tab must remain reserved for ProgressionHud.");

            // I toggles the live numbers over the running game.
            yield return Tap(_keyboard.iKey);
            Assert.That(pause.IsStatsOverlayOpen, Is.True, "I opens live Stage Stats HUD.");
            Assert.That(GamePause.IsPaused, Is.False, "Quick stats HUD does not pause gameplay.");
            yield return Tap(_keyboard.iKey);
            Assert.That(pause.IsStatsOverlayOpen, Is.False, "I closes live Stage Stats HUD.");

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
        public IEnumerator JGoesOn_KGoesBack()
        {
            yield return Load(SceneNames.Arena);
            SettingsService.Set(new GameSettings());
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            PlayerController player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];
            pause.Open();
            yield return null;
            EventSystem.current.SetSelectedGameObject(pause.Stack.Current.Find(SettingsPanel.Name).gameObject);
            yield return null;
            yield return Tap(_keyboard.jKey);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo(SettingsPanel.Name), "J goes on.");
            yield return Tap(_keyboard.kKey);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo("Paused"), "K goes back.");
            Press(_keyboard.kKey);
            yield return null;
            Assert.That(pause.IsOpen, Is.False, "And out of the menu.");
            for (int i = 0; i < 10; i++)
            {
                Assert.That(player.IsAttacking, Is.False, "That K is no blow.");
                yield return null;
            }

            Release(_keyboard.kKey);
        }

        IEnumerator Choose(ButtonRow row, UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            EventSystem.current.SetSelectedGameObject(row.gameObject);
            yield return null;
            ExecuteEvents.Execute(row.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            yield return null;
            yield return Tap(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator OwnButtons_CountOnceTheyAreSaved_AndTheSameTwiceCanNotBe()
        {
            yield return Load(SceneNames.Arena);
            SettingsService.Set(new GameSettings());
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            PlayerController player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];
            yield return Tap(_keyboard.escapeKey);
            Click(pause.Stack, ControlsPanel.Name);
            yield return null;
            var page = Object.FindAnyObjectByType<ButtonsPage>();
            var save = (Button)pause.Stack.Current.Find(ControlsPanel.SaveLabel);
            page.GoTo(ButtonSides.Left);
            Assert.That(page.CanSave(0), Is.False, "Nothing is new.");

            // K means only what it is chosen for, and Esc only ends the choosing.
            ButtonRow jump = page.Row(GameButton.Jump);
            yield return Choose(jump, _keyboard.kKey);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo(ControlsPanel.Name), "It didn't go back.");
            Assert.That(page.IsListening, Is.False);
            Assert.That(page.Draft.At(ButtonPlan.Keys, GameButton.Jump), Is.EqualTo("<Keyboard>/k"));
            Assert.That(page.Draft.Clashes(ButtonPlan.Keys, GameButton.HeavyAttack), Is.True, "That one has it, too.");
            Assert.That(save.interactable, Is.False);
            Click(pause.Stack, ControlsPanel.SaveLabel);
            Assert.That(OwnButtons.Current.SameAs(new ButtonPlan()), Is.True);
            yield return Choose(jump, _keyboard.escapeKey);
            Assert.That(pause.IsOpen, Is.True);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo(ControlsPanel.Name));
            Assert.That(page.Draft.At(ButtonPlan.Keys, GameButton.Jump), Is.EqualTo("<Keyboard>/k"), "Called off.");

            yield return Choose(jump, _keyboard.fKey);
            Assert.That(save.interactable, Is.True);
            Assert.That(OwnButtons.Current.At(ButtonPlan.Keys, GameButton.Jump), Is.EqualTo("<Keyboard>/space"), "Not saved yet.");

            // Leaving forgets it.
            yield return Tap(_keyboard.escapeKey);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo("Paused"));
            Click(pause.Stack, ControlsPanel.Name);
            yield return null;
            Assert.That(page.Draft.SameAs(new ButtonPlan()), Is.True);

            page.GoTo(ButtonSides.Left);
            yield return Choose(jump, _keyboard.fKey);
            page.GoTo(ButtonSides.Right);
            yield return Choose(page.Row(GameButton.Echo), _gamepad.rightTrigger);
            Click(pause.Stack, ControlsPanel.SaveLabel);
            Assert.That(SettingsService.Load().Buttons.At(ButtonPlan.Keys, GameButton.Jump), Is.EqualTo("<Keyboard>/f"), "Saved.");
            Assert.That(OwnButtons.Current.At(ButtonPlan.Pad, GameButton.Echo), Is.EqualTo("<Gamepad>/rightTrigger"));
            pause.Close();
            yield return null;
            yield return null;

            Press(_keyboard.spaceKey);
            yield return null;
            Assert.That(player.InputSource.JumpHeld, Is.False, "The old one does nothing any more.");
            Release(_keyboard.spaceKey);
            yield return null;
            Press(_keyboard.fKey);
            yield return null;
            Assert.That(player.InputSource.JumpHeld, Is.True, "The new one jumps.");
            Release(_keyboard.fKey);
            yield return null;

            SettingsService.Set(new GameSettings());
            Press(_keyboard.spaceKey);
            yield return null;
            Assert.That(player.InputSource.JumpHeld, Is.True, "Back to the usual ones.");
            Release(_keyboard.spaceKey);
        }

        [UnityTest]
        public IEnumerator Cheats_AreEachPlayersOwn()
        {
            yield return Load(SceneNames.Arena);
            var manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Press(_gamepad.startButton);
            yield return new WaitForSecondsRealtime(1f);
            Release(_gamepad.startButton);
            yield return null;
            Assume.That(manager.Players.Count, Is.EqualTo(2));

            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            yield return null;
            Click(pause.Stack, TestingPanel.Name);
            yield return null;
            var who = (CycleRow)pause.Stack.Current.Find(TestingPanel.WhoRow);
            for (int i = 0; i < 3 && !who.ValueText.Contains("Player 2"); i++)
            {
                who.Step(1);
            }

            Assert.That(who.ValueText, Does.Contain("Player 2"));
            ((CycleRow)pause.Stack.Current.Find(TestingPanel.InvincibleRow)).Step(1);
            ((CycleRow)pause.Stack.Current.Find(TestingPanel.FlasksRow)).Step(1);
            Assert.That(TestingCheats.For(1).Invincible, Is.True);
            Assert.That(TestingCheats.For(0).Invincible, Is.False);
            pause.Close();
            yield return null;

            PlayerController one = manager.Players[0], two = manager.Players[1];
            float health = one.Life.Health.Current;
            one.Drain(10f);
            two.Drain(10f);
            Assert.That(one.Life.Health.Current, Is.EqualTo(health - 10f).Within(0.01f));
            Assert.That(two.Life.Health.Current, Is.EqualTo(two.Life.Health.Max));

            Assume.That(two.Flask, Is.Not.Null);
            two.Flask.SetCharges(0);
            one.Flask.SetCharges(0);
            yield return null;
            yield return null;
            Assert.That(two.Flask.Charges, Is.EqualTo(two.Flask.MaxCharges), "Never empty.");
            Assert.That(one.Flask.Charges, Is.Zero);
        }

        /// <summary>N295, N298, N300, N301: what the testing page does at once, and that it takes the difficulty back, too.</summary>
        [UnityTest]
        public IEnumerator TestingPage_HealsFully_GivesAndTakesUpgrades_AndHasTheDifficulty()
        {
            Echo.Progression.JourneyProgression.Reset();
            yield return Load(SceneNames.Arena);
            SettingsService.Set(new GameSettings());
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            PlayerController player = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0];
            var caster = player.GetComponent<Echo.Echoes.EchoCaster>();
            float usual = player.Life.Health.Max;

            TestingCheats.For(0).InstantHeal = true;
            player.Drain(usual * 0.8f);
            player.Flask.SetCharges(1);
            float before = player.Life.Health.Current;
            Press(_keyboard.qKey);
            yield return null;
            Release(_keyboard.qKey);
            yield return null;
            yield return null;
            Assert.That(player.Life.Health.Current, Is.GreaterThan(before), "At once.");
            Assert.That(player.Flask.Charges, Is.Zero);
            Assert.That(player.IsDrinkingFlask, Is.False);

            caster.Charges.Restore(0);
            pause.Open();
            yield return null;
            Click(pause.Stack, SettingsPanel.Name);
            Assert.That(pause.Stack.Current.Find(TestingPanel.DifficultyRow), Is.Null);
            pause.Stack.Back();
            Click(pause.Stack, TestingPanel.Name);
            Click(pause.Stack, TestingPanel.FullHealLabel);
            Assert.That(player.Life.Health.Fraction, Is.EqualTo(1f));
            Assert.That(player.Flask.Charges, Is.EqualTo(player.Flask.MaxCharges));
            Assert.That(caster.Charges.Ready, Is.EqualTo(caster.Charges.Max));
            player.Drain(usual * 2f);
            Assert.That(player.IsDead, Is.True);
            Click(pause.Stack, TestingPanel.FullHealLabel);
            Assert.That(player.IsDead, Is.False);
            Assert.That(player.Life.Health.Fraction, Is.EqualTo(1f));

            Click(pause.Stack, TestingPanel.AllUpgradesLabel);
            Assert.That(player.Life.Health.Max, Is.GreaterThan(usual));
            Click(pause.Stack, TestingPanel.ClearUpgradesLabel);
            Assert.That(player.Life.Health.Max, Is.EqualTo(usual));

            ((CycleRow)pause.Stack.Current.Find(TestingPanel.DifficultyRow)).Step(1);
            Assert.That(SettingsService.Load().Difficulty, Is.EqualTo((int)DifficultyLevel.AsMany + 1), "Saved.");
            ((CycleRow)pause.Stack.Current.Find(TestingPanel.DryWellsRow)).Step(1);
            Assert.That(SettingsService.Load().DryWells, Is.True, "Saved.");
            Assert.That(Difficulty.WellsHeal, Is.False, "At once.");
            Click(pause.Stack, TestingPanel.ResetLabel);
            Assert.That(SettingsService.Load().Difficulty, Is.EqualTo((int)DifficultyLevel.AsMany));
            Assert.That(Difficulty.WellsHeal, Is.True);
            pause.Close();
        }

        /// <summary>The cheats are more rows than fit on a wide screen: the page begins at its top, and whichever row one is on can be seen.</summary>
        [UnityTest]
        public IEnumerator TheCheats_OnALowScreen_BeginAtTheTop_AndFollowTheRow()
        {
            yield return Load(SceneNames.Arena);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            Click(pause.Stack, TestingPanel.Name);
            MenuPanel panel = pause.Stack.Current;
            var page = (RectTransform)panel.Root.transform;
            float over = page.rect.height - 1000f;
            page.offsetMax -= new Vector2(0f, over * 0.5f);
            page.offsetMin += new Vector2(0f, over * 0.5f);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(page.rect.height, Is.EqualTo(1000f).Within(1f));
            Assert.That(((RectTransform)panel.Column).rect.height, Is.GreaterThan(1000f), "Otherwise this says nothing.");
            Seen(panel.TitleText.rectTransform);
            foreach (Selectable item in panel.Items.Where(item => item.gameObject.activeSelf))
            {
                EventSystem.current.SetSelectedGameObject(item.gameObject);
                yield return new WaitForSecondsRealtime(0.6f);
                Seen((RectTransform)item.transform);
            }

            void Seen(RectTransform row)
            {
                float at = page.InverseTransformPoint(row.TransformPoint(row.rect.center)).y - page.rect.center.y;
                Assert.That(Mathf.Abs(at) + row.rect.height * 0.5f, Is.LessThanOrEqualTo(500f), row.name);
            }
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

            var walkRow = (CycleRow)pause.Stack.Current.Find(TestingPanel.MoveRow);
            var atkRow = (CycleRow)pause.Stack.Current.Find(TestingPanel.AttackRow);
            var capRow = (CycleRow)pause.Stack.Current.Find(TestingPanel.CapRow);
            var luckyRow = (CycleRow)pause.Stack.Current.Find(TestingPanel.LuckyRow);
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
            Assert.That(TestingCheats.For(0).MoveSpeed, Is.EqualTo(0.75f), "Clicking < decreases Walking Speed.");
            Assert.That(walkRow.ValueText, Does.Contain("0.75x"));

            ExecuteEvents.Execute(rightArrow.gameObject, click, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(rightArrow.gameObject, click, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(rightArrow.gameObject, click, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(rightArrow.gameObject, click, ExecuteEvents.pointerClickHandler);
            Assert.That(TestingCheats.For(0).MoveSpeed, Is.EqualTo(2f), "Clicking > increases Walking Speed.");
            Assert.That(walkRow.ValueText, Does.Contain("2x"));

            // Keyboard LeftArrow / RightArrow on Attack Speed and Level Cap.
            EventSystem.current.SetSelectedGameObject(atkRow.gameObject);
            yield return null;
            yield return Tap(_keyboard.rightArrowKey);
            Assert.That(TestingCheats.For(0).AttackSpeed, Is.EqualTo(1.25f));
            yield return Tap(_keyboard.leftArrowKey);
            yield return Tap(_keyboard.leftArrowKey);
            Assert.That(TestingCheats.For(0).AttackSpeed, Is.EqualTo(0.75f));

            EventSystem.current.SetSelectedGameObject(capRow.gameObject);
            yield return null;
            yield return Tap(_keyboard.leftArrowKey);
            Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(-1), "Left arrow wraps Level Cap to Unlimited.");
            Assert.That(capRow.ValueText, Does.Contain("Unlimited"));

            // Lucky: blows hit, but not the last one.
            ExecuteEvents.Execute(luckyRow.transform.Find("Right Arrow").gameObject, click, ExecuteEvents.pointerClickHandler);
            Assert.That(TestingCheats.For(0).Lucky && TestingCheats.For(1).Lucky, Is.True, "Both, until one of them is chosen.");
            Assert.That(luckyRow.ValueText, Does.Contain("On"));

            pause.Close();
            yield return null;

            float startHp = player.Life.Health.Current;
            player.Drain(25f);
            Assert.That(player.Life.Health.Current, Is.EqualTo(startHp - 25f).Within(0.01f), "What doesn't kill hits as usual.");
            player.ReceiveHit(new Echo.Combat.IncomingHit(startHp * 2f, Vector3.back, 8f, throws: true));
            player.Drain(startHp * 2f);
            Assert.That(player.Life.Health.Current, Is.EqualTo(startHp - 25f).Within(0.01f), "What would kill misses.");
            Assert.That(player.IsStunned, Is.False, "Nor does it throw them.");
            Assert.That(player.LuckyMisses, Is.EqualTo(2));

            // Walking Speed 2x runs noticeably faster than 1x.
            TestingCheats.For(0).MoveSpeed = 1f;
            Vector3 start1x = player.transform.position;
            Press(_keyboard.wKey);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) yield return null;
            Release(_keyboard.wKey);
            float dist1x = Vector3.Distance(start1x, player.transform.position);

            TestingCheats.For(0).MoveSpeed = 2f;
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
            Click(pause.Stack, TestingPanel.ResetLabel);
            Assert.That(TestingCheats.For(0).Lucky, Is.False);
            Assert.That(TestingCheats.For(0).MoveSpeed, Is.EqualTo(1f));
            Assert.That(TestingCheats.For(0).AttackSpeed, Is.EqualTo(1f));
            Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(0));
            Assert.That(walkRow.ValueText, Does.Contain("1x"));
            Assert.That(luckyRow.ValueText, Does.Contain("Off"));
            Assert.That(capRow.ValueText, Does.Contain("Default"));
            pause.Close();
        }
    }
}
