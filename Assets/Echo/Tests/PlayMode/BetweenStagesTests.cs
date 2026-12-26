using System.Collections;
using Echo.Audio;
using Echo.Capital;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.Story;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The pages between two stages: the comparison, readying up, the story, and who may end them.</summary>
    public class BetweenStagesTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;

        static string Scene => SceneManager.GetActiveScene().name;

        public override void Setup()
        {
            base.Setup();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        public override void TearDown()
        {
            StageTravel.Abandon();
            PartyHandoff.Clear();
            base.TearDown();
        }

        IEnumerator Load(string scene)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
        }

        IEnumerator Join()
        {
            // Under load a single test event can get lost: ask again.
            for (int i = 0; i < 4 && _manager.Players.Count < 2; i++)
            {
                Press(_gamepad.startButton);
                yield return new WaitForSecondsRealtime(1f);
                Release(_gamepad.startButton);
                yield return null;
            }

            Assert.That(_manager.Players.Count, Is.EqualTo(2));
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float maxSeconds, string what)
        {
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (!condition() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, () => $"{what} [scene {Scene}, {StageTravel.Showing}]");
        }

        /// <summary>Everybody stands in the way out of the salt pans, and the comparison asks them.</summary>
        IEnumerator LeaveTheSaltPans(bool two)
        {
            yield return Load(SceneNames.SaltPans);
            if (two)
            {
                yield return Join();
            }

            Vector3 way = Object.FindAnyObjectByType<StageExit>().transform.position + Vector3.up * 6f;
            foreach (PlayerController player in _manager.Players)
            {
                player.PlaceAt(way);
            }

            yield return WaitUntil(() => StageTravel.Ready != null, 8f, "The comparison asks");
            Assert.That(StageTravel.Showing, Is.EqualTo(StageTravel.Part.Comparison));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Together_NothingGoesOnByItself_OneIsNotEnough_ItCanBeTakenBack_BothGoOn()
        {
            yield return LeaveTheSaltPans(two: true);
            _manager.Players[0].Life.Health.Set(41f);
            yield return new WaitForSecondsRealtime(30f);
            Assert.That(StageTravel.Showing, Is.EqualTo(StageTravel.Part.Comparison), "Nobody ready: it waits.");

            yield return OnTheWay.Tap(_gamepad);
            Assert.That(StageTravel.Ready.IsReady(1), Is.True, "Their own button.");
            Assert.That(StageTravel.Ready.IsReady(0), Is.False, "And only theirs.");
            yield return new WaitForSecondsRealtime(3f);
            Assert.That(StageTravel.Showing, Is.EqualTo(StageTravel.Part.Comparison), "One of two: it waits.");

            yield return OnTheWay.Tap(_gamepad);
            Assert.That(StageTravel.Ready.IsReady(1), Is.False, "Taken back.");
            yield return OnTheWay.Tap(_keyboard);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(StageTravel.Showing, Is.EqualTo(StageTravel.Part.Comparison));
            Assert.That(Scene, Is.EqualTo(SceneNames.SaltPans));

            yield return OnTheWay.GoOn(() => Scene == SceneNames.Greenwood && !StageTravel.IsTravelling, 40f, "Both ready: on to Greenwood", _keyboard, _gamepad);
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            Assert.That(_manager.Players[0].Life.Health.Current, Is.EqualTo(_manager.Players[0].Life.Health.Max), "Every stage begins with full health (D74).");
            Assert.That(_manager.Players[0].InputSource.Devices, Is.EquivalentTo(new InputDevice[] { _keyboard }));
            Assert.That(_manager.Players[1].InputSource.Devices, Is.EquivalentTo(new InputDevice[] { _gamepad }));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(Object.FindAnyObjectByType<StageExit>().NextScene, Is.EqualTo(SceneNames.Highmarch), "And from there up the mountain.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Together_APadPulledOutOnThePage_HoldsNobodyUp()
        {
            yield return LeaveTheSaltPans(two: true);
            yield return OnTheWay.Tap(_keyboard);
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(StageTravel.Showing, Is.EqualTo(StageTravel.Part.Comparison));
            InputSystem.RemoveDevice(_gamepad);
            yield return OnTheWay.GoOn(() => Scene == SceneNames.Greenwood && !StageTravel.IsTravelling, 40f, "On without the pad", _keyboard);
            Assert.That(Object.FindAnyObjectByType<PlayerJoinManager>().Players.Count, Is.EqualTo(2), "They come along; the pad may come back.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Alone_AHeldButtonDoesNotCount_OnePressIsEnough()
        {
            yield return Load(SceneNames.SaltPans);
            OnTheWay.Set(_gamepad, true);
            yield return null;
            _manager.Players[0].PlaceAt(Object.FindAnyObjectByType<StageExit>().transform.position + Vector3.up * 6f);
            yield return WaitUntil(() => StageTravel.Ready != null, 8f, "The comparison asks");
            yield return new WaitForSecondsRealtime(2f);
            Assert.That(StageTravel.Ready.IsReady(0), Is.False, "Held since before.");
            OnTheWay.Set(_gamepad, false);
            yield return null;
            yield return null;
            Assert.That(StageTravel.Ready.IsReady(0), Is.False, "Nor does letting go.");
            yield return OnTheWay.Tap(_keyboard);
            yield return WaitUntil(() => StageTravel.Showing > StageTravel.Part.Comparison, 15f, "One press");
            yield return OnTheWay.GoOn(() => Scene == SceneNames.Greenwood && !StageTravel.IsTravelling, 40f, "Into Greenwood", _keyboard);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator FromTheTitle_TheStoryComesFirst_APressBringsTheNextPanel_AndTheEndAsks()
        {
            yield return Load(SceneNames.MainMenu);
            StageTravel.Enter(SceneNames.Awakening);
            yield return WaitUntil(() => StageTravel.Showing == StageTravel.Part.Story, 15f, "The story");
            StoryClock clock = Object.FindAnyObjectByType<StoryPagePlayer>().Clock;
            for (int presses = 0; !clock.AtEnd && presses < 40; presses++)
            {
                int page = clock.Page;
                int before = clock.Shown;
                yield return OnTheWay.Tap(presses % 2 == 0 ? (InputDevice)_keyboard : _gamepad);
                Assert.That(clock.Shown > before || clock.Turn > 0f || clock.Page > page, Is.True, $"Page {page}, panel {before}: the next comes at once.");
                yield return WaitUntil(() => clock.Turn <= 0f, 2f, "Turned");
            }

            Assert.That(clock.AtEnd, Is.True);
            yield return new WaitForSecondsRealtime(6f);
            Assert.That(Scene, Is.EqualTo(SceneNames.MainMenu), "The last page stays.");
            yield return OnTheWay.Tap(_gamepad);
            yield return WaitUntil(() => Scene == SceneNames.Awakening && !StageTravel.IsTravelling, 25f, "In");
            Assert.That(Object.FindAnyObjectByType<PlayerJoinManager>().Players.Count, Is.EqualTo(1));
            Assert.That(PartyHandoff.Current, Is.Null, "A new party.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator LoadedDirectly_AStageShowsNoPage()
        {
            yield return Load(SceneNames.Awakening);
            Assert.That(StageTravel.IsTravelling, Is.False);
            Assert.That(Object.FindAnyObjectByType<StoryPagePlayer>(), Is.Null);
            Assert.That(Object.FindAnyObjectByType<StageSummaryPanel>(), Is.Null);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AnotherSceneLoadedMeanwhile_EndsTheJourney_AndTimeRunsOn()
        {
            yield return Load(SceneNames.Awakening);
            Assert.That(StageTravel.Begin(ScriptableObject.CreateInstance<StageTravelConfig>(), _manager, SceneNames.WarFront, 0), Is.True);
            yield return WaitUntil(() => Time.timeScale == 0f, 3f, "The stage behind stands still");
            yield return SceneManager.LoadSceneAsync(SceneNames.Arena, LoadSceneMode.Single);
            yield return null;
            yield return null;
            Assert.That(StageTravel.IsTravelling, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator AtTheEndOfTheRoad_TheLastPagesLeadBackToTheTitle()
        {
            yield return Load(SceneNames.OldCapital);
            Assert.That(Object.FindAnyObjectByType<StageExit>(), Is.Null, "There is nowhere left to go");
            var isle = Object.FindAnyObjectByType<CapitalIsle>();
            for (int i = 0; i < 3; i++)
            {
                isle.LoosenNext();
            }

            yield return WaitUntil(() => isle.IsDown, 20f, "The isle is down");
            var choice = Object.FindAnyObjectByType<CapitalChoice>();
            choice.Open();
            _manager.Players[0].PlaceAt(choice.PlaceOf(Side.LetGo) + Vector3.up * 0.1f);
            yield return new WaitForSeconds(0.5f);
            for (float t = 0f; t < 9f && !choice.Choice.IsMade; t += Time.deltaTime)
            {
                // Pressed anew now and then: at first the crown is still being shown to them, and that press counts for nothing.
                OnTheWay.Set(_keyboard, t % 3f < 2.7f);
                yield return null;
            }

            OnTheWay.Set(_keyboard, false);
            Assert.That(choice.Choice.IsMade, Is.True, "Alone, one's own sign is enough");
            yield return WaitUntil(() => StageTravel.Showing == StageTravel.Part.Story, 15f, "How it ended");
            yield return OnTheWay.GoOn(() => StageTravel.Showing == StageTravel.Part.Comparison && StageTravel.Ready != null, 40f, "The stage", _keyboard);
            yield return OnTheWay.GoOn(() => StageTravel.Showing == StageTravel.Part.Journey, 20f, "The whole journey", _keyboard);
            Assert.That(JourneyTally.Current.Of(SceneNames.OldCapital), Is.Not.Null, "The last stage counts too.");
            yield return OnTheWay.GoOn(() => StageTravel.Showing == StageTravel.Part.Credits, 20f, "The credits", _keyboard);
            Assert.That(Object.FindAnyObjectByType<CreditsPage>(), Is.Not.Null);
            var music = Object.FindAnyObjectByType<MusicRig>();
            yield return WaitUntil(() => music.State.ToTrack == MusicTrack.Credits, 5f, "Their own music");
            Assert.That(music.State.FromTrack, Is.EqualTo(MusicTrack.None), "And nothing else under it.");
            var page = Object.FindAnyObjectByType<CreditsPage>();
            float until = Time.realtimeSinceStartup + 20f;
            while (page.PicturesUp == 0 && Time.realtimeSinceStartup < until)
            {
                // Every press makes them go faster; only holding leaves.
                yield return OnTheWay.Tap(_keyboard);
            }

            Assert.That(page.PicturesUp, Is.GreaterThan(0), "The story passes beside the names.");
            Assert.That(StageTravel.Showing, Is.EqualTo(StageTravel.Part.Credits));
            yield return OnTheWay.GoOn(() => Scene == SceneNames.MainMenu && !StageTravel.IsTravelling, 40f, "Back at the title", _keyboard);
            Assert.That(Object.FindAnyObjectByType<TitleMenu>(), Is.Not.Null);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(PartyHandoff.Current, Is.Null);
        }
    }
}
