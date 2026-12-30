using System.Collections.Generic;
using Echo.Bosses;
using Echo.Capital;
using Echo.Combat;
using Echo.Level;
using Echo.Tutorial;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>"Clear next puzzle" (N376): which one is next, and riddles that are done for the party in the middle of play.</summary>
    public class ClearPuzzleTests
    {
        const float Step = 1f / 60f;

        readonly List<Object> _made = new List<Object>();

        T Config<T>() where T : ScriptableObject
        {
            T config = ScriptableObject.CreateInstance<T>();
            _made.Add(config);
            return config;
        }

        [TearDown]
        public void TearDown()
        {
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
        }

        static RiddleSpot Along(float north, bool isSolved = false, float away = 0f) => new RiddleSpot(0, north, away, isSolved);
        static RiddleSpot At(int step, float away, bool isSolved = false, float north = 0f) => new RiddleSpot(step, north, away, isSolved);

        // ---- The order ----------------------------------------------------------------------------------------------

        [Test]
        public void NothingToWorkOut_NothingIsNext()
        {
            Assert.That(RiddleOrder.Next(new RiddleSpot[0]), Is.EqualTo(-1));
            Assert.That(RiddleOrder.Next(new[] { Along(10f, isSolved: true), At(1, 0f, isSolved: true) }), Is.EqualTo(-1));
        }

        [Test]
        public void TheFirstUnsolvedOneOnTheWayNorth_IsNext_HoweverNearAnotherOneIs()
        {
            Assert.That(RiddleOrder.Next(new[] { Along(120f, away: 2f), Along(31f, away: 90f), Along(62f, away: 60f) }), Is.EqualTo(1));
            Assert.That(RiddleOrder.Next(new[] { Along(120f), Along(31f, isSolved: true), Along(62f) }), Is.EqualTo(2));
            Assert.That(RiddleOrder.Next(new[] { Along(120f, isSolved: true), Along(31f, isSolved: true), Along(62f) }), Is.EqualTo(2),
                "One further on may be open already: this one still bars the way.");
        }

        [Test]
        public void WhereTheStageWinds_TheStepsCount()
        {
            Assert.That(RiddleOrder.Next(new[] { At(3, 1f, north: 90f), At(4, 1f, north: 50f), At(1, 40f, north: 14f), At(2, 20f, north: 26f) }), Is.EqualTo(2));
            Assert.That(RiddleOrder.Next(new[] { At(3, 1f, north: 90f), At(4, 1f, north: 50f), At(1, 40f, isSolved: true), At(2, 20f, isSolved: true) }), Is.EqualTo(0));
            Assert.That(RiddleOrder.Next(new[] { At(1, 1f), Along(200f, away: 90f) }), Is.EqualTo(1), "What stands right across the way comes first.");
        }

        [Test]
        public void WhatLiesBehindALaterStep_IsLeftAlone()
        {
            RiddleSpot[] crossedWithoutIt = { At(1, 40f), At(2, 60f, isSolved: true), At(3, 5f), At(4, 30f) };
            Assert.That(RiddleOrder.Next(crossedWithoutIt), Is.EqualTo(2));
            Assert.That(RiddleOrder.Next(new[] { At(1, 40f), At(2, 60f), At(3, 5f, isSolved: true), At(4, 30f, isSolved: true) }), Is.EqualTo(-1));
        }

        [Test]
        public void SideBySide_TheOneTheyAreAtIsNext()
        {
            Assert.That(RiddleOrder.Next(new[] { At(1, 50f, north: 37f), At(1, 4f, north: 70f), At(1, 30f, north: 76f) }), Is.EqualTo(1));
            Assert.That(RiddleOrder.Next(new[] { At(1, 50f), At(1, 4f, isSolved: true), At(1, 30f) }), Is.EqualTo(2));
        }

        // ---- In the middle of play ----------------------------------------------------------------------------------

        [Test]
        public void ALesson_IsPassedForEverybody_AlsoBeforeItBegins()
        {
            var config = Config<TutorialConfig>();
            var progress = new TutorialProgress(config, new[] { 3f, 3f, 2.5f, 1.5f, 14f });
            TutorialPlayer[] Two(float z) => new[] { new TutorialPlayer(1, new Vector3(0f, 0f, z), false), new TutorialPlayer(2, new Vector3(0f, 0f, z - 1f), false) };
            progress.Tick(Step, Two(5f), true, false);
            progress.Pass(Lesson.Combo);
            Assert.That(progress.IsDone(Lesson.Combo) && progress.IsSeamOpen(Lesson.Combo), Is.True);
            Assert.That(progress.HasPassed(Lesson.Combo, 1) && progress.HasPassed(Lesson.Combo, 2), Is.True, "Nobody is called for it any more.");
            Assert.That(progress.IsSeamOpen(Lesson.Dodge), Is.False, "Only the one.");

            float combo = config.Settings(Lesson.Combo).TriggerZ;
            for (float z = 5f; z < combo + 3f; z += 0.1f)
            {
                progress.Tick(Step, Two(z), true, false);
                Assert.That(progress.Demo, Is.Not.EqualTo(Lesson.Combo), "Its memory doesn't play for a lesson that is over.");
            }

            Assert.That(progress.IsDone(Lesson.Combo), Is.True);
        }

        [Test]
        public void ALesson_InTheMiddleOfIt_AfterOneOfTwoHasPassed()
        {
            var config = Config<TutorialConfig>();
            var progress = new TutorialProgress(config, new[] { 0.1f, 0.1f, 0.1f, 0.1f, 0.1f });
            float dodge = config.Settings(Lesson.Dodge).TriggerZ;
            for (float z = 0f; z < dodge + 2f; z += 0.1f)
            {
                progress.Tick(Step, new[] { new TutorialPlayer(1, new Vector3(0f, 0f, z), false), new TutorialPlayer(2, new Vector3(0f, 0f, z), false) }, true, false);
            }

            Assert.That(progress.ReportSuccess(Lesson.Dodge, 1), Is.False);
            Assert.That(progress.IsSeamOpen(Lesson.Dodge), Is.False);
            progress.Pass(Lesson.Dodge);
            Assert.That(progress.IsDone(Lesson.Dodge) && progress.HasPassed(Lesson.Dodge, 2), Is.True);
        }

        [Test]
        public void AMoveDoor_OpensAsUnderTheRightBlow()
        {
            var door = new MoveDoorState(GuardMove.Aerial, clearAfter: 0.5f, nudgeTime: 1f, swings: 2f);
            door.Open();
            Assert.That(door.IsOpen, Is.True);
            Assert.That(door.WayClear, Is.False, "Its pieces are still on their way.");
            door.Tick(0.6f);
            Assert.That(door.WayClear, Is.True);
            door.Open();
            Assert.That(door.SinceOpened, Is.EqualTo(0.6f).Within(0.001f), "Open it stays as it is.");
        }

        [Test]
        public void TheScales_ComeLevelByThemselves_WhateverStandsOnThem()
        {
            var scales = new Scales(Config<CapitalConfig>());
            for (float t = 0f; t < 6f; t += Step)
            {
                scales.Tick(Step, 1f, 5f);
            }

            float risen = scales.Rise(0);
            Assert.That(risen, Is.GreaterThan(0.5f));
            scales.CutAll();
            Assert.That(scales.IsFree, Is.True);
            Assert.That(scales.Rise(0), Is.EqualTo(risen), "Nobody is dropped.");
            for (float t = 0f; t < 20f; t += Step)
            {
                float was = scales.Rise(0);
                scales.Tick(Step, 1f, 5f);
                Assert.That(was - scales.Rise(0), Is.LessThan(0.2f));
            }

            Assert.That(scales.Rise(0), Is.Zero);
        }

        /// <summary>Strikes it toward a place, softly when it is close, until something happens there.</summary>
        static void DriveTo(LadleRing ring, float place, float near, LadleEvent happens)
        {
            LadleEvent one = LadleEvent.None;
            for (float t = 0f; t < 60f && one == LadleEvent.None; t += Step)
            {
                float left = Mathf.DeltaAngle(ring.Bearing, place), off = Mathf.Abs(left);
                if (off > near && Mathf.Abs(ring.Spin) < 4f)
                {
                    ring.Strike(Mathf.Sign(left) * (off < near + 11f ? 0.02f : 1f), off > 95f);
                }

                one = ring.Tick(Step);
            }

            Assert.That(one, Is.EqualTo(happens));
        }

        [Test]
        public void TheLadle_IsLeftInPeace_AlsoWhileItPours()
        {
            var config = Config<AshforgeConfig>();
            var moulds = new[] { 20f, 170f, 225f, 320f };
            var ring = new LadleRing(config, 90f, moulds, 1) { Together = true };
            DriveTo(ring, 90f, config.SettleAngle, LadleEvent.Filled);
            DriveTo(ring, moulds[2], config.WrongAngle, LadleEvent.Tips);
            Assert.That(ring.PouringInto, Is.GreaterThanOrEqualTo(0), "It pours.");
            ring.Restore();
            Assert.That(ring.IsCast, Is.True);
            for (float t = 0f; t < 10f; t += Step)
            {
                Assert.That(ring.Tick(Step), Is.EqualTo(LadleEvent.None), "Nothing is spoiled, and nobody is called for it.");
            }
        }

        [Test]
        public void TheLagoon_RisesAtOnce_ButWaitsForWhoeverIsBelow()
        {
            var work = new LagoonWork(2, 1f, 2f) { Hold = 0.5f };
            bool[] none = new bool[2];
            work.Open();
            Assert.That(work.IsOpen, Is.True);
            Assert.That(work.Turned(0) + work.Turned(1), Is.EqualTo(2f), "Both wheels stand where they would.");
            work.Waits = true;
            Assert.That(work.Tick(1f, none), Is.False);
            Assert.That(work.Level, Is.Zero);
            work.Waits = false;
            work.Tick(1f, none);
            Assert.That(work.Level, Is.EqualTo(0.5f).Within(0.01f));
            work.Waits = true;
            work.Tick(5f, none);
            Assert.That(work.Level, Is.EqualTo(0.5f).Within(0.01f), "It doesn't go down for them either.");
            work.Waits = false;
            work.Tick(1f, none);
            Assert.That(work.IsHigh, Is.True);
        }

        [Test]
        public void TheRunawayWinch_IsHeld_AndWindsTheBridgeUpAsAlways([Values(1, 2, 4)] int players)
        {
            var config = Config<LastSpanConfig>();
            var winch = new WinchRiddle(config, new Vector2(-4.9f, 0f), new Vector2(4.9f, 0f), new Vector2(0f, -4.9f), new Vector2(0f, 4.9f));
            for (float t = 0f; t < 3f; t += Step)
            {
                winch.Tick(Step, players);
            }

            winch.Hold();
            Assert.That(winch.State, Is.EqualTo(WinchState.Held));
            Assert.That(winch.Hauled, Is.Zero, "The bridge isn't up by magic.");
            float hauls = 0f;
            for (; hauls < 20f && winch.Hauled < 1f; hauls += Step)
            {
                winch.Tick(Step, players);
                Assert.That(winch.Strikes(0, new Vector2(2f, 0f), 0f), Is.False, "Its lines are still.");
            }

            Assert.That(hauls, Is.EqualTo(config.HaulTime).Within(0.1f));
        }
    }
}
