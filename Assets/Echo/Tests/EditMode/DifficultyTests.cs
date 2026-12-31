using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Enemies;
using Echo.Menus;
using Echo.Session;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>How many a fight is meant for at each level, and what that does to bosses and to the reserves.</summary>
    public class DifficultyTests
    {
        DifficultyLevel _before;
        bool _dry;

        [SetUp]
        public void Remember()
        {
            _before = Difficulty.Level;
            _dry = Difficulty.DryWells;
            Difficulty.Level = DifficultyLevel.AsMany;
            Difficulty.DryWells = false;
            TestingCheats.Reset();
        }

        [TearDown]
        public void PutBack()
        {
            Difficulty.Level = _before;
            Difficulty.DryWells = _dry;
            TestingCheats.Reset();
        }

        [TestCase(DifficultyLevel.AsMany, 1, 1, false, 0)]
        [TestCase(DifficultyLevel.AsMany, 2, 2, true, 0)]
        [TestCase(DifficultyLevel.ForTwo, 1, 2, true, 0)]
        [TestCase(DifficultyLevel.ForTwo, 2, 2, true, 0)]
        [TestCase(DifficultyLevel.ForThree, 1, 3, true, 1)]
        [TestCase(DifficultyLevel.ForThree, 2, 3, true, 1)]
        [TestCase(DifficultyLevel.ForFour, 1, 4, true, 2)]
        [TestCase(DifficultyLevel.ForFour, 2, 4, true, 2)]
        [TestCase(DifficultyLevel.Evil, 1, 5, true, 2)]
        [TestCase(DifficultyLevel.Evil, 2, 5, true, 2)]
        [TestCase(DifficultyLevel.Impossible, 1, 6, true, 2)]
        [TestCase(DifficultyLevel.Impossible, 2, 6, true, 2)]
        public void EachLevel_IsMeantForSoMany(DifficultyLevel level, int players, int fighters, bool together, int beyond)
        {
            Difficulty.Level = level;

            Assert.That(Difficulty.Fighters(players), Is.EqualTo(fighters));
            Assert.That(Difficulty.Together(players), Is.EqualTo(together));
            Assert.That(Difficulty.BeyondTwo(players), Is.EqualTo(beyond));
        }

        [TestCase(DifficultyLevel.AsMany, 0)]
        [TestCase(DifficultyLevel.ForTwo, 0)]
        [TestCase(DifficultyLevel.ForThree, 3)]
        [TestCase(DifficultyLevel.ForFour, 5)]
        [TestCase(DifficultyLevel.Evil, 5)]
        [TestCase(DifficultyLevel.Impossible, 5)]
        public void More_IsHalfAsManyAgainForEachBeyondTwo(DifficultyLevel level, int more)
        {
            Difficulty.Level = level;

            Assert.That(Difficulty.More(5, 1), Is.EqualTo(more));
            Assert.That(Difficulty.More(0, 1), Is.EqualTo(0));
        }

        [TestCase(DifficultyLevel.AsMany, 1, 400f)]
        [TestCase(DifficultyLevel.AsMany, 2, 1000f)]
        [TestCase(DifficultyLevel.ForTwo, 1, 1000f)]
        [TestCase(DifficultyLevel.ForThree, 1, 1250f)]
        [TestCase(DifficultyLevel.ForFour, 1, 1500f)]
        [TestCase(DifficultyLevel.Evil, 1, 1500f)]
        [TestCase(DifficultyLevel.Impossible, 2, 1500f)]
        public void BossHealth_GrowsByAQuarterForEachBeyondTwo(DifficultyLevel level, int players, float health)
        {
            Difficulty.Level = level;

            Assert.That(BossNumbers.Health(400f, 600f, players), Is.EqualTo(health).Within(0.01f));
        }

        [Test]
        public void UsualLevel_ChangesNothing()
        {
            Assert.That(BossNumbers.Taken(40f), Is.EqualTo(40f));
            Assert.That(BossNumbers.Dealt(40f), Is.EqualTo(40f));
            Assert.That(BossNumbers.Rest(2f), Is.EqualTo(2f));
            Assert.That(BossNumbers.Clock(0.02f), Is.EqualTo(0.02f));
            Assert.That(BossNumbers.RealTime(0.5f), Is.EqualTo(0.5f));
        }

        [Test]
        public void Impossible_HitsHarder_TakesLess_RestsLess_AndIsQuicker()
        {
            Difficulty.Level = DifficultyLevel.Impossible;

            Assert.That(BossNumbers.Taken(40f), Is.EqualTo(30f).Within(0.001f));
            Assert.That(BossNumbers.Dealt(40f), Is.EqualTo(60f).Within(0.001f));
            Assert.That(BossNumbers.Rest(2f), Is.EqualTo(1f).Within(0.001f));
            Assert.That(BossNumbers.Clock(1f), Is.EqualTo(1.15f).Within(0.001f));
        }

        [Test]
        public void Wells_HealBeforeBosses_ExceptWithImpossible_OrIfThePlayersWantNone()
        {
            foreach (DifficultyLevel level in Difficulty.Order)
            {
                Difficulty.Level = level;
                Assert.That(Difficulty.WellsHeal, Is.EqualTo(level != DifficultyLevel.Impossible), $"{level}");
            }

            Difficulty.Level = DifficultyLevel.AsMany;
            Difficulty.DryWells = true;
            Assert.That(Difficulty.WellsHeal, Is.False);
        }

        [Test]
        public void EachLevel_HitsAtLeastAsHard_AndStringsMoreAttacksTogether()
        {
            BossChainConfig chains = BossChainLink.Load();
            float hits = 0f, row = 0f;
            foreach (DifficultyLevel level in Difficulty.Order)
            {
                Difficulty.Level = level;
                float[] chances = chains.ChancesNow;
                float mean = chances.Select((chance, i) => chance * (i + 1)).Sum() / chances.Sum();
                Assert.That(chances.Length, Is.EqualTo(BossChain.Longest));
                Assert.That(mean, Is.GreaterThan(row), $"{level}");
                Assert.That(BossNumbers.Dealt(20f), Is.GreaterThanOrEqualTo(hits), $"{level}");
                (hits, row) = (BossNumbers.Dealt(20f), mean);
            }

            Assert.That(hits, Is.EqualTo(30f).Within(0.001f), "Impossible is clearly harder.");
        }

        [Test]
        public void Cheats_ChangeWhatABossTakesAndGives()
        {
            TestingCheats.BossResistance = 2f;
            TestingCheats.BossDamage = 0.5f;

            Assert.That(BossNumbers.Taken(40f), Is.EqualTo(20f).Within(0.001f));
            Assert.That(BossNumbers.Dealt(40f), Is.EqualTo(20f).Within(0.001f));
        }

        [TestCase(0.26f, 0.26f)]
        [TestCase(0.45f, 0.45f)]
        [TestCase(0.48f, 0.45f)]
        [TestCase(0.9f, 0.7826f)]
        public void Quicker_NeverMakesAWarningTooShort(float usual, float real)
        {
            Difficulty.Level = DifficultyLevel.Impossible;

            Assert.That(BossNumbers.RealTime(usual, usual), Is.EqualTo(real).Within(0.001f));
            Assert.That(BossNumbers.Clock(real, usual), Is.EqualTo(usual).Within(0.001f), "The clock and the parry sign agree.");
        }

        [Test]
        public void Reserve_StaysAsItIs_UpToTwo()
        {
            Difficulty.Level = DifficultyLevel.ForTwo;
            var order = new List<int> { 0, 2, 1 };
            GuardReserve.Add(order, 5, 1);

            Assert.That(order, Is.EqualTo(new[] { 0, 2, 1 }));
        }

        [Test]
        public void Reserve_TakesFirstThoseLeftOut_ThenTheSameAgain()
        {
            Difficulty.Level = DifficultyLevel.Impossible;
            var order = new List<int> { 0, 2, 1, 3 };
            GuardReserve.Add(order, 6, 1);

            Assert.That(order, Is.EqualTo(new[] { 0, 2, 1, 3, 4, 5, 0, 2 }), "Four on top of four.");
            Assert.That(order.Take(4).Distinct().Count(), Is.EqualTo(4), "Those who stand there first each have a place of their own.");
        }

        [Test]
        public void Reserve_OfAnEmptyPost_IsEmpty()
        {
            Difficulty.Level = DifficultyLevel.Impossible;
            var order = new List<int>();
            GuardReserve.Add(order, 0, 1);

            Assert.That(order, Is.Empty);
        }

        [Test]
        public void Herd_HasOneMoreAtMost()
        {
            Assert.That(BossHerd.OneMore(2), Is.EqualTo(0));
            Difficulty.Level = DifficultyLevel.Evil;
            Assert.That(BossHerd.OneMore(1), Is.EqualTo(1));
            Difficulty.Level = DifficultyLevel.Impossible;
            Assert.That(BossHerd.OneMore(1), Is.EqualTo(1));
        }
    }
}
