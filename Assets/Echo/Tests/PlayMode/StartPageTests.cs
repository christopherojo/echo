using System.Collections;
using System.IO;
using System.Linq;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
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
    /// <summary>The game's first page (N341, N342): what is pressed there decides what player 1 plays with.</summary>
    public class StartPageTests : HandsOnTests
    {
        string _save;

        static string Selected => EventSystem.current.currentSelectedGameObject.name;
        static TitleMenu Title => Object.FindAnyObjectByType<TitleMenu>();
        static StartPage Page => Object.FindAnyObjectByType<StartPage>();

        public override void Setup()
        {
            base.Setup();
            _save = Path.Combine(Path.GetTempPath(), $"echo-start-test-{System.Guid.NewGuid():N}.json");
            JourneySave.CustomPath = _save;
            JourneySave.ResetCache();
            StartPage.IsOver = false;
        }

        public override void TearDown()
        {
            GamePause.Resume();
            JourneyProgression.Clear();
            JourneySave.CustomPath = null;
            JourneySave.ResetCache();
            if (File.Exists(_save))
            {
                File.Delete(_save);
            }

            base.TearDown();
        }

        IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            yield return null;
            Release(button);
            yield return null;
            yield return null;
        }

        IEnumerator Hold(ButtonControl button, float seconds)
        {
            Press(button);
            yield return new WaitForSecondsRealtime(seconds);
            Release(button);
            yield return null;
            yield return null;
        }

        /// <summary>The name has gone up to its place, and the menu listens.</summary>
        static IEnumerator OnTheTitle()
        {
            for (float end = Time.realtimeSinceStartup + 5f; Page != null && Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }

            Assert.That(Page, Is.Null, "It goes by itself.");
            Assert.That(Title.Stack.Current.Name, Is.EqualTo("Title"));
        }

        static IEnumerator IntoTheTrainingGround()
        {
            TestingCheats.AllStages = true;
            Click(LevelsPanel.Name);
            Click("Training Ground");
            yield return OnTheWay.GoOn(() => SceneManager.GetActiveScene().name == SceneNames.TrainingGround && !StageTravel.IsTravelling, 40f, "In",
                Title.Pair.Count > 1 ? new InputDevice[] { Gamepad.current, Keyboard.current } : new InputDevice[] { Gamepad.current });
        }

        /// <summary>Whether a drawing in the sentence beside the masks can be seen: the round Start of a pad, or a key.</summary>
        static bool Shows(string drawing)
        {
            Transform sentence = GameObject.Find("Sentence").transform.Find(drawing);
            return sentence.TryGetComponent(out CanvasGroup group) ? group.alpha > 0.1f
                : sentence.TryGetComponent(out Image image) && image.enabled && image.sprite != null && image.color.a > 0.1f;
        }

        static void Click(string label)
        {
            var button = (Button)Title.Stack.Current.Find(label);
            Assert.That(button, Is.Not.Null, $"No '{label}' on {Title.Stack.Current.Name}.");
            button.onClick.Invoke();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Enter_MakesTheKeyboardPlayerOne_AndPlaysNothingYet()
        {
            yield return Load(SceneNames.MainMenu);
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            Assert.That(Page, Is.Not.Null);
            Assert.That(Title.Stack.Current, Is.Null, "Nothing to choose from yet.");
            yield return Tap(keys.downArrowKey);
            yield return Tap(keys.escapeKey);
            yield return Hold(keys.spaceKey, 1f);
            Assert.That(Title.Stack.Current, Is.Null, "Only Enter or A.");

            yield return Tap(keys.enterKey);
            yield return OnTheTitle();
            Assert.That(PartyHandoff.Began, Is.SameAs(keys));
            Assert.That(Selected, Is.EqualTo(TitleMenu.PlayLabel), "The press that began has taken nothing on the title.");
            Assert.That(StageTravel.IsTravelling, Is.False);
            Assert.That(Title.Pair.Count, Is.EqualTo(1));
            Assert.That(Shows("Start"), Is.True);
            Assert.That(Shows("Key"), Is.False, "The keyboard is player 1's.");

            yield return Hold(pad.startButton, TitlePair.HoldTime + 0.5f);
            Assert.That(Title.Pair.Count, Is.EqualTo(2));
            Assert.That(Title.Pair.Seats[0], Has.Member(keys));
            Assert.That(Title.Pair.Seats[1], Is.EquivalentTo(new InputDevice[] { pad }));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator A_MakesThePadPlayerOne_AndTheKeyboardJoinsWithEnterHeld()
        {
            yield return Load(SceneNames.MainMenu);
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            yield return Tap(pad.buttonSouth);
            yield return OnTheTitle();
            Assert.That(PartyHandoff.Began, Is.SameAs(pad));
            Assert.That(Shows("Key"), Is.True);
            Assert.That(Shows("Start"), Is.False, "There is no other pad.");
            Gamepad other = InputSystem.AddDevice<Gamepad>();
            bool start = false, key = false;
            for (float end = Time.realtimeSinceStartup + 6f; !(start && key) && Time.realtimeSinceStartup < end;)
            {
                yield return null;
                start |= Shows("Start");
                key |= Shows("Key");
            }

            Assert.That(start && key, Is.True, "Both would do now: they take turns.");
            InputSystem.RemoveDevice(other);
            yield return Hold(pad.startButton, TitlePair.HoldTime + 0.5f);
            Assert.That(Title.Pair.Count, Is.EqualTo(1), "Nobody becomes their own partner.");

            EventSystem.current.SetSelectedGameObject(Title.Stack.Current.Find(SettingsPanel.Name).gameObject);
            yield return Tap(keys.enterKey);
            Assert.That(Title.Stack.Current.Name, Is.EqualTo(SettingsPanel.Name), "Let go at once it still takes the line one is on.");
            yield return Tap(keys.escapeKey);
            Assert.That(Title.Stack.Current.Name, Is.EqualTo("Title"));
            Assert.That(Title.Pair.Count, Is.EqualTo(1));

            yield return Hold(keys.enterKey, TitlePair.HoldTime + 0.5f);
            Assert.That(Title.Pair.Count, Is.EqualTo(2));
            Assert.That(Title.Stack.Current.Name, Is.EqualTo("Title"), "Held it takes nothing.");
            yield return Hold(keys.backspaceKey, TitlePair.HoldTime + 0.5f);
            Assert.That(Title.Pair.Count, Is.EqualTo(1), "And steps back.");
            yield return Hold(keys.enterKey, TitlePair.HoldTime + 0.5f);
            Assert.That(Title.Pair.Seats[0], Is.EquivalentTo(new InputDevice[] { pad }));
            Assert.That(Title.Pair.Seats[1], Has.Member(keys));

            yield return IntoTheTrainingGround();
            var party = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(party.Players.Count, Is.EqualTo(2));
            Assert.That(party.Players[0].InputSource.Devices, Has.Member(pad).And.No.Member(keys));
            Assert.That(party.Players[1].InputSource.Devices, Has.Member(keys).And.No.Member(pad));
        }

        /// <summary>N397: at first there is only player 1's mask, however many controllers are on; another comes with whoever holds Start.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator OneMaskAtFirst_AndAnotherOnlyWithWhoeverHoldsTheirButton()
        {
            yield return Load(SceneNames.MainMenu);
            yield return Tap(Gamepad.current.buttonSouth);
            yield return OnTheTitle();
            Assert.That(Masks(), Is.EqualTo(1), "The controller they play with, and a keyboard, bring nobody else.");
            Gamepad other = InputSystem.AddDevice<Gamepad>();
            Gamepad third = InputSystem.AddDevice<Gamepad>();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(Masks(), Is.EqualTo(1), "Nor do two more that are only switched on.");
            Assert.That(Title.Pair.Count, Is.EqualTo(1));

            Press(other.startButton);
            yield return new WaitForSecondsRealtime(TitlePair.HoldTime * 0.5f);
            Assert.That(Masks(), Is.EqualTo(2), "It comes while they hold.");
            Assert.That(Title.Pair.Count, Is.EqualTo(1));
            Release(other.startButton);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(Masks(), Is.EqualTo(1), "Let go too soon it goes again.");
            Assert.That(Title.Pair.Count, Is.EqualTo(1));

            yield return Hold(other.startButton, TitlePair.HoldTime + 0.5f);
            Assert.That(Title.Pair.Count, Is.EqualTo(2));
            Assert.That(Masks(), Is.EqualTo(2));
            InputSystem.RemoveDevice(third);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(Masks(), Is.EqualTo(2), "That one was nobody's.");
            InputSystem.RemoveDevice(other);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(Title.Pair.Count, Is.EqualTo(1));
            Assert.That(Masks(), Is.EqualTo(1), "Its controller is gone, and so is the mask.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator FourWhoHold_ShowFourMasks_AndAFifthChangesNothing()
        {
            yield return Load(SceneNames.MainMenu);
            yield return Tap(Gamepad.current.buttonSouth);
            yield return OnTheTitle();
            for (int player = 2; player <= PlayerDeviceRoster.MaxPlayers; player++)
            {
                // From the third on the controller is nobody's when it comes: player 1 no longer plays alone.
                Gamepad pad = InputSystem.AddDevice<Gamepad>();
                yield return new WaitForSecondsRealtime(0.6f);
                Assert.That(Masks(), Is.EqualTo(player - 1));
                Assert.That(Title.Pair.Count, Is.EqualTo(player - 1));
                yield return Hold(pad.startButton, TitlePair.HoldTime + 0.5f);
                Assert.That(Title.Pair.Count, Is.EqualTo(player));
                Assert.That(Masks(), Is.EqualTo(player));
                Assert.That(Title.Pair.Seats[player - 1], Is.EquivalentTo(new InputDevice[] { pad }));
            }

            Gamepad fifth = InputSystem.AddDevice<Gamepad>();
            yield return Hold(fifth.startButton, TitlePair.HoldTime + 0.5f);
            Assert.That(Masks(), Is.EqualTo(PlayerDeviceRoster.MaxPlayers), "Never more than can play.");
            Assert.That(Title.Pair.Count, Is.EqualTo(PlayerDeviceRoster.MaxPlayers));

            Click(SettingsPanel.Name);
            yield return null;
            var settings = Title.Stack.Current;
            Assert.That(settings.Find("Player 4").gameObject.activeInHierarchy, Is.True, "Each can choose a colour, also who came after the page was made.");
            Assert.That(settings.Find("Player 2").navigation.selectOnDown.name, Is.EqualTo("Player 3"));
            Title.Stack.Back();
            yield return null;
            foreach (Gamepad pad in Gamepad.all.Skip(1).ToArray())
            {
                InputSystem.RemoveDevice(pad);
            }

            Click(SettingsPanel.Name);
            yield return null;
            Assert.That(settings.Find("Player 2").gameObject.activeInHierarchy, Is.False, "Colours only for those who play (N398).");
            Assert.That(settings.Find("Player 1").navigation.selectOnDown.name, Is.EqualTo(SettingsPanel.HintsRow));
        }

        static int Masks()
        {
            int count = 0;
            for (int i = 1; i <= PlayerDeviceRoster.MaxPlayers; i++)
            {
                count += GameObject.Find($"Player {i}") != null ? 1 : 0;
            }

            return count;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator InAStage_WhatPlayerOneBeganWith_StaysTheirs()
        {
            yield return Load(SceneNames.MainMenu);
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            yield return Tap(pad.buttonSouth);
            yield return OnTheTitle();
            yield return IntoTheTrainingGround();
            var party = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(party.Players.Count, Is.EqualTo(1));
            yield return Hold(pad.startButton, 1.2f);
            Assert.That(party.Players.Count, Is.EqualTo(1), "Not with the pad they began with.");
            GamePause.Resume();
            yield return Tap(keys.enterKey);
            Assert.That(party.Players.Count, Is.EqualTo(1), "Pressed only for a moment it brings nobody.");
            yield return Hold(keys.enterKey, 1.3f);
            Assert.That(party.Players.Count, Is.EqualTo(2), "The keyboard is free for somebody else.");
            Assert.That(party.Players[0].InputSource.Devices, Has.Member(pad));
            Assert.That(party.Players[1].InputSource.Devices, Has.Member(keys));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ItIsAskedOnce_AndAgainWhoeverGoesBackToIt()
        {
            yield return Load(SceneNames.MainMenu);
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            yield return Tap(keys.enterKey);
            yield return OnTheTitle();
            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu, LoadSceneMode.Single);
            yield return null;
            Assert.That(Page, Is.Null, "Whoever comes back from a stage isn't asked again.");
            Assert.That(Selected, Is.EqualTo(TitleMenu.PlayLabel));
            yield return Hold(pad.startButton, TitlePair.HoldTime + 0.5f);
            Assert.That(Title.Pair.Seats[0], Has.Member(keys), "Still player 1's.");

            yield return Tap(keys.escapeKey);
            Assert.That(Page, Is.Null, "Two are not taken apart by that.");
            yield return Hold(pad.startButton, TitlePair.HoldTime + 0.5f);
            Assert.That(Title.Pair.Count, Is.EqualTo(1));
            yield return Tap(keys.escapeKey);
            Assert.That(Page, Is.Not.Null, "From the title one goes back to it.");
            yield return Tap(pad.buttonSouth);
            yield return OnTheTitle();
            Assert.That(PartyHandoff.Began, Is.SameAs(pad), "And begins with the other one.");
        }
    }
}
