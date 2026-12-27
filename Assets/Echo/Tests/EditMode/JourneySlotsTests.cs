using System;
using System.IO;
using System.Linq;
using Echo.Capital;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
using Echo.Story;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Three journeys beside each other (N280), and which comics of one can be looked at again (N278).</summary>
    public class JourneySlotsTests
    {
        string _path;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), $"echo-slots-test-{Guid.NewGuid():N}.json");
            JourneySave.DisableDiskIO = false;
            JourneySave.CustomPath = _path;
            JourneySave.ResetCache();
            JourneyProgression.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            string[] files = Enumerable.Range(0, JourneySave.Slots).Select(JourneySave.PathOf).ToArray();
            PartyHandoff.Clear();
            JourneyProgression.Clear();
            JourneySave.CustomPath = null;
            JourneySave.ResetCache();
            JourneyTally.Current = new JourneyTally();
            foreach (string file in files)
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
        }

        /// <summary>A journey in this place that has got to a stage and found something there.</summary>
        static void Travel(int slot, string stage, int level)
        {
            JourneySave.Choose(slot);
            JourneySave.StartNewJourney();
            JourneyTally.Current.Keep(SceneNames.Awakening, new StageStats().Snapshot(), slot, 5, level);
            JourneySave.RecordStageReached(stage, level, 0);
            JourneySave.RecordHareCaught(StageStars.IdOf(stage, slot));
        }

        static void AssertStands(int slot, string stage, int level)
        {
            JourneySaveData save = JourneySave.Peek(slot);
            Assert.That(save.CurrentStageScene, Is.EqualTo(stage));
            Assert.That(save.SharedLevel, Is.EqualTo(level));
            Assert.That(save.CaughtHareIds, Is.EqualTo(new[] { StageStars.IdOf(stage, slot) }));
            Assert.That(save.Run.Of(SceneNames.Awakening).Found, Is.EqualTo(slot));
        }

        // ---- The three ------------------------------------------------------------------------------------------------------

        [Test]
        public void TheOldSave_IsTheFirstJourney_WithEverythingInIt()
        {
            File.WriteAllText(_path, "{\"Version\":3,\"CurrentStageScene\":\"Greenwood\",\"FurthestStageIndex\":5,\"SharedLevel\":9,\"CaughtHareIds\":[\"Awakening:Find 1\"]}");
            JourneySave.ResetCache();
            Assert.That(JourneySave.Slot, Is.Zero);
            Assert.That(JourneySave.Current.CurrentStageScene, Is.EqualTo(SceneNames.Greenwood));
            Assert.That(JourneySave.Current.SharedLevel, Is.EqualTo(9));
            Assert.That(JourneySave.Current.HasReached(SceneNames.BuriedPass), Is.True);
            Assert.That(JourneySave.Current.CaughtHareIds.Count, Is.EqualTo(1));
            Assert.That(JourneySave.Peek(1).IsUsed, Is.False);
            Assert.That(JourneySave.Peek(2).IsUsed, Is.False);
        }

        [Test]
        public void TheFiles_AreCalledAsTheFirstOneAlwaysWas()
        {
            Assert.That(JourneySave.PathOf(0), Is.EqualTo(_path));
            Assert.That(JourneySave.PathOf(1), Is.EqualTo(_path.Replace(".json", "-2.json")));
            JourneySave.CustomPath = null;
            string[] names = Enumerable.Range(0, JourneySave.Slots).Select(slot => Path.GetFileName(JourneySave.PathOf(slot))).ToArray();
            Assert.That(names, Is.EqualTo(new[] { "echo-save.json", "echo-save-2.json", "echo-save-3.json" }));
            Assert.That(Path.GetDirectoryName(JourneySave.PathOf(2)), Is.EqualTo(Path.GetDirectoryName(JourneySave.PathOf(0))));
            JourneySave.CustomPath = _path;
        }

        [Test]
        public void Changing_LeavesTheOthersAsTheyWere()
        {
            Travel(0, SceneNames.Greenwood, 9);
            Travel(1, SceneNames.WarFront, 3);
            string second = File.ReadAllText(JourneySave.PathOf(1));
            Travel(2, SceneNames.Fenlight, 14);
            JourneySave.Choose(0);
            JourneySave.ContinueJourney(null);
            JourneySave.OnPartyHandoff(SceneNames.Highmarch);
            JourneySave.RecordStageReached(SceneNames.Highmarch, 10, 0);

            Assert.That(File.ReadAllText(JourneySave.PathOf(1)), Is.EqualTo(second));
            AssertStands(1, SceneNames.WarFront, 3);
            AssertStands(2, SceneNames.Fenlight, 14);
            Assert.That(JourneySave.Current.CurrentStageScene, Is.EqualTo(SceneNames.Highmarch));
            JourneySave.ResetCache();
            Assert.That(JourneySave.Peek(0).SharedLevel, Is.EqualTo(10));
        }

        [Test]
        public void Changing_ForgetsEverythingOfTheOneBefore()
        {
            Travel(1, SceneNames.WarFront, 3);
            Travel(0, SceneNames.Greenwood, 9);
            JourneySave.ContinueJourney(null);
            Assert.That(JourneySave.IsOnJourney, Is.True);
            JourneySave.Choose(1);
            Assert.That(JourneyTally.Current, Is.SameAs(JourneySave.Current.Run), "The numbers are those of this journey.");
            Assert.That(JourneyTally.Current.Of(SceneNames.Awakening).Level, Is.EqualTo(3));
            Assert.That(JourneySave.IsOnJourney, Is.False, "Not settled by what was played in the other one.");
            Assert.That(JourneySave.GoesToCheckpoint, Is.False);
        }

        [Test]
        public void TheOnePlayedLast_IsRemembered()
        {
            Travel(0, SceneNames.Greenwood, 9);
            Travel(2, SceneNames.Fenlight, 14);
            JourneySave.ResetCache();
            Assert.That(JourneySave.Slot, Is.EqualTo(2), "As when the game starts again.");
            Assert.That(JourneySave.Current.CurrentStageScene, Is.EqualTo(SceneNames.Fenlight));
        }

        [Test]
        public void DeletingOne_LeavesTheOthers()
        {
            Travel(0, SceneNames.Greenwood, 9);
            Travel(1, SceneNames.WarFront, 3);
            Travel(2, SceneNames.Fenlight, 14);
            JourneySave.Delete(1);
            Assert.That(File.Exists(JourneySave.PathOf(1)), Is.False);
            Assert.That(JourneySave.Peek(1).IsUsed, Is.False, "Its stars and all it had reached as well.");
            Assert.That(JourneySave.Slot, Is.EqualTo(2), "Still the one played last.");
            AssertStands(0, SceneNames.Greenwood, 9);
            AssertStands(2, SceneNames.Fenlight, 14);
        }

        [Test]
        public void DeletingTheLastOne_LeadsToOneThatCanBeGoneOnWith_AndInTheEndToTheFirst()
        {
            Travel(1, SceneNames.OldCapital, 20);
            JourneySave.OnEnding();
            Travel(2, SceneNames.WarFront, 3);
            Travel(0, SceneNames.Greenwood, 9);
            JourneySave.Delete(0);
            Assert.That(JourneySave.Slot, Is.EqualTo(2), "The one before it has ended.");
            JourneySave.Delete(2);
            Assert.That(JourneySave.Slot, Is.EqualTo(1));
            JourneySave.Delete(1);
            Assert.That(JourneySave.Slot, Is.Zero);
            Assert.That(JourneySave.AnyUsed, Is.False);
        }

        [Test]
        public void OneThatWasBegunAndLeftAtOnce_IsNotGoneOnWith()
        {
            Travel(0, SceneNames.Greenwood, 9);
            JourneySave.Choose(1);
            JourneySave.StartNewJourney();
            JourneySave.ResetCache();
            JourneySave.LeaveEmpty();
            Assert.That(JourneySave.Slot, Is.Zero);
            Assert.That(JourneySave.HasActiveRun, Is.True);
        }

        [Test]
        public void ABrokenFile_IsAnEmptyJourney_AndTheOthersAreFine()
        {
            Travel(0, SceneNames.Greenwood, 9);
            File.WriteAllText(JourneySave.PathOf(1), "{ broken");
            Assert.That(JourneySave.Peek(1).IsUsed, Is.False);
            AssertStands(0, SceneNames.Greenwood, 9);
        }

        /// <summary>N301: whoever takes their upgrades back finds it so the next time, too.</summary>
        [Test]
        public void UpgradesGivenBack_AreKept_ThoughTheyAreFewer()
        {
            Travel(0, SceneNames.Greenwood, 9);
            SharedProgression progress = JourneyProgression.Current;
            JourneySave.ContinueJourney(progress);
            JourneySave.EnterStage(SceneNames.Greenwood);
            progress.ChooseAll(0);
            JourneySave.OnChosenAnew(SceneNames.Greenwood, progress);
            Assert.That(SavedPicks(), Is.EqualTo(progress.UpgradesFor(0).TotalPicked).And.GreaterThan(8));

            progress.ChooseAnew(0);
            JourneySave.OnChosenAnew(SceneNames.Greenwood, progress);
            Assert.That(SavedPicks(), Is.Zero);
            Assert.That(progress.TryPick(0, 0, out _), Is.True);
            JourneySave.OnGrown(SceneNames.Greenwood, progress);
            Assert.That(SavedPicks(), Is.EqualTo(1), "And what is chosen after it as well.");

            int SavedPicks()
            {
                JourneySave.ResetCache();
                JourneyProgression.Clear();
                var again = JourneyProgression.Current;
                JourneySave.ContinueJourney(again);
                JourneySave.EnterStage(SceneNames.Greenwood);
                return again.UpgradesFor(0).TotalPicked;
            }
        }

        // ---- The comics -----------------------------------------------------------------------------------------------------

        [Test]
        public void TheStory_IsThatOfEveryStageUpToThisOne()
        {
            JourneySave.StartNewJourney();
            JourneySave.EnterStage(SceneNames.Awakening);
            JourneySave.OnPartyHandoff(SceneNames.WarFront);
            JourneySave.OnPartyHandoff(SceneNames.SaltPans);
            JourneySave.ResetCache();
            Assert.That(ToldStories.Of(JourneySave.Current, SceneNames.SaltPans, true), Is.EqualTo(new[] { SceneNames.Awakening, SceneNames.WarFront, SceneNames.SaltPans }));
        }

        [Test]
        public void AStageOnlyOpenedByACheat_IsNotInIt()
        {
            JourneySave.StartNewJourney();
            JourneySave.EnterStage(SceneNames.Awakening);
            JourneySave.OnPartyHandoff(SceneNames.WarFront);
            JourneySave.PlayStage(null);
            JourneySave.OnPartyHandoff(SceneNames.Fenlight);
            JourneySave.EnterStage(SceneNames.Fenlight);
            Assert.That(JourneySave.Current.HasReached(SceneNames.Fenlight), Is.True, "It is open in the list from now on.");
            Assert.That(ToldStories.Of(JourneySave.Current, SceneNames.Fenlight, JourneySave.IsOnJourney), Is.EqualTo(new[] { SceneNames.Awakening, SceneNames.WarFront }));
        }

        [Test]
        public void WithoutAJourney_ItIsAtLeastTheStageThatIsPlayed()
        {
            Assert.That(ToldStories.Of(new JourneySaveData(), SceneNames.Ashforge, false), Is.EqualTo(new[] { SceneNames.Ashforge }));
            Assert.That(ToldStories.Of(new JourneySaveData(), SceneNames.Ashforge, true), Is.EqualTo(new[] { SceneNames.Ashforge }));
        }

        [Test]
        public void ASaveFromBefore_HasEveryStageUpToWhereItStands()
        {
            JourneySaveData old = JourneySaveData.FromJson("{\"Version\":3,\"CurrentStageScene\":\"SaltPans\",\"FurthestStageIndex\":8}");
            Assert.That(ToldStories.Of(old, SceneNames.SaltPans, true), Is.EqualTo(new[] { SceneNames.Awakening, SceneNames.WarFront, SceneNames.SaltPans }),
                "What an earlier journey had reached isn't this one's.");
        }

        [Test]
        public void TheEnd_IsOnlyTold_OnceThereWasOne_AndOnlyTheOneThatWasSeen()
        {
            JourneySave.StartNewJourney();
            JourneySave.RecordStageReached(SceneNames.OldCapital, 20, 0);
            Assert.That(ToldStories.Of(JourneySave.Current, SceneNames.OldCapital, true), Has.No.Member(ToldStories.LastWatch));

            string seen = CapitalChoice.PageOf(Side.LetGo);
            JourneySave.OnEnding(seen);
            JourneySave.ResetCache();
            string[] told = ToldStories.Of(JourneySave.Current, SceneNames.WarFront, false).ToArray();
            Assert.That(told.Skip(told.Length - 3), Is.EqualTo(new[] { ToldStories.LastWatch, ToldStories.LastChoice, seen }));
            Assert.That(told, Has.No.Member(CapitalChoice.PageOf(Side.HoldOn)));

            JourneySave.StartNewJourney();
            Assert.That(ToldStories.Of(JourneySave.Current, SceneNames.Awakening, true), Is.EqualTo(new[] { SceneNames.Awakening }), "A new journey begins from its first page.");
        }

        [Test]
        public void AnEndNobodyWroteDown_IsBothOfThem()
        {
            JourneySaveData old = JourneySaveData.FromJson("{\"Version\":3,\"CurrentStageScene\":\"OldCapital\",\"Finished\":true}");
            Assert.That(ToldStories.Of(old, SceneNames.Awakening, false), Is.EqualTo(ToldStories.All()));
        }

        [Test]
        public void OnlyTheEnding_MayHaveOneOfThemAlone()
        {
            string end = CapitalChoice.PageOf(Side.HoldOn);
            var save = new JourneySaveData { Finished = true, Ending = end, EndingAlone = 2 };
            Assert.That(ToldStories.AloneIn(end, save), Is.EqualTo(2));
            Assert.That(ToldStories.AloneIn(SceneNames.Awakening, save), Is.Zero);
            Assert.That(JourneySaveData.FromJson(save.ToJson()).EndingAlone, Is.EqualTo(2));
        }

        [Test]
        public void EveryPage_IsThere_AndHasANameThatCanBeWritten()
        {
            foreach (string page in ToldStories.All())
            {
                Assert.That(Resources.Load<StoryPageLink>($"Story/{page}"), Is.Not.Null, page);
                string title = ToldStories.TitleOf(page);
                Assert.That(title.Where(letter => letter != ' ').All(letter => EchoGlyphs.Load().Letters.IndexOf(letter) >= 0), Is.True, title);
            }
        }
    }
}
