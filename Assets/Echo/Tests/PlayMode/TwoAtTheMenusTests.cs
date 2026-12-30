using System.Collections;
using System.IO;
using Echo.Combat;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
using Echo.Story;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Echo.Tests.PlayMode
{
    /// <summary>What two people do outside the fight: begin together, choose, skip a story, lose a pad.</summary>
    public class TwoAtTheMenusTests : HandsOnTests
    {
        string _save;
        GameSettings _before;

        static string Selected => EventSystem.current.currentSelectedGameObject.name;
        static string Scene => SceneManager.GetActiveScene().name;

        public override void Setup()
        {
            base.Setup();
            _save = Path.Combine(Path.GetTempPath(), $"echo-menu-test-{System.Guid.NewGuid():N}.json");
            JourneySave.CustomPath = _save;
            JourneySave.ResetCache();
            _before = SettingsService.Current.Clone();
        }

        public override void TearDown()
        {
            PadLostPage.Enabled = false;
            StoryInterlude.Abandon();
            GamePause.Resume();
            JourneyProgression.Clear();
            TestingCheats.Reset();
            SettingsService.Set(_before);
            JourneySave.CustomPath = null;
            JourneySave.ResetCache();
            if (File.Exists(_save))
            {
                File.Delete(_save);
            }

            base.TearDown();
        }

        static void Click(MenuStack stack, string label)
        {
            var button = (Button)stack.Current.Find(label);
            Assert.That(button, Is.Not.Null, $"No '{label}' on {stack.Current.Name}.");
            button.onClick.Invoke();
        }

        /// <summary>The input system drops an event whose time is a little older than the last one's, and the fixture's clock can step back: then once more.</summary>
        IEnumerator Tap(ButtonControl button)
        {
            for (int i = 0; i < 1000 && !button.isPressed; i++)
            {
                Press(button);
                yield return null;
            }

            for (int i = 0; i < 1000 && button.isPressed; i++)
            {
                Release(button);
                yield return null;
            }
        }

        static IEnumerator UntilReal(System.Func<bool> done, float maxSeconds, string what)
        {
            for (float end = Time.realtimeSinceStartup + maxSeconds; !done() && Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }

            Assert.That(done(), Is.True, what);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TwoOnTheTitle_ArriveTogether_EachWithTheirOwn()
        {
            yield return Load(SceneNames.MainMenu);
            var title = Object.FindAnyObjectByType<TitleMenu>();
            Assert.That(title.Pair.Count, Is.EqualTo(1));
            yield return Tap(Gamepad.current.startButton);
            Assert.That(title.Pair.Count, Is.EqualTo(1), "Held, not tapped.");
            Press(Gamepad.current.startButton);
            yield return new WaitForSecondsRealtime(TitlePair.HoldTime + 0.8f);
            Release(Gamepad.current.startButton);
            yield return null;
            Assert.That(title.Pair.Count, Is.EqualTo(2), "One hold steps in, and not out again.");

            TestingCheats.AllStages = true;
            Click(title.Stack, LevelsPanel.Name);
            Click(title.Stack, "Training Ground");
            yield return OnTheWay.GoOn(() => Scene == SceneNames.TrainingGround && !StageTravel.IsTravelling, 40f, "In", Keyboard.current, Gamepad.current);
            var party = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(party.Players.Count, Is.EqualTo(2));
            Assert.That(party.Players[0].InputSource.Devices, Does.Contain(Keyboard.current));
            Assert.That(party.Players[0].InputSource.Devices, Has.No.Member(Gamepad.current));
            Assert.That(party.Players[1].InputSource.Devices, Does.Contain(Gamepad.current));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AStoryIsLeft_OnlyWhenBothHold()
        {
            yield return Load(SceneNames.Arena);
            yield return Join();
            bool done = false;
            StoryInterlude.Tell(Party, "LastWatch", () => done = true);
            yield return UntilReal(() => Object.FindAnyObjectByType<StoryPagePlayer>() != null, 5f, "The page");
            // It listens only when it has come in; a button held since before that means nothing.
            yield return new WaitForSecondsRealtime(1.1f);
            OnTheWay.Set(Keyboard.current, true);
            // Longer than the hold, and shorter than the page: at its end it asks everybody anew.
            float until = Time.realtimeSinceStartup + 1.2f;
            yield return UntilReal(() => Time.realtimeSinceStartup > until, 3f, "Held");
            Assert.That(done, Is.False, "One alone can't take it from the other.");
            yield return UntilReal(() =>
            {
                // Again each frame: a lost event puts itself right.
                OnTheWay.Set(Keyboard.current, !done);
                OnTheWay.Set(Gamepad.current, !done);
                return done;
            }, 5f, "Both hold");
            OnTheWay.Set(Keyboard.current, false);
            OnTheWay.Set(Gamepad.current, false);
            yield return null;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator APadPulledOut_StopsTheGame_UntilOneIsBack()
        {
            yield return Load(SceneNames.Arena);
            yield return Join();
            PadLostPage.Enabled = true;
            var page = Party.GetComponent<PadLostPage>();
            InputSystem.RemoveDevice(Gamepad.current);
            yield return null;
            yield return null;
            Assert.That(page.IsOpen, Is.True);
            Assert.That(Party.PadLostBy, Is.EqualTo(1), "Whose it was.");
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Party.Players.Count, Is.EqualTo(2));

            var back = InputSystem.AddDevice<Gamepad>();
            yield return null;
            yield return null;
            Assert.That(page.IsOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(Two.InputSource.Devices, Does.Contain(back));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator APadPulledOut_TheOtherOneMayGoOnAlone()
        {
            yield return Load(SceneNames.Arena);
            yield return Join();
            PadLostPage.Enabled = true;
            var page = Party.GetComponent<PadLostPage>();
            InputSystem.RemoveDevice(Gamepad.current);
            yield return null;
            yield return null;
            Assert.That(page.IsOpen, Is.True);
            Click(page.Stack, PadLostPage.GoOnLabel);
            yield return null;
            yield return null;
            Assert.That(page.IsOpen, Is.False);
            Assert.That(Party.Players.Count, Is.EqualTo(1));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AChoiceThatIsDue_CanBeMadeInThePauseMenu_ByEachForThemself()
        {
            JourneyProgression.Reset();
            yield return Load(SceneNames.Arena);
            yield return Join();
            SharedProgression progress = JourneyProgression.Current;
            progress.AddMemory(progress.MemoryForNextLevel);
            UpgradeKind first = progress.CurrentOfferFor(1)[0];
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            Click(pause.Stack, UpgradesPanel.Name);
            yield return null;
            yield return null;
            var page = pause.Stack.Current.Root.GetComponent<UpgradesPanel>();
            Assert.That(page.Highlighted(1), Is.EqualTo(first), "The ring waits on the first of the three.");

            // A press right after the page has come was meant for the one before.
            yield return new WaitForSecondsRealtime(MenuPair.Settle + 0.1f);
            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(progress.UpgradesFor(1).CountOf(first), Is.EqualTo(1));
            Assert.That(progress.UpgradesFor(0).TotalPicked, Is.Zero, "Not the other's.");
            Assert.That(pause.Stack.Current.Name, Is.EqualTo(UpgradesPanel.Name), "Still there to look at it.");
            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(pause.Stack.Current.Name, Is.Not.EqualTo(UpgradesPanel.Name), "Nothing left to choose: it goes back.");
        }

        /// <summary>N268: each has a flower of their own; whoever clicks first decides where the page goes.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator InAMenu_EachGoesTheirOwnWay_AndWhoeverPressesFirstDecidesWhereItLeads()
        {
            yield return Load(SceneNames.Arena);
            yield return Join();
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            Press(Gamepad.current.dpad.down);
            yield return null;
            pause.Open();
            yield return new WaitForSecondsRealtime(MenuPair.Settle + 0.1f);
            Assert.That(pause.Stack.At(1).name, Is.EqualTo("Resume"), "Held since before it opened: they let go first.");
            Release(Gamepad.current.dpad.down);
            yield return null;

            yield return Tap(Keyboard.current.sKey);
            for (int i = 0; i < 4; i++)
            {
                yield return Tap(Gamepad.current.dpad.down);
            }

            Assert.That(pause.Stack.At(0).name, Is.EqualTo(UpgradesPanel.Name));
            Assert.That(pause.Stack.At(1).name, Is.EqualTo(SettingsPanel.Name));

            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo(SettingsPanel.Name), "Where the second one was.");
            Selectable first = pause.Stack.Current.First;
            Assert.That(pause.Stack.At(0), Is.EqualTo(first), "Both begin anew there.");
            Assert.That(pause.Stack.At(1), Is.EqualTo(first));

            string cloak = ((CycleRow)first).ValueText;
            yield return Tap(Keyboard.current.enterKey);
            Assert.That(((CycleRow)first).ValueText, Is.EqualTo(cloak), "The other one pressed a moment too late; that was for the page before.");
            yield return new WaitForSecondsRealtime(MenuPair.Settle);

            // Left and right are for the line each is on.
            yield return Tap(Gamepad.current.dpad.down);
            yield return Tap(Gamepad.current.dpad.down);
            var second = (CycleRow)pause.Stack.At(1);
            string before = second.ValueText;
            yield return Tap(Gamepad.current.dpad.right);
            Assert.That(second.ValueText, Is.Not.EqualTo(before));
            Assert.That(((CycleRow)first).ValueText, Is.EqualTo(cloak));
            Assert.That(pause.Stack.At(0), Is.EqualTo(first));

            yield return Tap(Keyboard.current.kKey);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo("Paused"), "Either may go back.");
            Assert.That(pause.Stack.At(0).name, Is.EqualTo(SettingsPanel.Name));
            Assert.That(pause.Stack.At(1).name, Is.EqualTo(SettingsPanel.Name));

            yield return new WaitForSecondsRealtime(MenuPair.Settle);
            pause.Close();
            yield return null;
            Assert.That(EventSystem.current.sendNavigationEvents, Is.True, "Other pages listen to every device again.");
        }

        /// <summary>The controls page for two, ready to be used.</summary>
        IEnumerator OpenControls(System.Action<PauseMenu, ButtonsPage> ready)
        {
            SettingsService.Set(new GameSettings());
            yield return Load(SceneNames.Arena);
            yield return Join();
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            Click(pause.Stack, ControlsPanel.Name);
            yield return new WaitForSecondsRealtime(MenuPair.Settle + 0.1f);
            ready(pause, pause.Stack.Current.Root.GetComponent<ButtonsPage>());
        }

        /// <summary>N284: each has a side of their own and nothing on the other one.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator OnTheControlsPage_EachHasASideOfTheirOwn_AndNeverComesToTheOthers()
        {
            PauseMenu pause = null;
            ButtonsPage page = null;
            yield return OpenControls((menu, buttons) => (pause, page) = (menu, buttons));
            Assert.That(page.AreTwo, Is.True);
            Assert.That(page.ColumnAt(page.SideOf(0)), Is.EqualTo(ButtonPlan.Keys));
            Assert.That(page.ColumnAt(page.SideOf(1)), Is.EqualTo(ButtonPlan.SecondPad));

            for (int i = 0; i < 4; i++)
            {
                yield return Tap(Gamepad.current.dpad.down);
            }

            Assert.That(((ButtonRow)pause.Stack.At(0)).Button, Is.EqualTo(GameButton.Up), "The first one hasn't moved.");
            Assert.That(((ButtonRow)pause.Stack.At(1)).Button, Is.EqualTo(GameButton.Jump));

            // Left and right lead nobody over.
            yield return Tap(Keyboard.current.dKey);
            yield return Tap(Gamepad.current.dpad.left);
            Assert.That(page.SideOf(0), Is.EqualTo(ButtonSides.Left));
            Assert.That(page.SideOf(1), Is.EqualTo(ButtonSides.Right));

            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(page.IsListeningTo(1), Is.True);
            Assert.That(page.IsListeningTo(0), Is.False);
            yield return Tap(Gamepad.current.rightStickButton);
            Assert.That(page.IsListening, Is.False);
            Assert.That(page.Draft.At(ButtonPlan.SecondPad, GameButton.Jump), Is.EqualTo("<Gamepad>/rightStickPress"));
            Assert.That(page.Draft.At(ButtonPlan.Pad, GameButton.Jump), Is.EqualTo("<Gamepad>/buttonSouth"), "Not the first player's pad.");
            yield return null;
            yield return null;
            Assert.That(EventSystem.current.sendNavigationEvents, Is.False, "The two still have the menu to themselves.");
            yield return Tap(Gamepad.current.dpad.down);
            Assert.That(((ButtonRow)pause.Stack.At(1)).Button, Is.EqualTo(GameButton.Dodge), "One step, not two.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator OnTheControlsPage_NobodyCallsOffWhatTheOtherIsChoosing_AndTheOtherGoesOn()
        {
            PauseMenu pause = null;
            ButtonsPage page = null;
            yield return OpenControls((menu, buttons) => (pause, page) = (menu, buttons));
            for (int i = 0; i < 4; i++)
            {
                yield return Tap(Gamepad.current.dpad.down);
            }

            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(page.IsListeningTo(1), Is.True);

            yield return Tap(Keyboard.current.sKey);
            Assert.That(((ButtonRow)pause.Stack.At(0)).Button, Is.EqualTo(GameButton.Left), "The other one moves meanwhile.");
            yield return Tap(Keyboard.current.escapeKey);
            yield return Tap(Keyboard.current.kKey);
            Assert.That(pause.IsOpen, Is.True);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo(ControlsPanel.Name), "Nor is the page taken away.");
            Assert.That(page.IsListeningTo(1), Is.True, "It still waits.");

            // Both at once, each for a press of their own.
            yield return Tap(Keyboard.current.enterKey);
            Assert.That(page.IsListeningTo(0), Is.True);
            yield return Tap(Gamepad.current.rightTrigger);
            Assert.That(page.IsListeningTo(1), Is.False);
            Assert.That(page.IsListeningTo(0), Is.True);
            yield return Tap(Keyboard.current.fKey);
            Assert.That(page.IsListening, Is.False);
            Assert.That(page.Draft.At(ButtonPlan.SecondPad, GameButton.Jump), Is.EqualTo("<Gamepad>/rightTrigger"));
            Assert.That(page.Draft.At(ButtonPlan.Keys, GameButton.Left), Is.EqualTo("<Keyboard>/f"));

            yield return null;
            yield return null;
            yield return Tap(Keyboard.current.kKey);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo("Paused"), "Now it is Back again.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator OnTheControlsPage_EachSavesAndPutsBackOnlyTheirOwn_AndPlaysWithIt()
        {
            PauseMenu pause = null;
            ButtonsPage page = null;
            yield return OpenControls((menu, buttons) => (pause, page) = (menu, buttons));
            page.Draft.Set(ButtonPlan.Keys, GameButton.Jump, "<Keyboard>/f");
            page.Draft.Set(ButtonPlan.SecondPad, GameButton.Jump, "<Gamepad>/rightTrigger");
            yield return null;
            Assert.That(page.CanSave(0) && page.CanSave(1), Is.True);

            // Up from the first line: Back, the usual ones, Save.
            for (int i = 0; i < 3; i++)
            {
                yield return Tap(Gamepad.current.dpad.up);
            }

            Assert.That(pause.Stack.At(1).name, Is.EqualTo(ControlsPanel.SaveLabel));
            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(OwnButtons.Current.At(ButtonPlan.SecondPad, GameButton.Jump), Is.EqualTo("<Gamepad>/rightTrigger"));
            Assert.That(OwnButtons.Current.At(ButtonPlan.Pad, GameButton.Jump), Is.EqualTo("<Gamepad>/buttonSouth"));
            Assert.That(OwnButtons.Current.At(ButtonPlan.Keys, GameButton.Jump), Is.EqualTo("<Keyboard>/space"), "The first one hasn't saved.");
            Assert.That(page.CanSave(0), Is.True, "Theirs is still new.");
            Assert.That(page.CanSave(1), Is.False);

            yield return Tap(Gamepad.current.dpad.down);
            Assert.That(pause.Stack.At(1).name, Is.EqualTo(ControlsPanel.UsualLabel));
            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(page.Draft.At(ButtonPlan.SecondPad, GameButton.Jump), Is.EqualTo("<Gamepad>/buttonSouth"));
            Assert.That(page.Draft.At(ButtonPlan.Keys, GameButton.Jump), Is.EqualTo("<Keyboard>/f"), "Not the other one's.");

            pause.Close();
            yield return null;
            yield return null;
            Press(Gamepad.current.rightTrigger);
            yield return null;
            Assert.That(Two.InputSource.JumpHeld, Is.True, "What was saved counts for them,");
            Assert.That(One.InputSource.JumpHeld, Is.False);
            Release(Gamepad.current.rightTrigger);
            yield return null;
            Press(Gamepad.current.buttonSouth);
            yield return null;
            Assert.That(Two.InputSource.JumpHeld, Is.False, "and the old one doesn't.");
            Release(Gamepad.current.buttonSouth);
            yield return null;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator OnTheControlsPage_APadPulledOutWhileItIsAwaited_HoldsNobodyUp()
        {
            PauseMenu pause = null;
            ButtonsPage page = null;
            yield return OpenControls((menu, buttons) => (pause, page) = (menu, buttons));
            for (int i = 0; i < 4; i++)
            {
                yield return Tap(Gamepad.current.dpad.down);
            }

            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(page.IsListeningTo(1), Is.True);
            InputSystem.RemoveDevice(Gamepad.current);
            for (int i = 0; i < 4; i++)
            {
                yield return null;
            }

            Assert.That(page.IsListening, Is.False);
            yield return Tap(Keyboard.current.kKey);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo("Paused"));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheButtonsDrawn_AreThoseOfWhatWasUsedLast()
        {
            yield return Load(SceneNames.Arena);
            yield return Tap(Keyboard.current.wKey);
            Assert.That(HudCorner.OnPad(One.InputSource), Is.False);
            yield return Tap(Gamepad.current.dpad.up);
            Assert.That(HudCorner.OnPad(One.InputSource), Is.True, "Alone, on the pad.");
            yield return Join();
            Assert.That(HudCorner.OnPad(One.InputSource), Is.False);
            Assert.That(HudCorner.OnPad(Two.InputSource), Is.True);
        }

        /// <summary>N339: with two pads the first player has the keys and a pad; both steer them, and which buttons they see is theirs to choose.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator WithTwoPads_TheFirstPlaysWithBoth_AndSeesTheButtonsTheyChose()
        {
            SettingsService.Set(new GameSettings());
            yield return Load(SceneNames.Arena);
            yield return Join();
            var second = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Assert.That(One.InputSource.Devices, Has.Member(second).And.Member(Keyboard.current), "Plugged in only now.");
            Assert.That(Two.InputSource.Devices, Has.No.Member(second));

            Press(second.buttonSouth);
            yield return null;
            Assert.That(One.InputSource.JumpHeld, Is.True, "With the pad,");
            Release(second.buttonSouth);
            yield return null;
            Assert.That(HudCorner.OnPad(One.InputSource), Is.True);
            Press(Keyboard.current.spaceKey);
            yield return null;
            Assert.That(One.InputSource.JumpHeld, Is.True, "and with the keys.");
            Release(Keyboard.current.spaceKey);
            yield return null;
            Assert.That(HudCorner.OnPad(One.InputSource), Is.False, "Without a choice: what was used last.");

            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            Click(pause.Stack, SettingsPanel.Name);
            yield return null;
            var hints = (CycleRow)pause.Stack.Current.Find(SettingsPanel.HintsRow);
            hints.Step(1);
            Assert.That(hints.ValueText, Does.Contain("Controller"));
            Assert.That(HudCorner.OnPad(One.InputSource), Is.True, "Although a key was the last.");
            hints.Step(1);
            pause.Close();
            yield return Tap(second.buttonNorth);
            Assert.That(HudCorner.OnPad(One.InputSource), Is.False, "The keys, although they play with the pad.");
            Assert.That(HudCorner.OnPad(Two.InputSource), Is.True, "Nothing changes for the second one.");
            SettingsService.Set(new GameSettings());
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator OnlyThePadOfWhoeverWasHit_Shakes_AndNotWhileTheGameStandsStill()
        {
            SettingsService.Set(new GameSettings());
            yield return Load(SceneNames.Arena);
            yield return Join();
            var hands = Two.GetComponent<Rumble>();
            Two.ReceiveHit(new IncomingHit(5f, Vector3.back, 0f));
            yield return null;
            Assert.That(hands.Strength, Is.GreaterThan(0.2f));
            Assert.That(One.GetComponent<Rumble>().Strength, Is.Zero);
            GamePause.Pause();
            yield return null;
            Assert.That(hands.Strength, Is.Zero, "Paused.");
            GamePause.Resume();

            yield return For(1.5f);
            SettingsService.Set(new GameSettings { Vibration = false });
            int hits = Two.HitsTaken;
            Two.ReceiveHit(new IncomingHit(5f, Vector3.back, 0f));
            yield return null;
            Assert.That(Two.HitsTaken, Is.GreaterThan(hits));
            Assert.That(hands.Strength, Is.Zero, "Turned off.");
        }
    }
}
