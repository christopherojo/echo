using System.Linq;
using Echo.Menus;
using Echo.Session;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Tests.EditMode
{
    /// <summary>The live stats card, what there is to find in each stage, and the crown that counts the pieces.</summary>
    public class CrownAndStatsTests
    {
        [Test]
        public void StageStatsCard_BuildsUpperLeftEditorialDarkInkAndGoldCard()
        {
            var host = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var snapshot = new StageStatsSnapshot(new[]
                {
                    new PlayerStageStats(0, true, 420, 45, 7, 0, 1, 1, new Color(0.95f, 0.78f, 0.35f)),
                    new PlayerStageStats(1, true, 380, 60, 6, 1, 0, 0, new Color(0.45f, 0.85f, 0.92f)),
                }, SceneNames.Awakening, 3);

                RectTransform card = StageStatsCard.Build(host.transform, snapshot);
                Assert.That(card, Is.Not.Null);
                Assert.That(card.anchorMin, Is.EqualTo(new Vector2(0f, 1f)), "Anchored cleanly to upper-left so road below is clear.");
                Assert.That(card.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
                Assert.That(card.Find("Gold Border Top"), Is.Not.Null);
                Assert.That(card.Find("Gold Border Bottom"), Is.Not.Null);
                Assert.That(card.Find("Crest Top Left"), Is.Not.Null);
                Assert.That(card.Find("Crest Top Right"), Is.Not.Null);
                Assert.That(card.Find("Header Rule"), Is.Not.Null);
                Assert.That(card.Find("MVP Banner"), Is.Not.Null, "2P summary displays overall WINNER / MVP banner.");
                Assert.That(card.Find("P1 Result Badge").GetComponent<Text>().text, Does.Contain("MVP"));
                Assert.That(card.Find("P2 Result Badge").GetComponent<Text>().text, Does.Contain("RUNNER-UP"));

                Image bg = card.GetComponent<Image>();
                Assert.That(bg.raycastTarget, Is.False, "Summary card must never block clicks.");
                Assert.That(bg.color.r, Is.LessThan(0.1f), "Editorial dark-ink backdrop.");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void StageCollectiblesCatalog_MapsAllCampaignStages_AndTrustsLiveZeroCount()
        {
            Assert.That(StageCollectiblesCatalog.CampaignStages.Count, Is.EqualTo(14));
            foreach (StageCollectibleInfo info in StageCollectiblesCatalog.CampaignStages)
            {
                Assert.That(info.StageScene, Is.Not.Empty);
                Assert.That(info.CollectibleName, Is.Not.Empty);
                bool onlyAFight = info.StageScene == SceneNames.MusterGround || info.StageScene == SceneNames.FenFerry;
                Assert.That(info.ExpectedCount, onlyAFight ? Is.Zero : Is.GreaterThanOrEqualTo(1), $"{info.StageScene} expected collectible count.");
            }

            Assert.That(StageCollectiblesCatalog.ForStage(SceneNames.Awakening).ExpectedCount, Is.EqualTo(5));
            Assert.That(StageCollectiblesCatalog.ForStage(SceneNames.Arena).ExpectedCount, Is.EqualTo(0));
            // When liveRegisteredCount == 0 in a live stage, NEVER fabricate 0 / 1!
            Assert.That(StageCollectiblesCatalog.ResolveTotal(SceneNames.Greenwood, liveRegisteredCount: 0), Is.EqualTo(0));
            Assert.That(StageCollectiblesCatalog.ResolveTotal(SceneNames.Greenwood, liveRegisteredCount: -1), Is.EqualTo(6));
            Assert.That(StageCollectiblesCatalog.FormatProgress(0, 0), Is.EqualTo("None"));
            Assert.That(StageCollectiblesCatalog.FormatProgress(2, 3), Is.EqualTo("2 / 3"));
        }

        [Test]
        public void CrownProgressOverlay_CoversEveryBoss_AndEachHasItsOwnPart()
        {
            CrownProgressOverlay.ResetProgress();
            Assert.That(CrownArt.Pieces, Is.EqualTo(9), "The band stays as it was; the double and the Lantern Keeper wear it.");
            Assert.That(CrownProgressOverlay.TotalCrownParts, Is.EqualTo(12));
            Assert.That(CrownProgressOverlay.AllShards.Count, Is.EqualTo(12));
            Assert.That(CrownProgressOverlay.RecoveredCount, Is.EqualTo(0));

            Assert.That(CrownProgressOverlay.TryInfoForScene(SceneNames.Greenwood, out CrownProgressOverlay.BossShardInfo gw), Is.True);
            Assert.That(gw.ShardNumber, Is.EqualTo(4), "In the order of the stages.");
            Assert.That(gw.GuardianName, Is.EqualTo("BELFRY STAG"));

            Assert.That(CrownProgressOverlay.TryInfoForScene(SceneNames.LostValley, out CrownProgressOverlay.BossShardInfo lv), Is.True);
            Assert.That(lv.ShardNumber, Is.EqualTo(8));
            Assert.That(lv.GuardianName, Is.EqualTo("VALLEY HOUNDS"));

            Assert.That(CrownProgressOverlay.TryInfoForScene(SceneNames.OldCapital, out CrownProgressOverlay.BossShardInfo oc), Is.True);
            Assert.That(oc.ShardNumber, Is.EqualTo(9));
            Assert.That(oc.GuardianName, Is.EqualTo("LANTERN KEEPER"));

            CrownArt art = CrownArt.Load();
            for (int part = 1; part <= CrownArt.Parts; part++)
            {
                Assert.That(CrownArt.Of(art.Models, part), Is.Not.Null, $"No model of part {part}; run CrownAndCloakBuilder.Build.");
                Assert.That(CrownArt.Of(art.Models, part).subMeshCount, Is.EqualTo(2), "Its metal and its stones.");
                Assert.That(CrownArt.Of(art.Pictures, part), Is.Not.Null, $"No picture of part {part}.");
                Assert.That(CrownArt.Of(art.Lines, part), Is.Not.Null, $"No outline of part {part}.");
            }
        }

        [Test]
        public void ThePartsOfTheCrown_AreWonInTheOrderOfTheJourney()
        {
            string[] stages = LevelsPanel.Stages.Select(stage => stage.Scene).Where(scene => scene != SceneNames.Highmarch && scene != SceneNames.TangledMile).ToArray();
            Assert.That(CrownProgressOverlay.AllShards.Select(shard => shard.StageScene), Is.EqualTo(stages), "Every stage with a boss gives one; only Highmarch's road and the Tangled Mile have none.");
            Assert.That(CrownProgressOverlay.AllShards.Select(shard => shard.ShardNumber), Is.EquivalentTo(Enumerable.Range(1, CrownArt.Parts)));
            for (int step = 0; step < CrownArt.Parts; step++)
            {
                int part = CrownArt.At(step);
                Assert.That(CrownArt.StepOf(part), Is.EqualTo(step));
                Assert.That(CrownProgressOverlay.AllShards[step].ShardNumber, Is.EqualTo(part));
                Assert.That(CrownProgressOverlay.InfoForShard(part).StageScene, Is.EqualTo(stages[step]));
            }
        }

        /// <summary>The three guards between the kingdoms each keep a clasp, over a break between two pieces that are won by then.</summary>
        [TestCase(10, SceneNames.MusterGround, "DRUM CAPTAIN", 4, 2, 5)]
        [TestCase(11, SceneNames.LastSpan, "CABLEWRIGHT", 1, 3, 7)]
        [TestCase(12, SceneNames.FenFerry, "FERRY WARDEN", 5, 7, 8)]
        public void AGuardsClasp_HoldsTwoPiecesThatAreThere_AndTheNextPieceComesAfterIt(int clasp, string stage, string guard, int left, int right, int next)
        {
            CrownProgressOverlay.ResetProgress();
            Assert.That(CrownProgressOverlay.TryInfoForScene(stage, out CrownProgressOverlay.BossShardInfo info), Is.True);
            Assert.That((info.ShardNumber, info.GuardianName), Is.EqualTo((clasp, guard)));
            Assert.That(CrownArt.IsClasp(clasp), Is.True);
            Assert.That(CrownArt.IsClasp(left) || CrownArt.IsClasp(right), Is.False);
            Assert.That(Mathf.Max(CrownArt.StepOf(left), CrownArt.StepOf(right)), Is.LessThan(CrownArt.StepOf(clasp)), "Both pieces are there when it is won.");
            CrownArt art = CrownArt.Load();
            Assert.That(art.Places.Length, Is.EqualTo(CrownArt.Parts), "Run CrownAndCloakBuilder.Build.");
            Assert.That(art.PlaceOf(clasp).x, Is.InRange(art.PlaceOf(left).x, art.PlaceOf(right).x), "It lies between them.");

            try
            {
                CrownProgressOverlay crown = CrownProgressOverlay.ShowShardRecovered(clasp);
                Assert.That(crown.DisplayedShardNumber, Is.EqualTo(clasp));
                Assert.That(crown.DisplayedRecoveredCount, Is.EqualTo(CrownArt.StepOf(clasp) + 1));
                Assert.That(crown.NextPart, Is.EqualTo(next));
                Assert.That(Named(crown, $"Piece {left}") && Named(crown, $"Piece {right}"), Is.True, "What it holds is there.");
                Assert.That(Named(crown, $"Piece {clasp}").transform.GetSiblingIndex(), Is.GreaterThan(Mathf.Max(Named(crown, $"Piece {left}").transform.GetSiblingIndex(), Named(crown, $"Piece {right}").transform.GetSiblingIndex())), "And it lies over it.");
            }
            finally
            {
                CrownProgressOverlay.ResetProgress();
            }
        }

        /// <summary>
        /// Nothing about the crown is saved: what lies behind the party counts as won. So a journey from the time when the three
        /// guards still kept nothing has their clasps as well.
        /// </summary>
        [Test]
        public void ASavedJourney_HasTheClaspsOfTheGuardsBehindIt()
        {
            CrownProgressOverlay.ResetProgress();
            try
            {
                CrownProgressOverlay crown = CrownProgressOverlay.ShowShardRecovered(8);
                Assert.That(crown.DisplayedRecoveredCount, Is.EqualTo(11));
                Assert.That(crown.NextPart, Is.EqualTo(9));
                Assert.That(new[] { 10, 11, 12 }.All(clasp => Named(crown, $"Clasp {clasp}") != null), Is.True);

                CrownProgressOverlay.ResetProgress();
                crown = CrownProgressOverlay.ShowShardRecovered(4);
                Assert.That(crown.DisplayedRecoveredCount, Is.EqualTo(4));
                Assert.That(crown.NextPart, Is.EqualTo(10), "The first clasp is next.");
                Assert.That(new[] { 10, 11, 12 }.Any(clasp => Named(crown, $"Clasp {clasp}") != null || Named(crown, $"Gap {clasp}") != null), Is.False, "Those that come later aren't hinted at: the band has no gap there.");

                CrownProgressOverlay.ResetProgress();
                Assert.That(CrownProgressOverlay.ShowShardRecovered(9).NextPart, Is.Zero, "The crown is whole.");
                Assert.That(CrownProgressOverlay.Current.DisplayedRecoveredCount, Is.EqualTo(12));
            }
            finally
            {
                CrownProgressOverlay.ResetProgress();
            }
        }

        static Image Named(CrownProgressOverlay crown, string name) => crown.GetComponentsInChildren<Image>(true).FirstOrDefault(image => image.name == name);
    }
}
