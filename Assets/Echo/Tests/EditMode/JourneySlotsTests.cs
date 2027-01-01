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
            Assert.That(told.SkipWhile(page => page != ToldStories.LastWatch), Is.EqualTo(new[] { ToldStories.LastWatch, ToldStories.LastChoice, seen, Endings.Forest }.Where(StoryPageLink.IsTold)),
                "And with it what was under the roots, once that is drawn.");
            Assert.That(told, Has.No.Member(CapitalChoice.PageOf(Side.HoldOn)));

            JourneySave.StartNewJourney();
            Assert.That(ToldStories.Of(JourneySave.Current, SceneNames.Awakening, true), Is.EqualTo(new[] { SceneNames.Awakening }), "A new journey begins from its first page.");
        }

        [Test]
        public void AnEndNobodyWroteDown_IsBothOfThem()
        {
            JourneySaveData old = JourneySaveData.FromJson("{\"Version\":3,\"CurrentStageScene\":\"OldCapital\",\"Finished\":true}");
            Assert.That(ToldStories.Of(old, SceneNames.Awakening, false), Is.EqualTo(ToldStories.All().Except(new[] { Endings.Stone, Endings.Town, SceneNames.MusterGround, SceneNames.TangledMile, SceneNames.LastSpan, SceneNames.FenFerry })),
                "Neither the third end was there yet nor the couriers' road and the three guards between the kingdoms.");
        }

        [TestCase(Endings.HoldOn, null)]
        [TestCase(Endings.LetGo, Endings.Forest)]
        [TestCase(Endings.Stone, Endings.Town)]
        public void AnEndingIsToldAgain_WithWhatIsToldInItsCredits_AndWithWhoWasInIt(string end, string then)
        {
            var save = new JourneySaveData { Finished = true, Ending = end, EndingAlone = 5 };
            string[] told = ToldStories.Of(save, SceneNames.Awakening, false).SkipWhile(page => page != ToldStories.LastChoice).Skip(1).ToArray();
            Assert.That(told, Is.EqualTo(new[] { end, then }.Where(page => page != null && StoryPageLink.IsTold(page))));
            Assert.That(ToldStories.AloneIn(end, save), Is.EqualTo(5));
            Assert.That(then == null || ToldStories.AloneIn(then, save) == 5, Is.True);
            Assert.That(ToldStories.AloneIn(ToldStories.LastChoice, save), Is.Zero, "Before it everybody was there.");
        }

        [Test]
        public void TheEndings_AreCalledSomething_EachItsOwn()
        {
            string[] pages = Endings.All.SelectMany(ending => new[] { ending.Page, ending.Then }).Where(page => page != null).ToArray();
            Assert.That(pages.Select(ToldStories.TitleOf), Is.EqualTo(new[] { "Holding On", "Letting Go", "Under the Roots", "A Hundred Years", "The Town" }));
        }

        // ---- The statues ----------------------------------------------------------------------------------------------------

        [Test]
        public void WhoeverBecameStone_StandsOnTheTitle_InEveryJourneyFromThenOn()
        {
            JourneySave.StartNewJourney();
            JourneySave.OnEnding(Endings.LetGo, 7);
            Assert.That(JourneySave.Statues, Is.Zero);
            JourneySave.OnEnding(Endings.Stone, 7);
            JourneySave.ResetCache();
            Assert.That(JourneySave.Statues, Is.EqualTo(3));
            Assert.That(JourneySave.Current.EndingAlone, Is.EqualTo(7));

            JourneySave.StartNewJourney();
            JourneySave.OnEnding(Endings.HoldOn, 1);
            JourneySave.ResetCache();
            Assert.That(JourneySave.Statues, Is.EqualTo(3), "The town has grown and stays.");

            JourneySave.Choose(1);
            JourneySave.StartNewJourney();
            Assert.That(JourneySave.Statues, Is.EqualTo(3), "Whichever journey is played.");
            JourneySave.OnEnding(Endings.Stone, 1);
            Assert.That(JourneySave.Statues, Is.EqualTo(1), "The one played last first.");
        }

        [Test]
        public void ASaveFromBefore_HasNoStatues()
        {
            Assert.That(JourneySaveData.FromJson("{\"Version\":3,\"Finished\":true}").Statues, Is.Zero);
            Assert.That(JourneySaveData.FromJson(new JourneySaveData { Statues = 4 }.ToJson()).Statues, Is.EqualTo(4));
            Assert.That(JourneySaveData.FromJson(new JourneySaveData { Statues = 9 }.ToJson()).Statues, Is.InRange(0, 4));
        }

        [TestCase(0, "1234", "Title")]
        [TestCase(1, "1234", "TitleStatues1")]
        [TestCase(4, "1234", "TitleStatues4")]
        [TestCase(3, "24", "TitleStatues2")]
        [TestCase(3, "4", "TitleStatues4")]
        [TestCase(1, "4", "TitleStatues4")]
        [TestCase(4, "1", "TitleStatues1")]
        [TestCase(2, "", "Title")]
        public void TheTitle_ShowsTheirNumber_OrTheNearestThatIsPainted(int statues, string painted, string shown)
        {
            Assert.That(TitlePicture.For(statues, picture => painted.Any(number => picture == TitlePicture.Statues + number)), Is.EqualTo(shown));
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
        public void TheEnd_KnowsAnyOfFourWhoWereLeft_AndWhatItCantKnowIsEverybody([NUnit.Framework.Range(0, 15)] int left)
        {
            var save = new JourneySaveData { Finished = true, Ending = CapitalChoice.PageOf(Side.LetGo), EndingAlone = left };
            Assert.That(JourneySaveData.FromJson(save.ToJson()).EndingAlone, Is.EqualTo(left));
            save.EndingAlone = left == 0 ? -1 : 15 + left;
            Assert.That(JourneySaveData.FromJson(save.ToJson()).EndingAlone, Is.Zero);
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
