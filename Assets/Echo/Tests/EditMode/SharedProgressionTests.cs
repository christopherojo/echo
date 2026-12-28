using System.Collections.Generic;
using System.Linq;
using Echo.Combat;
using Echo.Echoes;
using Echo.Progression;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class SharedProgressionTests
    {
        ProgressionConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ProgressionConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void SharedBar_LevelsUpAndQueuesIndependentThreeCardOffersForBothPlayers()
        {
            var prog = new SharedProgression(_config, seed: 42);
            Assert.That(prog.Level, Is.Zero, "Nothing is learned yet (N323).");
            Assert.That(prog.PendingCountFor(0), Is.EqualTo(0));
            Assert.That(prog.PendingCountFor(1), Is.EqualTo(0));

            int gained = prog.AddMemory(_config.FirstLevelMemory + 15);
            Assert.That(gained, Is.EqualTo(1));
            Assert.That(prog.Level, Is.EqualTo(1));
            Assert.That(prog.IsFirstChoiceDue(0), Is.True);
            Assert.That(prog.Memory, Is.EqualTo(15));

            IReadOnlyList<UpgradeKind> p1Offer = prog.CurrentOfferFor(0);
            IReadOnlyList<UpgradeKind> p2Offer = prog.CurrentOfferFor(1);
            Assert.That(p1Offer, Is.Not.Null);
            Assert.That(p2Offer, Is.Not.Null);
            Assert.That(p1Offer.Count, Is.EqualTo(3));
            Assert.That(p2Offer.Count, Is.EqualTo(3));
            Assert.That(p1Offer.Distinct().Count(), Is.EqualTo(3), "Offer contains 3 distinct upgrades.");
            Assert.That(p2Offer.Distinct().Count(), Is.EqualTo(3));

            // P1 picks without touching P2's offer!
            Assert.That(prog.TryPick(0, 0, out UpgradeKind p1Pick), Is.True);
            Assert.That(prog.PendingCountFor(0), Is.EqualTo(0));
            Assert.That(prog.PendingCountFor(1), Is.EqualTo(1), "P2's choice remains open and unblocked.");
            Assert.That(prog.UpgradesFor(0).TotalPicked, Is.EqualTo(1));
            Assert.That(prog.UpgradesFor(1).TotalPicked, Is.EqualTo(0));
            Assert.That(prog.IsFirstChoiceDue(0), Is.False);
            Assert.That(prog.IsFirstChoiceDue(1), Is.True);

            Assert.That(prog.TryPick(1, 2, out UpgradeKind p2Pick), Is.True);
            Assert.That(prog.PendingCountFor(1), Is.EqualTo(0));
            Assert.That(prog.UpgradesFor(1).CountOf(p2Pick), Is.EqualTo(1));
            Assert.That(prog.UpgradesFor(0).CountOf(p1Pick), Is.EqualTo(1));
        }

        [Test]
        public void AllFiveUpgradeTypes_ModifyStatsPerConfig()
        {
            var upgrades = new PlayerUpgrades();
            upgrades.Apply(UpgradeKind.SwordDamage, _config);
            upgrades.Apply(UpgradeKind.MaxHealth, _config);
            upgrades.Apply(UpgradeKind.AttackSpeed, _config);
            upgrades.Apply(UpgradeKind.EchoLength, _config);
            upgrades.Apply(UpgradeKind.EchoCharge, _config);

            Assert.That(upgrades.DamageMultiplier, Is.EqualTo(1f + _config.DamageStep).Within(1e-4f));
            Assert.That(upgrades.BonusMaxHealth, Is.EqualTo(_config.HealthStep).Within(1e-4f));
            Assert.That(upgrades.AttackSpeedMultiplier, Is.EqualTo(1f + _config.AttackSpeedStep).Within(1e-4f));
            Assert.That(upgrades.BonusEchoDuration, Is.EqualTo(_config.EchoLengthStep).Within(1e-4f));
            Assert.That(upgrades.BonusEchoCharges, Is.EqualTo(1));
        }

        [Test]
        public void EchoChargeUpgrade_LeavesPoolOnceCapReached()
        {
            var upgrades = new PlayerUpgrades();
            for (int i = 0; i < _config.MaxExtraEchoCharges; i++)
            {
                Assert.That(upgrades.IsEligible(UpgradeKind.EchoCharge, _config), Is.True);
                upgrades.Apply(UpgradeKind.EchoCharge, _config);
            }

            Assert.That(upgrades.IsEligible(UpgradeKind.EchoCharge, _config), Is.False);
        }

        [Test]
        public void NewUpgrades_ChangeRunningRollingParryingAndHealing()
        {
            var upgrades = new PlayerUpgrades();
            upgrades.Apply(UpgradeKind.RunSpeed, _config);
            upgrades.Apply(UpgradeKind.RollReach, _config);
            upgrades.Apply(UpgradeKind.ParryWindow, _config);
            upgrades.Apply(UpgradeKind.Lifeblood, _config);
            Assert.That(upgrades.RunSpeedMultiplier, Is.EqualTo(1f + _config.RunSpeedStep).Within(1e-4f));
            Assert.That(upgrades.RollReachMultiplier, Is.EqualTo(1f + _config.RollReachStep).Within(1e-4f));
            Assert.That(upgrades.BonusParryWindow, Is.EqualTo(_config.ParryWindowStep).Within(1e-4f));
            Assert.That(upgrades.HealthPerEnemy, Is.EqualTo(_config.LifebloodStep).Within(1e-4f));
        }

        [Test]
        public void EveryUpgrade_HasAMost_AndIsNeverOfferedBeyondIt()
        {
            _config.MaxLevel = 60;
            _config.FirstLevelMemory = _config.BaseMemoryPerLevel = 10;
            _config.MemoryPerLevelStep = 0;
            var prog = new SharedProgression(_config, seed: 5);
            prog.AddMemory(10 * 60);
            int most = PlayerUpgrades.All.Sum(kind => _config.MostOf(kind));
            int picked = 0;
            while (prog.TryPick(0, 0, out UpgradeKind _))
            {
                picked++;
            }

            Assert.That(picked, Is.EqualTo(most), "Everything there is, and then no more is asked.");
            Assert.That(prog.PendingCountFor(0), Is.EqualTo(0));
            foreach (UpgradeKind kind in PlayerUpgrades.All)
            {
                Assert.That(prog.UpgradesFor(0).CountOf(kind), Is.EqualTo(_config.MostOf(kind)), $"{kind}");
            }
        }

        [Test]
        public void GoingBack_TakesWhatWasWonSince_AndOffersTheSameChoicesAgain()
        {
            var prog = new SharedProgression(_config, seed: 9);
            prog.AddMemory(prog.MemoryForNextLevel);
            prog.TryPick(0, 1, out UpgradeKind kept);
            ProgressSave save = prog.Remember();

            prog.AddMemory(prog.MemoryForNextLevel + 7);
            UpgradeKind[] offered = prog.CurrentOfferFor(0).ToArray();
            prog.TryPick(0, 0, out UpgradeKind _);
            prog.TryPick(1, 0, out UpgradeKind _);

            prog.GoBackTo(save);
            Assert.That(prog.Level, Is.EqualTo(1));
            Assert.That(prog.Memory, Is.EqualTo(0));
            Assert.That(prog.UpgradesFor(0).TotalPicked, Is.EqualTo(1));
            Assert.That(prog.UpgradesFor(0).CountOf(kept), Is.EqualTo(1));
            Assert.That(prog.UpgradesFor(1).TotalPicked, Is.EqualTo(0));
            Assert.That(prog.PendingCountFor(0), Is.EqualTo(0));
            Assert.That(prog.PendingCountFor(1), Is.EqualTo(1), "Player 2 hadn't chosen yet.");

            prog.AddMemory(prog.MemoryForNextLevel);
            Assert.That(prog.CurrentOfferFor(0), Is.EqualTo(offered));
        }

        [Test]
        public void TheWaysCaps_HoldTheLevel_KeepOneFullBar_AndABossLetsItGoOn()
        {
            _config.FirstCap = 3;
            _config.MaxLevel = 9;
            _config.MemorySteps = new[] { 10, 20, 30, 40, 50 };
            _config.Caps = new[]
            {
                new LevelCap { AfterStage = JourneySaveData.CampaignStages[2], Level = 6 },
                new LevelCap { AfterStage = JourneySaveData.CampaignStages[6], Level = 9 },
            };
            Assert.That(_config.CapAt(2, bossBeaten: false), Is.EqualTo(3));
            Assert.That(_config.CapAt(2, bossBeaten: true), Is.EqualTo(6));
            Assert.That(_config.CapAt(3, bossBeaten: false), Is.EqualTo(6), "Later stages have it from the start.");
            Assert.That(_config.CapAt(7, bossBeaten: false), Is.EqualTo(9));

            var prog = new SharedProgression(_config);
            prog.AddMemory(500);
            Assert.That(prog.Level, Is.EqualTo(3));
            Assert.That(prog.IsHeld, Is.True);
            Assert.That(prog.Memory, Is.EqualTo(30), "One full bar waits, the rest is gone.");
            Assert.That(prog.ProgressFraction, Is.EqualTo(1f));

            Assert.That(prog.RaiseCap(6), Is.True);
            Assert.That(prog.Level, Is.EqualTo(4), "What waited counts at once.");
            Assert.That(prog.RaiseCap(3), Is.False);
            Assert.That(prog.Cap, Is.EqualTo(6), "It never goes down again.");
        }

        [Test]
        public void AnOldSaveAboveTheCap_KeepsItsLevelAndChoices()
        {
            _config.FirstCap = 3;
            _config.Caps = new[] { new LevelCap { AfterStage = JourneySaveData.CampaignStages[2], Level = 6 } };
            var picks = new int[PlayerUpgrades.All.Length];
            picks[(int)UpgradeKind.SwordDamage] = 4;
            var prog = new SharedProgression(_config);
            prog.GoBackTo(new ProgressSave(5, 12, 0, new[] { picks }));
            Assert.That(prog.Level, Is.EqualTo(5));
            Assert.That(prog.Memory, Is.EqualTo(12));
            Assert.That(prog.UpgradesFor(0).TotalPicked, Is.EqualTo(4));
        }

        [Test]
        public void TheJourneysCaps_NameRealBosses_AndThereIsEnoughToChoose()
        {
            var journey = UnityEditor.AssetDatabase.LoadAssetAtPath<ProgressionConfig>("Assets/Echo/Config/Progression.asset");
            Assert.That(journey.CapAt(0, false), Is.EqualTo(5));
            Assert.That(journey.CapAt(JourneySaveData.StageIndexFor("SaltPans"), true), Is.EqualTo(10));
            Assert.That(journey.CapAt(JourneySaveData.StageIndexFor("Ashforge"), false), Is.EqualTo(10));
            Assert.That(journey.CapAt(JourneySaveData.StageIndexFor("Ashforge"), true), Is.EqualTo(15));
            Assert.That(journey.MemorySteps.Length, Is.EqualTo(journey.MaxLevel - 1));

            var prog = new SharedProgression(journey);
            prog.RaiseCap(journey.MaxLevel);
            prog.AddMemory(journey.FirstLevelMemory + journey.MemorySteps.Sum());
            Assert.That(prog.Level, Is.EqualTo(journey.MaxLevel));
            for (int i = 1; i <= journey.MaxLevel; i++)
            {
                Assert.That(prog.CurrentOfferFor(0).Count, Is.EqualTo(SharedProgression.ChoicesPerOffer), $"Choice {i}");
                prog.TryPick(0, 0, out UpgradeKind _);
            }
        }

        /// <summary>N325: whether as many come as for two or twice as many, a fight gives the same.</summary>
        [Test]
        public void WhereMoreComeThanForTwo_EachGivesLess_AndAllTogetherTheSame()
        {
            const float Health = 60f;
            int each = _config.MemoryForEnemy(Health, isBoss: false);
            for (int forTwo = 2; forTwo <= 8; forTwo++)
            {
                for (int more = 0; more <= forTwo; more++)
                {
                    float share = Difficulty.ShareOf(forTwo, forTwo + more);
                    int now = _config.MemoryForEnemy(Health, isBoss: false, share: share);
                    Assert.That(now, more == 0 ? Is.EqualTo(each) : (NUnit.Framework.Constraints.IResolveConstraint)Is.LessThan(each));
                    Assert.That(now * (forTwo + more), Is.EqualTo(each * forTwo).Within((forTwo + more) * 0.5f), $"{forTwo} and {more} more");
                }
            }

            Assert.That(Difficulty.ShareOf(0, 3), Is.EqualTo(1f));
            Assert.That(_config.MemoryForEnemy(1f, isBoss: false, share: 0.001f), Is.EqualTo(1), "Never nothing.");
        }

        [Test]
        public void WhoeverSetsOutBeyondTheFirstStage_HasItsLevel_AndNobodyLosesOne()
        {
            var prog = new SharedProgression(_config);
            prog.BeginAtLeast(1);
            Assert.That(prog.Level, Is.EqualTo(1));
            Assert.That(prog.PendingCountFor(0), Is.EqualTo(1));
            prog.AddMemory(prog.MemoryForNextLevel + 4);
            prog.BeginAtLeast(1);
            Assert.That(prog.Level, Is.EqualTo(2));
            Assert.That(prog.Memory, Is.EqualTo(4));
        }

        [Test]
        public void HealthAndEchoSystems_SupportUpgradeExpansion()
        {
            var health = new Health(100f);
            health.Damage(30f);
            health.SetMax(120f, healDelta: 20f);
            Assert.That(health.Max, Is.EqualTo(120f));
            Assert.That(health.Current, Is.EqualTo(90f));

            var echoConfig = ScriptableObject.CreateInstance<EchoConfig>();
            try
            {
                var charges = new EchoCharges(echoConfig);
                int beforeMax = charges.Max;
                int beforeReady = charges.Ready;
                charges.SetExtraMaxCharges(1, grantNew: true);
                Assert.That(charges.Max, Is.EqualTo(beforeMax + 1));
                Assert.That(charges.Ready, Is.EqualTo(beforeReady + 1));

                var recorder = new EchoRecorder(echoConfig);
                recorder.ExtraRecordTime = 0.5f;
                recorder.Tick(0.016f, pressed: true, acting: true, attacking: false, interrupted: false);
                recorder.Tick(echoConfig.RecordTime + 0.1f, pressed: false, acting: true, attacking: false, interrupted: false);
                Assert.That(recorder.Phase, Is.EqualTo(EchoPhase.Recording), "Extended echo length keeps recording past base time.");
            }
            finally
            {
                Object.DestroyImmediate(echoConfig);
            }
        }
    }
}
