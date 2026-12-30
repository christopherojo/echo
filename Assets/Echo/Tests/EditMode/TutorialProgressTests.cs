using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The stretch from the first arch to the Fractured Bridge: sequencing, chains and drills.</summary>
    public class TutorialProgressTests
    {
        const float Dt = 1f / 60f;
        static readonly float[] Durations = { 3f, 3f, 2.5f, 1.5f, 430f / 30f };

        TutorialConfig _config;
        TutorialProgress _progress;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<TutorialConfig>();
            _progress = new TutorialProgress(_config, Durations);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        static TutorialPlayer At(int id, float z, bool teleported = false) => new TutorialPlayer(id, new Vector3(0f, 0f, z), teleported);

        void Tick(params TutorialPlayer[] players) => _progress.Tick(Dt, players, true, false);

        void Run(float seconds, params TutorialPlayer[] players)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                Tick(players);
            }
        }

        /// <summary>Walks player 1 from one Z to another in small steps.</summary>
        void Walk(float from, float to, params TutorialPlayer[] others)
        {
            var players = new List<TutorialPlayer>(others);
            players.Insert(0, At(1, from));
            for (float z = from; z <= to; z += 0.1f)
            {
                players[0] = At(1, z);
                _progress.Tick(Dt, players, true, false);
            }

            players[0] = At(1, to);
            _progress.Tick(Dt, players, true, false);
        }

        [Test]
        public void Pursuit_WaitsForTheFirstArch()
        {
            _progress.Tick(Dt, new[] { At(1, 12f) }, false, false);
            _progress.Tick(Dt, new[] { At(1, 14f) }, false, false);
            Assert.That(_progress.PhaseOf(Lesson.Pursuit), Is.EqualTo(LessonPhase.Waiting));

            // The partner comes through the arch later: the leader, already past 13, still starts it.
            _progress.Tick(Dt, new[] { At(1, 14f) }, true, false);
            Assert.That(_progress.PhaseOf(Lesson.Pursuit), Is.Not.EqualTo(LessonPhase.Waiting));
        }

        [Test]
        public void Pursuit_StartsOnCrossing_PlaysOnce_ThenCompletesAt32()
        {
            Walk(12f, 13.5f);
            Assert.That(_progress.Demo, Is.EqualTo(Lesson.Pursuit));
            Assert.That(_progress.DemoCount(Lesson.Pursuit), Is.EqualTo(1));
            Run(3.2f, At(1, 13.5f));
            Assert.That(_progress.Demo, Is.Null, "Non-looping.");
            Assert.That(_progress.DemoCount(Lesson.Pursuit), Is.EqualTo(1));

            Walk(13.5f, 32.5f);
            Assert.That(_progress.IsDone(Lesson.Pursuit), Is.True);
        }

        [Test]
        public void Stage_IsHeld_WhileTheOpeningGuideFades()
        {
            _progress.Tick(Dt, new[] { At(1, 12f) }, true, true);
            _progress.Tick(Dt, new[] { At(1, 13.5f) }, true, true);
            _progress.Tick(Dt, new[] { At(1, 13.5f) }, true, true);
            Assert.That(_progress.Demo, Is.Null);
            Tick(At(1, 13.5f));
            Assert.That(_progress.Demo, Is.EqualTo(Lesson.Pursuit), "Starts once the guide has gone.");
        }

        [Test]
        public void TeleportPastATrigger_IsNotACrossing()
        {
            Tick(At(1, 12f));
            Tick(At(1, 40f, teleported: true));
            Assert.That(_progress.PhaseOf(Lesson.Pursuit), Is.EqualTo(LessonPhase.Waiting));
            Assert.That(_progress.PhaseOf(Lesson.Combo), Is.EqualTo(LessonPhase.Waiting));
            Assert.That(_progress.CheckpointReached, Is.EqualTo(-1));
        }

        [Test]
        public void LongTick_SkippingTriggers_StillCountsThem()
        {
            Tick(At(1, 12f));
            Tick(At(1, 35f));
            Assert.That(_progress.PhaseOf(Lesson.Pursuit), Is.Not.EqualTo(LessonPhase.Waiting));
            Assert.That(_progress.PhaseOf(Lesson.Combo), Is.Not.EqualTo(LessonPhase.Waiting));
            Assert.That(_progress.IsDone(Lesson.Pursuit), Is.True);
            Assert.That(_progress.CheckpointReached, Is.EqualTo(-1), "The first one waits behind the first court.");
            Tick(At(1, 53f));
            Assert.That(_progress.CheckpointReached, Is.EqualTo(0));
        }

        [Test]
        public void NeverTwoMemoriesAtOnce_TheNextWaitsItsTurn()
        {
            Walk(12f, 13.5f);
            Tick(At(1, 33f));
            Assert.That(_progress.Demo, Is.EqualTo(Lesson.Pursuit));
            Assert.That(_progress.PhaseOf(Lesson.Combo), Is.EqualTo(LessonPhase.Queued));
            Run(3.1f, At(1, 33f));
            Assert.That(_progress.Demo, Is.EqualTo(Lesson.Combo), "The combo memory follows the pursuit.");
            Assert.That(_progress.IsDone(Lesson.Pursuit), Is.True);
        }

        [Test]
        public void Memory_WaitsBrieflyForAFarPartner()
        {
            Walk(30f, 32.5f, At(2, 14f));
            Assert.That(_progress.Demo, Is.Null, "Partner far behind.");
            Run(_config.PartyWait + 0.1f, At(1, 32.5f), At(2, 14f));
            Assert.That(_progress.Demo, Is.EqualTo(Lesson.Combo), "But not for long.");
            Assert.That(_progress.HasWatched(Lesson.Combo, 1), Is.True);
            Assert.That(_progress.HasWatched(Lesson.Combo, 2), Is.False);
        }

        [Test]
        public void SlowerPlayer_GetsAReplay_WhenTheyArrive()
        {
            Walk(30f, 32.5f, At(2, 14f));
            Run(_config.PartyWait + 3.2f, At(1, 32.5f), At(2, 14f));
            Assert.That(_progress.Demo, Is.Null);
            Tick(At(1, 32.5f), At(2, 31.9f, teleported: true));
            Tick(At(1, 32.5f), At(2, 32.1f));
            Tick(At(1, 32.5f), At(2, 32.1f));
            Assert.That(_progress.Demo, Is.EqualTo(Lesson.Combo));
            Assert.That(_progress.DemoCount(Lesson.Combo), Is.EqualTo(2));
        }

        [Test]
        public void Combo_IdleAfterTheMemory_ComesBackAfterFiveSeconds_ThenHint()
        {
            Walk(30f, 32.5f);
            while (_progress.Demo != null)
            {
                Tick(At(1, 33f));
            }

            Assert.That(_progress.PhaseOf(Lesson.Combo), Is.EqualTo(LessonPhase.Practising));
            Assert.That(_config.ReminderIdle, Is.EqualTo(5f));
            Run(_config.ReminderIdle - 0.2f, At(1, 33f));
            Assert.That(_progress.Demo, Is.Null, "Not before five seconds.");
            Run(0.3f, At(1, 33f));
            Assert.That(_progress.Demo, Is.EqualTo(Lesson.Combo), "Plays once more.");
            Run(3.1f + _config.ReminderIdle + 0.1f, At(1, 33f));
            Assert.That(_progress.HintVisible(Lesson.Combo), Is.True);
            _progress.ReportActivity(Lesson.Combo);
            Assert.That(_progress.HintVisible(Lesson.Combo), Is.False);
        }

        [Test]
        public void Combo_BrokenChains_ShowTheHint_WithoutOpeningTheWayPrematurely()
        {
            Walk(30f, 32.5f);
            Run(3.1f, At(1, 33f));
            for (int i = 1; i < _config.ComboMissesForHint; i++)
            {
                Assert.That(_progress.ReportMiss(Lesson.Combo, 1), Is.False);
            }

            Assert.That(_progress.IsSeamOpen(Lesson.Combo), Is.False);
            Assert.That(_progress.ReportMiss(Lesson.Combo, 1), Is.True);
            Assert.That(_progress.HintVisible(Lesson.Combo), Is.True);
            Assert.That(_progress.IsSeamOpen(Lesson.Combo), Is.False, "PT-15: Players must genuinely pass the lesson before the seam opens.");
            Assert.That(_progress.IsDone(Lesson.Combo), Is.False);
        }

        [Test]
        public void Reminder_ProgressResetsTheWait_MissesAndWanderingDoNot()
        {
            Walk(30f, 32.5f);
            Run(3.1f, At(1, 33f));
            Run(3f, At(1, 33f));
            _progress.ReportActivity(Lesson.Combo); // a new combo step
            Run(3f, At(1, 34f));
            Assert.That(_progress.Demo, Is.Null, "The step restarted the five seconds.");
            Run(2.1f, At(1, 36f));
            Assert.That(_progress.Demo, Is.EqualTo(Lesson.Combo), "Moving about is not progress.");
        }

        [Test]
        public void Reminder_WaitsForACommittedStrike_AndStopsWhenPassedOrAway()
        {
            Walk(30f, 32.5f);
            Run(3.1f, At(1, 33f));
            _progress.HoldReplays = true;
            Run(_config.ReminderIdle + 1f, At(1, 33f));
            Assert.That(_progress.Demo, Is.Null, "Held while a strike is committed.");
            _progress.HoldReplays = false;
            Tick(At(1, 33f));
            Assert.That(_progress.Demo, Is.EqualTo(Lesson.Combo), "Then it plays.");
            Run(3.2f, At(1, 33f));
            _progress.ReportSuccess(Lesson.Combo);
            Run(_config.ReminderIdle * 2f, At(1, 33f));
            Assert.That(_progress.Demo, Is.Null, "No reminders once passed.");
        }

        [Test]
        public void OneSuccess_OpensTheWay()
        {
            Walk(30f, 32.5f);
            Assert.That(_progress.IsSeamOpen(Lesson.Combo), Is.False);
            _progress.ReportSuccess(Lesson.Combo);
            Assert.That(_progress.IsSeamOpen(Lesson.Combo), Is.True);
            Assert.That(_progress.IsDone(Lesson.Combo), Is.True);
        }

        [Test]
        public void SuccessBeforeTheTrigger_DoesNothing()
        {
            _progress.ReportSuccess(Lesson.Dodge);
            Assert.That(_progress.IsSeamOpen(Lesson.Dodge), Is.False);
        }

        [Test]
        public void TwoPlayers_BothMustPassLesson_BeforeSeamOpens_OrPartnerLeaves()
        {
            Walk(30f, 50.5f, At(2, 50.5f));
            Assert.That(_progress.IsSeamOpen(Lesson.Dodge), Is.False);

            // Player 1 passes: seam stays closed until Player 2 also passes (PT-15).
            Assert.That(_progress.ReportSuccess(Lesson.Dodge, 1), Is.False);
            Assert.That(_progress.HasPassed(Lesson.Dodge, 1), Is.True);
            Assert.That(_progress.HasPassed(Lesson.Dodge, 2), Is.False);
            Assert.That(_progress.IsSeamOpen(Lesson.Dodge), Is.False, "Seam waits for Player 2.");
            Assert.That(_progress.IsDone(Lesson.Dodge), Is.False);

            // Player 2 passes: now both passed and the seam opens!
            Assert.That(_progress.ReportSuccess(Lesson.Dodge, 2), Is.True);
            Assert.That(_progress.IsSeamOpen(Lesson.Dodge), Is.True);
            Assert.That(_progress.IsDone(Lesson.Dodge), Is.True);

            // Next court: P1 passes Parry, then P2 leaves -> seam re-evaluates and opens immediately.
            Walk(66f, 68.5f, At(2, 68.5f));
            Assert.That(_progress.ReportSuccess(Lesson.Parry, 1), Is.False);
            Assert.That(_progress.IsSeamOpen(Lesson.Parry), Is.False);
            Tick(At(1, 70f)); // P2 left
            Assert.That(_progress.IsSeamOpen(Lesson.Parry), Is.True);
            Assert.That(_progress.IsDone(Lesson.Parry), Is.True);
        }

        [Test]
        public void TwoMisses_ShowHint_WithoutPrematurelyOpeningTheWay()
        {
            Walk(30f, 68.5f);
            Assert.That(_progress.ReportMiss(Lesson.Parry, 1), Is.False);
            Assert.That(_progress.IsSeamOpen(Lesson.Parry), Is.False);
            Assert.That(_progress.ReportMiss(Lesson.Parry, 1), Is.True);
            Assert.That(_progress.HintVisible(Lesson.Parry), Is.True);
            Assert.That(_progress.IsSeamOpen(Lesson.Parry), Is.False, "PT-15: Seam opens once the required parry streak is completed.");
            Assert.That(_progress.IsDone(Lesson.Parry), Is.False);
        }

        [Test]
        public void ThreeMissesInARow_ReplayTheMemorySlower_EvenInTheMiddleOfTheDrill([Values(Lesson.Dodge, Lesson.Parry)] Lesson lesson)
        {
            float z = lesson == Lesson.Dodge ? 51f : 70f;
            Walk(30f, z);
            _progress.HoldReplays = true;
            Run(30f, At(1, z));
            Assert.That(_progress.Demo, Is.Null);
            int shown = _progress.DemoCount(lesson);
            for (int round = 1; round <= 2; round++)
            {
                _progress.ReportMiss(lesson, 1);
                _progress.ReportMiss(lesson, 1);
                Tick(At(1, z));
                Assert.That(_progress.Demo, Is.Null, "Two are not three.");
                _progress.ReportMiss(lesson, 1);
                Tick(At(1, z));
                Assert.That(_progress.Demo, Is.EqualTo(lesson));
                Assert.That(_progress.DemoSpeed, Is.LessThan(1f));
                Run(30f, At(1, z));
                Assert.That(_progress.DemoCount(lesson), Is.EqualTo(shown + round), "Once for every three.");
            }
        }

        [Test]
        public void ASuccessBetween_OrAPartnersMiss_MakesNoRow()
        {
            Walk(30f, 51f, At(2, 51f));
            _progress.HoldReplays = true;
            Run(30f, At(1, 51f), At(2, 51f));
            _progress.ReportMiss(Lesson.Dodge, 1);
            _progress.ReportMiss(Lesson.Dodge, 1);
            _progress.ReportMiss(Lesson.Dodge, 2);
            _progress.ReportActivity(Lesson.Dodge, 1);
            _progress.ReportMiss(Lesson.Dodge, 1);
            Tick(At(1, 51f), At(2, 51f));
            Assert.That(_progress.Demo, Is.Null);
        }

        [Test]
        public void MissesAreCountedPerPlayer_AndForgottenOnLeave()
        {
            Walk(30f, 50.5f, At(2, 50.5f));
            _progress.ReportMiss(Lesson.Dodge, 1);
            _progress.ReportMiss(Lesson.Dodge, 2);
            Assert.That(_progress.IsSeamOpen(Lesson.Dodge), Is.False);
            Tick(At(1, 51f));
            Assert.That(_progress.MissesOf(Lesson.Dodge, 2), Is.EqualTo(0));
        }

        [Test]
        public void Checkpoints_MoveForwardInOrder_AndNeverBack()
        {
            Walk(30f, 60f);
            Assert.That(_progress.CheckpointReached, Is.EqualTo(0));
            Walk(40f, 45f);
            Assert.That(_progress.CheckpointReached, Is.EqualTo(0));
            Walk(60f, 97f);
            Assert.That(_progress.CheckpointReached, Is.EqualTo(1), "Only two on the way to the village: they don't stand back to back.");
        }

        [Test]
        public void SomebodyBeyondTheLessons_OpensTheirSeams_SoNoCurtainHangsBeforeTheBattle()
        {
            Walk(75f, 81.5f);
            Assert.That(_progress.IsSeamOpen(Lesson.Parry), Is.False);
            Walk(81.5f, 82.5f);
            Assert.That(_progress.IsSeamOpen(Lesson.Parry), Is.True);
        }

        [Test]
        public void Death_PlaysToItsEnd_ThenIsDone()
        {
            Walk(80f, 82.5f);
            Assert.That(_progress.Demo, Is.EqualTo(Lesson.Death));
            int sparks = 0, last = 0;
            bool blow = false;
            for (int i = 0; i < 2000 && _progress.Demo != null; i++)
            {
                Tick(At(1, 82.5f));
                foreach (MemoryBeat contact in _config.DeathContacts)
                {
                    sparks += _progress.CrossedFrame(contact.Frame) ? 1 : 0;
                }

                blow |= _progress.CrossedFrame(_config.DeathBlow.Frame);
            }

            foreach (MemoryBeat contact in _config.DeathContacts)
            {
                Assert.That(contact.Frame, Is.GreaterThan(last), "In order.");
                last = contact.Frame;
            }

            Assert.That(sparks, Is.EqualTo(_config.DeathContacts.Length), "Every clash once.");
            Assert.That(blow, Is.True);
            Assert.That(_config.DeathBlow.Frame, Is.InRange(last + 60, 330), "They part and stand before the charge, and there is time left to sink down.");
            Assert.That(_progress.DemoEndedThisTick, Is.EqualTo(Lesson.Death));
            Assert.That(_progress.DemoTime, Is.EqualTo(Durations[4]).Within(0.001f), "The whole battle, down to the fall (N013).");
            Assert.That(_progress.IsDone(Lesson.Death), Is.True);
        }

        [Test]
        public void ZeroDeltaTime_FreezesTheMemory()
        {
            Walk(12f, 13.5f);
            float time = _progress.DemoTime;
            _progress.Tick(0f, new[] { At(1, 13.5f) }, true, false);
            Assert.That(_progress.DemoTime, Is.EqualTo(time));
        }

        [Test]
        public void CrossedFrame_SeesSkippedFrames()
        {
            Walk(12f, 13.5f);
            _progress.Tick(1f, new[] { At(1, 13.5f) }, true, false);
            Assert.That(_progress.CrossedFrame(16), Is.True);
            Assert.That(_progress.CrossedFrame(59), Is.False);
        }

        // ---- Combo chain ------------------------------------------------------------------------------------------

        [Test]
        public void Chain_ThreeFreshGroundedLightSwings_InOrder_Finishes()
        {
            var chain = new ComboChain(3, 0);
            Assert.That(chain.Observe(1, AttackKind.Light, 0, true), Is.EqualTo(ComboEvent.Step));
            Assert.That(chain.Observe(1, AttackKind.Light, 0, true), Is.EqualTo(ComboEvent.None), "Same swing counted once.");
            Assert.That(chain.Observe(2, AttackKind.Light, 1, true), Is.EqualTo(ComboEvent.Step));
            Assert.That(chain.Observe(3, AttackKind.Light, 2, true), Is.EqualTo(ComboEvent.Finished));
        }

        [Test]
        public void Chain_RestartedChain_ResetsOnlyThePartialChain()
        {
            var chain = new ComboChain(3, 0);
            chain.Observe(1, AttackKind.Light, 0, true);
            chain.Observe(2, AttackKind.Light, 1, true);
            Assert.That(chain.Observe(3, AttackKind.Light, 0, true), Is.EqualTo(ComboEvent.Reset));
            Assert.That(chain.Count, Is.EqualTo(1), "The new swing starts the next chain.");
            chain.Observe(4, AttackKind.Light, 1, true);
            Assert.That(chain.Observe(5, AttackKind.Light, 2, true), Is.EqualTo(ComboEvent.Finished));
        }

        [Test]
        public void Chain_HeavyOrAirSwings_BreakIt()
        {
            var chain = new ComboChain(3, 0);
            chain.Observe(1, AttackKind.Light, 0, true);
            Assert.That(chain.Observe(2, AttackKind.Heavy, 0, true), Is.EqualTo(ComboEvent.Reset));
            chain.Observe(3, AttackKind.Light, 0, true);
            Assert.That(chain.Observe(4, AttackKind.Light, 1, false), Is.EqualTo(ComboEvent.Reset));
            Assert.That(chain.Count, Is.EqualTo(0));
        }

        [Test]
        public void Chain_IgnoresTheSwingInProgressWhenCreated()
        {
            var chain = new ComboChain(3, 7);
            Assert.That(chain.Observe(7, AttackKind.Light, 2, true), Is.EqualTo(ComboEvent.None));
        }

        [Test]
        public void ChainLength_MatchesTheSwordsLightCombo()
        {
            var sword = AssetDatabase.LoadAssetAtPath<ComboConfig>("Assets/Echo/Config/SwordAttacks.asset");
            Assert.That(sword, Is.Not.Null);
            Assert.That(_config.ComboLength, Is.EqualTo(sword.Steps.Length));
        }

        // ---- Drills -----------------------------------------------------------------------------------------------

        [Test]
        public void DodgeDrill_ProgressRestartsAtEachPhase_SoTheAttackerNeverJumpsToTheThrust()
        {
            var drill = new DodgeDrill(_config, new Vector3(-1f, 0f, 57f));
            var player = new Vector3(0f, 0f, 53f);
            while (drill.Phase == DrillPhase.Aiming)
            {
                drill.Tick(Dt, player, false);
            }

            Assert.That(drill.Phase, Is.EqualTo(DrillPhase.Locked));
            Assert.That(drill.PhaseProgress, Is.LessThan(0.1f), "The lock's first tick is the start of the thrust, not its end.");
            while (drill.Phase == DrillPhase.Locked)
            {
                drill.Tick(Dt, player, false);
            }

            Assert.That(drill.PhaseProgress, Is.EqualTo(0f), "Cooldown starts from zero.");
        }

        [Test]
        public void DodgeDrill_KnowsWhenItsThrustLands_FromTheFirstMoment()
        {
            var drill = new DodgeDrill(_config, new Vector3(-1f, 0f, 57f));
            var player = new Vector3(0f, 0f, 53f);
            float before = float.MaxValue;
            while (drill.Tick(Dt, player, false) == DrillResult.None)
            {
                Assert.That(drill.TimeToHit, Is.LessThan(before).And.GreaterThanOrEqualTo(0f), "It only runs down, across the lock too.");
                before = drill.TimeToHit;
            }

            Assert.That(before, Is.LessThan(2.5f * Dt), "It lands when it said.");
            Assert.That(drill.TimeToHit, Is.Zero, "None on its way.");
        }

        static DrillResult RunDodge(DodgeDrill drill, System.Func<float, Vector3> playerAt, System.Func<float, bool> rollingAt)
        {
            for (float t = 0f; t < 5f; t += Dt)
            {
                DrillResult result = drill.Tick(Dt, playerAt(t), rollingAt(t));
                if (result != DrillResult.None)
                {
                    return result;
                }
            }

            return DrillResult.None;
        }

        [Test]
        public void Dodge_StandingInTheLine_Misses()
        {
            var drill = new DodgeDrill(_config, new Vector3(-1f, 0f, 57f));
            Assert.That(RunDodge(drill, _ => new Vector3(0f, 0f, 53f), _ => false), Is.EqualTo(DrillResult.Missed));
        }

        [Test]
        public void Dodge_StepOutAfterTheLock_Passes_RollBuildsThreeConsecutiveStreak_AndMissResets()
        {
            float lockAt = _config.DodgeAimTime;
            Vector3 Step(float t) => t < lockAt + 0.08f ? new Vector3(0f, 0f, 53f) : new Vector3(3.5f, 0f, 53f);

            var walk = new DodgeDrill(_config, new Vector3(-1f, 0f, 57f));
            Assert.That(RunDodge(walk, Step, _ => false), Is.EqualTo(DrillResult.Passed));
            Assert.That(walk.Streak, Is.EqualTo(0), "Walking out without rolling does not advance the dodge streak.");

            var roll = new DodgeDrill(_config, new Vector3(-1f, 0f, 57f));
            Assert.That(roll.RequiredStreak, Is.EqualTo(3));

            // Two consecutive rolls build streak to 2/3, then a miss resets it to 0.
            Assert.That(RunDodge(roll, _ => roll.Phase == DrillPhase.Locked ? new Vector3(3.5f, 0f, 53f) : new Vector3(0f, 0f, 53f),
                _ => roll.Phase == DrillPhase.Locked), Is.EqualTo(DrillResult.PassedWell));
            Assert.That(roll.Streak, Is.EqualTo(1));
            Assert.That(RunDodge(roll, _ => roll.Phase == DrillPhase.Locked ? new Vector3(3.5f, 0f, 53f) : new Vector3(0f, 0f, 53f),
                _ => roll.Phase == DrillPhase.Locked), Is.EqualTo(DrillResult.PassedWell));
            Assert.That(roll.Streak, Is.EqualTo(2));
            Assert.That(RunDodge(roll, _ => new Vector3(0f, 0f, 53f), _ => false), Is.EqualTo(DrillResult.Missed));
            Assert.That(roll.Streak, Is.EqualTo(0), "Getting hit resets consecutive dodge streak.");

            // Three consecutive dodge rolls complete the streak!
            for (int i = 1; i <= 3; i++)
            {
                Assert.That(RunDodge(roll, _ => roll.Phase == DrillPhase.Locked ? new Vector3(3.5f, 0f, 53f) : new Vector3(0f, 0f, 53f),
                    _ => roll.Phase == DrillPhase.Locked), Is.EqualTo(DrillResult.PassedWell));
                Assert.That(roll.Streak, Is.EqualTo(i));
            }

            Assert.That(roll.IsStreakComplete, Is.True);
        }

        [Test]
        public void Dodge_RollingAlongTheLine_Hurts_ButKeepsTheRow_AndSoDoesAnInterruption()
        {
            var drill = new DodgeDrill(_config, new Vector3(-1f, 0f, 57f), streak: 2);
            Assert.That(drill.Streak, Is.EqualTo(2), "What they had managed before they walked away.");
            var player = new Vector3(0f, 0f, 53f);
            Assert.That(RunDodge(drill, _ => player, _ => drill.Phase == DrillPhase.Locked), Is.EqualTo(DrillResult.Missed), "A roll never makes anybody invulnerable.");
            Assert.That(drill.Streak, Is.EqualTo(2), "The right button, the wrong way: that isn't starting over.");
        }

        [TestCase(-12f, 47f)]
        [TestCase(11f, 61f)]
        [TestCase(3f, 55f)]
        public void Dodge_TheAttackerComesNear_WhereverInTheGardenThePlayerStands(float x, float z)
        {
            var player = new Vector3(x, 0f, z);
            LessonSettings garden = _config.Dodge;
            Assert.That(z, Is.InRange(garden.PracticeZ.x, garden.PracticeZ.y));
            var drill = new DodgeDrill(_config, garden.Origin);
            while (drill.Phase == DrillPhase.Aiming)
            {
                drill.Tick(Dt, player, false);
            }

            Assert.That(Vector3.Distance(drill.Origin, player), Is.InRange(_config.DodgeNearest - 0.01f, _config.DodgeFurthest + 0.01f));
            Assert.That(drill.InLane(player), Is.True, "And its lunge reaches them.");
        }

        [Test]
        public void Dodge_MovingBeforeTheLock_StillGetsFollowed()
        {
            var drill = new DodgeDrill(_config, new Vector3(-1f, 0f, 57f));
            float lockAt = _config.DodgeAimTime;
            Assert.That(RunDodge(drill, t => t < lockAt - 0.2f ? new Vector3(0f, 0f, 53f) : new Vector3(3f, 0f, 53f), _ => false),
                Is.EqualTo(DrillResult.Missed), "The trace follows until the tell.");
        }

        [Test]
        public void Parry_FirstContactIsARehearsal_ThenTheWindowCounts()
        {
            var drill = new ParryDrill(_config, rehearse: true);
            DrillResult first = DrillResult.None;
            while (first == DrillResult.None)
            {
                first = drill.Tick(Dt, false);
            }

            Assert.That(first, Is.EqualTo(DrillResult.Rehearsed));
            DrillResult second = DrillResult.None;
            while (second == DrillResult.None)
            {
                second = drill.Tick(Dt, false);
            }

            Assert.That(second, Is.EqualTo(DrillResult.Missed));
            DrillResult third = DrillResult.None;
            while (third == DrillResult.None)
            {
                third = drill.Tick(Dt, true);
            }

            Assert.That(third, Is.EqualTo(DrillResult.Passed));
        }

        [Test]
        public void Parry_TurnedAwayFromTheBlow_IsHit_HoweverWellTimed()
        {
            var drill = new ParryDrill(_config, rehearse: false, streak: 2);
            DrillResult result = DrillResult.None;
            while (result == DrillResult.None)
            {
                result = drill.Tick(Dt, true, facing: false);
            }

            Assert.That(result, Is.EqualTo(DrillResult.WrongWay));
            Assert.That(drill.Struck, Is.True);
            Assert.That(drill.Streak, Is.EqualTo(0));
            drill.Tick(Dt, false);
            Assert.That(drill.Struck, Is.False, "Once.");
        }

        [Test]
        public void Parry_AnUnansweredBlowStrikesOnce_AsItLands_ButNotInTheRehearsal()
        {
            foreach (bool rehearse in new[] { true, false })
            {
                var drill = new ParryDrill(_config, rehearse);
                int struck = 0;
                for (float t = 0f; t < _config.ParryWindup + _config.ParryCooldown - 0.05f; t += Dt)
                {
                    drill.Tick(Dt, false);
                    struck += drill.Struck ? 1 : 0;
                    Assert.That(drill.Struck && drill.SinceContact > 0f, Is.False, "At the contact, not when it is judged.");
                }

                Assert.That(struck, Is.EqualTo(rehearse ? 0 : 1));
            }
        }

        [Test]
        public void ParrySides_WhoeverStillLooksAtTheLastBlow_HasToTurnForTheNext()
        {
            int side = ParrySides.Next(-1, Vector3.zero, null, _config.ParryDistance);
            for (int i = 0; i < ParrySides.Count * 2; i++)
            {
                int next = ParrySides.Next(side, Vector3.zero, null, _config.ParryDistance);
                Assert.That(ParryState.IsFacingIncomingHit(ParrySides.Toward(side), -ParrySides.Toward(next)), Is.False, $"From {side} to {next}.");
                side = next;
            }
        }

        [Test]
        public void ParrySides_NeverWhereThePartnerStands()
        {
            foreach (Vector3 partner in new[] { Vector3.right * 1.6f, Vector3.left * 1.6f, Vector3.back * 1.6f })
            {
                int side = -1;
                for (int i = 0; i < 6; i++)
                {
                    int last = side;
                    side = ParrySides.Next(side, Vector3.zero, new[] { partner }, _config.ParryDistance);
                    Assert.That(side, Is.Not.EqualTo(last), "Another side each time.");
                    Assert.That(Vector3.Distance(partner, ParrySides.Toward(side) * _config.ParryDistance), Is.GreaterThan(1.2f), $"Partner at {partner}, side {side}.");
                }
            }
        }

        [Test]
        public void ParrySides_WithFour_AreFreeOfAllTheOthers_AndIfNoneIs_ThereIsMostRoom()
        {
            Vector3 On(int side) => ParrySides.Toward(side) * _config.ParryDistance;
            var two = new[] { On(0), On(1) };
            Assert.That(ParrySides.Next(-1, Vector3.zero, two, _config.ParryDistance), Is.EqualTo(2), "The only one with nobody in it.");
            Assert.That(ParrySides.Next(0, Vector3.zero, two, _config.ParryDistance), Is.EqualTo(2));

            var three = new[] { On(0), On(1), On(2) + Vector3.back * 0.9f };
            Assert.That(ParrySides.Next(0, Vector3.zero, three, _config.ParryDistance), Is.EqualTo(2), "The one with the most room.");
            Assert.That(ParrySides.Next(2, Vector3.zero, three, _config.ParryDistance), Is.Not.EqualTo(2), "But never the same again.");
        }

        [Test]
        public void WithThree_TheMemoryOfWhoeverKeepsMissing_IsTheirOwn_AndTheOthersGoOn([Values(Lesson.Dodge, Lesson.Parry)] Lesson lesson)
        {
            float z = lesson == Lesson.Dodge ? 51f : 70f;
            TutorialPlayer[] all = { At(1, z), At(2, z), At(3, z) };
            Walk(30f, z, all[1], all[2]);
            _progress.HoldReplays = true;
            Run(30f, all);
            Assert.That(_progress.Demo, Is.Null);
            _progress.ReportMiss(lesson, 3);
            _progress.ReportMiss(lesson, 3);
            for (int miss = 0; miss < 3; miss++)
            {
                _progress.ReportMiss(lesson, 2);
            }

            Tick(all);
            Assert.That(_progress.Demo, Is.EqualTo(lesson));
            Assert.That(_progress.DemoSpeed, Is.LessThan(1f));
            Assert.That(_progress.IsOwnMemory, Is.True);
            Assert.That(_progress.IsShownTo(lesson, 2), Is.True);
            Assert.That(_progress.IsShownTo(lesson, 1) || _progress.IsShownTo(lesson, 3), Is.False, "Their drills go on.");
            Run(30f, all);
            Assert.That(_progress.Demo, Is.Null);
            _progress.ReportMiss(lesson, 3);
            Tick(all);
            Assert.That(_progress.IsShownTo(lesson, 3), Is.True, "What the third had missed before still counts.");
            Assert.That(_progress.IsShownTo(lesson, 2), Is.False);
        }

        [Test]
        public void WithTwo_TheMemoryStillStopsBoth_AndForThree_TheFirstShowingIsForAll()
        {
            Walk(30f, 50.5f, At(2, 50.5f), At(3, 50.5f));
            Run(1f, At(1, 50.5f), At(2, 50.5f), At(3, 50.5f));
            Assert.That(_progress.Demo, Is.Not.Null);
            Assert.That(_progress.IsOwnMemory, Is.False);
            TutorialPlayer[] two = { At(1, 51f), At(2, 51f) };
            _progress.HoldReplays = true;
            Run(30f, two);
            for (int miss = 0; miss < 3; miss++)
            {
                _progress.ReportMiss(Lesson.Dodge, 2);
            }

            Tick(two);
            Assert.That(_progress.IsShownTo(Lesson.Dodge, 1) && _progress.IsShownTo(Lesson.Dodge, 2), Is.True);
        }

        [Test]
        public void AMemoryDueForSomebodyWhoLeaves_DoesNotCome()
        {
            TutorialPlayer[] all = { At(1, 51f), At(2, 51f), At(3, 51f) };
            Walk(30f, 51f, all[1], all[2]);
            _progress.HoldReplays = true;
            Run(30f, all);
            int shown = _progress.DemoCount(Lesson.Dodge);
            for (int miss = 0; miss < 3; miss++)
            {
                _progress.ReportMiss(Lesson.Dodge, 3);
            }

            Run(3f, At(1, 51f), At(2, 51f));
            Assert.That(_progress.DemoCount(Lesson.Dodge), Is.EqualTo(shown));
        }

        [Test]
        public void APassedDrill_IsOverForGood_EvenForAReminderThatWasWaiting()
        {
            Walk(30f, 50.5f);
            Run(20f, At(1, 52f));
            _progress.HoldReplays = true;
            Run(_config.ReminderIdle + 1f, At(1, 52f));
            Assert.That(_progress.Demo, Is.Null, "Nothing takes the attacker away while they are at it.");
            int shown = _progress.DemoCount(Lesson.Dodge);
            _progress.ReportSuccess(Lesson.Dodge, 1);
            _progress.HoldReplays = false;
            Run(_config.ReminderIdle * 2f, At(1, 52f), At(2, 49f));
            Run(1f, At(1, 52f), At(2, 51f));
            Assert.That(_progress.DemoCount(Lesson.Dodge), Is.EqualTo(shown));
        }

        [Test]
        public void PupilCall_LightsUpWhoeverGetsNoFurther_UntilTheyDo()
        {
            var call = new PupilCall();
            call.Tick(3f, true, 0, 5f);
            Assert.That(call.IsOn, Is.False);
            call.Tick(3f, true, 1, 5f);
            Assert.That(call.IsOn, Is.False, "A step on: they are at it.");
            call.Tick(3f, true, 0, 5f);
            Assert.That(call.IsOn, Is.True, "A step back is none.");
            call.Tick(0.1f, true, 1, 5f);
            Assert.That(call.IsOn, Is.False);
            call.Tick(9f, false, 0, 5f);
            Assert.That(call.IsOn, Is.False, "Nothing waits for them.");
            call.Tick(1f, true, 0, 5f);
            Assert.That(call.IsOn, Is.False, "And the next lesson starts from the beginning.");
        }

        [Test]
        public void Parry_SlowNext_ClosesTheRingMoreSlowly_Once()
        {
            var drill = new ParryDrill(_config, rehearse: false);
            drill.SlowNext();
            float t = 0f;
            while (drill.Tick(Dt, true) == DrillResult.None)
            {
                t += Dt;
            }

            Assert.That(t, Is.EqualTo(_config.ParryWindup * _config.ParrySlowFactor).Within(0.05f));
        }

        /// <summary>Ticks one contact, with the parry window open from <paramref name="from"/> to <paramref name="to"/> seconds after the start.</summary>
        DrillResult Contact(ParryDrill drill, float from, float to)
        {
            float t = 0f;
            while (t < _config.ParryWindup + _config.ParryCooldown)
            {
                t += Dt;
                DrillResult result = drill.Tick(Dt, t >= from && t < to);
                if (result != DrillResult.None)
                {
                    return result;
                }
            }

            return DrillResult.None;
        }

        [Test]
        public void Parry_WindowOverBeforeTheBladeLands_IsTooEarly()
        {
            var drill = new ParryDrill(_config, rehearse: false);
            Assert.That(Contact(drill, _config.ParryWindup - 0.5f, _config.ParryWindup - 0.35f), Is.EqualTo(DrillResult.TooEarly));
        }

        [Test]
        public void Parry_JustAfterTheBladeLands_IsTooLate_AndLongAfterIsAPlainMiss()
        {
            Assert.That(Contact(new ParryDrill(_config, rehearse: false), _config.ParryWindup + 0.1f, _config.ParryWindup + 0.25f),
                Is.EqualTo(DrillResult.TooLate));
            float after = _config.ParryWindup + _config.ParryLateTime + 0.1f;
            Assert.That(Contact(new ParryDrill(_config, rehearse: false), after, after + 0.15f), Is.EqualTo(DrillResult.Missed));
        }

        [Test]
        public void Parry_EachContactIsJudgedOnce_AndALatePressIsNotEarlyForTheNext()
        {
            var drill = new ParryDrill(_config, rehearse: false);
            int late = 0, missed = 0, other = 0;
            float length = _config.ParryWindup + _config.ParryCooldown;
            for (float t = Dt; t < length * 2f - 0.1f; t += Dt)
            {
                switch (drill.Tick(Dt, t >= _config.ParryWindup + 0.1f && t < _config.ParryWindup + 0.25f))
                {
                    case DrillResult.None: break;
                    case DrillResult.TooLate: late++; break;
                    case DrillResult.Missed: missed++; break;
                    default: other++; break;
                }
            }

            Assert.That((late, missed, other), Is.EqualTo((1, 1, 0)));
        }

        [Test]
        public void Parry_InTheRehearsal_CountsWhenItIsRight_AndCostsNothingWhenItIsnt()
        {
            Assert.That(Contact(new ParryDrill(_config, rehearse: true), _config.ParryWindup - 0.1f, _config.ParryWindup + 0.05f),
                Is.EqualTo(DrillResult.Passed));
            Assert.That(Contact(new ParryDrill(_config, rehearse: true), 0.2f, 0.35f), Is.EqualTo(DrillResult.Rehearsed));
        }

        [Test]
        public void Parry_TimeToContact_CountsDownInSeconds_EvenOnASlowRing()
        {
            var drill = new ParryDrill(_config, rehearse: false);
            drill.SlowNext();
            drill.Tick(0.5f, false);
            Assert.That(drill.TimeToContact, Is.EqualTo(_config.ParryWindup * _config.ParrySlowFactor - 0.5f).Within(0.001f));
        }

        [Test]
        public void Parry_ThreeConsecutiveParries_CompletesStreak_AndMissResetsStreak()
        {
            var drill = new ParryDrill(_config, rehearse: false);
            Assert.That(drill.RequiredStreak, Is.EqualTo(3));

            Assert.That(Contact(drill, _config.ParryWindup - 0.1f, _config.ParryWindup + 0.05f), Is.EqualTo(DrillResult.Passed));
            Assert.That(drill.Streak, Is.EqualTo(1));
            Assert.That(drill.IsStreakComplete, Is.False);

            // Wait out cooldown before testing TooEarly on the next contact.
            while (drill.Phase == DrillPhase.Cooldown)
            {
                drill.Tick(Dt, false);
            }

            // Miss resets streak back to 0.
            Assert.That(Contact(drill, _config.ParryWindup - 0.5f, _config.ParryWindup - 0.35f), Is.EqualTo(DrillResult.TooEarly));
            Assert.That(drill.Streak, Is.EqualTo(0));

            // 3 consecutive parries complete the streak!
            for (int i = 1; i <= 3; i++)
            {
                // Advance past cooldown cleanly, then hold active across contact.
                DrillResult r = DrillResult.None;
                while (r == DrillResult.None)
                {
                    r = drill.Tick(Dt, drill.Phase == DrillPhase.Aiming && drill.TimeToContact <= 0.1f);
                }

                Assert.That(r, Is.EqualTo(DrillResult.Passed));
                Assert.That(drill.Streak, Is.EqualTo(i));
            }

            Assert.That(drill.IsStreakComplete, Is.True);
        }
    }
}
