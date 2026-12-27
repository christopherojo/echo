using System.Collections;
using System.IO;
using System.Linq;
using Echo.Capital;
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
    /// <summary>The page with the three journeys on the title (N280), and the comics seen so far in the pause menu (N278).</summary>
    public class JourneysAndStoryTests : HandsOnTests
    {
        string _save;

        static string Selected => EventSystem.current.currentSelectedGameObject.name;
        static string Scene => SceneManager.GetActiveScene().name;
        static TitleMenu Title => Object.FindAnyObjectByType<TitleMenu>();
        static PauseMenu Pause => Object.FindAnyObjectByType<PauseMenu>();

        public override void Setup()
        {
            base.Setup();
            _save = Path.Combine(Path.GetTempPath(), $"echo-journeys-test-{System.Guid.NewGuid():N}.json");
            JourneySave.CustomPath = _save;
            JourneySave.DisableDiskIO = false;
            JourneySave.ResetCache();
        }

        public override void TearDown()
        {
            string[] files = Enumerable.Range(0, JourneySave.Slots).Select(JourneySave.PathOf).ToArray();
            GamePause.Resume();
            JourneyProgression.Clear();
            JourneySave.CustomPath = null;
            JourneySave.ResetCache();
            JourneyTally.Current = new JourneyTally();
            foreach (string file in files)
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }

            base.TearDown();
        }

        static void Click(MenuStack stack, string label)
        {
            var button = (Button)stack.Current.Find(label);
            Assert.That(button, Is.Not.Null, $"No '{label}' on {stack.Current.Name}.");
            button.onClick.Invoke();
        }

        /// <summary>As in <see cref="TwoAtTheMenusTests"/>: a lost press is made once more.</summary>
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

        static IEnumerator Settle() { yield return new WaitForSecondsRealtime(MenuPair.Settle + 0.1f); }

        static void Travel(int slot, string stage, int level)
        {
            JourneySave.Choose(slot);
            JourneySave.StartNewJourney();
            JourneySave.RecordStageReached(stage, level, 0);
        }

        /// <summary>What is written on a line of the page.</summary>
        static string Words(MenuPanel page, string row) => page.Find(row).GetComponentInChildren<Text>().text;

        // ---- The three journeys ---------------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator WithoutAJourney_PlayBeginsTheFirstOneAtOnce()
        {
            yield return Load(SceneNames.MainMenu);
            Assert.That(Selected, Is.EqualTo(TitleMenu.PlayLabel));
            Assert.That(Title.Stack.Current.Find(JourneysPanel.Name), Is.Null, "There is nothing to choose from.");
            Click(Title.Stack, TitleMenu.PlayLabel);
            Assert.That(JourneySave.Slot, Is.Zero);
            Assert.That(JourneySave.IsOnJourney, Is.True);
            yield return OnTheWay.GoOn(() => Scene == SceneNames.Awakening && !StageTravel.IsTravelling, 60f, "In", Keyboard.current);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ThePage_ShowsWhereEachStands_AndAnEmptyOneBegins()
        {
            Travel(0, SceneNames.Highmarch, 7);
            Travel(2, SceneNames.OldCapital, 20);
            JourneySave.OnEnding(CapitalChoice.PageOf(Side.LetGo));
            JourneySave.Choose(0);
            yield return Load(SceneNames.MainMenu);
            Assert.That(Selected, Is.EqualTo(TitleMenu.ContinueLabel));
            Assert.That(Words(Title.Stack.Current, TitleMenu.ContinueLabel), Does.EndWith(JourneysPanel.RowOf(0)), "It says with which (N297).");
            Click(Title.Stack, JourneysPanel.Name);
            yield return null;
            MenuPanel page = Title.Stack.Current;
            Assert.That(page.Find(JourneysPanel.RowOf(0)).transform.Find(JourneysPanel.LastLabel), Is.Not.Null);
            Assert.That(page.Find(JourneysPanel.RowOf(2)).transform.Find(JourneysPanel.LastLabel), Is.Null, "Only one is the last one.");
            Assert.That(Selected, Is.EqualTo(JourneysPanel.RowOf(0)));
            Assert.That(Words(page, JourneysPanel.RowOf(0)), Is.EqualTo(LevelsPanel.TitleOf(SceneNames.Highmarch)));
            Assert.That(Words(page, JourneysPanel.RowOf(1)), Is.EqualTo(JourneysPanel.EmptyLabel));
            Assert.That(Words(page, JourneysPanel.RowOf(2)), Is.EqualTo(JourneysPanel.FinishedLabel));
            Assert.That(page.Find(JourneysPanel.DeleteOf(1)), Is.Null, "Nothing to delete there.");

            // Down to the empty one, with the keys.
            yield return Tap(Keyboard.current.downArrowKey);
            Assert.That(Selected, Is.EqualTo(JourneysPanel.RowOf(1)));
            yield return Tap(Keyboard.current.spaceKey);
            Assert.That(JourneySave.Slot, Is.EqualTo(1));
            Assert.That(JourneySave.IsOnJourney, Is.True);
            Assert.That(StageTravel.IsTravelling, Is.True);
            Assert.That(JourneySave.Peek(0).CurrentStageScene, Is.EqualTo(SceneNames.Highmarch), "The others wait.");
            Assert.That(JourneySave.Peek(2).Finished, Is.True);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AnotherJourney_IsGoneOnWith_WithWhatItsPartyHad()
        {
            Travel(1, SceneNames.WarFront, 4);
            Travel(0, SceneNames.Highmarch, 7);
            yield return Load(SceneNames.MainMenu);
            Click(Title.Stack, JourneysPanel.Name);
            Click(Title.Stack, JourneysPanel.RowOf(1));
            Assert.That(JourneySave.Slot, Is.EqualTo(1));
            Assert.That(JourneyProgression.Current.Level, Is.EqualTo(4));
            yield return OnTheWay.GoOn(() => Scene == SceneNames.WarFront && !StageTravel.IsTravelling, 60f, "In", Keyboard.current);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Deleting_AsksFirst_AndTheFirstAnswerKeepsIt()
        {
            Travel(1, SceneNames.WarFront, 4);
            Travel(0, SceneNames.Highmarch, 7);
            yield return Load(SceneNames.MainMenu);
            Click(Title.Stack, JourneysPanel.Name);
            yield return null;

            // The way to delete lies right of the journey.
            yield return Tap(Keyboard.current.rightArrowKey);
            Assert.That(Selected, Is.EqualTo(JourneysPanel.DeleteOf(0)));
            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(Selected, Is.EqualTo(TitleMenu.KeepLabel));
            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(Title.Stack.Current.Name, Is.EqualTo(JourneysPanel.Name));
            Assert.That(Selected, Is.EqualTo(JourneysPanel.DeleteOf(0)), "Back where they were.");
            Assert.That(JourneySave.Peek(0).SharedLevel, Is.EqualTo(7));

            Click(Title.Stack, JourneysPanel.DeleteOf(0));
            Click(Title.Stack, TitleMenu.DeleteLabel);
            yield return null;
            Assert.That(Title.Stack.Current.Name, Is.EqualTo(JourneysPanel.Name));
            Assert.That(Words(Title.Stack.Current, JourneysPanel.RowOf(0)), Is.EqualTo(JourneysPanel.EmptyLabel));
            Assert.That(JourneySave.Peek(1).SharedLevel, Is.EqualTo(4), "The other one stays.");
            Title.Stack.Back();
            Assert.That(Title.Stack.Current.Find(TitleMenu.ContinueLabel), Is.Not.Null, "And is what one goes on with now.");
            Assert.That(Words(Title.Stack.Current, TitleMenu.ContinueLabel), Does.EndWith(JourneysPanel.RowOf(1)));
            Assert.That(JourneySave.Slot, Is.EqualTo(1));

            Click(Title.Stack, JourneysPanel.Name);
            Click(Title.Stack, JourneysPanel.DeleteOf(1));
            Click(Title.Stack, TitleMenu.DeleteLabel);
            yield return null;
            Title.Stack.Back();
            Assert.That(Title.Stack.Current.First.name, Is.EqualTo(TitleMenu.PlayLabel), "As if nobody had ever played.");
            Assert.That(JourneySave.Slot, Is.Zero);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AfterAnEnding_ThereIsNothingToContinue_AndItIsOnlyBegunAnewAfterAsking()
        {
            Travel(0, SceneNames.OldCapital, 20);
            JourneySave.OnEnding();
            yield return Load(SceneNames.MainMenu);
            Assert.That(Title.Stack.Current.Find(TitleMenu.ContinueLabel), Is.Null);
            Assert.That(Selected, Is.EqualTo(JourneysPanel.Name));
            Click(Title.Stack, JourneysPanel.Name);
            Click(Title.Stack, JourneysPanel.RowOf(0));
            yield return null;
            Assert.That(Selected, Is.EqualTo(TitleMenu.KeepLabel));
            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(JourneySave.Current.Finished, Is.True);
            Assert.That(Selected, Is.EqualTo(JourneysPanel.RowOf(0)));

            Click(Title.Stack, JourneysPanel.RowOf(0));
            Click(Title.Stack, TitleMenu.BeginLabel);
            Assert.That(JourneySave.Current.Finished, Is.False);
            Assert.That(JourneySave.Current.SharedLevel, Is.EqualTo(1));
            Assert.That(JourneySave.Current.HasReached(SceneNames.OldCapital), Is.True, "What was reached stays open.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TwoOnThePage_EachHaveTheirOwnFlower_AndStayAfterOneIsDeleted()
        {
            Travel(1, SceneNames.WarFront, 4);
            Travel(0, SceneNames.Highmarch, 7);
            yield return Load(SceneNames.MainMenu);
            Press(Gamepad.current.startButton);
            yield return new WaitForSecondsRealtime(TitlePair.HoldTime + 0.8f);
            Release(Gamepad.current.startButton);
            yield return null;
            Assert.That(Title.Pair.Count, Is.EqualTo(2));

            Click(Title.Stack, JourneysPanel.Name);
            yield return Settle();
            yield return Tap(Gamepad.current.dpad.down);
            yield return Tap(Gamepad.current.dpad.right);
            Assert.That(Title.Stack.At(0).name, Is.EqualTo(JourneysPanel.RowOf(0)));
            Assert.That(Title.Stack.At(1).name, Is.EqualTo(JourneysPanel.DeleteOf(1)));
            yield return Tap(Gamepad.current.buttonSouth);
            Assert.That(Title.Stack.At(0).name, Is.EqualTo(TitleMenu.KeepLabel), "Whoever presses first decides.");
            Assert.That(Title.Stack.At(1).name, Is.EqualTo(TitleMenu.KeepLabel));
            yield return Settle();
            yield return Tap(Gamepad.current.dpad.down);
            yield return Tap(Gamepad.current.buttonSouth);
            yield return null;
            Assert.That(JourneySave.Peek(1).IsUsed, Is.False);
            Assert.That(Title.Stack.Current.Name, Is.EqualTo(JourneysPanel.Name));
            Assert.That(Title.Pair.Count, Is.EqualTo(2), "Nobody has to step in again.");
            Title.Stack.Back();
            yield return null;
            GameObject second = GameObject.Find("Player 2");
            Assert.That(second != null && second.activeInHierarchy, Is.True, "Their masks came along to the new page.");
        }

        // ---- The comics -----------------------------------------------------------------------------------------------------

        /// <summary>Pauses in Awakening and looks at its comic again.</summary>
        IEnumerator ReadTheFirst()
        {
            Pause.Open();
            Click(Pause.Stack, StoriesPanel.Name);
            yield return null;
            Assert.That(Selected, Is.EqualTo(LevelsPanel.TitleOf(SceneNames.Awakening)));
            Click(Pause.Stack, LevelsPanel.TitleOf(SceneNames.Awakening));
            yield return UntilReal(() => Pause.Story != null && Pause.Story.Story != null, 10f, "The page");
            yield return Settle();
        }

        void AssertBackOnTheList()
        {
            Assert.That(Pause.IsOpen, Is.True);
            Assert.That(Pause.Stack.Current.Name, Is.EqualTo(StoriesPanel.Name));
            Assert.That(Selected, Is.EqualTo(LevelsPanel.TitleOf(SceneNames.Awakening)));
            Assert.That(Object.FindAnyObjectByType<StoryPagePlayer>(), Is.Null, "Nothing of it is left.");
            Assert.That(Time.timeScale, Is.Zero);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheList_HasTheStagesOfTheJourney_AndNoOthers()
        {
            Travel(0, SceneNames.Awakening, 1);
            JourneySave.RecordStageReached(SceneNames.WarFront, 2, 0);
            JourneySave.RecordStageReached(SceneNames.SaltPans, 4, 0);
            JourneySave.Current.Reach(SceneNames.Fenlight);
            JourneySave.PlayStage(null);
            yield return Load(SceneNames.Awakening);
            Pause.Open();
            Click(Pause.Stack, StoriesPanel.Name);
            string[] rows = Pause.Stack.Current.Items.Select(item => item.name).ToArray();
            Assert.That(rows, Is.EqualTo(new[] { "Awakening", "War Front and Saltcoast", "The Salt Pans", "Back" }));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AComic_IsReadPanelByPanel_AndLeadsBackToTheList()
        {
            yield return Load(SceneNames.Awakening);
            Vector3 stands = One.transform.position;
            yield return ReadTheFirst();
            StoryPagePlayer story = Pause.Story.Story;
            (int page, int shown) before = (story.Clock.Page, story.Clock.Shown);
            yield return Tap(Keyboard.current.spaceKey);
            Assert.That((story.Clock.Page, story.Clock.Shown) != before || story.Clock.Turn > 0f, Is.True, "A press brings the next one.");
            Assert.That(Time.timeScale, Is.Zero);
            for (int i = 0; i < 120 && !story.Clock.AtEnd; i++)
            {
                yield return Tap(i % 2 == 0 ? Keyboard.current.jKey : Gamepad.current.buttonSouth);
                yield return new WaitForSecondsRealtime(0.1f);
            }

            Assert.That(story.Clock.AtEnd, Is.True);
            yield return UntilReal(() => Pause.Story.AtEnd, 5f, "It has been read");
            yield return Tap(Keyboard.current.enterKey);
            yield return UntilReal(() => Pause.Story == null, 5f, "It goes");
            yield return null;
            AssertBackOnTheList();
            Assert.That(Vector3.Distance(One.transform.position, stands), Is.LessThan(0.05f), "Nothing went on in the stage.");
            Assert.That(One.IsAttacking, Is.False);

            yield return Tap(Keyboard.current.escapeKey);
            Assert.That(Pause.Stack.Current.Name, Is.EqualTo("Paused"), "The menu hears again.");
            Assert.That(Selected, Is.EqualTo(StoriesPanel.Name));
            Pause.Close();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator GoingBack_ClosesTheComic_AndOnlyThat([Values("Esc", "K", "B")] string with)
        {
            yield return Load(SceneNames.Awakening);
            yield return ReadTheFirst();
            yield return Tap(with == "Esc" ? Keyboard.current.escapeKey : with == "K" ? (ButtonControl)Keyboard.current.kKey : Gamepad.current.buttonEast);
            yield return UntilReal(() => Pause.Story == null, 5f, "It goes");
            yield return null;
            AssertBackOnTheList();
            Pause.Close();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Start_ClosesMenuAndComic()
        {
            yield return Load(SceneNames.Awakening);
            yield return ReadTheFirst();
            yield return Tap(Gamepad.current.startButton);
            yield return null;
            Assert.That(Pause.IsOpen, Is.False);
            Assert.That(Pause.Story == null, Is.True);
            Assert.That(Object.FindAnyObjectByType<StoryPagePlayer>(), Is.Null);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(EventSystem.current, Is.Not.Null);

            Pause.Open();
            yield return null;
            Assert.That(Selected, Is.EqualTo("Resume"));
            Pause.Close();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WithTwo_EitherMayPress_AndTheMenuIsStillBothOfTheirs()
        {
            yield return Load(SceneNames.Awakening);
            yield return Join();
            yield return ReadTheFirst();
            StoryPagePlayer story = Pause.Story.Story;
            for (int i = 0; i < 120 && !story.Clock.AtEnd; i++)
            {
                yield return Tap(i % 2 == 0 ? Keyboard.current.spaceKey : Gamepad.current.buttonSouth);
                yield return new WaitForSecondsRealtime(0.1f);
            }

            yield return UntilReal(() => Pause.Story.AtEnd, 5f, "It has been read");
            yield return Tap(Gamepad.current.buttonSouth);
            // The other one a moment later: that press was for the comic as well.
            yield return Tap(Keyboard.current.spaceKey);
            yield return UntilReal(() => Pause.Story == null, 5f, "It goes");
            yield return null;
            AssertBackOnTheList();
            yield return Settle();
            Assert.That(Pause.Story == null, Is.True, "Nobody has opened it again.");
            Assert.That(EventSystem.current.sendNavigationEvents, Is.False, "Each still has a flower of their own.");
            yield return Tap(Gamepad.current.buttonEast);
            Assert.That(Pause.Stack.Current.Name, Is.EqualTo("Paused"));
            Pause.Close();
            yield return null;
            Assert.That(EventSystem.current.sendNavigationEvents, Is.True, "Other pages listen to every device again.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator StartWithTwo_GivesTheInputBackToEverybody()
        {
            yield return Load(SceneNames.Awakening);
            yield return Join();
            yield return ReadTheFirst();
            yield return Tap(Gamepad.current.startButton);
            yield return null;
            Assert.That(Pause.IsOpen, Is.False);
            Assert.That(EventSystem.current.sendNavigationEvents, Is.True);
        }
    }
}
