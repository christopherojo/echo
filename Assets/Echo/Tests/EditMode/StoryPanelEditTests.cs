using Echo.Menus;
using Echo.Session;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// Verifies all 10 illustrated comic story panel chapters (30 plates at 1280x720, accurate 0..9 Crown Shard
    /// progression including Greenwood 6->7 of 9), illustrated CrownProgressOverlay sprites, StageCollectiblesCatalog
    /// live-count honesty, StageSummaryPanel 2P MVP card, and SaltPans -> Highmarch / Fenlight -> Greenwood links.
    /// </summary>
    public class StoryPanelEditTests
    {
        [Test]
        public void AllTenStoryChapters_HaveValidComicPlatesTitlesMemoryCountsAndCaptions()
        {
            Assert.That(StoryPanelOverlay.AllChapters.Count, Is.EqualTo(10));

            foreach (StoryPanelOverlay.ChapterSpec spec in StoryPanelOverlay.AllChapters)
            {
                Assert.That(spec.StageScene, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.ChapterTitle, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.MemoryStatusLabel, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.MemoryStatusLabel, Does.Contain("OF 9"), $"{spec.StageScene} uses 9-boss Crown count.");
                Assert.That(spec.PostBossMemoryFlash, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.Captions, Is.Not.Null.And.Length.EqualTo(3));
                for (int c = 0; c < spec.Captions.Length; c++)
                {
                    Assert.That(spec.Captions[c], Is.Not.Null.And.Not.Empty, $"{spec.StageScene} caption {c}");
                }

                Texture2D[] plates = StoryPanelOverlay.LoadPlates(spec);
                Assert.That(plates.Length, Is.EqualTo(3), $"{spec.StageScene} must load 3 genuine illustrated comic plates.");
                for (int i = 0; i < plates.Length; i++)
                {
                    Assert.That(plates[i], Is.Not.Null);
                    Assert.That(plates[i].width, Is.GreaterThanOrEqualTo(1280), $"{spec.ResourcePrefix}_{i + 1:00} width.");
                    Assert.That(plates[i].height, Is.GreaterThanOrEqualTo(720), $"{spec.ResourcePrefix}_{i + 1:00} height.");
                }
            }

            // Verify Greenwood's corrected 9-boss Crown Shard count (6 of 9 held on entry, seeking 7 of 9) and 09-10 progression.
            StoryPanelOverlay.ChapterSpec greenwood = StoryPanelOverlay.FindChapter(SceneNames.Greenwood);
            Assert.That(greenwood, Is.Not.Null);
            Assert.That(greenwood.ShardsHeldOnEntry, Is.EqualTo(6));
            Assert.That(greenwood.ShardsTargetAfterStage, Is.EqualTo(7));
            Assert.That(greenwood.MemoryStatusLabel, Does.Contain("6 OF 9"));
            Assert.That(greenwood.Captions[2], Does.Contain("7 of 9"));

            StoryPanelOverlay.ChapterSpec lostValley = StoryPanelOverlay.FindChapter(SceneNames.LostValley);
            Assert.That(lostValley, Is.Not.Null);
            Assert.That(lostValley.ShardsHeldOnEntry, Is.EqualTo(7));
            Assert.That(lostValley.ShardsTargetAfterStage, Is.EqualTo(8));

            StoryPanelOverlay.ChapterSpec oldCapital = StoryPanelOverlay.FindChapter(SceneNames.OldCapital);
            Assert.That(oldCapital, Is.Not.Null);
            Assert.That(oldCapital.ShardsHeldOnEntry, Is.EqualTo(8));
            Assert.That(oldCapital.ShardsTargetAfterStage, Is.EqualTo(9));
        }

        [Test]
        public void StageSummaryPanel_BuildsUpperLeftEditorialDarkInkAndGoldCard()
        {
            var host = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var snapshot = new StageStatsSnapshot(new[]
                {
                    new PlayerStageStats(0, true, 420, 45, 7, 0, 1, 1, new Color(0.95f, 0.78f, 0.35f)),
                    new PlayerStageStats(1, true, 380, 60, 6, 1, 0, 0, new Color(0.45f, 0.85f, 0.92f)),
                }, SceneNames.Awakening, 3);

                RectTransform card = StageSummaryPanel.Build(host.transform, snapshot);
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
        public void StageCollectiblesCatalog_MapsAllTenCampaignStages_AndTrustsLiveZeroCount()
        {
            Assert.That(StageCollectiblesCatalog.CampaignStages.Count, Is.EqualTo(10));
            foreach (StageCollectibleInfo info in StageCollectiblesCatalog.CampaignStages)
            {
                Assert.That(info.StageScene, Is.Not.Empty);
                Assert.That(info.CollectibleName, Is.Not.Empty);
                Assert.That(info.ExpectedCount, Is.GreaterThanOrEqualTo(1), $"{info.StageScene} expected collectible count.");
            }

            Assert.That(StageCollectiblesCatalog.ForStage(SceneNames.Awakening).ExpectedCount, Is.EqualTo(3));
            Assert.That(StageCollectiblesCatalog.ForStage(SceneNames.Arena).ExpectedCount, Is.EqualTo(0));
            // When liveRegisteredCount == 0 in a live stage, NEVER fabricate 0 / 1!
            Assert.That(StageCollectiblesCatalog.ResolveTotal(SceneNames.Greenwood, liveRegisteredCount: 0), Is.EqualTo(0));
            Assert.That(StageCollectiblesCatalog.ResolveTotal(SceneNames.Greenwood, liveRegisteredCount: -1), Is.EqualTo(1));
            Assert.That(StageCollectiblesCatalog.FormatProgress(0, 0), Is.EqualTo("None"));
            Assert.That(StageCollectiblesCatalog.FormatProgress(2, 3), Is.EqualTo("2 / 3"));
        }

        [Test]
        public void CrownProgressOverlay_CoversAllNineBossShards_AndHasIllustratedCrownSprites()
        {
            CrownProgressOverlay.ResetProgress();
            Assert.That(CrownProgressOverlay.TotalCrownPieces, Is.EqualTo(9));
            Assert.That(CrownProgressOverlay.AllShards.Count, Is.EqualTo(9));
            Assert.That(CrownProgressOverlay.RecoveredCount, Is.EqualTo(0));

            Assert.That(CrownProgressOverlay.TryInfoForScene(SceneNames.Greenwood, out CrownProgressOverlay.BossShardInfo gw), Is.True);
            Assert.That(gw.ShardNumber, Is.EqualTo(7));
            Assert.That(gw.GuardianName, Is.EqualTo("BELFRY STAG"));

            Assert.That(CrownProgressOverlay.TryInfoForScene(SceneNames.LostValley, out CrownProgressOverlay.BossShardInfo lv), Is.True);
            Assert.That(lv.ShardNumber, Is.EqualTo(8));
            Assert.That(lv.GuardianName, Is.EqualTo("VALLEY HOUNDS"));

            Assert.That(CrownProgressOverlay.TryInfoForScene(SceneNames.OldCapital, out CrownProgressOverlay.BossShardInfo oc), Is.True);
            Assert.That(oc.ShardNumber, Is.EqualTo(9));
            Assert.That(oc.GuardianName, Is.EqualTo("LANTERN KEEPER"));

            foreach (string res in new[] { "UI/Crown/CrownBase", "UI/Crown/CrownSpireLit", "UI/Crown/CrownSpireEmpty", "UI/Crown/CrownShardSprite", "UI/Crown/CrownStarburst" })
            {
                Texture2D tex = Resources.Load<Texture2D>(res);
                Assert.That(tex, Is.Not.Null, $"Illustrated Crown UI sprite missing: Resources/{res}");
            }
        }

        [Test]
        public void SaltPansAndFenlightScenes_LinkStageExitsToHighmarchAndGreenwood()
        {
            Scene saltPans = EditorSceneManager.OpenScene("Assets/Echo/Scenes/SaltPans.unity", OpenSceneMode.Single);
            Assert.That(saltPans.IsValid(), Is.True);
            StageExit spExit = Object.FindAnyObjectByType<StageExit>();
            Assert.That(spExit, Is.Not.Null, "SaltPans must have a StageExit.");
            Assert.That(spExit.NextScene, Is.EqualTo(SceneNames.Highmarch), "SaltPans exit must link to Highmarch.");

            Scene fenlight = EditorSceneManager.OpenScene("Assets/Echo/Scenes/Fenlight.unity", OpenSceneMode.Single);
            Assert.That(fenlight.IsValid(), Is.True);
            StageExit flExit = Object.FindAnyObjectByType<StageExit>();
            Assert.That(flExit, Is.Not.Null, "Fenlight must have a StageExit.");
            Assert.That(flExit.NextScene, Is.EqualTo(SceneNames.Greenwood), "Fenlight exit must link to Greenwood.");
        }
    }
}
