using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Combat;
using Echo.Enemies;
using Echo.Session;
using Echo.Training;
using Echo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The clocks, streaks, beats and sweeps of the training ground, and how everything in it comes back by itself (N383 to N390).</summary>
    public sealed class TrainingCourseTests
    {
        const float Step = 1f / 60f;

        TrainingCourseConfig _config;

        [SetUp]
        public void Numbers()
        {
            _config = AssetDatabase.LoadAssetAtPath<TrainingCourseConfig>("Assets/Echo/Config/TrainingCourse.asset");
            if (_config == null)
            {
                _config = ScriptableObject.CreateInstance<TrainingCourseConfig>();
            }
        }

        static HitInfo Blow(AttackKind kind, int charge = 0, bool finisher = false) =>
            new HitInfo(10f, kind, 0, Vector3.forward, 0f, isFinisher: finisher, attackerIndex: 0, chargeLevel: charge);

        // ---- What is broken and whole again ------------------------------------------------------------------------------

        [Test]
        public void WhatIsBroken_IsWholeAgainAfterAWhile_ButNotIntoSomebody()
        {
            var state = new MendState(2f);
            Assert.That(state.IsWhole, Is.True);
            Assert.That(state.Break(), Is.True);
            Assert.That(state.Break(), Is.False, "It is broken already.");
            Assert.That(state.Tick(1.9f), Is.False);
            Assert.That(state.Tick(0.5f, inTheWay: true), Is.False, "Somebody stands there.");
            Assert.That(state.IsWhole, Is.False);
            Assert.That(state.Tick(Step), Is.True);
            Assert.That(state.IsWhole, Is.True);
            Assert.That(state.Break(), Is.True, "As often as one likes.");
            Assert.That(state.Times, Is.EqualTo(2));
        }

        [Test]
        public void AWrongBlow_SwingsIt_AndItComesToRest()
        {
            var state = new MendState(2f);
            Assert.That(state.Nudge, Is.Zero);
            state.Refuse();
            float most = 0f;
            for (int i = 0; i < 60; i++)
            {
                state.Tick(Step);
                most = Mathf.Max(most, Mathf.Abs(state.Nudge));
            }

            Assert.That(most, Is.InRange(0.2f, 1f));
            Assert.That(state.Nudge, Is.Zero);
            Assert.That(state.IsWhole, Is.True);
        }

        [TestCase(AttackKind.Heavy, 0, GuardMove.Heavy)]
        [TestCase(AttackKind.Heavy, 2, GuardMove.ChargedHeavy)]
        [TestCase(AttackKind.Aerial, 0, GuardMove.Aerial)]
        [TestCase(AttackKind.AerialHeavy, 0, GuardMove.JumpingHeavy)]
        [TestCase(AttackKind.Dash, 0, GuardMove.DashSlash)]
        [TestCase(AttackKind.DashHeavy, 0, GuardMove.RollingLunge)]
        public void ATarget_TakesItsMove_AndNotALightBlow(AttackKind kind, int charge, GuardMove move)
        {
            GuardMove[] takes = { move };
            Assert.That(PracticeBlows.Takes(takes, Blow(kind, charge)), Is.True);
            Assert.That(PracticeBlows.Takes(takes, Blow(AttackKind.Light)), Is.False);
            Assert.That(PracticeBlows.Takes(new GuardMove[0], Blow(AttackKind.Light)), Is.True, "One without a wish takes all.");
        }

        [Test]
        public void OnlyThePlunge_SendsTheLightUpToTheBell()
        {
            foreach (AttackKind kind in new[] { AttackKind.Light, AttackKind.Heavy, AttackKind.Aerial, AttackKind.Dash, AttackKind.DashHeavy })
            {
                Assert.That(PracticeBlows.MastShare(Blow(kind, charge: kind == AttackKind.Heavy ? 2 : 0)), Is.InRange(0.1f, 0.9f), $"{kind}");
            }

            Assert.That(PracticeBlows.MastShare(Blow(AttackKind.AerialHeavy)), Is.EqualTo(1f));
        }

        [Test]
        public void APracticeBlow_NeverTakesTheLastOfSomebodysLife()
        {
            Assert.That(PracticeHarm.Share(6f, 100f), Is.EqualTo(6f));
            Assert.That(PracticeHarm.Share(6f, 4f), Is.EqualTo(3f));
            Assert.That(PracticeHarm.Share(6f, 1f), Is.Zero);
            Assert.That(PracticeHarm.Share(6f, 0.4f), Is.Zero);
        }

        // ---- Streaks -----------------------------------------------------------------------------------------------------

        [Test]
        public void AStreak_CountsForEachPlayer_AndTheBestStays()
        {
            var streak = new Streak(3);
            Assert.That(streak.Leader, Is.EqualTo(-1));
            Assert.That(new[] { streak.Right(0), streak.Right(0), streak.Right(0) }, Is.EqualTo(new[] { false, false, true }), "The third makes it a good one.");
            streak.Right(1);
            streak.Wrong(0);
            Assert.That(streak.Now(0), Is.Zero);
            Assert.That(streak.Best(0), Is.EqualTo(3));
            Assert.That(streak.Now(1), Is.EqualTo(1), "Somebody else's miss is not theirs.");
            Assert.That(streak.Leader, Is.Zero);
            Assert.That(streak.Longest, Is.EqualTo(1));
            Assert.That(new[] { streak.Right(1), streak.Right(1), streak.Right(1) }, Is.EqualTo(new[] { false, true, false }));
            Assert.That(streak.Leader, Is.EqualTo(1));
            Assert.That(streak.Right(7), Is.False, "Nobody has that place.");
        }

        // ---- The beam ----------------------------------------------------------------------------------------------------

        /// <summary>Somebody at this place for so long; what they were met with.</summary>
        static (int Hits, int Overs) Stand(SweepState beam, float far, float speed, float seconds, Func<float, bool> above, float step = Step)
        {
            int hits = 0, overs = 0;
            for (float t = 0f; t < seconds; t += step)
            {
                beam.Tick(step, speed);
                SweepMeeting met = beam.Meet(0, new Vector2(0f, far), above(beam.TimeTo(new Vector2(0f, far), speed)));
                hits += met == SweepMeeting.Hit ? 1 : 0;
                overs += met == SweepMeeting.Over ? 1 : 0;
            }

            return (hits, overs);
        }

        [Test]
        public void TheBeam_HitsWhoeverStandsThere_OnceForEachArm()
        {
            // From the east at a quarter turn a second: here after one second, and with its other arm two seconds later.
            Assert.That(Stand(new SweepState(3f, 0.5f, 0.3f, 2, 90f), 2f, 90f, 2f, _ => false), Is.EqualTo((1, 0)));
            Assert.That(Stand(new SweepState(3f, 0.5f, 0.3f, 2, 90f), 2f, 90f, 4f, _ => false), Is.EqualTo((2, 0)));
            Assert.That(Stand(new SweepState(3f, 0.5f, 0.3f, 2, 90f), 2f, 90f, 4f, _ => true), Is.EqualTo((0, 2)));
            Assert.That(Stand(new SweepState(3f, 0.5f, 0.3f, 2, 90f), 3.2f, 90f, 4f, _ => false), Is.EqualTo((0, 0)), "Out of its reach.");
        }

        [Test]
        public void TheBeam_SkipsNobody_HoweverSlowTheMachine()
        {
            Assert.That(Stand(new SweepState(3f, 0.5f, 0.3f, 2, 90f), 2.8f, 170f, 180f / 170f * 5f, _ => false, step: 0.1f).Hits, Is.EqualTo(5));
        }

        [Test]
        public void WhoeverLandsOnIt_IsHitAllTheSame()
        {
            var beam = new SweepState(3f, 0.5f, 0.3f, 2, 0f);
            beam.Tick(Step, 20f);
            Assert.That(beam.Meet(0, new Vector2(0f, 1f), above: true), Is.EqualTo(SweepMeeting.None));
            beam.Tick(Step, 20f);
            Assert.That(beam.Meet(0, new Vector2(0f, 1f), above: false), Is.EqualTo(SweepMeeting.Hit));
            beam.Tick(Step, 20f);
            Assert.That(beam.Meet(0, new Vector2(0f, 1f), above: false), Is.EqualTo(SweepMeeting.None), "Once.");
        }

        [Test]
        public void ItTellsWhenItComes_WhicheverWayItTurns()
        {
            var beam = new SweepState(3f, 0.5f, 0.3f, 2, 60f);
            var north = new Vector2(0f, 2f);
            Assert.That(beam.TimeTo(north, 90f), Is.EqualTo(120f / 90f).Within(0.01f));
            Assert.That(beam.TimeTo(north, -90f), Is.EqualTo(60f / 90f).Within(0.01f));
            Assert.That(beam.TimeTo(new Vector2(0f, 9f), 90f), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void OneWhoJumpsInTime_ClearsEveryBeam()
        {
            // The jump: 0.55 s in the air, 1.6 m high.
            const float air = 0.55f, high = 1.6f;
            var speeds = new List<float> { _config.BeamTurns, _config.BeamFastest };
            speeds.AddRange(_config.CourseBeams);
            foreach (float speed in speeds)
            {
                foreach (float far in new[] { 1.8f, 2.2f })
                {
                    float jumped = float.PositiveInfinity;
                    (int hits, int overs) = Stand(new SweepState(4.5f, 0.5f, _config.BeamHalfWidth, 2, 90f), far, speed, 8f, comes =>
                    {
                        jumped = jumped > air + 0.1f && comes < air * 0.5f ? 0f : jumped + Step;
                        float t = Mathf.Clamp01(jumped / air) * 2f - 1f;
                        return high * (1f - t * t) > _config.BeamHeight;
                    });
                    Assert.That(hits, Is.Zero, $"{speed} degrees a second, {far} m out");
                    Assert.That(overs, Is.GreaterThan(1));
                }
            }
        }

        // ---- Stones, rafts and the row -----------------------------------------------------------------------------------

        [Test]
        public void AStone_GoesDownUnderWhoeverDawdles_AndComesBack()
        {
            var stone = new StoneState(isCalled: false, holds: 0.9f, sinks: 0.7f, under: 1.4f, rises: 0.7f);
            for (int i = 0; i < 300; i++)
            {
                stone.Tick(Step, false);
            }

            Assert.That(stone.IsUp, Is.True, "Nobody stood on it.");
            stone.Tick(Step, true);
            float up = 0f, trembled = 0f;
            for (; stone.IsUp && up < 3f; up += Step)
            {
                stone.Tick(Step, false);
                trembled = Mathf.Max(trembled, stone.Tremble);
            }

            Assert.That(up, Is.InRange(0.8f, 1.1f), "One step sets it off.");
            Assert.That(trembled, Is.GreaterThan(0.5f), "It says so first.");
            float gone = 0f;
            for (; !stone.IsUp && gone < 6f; gone += Step)
            {
                stone.Tick(Step, false);
            }

            Assert.That(gone, Is.InRange(2.6f, 3.1f));
        }

        [Test]
        public void ACalledStone_ComesWhenCalled_AndStaysForItsTime()
        {
            var stone = new StoneState(isCalled: true, holds: 5f, sinks: 0.7f, under: 1.4f, rises: 0.7f);
            stone.Tick(1f, true);
            Assert.That(stone.Down, Is.EqualTo(1f));
            stone.Call();
            for (float t = 0f; t < 4.5f; t += Step)
            {
                stone.Tick(Step, true);
            }

            Assert.That(stone.IsUp, Is.True);
            Assert.That(stone.Tremble, Is.GreaterThan(0f));
            stone.Call();
            for (float t = 0f; t < 4.5f; t += Step)
            {
                stone.Tick(Step, true);
            }

            Assert.That(stone.IsUp, Is.True, "Called once more it stays as long again.");
            for (float t = 0f; t < 2f; t += Step)
            {
                stone.Tick(Step, true);
            }

            Assert.That(stone.Down, Is.EqualTo(1f));
        }

        [Test]
        public void TheRaft_CrossesWhenCalled_RestsAndComesBack()
        {
            var raft = new RaftState(isCalled: true, waits: 0.4f, crosses: 2f, rests: 2f);
            for (float t = 0f; t < 5f; t += Step)
            {
                raft.Tick(Step);
            }

            Assert.That(raft.Share, Is.Zero, "It waits to be called.");
            Assert.That(raft.Call(), Is.True);
            Assert.That(raft.Call(), Is.False, "It is on its way already.");
            float over = 0f, last = 0f;
            for (; raft.Phase != RaftPhase.There && over < 5f; over += Step)
            {
                raft.Tick(Step);
                Assert.That(raft.Share - last, Is.InRange(0f, 0.03f), "Softly.");
                last = raft.Share;
            }

            Assert.That(over, Is.InRange(2.3f, 2.5f));
            float back = 0f;
            for (; raft.Phase != RaftPhase.Here && back < 9f; back += Step)
            {
                raft.Tick(Step);
            }

            Assert.That(back, Is.InRange(3.9f, 4.2f));
            Assert.That(raft.Share, Is.Zero);
        }

        [Test]
        public void TheShuttle_GoesToAndFroForEver()
        {
            var raft = new RaftState(isCalled: false, waits: 0.6f, crosses: 1.9f, rests: 0.6f);
            Assert.That(raft.Call(), Is.False);
            int arrivals = 0;
            for (float t = 0f; t < 30f; t += Step)
            {
                arrivals += raft.Tick(Step) && raft.Phase == RaftPhase.There ? 1 : 0;
            }

            Assert.That(arrivals, Is.EqualTo(6));
        }

        [Test]
        public void TheRow_IsStruckInTurn_AndTheLastOneOnlyOutOfARoll()
        {
            var row = new QuickRowState(new[] { 1.5f, 1.2f, 0.85f }, rest: 2f);
            Assert.That(row.Count, Is.EqualTo(4));
            Assert.That(row.Strike(0, 1, false), Is.EqualTo(RowAnswer.Nothing));
            for (int i = 0; i < 3; i++)
            {
                Assert.That(row.Strike(0, i, false), Is.EqualTo(RowAnswer.Right));
                Assert.That(row.Next(0), Is.EqualTo(i + 1));
                Assert.That(row.Next(1), Is.Zero, "Everybody has their own way along it.");
            }

            Assert.That(row.Strike(0, 3, false), Is.EqualTo(RowAnswer.Wrong));
            Assert.That(row.Strike(0, 3, true), Is.EqualTo(RowAnswer.Done));
            Assert.That(row.Next(0), Is.EqualTo(-1), "It rests.");
            row.Tick(0, 2.1f);
            Assert.That(row.Next(0), Is.Zero);
        }

        [Test]
        public void TheRow_GoesOut_ForWhoeverIsTooSlow()
        {
            var row = new QuickRowState(new[] { 1.5f, 1.2f, 0.85f }, rest: 2f);
            row.Strike(0, 0, false);
            Assert.That(row.Tick(0, 1.4f), Is.False);
            row.Strike(0, 1, false);
            Assert.That(row.Tick(0, 1.1f), Is.False, "Each one gives its own time.");
            Assert.That(row.Tick(0, 0.2f), Is.True);
            Assert.That(row.Next(0), Is.Zero);
            Assert.That(row.Strike(0, 2, false), Is.EqualTo(RowAnswer.Nothing));
        }

        // ---- The course --------------------------------------------------------------------------------------------------

        static readonly Vector3[] Way = { Vector3.zero, new Vector3(10f, 1f, 0f), new Vector3(20f, 2f, 0f), new Vector3(20f, 5f, 10f) };

        static CourseRun Run() => new CourseRun(Way, reach: 2.5f, strayFrom: 12f, strayTime: 3f);

        /// <summary>Stands there on the ground, out of the gate and on the course's side.</summary>
        static bool At(CourseRun run, Vector3 at, float time = Step) => run.Tick(time, at, grounded: true, inGate: false, beyond: true);

        [Test]
        public void TheClock_RunsFromTheGateToTheBell()
        {
            CourseRun run = Run();
            At(run, Way[1], 1f);
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Off), "Nobody runs who didn't start in the gate.");
            run.Tick(5f, Way[0], true, inGate: true, beyond: false);
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Ready));
            At(run, new Vector3(2f, 0f, 0f));
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Running));
            Assert.That(run.Time, Is.Zero, "Waiting in the gate costs nothing.");
            Assert.That(run.Finish(), Is.False, "The bell alone is no way.");
            for (int i = 1; i < Way.Length; i++)
            {
                Assert.That(At(run, Way[i], 2f), Is.True);
                Assert.That(run.Reached, Is.EqualTo(i));
                Assert.That(run.Back, Is.EqualTo(Way[i]));
            }

            Assert.That(run.IsAtBell, Is.True);
            Assert.That(run.Finish(), Is.True);
            Assert.That(run.Time, Is.EqualTo(6f).Within(0.001f));
            At(run, Way[3], 5f);
            Assert.That(run.Time, Is.EqualTo(6f).Within(0.001f), "It stands.");
            Assert.That(run.Finish(), Is.False, "Once for each run.");
        }

        [Test]
        public void NoPlace_CanBeLeftOut_NorReachedFromTheAir()
        {
            CourseRun run = Run();
            run.Tick(Step, Way[0], true, inGate: true, beyond: false);
            At(run, new Vector3(2f, 0f, 0f));
            At(run, Way[2]);
            Assert.That(run.Reached, Is.Zero);
            run.Tick(Step, Way[1], grounded: false, inGate: false, beyond: true);
            Assert.That(run.Reached, Is.Zero);
            At(run, Way[1] + Vector3.down * 3f);
            Assert.That(run.Reached, Is.Zero, "A storey below is somewhere else.");
        }

        [Test]
        public void WhoeverWalksOutTheOtherSide_OrStraysForLong_HasNoClock()
        {
            CourseRun run = Run();
            run.Tick(Step, Way[0], true, inGate: true, beyond: false);
            run.Tick(Step, Vector3.left * 3f, true, inGate: false, beyond: false);
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Off));

            run.Tick(Step, Way[0], true, inGate: true, beyond: false);
            At(run, new Vector3(2f, 0f, 0f));
            At(run, new Vector3(5f, 0f, -20f), 2f);
            At(run, new Vector3(5f, 0f, 1f), 2f);
            At(run, new Vector3(5f, 0f, -20f), 2f);
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Running), "They came back in between.");
            At(run, new Vector3(5f, 0f, -20f), 2f);
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Off));
        }

        [Test]
        public void WhoeverFalls_IsPutBackAMomentLater()
        {
            var fall = new FallWatch(fallsFrom: 2.2f, backAfter: 0.6f);
            Assert.That(fall.Tick(Step, 6f, true, false, true), Is.False);
            Assert.That(fall.Tick(Step, 4f, false, false, true), Is.False);
            Assert.That(fall.IsFalling, Is.False, "A little drop belongs to it.");
            fall.Tick(Step, 3.7f, false, false, true);
            Assert.That(fall.IsFalling, Is.True);
            Assert.That(fall.Tick(0.5f, 1f, true, false, true), Is.False);
            Assert.That(fall.Tick(0.2f, 1f, true, false, true), Is.True);
            Assert.That(fall.IsFalling, Is.False);
            Assert.That(fall.Tick(Step, 1f, false, false, true), Is.False, "What they stood on before is forgotten.");
        }

        [Test]
        public void IntoTheWater_IsAFall_ALongDropOnlyWhereItCounts()
        {
            var fall = new FallWatch(2.2f, 0.6f);
            fall.Tick(Step, 6f, true, false, true);
            fall.Tick(Step, 1f, false, false, drops: false);
            Assert.That(fall.IsFalling, Is.False);
            fall.Tick(Step, 0.2f, true, inWater: true, drops: false);
            Assert.That(fall.IsFalling, Is.True);
        }

        [Test]
        public void TheBestTimes_AreKept_ForEachPlayer()
        {
            var records = new CourseRecords();
            Assert.That(records.Fastest, Is.EqualTo(-1));
            Assert.That(records.Enter(1, 50f), Is.True);
            Assert.That(records.Enter(1, 52f), Is.False);
            Assert.That(records.Enter(0, 48.5f), Is.True);
            Assert.That(records.Enter(0, 0f), Is.False, "Nobody needs no time at all.");
            Assert.That(records.Enter(9, 3f), Is.False);
            Assert.That(records.Fastest, Is.Zero);

            CourseRecords read = CourseRecords.From(records.ToJson());
            Assert.That(read.Best, Is.EqualTo(records.Best));
            Assert.That(read.Best.Length, Is.EqualTo(PlayerDeviceRoster.MaxPlayers));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not ours")]
        [TestCase("{\"Best\":[-3,1]}")]
        public void WhatCannotBeRead_BeginsAgain(string kept)
        {
            CourseRecords read = CourseRecords.From(kept);
            Assert.That(read.Best.Length, Is.EqualTo(PlayerDeviceRoster.MaxPlayers));
            Assert.That(read.Has(0), Is.False);
        }

        // ---- The ring and its panel --------------------------------------------------------------------------------------

        [Test]
        public void NeverMoreThanFive_AndNeverManyOfOneThatStrikesFromAfar()
        {
            Assert.That(RingRules.MayCome(5, 0, 5, 0, 0, false, 0, 2), Is.EqualTo(5));
            Assert.That(RingRules.MayCome(5, 3, 5, 0, 0, false, 0, 2), Is.EqualTo(2));
            Assert.That(RingRules.MayCome(3, 5, 5, 0, 0, false, 0, 2), Is.Zero);
            Assert.That(RingRules.MayCome(5, 1, 5, 1, 2, false, 0, 2), Is.EqualTo(1), "No more of this kind.");
            Assert.That(RingRules.MayCome(5, 1, 5, 0, 0, true, 1, 2), Is.EqualTo(1), "No more that shoot.");
            Assert.That(RingRules.MayCome(5, 7, 5, 0, 0, false, 0, 2), Is.Zero);
        }

        [Test]
        public void TheyComeAllRoundTheRing()
        {
            Vector3[] spots = Enumerable.Range(0, 8).Select(i => RingRules.Spot(new Vector3(0f, -1f, -31f), 9f, i, 8)).ToArray();
            Assert.That(spots.Distinct().Count(), Is.EqualTo(8));
            Assert.That(spots.All(spot => Mathf.Abs(Vector3.Distance(spot, new Vector3(0f, -1f, -31f)) - 9f) < 0.001f), Is.True);
        }

        [Test]
        public void OnThePanel_OneGetsToEveryCell_AndFallsOffNoEdge()
        {
            // Five numbers, 22 foes and 10 bosses in rows of three, three tools and the way back.
            int[] cells = { 5, 3, 3, 3, 3, 3, 3, 3, 1, 3, 3, 3, 1, 3, 1 }, columns = { 5, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 1 };
            var rows = new PanelRows(cells, columns);
            Assert.That(rows.Count, Is.EqualTo(41));
            var seen = new HashSet<int> { 0 };
            var next = new Queue<int>(seen);
            while (next.Count > 0)
            {
                int at = next.Dequeue();
                foreach (Vector2Int way in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    int to = rows.Step(at, way);
                    Assert.That(to, Is.InRange(0, rows.Count - 1));
                    if (seen.Add(to))
                    {
                        next.Enqueue(to);
                    }
                }
            }

            Assert.That(seen.Count, Is.EqualTo(rows.Count));
            Assert.That(rows.Step(0, Vector2Int.up), Is.Zero);
            Assert.That(rows.Step(4, Vector2Int.down), Is.EqualTo(7), "From the fifth number to the third foe, which is nearest below.");
            Assert.That(rows.Step(rows.Count - 1, Vector2Int.down), Is.EqualTo(rows.Count - 1));
        }

        // ---- The numbers -------------------------------------------------------------------------------------------------

        [Test]
        public void EveryBlowIsAnnouncedLongEnough()
        {
            Assert.That(_config.ArrowDraw, Is.GreaterThanOrEqualTo(0.45f));
            Assert.That(_config.ParryWindups.Length, Is.EqualTo(3));
            Assert.That(_config.ParryWindups, Is.Ordered.Descending);
            Assert.That(_config.ParryWindups.Min(), Is.GreaterThanOrEqualTo(ParryCue.Lead), "The sign shows for its whole time.");
            Assert.That(_config.MostFoes, Is.LessThanOrEqualTo(5));
        }

        [Test]
        public void TheRowGetsFaster_ButEveryTargetCanBeReached()
        {
            Assert.That(_config.RowWindows, Is.Ordered.Descending);
            // The last one stands 4.6 m from the one before, of which a blade reaches 1.6 m; one runs 7 m/s, and the blow takes a moment.
            Assert.That(_config.RowWindows.Last(), Is.GreaterThan((4.6f - 1.6f) / 7f + 0.25f));
        }

        [Test]
        public void TheMeshesOfTheCourse_LookOutwards()
        {
            const string folder = "Assets/Echo/Art/Environments/TrainingCourse";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                Assert.Ignore("The training ground hasn't been built yet.");
            }

            foreach (string path in AssetDatabase.FindAssets("t:Mesh", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                Vector3[] points = mesh.vertices, normals = mesh.normals;
                int[] faces = mesh.triangles;
                for (int i = 0; i < faces.Length; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                    Vector3 looks = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                    Assert.That(Vector3.Dot(looks, normals[a] + normals[b] + normals[c]), Is.GreaterThanOrEqualTo(-1e-6f), $"{mesh.name}, triangle {i / 3}");
                }
            }
        }
    }
}
