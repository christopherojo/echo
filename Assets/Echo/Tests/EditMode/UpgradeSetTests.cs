using System.Linq;
using Echo.Progression;
using Echo.Training;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Trying upgrades out on the training ground (N396, N404).</summary>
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
            int[] none = UpgradeSets.Picks(UpgradeSet.None, _config), some = UpgradeSets.Picks(UpgradeSet.Some, _config), all = UpgradeSets.Picks(UpgradeSet.All, _config);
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
        public void Custom_IsStillTheirs_AfterALookAtAll()
        {
            var choice = new UpgradeChoice(_config, null);
            Assert.That(choice.Set, Is.EqualTo(UpgradeSet.None));
            Assert.That(choice.Step(UpgradeKind.MaxHealth, 1, around: false), Is.True);
            Assert.That(choice.Step(UpgradeKind.MaxHealth, 1, around: false), Is.True);
            Assert.That(choice.Set, Is.EqualTo(UpgradeSet.Custom));
            int[] mixture = choice.Picks;
            Assert.That(mixture[(int)UpgradeKind.MaxHealth], Is.EqualTo(2));
            Assert.That(mixture.Sum(), Is.EqualTo(2), "And nothing else.");

            foreach (UpgradeSet set in new[] { UpgradeSet.None, UpgradeSet.Some, UpgradeSet.All })
            {
                choice.Take(set);
                Assert.That(choice.Picks, Is.EqualTo(UpgradeSets.Picks(set, _config)));
                choice.Take(UpgradeSet.Custom);
                Assert.That(choice.Picks, Is.EqualTo(mixture), $"{set} leaves it as it was.");
            }

            choice.Take(UpgradeSet.All);
            Assert.That(choice.Step(UpgradeKind.MaxHealth, -1, around: false), Is.True);
            Assert.That(choice.Set, Is.EqualTo(UpgradeSet.Custom));
            Assert.That(choice.Picks.Sum(), Is.EqualTo(1), "One less of theirs, not of all.");
        }

        [Test]
        public void Custom_BeginsWithWhatTheyCameWith_ButNeverWithEverything()
        {
            int[] own = UpgradeSets.Picks(UpgradeSet.None, _config);
            own[(int)UpgradeKind.RunSpeed] = 1;
            var choice = new UpgradeChoice(_config, own);
            Assert.That(choice.Set, Is.EqualTo(UpgradeSet.Custom));
            Assert.That(choice.Picks, Is.EqualTo(own));
            choice.Step(UpgradeKind.RunSpeed, 1, around: false);
            Assert.That(own[(int)UpgradeKind.RunSpeed], Is.EqualTo(1), "What they had is not changed under their hands.");

            choice = new UpgradeChoice(_config, UpgradeSets.Picks(UpgradeSet.All, _config));
            Assert.That(choice.Set, Is.EqualTo(UpgradeSet.All));
            choice.Take(UpgradeSet.Custom);
            Assert.That(choice.Picks, Is.All.Zero);
        }

        [Test]
        public void OneMoreOrLess_StopsAtEitherEnd_AndAPressGoesAround()
        {
            var choice = new UpgradeChoice(_config, null);
            choice.Take(UpgradeSet.Custom);
            Assert.That(choice.Step(UpgradeKind.SwordDamage, -1, around: false), Is.False);
            int most = _config.MostOf(UpgradeKind.SwordDamage);
            for (int i = 0; i < most; i++)
            {
                Assert.That(choice.Step(UpgradeKind.SwordDamage, 1, around: false), Is.True);
            }

            Assert.That(choice.Step(UpgradeKind.SwordDamage, 1, around: false), Is.False);
            Assert.That(choice.Picks[(int)UpgradeKind.SwordDamage], Is.EqualTo(most));
            Assert.That(choice.Step(UpgradeKind.SwordDamage, 1, around: true), Is.True);
            Assert.That(choice.Picks, Is.All.Zero);
        }

        [Test]
        public void TryingOut_IsForOnePlayer_LeavesNothingToChoose_AndEndsWithWhatWasThere()
        {
            var progress = new SharedProgression(_config, seed: 5);
            progress.AddMemory(_config.FirstLevelMemory);
            Assert.That(progress.TryPick(0, 0, out UpgradeKind had), Is.True);
            Assert.That(progress.PendingCountFor(1), Is.EqualTo(1));
            progress.TryOut(0, UpgradeSets.Picks(UpgradeSet.All, _config));
            progress.TryOut(1, UpgradeSets.Picks(UpgradeSet.None, _config));
            Assert.That(progress.UpgradesFor(0).CountOf(UpgradeKind.SwordDamage), Is.EqualTo(_config.MostOf(UpgradeKind.SwordDamage)));
            Assert.That(progress.PendingCountFor(1), Is.Zero, "No page comes up in between.");

            Assert.That(progress.Remember().Picks[0].Sum(), Is.EqualTo(1), "What is written down is what they really chose.");
            progress.TryOut(0, UpgradeSets.Picks(UpgradeSet.None, _config));
            Assert.That(progress.OwnPicks(0).Sum(), Is.EqualTo(1), "Also after the second thing they try.");

            progress.StopTryingOut();
            Assert.That(progress.UpgradesFor(0).TotalPicked, Is.EqualTo(1));
            Assert.That(progress.UpgradesFor(0).CountOf(had), Is.EqualTo(1));
            Assert.That(progress.PendingCountFor(1), Is.EqualTo(1), "Theirs is still to be chosen.");
        }
    }
}
