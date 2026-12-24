using System.Linq;
using Echo.Enemies;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class GuardWavePlanTests
    {
        [Test]
        public void Solo_KeepsExactOriginalGuardsAndOrder()
        {
            string[] kinds = { "Ramkin", "Wayguard", "Rimebell", "Ramkin", "Wayguard", "Rimebell" };
            int[] order = GuardWavePlan.OrderForMix(kinds, soloCount: 3, authoredExtras: 3, together: false);

            Assert.That(order, Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(GuardWavePlan.ActiveCap(3, order.Length, together: false), Is.EqualTo(3));
        }

        [Test]
        public void LargeTwoPlayerGroup_CapsSimultaneousActiveAndTrimsBloatedExtras()
        {
            // Mimics Highmarch Yard: 6 solo + 7 extras = 13 authored.
            string[] kinds =
            {
                "Ramkin", "Ramkin", "Wayguard", "Wayguard", "Rimebell", "Rimebell",
                "Ramkin", "Ramkin", "Ramkin", "Wayguard", "Wayguard", "Wayguard", "Rimebell",
            };

            int[] order = GuardWavePlan.OrderForMix(kinds, soloCount: 6, authoredExtras: 7, together: true);
            int cap = GuardWavePlan.ActiveCap(6, order.Length, together: true);

            Assert.That(order.Length, Is.EqualTo(10), "Caps 2P extras to 4 (6 + 4 = 10 instead of 13).");
            Assert.That(cap, Is.EqualTo(5), "Never puts more than 5 guards on the field at once.");

            string[] openingKinds = order.Take(cap).Select(i => kinds[i]).ToArray();
            Assert.That(openingKinds.Distinct().Count(), Is.EqualTo(3), "Opening wave includes all three archetypes.");
        }

        [Test]
        public void GreenwoodYard_OpeningWaveIncludesTollbellForMixedPressure()
        {
            // Greenwood Yard: 1 solo Leafwing + 4 extras (2 Leafwing, 2 Tollbell).
            string[] kinds = { "Leafwing", "Leafwing", "Leafwing", "Tollbell", "Tollbell" };

            int[] order = GuardWavePlan.OrderForMix(kinds, soloCount: 1, authoredExtras: 4, together: true);
            int cap = GuardWavePlan.ActiveCap(1, order.Length, together: true);

            Assert.That(cap, Is.EqualTo(4));
            string[] openingKinds = order.Take(cap).Select(i => kinds[i]).ToArray();
            Assert.That(openingKinds, Does.Contain("Tollbell"), "Opening wave interleaves Tollbell instead of 3 Leafwings first.");
            Assert.That(openingKinds, Does.Contain("Leafwing"));
        }

        [Test]
        public void Reinforcements_ArriveInCleanWavesOnceTwoFall()
        {
            Assert.That(GuardWavePlan.ReinforcementsToSpawn(aliveCount: 4, remainingReserve: 3, activeCap: 4), Is.EqualTo(0));
            Assert.That(GuardWavePlan.ReinforcementsToSpawn(aliveCount: 3, remainingReserve: 3, activeCap: 4), Is.EqualTo(0), "Wait for two to fall before calling wave.");
            Assert.That(GuardWavePlan.ReinforcementsToSpawn(aliveCount: 2, remainingReserve: 3, activeCap: 4), Is.EqualTo(2));
            Assert.That(GuardWavePlan.ReinforcementsToSpawn(aliveCount: 0, remainingReserve: 1, activeCap: 4), Is.EqualTo(1));
            Assert.That(GuardWavePlan.ReinforcementsToSpawn(aliveCount: 0, remainingReserve: 0, activeCap: 4), Is.EqualTo(0));
        }
    }
}
