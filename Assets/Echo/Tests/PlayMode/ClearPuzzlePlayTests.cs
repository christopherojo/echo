using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Awakening;
using Echo.Bosses;
using Echo.Capital;
using Echo.Combat;
using Echo.Greenwood;
using Echo.Level;
using Echo.Menus;
using Echo.Mile;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Tutorial;
using Echo.Valley;
using Echo.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// "Clear next puzzle" on the testing page (N376), stage by stage: the party stands where the stage begins and presses it again and
    /// again. Each riddle is solved in its turn, nobody is moved, in the end the way to the boss is open, and the save has all of it.
    /// </summary>
    public class ClearPuzzlePlayTests : HandsOnTests
    {
        const int Level = 6;

        string _save;

        public override void Setup()
        {
            base.Setup();
            _save = Path.Combine(Path.GetTempPath(), $"echo-clear-puzzle-{Guid.NewGuid():N}.json");
            JourneySave.CustomPath = _save;
            JourneySave.DisableDiskIO = false;
            JourneySave.ResetCache();
        }

        public override void TearDown()
        {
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

        // ---- What every stage goes through ------------------------------------------------------------------------------

        static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsSortMode.None);
        static T The<T>() where T : Object => Object.FindAnyObjectByType<T>();

        /// <summary>The names of those that don't hold, or null if all do.</summary>
        static string Without(params (bool holds, string what)[] all)
        {
            string[] missing = all.Where(one => !one.holds).Select(one => one.what).ToArray();
            return missing.Length == 0 ? null : string.Join(", ", missing);
        }

        IEnumerator Enter(string scene, int players)
        {
            JourneySave.ContinueJourney(JourneyProgression.Current);
            PartyHandoff.SetOut(scene, players < 2 ? null
                : new IReadOnlyList<InputDevice>[] { new InputDevice[] { InputSystem.GetDevice<Keyboard>() }, new InputDevice[] { InputSystem.GetDevice<Gamepad>() } });
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            Party = The<PlayerJoinManager>();
            Assert.That(Party.Players.Count, Is.EqualTo(players), scene);
        }

        /// <summary>They stand at the beginning of the stage and have a checkpoint there, so that what they do is saved.</summary>
        IEnumerator Begin(string scene, int players)
        {
            // The first time the hands are plugged in as well.
            yield return Load(SceneNames.TideLock);
            JourneySave.StartNewJourney();
            JourneySave.RecordStageReached(scene, Level, 0);
            yield return Enter(scene, players);
            Vector3 begins = Party.SpawnPosition;
            var opening = The<AwakeningDirector>();
            if (opening != null)
            {
                opening.SetDone(1);
                begins = AssetDatabase.LoadAssetAtPath<AwakeningConfig>("Assets/Echo/Config/Awakening.asset").LandingCheckpoint;
            }

            Party.SetCheckpoint(begins, 0);
            if (opening != null)
            {
                Party.StandAtCheckpoint();
            }

            TestingCheats.ForBoth(one => one.Invincible = true);
            yield return For(1.5f);
            yield return Until(() => !GamePause.IsPaused && Party.Players.All(player => player.IsGrounded), 10f, $"{scene}: they stand there");
        }

        /// <summary>As with the finger: pause, the testing page, the button.</summary>
        static void Press()
        {
            var pause = The<PauseMenu>();
            pause.Open();
            Click(pause, TestingPanel.Name);
            Assert.That(pause.Stack.Current.Find(TestingPanel.NoPuzzleLabel).gameObject.activeSelf, Is.False);
            Click(pause, TestingPanel.ClearPuzzleLabel);
            Assert.That(GamePause.IsPaused, Is.False, "The menu is closed: they see what happens.");
        }

        static void Click(PauseMenu pause, string label)
        {
            var button = (Button)pause.Stack.Current.Find(label);
            Assert.That(button, Is.Not.Null, $"No '{label}' on {pause.Stack.Current.Name}.");
            Assert.That(button.gameObject.activeSelf && button.interactable, Is.True, label);
            button.onClick.Invoke();
        }

        /// <summary>The button says that there is nothing left.</summary>
        static void SaysNothingIsLeft(string scene)
        {
            var pause = The<PauseMenu>();
            pause.Open();
            Click(pause, TestingPanel.Name);
            var none = (Button)pause.Stack.Current.Find(TestingPanel.NoPuzzleLabel);
            Assert.That(none.gameObject.activeSelf, Is.True, scene);
            Assert.That(none.interactable, Is.False, scene);
            Assert.That(pause.Stack.Current.Find(TestingPanel.ClearPuzzleLabel).gameObject.activeSelf, Is.False, scene);
            pause.Close();
        }

        void HaveStayed(IReadOnlyList<Vector3> stood, string after)
        {
            for (int i = 0; i < stood.Count; i++)
            {
                Assert.That(Party.Players[i].IsDead, Is.False, after);
                Assert.That(Vector3.Distance(Party.Players[i].transform.position, stood[i]), Is.LessThan(1f), $"Nobody is moved by {after}: {State(Party.Players[i])}");
            }
        }

        /// <param name="shut">What still bars the way to the boss; null once it is open.</param>
        /// <param name="inOrder">The kinds of riddles, one after the other.</param>
        /// <param name="sideBySideFrom">From this one on the order is theirs to choose.</param>
        IEnumerator ClearAll(string scene, int players, Func<string> shut, string[] inOrder, int sideBySideFrom = int.MaxValue)
        {
            yield return Begin(scene, players);
            Vector3[] stood = Party.Players.Select(player => player.transform.position).ToArray();
            int[] flasks = Party.Players.Select(player => player.Flask.Charges).ToArray();
            Riddles riddles = Riddles.Of(Party);
            Assert.That(shut(), Is.Not.Null, $"{scene}: the way is barred at first.");

            var cleared = new List<IRiddle>();
            for (IRiddle next = riddles.Next(); next != null; next = riddles.Next())
            {
                string name = $"{scene}: {next.GetType().Name} at {next.Place}";
                Assert.That(cleared, Has.No.Member(next), $"{name} was cleared before.");
                Press();
                yield return Until(() => next.IsSolved, 0.5f, $"{name} is solved");
                cleared.Add(next);
                HaveStayed(stood, name);
                yield return For(1f);
                HaveStayed(stood, name);
            }

            // The tutorial's winch over the brook stands wherever its builder puts it.
            string[] kinds = cleared.Where(riddle => !(riddle is BridgeWinch)).Select(riddle => riddle.GetType().Name).ToArray();
            Assert.That(kinds.Take(sideBySideFrom), Is.EqualTo(inOrder.Take(sideBySideFrom)), scene);
            Assert.That(kinds.Skip(sideBySideFrom), Is.EquivalentTo(inOrder.Skip(sideBySideFrom)), scene);

            yield return UntilOpen(shut, scene);
            HaveStayed(stood, scene);
            for (int i = 0; i < flasks.Length; i++)
            {
                Assert.That(Party.Players[i].Flask.Charges, Is.GreaterThanOrEqualTo(flasks[i]), "Nothing is lost.");
            }

            SaysNothingIsLeft(scene);
            yield return Frame();
            yield return Frame();
            IsSaved(scene, cleared);
            yield return GoesOn(scene, players, shut);
        }

        IEnumerator UntilOpen(Func<string> shut, string where)
        {
            for (float t = 0f; t < 40f && shut() != null; t += Time.deltaTime)
            {
                yield return Frame();
            }

            Assert.That(shut(), Is.Null, $"{where}: the way is open.");
        }

        /// <summary>From the file, as after a restart.</summary>
        static void IsSaved(string scene, IEnumerable<IRiddle> cleared)
        {
            JourneySave.ResetCache();
            SavedCheckpoint checkpoint = JourneySave.Current.Checkpoint;
            Assert.That(checkpoint.IsWhole, Is.True, scene);
            foreach (IRiddle riddle in cleared)
            {
                // A lesson is kept by the one who gives them all.
                object keeps = riddle is LessonRiddle ? The<TutorialDirector>() : (object)riddle;
                KeyValuePair<string, IStageWork> work = The<StageWorks>().All.First(one => ReferenceEquals(one.Value, keeps));
                SavedWork saved = checkpoint.Works.FirstOrDefault(one => one.Id == work.Key);
                Assert.That(saved, Is.Not.Null, $"{scene}: {work.Key} is in the save.");
                Assert.That(saved.Done, Is.EqualTo(work.Value.Done), $"{scene}: {work.Key} is saved as far as it is done.");
            }
        }

        /// <summary>They leave the game and come back: everything is still open.</summary>
        IEnumerator GoesOn(string scene, int players, Func<string> shut)
        {
            JourneyProgression.Clear();
            PartyHandoff.Clear();
            yield return Enter(scene, players);
            Assert.That(Party.CameBackTo, Is.Not.Null, scene);
            yield return For(0.5f);
            yield return UntilOpen(shut, $"{scene}, after Continue");
            Assert.That(Riddles.Of(Party).Next(), Is.Null, $"{scene}, after Continue: nothing is left to work out.");
        }

        // ---- The stages ---------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(600000)]
        public IEnumerator Awakening([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.Awakening, players, () => Without(
                (All<WayBarrier>().All(one => one.IsBroken), "barrier"),
                (TutorialProgress.Practised.All(The<TutorialDirector>().Progress.IsSeamOpen), "lesson"),
                (All<EchoGate>().All(one => one.IsOpen), "gate of the echo"),
                (!The<FirstUpgrade>().Gate.activeSelf, "mist"),
                (All<BridgeWinch>().All(one => one.IsOut), "bridge over the brook")),
                new[] { nameof(WayBarrier), nameof(LessonRiddle), nameof(LessonRiddle), nameof(LessonRiddle), nameof(WayBarrier), nameof(WayBarrier), nameof(EchoGate), nameof(FirstUpgrade) });
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator WarFront_AndTheTideLock([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.WarFront, players, () => Without(
                (All<MoveDoor>().All(one => one.WayClear), "move door"),
                (The<WarFront>().Ended && The<WarFront>().Left <= 0f, "charges"),
                (The<TideLock>().WayClear, "lock")),
                new[] { nameof(MoveDoor), nameof(WarFront), nameof(TideLock) });
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SaltPans([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.SaltPans, players, () => Without(
                (All<MoveDoor>().All(one => one.WayClear), "move door"),
                (The<SealedGate>().IsOpen, "seals"),
                (The<SealedGate>().GetComponentsInChildren<LiftGate>().All(one => one.WayClear), "sealed gate")),
                new[] { nameof(MoveDoor), nameof(BellSeal), nameof(LeverSeal), nameof(ValveSeal) }, sideBySideFrom: 1);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Greenwood([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.Greenwood, players, () => Without(
                (All<MoveDoor>().All(one => one.WayClear), "move door"),
                (All<TimberGate>().All(one => one.IsOpen), "hall gate"),
                (All<LiftSnag>().All(one => one.IsFree), "lift"),
                (All<RingedTree>().All(one => one.IsDown), "cedar")),
                new[] { nameof(MoveDoor), nameof(Timber), nameof(LiftSnag), nameof(Timber) });
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Highmarch([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.Highmarch, players, () => Without(
                (All<MoveDoor>().All(one => one.WayClear), "move door"),
                (All<Winch>().All(one => one.IsTurned), "winch"),
                (All<HeavyGate>().All(one => one.WayClear), "great gate")),
                new[] { nameof(MoveDoor), nameof(Winch) });
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator BuriedPass([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.BuriedPass, players, () => Without(
                (The<GaleWagon>().IsThrough, "snow")),
                new[] { nameof(GaleWagon) });
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TangledMile([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.TangledMile, players, () => Without(
                (All<EchoLesson>().All(one => one.Way.IsOpen), "lesson"),
                (The<SealGate>().IsOpen, "gate of the seals")),
                new[] { nameof(EchoLesson), nameof(EchoLesson), nameof(EchoLesson), nameof(EchoLesson), nameof(SealGate) });
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Ashforge([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.Ashforge, players, () => Without(
                (All<HandWheel>().All(one => one.IsSolved), "quay main"),
                (The<SlagField>().Work.Sealed, "slag"),
                (The<CastingYard>().Ring.IsCast, "casting"),
                (The<CastGear>().IsSeated && The<CastGear>().BarsOpen, "gear"),
                (The<Hoist>().Ride.Phase != HoistPhase.Idle, "hoist")),
                new[] { nameof(HandWheel), nameof(SlagField), nameof(CastingYard), nameof(CastGear) });
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator LastSpan([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.LastSpan, players, () => Without(
                (All<RunawayWinch>().All(one => one.IsSolved), "winch"),
                (All<HangingBridge>().Length > 1 && All<HangingBridge>().All(one => one.IsUp), "bridges")),
                new[] { nameof(HangingBridge), nameof(RunawayWinch) });
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Fenlight([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.Fenlight, players, () => Without(
                (All<DryReeds>().All(one => one.IsGone), "reeds"),
                (The<Lagoon>().Work.IsHigh, "lagoon"),
                (The<LanternTown>().IsBridged, "footbridge"),
                (The<LanternTown>().IsOpen, "town gate")),
                new[] { nameof(DryReeds), nameof(FireSpot), nameof(FireSpot), nameof(Lagoon), nameof(FireSpot) });
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator LostValley([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.LostValley, players, () => Without(
                (The<ValleyMorning>().Morning.Finished, "homes"),
                (Enumerable.Range(0, Arches).All(arch => The<ValleyMorning>().Morning.Arch(arch) >= 1f), "bridge")),
                new[] { nameof(MarketHome), nameof(MillHome), nameof(WashingHome) }, sideBySideFrom: 0);
        }

        static int Arches => new SerializedObject(The<ValleyMorning>()).FindProperty("_arches").arraySize;

        [UnityTest, Timeout(600000)]
        public IEnumerator OldCapital([Values(1, 2)] int players)
        {
            yield return ClearAll(SceneNames.OldCapital, players, () => Without(
                (All<PanBridge>().All(one => one.Lies), "bridge of the scales"),
                (The<CapitalIsle>().IsDown, "isle")),
                new[] { nameof(CapitalScales), nameof(BridgeRunner), nameof(CapitalHand) });
        }

        /// <summary>Two stages are a fight and nothing else: the button says so from the start.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WhereNothingIsToBeWorkedOut_TheButtonSaysSo([Values(SceneNames.MusterGround, SceneNames.FenFerry)] string scene)
        {
            yield return Begin(scene, 1);
            Assert.That(Riddles.Of(Party).Next(), Is.Null);
            SaysNothingIsLeft(scene);
        }

        // ---- In the middle of it --------------------------------------------------------------------------------------------

        [UnityTest, Timeout(600000)]
        public IEnumerator ThePole_GoesUp_OutOfTheirHands()
        {
            yield return Begin(SceneNames.LostValley, 2);
            SendGuardsAway();
            var washing = The<WashingHome>();
            Put(One, washing.HandAt(0));
            Put(Two, washing.HandAt(1));
            yield return Until(() => washing.Bearers == 2, 3f, "Both take it up");
            Vector3[] stood = { One.transform.position, Two.transform.position };
            washing.Solve();
            Assert.That(washing.Bearers, Is.Zero);
            Assert.That(One.Load, Is.Null);
            Assert.That(Two.Load, Is.Null);
            HaveStayed(stood, "the pole");
            yield return Until(() => washing.Stands, 5f, "It stands");
            Assert.That(The<ValleyMorning>().Morning.IsAtRest(1), Is.True);
            HaveStayed(stood, "the pole");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheCrank_GoesHome_AndTheWheelBringsUpWhoeverHadIt()
        {
            yield return Begin(SceneNames.LostValley, 2);
            SendGuardsAway();
            var mill = The<MillHome>();
            Put(Two, mill.Crank.Position + new Vector3(0.7f, 0.3f, 0f));
            yield return Until(() => mill.Crank.Bearer == Two, 3f, "They take it up");
            mill.Solve();
            Assert.That(mill.Crank.Bearer, Is.Null);
            Assert.That(Two.Load, Is.Null);
            Assert.That(mill.Crank.IsHome, Is.True);
            Assert.That(The<ValleyMorning>().Morning.IsAtRest(0), Is.True);
            yield return Until(() => !mill.Wheel.Throws, 10f, "It turns gently");
            yield return For(1f);
            Assert.That(mill.Wheel.Throws, Is.False, "And for good, with nobody at the brake.");
        }

        /// <summary>A place in the lagoon's bed where one can stand while the water is low, and that the high water covers.</summary>
        static Vector3 InTheBed(Lagoon lagoon)
        {
            for (float z = 40f; z <= 140f; z += 2f)
            {
                for (float x = -44f; x <= 44f; x += 2f)
                {
                    if (IsFlat(new Vector3(x, 12f, z), out Vector3 ground) && ground.y < -1.2f && !lagoon.IsUnder(ground + Vector3.down * 0.3f))
                    {
                        return ground;
                    }
                }
            }

            Assert.Fail("Nowhere in the bed can one stand.");
            return default;
        }

        static bool IsFlat(Vector3 above, out Vector3 ground)
        {
            ground = default;
            for (int i = 0; i < 5; i++)
            {
                Vector3 aside = i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.8f;
                if (!Physics.Raycast(above + aside, Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore)
                    || hit.normal.y < 0.9f || i > 0 && Mathf.Abs(hit.point.y - ground.y) > 0.3f)
                {
                    return false;
                }

                ground = i == 0 ? hit.point : ground;
            }

            return true;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheLagoon_WaitsForWhoeverIsDownThere()
        {
            yield return Begin(SceneNames.Fenlight, 1);
            SendGuardsAway();
            var lagoon = The<Lagoon>();
            Vector3 dry = One.transform.position;
            Put(One, InTheBed(lagoon));
            yield return For(0.5f);
            Vector3 low = One.transform.position;
            Assert.That(lagoon.Falls(One), Is.Zero, State(One));
            lagoon.Solve();
            SendGuardsAway();
            yield return For(6f);
            Assert.That(lagoon.Falls(One), Is.Zero, "The water doesn't take them.");
            Assert.That(Vector3.Distance(One.transform.position, low), Is.LessThan(1f), State(One));
            Assert.That(lagoon.Work.IsHigh, Is.False);
            Put(One, dry);
            yield return Until(() => lagoon.Work.IsHigh, 20f, "It rises once they are out");
            Assert.That(lagoon.Falls(One), Is.Zero);
        }
    }
}
