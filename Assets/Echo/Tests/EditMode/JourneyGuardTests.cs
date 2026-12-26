using System.IO;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>A stage played again never touches the saved journey, whichever way one gets there, except for what is found in it.</summary>
    public class JourneyGuardTests
    {
        string _path;
        ProgressionConfig _config;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), $"echo-guard-test-{System.Guid.NewGuid():N}.json");
            JourneySave.DisableDiskIO = false;
            JourneySave.CustomPath = _path;
            JourneySave.ResetCache();
            _config = ScriptableObject.CreateInstance<ProgressionConfig>();
            JourneyProgression.Clear();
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

        /// <summary>A journey at the Buried Pass, level 6, with one stage counted; then the game is started again.</summary>
        void SaveAJourney()
        {
            JourneySave.StartNewJourney();
            JourneySave.RecordStageReached(SceneNames.BuriedPass, 6, 3);
            JourneyTally.Current.Keep(SceneNames.Greenwood, new StageStats().Snapshot(), 1, 5, 4);
            JourneySave.Save();
            JourneySave.ResetCache();
        }

        static void AssertUntouched()
        {
            JourneySave.ResetCache();
            JourneySaveData save = JourneySave.Current;
            Assert.That(save.CurrentStageScene, Is.EqualTo(SceneNames.BuriedPass));
            Assert.That(save.SharedLevel, Is.EqualTo(6));
            Assert.That(save.SharedMemory, Is.EqualTo(3));
            Assert.That(save.Run.Stages.Count, Is.EqualTo(1));
            Assert.That(save.Run.Of(SceneNames.Greenwood).Level, Is.EqualTo(4));
            Assert.That(save.HasActiveRun, Is.True);
        }

        /// <summary>Everything that writes to a save while a stage is played and left.</summary>
        void PlayThrough(string scene, string next)
        {
            var grown = new SharedProgression(_config);
            grown.AddMemory(100000);
            JourneySave.OnCheckpoint(scene, grown);
            JourneySave.OnCheckpoint(SceneNames.BuriedPass, grown);
            JourneyTally.Current.Keep(scene, new StageStats().Snapshot(), 0, 5, 1);
            PartyHandoff.Set(new PartyState(next, 0));
            JourneySave.RecordHareCaught($"{scene}:Find 1");
        }

        [Test]
        public void FromTheLevelList_NothingOfTheJourneyMoves_ButWhatIsFoundCounts()
        {
            SaveAJourney();
            var party = new SharedProgression(_config);
            JourneySave.PlayStage(party);
            Assert.That(party.Level, Is.EqualTo(6), "They come as they have grown.");
            Assert.That(JourneySave.IsOnJourney, Is.False);
            PlayThrough(SceneNames.Greenwood, SceneNames.Highmarch);
            AssertUntouched();
            Assert.That(JourneySave.Current.CaughtHareIds, Does.Contain("Greenwood:Find 1"));
        }

        /// <summary>A party at level 8 with one upgrade chosen by each of them.</summary>
        SharedProgression Grown(SharedProgression party)
        {
            party.RestoreProgress(8, 2);
            Assert.That(party.TryPick(0, 0, out _), Is.True);
            Assert.That(party.TryPick(1, 1, out _), Is.True);
            return party;
        }

        [Test]
        public void LevelsAndUpgrades_AreKeptAtOnce_WithoutACheckpoint()
        {
            SaveAJourney();
            var party = new SharedProgression(_config);
            JourneySave.ContinueJourney(party);
            JourneySave.OnGrown(SceneNames.BuriedPass, Grown(party));
            JourneySave.ResetCache();
            Assert.That(JourneySave.Current.SharedLevel, Is.EqualTo(8));
            Assert.That(JourneySave.Current.SharedMemory, Is.EqualTo(2));
            Assert.That(JourneySave.Current.CurrentStageScene, Is.EqualTo(SceneNames.BuriedPass));
            var back = new SharedProgression(_config);
            JourneySave.ContinueJourney(back);
            Assert.That(back.UpgradesFor(0).TotalPicked, Is.EqualTo(1), "Left without a checkpoint, and still theirs (N239).");
            Assert.That(back.UpgradesFor(1).TotalPicked, Is.EqualTo(1));

            JourneySave.OnGrown(SceneNames.BuriedPass, new SharedProgression(_config));
            Assert.That(JourneySave.Current.SharedLevel, Is.EqualTo(8), "Never less.");
        }

        [Test]
        public void WhatThePartyGrowsToInAStageFromTheList_IsTheirs_ButTheJourneyStaysWhereItIs()
        {
            SaveAJourney();
            var party = new SharedProgression(_config);
            JourneySave.PlayStage(party);
            JourneySave.OnGrown(SceneNames.Greenwood, Grown(party));
            JourneySave.ResetCache();
            Assert.That(JourneySave.Current.SharedLevel, Is.EqualTo(8));
            Assert.That(JourneySave.Current.Picks[0].Counts, Is.Not.Empty);
            Assert.That(JourneySave.Current.CurrentStageScene, Is.EqualTo(SceneNames.BuriedPass));
        }

        [Test]
        public void StartedOnItsOwn_NothingTheyGrowToIsKept()
        {
            SaveAJourney();
            JourneySave.OnGrown(SceneNames.SaltPans, Grown(new SharedProgression(_config)));
            AssertUntouched();
        }

        [Test]
        public void StartedOnItsOwn_AStageIsNotTheJourneyEither()
        {
            SaveAJourney();
            PlayThrough(SceneNames.SaltPans, SceneNames.Greenwood);
            AssertUntouched();
        }

        [Test]
        public void TheEnd_OfAStagePlayedAgain_DoesNotEndTheJourney()
        {
            SaveAJourney();
            JourneySave.PlayStage(null);
            JourneySave.OnEnding();
            AssertUntouched();
        }

        [Test]
        public void TheJourneyItself_GoesOn_AndIsOverAfterItsEnding()
        {
            SaveAJourney();
            var party = new SharedProgression(_config);
            JourneySave.ContinueJourney(party);
            Assert.That(JourneySave.IsOnJourney, Is.True);
            JourneyTally.Current.Keep(SceneNames.BuriedPass, new StageStats().Snapshot(), 2, 5, 7);
            JourneySave.OnPartyHandoff(SceneNames.Ashforge);
            JourneySave.ResetCache();
            Assert.That(JourneySave.Current.CurrentStageScene, Is.EqualTo(SceneNames.Ashforge));
            Assert.That(JourneySave.Current.Run.Of(SceneNames.BuriedPass).Level, Is.EqualTo(7), "Its numbers count.");

            JourneySave.ContinueJourney(party);
            JourneySave.OnEnding();
            JourneySave.ResetCache();
            Assert.That(JourneySave.HasActiveRun, Is.False, "Nothing to continue after an ending.");
            Assert.That(JourneySave.Current.HasReached(SceneNames.Ashforge), Is.True, "But everything to play again.");
            JourneySave.PlayStage(null);
            JourneySave.OnPartyHandoff(SceneNames.Greenwood);
            Assert.That(JourneySave.HasActiveRun, Is.False);

            JourneySave.StartNewJourney();
            JourneySave.OnPartyHandoff(SceneNames.WarFront);
            Assert.That(JourneySave.HasActiveRun, Is.True, "A new one can be continued again.");
        }

        [Test]
        public void WithoutAJourney_WhateverIsPlayedBecomesOne()
        {
            JourneySave.PlayStage(null);
            Assert.That(JourneySave.IsOnJourney, Is.True);
            JourneySave.OnPartyHandoff(SceneNames.WarFront);
            Assert.That(JourneySave.Current.CurrentStageScene, Is.EqualTo(SceneNames.WarFront));
        }

        [Test]
        public void GettingFurtherWhilePlayingAgain_OpensTheList_AndOlderSavesOpenWhatWasFoundIn()
        {
            SaveAJourney();
            JourneySave.PlayStage(null);
            JourneySave.OnPartyHandoff(SceneNames.Ashforge);
            Assert.That(JourneySave.Current.HasReached(SceneNames.Ashforge), Is.True);
            AssertUntouched();

            JourneySaveData old = JourneySaveData.FromJson("{\"CaughtHareIds\":[\"Fenlight:Find 2\"]}");
            Assert.That(old.HasReached(SceneNames.Fenlight), Is.True);
            Assert.That(old.HasReached(SceneNames.LostValley), Is.False);
            Assert.That(old.HasReached(SceneNames.Arena), Is.True, "Places to practise are always open.");
        }
    }
}
