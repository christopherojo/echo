using System.Collections.Generic;
using System.Linq;
using Echo.Combat;
using Echo.Echoes;
using Echo.Progression;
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
            Assert.That(prog.Level, Is.EqualTo(1));
            Assert.That(prog.PendingCountFor(0), Is.EqualTo(0));
            Assert.That(prog.PendingCountFor(1), Is.EqualTo(0));

            int gained = prog.AddMemory(_config.BaseMemoryPerLevel + 15);
            Assert.That(gained, Is.EqualTo(1));
            Assert.That(prog.Level, Is.EqualTo(2));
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
