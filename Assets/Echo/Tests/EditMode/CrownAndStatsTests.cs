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
            Assert.That(StageCollectiblesCatalog.CampaignStages.Count, Is.EqualTo(13));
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
        public void CrownProgressOverlay_CoversAllNineBossShards_AndEachHasItsOwnPart()
        {
            CrownProgressOverlay.ResetProgress();
            Assert.That(CrownProgressOverlay.TotalCrownPieces, Is.EqualTo(9));
            Assert.That(CrownProgressOverlay.AllShards.Count, Is.EqualTo(9));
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
            for (int piece = 1; piece <= CrownArt.Pieces; piece++)
            {
                Assert.That(CrownArt.Of(art.Models, piece), Is.Not.Null, $"No model of piece {piece}; run InterfaceKitBuilder.Build.");
                Assert.That(CrownArt.Of(art.Models, piece).subMeshCount, Is.EqualTo(2), "Its metal and its stones.");
                Assert.That(CrownArt.Of(art.Pictures, piece), Is.Not.Null);
                Assert.That(CrownArt.Of(art.Lines, piece), Is.Not.Null);
            }
        }
    }
}
