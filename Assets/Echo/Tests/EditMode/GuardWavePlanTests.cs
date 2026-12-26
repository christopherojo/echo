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

        [Test]
        public void TheNextGroup_WaitsUntilTheOtherIsNearlyBeaten_WhenTwoPlay()
        {
            Assert.That(GuardWavePlan.MayJoin(4, together: true), Is.False);
            Assert.That(GuardWavePlan.MayJoin(2, together: true), Is.False);
            Assert.That(GuardWavePlan.MayJoin(1, together: true), Is.True, "one left over, perhaps out of reach, holds nobody up");
            Assert.That(GuardWavePlan.MayJoin(4, together: false), Is.True, "alone nothing changes");
        }

        [Test]
        public void ThoseOfAnotherGroup_TakeUpPlacesInTheFight()
        {
            Assert.That(GuardWavePlan.RoomLeft(2, 2, 0, 4, true), Is.EqualTo(2));
            Assert.That(GuardWavePlan.RoomLeft(2, 2, 1, 4, true), Is.EqualTo(1));
            Assert.That(GuardWavePlan.RoomLeft(2, 2, 3, 4, true), Is.EqualTo(0));
            Assert.That(GuardWavePlan.RoomLeft(2, 2, 3, 4, false), Is.EqualTo(2));
        }

        [Test]
        public void SomebodyJoins_InTheMiddleOfAFight_OnlyThoseWhoHaventBeenHereComeOnTop()
        {
            var order = new System.Collections.Generic.List<int> { 0, 1, 2 };
            GuardWavePlan.GoOnWith(order, 2, new[] { 0, 3, 1, 4, 2, 0 });
            Assert.That(order, Is.EqualTo(new[] { 0, 1, 3, 4, 2, 0 }), "0 and 1 have come; one more 0 of the longer plan still may.");
            GuardWavePlan.GoOnWith(order, 4, new[] { 0, 1, 2 });
            Assert.That(order, Is.EqualTo(new[] { 0, 1, 3, 4, 2 }), "They leave: whoever has come stays, and fewer follow.");
        }
    }
}
