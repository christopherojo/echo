using System.Linq;
using Echo.Progression;
using Echo.Training;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Trying upgrades out on the training ground (N396).</summary>
    public class UpgradeSetTests
    {
        ProgressionConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<ProgressionConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void NoneSomeAndAll_AreThreeDifferentThings_ForEveryUpgrade()
        {
            int[] none = UpgradeSets.Picks(UpgradeSet.None, _config, null), some = UpgradeSets.Picks(UpgradeSet.Some, _config, null), all = UpgradeSets.Picks(UpgradeSet.All, _config, null);
            Assert.That(none, Is.All.Zero);
            foreach (UpgradeKind kind in PlayerUpgrades.All)
            {
                int i = (int)kind, most = _config.MostOf(kind);
                Assert.That(all[i], Is.EqualTo(most), kind.ToString());
                Assert.That(some[i], Is.GreaterThan(0), $"{kind}: every one of them is felt.");
                Assert.That(some[i], most > 1 ? Is.LessThan(most) : Is.EqualTo(most), kind.ToString());
            }
        }

        [Test]
        public void ItKnowsWhichSetSomebodyHas_AndNothingForAMixture()
        {
            int[] own = UpgradeSets.Step(UpgradeSets.Picks(UpgradeSet.None, _config, null), UpgradeKind.SwordDamage, 1, _config);
            foreach (UpgradeSet set in new[] { UpgradeSet.None, UpgradeSet.Some, UpgradeSet.All, UpgradeSet.Own })
            {
                Assert.That(UpgradeSets.Of(UpgradeSets.Picks(set, _config, own), _config, own), Is.EqualTo(set));
            }

            Assert.That(UpgradeSets.Of(UpgradeSets.Step(own, UpgradeKind.RunSpeed, 1, _config), _config, own), Is.Null);
        }

        [Test]
        public void OneMoreOrLess_StopsAtEitherEnd_AndLeavesTheOthers()
        {
            int[] none = UpgradeSets.Picks(UpgradeSet.None, _config, null);
            Assert.That(UpgradeSets.Step(none, UpgradeKind.MaxHealth, -1, _config), Is.EqualTo(none));
            int[] most = UpgradeSets.Step(none, UpgradeKind.MaxHealth, 99, _config);
            Assert.That(most[(int)UpgradeKind.MaxHealth], Is.EqualTo(_config.MostOf(UpgradeKind.MaxHealth)));
            Assert.That(most.Sum(), Is.EqualTo(most[(int)UpgradeKind.MaxHealth]));
            Assert.That(none, Is.All.Zero, "What one had is not changed under one's hands.");
        }

        [Test]
        public void TryingOut_IsForOnePlayer_LeavesNothingToChoose_AndEndsWithWhatWasThere()
        {
            var progress = new SharedProgression(_config, seed: 5);
            progress.AddMemory(_config.FirstLevelMemory);
            Assert.That(progress.TryPick(0, 0, out UpgradeKind had), Is.True);
            Assert.That(progress.PendingCountFor(1), Is.EqualTo(1));
            progress.TryOut(0, UpgradeSets.Picks(UpgradeSet.All, _config, null));
            progress.TryOut(1, UpgradeSets.Picks(UpgradeSet.None, _config, null));
            Assert.That(progress.UpgradesFor(0).CountOf(UpgradeKind.SwordDamage), Is.EqualTo(_config.MostOf(UpgradeKind.SwordDamage)));
            Assert.That(progress.PendingCountFor(1), Is.Zero, "No page comes up in between.");

            Assert.That(progress.Remember().Picks[0].Sum(), Is.EqualTo(1), "What is written down is what they really chose.");
            progress.TryOut(0, UpgradeSets.Picks(UpgradeSet.None, _config, null));
            Assert.That(progress.OwnPicks(0).Sum(), Is.EqualTo(1), "Also after the second thing they try.");

            progress.StopTryingOut();
            Assert.That(progress.UpgradesFor(0).TotalPicked, Is.EqualTo(1));
            Assert.That(progress.UpgradesFor(0).CountOf(had), Is.EqualTo(1));
            Assert.That(progress.PendingCountFor(1), Is.EqualTo(1), "Theirs is still to be chosen.");
        }
    }
}
