using System.Collections.Generic;
using System.Linq;
using Echo.CameraRig;
using Echo.Echoes;
using Echo.Editor;
using Echo.Menus;
using Echo.Mile;
using Echo.Player;
using Echo.Progression;
using Echo.Training;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Tangled Mile: its lessons, its court and the race for the medals, as plain logic and as its layout says.</summary>
    public sealed class TangledMileTests
    {
        const float Step = 0.02f;

        // ---- The lessons -------------------------------------------------------------------------------------------------

        [Test]
        public void ALesson_OnlyGoesForward_AndASavePutsItWhereItWas()
        {
            var lesson = new LessonState();
            Assert.That(lesson.Phase, Is.EqualTo(LessonPhase.Closed));
            Assert.That(lesson.Teach(), Is.True);
            Assert.That(lesson.Teach(), Is.False, "Once.");
            lesson.Tick(0.5f);
            Assert.That(lesson.Since, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(lesson.Solve(), Is.True);
            Assert.That(lesson.Teach(), Is.False, "It doesn't go back.");
            Assert.That(lesson.Phase, Is.EqualTo(LessonPhase.Solved));

            var kept = new LessonState();
            kept.PutAt((int)LessonPhase.Taught);
            Assert.That(kept.Phase, Is.EqualTo(LessonPhase.Taught));
            Assert.That(kept.Since, Is.GreaterThan(60f), "Without its scene.");
            Assert.That(new LessonState().Solve(), Is.True, "Whoever helps them may solve one nobody came to.");
        }

        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(4, 2)]
        public void AWay_OpensAfterTheFirstTwo_OrTheOneWhoPlaysAlone(int playing, int needed)
        {
            var crossing = new CrossingState(25f);
            for (int i = 0; i < needed; i++)
            {
                Assert.That(crossing.Tick(1f, playing), Is.False, $"{i} are over.");
                crossing.Cross(i);
                crossing.Cross(i);
            }

            Assert.That(crossing.Crossed, Is.EqualTo(needed), "Nobody counts twice.");
            Assert.That(crossing.Tick(Step, playing), Is.True);
            Assert.That(crossing.IsOpen, Is.True);
        }

        [Test]
        public void AWay_OpensForWhoeverCant_AfterAWhile_ButNotBeforeAnybodyIsOver()
        {
            var crossing = new CrossingState(25f);
            Assert.That(crossing.Tick(100f, 2), Is.False);
            crossing.Cross(1);
            Assert.That(crossing.Tick(24f, 2), Is.False);
            Assert.That(crossing.Tick(2f, 2), Is.True);
        }

        [Test]
        public void TheSnatchersOfTheLesson_SnapTwice_AndARollDoesNotLastUntilTheSecond()
        {
            var config = ScriptableObject.CreateInstance<TangledMileConfig>();
            var movement = ScriptableObject.CreateInstance<MovementConfig>();
            try
            {
                var state = new SnatcherState(2, config.SnapsAfter, config.SnapsAgainAfter, config.SnatcherRests, config.HoldsEcho);
                var bites = new List<float>();
                for (float t = 0f; t < 0.8f; t += Step)
                {
                    state.Tick(Step, inside: true, echo: false);
                    if (state.Bites)
                    {
                        bites.Add(t);
                    }
                }

                Assert.That(bites, Has.Count.EqualTo(2));
                Assert.That(bites[0], Is.LessThan(movement.RollDuration));
                Assert.That(bites[1], Is.GreaterThan(movement.RollDuration), "Whoever rolls in with the first step is up again.");
                Assert.That(state.IsBarred, Is.True, "Even between two snaps nobody gets through.");
            }
            finally
            {
                Object.DestroyImmediate(config);
                Object.DestroyImmediate(movement);
            }
        }

        [Test]
        public void TheSnatchers_HoldAnEcho_AndNobodyIsShutInBetweenThem()
        {
            var state = new SnatcherState(2, 0.24f, 0.2f, 0.5f, 4f);
            Assert.That(state.Tick(Step, inside: true, echo: true), Is.True);
            Assert.That(state.IsBarred, Is.False);
            Assert.That(state.HoldLeft, Is.EqualTo(4f).Within(0.001f));
            Assert.That(state.Tick(3.9f, inside: true, echo: true), Is.False, "They have one already.");
            Assert.That(state.Tick(1f, inside: true, echo: false), Is.False);
            Assert.That(state.IsBarred, Is.False, "Somebody is still on the way through.");
            state.Tick(Step, inside: false, echo: false);
            Assert.That(state.IsBarred, Is.True);
            state.LetGo();
            state.Tick(1f, inside: true, echo: false);
            Assert.That(state.IsBarred || state.Bites, Is.False, "For good.");
        }

        [Test]
        public void TheKnotOfTheLesson_OnlyBreaksUnderABladeAnEchoHasStruck()
        {
            var knot = new KnotState(tough: 0f, after: 0f);
            for (int i = 0; i < 40; i++)
            {
                Assert.That(knot.Strike(struckByEcho: false, heavy: true), Is.EqualTo(KnotBlow.Bends));
            }

            Assert.That(knot.Strike(struckByEcho: true, heavy: true), Is.EqualTo(KnotBlow.Breaks));
            Assert.That(knot.Tick(1000f, inTheWay: false), Is.False, "It stays broken.");
            Assert.That(knot.Strike(struckByEcho: true, heavy: true), Is.EqualTo(KnotBlow.None));
        }

        [Test]
        public void TheKnotOfTheCourse_CostsTime_AndGrowsAgain_ButNotIntoSomebody()
        {
            var knot = new KnotState(tough: 9f, after: 5f);
            Assert.That(knot.Strike(false, heavy: true), Is.EqualTo(KnotBlow.Bends));
            Assert.That(knot.Strike(false, heavy: true), Is.EqualTo(KnotBlow.Bends));
            Assert.That(knot.Strike(false, heavy: false), Is.EqualTo(KnotBlow.Bends));
            Assert.That(knot.Strike(false, heavy: true), Is.EqualTo(KnotBlow.Breaks));
            Assert.That(knot.Tick(6f, inTheWay: true), Is.False);
            Assert.That(knot.Tick(Step, inTheWay: false), Is.True);
            Assert.That(knot.IsBroken, Is.False);
            Assert.That(knot.Cut, Is.Zero, "All of it has grown again.");
            Assert.That(knot.Strike(struckByEcho: true, heavy: true), Is.EqualTo(KnotBlow.Breaks));
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void OneHammerHeld_IsNotEnough(bool own, bool echo)
        {
            var hammers = new HammerState(1.5f, 1f);
            Strike(hammers);
            Assert.That(hammers.Land(own, echo), Is.False);
            hammers.Tick(1.1f, somebody: false);
            Assert.That(hammers.Phase, Is.EqualTo(HammerPhase.Hanging), "They go back and wait.");
            Strike(hammers);
            Assert.That(hammers.Land(own: true, echo: true), Is.True);
            hammers.Tick(10f, somebody: true);
            Assert.That(hammers.Phase, Is.EqualTo(HammerPhase.Held), "They stay up.");
            Assert.That(hammers.Strikes, Is.False);
        }

        static void Strike(HammerState hammers)
        {
            hammers.Tick(Step, somebody: true);
            Assert.That(hammers.Phase, Is.EqualTo(HammerPhase.Raising));
            // Whoever steps off in the last moment is missed, but it strikes.
            float warned = 0f;
            while (!hammers.Strikes)
            {
                warned += Step;
                hammers.Tick(Step, somebody: false);
            }

            Assert.That(warned, Is.GreaterThan(0.6f), "The warning.");
        }

        [Test]
        public void TheCourt_CallsTwice_AndWaitsForTheLights()
        {
            var court = new CourtState(2.5f);
            Assert.That(court.Tick(1f, somebodyIn: false, beaten: false, lights: 0), Is.EqualTo(CourtStep.None));
            Assert.That(court.Tick(Step, true, false, 0), Is.EqualTo(CourtStep.CallFirst));
            Assert.That(court.Tick(1f, true, false, 0), Is.EqualTo(CourtStep.None));
            Assert.That(court.Tick(1f, true, true, 0), Is.EqualTo(CourtStep.None), "A breath first.");
            Assert.That(court.Tick(3f, false, true, 0), Is.EqualTo(CourtStep.CallSecond));
            Assert.That(court.Tick(1f, true, true, 1), Is.EqualTo(CourtStep.None), "One light still burns.");
            court.GoBack();
            Assert.That(court.IsFighting, Is.False);
            Assert.That(court.Tick(Step, true, false, 0), Is.EqualTo(CourtStep.CallFirst), "From the start.");
            court.Tick(Step, true, true, 0);
            court.Tick(3f, true, true, 0);
            Assert.That(court.Tick(Step, true, true, 0), Is.EqualTo(CourtStep.Opens));
            court.GoBack();
            Assert.That(court.IsOpen, Is.True, "It stays open, whatever happens later.");
        }

        // ---- The start and the medals ------------------------------------------------------------------------------------

        [Test]
        public void TheLamps_LightOneAfterTheOther_AndGoOutIfSomebodySteps()
        {
            var lamps = new StartLamps(0.75f);
            Assert.That(lamps.Tick(5f, everybody: false), Is.EqualTo(LampStep.None));
            Assert.That(lamps.Tick(0.7f, true), Is.EqualTo(LampStep.None));
            Assert.That(lamps.Tick(0.1f, true), Is.EqualTo(LampStep.Lit));
            Assert.That(lamps.Tick(0.75f, true), Is.EqualTo(LampStep.Lit));
            Assert.That(lamps.Tick(Step, false), Is.EqualTo(LampStep.Out));
            Assert.That(lamps.Lit, Is.Zero);
            for (int i = 1; i <= StartLamps.Count; i++)
            {
                Assert.That(lamps.Tick(0.76f, true), Is.EqualTo(LampStep.Lit));
                Assert.That(lamps.Lit, Is.EqualTo(i));
            }

            Assert.That(lamps.Tick(0.76f, true), Is.EqualTo(LampStep.Go));
            Assert.That(lamps.Lit, Is.Zero);
        }

        [Test]
        public void TheMedals_AreThoseOfTheDesign_AndATimeOnTheLineCounts()
        {
            var config = ScriptableObject.CreateInstance<TangledMileConfig>();
            try
            {
                MedalTimes medals = config.Medals();
                Assert.That(medals.For(33f), Is.EqualTo(CourseMedal.Gold));
                Assert.That(medals.For(33.1f), Is.EqualTo(CourseMedal.Silver));
                Assert.That(medals.For(40.1f), Is.EqualTo(CourseMedal.Bronze));
                Assert.That(medals.For(50f), Is.EqualTo(CourseMedal.Bronze));
                Assert.That(medals.For(50.1f), Is.EqualTo(CourseMedal.None));
                Assert.That(config.LongestRun, Is.GreaterThan(50f * 1.4f), "Nobody is called back who could still win bronze.");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Bronze_GrowsAfterTheThirdMiss_ByEightInAHundred_UpToForty_AndTheOthersStay()
        {
            var medals = new MedalTimes(50f, 40f, 33f, 3, 0.08f, 0.4f);
            float[] expected = { 50f, 50f, 50f, 54f, 58f, 62f, 66f, 70f, 70f, 70f };
            for (int missed = 0; missed < expected.Length; missed++)
            {
                Assert.That(medals.Bronze, Is.EqualTo(expected[missed]).Within(0.01f), $"{missed} missed");
                Assert.That(medals.Of(CourseMedal.Silver), Is.EqualTo(40f));
                Assert.That(medals.Of(CourseMedal.Gold), Is.EqualTo(33f));
                medals.Miss();
            }

            Assert.That(medals.For(69f), Is.EqualTo(CourseMedal.Bronze));
        }

        [Test]
        public void TheCourier_RunsForTheNextBetterMedal()
        {
            Assert.That(MedalTimes.After(CourseMedal.None), Is.EqualTo(CourseMedal.Bronze));
            Assert.That(MedalTimes.After(CourseMedal.Bronze), Is.EqualTo(CourseMedal.Silver));
            Assert.That(MedalTimes.After(CourseMedal.Silver), Is.EqualTo(CourseMedal.Gold));
            Assert.That(MedalTimes.After(CourseMedal.Gold), Is.EqualTo(CourseMedal.Gold));
        }

        [Test]
        public void TheSeals_KeepWhoWonThem_AndAreSavedInOneNumber()
        {
            var board = new SealBoard();
            Assert.That(board.Win(CourseMedal.None, 0), Is.Zero);
            Assert.That(board.IsOpen, Is.False);
            Assert.That(board.Win(CourseMedal.Bronze, 3), Is.EqualTo(1));
            Assert.That(board.IsOpen, Is.True);
            Assert.That(board.Win(CourseMedal.Gold, 1), Is.EqualTo(2), "Gold counts for silver, too.");
            Assert.That(board.Win(CourseMedal.Silver, 2), Is.Zero, "Whoever was first stays.");

            var kept = new SealBoard();
            kept.PutAt(board.Done);
            Assert.That(kept.IsOpen, Is.True);
            Assert.That(kept.Best, Is.EqualTo(CourseMedal.Gold));
            Assert.That(new[] { CourseMedal.Bronze, CourseMedal.Silver, CourseMedal.Gold }.Select(kept.WinnerOf), Is.EqualTo(new[] { 3, 1, 1 }));

            var opened = new SealBoard();
            opened.Open();
            kept.PutAt(opened.Done);
            Assert.That(kept.IsOpen, Is.True);
            Assert.That(kept.Best, Is.EqualTo(CourseMedal.None), "Opened for them, not won.");
        }

        [Test]
        public void WhoeverRingsFirst_HasWon_IfSomebodyRanAgainstThem()
        {
            var ledger = new RaceLedger();
            ledger.Begin(1);
            Assert.That(ledger.Ring(0), Is.EqualTo(1));
            Assert.That(ledger.First, Is.EqualTo(-1), "Nobody to win against.");
            ledger.Begin(3);
            Assert.That(ledger.Ring(2), Is.EqualTo(1));
            Assert.That(ledger.Ring(0), Is.EqualTo(2));
            Assert.That(ledger.First, Is.EqualTo(2));
            ledger.Begin(2);
            Assert.That(ledger.First, Is.EqualTo(-1), "A new race.");
            ledger.Ring(2);
            Assert.That(ledger.WinsOf(2), Is.EqualTo(2));
            Assert.That(ledger.WinsOf(0), Is.Zero);
            Assert.That(ledger.Races, Is.EqualTo(3));
        }

        [Test]
        public void TheBeat_HasOneVoiceMoreForEachMedal_FromTheNextBarOn()
        {
            var beat = new CourseBeat();
            int step = 0;
            int After(int steps, int voices)
            {
                // Forty steps are one bar of 1.9 s.
                for (int i = 0; i < steps; i++, step++)
                {
                    beat.Tick(0.047f, step / 40f / CourseBeat.Bars % 1f, voices);
                }

                int heard = 0;
                for (int i = 0; i < CourseBeat.Voices; i++)
                {
                    heard |= beat.Of(i) >= 1f ? 1 << i : 0;
                }

                return heard;
            }

            Assert.That(beat.IsSilent, Is.True);
            beat.Begin();
            Assert.That(After(37, 4), Is.EqualTo(0b0001), "It begins with one.");
            Assert.That(After(3, 2), Is.EqualTo(0b0011), "There on the first stroke of the bar.");
            Assert.That(After(37, 4), Is.EqualTo(0b0011), "Not within a bar.");
            Assert.That(After(3, 4), Is.EqualTo(0b1111));
            Assert.That(After(37, 1), Is.EqualTo(0b1111));
            Assert.That(After(13, 1), Is.EqualTo(0b0001));
            Assert.That(beat.Of(3), Is.Zero);
            beat.End();
            After(40, 4);
            Assert.That(beat.IsSilent, Is.True);
        }

        // ---- The records -------------------------------------------------------------------------------------------------

        [Test]
        public void TheMilesRecords_LieUnderTheirOwnKey_AndOldTrainingRecordsReadAsBefore()
        {
            Assert.That(CourseRecords.MileKey, Is.Not.EqualTo(CourseRecords.TrainingKey));
            Assert.That(CourseRecords.TrainingKey, Is.EqualTo("Echo.TrainingCourse"));
            CourseRecords old = CourseRecords.From("{\"Best\":[31.5,0,44.25,0]}");
            Assert.That(old.Best[0], Is.EqualTo(31.5f));
            Assert.That(old.Best[2], Is.EqualTo(44.25f));
            Assert.That(old.Medal, Is.Zero);

            var records = new CourseRecords();
            Assert.That(records.Enter(1, 47f), Is.True);
            Assert.That(records.EnterMedal((int)CourseMedal.Silver), Is.True);
            Assert.That(records.EnterMedal((int)CourseMedal.Bronze), Is.False);
            CourseRecords read = CourseRecords.From(records.ToJson());
            Assert.That(read.Medal, Is.EqualTo((int)CourseMedal.Silver));
            Assert.That(read.Best[1], Is.EqualTo(47f));
            Assert.That(CourseRecords.From("{\"Best\":[],\"Medal\":99}").Medal, Is.EqualTo(3));
        }

        // ---- A run -------------------------------------------------------------------------------------------------------

        static readonly Vector3[] Places = { Vector3.zero, new Vector3(-10f, 0f, 0f), new Vector3(-20f, 0f, 0f), new Vector3(-30f, 0f, 0f), new Vector3(-40f, 0f, 0f) };

        [Test]
        public void ARace_StartsForAllAtOnce_AndNotWithAStep()
        {
            var run = new CourseRun(Places, 2f, 20f, 5f, startsTogether: true);
            Assert.That(run.Begin(), Is.False, "They aren't in the gate.");
            run.Tick(Step, Places[0], true, inGate: true, beyond: false);
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Ready));
            Assert.That(run.Begin(), Is.True);
            run.Tick(0.5f, Places[0], true, inGate: true, beyond: false);
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Running), "Whoever is slow to leave runs all the same.");
            Assert.That(run.Time, Is.EqualTo(0.5f).Within(0.001f));
            run.Tick(Step, new Vector3(-4f, 0f, 0f), true, inGate: false, beyond: true);
            run.Tick(Step, Places[0], true, inGate: true, beyond: false);
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Ready), "Back in the gate they begin anew.");
        }

        [Test]
        public void PlacesMayBeJumpedOver_ButNotTheWholeCourse()
        {
            var run = new CourseRun(Places, 2f, 200f, 5f, startsTogether: true, mayMiss: 1);
            run.Tick(Step, Places[0], true, inGate: true, beyond: false);
            run.Begin();
            Assert.That(run.Tick(Step, Places[4], true, inGate: false, beyond: true), Is.False);
            Assert.That(run.Finish(), Is.False);
            Assert.That(run.Tick(Step, Places[2], true, inGate: false, beyond: true), Is.True);
            Assert.That(run.Reached, Is.EqualTo(2));
            Assert.That(run.Tick(Step, Places[4], true, inGate: false, beyond: true), Is.True);
            Assert.That(run.Finish(), Is.True);
        }

        [Test]
        public void OnABranch_OneComesBackToThatBranch_UntilTheWaysMeet()
        {
            var aside = new Vector3(-15f, 0f, 8f);
            var run = new CourseRun(Places, 2f, 200f, 5f, startsTogether: true, mayMiss: 0, new[] { new CourseRest { After = 1, At = aside } });
            run.Tick(Step, Places[0], true, inGate: true, beyond: false);
            run.Begin();
            run.Tick(Step, aside, true, inGate: false, beyond: true);
            Assert.That(run.Back, Is.EqualTo(Places[0]), "It lies after the first place.");
            run.Tick(Step, Places[1], true, inGate: false, beyond: true);
            run.Tick(Step, aside, grounded: false, inGate: false, beyond: true);
            Assert.That(run.Back, Is.EqualTo(Places[1]), "They only flew over it.");
            run.Tick(Step, aside, true, inGate: false, beyond: true);
            Assert.That(run.Back, Is.EqualTo(aside));
            run.Tick(Step, Places[2], true, inGate: false, beyond: true);
            Assert.That(run.Back, Is.EqualTo(Places[2]));
        }

        // ---- The courier -------------------------------------------------------------------------------------------------

        [Test]
        public void TheCourier_RunsAtWhateverPaceTheMedalAsks()
        {
            var path = new CourierPath(new[]
            {
                new CourierKey { At = Vector3.zero, Time = 0f, Move = CourierMove.Run },
                new CourierKey { At = new Vector3(0f, 0f, 14f), Time = 2f, Move = CourierMove.Pushed },
                new CourierKey { At = new Vector3(0f, 1f, 20f), Time = 3f, Move = CourierMove.Strike },
                new CourierKey { At = new Vector3(0f, 1f, 20f), Time = 4f, Move = CourierMove.Stand },
            });
            Assert.That(path.Whole, Is.EqualTo(4f));
            Assert.That(path.At(10f, 40f).At.z, Is.EqualTo(7f).Within(0.01f), "Ten times as slow, and a quarter of its time has gone.");
            CourierPose leap = path.At(25f, 40f);
            Assert.That(leap.Move, Is.EqualTo(CourierMove.Pushed));
            Assert.That(leap.At.y, Is.GreaterThan(2f), "In the air.");
            Assert.That(path.At(35f, 40f).Move, Is.EqualTo(CourierMove.Strike));
            Assert.That(path.At(35f, 40f).Way, Is.EqualTo(Vector3.forward), "It looks on.");
            Assert.That(path.At(40f, 40f).At, Is.EqualTo(new Vector3(0f, 1f, 20f)));
            float share = path.ShareAt(new Vector3(1f, 0f, 7f));
            Assert.That(share, Is.EqualTo(0.25f).Within(0.01f));
            Assert.That(path.ShareAt(Vector3.zero, share), Is.EqualTo(share), "Never back.");
        }

        [Test]
        public void TheCouriersRun_IsMadeOfTheCourse_AndFastEnoughForGold()
        {
            MileLayout layout = MileLayout.Load();
            CourierKey[] keys = TangledMileSceneBuilder.CourseRoute(layout.course).Keys(6.4f);
            var path = new CourierPath(keys);
            Assert.That(path.Whole, Is.InRange(22f, 33f), "A courier is at least as fast as gold.");
            Assert.That(keys.Count(key => key.Move == CourierMove.Roll), Is.EqualTo(layout.course.snatchers.Length));
            Assert.That(keys.Count(key => key.Move == CourierMove.Strike), Is.EqualTo(1));
            Assert.That(keys.Count(key => key.Move == CourierMove.Pushed), Is.GreaterThanOrEqualTo(4));
            foreach (MileLayout.CoursePlace place in layout.course.places.Where(one => one.@short))
            {
                Assert.That(keys.Min(key => Vector3.Distance(key.At, place.at.At)), Is.LessThan(5f), place.name);
            }

            Assert.That(Vector3.Distance(path.At(path.Whole).At, layout.course.bell.at.At), Is.LessThan(3f), "To the bell.");
        }

        // ---- The layout --------------------------------------------------------------------------------------------------

        [TestCase(true)]
        [TestCase(false)]
        public void BothWaysOfTheFork_LeadToTheBell(bool isShort)
        {
            MileLayout.Course course = MileLayout.Load().course;
            var config = ScriptableObject.CreateInstance<TangledMileConfig>();
            try
            {
                MileLayout.CoursePlace[] shared = course.places.Where(one => one.@short && one.@long).ToArray();
                var run = new CourseRun(shared.Select(one => one.at.At).ToArray(), config.PlaceReach, config.StrayFrom, config.StrayTime, startsTogether: true, config.PlacesMissed);
                run.Tick(Step, shared[0].at.At, true, inGate: true, beyond: false);
                run.Begin();
                Vector3[] way = MileLayout.All(isShort ? course.ways.@short : course.ways.@long);
                int places = 0;
                for (int i = 1; i < way.Length; i++)
                {
                    for (float t = 0f; t < 1f; t += 0.1f)
                    {
                        places += run.Tick(0.06f, Vector3.Lerp(way[i - 1], way[i], t), true, inGate: false, beyond: true) ? 1 : 0;
                        Assert.That(run.Phase, Is.EqualTo(CoursePhase.Running), $"Lost at {way[i]}");
                    }
                }

                Assert.That(places, Is.EqualTo(shared.Length - 1), "Every place counts.");
                Assert.That(run.Finish(), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void TheFork_HasPlacesOfItsOwn_OnBothWays()
        {
            MileLayout.CoursePlace[] places = MileLayout.Load().course.places;
            Assert.That(places.Count(one => one.@short && !one.@long), Is.GreaterThan(0));
            Assert.That(places.Count(one => one.@long && !one.@short), Is.GreaterThan(0));
            Assert.That(places.Count(one => one.name == "fork"), Is.EqualTo(1));
        }

        /// <summary>Whoever goes through one of the court's ways, however far at its side, has passed the checkpoint there.</summary>
        [Test]
        public void NobodyGetsPastACheckpoint_AtTheCourtsWays()
        {
            MileLayout layout = MileLayout.Load();
            MileLayout.Rest court = layout.checkpoints.Single(one => one.name == "Court"), start = layout.checkpoints.Single(one => one.name == "Start");
            Covers(layout.court.ways.@in, court.area.at.At, court.area.radius);
            Covers(layout.court.ways.on, start.area.at.At, TangledMileSceneBuilder.StartReach);
            Assert.That(Vector3.Distance(layout.hammers.gate.at.At, court.area.at.At), Is.GreaterThan(court.area.radius), "Not before the hammers' gate.");

            static void Covers(MileLayout.Thing way, Vector3 middle, float reach)
            {
                for (float aside = -0.5f; aside <= 0.5f; aside += 0.05f)
                {
                    Vector3 at = way.at.At + Quaternion.Euler(0f, way.yaw, 0f) * Vector3.right * (way.wide * aside) - middle;
                    Assert.That(new Vector2(at.x, at.z).magnitude, Is.LessThan(reach), $"{aside:P0} beside the middle of the way at {way.at.At}");
                }
            }
        }

        /// <summary>While the court is shut whoever is beyond its ways is brought in, and nobody else: nobody is moved for standing in a corner.</summary>
        [Test]
        public void OnlyWhoeverIsInOneOfTheCourtsWays_IsOutside()
        {
            MileLayout layout = MileLayout.Load();
            MileLayout.Court court = layout.court;
            bool InOne(Vector3 at) => InWay(court.ways.on, 0f, at) || InWay(court.ways.@in, 180f, at);
            bool InWay(MileLayout.Thing way, float turned, Vector3 at) =>
                PostCourt.IsInWay(at, way.at.At, Quaternion.Euler(0f, way.yaw + turned, 0f) * Vector3.forward, way.wide);

            foreach (Vector3 inside in court.foes_from.Select(one => one.at.At).Concat(court.foes_stand.Select(one => one.At)).Append(court.middle.At).Append(layout.checkpoints[1].at.At))
            {
                Assert.That(InOne(inside), Is.False, $"{inside} is in the court.");
            }

            foreach (Vector3 outside in new[] { court.ways.on.at.At, court.ways.@in.at.At, layout.hammers.gate.at.At, new Vector3(24f, 8.4f, 34f) })
            {
                Assert.That(InOne(outside), Is.True, $"{outside} is not.");
            }
        }

        /// <summary>After a lost try they get up beside the court's checkpoint, pushed apart a little, and have time there; but nobody comes in past the fight.</summary>
        [Test]
        public void TheFight_BeginsOnTheWayIn_ButNotWhereTheyCameBackTo()
        {
            MileLayout layout = MileLayout.Load();
            MileLayout.Court court = layout.court;
            Vector3 back = layout.checkpoints.Single(one => one.name == "Court").at.At;
            bool Begins(Vector3 at) => PostCourt.Begins(at, court.begins.at.At, court.begins.radius, back);

            for (int turn = 0; turn < 360; turn += 15)
            {
                Assert.That(Begins(back + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * 2f), Is.False, $"{turn} degrees beside the checkpoint");
            }

            Assert.That(Begins(court.begins.at.At), Is.True);
            Assert.That(Begins(court.ways.@in.at.At), Is.False, "Not before they are in.");
            foreach (Vector3 from in new[] { court.ways.@in.at.At, back })
            {
                Assert.That(Enumerable.Range(0, 40).Any(i => Begins(Vector3.Lerp(from, court.begins.at.At, i * 0.025f) + Vector3.up * 0.05f)), Is.True, $"On the way from {from}");
            }
        }

        /// <summary>A view over a whole stretch of the way: all of it up to its edge, and less and less beyond that.</summary>
        [Test]
        public void AViewOverAStretch_IsWholeAllOverIt()
        {
            var half = new Vector2(20f, 8f);
            Assert.That(CameraOverlook.Beyond(new Vector2(-19f, 7f), half), Is.Zero);
            Assert.That(CameraOverlook.Beyond(new Vector2(23f, 7f), half), Is.EqualTo(3f).Within(0.001f));
            Assert.That(CameraOverlook.Beyond(new Vector2(-23f, -12f), half), Is.EqualTo(5f).Within(0.001f));
            Assert.That(CameraOverlook.Beyond(new Vector2(3f, 4f), Vector2.zero), Is.EqualTo(5f).Within(0.001f), "Round a single place as before.");
        }

        [Test]
        public void NobodyWhoStandsSomewhere_HasFallen()
        {
            MileLayout layout = MileLayout.Load();
            MileFalls.Depth[] depths = layout.falls.boxes.Select(box => new MileFalls.Depth { Min = box.min.Flat, Max = box.max.Flat, Under = box.y }).ToArray();
            IEnumerable<Vector3> stands = layout.course.places.Select(one => one.at.At).Concat(layout.checkpoints.Select(one => one.at.At))
                .Concat(new[] { layout.arrival.at, layout.hollow.at, layout.gap.near, layout.gap.far, layout.gap.side_ledge.at, layout.hammers.plate, layout.exit.trigger.at }.Select(spot => spot.At));
            foreach (Vector3 at in stands)
            {
                Assert.That(MileFalls.Under(depths, at), Is.EqualTo(-1), at.ToString());
                Assert.That(MileFalls.Under(depths, at + Vector3.down * 40f), Is.GreaterThanOrEqualTo(0), $"Under {at}");
            }
        }

        /// <summary>However high the road runs over the basin: a fall counts before the mountain's edges would count it, and no jump or step down does.</summary>
        [Test]
        public void AFallFromTheCourse_CountsBeforeTheMountainsEdgesDo([Values(8.6f, 18.6f)] float road)
        {
            var config = ScriptableObject.CreateInstance<TangledMileConfig>();
            var movement = ScriptableObject.CreateInstance<MovementConfig>();
            try
            {
                var fall = new RoadFall(config.FallsBelow, config.BackAfter);
                Assert.That(fall.Tick(Step, road - 9f, false, overBasin: true, tooDeep: false), Is.False, "Nobody has seen them stand yet.");
                Assert.That(fall.Tick(Step, road, true, overBasin: true, tooDeep: false), Is.False);
                Assert.That(fall.Tick(Step, road + movement.JumpHeight * 2f, false, overBasin: true, tooDeep: false), Is.False, "A pushed jump.");
                Assert.That(fall.Tick(Step, road - 2f, false, overBasin: true, tooDeep: false), Is.False, "Down a step.");
                float at = road - 2f;
                while (!fall.Tick(0.05f, at, false, overBasin: true, tooDeep: false))
                {
                    at -= movement.MaxFallSpeed * 0.05f;
                }

                Assert.That(road - at, Is.LessThan(6.5f), "At twenty frames a second, too.");
                fall.Forget();
                Assert.That(fall.Tick(Step, at, false, overBasin: true, tooDeep: false), Is.False, "They were put back.");
            }
            finally
            {
                Object.DestroyImmediate(config);
                Object.DestroyImmediate(movement);
            }
        }

        [Test]
        public void BesideTheCourse_AFixedDepthCounts_AfterAMoment()
        {
            var fall = new RoadFall(4f, 0.25f);
            fall.Tick(Step, 1.5f, true, overBasin: false, tooDeep: false);
            Assert.That(fall.Tick(1f, -4f, false, overBasin: false, tooDeep: false), Is.False);
            Assert.That(fall.Tick(0.2f, -5.5f, false, overBasin: false, tooDeep: true), Is.False);
            Assert.That(fall.Tick(0.1f, -8f, false, overBasin: false, tooDeep: true), Is.True);
        }

        /// <summary>The gap of the first lesson: out of reach for any running jump, and within reach of a pushed one.</summary>
        [Test]
        public void TheLessonsGap_NeedsThePush()
        {
            MileLayout.Gap gap = MileLayout.Load().gap;
            float rise = gap.far.At.y - gap.near.At.y;
            var movement = ScriptableObject.CreateInstance<MovementConfig>();
            var echo = ScriptableObject.CreateInstance<EchoConfig>();
            try
            {
                // With every upgrade for the run, and off the very edge of the last moment.
                float late = movement.MaxRunSpeed * 1.24f * movement.CoyoteTime;
                Assert.That(Leap(movement, 1.24f, null, rise) + late, Is.LessThan(gap.width));
                Assert.That(Leap(movement, 1f, echo, rise), Is.GreaterThan(gap.width + 0.3f));
            }
            finally
            {
                Object.DestroyImmediate(movement);
                Object.DestroyImmediate(echo);
            }
        }

        /// <summary>How far a running jump goes until it is down at that height (m).</summary>
        static float Leap(MovementConfig movement, float faster, EchoConfig push, float rise)
        {
            var motor = new CharacterMotor(movement) { SpeedMultiplier = faster };
            for (float t = 0f; t < 0.5f; t += Step)
            {
                motor.Tick(new MotorInput(Vector2.up, false, false, true, false, Vector2.up), Step);
            }

            Vector3 at = motor.Tick(new MotorInput(Vector2.up, true, true, true, false, Vector2.up), Step);
            float best = 0f;
            bool pushed = false;
            for (float t = 0f; t < 3f && at.y > 0f; t += Step)
            {
                if (push != null && !pushed && t >= 0.3f)
                {
                    pushed = true;
                    motor.Push(Vector2.up * push.PushSpeed, push.PushUp, push.PushTime);
                }

                at += motor.Tick(new MotorInput(Vector2.up, false, true, false, false, Vector2.up), Step);
                best = at.y >= rise ? at.z : best;
            }

            return best;
        }

        [Test]
        public void TheSlide_GoesFromTheHeadland_DownToTheStart()
        {
            MileLayout.Course course = MileLayout.Load().course;
            Vector3[] path = MileLayout.All(course.slide.path);
            Assert.That(RootSlide.Along(path, 0f), Is.EqualTo(path[0]));
            Assert.That(Vector3.Distance(RootSlide.Along(path, 1f), path[path.Length - 1]), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(path[0], course.bell.at.At), Is.LessThan(8f));
            Assert.That(Vector3.Distance(path[path.Length - 1], course.start.area.at.At), Is.LessThan(8f));
            float before = path[0].y;
            for (float share = 0.05f; share <= 1f; share += 0.05f)
            {
                float y = RootSlide.Along(path, share).y;
                Assert.That(y, Is.LessThan(before + 0.001f), "Down all the way.");
                before = y;
            }
        }

        // ---- The journey -------------------------------------------------------------------------------------------------

        [Test]
        public void TheMile_LiesHalfwayThroughTheJourney_BetweenThePassAndAshforge()
        {
            List<string> stages = JourneySaveData.CampaignStages.ToList();
            int at = stages.IndexOf(SceneNames.TangledMile);
            Assert.That(at, Is.EqualTo(7));
            Assert.That(stages[at - 1], Is.EqualTo(SceneNames.BuriedPass));
            Assert.That(stages[at + 1], Is.EqualTo(SceneNames.Ashforge));
        }

        [Test]
        public void TheCouriersSeals_LieWhereTheLandHasThem()
        {
            StageCollectibleInfo stage = StageCollectiblesCatalog.ForStage(SceneNames.TangledMile);
            MileLayout.Thing[] seals = MileLayout.Load().seals_to_find;
            Assert.That(stage.CollectibleName, Is.EqualTo("Courier seals"));
            Assert.That(stage.ExpectedCount, Is.EqualTo(seals.Length));
            for (int i = 0; i < seals.Length; i++)
            {
                Assert.That(Vector3.Distance(stage.Spots[i].At, seals[i].at.At), Is.LessThan(0.9f), seals[i].name);
            }
        }
    }
}
