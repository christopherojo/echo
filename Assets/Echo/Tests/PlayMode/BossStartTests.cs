using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Level;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Story;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>The list of bosses on the testing page: two stand a few steps before the fight, walk on, and it begins. The saved journey never hears of it.</summary>
    public class BossStartTests : HandsOnTests
    {
        /// <summary>Where they walk to from there; the fight begins on the way.</summary>
        static readonly Dictionary<string, Vector2> Towards = new Dictionary<string, Vector2>
        {
            ["Mill Hare"] = new Vector2(13f, 208f), ["Customs Machine"] = new Vector2(12f, 365f), ["Guard-lord"] = new Vector2(24.5f, 434f), ["Mirror Ray"] = new Vector2(6f, 104f),
            ["Belfry Stag"] = new Vector2(13f, 191f), ["Clockhorn Ram"] = new Vector2(30f, 134f), ["Kiln Pangolin"] = new Vector2(-40f, 110f), ["Lantern Heron"] = new Vector2(2f, 164f),
            ["Drum Captain"] = new Vector2(0f, 0f), ["Cablewright"] = new Vector2(0f, 112f), ["Ferry Warden"] = new Vector2(4f, 0f),
            ["The two Hounds"] = new Vector2(4f, 200f), ["Bridge Runner"] = new Vector2(44f, 71f), ["The Double"] = new Vector2(0f, 198f), ["Lantern Keeper"] = new Vector2(0f, 198f),
        };

        static readonly string[] Bosses = BossStart.All.Select(boss => boss.Title).ToArray();

        string _save;
        bool _fights;

        public override void Setup()
        {
            base.Setup();
            _save = Path.Combine(Path.GetTempPath(), $"echo-boss-start-{Guid.NewGuid():N}.json");
            JourneySave.CustomPath = _save;
            JourneySave.DisableDiskIO = false;
            JourneySave.ResetCache();
            _fights = false;
            BossGround.FightStarted += Begun;
        }

        public override void TearDown()
        {
            BossGround.FightStarted -= Begun;
            GamePause.Resume();
            JourneyProgression.Clear();
            JourneySave.CustomPath = null;
            JourneySave.ResetCache();
            JourneyTally.Current = new JourneyTally();
            if (File.Exists(_save))
            {
                File.Delete(_save);
            }

            base.TearDown();
        }

        void Begun() => _fights = true;

        static BossStart The(string title) => BossStart.All.Single(boss => boss.Title == title);

        IEnumerator GoTo(BossStart boss)
        {
            JourneySave.PlayBoss(boss, JourneyProgression.Current);
            PartyHandoff.SetOut(boss.Scene, new IReadOnlyList<InputDevice>[] { new InputDevice[] { InputSystem.GetDevice<Keyboard>() }, new InputDevice[] { InputSystem.GetDevice<Gamepad>() } });
            Assert.That(JourneySave.GoesToCheckpoint, Is.True, "No story on the way.");
            yield return SceneManager.LoadSceneAsync(boss.Scene);
            yield return null;
            Party = Object.FindAnyObjectByType<PlayerJoinManager>();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Two_StandBeforeIt_WalkOn_AndItBegins([ValueSource(nameof(Bosses))] string title)
        {
            BossStart boss = The(title);
            yield return Load(SceneNames.TideLock);
            JourneySave.StartNewJourney();
            JourneySave.RecordStageReached(SceneNames.WarFront, 3, 0);
            string before = JourneySave.Current.ToJson();
            _fights = false;
            yield return GoTo(boss);

            string[] ids = Party.GetComponent<StageWorks>().All.Select(work => work.Key).ToArray();
            foreach (string what in boss.Done)
            {
                Assert.That(ids.Any(id => BossStart.Fits(id, what, out _)), Is.True, $"{title}: nothing there is {what}.");
            }

            yield return For(1.5f);
            Assert.That(Party.Players.Count, Is.EqualTo(2));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(boss.Order), $"{title}: there is ground.");
            foreach (PlayerController player in Party.Players)
            {
                Vector3 off = player.transform.position - boss.Place;
                Assert.That(new Vector2(off.x, off.z).magnitude, Is.LessThan(3f), $"{title}: {State(player)}");
                Assert.That(Mathf.Abs(off.y), Is.LessThan(1f), $"{title}: {State(player)}");
                Assert.That(player.IsGrounded, Is.True, $"{title}: {State(player)}");
                Assert.That(player.Life.Health.Fraction, Is.EqualTo(1f), title);
            }

            // The well stands beside the way and gives both what they need (N392).
            BossWell well = BossWell.Nearest(boss.Place);
            Assert.That(well, Is.Not.Null, $"{title}: no well");
            Vector3 bowl = well.transform.position;
            TestContext.WriteLine($"{title}: the well at {bowl}, {Vector3.Distance(bowl, boss.Place):F1} m from {boss.Place}");
            Assert.That(Vector3.Distance(bowl, boss.Place), Is.LessThan(5.5f), title);
            Assert.That(Physics.Raycast(bowl + new Vector3(0.75f, 1f, 0f), Vector3.down, 1.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), Is.True, $"{title}: it hangs in the air.");
            Put(One, bowl + Vector3.ClampMagnitude(boss.Place - bowl, 1.4f) + Vector3.up * 0.1f);
            yield return For(0.4f);
            foreach (PlayerController player in Party.Players)
            {
                Assert.That(player.Flask.Charges, Is.GreaterThanOrEqualTo(2), $"{title}: {State(player)}");
                EchoCharges echoes = player.GetComponent<EchoCaster>().Charges;
                Assert.That(echoes.Ready, Is.EqualTo(echoes.Max), $"{title}: every echo (N427). {State(player)}");
                Assert.That(player.Life.Health.Fraction, Is.EqualTo(1f), title);
            }

            Assert.That(_fights, Is.False, $"{title}: it waits for them.");
            Assert.That(StoryInterlude.IsShown, Is.False, title);
            Assert.That(JourneyProgression.Current.Level, Is.EqualTo(3), "As the party of the saved journey.");

            float walked = 0f;
            for (; walked < 8f && !Fights(title); walked += Time.deltaTime)
            {
                foreach (PlayerController player in Party.Players)
                {
                    player.Life.Health.Restore();
                }

                Keys.Stick = Way(One, title);
                Pad.Stick = Way(Two, title);
                yield return Frame();
            }

            Keys.Stick = Pad.Stick = Vector2.zero;
            Assert.That(Fights(title), Is.True, $"{title}: it begins. {State(One)} {State(Two)}");
            Assert.That(!_fights || !well.IsFull, Is.True, $"{title}: the well is for before the fight.");
            Assert.That(JourneySave.Current.ToJson(), Is.EqualTo(before), "The saved journey is as it was.");
            TestContext.WriteLine($"{title}: began after {walked:F1} s");
        }

        /// <summary>With Impossible, or if the players want it so, nothing heals before a boss (N401). It counts at once, also in the middle of a stage.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator DryWell_GivesNothing_UntilItIsAllowedAgain()
        {
            DifficultyLevel level = Difficulty.Level;
            bool dry = Difficulty.DryWells;
            try
            {
                BossStart boss = The("Mill Hare");
                yield return Load(SceneNames.TideLock);
                JourneySave.StartNewJourney();
                yield return GoTo(boss);
                Difficulty.Level = DifficultyLevel.Impossible;
                yield return For(1f);
                BossWell well = BossWell.Nearest(boss.Place);
                Assert.That(well, Is.Not.Null);
                One.Drain(One.Life.Health.Max * 0.6f);
                One.Flask.SetCharges(0);
                EchoCharges echoes = One.GetComponent<EchoCaster>().Charges;
                echoes.Restore(0);
                float left = One.Life.Health.Current;
                Vector3 beside = well.transform.position + Vector3.ClampMagnitude(boss.Place - well.transform.position, 1.4f) + Vector3.up * 0.1f;

                yield return Stand("Impossible");
                Difficulty.Level = DifficultyLevel.Evil;
                Difficulty.DryWells = true;
                yield return Stand("Switched off");
                well.ComeToThem();
                yield return Stand("Not even when it comes to them");

                Difficulty.DryWells = false;
                Assert.That(well.IsFull, Is.True);
                yield return For(0.4f);
                Assert.That(One.Life.Health.Fraction, Is.EqualTo(1f));
                Assert.That(One.Flask.Charges, Is.EqualTo(EchoFlaskLink.Load().BossFlasks));
                Assert.That(echoes.Ready, Is.EqualTo(echoes.Max));
                Assert.That(well.transform.Find("Dry").gameObject.activeSelf, Is.False);

                IEnumerator Stand(string when)
                {
                    Put(One, beside);
                    yield return For(0.5f);
                    Assert.That(_fights, Is.False, when);
                    Assert.That(well.IsFull, Is.False, when);
                    Assert.That(well.transform.Find("Dry").gameObject.activeSelf, Is.True, $"{when}: one sees that it is dry.");
                    Assert.That(One.Life.Health.Current, Is.EqualTo(left).Within(0.01f), when);
                    Assert.That(One.Flask.Charges, Is.Zero, when);
                    Assert.That(echoes.Ready, Is.Zero, when);
                }
            }
            finally
            {
                Difficulty.Level = level;
                Difficulty.DryWells = dry;
            }
        }

        static Vector2 Way(PlayerController player, string title)
        {
            Vector2 way = Towards[title] - new Vector2(player.transform.position.x, player.transform.position.z);
            return way.magnitude < 0.5f ? Vector2.zero : way.normalized;
        }

        /// <summary>The runner never begins: it runs, and they are on its bridge.</summary>
        bool Fights(string title) => title == "Bridge Runner"
            ? Party.Players.Any(player => (new Vector2(player.transform.position.x, player.transform.position.z) - new Vector2(52f, 80f)).magnitude < 14.5f)
            : _fights;

        [UnityTest, Timeout(300000)]
        public IEnumerator BeatenByIt_TheyStandBeforeItAgain_AndTheNextStageFromTheListIsTheJourneysAgain()
        {
            yield return Load(SceneNames.TideLock);
            JourneySave.StartNewJourney();
            JourneySave.RecordStageReached(SceneNames.WarFront, 3, 0);
            BossStart boss = The("Clockhorn Ram");
            yield return GoTo(boss);
            yield return For(0.5f);
            Put(One, new Vector3(30f, 13.7f, 130f));
            Put(Two, new Vector3(28f, 13.7f, 130f));
            yield return For(0.5f);
            Assert.That(_fights, Is.True);
            foreach (PlayerController player in Party.Players)
            {
                player.Flask.SetCharges(0);
            }

            for (float t = 0f; t < 4f && Party.Players.Any(player => !player.IsDead); t += Time.deltaTime)
            {
                foreach (PlayerController player in Party.Players.Where(player => !player.IsDead))
                {
                    player.ReceiveHit(new IncomingHit(5000f, Vector3.back, 0f));
                }

                yield return Frame();
            }

            PartyReturn.Here.TryAgain();
            yield return For(0.5f);
            Assert.That(Vector3.Distance(One.transform.position, boss.Place), Is.LessThan(3f), State(One));
            Assert.That(One.Life.Health.Fraction, Is.EqualTo(1f), "Every try at a boss begins whole (N392),");
            Assert.That(One.Flask.Charges, Is.GreaterThanOrEqualTo(2), "and with flasks.");

            JourneyProgression.Current.AddMemory(JourneyProgression.Current.MemoryForNextLevel);
            JourneySave.PlayStage(null);
            Assert.That(JourneyProgression.Current.Level, Is.EqualTo(3), "What they became there was only for that.");
            yield return SceneManager.LoadSceneAsync(SceneNames.BuriedPass);
            yield return null;
            Assert.That(Object.FindAnyObjectByType<PlayerJoinManager>().CameBackTo, Is.Null, "A stage begins at its beginning.");
            Assert.That(JourneySave.Current.SharedLevel, Is.EqualTo(3));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheTestingPage_HasThem_OnTheTitleAndInAStage()
        {
            yield return Load(SceneNames.TideLock);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            Click(pause.Stack, TestingPanel.Name);
            Click(pause.Stack, BossesPanel.Name);
            Assert.That(pause.Stack.Current.Name, Is.EqualTo(BossesPanel.Name));
            foreach (BossStart boss in BossStart.All)
            {
                Assert.That(pause.Stack.Current.Find(boss.Title).interactable, Is.True, boss.Title);
            }

            pause.Close();
            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu);
            yield return null;
            var title = Object.FindAnyObjectByType<TitleMenu>();
            Click(title.Stack, TestingPanel.Name);
            Click(title.Stack, BossesPanel.Name);
            Click(title.Stack, "Mirror Ray");
            for (float end = Time.realtimeSinceStartup + 30f; Time.realtimeSinceStartup < end && (SceneManager.GetActiveScene().name != SceneNames.SaltPans || StageTravel.IsTravelling);)
            {
                Assert.That(StageTravel.Showing, Is.Not.EqualTo(StageTravel.Part.Story), "Straight there.");
                yield return null;
            }

            Party = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(Party.CameBackTo?.Boss, Is.SameAs(The("Mirror Ray")));
            Assert.That(Vector3.Distance(One.transform.position, The("Mirror Ray").Place), Is.LessThan(2f), State(One));
        }

        static void Click(MenuStack stack, string label)
        {
            var button = (Button)stack.Current.Find(label);
            Assert.That(button, Is.Not.Null, $"No '{label}' on {stack.Current.Name}.");
            button.onClick.Invoke();
        }
    }
}
