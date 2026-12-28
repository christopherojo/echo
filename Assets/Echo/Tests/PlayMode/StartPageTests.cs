using System.Collections;
using System.IO;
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
            yield return OnTheWay.GoOn(() => SceneManager.GetActiveScene().name == SceneNames.Training && !StageTravel.IsTravelling, 40f, "In",
                Title.Pair.Count > 1 ? new InputDevice[] { Gamepad.current, Keyboard.current } : new InputDevice[] { Gamepad.current });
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
