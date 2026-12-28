using System.Collections.Generic;
using Echo.Bosses;
using Echo.Capital;
using Echo.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Old Capital's plain rules: the scales, the runner on the ring, and the hand. The choice: see LastChoiceTests.</summary>
    public class CapitalRulesTests
    {
        const float Step = 0.02f;
        const float Radius = 12.2f;

        CapitalConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<CapitalConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        // ---- the scales ----------------------------------------------------------------------------------------------------

        static void Weigh(Scales scales, float first, float second, float seconds = 6f)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                scales.Tick(Step, first, second);
            }
        }

        [Test]
        public void TheLighterPan_Rises_AMetreForEachPoint_AndNeverMoreThanItCan()
        {
            var scales = new Scales(_config);
            Weigh(scales, 1f, 2f);
            Assert.That(scales.Rise(0), Is.EqualTo(1f).Within(0.01f));
            Assert.That(scales.Rise(1), Is.EqualTo(-1f).Within(0.01f));
            Weigh(scales, 9f, 1f);
            Assert.That(scales.Rise(0), Is.EqualTo(-_config.MostRise).Within(0.01f));
        }

        [Test]
        public void OnePlayerEach_StaysLevel_AndTheKnotsAreOutOfReach()
        {
            var scales = new Scales(_config);
            Weigh(scales, _config.PlayerWeight, _config.PlayerWeight);
            Assert.That(scales.Rise(0), Is.Zero);
            Assert.That(scales.Reaches(0, false) || scales.Reaches(1, false) || scales.Reaches(0, true), Is.False);
            Assert.That(scales.Cut(0, false), Is.False);
        }

        [Test]
        public void AHeavyGuestBesideYourPartner_LiftsYouToTheKnot()
        {
            var scales = new Scales(_config);
            Weigh(scales, _config.PlayerWeight, _config.PlayerWeight + _config.HeavyWeight);
            Assert.That(scales.Reaches(0, false), Is.True);
            Assert.That(scales.Reaches(1, false), Is.False);
        }

        [Test]
        public void Alone_OneOrdinaryGuestMore_IsEnough()
        {
            var scales = new Scales(_config);
            Weigh(scales, _config.PlayerWeight, 2f * _config.GuestWeight);
            Assert.That(scales.Reaches(0, true), Is.True);
            Assert.That(scales.Reaches(0, false), Is.False);
        }

        [Test]
        public void BothKnotsCut_LetsTheRootGo_AndThePansSettle()
        {
            var scales = new Scales(_config);
            for (int pan = 0; pan < Scales.Pans; pan++)
            {
                Weigh(scales, pan == 0 ? 0f : 3f, pan == 0 ? 3f : 0f, 12f);
                for (int i = 0; i < _config.Strands; i++)
                {
                    Assert.That(scales.IsFree, Is.False);
                    Assert.That(scales.Cut(pan, false), Is.True);
                }

                Assert.That(scales.Cut(pan, false), Is.False, "Nothing is left of it");
            }

            Assert.That(scales.IsFree, Is.True);
            Weigh(scales, 0f, 5f);
            Assert.That(scales.Rise(0), Is.Zero);
        }

        [Test]
        public void WhoeverPushesAgainstAWayOff_IsLetOff_AndTheWeightsCountAgainAfterwards()
        {
            var scales = new Scales(_config);
            Weigh(scales, 2f, 0f);
            Assert.That(scales.Rise(0), Is.EqualTo(-2f).Within(0.01f));
            scales.Tick(Step, 2f, 0f, leaves: true);
            Assert.That(scales.LetsOff, Is.False, "Not for a step that way in a fight");
            float took = 0f;
            for (; took < 5f && Mathf.Abs(scales.Rise(0)) > 0.05f; took += Step)
            {
                scales.Tick(Step, 2f, 0f, leaves: true);
            }

            Assert.That(took, Is.LessThan(1.2f), "Nobody waits at a wall");
            Weigh(scales, 2f, 0f, _config.LeaveStays + 4f);
            Assert.That(scales.Rise(0), Is.EqualTo(-2f).Within(0.01f));
        }

        [Test]
        public void ARoot_GivesFirst_AndStrikesTheLakeWhileTheCameraLooks()
        {
            Assert.That(RootFall.Drop(_config, 0f), Is.Zero);
            Assert.That(RootFall.Drop(_config, _config.RootGives), Is.LessThan(0.5f));
            Assert.That(RootFall.Drop(_config, 2f), Is.GreaterThan(RootFall.Drop(_config, 1f)));
            Assert.That(RootFall.Drop(_config, 3.6f), Is.GreaterThan(39f), "The first root hangs highest: 39 m at its upper end");
        }

        // ---- the runner ----------------------------------------------------------------------------------------------------

        /// <summary>Runs it against hunters who move toward it at a player's pace, or stand.</summary>
        sealed class Chase
        {
            public readonly RunnerChase Runner;
            public readonly float[] At;
            public readonly bool[] Moves;
            public bool Alone;
            public bool Bell;
            readonly float[] _still;

            public Chase(CapitalConfig config, params float[] at)
            {
                Runner = new RunnerChase(config, Radius, 0f);
                At = at;
                Moves = new bool[at.Length];
                _still = new float[at.Length];
                for (int i = 0; i < at.Length; i++)
                {
                    Moves[i] = true;
                }
            }

            public bool Until(System.Func<bool> done, float seconds)
            {
                for (float t = 0f; t < seconds; t += Step)
                {
                    if (done())
                    {
                        return true;
                    }

                    var hunters = new List<RunnerChase.Hunter>();
                    for (int i = 0; i < At.Length; i++)
                    {
                        _still[i] = Moves[i] ? 0f : _still[i] + Step;
                        if (Moves[i])
                        {
                            // One comes from each side.
                            float along = Mathf.DeltaAngle(At[i], Runner.Angle) * Mathf.Deg2Rad * Radius;
                            At[i] += (i % 2 == 0 ? Mathf.Abs(along) > 1.5f ? 1f : 0f : Mathf.Abs(along) > 1.5f ? -1f : 0f) * 7f * Step / Radius * Mathf.Rad2Deg;
                        }

                        hunters.Add(new RunnerChase.Hunter(At[i], _still[i]));
                    }

                    Runner.Tick(Step, hunters, Alone, Bell);
                }

                return done();
            }
        }

        [Test]
        public void WhileItRuns_NobodyCatchesItFromBehind()
        {
            var chase = new Chase(_config, -60f);
            chase.Runner.OnlyRuns = true;
            Assert.That(chase.Until(() => chase.Runner.State != RunnerState.Runs, 40f), Is.False);
        }

        /// <summary>Struck as often as it can be until a coil is off.</summary>
        static void Unwind(Chase chase)
        {
            int left = chase.Runner.Coils - 1;
            Assert.That(chase.Until(() =>
            {
                if (chase.Runner.CanBeCaught)
                {
                    chase.Runner.Catch();
                }

                return chase.Runner.Coils == left;
            }, 60f), Is.True, $"Down to {left} coils");
        }

        /// <summary>From its first leap on: how many blows it strikes in a row until it stands open.</summary>
        static int Row(Chase chase)
        {
            int blows = 1;
            bool drew = false;
            Assert.That(chase.Until(() =>
            {
                RunnerState state = chase.Runner.State;
                if (drew && state == RunnerState.Lunges)
                {
                    blows++;
                }

                drew = state == RunnerState.Draws;
                return state == RunnerState.Open;
            }, 6f), Is.True);
            return blows;
        }

        /// <summary>It has turned on the one who runs after it, and strikes.</summary>
        Chase Struck(int coils = 0)
        {
            var chase = new Chase(_config, -60f);
            for (int i = 0; i < coils; i++)
            {
                Unwind(chase);
            }

            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Lunges, 20f), Is.True);
            return chase;
        }

        [Test]
        public void EveryFewSeconds_ItTurnsOnThem_AndDrawsBackBeforeItStrikes()
        {
            var chase = new Chase(_config, -60f);
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Draws, 8f), Is.True);
            Assert.That(chase.Runner.CanBeCaught, Is.False, "It isn't open");
            Assert.That(chase.Runner.Whole, Is.InRange(0.4f, 0.6f), "Awake, but one can still see it come");
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Lunges, _config.DrawTime + 0.1f), Is.True);
            Assert.That(Row(chase), Is.EqualTo(2), "It has met nobody");
            Assert.That(chase.Runner.Catch(), Is.True);
        }

        [Test]
        public void AParry_StopsAnEarlyBlow_AndTheLastOfARowStaggersIt()
        {
            Chase chase = Struck();
            RunnerChase runner = chase.Runner;
            Assert.That(runner.Catch(), Is.False, "A blade doesn't reach it in its leap");
            Assert.That(runner.Catch(parried: true), Is.True);
            Assert.That(runner.State, Is.EqualTo(RunnerState.Lunges), "It goes on");
            Assert.That(runner.Loosened, Is.EqualTo((float)_config.StoppedCounts / runner.BlowsEach).Within(0.001f));
            Assert.That(chase.Until(() => runner.State == RunnerState.Draws, 1f), Is.True, "To its next blow");
            Assert.That(chase.Until(() => runner.State == RunnerState.Lunges, 1f), Is.True);
            Assert.That(runner.IsLast, Is.True);
            Assert.That(runner.Catch(parried: true), Is.True);
            Assert.That(runner.State, Is.EqualTo(RunnerState.Reels));
            Assert.That(runner.Loosened, Is.EqualTo((float)(_config.StoppedCounts + _config.ParryCounts) / runner.BlowsEach).Within(0.001f), "That one counts for more");
            Assert.That(runner.Coils, Is.EqualTo(_config.Coils), "But not for all of them");
        }

        [Test]
        public void WhoeverParriesAWholeRow_SeesAllOfIt_AndHasACoil([Values(1, 2)] int fighters, [Values(1, 2)] int lost)
        {
            var chase = new Chase(_config, -60f) { Alone = fighters < 2 };
            chase.Runner.Fighters = fighters;
            for (int i = 0; i < lost; i++)
            {
                Unwind(chase);
            }

            int blows = 0, coils = chase.Runner.Coils;
            bool lunged = false;
            Assert.That(chase.Until(() =>
            {
                bool lunges = chase.Runner.State == RunnerState.Lunges;
                if (lunges && !lunged)
                {
                    blows++;
                    chase.Runner.Catch(parried: true);
                }

                lunged = lunges;
                return chase.Runner.Coils < coils;
            }, 30f), Is.True);
            Assert.That(blows, Is.EqualTo(chase.Runner.Row.Count), "Only the last one takes it off");
        }

        /// <summary>Its way through a few hundred rows of five, against somebody who dodges them all.</summary>
        void Rows(System.Action<Chase> each, System.Action<string> row, float seconds)
        {
            var chase = new Chase(_config, -60f);
            Unwind(chase);
            Unwind(chase);
            RunnerState was = chase.Runner.State;
            chase.Until(() =>
            {
                each?.Invoke(chase);
                if (was == RunnerState.Comes && chase.Runner.State == RunnerState.Draws)
                {
                    row?.Invoke(string.Join(" ", chase.Runner.Row));
                }

                was = chase.Runner.State;
                return false;
            }, seconds);
        }

        [Test]
        public void ItsLongRows_ComeFromBehindAsWell_AndNeverTheSameTwiceRunning()
        {
            string last = "";
            var seen = new Dictionary<string, int>();
            Rows(null, row =>
            {
                Assert.That(row, Is.Not.EqualTo(last));
                last = row;
                seen[row] = seen.TryGetValue(row, out int times) ? times + 1 : 1;
                string[] ways = row.Split(' ');
                Assert.That(ways.Length, Is.EqualTo(5));
                Assert.That(ways[0] + ways[1], Is.EqualTo("StraightStraight"));
                Assert.That(ways[2] == "Through" && ways[3] == "Through", Is.False, "From behind twice running");
            }, 600f);
            Assert.That(seen.Count, Is.EqualTo(9), "Three ways to the third and the fourth, and three to the fifth");
        }

        [Test]
        public void ARollThroughThem_HurtsNobody_AndLeavesTimeToTurnRound()
        {
            float before = 0f;
            bool rolled = false;
            int rolls = 0, passed = 0;
            RunnerState was = RunnerState.Runs;
            Rows(chase =>
            {
                RunnerChase runner = chase.Runner;
                float along = runner.Along(chase.At[0]);
                if (runner.State == RunnerState.Rolls)
                {
                    before = was == RunnerState.Rolls ? before : along;
                    rolled = true;
                    Assert.That(runner.TimeToBlow, Is.Zero);
                    Assert.That(runner.CanBeStruck, Is.False);
                }
                else if (rolled)
                {
                    rolled = false;
                    rolls++;
                    Assert.That(runner.State, Is.EqualTo(RunnerState.Draws));
                    Assert.That(Mathf.Abs(along), Is.GreaterThan(0.8f), "Clear of them, though they run away from it as fast as they can");
                    Assert.That(runner.TimeToBlow, Is.GreaterThanOrEqualTo(ParryCue.Lead - Step * 1.01f), "The whole sign");
                    bool twice = runner.Row[runner.Blow] == RunnerWay.Twice;
                    if (Mathf.Abs(before) < 4f)
                    {
                        // Whoever has run far off from its raised sword only gets it closer.
                        passed++;
                        Assert.That(Mathf.Sign(along) == Mathf.Sign(before), Is.EqualTo(twice), "Behind them; after two rolls where it came from");
                    }
                }

                was = runner.State;
            }, null, 300f);
            Assert.That(rolls, Is.GreaterThan(20));
            Assert.That(passed, Is.GreaterThan(rolls / 2));
        }

        [Test]
        public void TheRealNumbers_LeaveTheWholeSignAfterARoll()
        {
            var config = AssetDatabase.LoadAssetAtPath<CapitalConfig>("Assets/Echo/Config/OldCapital.asset");
            Assert.That(config.DrawTurnedTime + config.LungeTime * RunnerChase.LungesAt, Is.GreaterThanOrEqualTo(ParryCue.Lead));
            Assert.That(config.Blows, Is.EqualTo(_config.Blows));
            Assert.That(config.BlowsAlone, Is.EqualTo(_config.BlowsAlone));
        }

        [Test]
        public void ItsFeint_ShowsNoSign_AndARollFollows()
        {
            int feints = 0;
            RunnerState was = RunnerState.Runs;
            Rows(chase =>
            {
                RunnerState state = chase.Runner.State;
                Assert.That(state != RunnerState.Feints || chase.Runner.TimeToBlow == 0f, Is.True);
                Assert.That(was != RunnerState.Feints || state == RunnerState.Feints || state == RunnerState.Rolls, Is.True);
                feints += was == RunnerState.Feints && state == RunnerState.Rolls ? 1 : 0;
                was = state;
            }, null, 300f);
            Assert.That(feints, Is.GreaterThan(5));
        }

        [Test]
        public void ABlowThatHurt_LeavesItNoOpening()
        {
            Chase chase = Struck();
            chase.Runner.Land();
            Assert.That(chase.Until(() => chase.Runner.State != RunnerState.Lunges, 1f), Is.True);
            Assert.That(chase.Runner.State, Is.EqualTo(RunnerState.Draws), "It goes on striking");
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Lunges, 1f), Is.True);
            chase.Runner.Land();
            Assert.That(chase.Until(() => chase.Runner.State != RunnerState.Lunges, 1f), Is.True);
            Assert.That(chase.Runner.State, Is.EqualTo(RunnerState.Runs));
        }

        [Test]
        public void EachTimeItWasCaught_ItsRowsGetLonger()
        {
            Assert.That(Row(Struck()), Is.EqualTo(2));
            Assert.That(Row(Struck(coils: 1)), Is.EqualTo(4));
            Assert.That(Row(Struck(coils: 2)), Is.EqualTo(5));
        }

        /// <summary>How long the difficulty's rows are: up to two they are as listed, but never a single blow, and longer ones make them longer (N351).</summary>
        [TestCase(2, 0, 1, 2)]
        [TestCase(2, 0, 3, 3)]
        [TestCase(2, 0, 5, 5)]
        [TestCase(2, 1, 1, 4)]
        [TestCase(2, 1, 4, 5)]
        [TestCase(2, 2, 5, 5)]
        [TestCase(1, 0, 1, 2)]
        [TestCase(1, 0, 4, 3)]
        public void TheDifficulty_MakesItsRowsLonger_AndItStandsOpenLongerAfterThem(int fighters, int coils, int length, int blows)
        {
            var chances = new float[BossChain.Longest];
            chances[length - 1] = 1f;
            var chase = new Chase(_config, -60f) { Alone = fighters < 2 };
            chase.Runner.Fighters = fighters;
            chase.Runner.Chain.Set(chances, 0.2f, 0.2f);
            for (int i = 0; i < coils; i++)
            {
                Unwind(chase);
            }

            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Lunges, 20f), Is.True);
            Assert.That(chase.Runner.Row.Count, Is.EqualTo(blows));
            Assert.That(Row(chase), Is.EqualTo(blows));
            Assert.That(chase.Runner.Whole, Is.EqualTo(_config.MissedTime * (1f + 0.2f * (length - 1))).Within(0.001f));
        }

        /// <summary>Whoever only stands there, runs from it round the ring, or runs after it: nobody waits long for its next blow.</summary>
        [Test]
        public void WhereverOneIsOnTheRing_ItComesAtThemSoon([Values(0, 1)] int coils, [Values(-170f, -90f, 60f, 150f)] float from, [Values(true, false)] bool moves)
        {
            var chase = new Chase(_config, -60f) { Alone = true };
            chase.Runner.Fighters = 1;
            for (int i = 0; i < coils; i++)
            {
                Unwind(chase);
            }

            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Runs, 6f), Is.True);
            chase.At[0] = chase.Runner.Angle + from;
            chase.Moves[0] = moves;
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Draws || chase.Runner.State == RunnerState.AtBay, 4.5f), Is.True);
        }

        [Test]
        public void ACoil_TakesSeveralBlows_AndMoreForTwo()
        {
            var runner = new RunnerChase(_config, Radius, 0f) { Fighters = 1 };
            int alone = runner.BlowsEach;
            runner.Fighters = 2;
            Assert.That(alone, Is.GreaterThanOrEqualTo(3));
            Assert.That(runner.BlowsEach, Is.GreaterThan(alone));
        }

        [Test]
        public void StruckWhileItRuns_ItTurnsRoundAndStrikesBack()
        {
            var chase = new Chase(_config, -20f);
            chase.Until(() => false, 0.3f);
            Assert.That(chase.Runner.State, Is.EqualTo(RunnerState.Runs));
            Assert.That(chase.Runner.Catch(), Is.True, "Every blow counts");
            chase.Until(() => false, Step * 2f);
            Assert.That(chase.Runner.State, Is.EqualTo(RunnerState.Draws));
            Assert.That(chase.Runner.Along(chase.At[0]) * chase.Runner.Way, Is.GreaterThan(0f), "At whoever did it");
        }

        [Test]
        public void BeforeEachBlow_TheTimeToItRunsDownEvenly()
        {
            var chase = new Chase(_config, -60f);
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Draws, 8f), Is.True);
            float last = chase.Runner.TimeToBlow;
            Assert.That(last, Is.GreaterThanOrEqualTo(0.45f), "What the sign of a parry needs");
            while (last > Step * 1.5f)
            {
                chase.Until(() => false, Step);
                Assert.That(chase.Runner.TimeToBlow, Is.EqualTo(last - Step).Within(Step * 1.01f));
                last = chase.Runner.TimeToBlow;
            }
        }

        [Test]
        public void TheIsle_FallsFasterAndFaster_DipsUnder_AndLocksAtTheWater()
        {
            float from = _config.Hangs[2], down = _config.Hangs[3], half = CapitalIsle.Falling(_config, from, _config.SinkTime * 0.5f);
            Assert.That(CapitalIsle.Falling(_config, from, 0f), Is.EqualTo(from).Within(0.001f));
            Assert.That(from - half, Is.LessThan(half - down), "Most of the way in the second half");
            Assert.That(CapitalIsle.Falling(_config, from, _config.SinkTime), Is.EqualTo(down).Within(0.001f));
            Assert.That(CapitalIsle.Falling(_config, from, _config.SinkTime + _config.LockTime * 0.5f), Is.LessThan(down - 0.3f), "Its weight takes it under");
            Assert.That(CapitalIsle.Falling(_config, from, _config.SinkTime + _config.LockTime), Is.EqualTo(down).Within(0.001f));
        }

        [Test]
        public void ItGathersSpeed_AndNeverJumps()
        {
            var chase = new Chase(_config, -80f, 80f);
            float last = 0f, pace = 0f;
            bool ran = false;
            chase.Until(() =>
            {
                bool runs = chase.Runner.State == RunnerState.Runs || chase.Runner.State == RunnerState.Comes || chase.Runner.State == RunnerState.Baulks;
                if (runs && ran)
                {
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(last, chase.Runner.Angle)) * Mathf.Deg2Rad * Radius, Is.LessThan(_config.ComesMost * Step + 0.01f));
                    Assert.That(Mathf.Abs(chase.Runner.Pace - pace), Is.LessThan(_config.RunnerGathers * Step + 0.01f));
                }

                ran = runs;
                last = chase.Runner.Angle;
                pace = chase.Runner.Pace;
                return false;
            }, 40f);
        }

        [Test]
        public void FromBothSides_ItStandsAtBay_AndStrikes_AndIsOpen()
        {
            var chase = new Chase(_config, -80f, 80f);
            chase.Runner.OnlyRuns = true;
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.AtBay, 15f), Is.True);
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Strikes, _config.BayTime + 0.1f), Is.True);
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Open, 0.5f), Is.True);
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Leaps, _config.OpenTime + 0.1f), Is.True);
            Assert.That(chase.Runner.Coils, Is.EqualTo(_config.Coils), "Nobody has touched it");
        }

        [Test]
        public void ThreeTimesCaught_ItIsHeld()
        {
            var chase = new Chase(_config, -80f, 80f);
            chase.Runner.OnlyRuns = true; // caught between them, and not after a blow of its own
            int crossings = 0;
            for (int coil = _config.Coils; coil > 0; coil--)
            {
                bool crossed = false;
                Assert.That(chase.Until(() =>
                {
                    crossed |= chase.Runner.State == RunnerState.Leaps && chase.Runner.Crosses;
                    return chase.Runner.CanBeCaught;
                }, 30f), Is.True, $"With {coil} coils");
                crossings += crossed ? 1 : 0;
                for (int blow = 0; blow < chase.Runner.BlowsEach; blow++)
                {
                    Assert.That(chase.Runner.Coils, Is.EqualTo(coil));
                    Assert.That(chase.Runner.Catch(), Is.True, "Each blow counts");
                }

                Assert.That(chase.Runner.Coils, Is.EqualTo(coil - 1));
                Assert.That(chase.Until(() => !chase.Runner.CanBeCaught, 2f), Is.True, "Then it gets away once more");
            }

            Assert.That(chase.Runner.State, Is.EqualTo(RunnerState.Held));
            Assert.That(crossings, Is.EqualTo(1), "Once over the middle, the last time");
        }

        [Test]
        public void TheSecondTime_ItLeapsOverWhoeverOnlyStandsThere()
        {
            var chase = new Chase(_config, -80f, 80f);
            chase.Runner.OnlyRuns = true;
            Unwind(chase);
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Runs, 6f), Is.True);
            chase.Moves[1] = false;
            bool leapt = false;
            chase.Until(() =>
            {
                leapt |= chase.Runner.State == RunnerState.Leaps;
                return chase.Runner.State == RunnerState.AtBay;
            }, 12f);
            Assert.That(leapt, Is.True);
        }

        [Test]
        public void Alone_YouGetItWhileItIsOutOfBreath()
        {
            var chase = new Chase(_config, -60f) { Alone = true };
            Assert.That(chase.Until(() => chase.Runner.CanBeCaught, 40f), Is.True);
        }

        [Test]
        public void WhoeverBarsItsWay_MakesItStopShort_AndThenItTurnsRound()
        {
            var chase = new Chase(_config, 90f);
            chase.Moves[0] = false;
            chase.Runner.OnlyRuns = true;
            int way = chase.Runner.Way;
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Baulks, 20f), Is.True);
            float at = chase.Runner.Angle;
            Assert.That(chase.Runner.CanBeCaught, Is.False, "One alone hasn't caught it");
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Runs, _config.BaulkTime + 0.1f), Is.True);
            Assert.That(chase.Runner.Way, Is.EqualTo(-way));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(at, chase.Runner.Angle)) * Mathf.Deg2Rad * Radius, Is.LessThan(1.5f), "It slid to a stop there");
        }

        [Test]
        public void EveryLeap_StaysOnTheRing()
        {
            var chase = new Chase(_config, -80f, 80f);
            chase.Until(() =>
            {
                Assert.That(chase.Runner.Angle, Is.InRange(0f, 360f));
                Assert.That(chase.Runner.Share, Is.InRange(0f, 1f));
                return false;
            }, 40f);
        }

        // ---- the hand ------------------------------------------------------------------------------------------------------

        void Wait(ClutchedHand hand, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                hand.Tick(Step);
            }
        }

        [Test]
        public void TheHand_OpensFingerByFinger_FromBothSidesOfTheWater()
        {
            var hand = new ClutchedHand(_config);
            for (int finger = 0; finger < ClutchedHand.Fingers; finger++)
            {
                Assert.That(hand.Turn, Is.EqualTo(finger));
                Assert.That(hand.GateIsOpen(finger), Is.True);
                Assert.That(hand.GateIsOpen(finger + 1), Is.False);
                Assert.That(hand.StrikeRing(finger), Is.False, "Not before the finger has let go");
                for (int blow = 0; blow < _config.PillarBlows; blow++)
                {
                    Assert.That(hand.Stands(finger), Is.True);
                    Assert.That(hand.StrikePillar(finger), Is.True);
                }

                Assert.That(hand.Stands(finger), Is.False);
                Assert.That(hand.StrikePillar(finger), Is.False);
                Assert.That(hand.StrikeRing(finger), Is.False, "It is still curling up");
                Wait(hand, _config.FingerTime + 0.1f);
                for (int blow = 0; blow < _config.RingBlows; blow++)
                {
                    Assert.That(hand.StrikeRing(finger), Is.True);
                }

                Assert.That(hand.Curl(finger), Is.EqualTo(1f));
            }

            Assert.That(hand.IsOpen, Is.True);
            Assert.That(hand.StrikePillar(ClutchedHand.Fingers) || hand.StrikeRing(ClutchedHand.Fingers), Is.False);
        }

        [Test]
        public void APillarOutOfTurn_Holds()
        {
            var hand = new ClutchedHand(_config);
            Assert.That(hand.StrikePillar(2), Is.False);
            Assert.That(hand.Stands(2), Is.True);
            Assert.That(hand.Curl(2), Is.Zero);
        }

        // ---- the well ------------------------------------------------------------------------------------------------------

        static bool StandInWell(MirrorWell well, int player, float seconds)
        {
            bool turned = false;
            for (float t = 0f; t < seconds; t += Step)
            {
                turned |= well.Step(player, true, Step);
            }

            return turned;
        }

        [Test]
        public void TheWell_TurnsWhoeverStepsIn_AndNotAgainWhileTheyStandThere()
        {
            var well = new MirrorWell(1f);
            Assert.That(well.Step(0, true, Step), Is.True);
            Assert.That(well.Below, Is.EqualTo(0));
            Assert.That(StandInWell(well, 0, 5f), Is.False, "They haven't left it yet");
            Assert.That(well.Below, Is.EqualTo(0));
        }

        [Test]
        public void TheWell_LetsWhoeverIsBelowPassThrough_AndBringsThemUpWhenTheyStay()
        {
            var well = new MirrorWell(1f);
            well.Step(0, true, Step);
            well.Step(0, false, Step);
            StandInWell(well, 0, 0.6f);
            well.Step(0, false, Step);
            Assert.That(well.Below, Is.EqualTo(0), "Only passing through");
            Assert.That(StandInWell(well, 0, 1.1f), Is.True);
            Assert.That(well.Below, Is.EqualTo(-1));
            Assert.That(StandInWell(well, 0, 3f), Is.False, "And stays above");
            Assert.That(well.Below, Is.EqualTo(-1));
        }

        [Test]
        public void TheWell_HasRoomForOne()
        {
            var well = new MirrorWell(1f);
            well.Step(0, true, Step);
            well.Step(0, false, Step);
            Assert.That(well.Step(1, true, Step), Is.True);
            Assert.That(well.Below, Is.EqualTo(1));
        }

        [Test]
        public void AJumpingStrike_BreaksOutOfTheWater_ForTheOneInItOnly()
        {
            var well = new MirrorWell(1f);
            Assert.That(well.BreakOut(0), Is.False, "Nobody is in it");
            well.Step(0, true, Step);
            well.Step(0, false, Step);
            Assert.That(well.BreakOut(1), Is.False, "The other one stands above");
            Assert.That(well.Below, Is.EqualTo(0));
            Assert.That(well.BreakOut(0), Is.True);
            Assert.That(well.Below, Is.EqualTo(-1));
        }
    }
}
