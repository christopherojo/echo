using System;
using System.Collections.Generic;
using System.IO;
using Echo.Awakening;
using Echo.Capital;
using Echo.Level;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.EditMode
{
    /// <summary>Continue leads to the last checkpoint of the journey, with everything done that was done by then (N208).</summary>
    public class ContinueTests
    {
        const string Stage = SceneNames.SaltPans;

        string _path;
        ProgressionConfig _config;
        SharedProgression _party;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), $"echo-continue-test-{Guid.NewGuid():N}.json");
            JourneySave.DisableDiskIO = false;
            JourneySave.CustomPath = _path;
            JourneySave.ResetCache();
            _config = ScriptableObject.CreateInstance<ProgressionConfig>();
            _party = new SharedProgression(_config);
        }

        [TearDown]
        public void TearDown()
        {
            PartyHandoff.Clear();
            JourneyProgression.Clear();
            JourneySave.CustomPath = null;
            JourneySave.ResetCache();
            JourneyTally.Current = new JourneyTally();
            Object.DestroyImmediate(_config);
            if (File.Exists(_path))
            {
                File.Delete(_path);
            }
        }

        static SavedCheckpoint Lit(int order = 3, params (string id, int done)[] works)
        {
            var checkpoint = new SavedCheckpoint { Lit = true, Order = order, Position = new Vector3(6f, 1.3f, 89f), Yaw = 20f };
            foreach ((string id, int done) in works)
            {
                checkpoint.Works.Add(new SavedWork { Id = id, Done = done });
            }

            return checkpoint;
        }

        /// <summary>A journey that has lit a checkpoint in its stage; then the game is started again.</summary>
        void PlayToACheckpoint()
        {
            JourneySave.StartNewJourney();
            JourneySave.RecordStageReached(Stage, 4, 2);
            JourneySave.OnCheckpoint(Stage, _party, Lit(3, ("GuardPost:Guards/Gate", 1), ("SealedGate:Parts/Gate", 7)));
            JourneySave.ResetCache();
        }

        // ---- The save -----------------------------------------------------------------------------------------------------

        [Test]
        public void Continue_LeadsToTheCheckpoint_Once()
        {
            PlayToACheckpoint();
            Assert.That(JourneySave.GoesToCheckpoint, Is.False, "Not before anybody has chosen it.");
            JourneySave.ContinueJourney(_party);
            Assert.That(JourneySave.GoesToCheckpoint, Is.True);
            Assert.That(_party.Level, Is.EqualTo(4));

            SavedCheckpoint back = JourneySave.EnterStage(Stage);
            Assert.That(back, Is.Not.Null);
            Assert.That(back.Order, Is.EqualTo(3));
            Assert.That(back.Position, Is.EqualTo(new Vector3(6f, 1.3f, 89f)));
            Assert.That(back.Yaw, Is.EqualTo(20f));
            Assert.That(back.Works.Count, Is.EqualTo(2));
            Assert.That(back.Works[1].Id, Is.EqualTo("SealedGate:Parts/Gate"));
            Assert.That(back.Works[1].Done, Is.EqualTo(7));
            Assert.That(JourneySave.GoesToCheckpoint, Is.False);
        }

        [Test]
        public void WhatTheyHadThere_IsKept_AndNobodyBeginsWithNothing()
        {
            JourneySave.StartNewJourney();
            JourneySave.RecordStageReached(Stage, 4, 2);
            SavedCheckpoint lit = Lit();
            lit.Rests.Add(new SavedRest { Health = 0.4f, Echo = 5, Flasks = 3 });
            lit.Rests.Add(new SavedRest { Health = 0f, Echo = 1, Flasks = 2 });
            JourneySave.OnCheckpoint(Stage, _party, lit);
            JourneySave.ResetCache();
            JourneySave.ContinueJourney(_party);
            SavedCheckpoint back = JourneySave.EnterStage(Stage);
            Assert.That(back.Rests.Count, Is.EqualTo(2));
            Assert.That(back.Rests[0].Health, Is.EqualTo(0.4f).Within(1e-4f));
            Assert.That(back.Rests[0].Echo, Is.EqualTo(5));
            Assert.That(back.Rests[0].Flasks, Is.EqualTo(3));
            Assert.That(back.Rests[1].Health, Is.GreaterThan(0f));
        }

        [Test]
        public void QuittingAgainStraightAfterContinue_LosesNothing()
        {
            PlayToACheckpoint();
            JourneySave.ContinueJourney(_party);
            JourneySave.EnterStage(Stage);
            JourneySave.ResetCache();
            JourneySave.ContinueJourney(_party);
            Assert.That(JourneySave.EnterStage(Stage), Is.Not.Null);
        }

        [Test]
        public void Restart_BeginsTheStageAnew_AndSoDoesContinueAfterIt()
        {
            PlayToACheckpoint();
            JourneySave.ContinueJourney(_party);
            JourneySave.EnterStage(Stage);
            Assert.That(JourneySave.EnterStage(Stage), Is.Null, "The scene is loaded again.");
            JourneySave.ResetCache();
            JourneySave.ContinueJourney(_party);
            Assert.That(JourneySave.EnterStage(Stage), Is.Null);
            Assert.That(JourneySave.Current.CurrentStageScene, Is.EqualTo(Stage));
        }

        [Test]
        public void AStageFromTheList_NeitherUsesTheCheckpointNorMovesIt()
        {
            PlayToACheckpoint();
            JourneySave.PlayStage(_party);
            Assert.That(JourneySave.GoesToCheckpoint, Is.False);
            Assert.That(JourneySave.EnterStage(Stage), Is.Null, "It begins at its beginning, even the very stage of the journey.");
            JourneySave.OnCheckpoint(Stage, _party, Lit(1));
            JourneySave.ResetCache();
            Assert.That(JourneySave.Current.Checkpoint.Lit, Is.True);
            Assert.That(JourneySave.Current.Checkpoint.Order, Is.EqualTo(3));
        }

        [Test]
        public void TheNextStage_AndANewJourney_ForgetTheCheckpoint()
        {
            PlayToACheckpoint();
            JourneySave.ContinueJourney(_party);
            JourneySave.OnPartyHandoff(Stage);
            Assert.That(JourneySave.Current.Checkpoint.Lit, Is.True, "Setting out for the same stage isn't getting on.");
            JourneySave.OnPartyHandoff(SceneNames.Greenwood);
            Assert.That(JourneySave.Current.Checkpoint.Lit, Is.False);

            PlayToACheckpoint();
            JourneySave.StartNewJourney();
            Assert.That(JourneySave.Current.Checkpoint.Lit, Is.False);
            Assert.That(JourneySave.HasActiveRun, Is.False);
        }

        [Test]
        public void ACheckpointInTheFirstStage_IsSomethingToContinue()
        {
            JourneySave.StartNewJourney();
            Assert.That(JourneySave.HasActiveRun, Is.False);
            JourneySave.OnCheckpoint(SceneNames.Awakening, _party, Lit(0));
            JourneySave.ResetCache();
            Assert.That(JourneySave.HasActiveRun, Is.True);
            JourneySave.ContinueJourney(_party);
            Assert.That(JourneySave.EnterStage(SceneNames.Awakening).Order, Is.Zero);
        }

        [Test]
        public void ASaveFromBefore_BeginsItsStageAtTheBeginning()
        {
            File.WriteAllText(_path, @"{ ""Version"": 2, ""CurrentStageScene"": ""Fenlight"", ""FurthestStageIndex"": 7, ""SharedLevel"": 9, ""SharedMemory"": 3 }");
            JourneySave.ResetCache();
            Assert.That(JourneySave.HasActiveRun, Is.True);
            JourneySave.ContinueJourney(_party);
            Assert.That(JourneySave.GoesToCheckpoint, Is.False);
            Assert.That(JourneySave.EnterStage(SceneNames.Fenlight), Is.Null);
            Assert.That(_party.Level, Is.EqualTo(9));
        }

        [TestCase(@"{ ""Lit"": true, ""Order"": -4 }")]
        [TestCase(@"{ ""Lit"": false, ""Order"": 2, ""Works"": [ { ""Id"": ""A"", ""Done"": 1 } ] }")]
        public void ABrokenCheckpoint_IsNone(string checkpoint)
        {
            JourneySaveData save = JourneySaveData.FromJson($@"{{ ""Version"": 3, ""CurrentStageScene"": ""SaltPans"", ""Checkpoint"": {checkpoint} }}");
            Assert.That(save.Checkpoint, Is.Not.Null);
            Assert.That(save.Checkpoint.IsWhole, Is.False);
            Assert.That(save.Checkpoint.Works, Is.Empty);
        }

        // ---- What is done stays done ---------------------------------------------------------------------------------------

        sealed class Work : IStageWork
        {
            public int Done { get; set; }
            public bool Fails;

            public void SetDone(int done)
            {
                if (Fails)
                {
                    throw new InvalidOperationException("Broken on purpose");
                }

                Done = done;
            }
        }

        static KeyValuePair<string, IStageWork> Named(string id, IStageWork work) => new KeyValuePair<string, IStageWork>(id, work);

        [Test]
        public void WhatTheStageDoesntKnow_AndWhatFails_KeepsNothingElseFromBeingDone()
        {
            var gate = new Work();
            var other = new Work();
            var broken = new Work { Fails = true };
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: Broken on purpose");
            StageWorks.PutBack(new[] { Named("Broken", broken), Named("Gate", gate), Named("Other", other) }, new[]
            {
                null, new SavedWork { Id = "Gone since", Done = 1 }, new SavedWork { Id = null, Done = 1 }, new SavedWork { Id = "Broken", Done = 1 },
                new SavedWork { Id = "Gate", Done = 3 }, new SavedWork { Id = "Gate", Done = 9 },
            });
            Assert.That(gate.Done, Is.EqualTo(3));
            Assert.That(other.Done, Is.Zero, "What wasn't done isn't touched.");
        }

        [Test]
        public void OnlyWhatIsDone_IsWrittenDown()
        {
            List<SavedWork> done = StageWorks.DoneOf(new[] { Named("A", new Work()), Named("B", new Work { Done = 5 }) });
            Assert.That(done.Count, Is.EqualTo(1));
            Assert.That(done[0].Id, Is.EqualTo("B"));
            Assert.That(done[0].Done, Is.EqualTo(5));
        }

        [Test]
        public void TheirNumbersOfTheStage_ComeBack()
        {
            var had = new PlayerTally
            {
                Joined = true, Dealt = 1234, Taken = 87, Beaten = 9, Falls = 2, Helped = 1, Finds = 2, HardestBlow = 60, LongestStreak = 7, LastBlows = 1, CrownPieces = 1, Parries = 4,
            };
            var stats = new StageStats();
            StageNumbers.Restore(stats, 1, had);
            PlayerTally has = PlayerTally.Of(stats.Snapshot().Players[1]);
            Assert.That(has.Dealt, Is.EqualTo(had.Dealt).Within(2));
            Assert.That(has.Taken, Is.EqualTo(had.Taken).Within(2));
            Assert.That(has.Beaten, Is.EqualTo(9));
            Assert.That(has.Falls, Is.EqualTo(2));
            Assert.That(has.Helped, Is.EqualTo(1));
            Assert.That(has.Finds, Is.EqualTo(2));
            Assert.That(has.HardestBlow, Is.EqualTo(60), "On no page any more, but the numbers are put back with it.");
            Assert.That(has.LongestStreak, Is.EqualTo(7));
            Assert.That(has.LastBlows, Is.EqualTo(1));
            Assert.That(has.CrownPieces, Is.EqualTo(1));
            Assert.That(has.Parries, Is.EqualTo(4));
        }

        // ---- The rules of single things ------------------------------------------------------------------------------------

        [Test]
        public void TheFirstWalk_IsOver()
        {
            var config = ScriptableObject.CreateInstance<AwakeningConfig>();
            var progress = new AwakeningProgress(config);
            progress.Finish();
            progress.Tick(0.02f, new[] { new PlayerSample(0, new Vector3(0f, 0f, 60f), false, false) });
            Assert.That(progress.IsComplete, Is.True);
            Assert.That(progress.CompletedThisTick, Is.False, "It doesn't end a second time.");
            Assert.That(progress.Mode, Is.EqualTo(GuideMode.Done));
            Object.DestroyImmediate(config);
        }

        [Test]
        public void Lessons_AreBehindThem_AndTheOneTheyStandInBegins()
        {
            var config = ScriptableObject.CreateInstance<TutorialConfig>();
            var progress = new TutorialProgress(config, new[] { 3f, 3f, 2.5f, 1.5f, 14f });
            progress.Restore(1 << (int)Lesson.Pursuit | 1 << (int)Lesson.Combo, 0);
            Assert.That(progress.IsDone(Lesson.Pursuit), Is.True);
            Assert.That(progress.IsDone(Lesson.Combo), Is.True);
            Assert.That(progress.IsDone(Lesson.Dodge), Is.False);
            Assert.That(progress.IsDone(Lesson.Parry), Is.False);
            Assert.That(progress.CheckpointReached, Is.Zero);
            for (int i = 0; i < 600; i++)
            {
                progress.Tick(1f / 60f, new[] { new TutorialPlayer(0, config.Checkpoints[0], false) }, true, false);
            }

            Assert.That(progress.PhaseOf(Lesson.Dodge), Is.Not.EqualTo(LessonPhase.Waiting), "They never cross its line again.");

            var further = new TutorialProgress(config, new[] { 3f, 3f, 2.5f, 1.5f, 14f });
            further.Restore(0, config.Checkpoints.Length - 1);
            foreach (Lesson lesson in Enum.GetValues(typeof(Lesson)))
            {
                Assert.That(further.IsDone(lesson), Is.True, $"{lesson} lies behind the last checkpoint.");
            }

            Object.DestroyImmediate(config);
        }

        [Test]
        public void TheCapitalsJobs_AreDone()
        {
            var config = ScriptableObject.CreateInstance<CapitalConfig>();
            var scales = new Scales(config);
            scales.Finish();
            scales.Tick(1f, 5f, 0f);
            Assert.That(scales.IsFree, Is.True);
            Assert.That(scales.Rise(0), Is.Zero);

            var chase = new RunnerChase(config, 12f, 0f);
            chase.Finish();
            chase.Tick(1f, Array.Empty<RunnerChase.Hunter>(), false, false);
            Assert.That(chase.State, Is.EqualTo(RunnerState.Held));
            Assert.That(chase.Coils, Is.Zero);

            var hand = new ClutchedHand(config);
            hand.Finish();
            hand.Tick(1f);
            Assert.That(hand.IsOpen, Is.True);
            Assert.That(hand.StrikePillar(0), Is.False);
            Assert.That(hand.Stands(4), Is.False);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void ASecondGroupThatCame_DoesntComeAgain()
        {
            var rule = new SecondWaveRule(2);
            rule.Finish();
            for (int i = 0; i < 600; i++)
            {
                Assert.That(rule.Tick(0.05f, true, 0, 0, true, true, true), Is.False);
            }
        }
    }
}
