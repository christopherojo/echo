using System.Collections.Generic;
using System.Linq;
using Echo.Menus;
using Echo.Session;
using Echo.World;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>What there is to find in every stage, its stars, and the numbers of the whole journey.</summary>
    public class ThingsToFindTests
    {
        static StageStatsSnapshot Stage(float one, float two, int finds = 0)
        {
            var stats = new StageStats();
            stats.MarkJoined(0);
            stats.MarkJoined(1);
            stats.RecordDamageDone(0, one, defeated: true);
            stats.RecordDamageDone(1, two, defeated: true);
            for (int i = 0; i < finds; i++)
            {
                stats.RecordFind(0);
            }

            return stats.Snapshot(upgradesOf: player => finds);
        }

        [Test]
        public void EveryStage_HasThingsOfItsOwn_WithAModelAndADrawing()
        {
            ThingsToFindConfig config = ThingsToFindConfig.Load();
            StageCollectibleInfo[] stages = StageCollectiblesCatalog.CampaignStages.Where(stage => stage.HasCollectibles).ToArray();
            Assert.That(stages.Select(stage => stage.CollectibleName), Is.Unique);
            foreach (StageCollectibleInfo stage in stages)
            {
                StageFindLook look = config.LookOf(stage.StageScene);
                Assert.That(look, Is.Not.Null, stage.StageScene);
                Assert.That(look.Model, Is.Not.Null, stage.StageScene);
                Assert.That(look.Picture, Is.Not.Null, stage.StageScene);
                Assert.That(stage.Spots.Select(spot => spot.At), Is.Unique, stage.StageScene);
            }

            Assert.That(config.Stages.Select(look => look.Model), Is.Unique);
            Assert.That(config.Box, Is.Not.Null);
            Assert.That(config.Star, Is.Not.Null);
            Assert.That(config.Found, Is.Not.Null, "Run the builder of the things to find.");
        }

        [Test]
        public void InFenlight_NothingLiesWhereTheWaterStaysHigh()
        {
            // Once the locks have let it in, it stands at 0.1 for good.
            Assert.That(StageCollectiblesCatalog.ForStage(SceneNames.Fenlight).Spots.Select(spot => spot.At.y), Is.All.GreaterThan(0.1f));
        }

        [Test]
        public void AStar_NeedsEverything_AndTheHaresOfOldSavesCount()
        {
            const string Scene = SceneNames.Awakening;
            int total = StageCollectiblesCatalog.ForStage(Scene).ExpectedCount;
            var ids = new List<string> { $"{Scene}:Golden Hare 1", $"{Scene}:Golden Hare 2", StageStars.IdOf(Scene, 1), $"{SceneNames.Fenlight}:Golden Hare 3" };
            Assert.That(StageStars.EverFound(Scene, ids), Is.EqualTo(2), "The second counts once.");
            Assert.That(StageStars.Has(Scene, ids), Is.False);
            for (int i = 2; i < total; i++)
            {
                ids.Add(StageStars.IdOf(Scene, i));
            }

            Assert.That(StageStars.Has(Scene, ids), Is.True);
            Assert.That(StageStars.Has(SceneNames.Fenlight, ids), Is.False);
            Assert.That(StageStars.Has(SceneNames.Arena, ids), Is.False, "Nothing to find, no star.");
            Assert.That(StageStars.EverFound(Scene, null), Is.Zero);
        }

        [Test]
        public void TheJourney_AddsTheStagesUp_AndAStagePlayedAgainCountsOnce()
        {
            var journey = new JourneyTally();
            journey.Keep(SceneNames.Awakening, Stage(500f, 10f), 0, 5, 1);
            journey.Keep(SceneNames.Awakening, Stage(40f, 60f, finds: 2), 2, 5, 2);
            journey.Keep(SceneNames.SaltPans, Stage(70f, 20f, finds: 1), 7, 7, 4);
            Assert.That(journey.Stages.Count, Is.EqualTo(2));
            Assert.That(journey.Of(SceneNames.Awakening).Complete, Is.False);
            Assert.That(journey.Of(SceneNames.SaltPans).Complete, Is.True);

            StageStatsSnapshot sum = journey.Sum();
            Assert.That(sum.TwoPlayers, Is.True);
            Assert.That(sum.Players[0].DamageDone, Is.EqualTo(110));
            Assert.That(sum.Players[1].DamageDone, Is.EqualTo(80));
            Assert.That(sum.Players[0].EnemiesBeaten, Is.EqualTo(2));
            Assert.That(sum.Players[0].HardestBlow, Is.EqualTo(70), "The hardest, not all of them.");
            Assert.That(sum.Players[0].Finds, Is.EqualTo(3));
            Assert.That(new StageComparison(sum).Rows[(int)StageFeat.Found].Left, Is.EqualTo(3), "Those of all stages, a stage played again once.");
            Assert.That(sum.Players[0].Upgrades, Is.EqualTo(2), "Those they have, not added up.");
            Assert.That(new StageComparison(sum).Winner, Is.EqualTo(0));

            JourneyTally copy = journey.Copy();
            journey.Clear();
            Assert.That(copy.Stages.Count, Is.EqualTo(2));
            var back = UnityEngine.JsonUtility.FromJson<JourneyTally>(UnityEngine.JsonUtility.ToJson(copy));
            Assert.That(back.Sum().Players[0].DamageDone, Is.EqualTo(110), "It can lie in the save.");
        }
    }
}
