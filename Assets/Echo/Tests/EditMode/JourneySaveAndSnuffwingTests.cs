using System.IO;
using System.Linq;
using Echo.Enemies;
using Echo.Menus;
using Echo.Progression;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class JourneySaveAndSnuffwingTests
    {
        string _tempPath;

        [SetUp]
        public void SetUp()
        {
            _tempPath = Path.Combine(Path.GetTempPath(), $"echo-save-test-{System.Guid.NewGuid():N}.json");
            JourneySave.DisableDiskIO = false;
            JourneySave.CustomPath = _tempPath;
            JourneySave.ResetCache();
        }

        [TearDown]
        public void TearDown()
        {
            JourneySave.DisableDiskIO = false;
            JourneySave.CustomPath = null;
            JourneySave.ResetCache();
            if (!string.IsNullOrEmpty(_tempPath) && File.Exists(_tempPath))
            {
                File.Delete(_tempPath);
            }
        }

        static MeleeAttack SnuffwingLunge() => new MeleeAttack
        {
            HitboxCenter = new Vector3(0f, 1.05f, 0.5f),
            HitboxSize = new Vector3(1.2f, 1.6f, 1.5f),
        };

        // ---- JourneySaveData & JourneySave -----------------------------------------------------------------------------

        [Test]
        public void SaveData_KnowsEveryStageOfTheJourney()
        {
            Assert.That(JourneySaveData.CampaignStages, Is.EqualTo(LevelsPanel.Stages.Select(stage => stage.Scene).ToArray()),
                "A stage missing here can't be continued from.");
        }

        [Test]
        public void SaveData_JsonRoundTrip_PreservesFieldsAndDeduplicatesHares()
        {
            var data = new JourneySaveData();
            Assert.That(data.HasActiveRun, Is.False, "Fresh Awakening save should not show Continue.");

            Assert.That(data.RecordStageReached(SceneNames.SaltPans, sharedLevel: 4, sharedMemory: 35), Is.True);
            Assert.That(data.HasActiveRun, Is.True);
            Assert.That(data.FurthestStageIndex, Is.EqualTo(JourneySaveData.StageIndexFor(SceneNames.SaltPans)));

            Assert.That(data.RecordHareCaught("Awakening:Golden Hare 1"), Is.True);
            Assert.That(data.RecordHareCaught("Awakening:Golden Hare 1"), Is.False, "Duplicate hare must not inflate count.");
            Assert.That(data.RecordHareCaught("Awakening:Golden Hare 2"), Is.True);
            Assert.That(data.GoldenHaresCaughtTotal, Is.EqualTo(2));

            JourneySaveData restored = JourneySaveData.FromJson(data.ToJson());
            Assert.That(restored.CurrentStageScene, Is.EqualTo(SceneNames.SaltPans));
            Assert.That(restored.FurthestStageIndex, Is.EqualTo(data.FurthestStageIndex));
            Assert.That(restored.SharedLevel, Is.EqualTo(4));
            Assert.That(restored.SharedMemory, Is.EqualTo(35));
            Assert.That(restored.GoldenHaresCaughtTotal, Is.EqualTo(2));
            Assert.That(restored.CaughtHareIds, Is.EquivalentTo(new[] { "Awakening:Golden Hare 1", "Awakening:Golden Hare 2" }));
        }

        [Test]
        public void SaveData_Sanitize_DeduplicatesTamperedJsonAndRejectsInvalidStages()
        {
            const string tampered = @"{
                ""Version"": 99,
                ""CurrentStageScene"": ""Arena"",
                ""FurthestStageIndex"": 999,
                ""SharedLevel"": -4,
                ""SharedMemory"": -10,
                ""GoldenHaresCaughtTotal"": 99,
                ""CaughtHareIds"": [""Awakening:Golden Hare 1"", ""  "", ""Awakening:Golden Hare 1"", ""WarFront:Golden Hare 1""]
            }";

            JourneySaveData data = JourneySaveData.FromJson(tampered);
            Assert.That(data.Version, Is.EqualTo(JourneySaveData.CurrentVersion));
            Assert.That(data.CurrentStageScene, Is.EqualTo(SceneNames.Awakening));
            Assert.That(data.HasActiveRun, Is.False);
            Assert.That(data.FurthestStageIndex, Is.EqualTo(JourneySaveData.CampaignStages.Length - 1));
            Assert.That(data.SharedLevel, Is.Zero);
            Assert.That(data.SharedMemory, Is.EqualTo(0));
            Assert.That(data.GoldenHaresCaughtTotal, Is.EqualTo(2));
            Assert.That(data.CaughtHareIds.Count, Is.EqualTo(2));
        }

        [Test]
        public void SaveData_ResetActiveRun_ClearsProgressButKeepsGoldenHares()
        {
            var data = new JourneySaveData();
            data.RecordStageReached(SceneNames.Highmarch, sharedLevel: 5, sharedMemory: 12);
            data.RecordHareCaught("Awakening:Golden Hare 3");
            Assert.That(data.HasActiveRun, Is.True);

            data.ResetActiveRun();
            Assert.That(data.HasActiveRun, Is.False);
            Assert.That(data.CurrentStageScene, Is.EqualTo(SceneNames.Awakening));
            Assert.That(data.HasReached(SceneNames.Highmarch), Is.True, "The level list stays open as far as they have ever been.");
            Assert.That(data.HasReached(SceneNames.BuriedPass), Is.False);
            Assert.That(data.SharedLevel, Is.Zero);
            Assert.That(data.SharedMemory, Is.EqualTo(0));
            Assert.That(data.GoldenHaresCaughtTotal, Is.EqualTo(1));
            Assert.That(data.CaughtHareIds, Does.Contain("Awakening:Golden Hare 3"));
        }

        [Test]
        public void JourneySave_PersistsAndReloadsUsingCustomPath_AndRespectsDisableDiskIO()
        {
            Assert.That(JourneySave.RecordStageReached(SceneNames.WarFront, sharedLevel: 3, sharedMemory: 20), Is.True);
            Assert.That(JourneySave.RecordHareCaught("Awakening:Golden Hare 1"), Is.True);
            Assert.That(File.Exists(_tempPath), Is.True);

            // Reload from disk with a cleared cache.
            JourneySave.ResetCache();
            Assert.That(JourneySave.HasActiveRun, Is.True);
            Assert.That(JourneySave.Current.CurrentStageScene, Is.EqualTo(SceneNames.WarFront));
            Assert.That(JourneySave.Current.SharedLevel, Is.EqualTo(3));
            Assert.That(JourneySave.Current.SharedMemory, Is.EqualTo(20));
            Assert.That(JourneySave.Current.GoldenHaresCaughtTotal, Is.EqualTo(1));

            // DisableDiskIO prevents touching disk even when mutating memory.
            JourneySave.DisableDiskIO = true;
            JourneySave.ResetCache();
            Assert.That(JourneySave.HasActiveRun, Is.False);
            JourneySave.RecordStageReached(SceneNames.Fenlight, sharedLevel: 7, sharedMemory: 5);
            Assert.That(JourneySave.HasActiveRun, Is.True);

            JourneySave.DisableDiskIO = false;
            JourneySave.ResetCache();
            Assert.That(JourneySave.Current.CurrentStageScene, Is.EqualTo(SceneNames.WarFront), "Disabled disk IO must not overwrite saved file.");

            JourneySave.Delete(JourneySave.Slot);
            Assert.That(File.Exists(_tempPath), Is.False);
            Assert.That(JourneySave.HasActiveRun, Is.False);
        }

        [Test]
        public void ACheckpoint_KeepsLevelAndUpgrades_ButOnlyForTheStageTheJourneyStandsAt_AndNeverLess()
        {
            ProgressionConfig config = ScriptableObject.CreateInstance<ProgressionConfig>();
            try
            {
                var progression = new SharedProgression(config);
                progression.AddMemory(progression.MemoryForNextLevel);
                progression.TryPick(1, 0, out UpgradeKind chosen);
                JourneySave.RecordStageReached(SceneNames.Greenwood, 0, 0);
                JourneySave.ContinueJourney(null);
                JourneySave.OnCheckpoint(SceneNames.WarFront, progression);
                Assert.That(JourneySave.Current.SharedLevel, Is.Zero, "An earlier stage, played again.");
                JourneySave.OnCheckpoint(SceneNames.Greenwood, progression);
                JourneySave.ResetCache();
                Assert.That(JourneySave.Current.SharedLevel, Is.EqualTo(1));
                JourneySave.ContinueJourney(null);

                JourneySave.OnCheckpoint(SceneNames.Greenwood, new SharedProgression(config));
                Assert.That(JourneySave.Current.SharedLevel, Is.EqualTo(1), "A fresh start of the same stage takes nothing.");

                var again = new SharedProgression(config);
                JourneySave.ApplyToProgression(again);
                Assert.That(again.UpgradesFor(1).CountOf(chosen), Is.EqualTo(1));
                Assert.That(again.PendingCountFor(1), Is.EqualTo(0));
                Assert.That(again.PendingCountFor(0), Is.EqualTo(1), "Player 1 still has a choice.");

                JourneySave.StartNewJourney();
                Assert.That(JourneySave.Current.Picks, Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ASaveFromBeforeUpgradesWereKept_OffersThemAnew()
        {
            ProgressionConfig config = ScriptableObject.CreateInstance<ProgressionConfig>();
            try
            {
                JourneySaveData old = JourneySaveData.FromJson(@"{ ""Version"": 1, ""CurrentStageScene"": ""Greenwood"", ""SharedLevel"": 4, ""SharedMemory"": 3 }");
                var progression = new SharedProgression(config);
                progression.GoBackTo(old.Progress());
                Assert.That(progression.Level, Is.EqualTo(4));
                Assert.That(progression.PendingCountFor(0), Is.EqualTo(4));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        /// <summary>N323: journeys began at level 1 before.</summary>
        [Test]
        public void ASaveFromBeforeLevelZero_BeginsLikeANewOne_OnlyIfItHasGotNowhere()
        {
            Assert.That(JourneySaveData.FromJson(@"{ ""Version"": 4, ""CurrentStageScene"": ""Awakening"", ""SharedLevel"": 1 }").SharedLevel, Is.Zero);
            Assert.That(JourneySaveData.FromJson(@"{ ""Version"": 4, ""CurrentStageScene"": ""Awakening"", ""SharedLevel"": 1, ""SharedMemory"": 20 }").SharedLevel, Is.EqualTo(1));
            Assert.That(JourneySaveData.FromJson(@"{ ""Version"": 4, ""CurrentStageScene"": ""WarFront"", ""SharedLevel"": 1 }").SharedLevel, Is.EqualTo(1));
            Assert.That(JourneySaveData.FromJson(@"{ ""Version"": 5, ""CurrentStageScene"": ""Awakening"", ""SharedLevel"": 1 }").SharedLevel, Is.EqualTo(1));
            Assert.That(new JourneySaveData().SharedLevel, Is.Zero);
        }

        [Test]
        public void SharedProgression_RestoreProgress_ClampsLevelAndMemory()
        {
            ProgressionConfig config = ScriptableObject.CreateInstance<ProgressionConfig>();
            try
            {
                var progression = new SharedProgression(config);
                progression.RestoreProgress(3, 10);
                Assert.That(progression.Level, Is.EqualTo(3));
                Assert.That(progression.Memory, Is.EqualTo(10));

                progression.RestoreProgress(999, 999);
                Assert.That(progression.Level, Is.EqualTo(config.MaxLevel));
                Assert.That(progression.Memory, Is.EqualTo(0));

                progression.RestoreProgress(0, -5);
                Assert.That(progression.Level, Is.Zero);
                Assert.That(progression.Memory, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        // ---- Snuffwing lure swoop & flyer height anchor ----------------------------------------------------------------

        [Test]
        public void LureInStrikeReach_HitsLanternBelowDeckEdge_LikeFenlightMarketCase()
        {
            MeleeAttack attack = SnuffwingLunge();

            // FenlightTests geometry: moth held on Market deck (y=+1.0) against FL_Rail (r=10.07),
            // facing One at (22.19, -0.83, 25.21) carrying lantern at y=+0.122 (~0.73 m ahead, 0.878 m below feet).
            Vector3 belowDeckLure = new Vector3(0f, -0.878f, 0.73f);
            Assert.That(Enemy.LureInStrikeReach(belowDeckLure, attack), Is.True);

            // Same-level lantern inside the regular hitbox still connects.
            Vector3 flatGroundLure = new Vector3(0.2f, 0.952f, 0.8f);
            Assert.That(Enemy.LureInStrikeReach(flatGroundLure, attack), Is.True);

            // Horizontal dodge outside hitbox X/Z still misses even when lower.
            Assert.That(Enemy.LureInStrikeReach(new Vector3(0.75f, -0.878f, 0.73f), attack), Is.False);
            Assert.That(Enemy.LureInStrikeReach(new Vector3(0f, -0.878f, 1.4f), attack), Is.False);

            // Lantern far below (e.g., deep cliff > LureDiveBelowFeet) or well above hitbox still misses.
            Assert.That(Enemy.LureInStrikeReach(new Vector3(0f, -2.5f, 0.73f), attack), Is.False);
            Assert.That(Enemy.LureInStrikeReach(new Vector3(0f, 2.2f, 0.73f), attack), Is.False);
        }

        [Test]
        public void DesiredFlyerHeight_AnchorsToGroundedSurfaceWhenPlayerJumps_AndFollowsLureWhenSeekingLight()
        {
            // Non-luring flyer (e.g. Leafwing) must ignore airborne player Y and stay anchored to LastSafeGround.
            float groundedWant = Enemy.DesiredFlyerHeight(
                lastLevelY: 2.5f,
                luring: false,
                lureY: 0f,
                hasTarget: true,
                targetGrounded: true,
                targetY: 0f,
                targetLastSafeGroundY: 0f,
                drops: true,
                hoverHeight: 3.4f);
            float jumpingWant = Enemy.DesiredFlyerHeight(
                lastLevelY: 2.5f,
                luring: false,
                lureY: 0f,
                hasTarget: true,
                targetGrounded: false,
                targetY: 2.1f,
                targetLastSafeGroundY: 0f,
                drops: true,
                hoverHeight: 3.4f);
            Assert.That(jumpingWant, Is.EqualTo(groundedWant));
            Assert.That(jumpingWant, Is.EqualTo(3.4f));

            // Luring flyer (Snuffwing) still descends/climbs toward the lure itself.
            float lureWant = Enemy.DesiredFlyerHeight(
                lastLevelY: 1.0f,
                luring: true,
                lureY: 0.122f,
                hasTarget: false,
                targetGrounded: false,
                targetY: 0f,
                targetLastSafeGroundY: 0f,
                drops: false,
                hoverHeight: 1.9f);
            Assert.That(lureWant, Is.EqualTo(0.122f - Enemy.UnderLure).Within(1e-4f));
        }
    }
}
