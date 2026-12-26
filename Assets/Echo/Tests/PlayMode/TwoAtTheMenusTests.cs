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

        IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        static IEnumerator UntilReal(System.Func<bool> done, float maxSeconds, string what)
        {
            for (float end = Time.realtimeSinceStartup + maxSeconds; !done() && Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }

            Assert.That(done(), Is.True, what);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ANewJourney_AsksFirst_AndTheFirstAnswerKeepsTheOldOne()
        {
            JourneySave.RecordStageReached(SceneNames.Highmarch, 7, 0);
            yield return Load(SceneNames.MainMenu);
            var title = Object.FindAnyObjectByType<TitleMenu>();
            Assert.That(Selected, Is.EqualTo(TitleMenu.ContinueLabel));
            Click(title.Stack, TitleMenu.NewJourneyLabel);
            yield return null;
            Assert.That(Selected, Is.EqualTo(TitleMenu.KeepLabel));
            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(title.Stack.Current.Name, Is.EqualTo("Title"));
            Assert.That(JourneySave.Current.CurrentStageScene, Is.EqualTo(SceneNames.Highmarch));
            Assert.That(JourneySave.Current.SharedLevel, Is.EqualTo(7));

            Click(title.Stack, TitleMenu.NewJourneyLabel);
            Click(title.Stack, TitleMenu.BeginLabel);
            Assert.That(JourneySave.Current.SharedLevel, Is.EqualTo(1));
            Assert.That(JourneySave.HasActiveRun, Is.False);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ForSomebodyNew_EverythingIsCleared_ButOnlyAfterAsking()
        {
            JourneySave.RecordStageReached(SceneNames.Highmarch, 7, 0);
            yield return Load(SceneNames.MainMenu);
            var title = Object.FindAnyObjectByType<TitleMenu>();
            Click(title.Stack, LevelsPanel.Name);
            Click(title.Stack, LevelsPanel.ClearLabel);
            yield return null;
            Assert.That(Selected, Is.EqualTo(TitleMenu.KeepAllLabel));
            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(title.Stack.Current.Name, Is.EqualTo(LevelsPanel.Name));
            Assert.That(JourneySave.Current.HasReached(SceneNames.Highmarch), Is.True);

            Click(title.Stack, LevelsPanel.ClearLabel);
            Click(title.Stack, TitleMenu.ClearAllLabel);
            yield return null;
            yield return null;
            Assert.That(JourneySave.Current.HasReached(SceneNames.WarFront), Is.False);
            title = Object.FindAnyObjectByType<TitleMenu>();
            Assert.That(title.Stack.Current.Find(TitleMenu.PlayLabel), Is.Not.Null, "As if nobody had ever played");
            Click(title.Stack, LevelsPanel.Name);
            Assert.That(title.Stack.Current.Find(LevelsPanel.ClearLabel), Is.Null, "Nothing left to clear");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AfterAnEnding_ThereIsNothingToContinue()
        {
            JourneySave.RecordStageReached(SceneNames.OldCapital, 20, 0);
            JourneySave.ContinueJourney(null);
            JourneySave.OnEnding();
            yield return Load(SceneNames.MainMenu);
            var title = Object.FindAnyObjectByType<TitleMenu>();
            Assert.That(title.Stack.Current.Find(TitleMenu.ContinueLabel), Is.Null);
            Assert.That(title.Stack.Current.Find(TitleMenu.PlayLabel), Is.Not.Null);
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
            yield return OnTheWay.GoOn(() => Scene == SceneNames.Training && !StageTravel.IsTravelling, 40f, "In", Keyboard.current, Gamepad.current);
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
            OnTheWay.Set(Gamepad.current, true);
            yield return UntilReal(() => done, 5f, "Both hold");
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

            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(progress.UpgradesFor(1).CountOf(first), Is.EqualTo(1));
            Assert.That(progress.UpgradesFor(0).TotalPicked, Is.Zero, "Not the other's.");
            Assert.That(pause.Stack.Current.Name, Is.EqualTo(UpgradesPanel.Name), "Still there to look at it.");
            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(pause.Stack.Current.Name, Is.Not.EqualTo(UpgradesPanel.Name), "Nothing left to choose: it goes back.");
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
