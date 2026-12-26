using System.Collections.Generic;
using System.Linq;
using Echo.Awakening;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests
{
    /// <summary>How the orchard's enemies share two players out and cover each other.</summary>
    public class OrchardPackPlanTests
    {
        const float Dt = 1f / 60f;

        OrchardPackConfig _config;
        OrchardPackPlan _plan;
        readonly List<BossTarget> _two = new List<BossTarget> { new BossTarget(0, new Vector3(-4f, 0f, 0f), true), new BossTarget(1, new Vector3(4f, 0f, 0f), true) };

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<OrchardPackConfig>();
            _plan = new OrchardPackPlan(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static OrchardFoe Blade(int id, float x, float z, bool struck = false) => new OrchardFoe(id, OrchardKind.Blade, new Vector2(x, z), struck);

        [Test]
        public void TheyShareTheTwoOut_AndTheShooterTakesWhoHasFewer()
        {
            // All of them stand nearer to player one.
            var foes = new List<OrchardFoe>
            {
                Blade(1, -4f, 3f), Blade(2, -3f, 3f), new OrchardFoe(3, OrchardKind.Roller, new Vector2(-5f, 3f)), new OrchardFoe(4, OrchardKind.Shooter, new Vector2(-4f, 8f)),
            };
            IReadOnlyList<OrchardOrder> orders = _plan.Tick(Dt, foes, _two);
            int[] close = { 0, 0 };
            foreach (OrchardOrder order in orders.Where(order => order.Foe != 4))
            {
                close[order.Player]++;
            }

            Assert.That(close.Min(), Is.EqualTo(1), "Nobody stands idle.");
            Assert.That(close.Max(), Is.EqualTo(2));
            Assert.That(close[orders.Single(order => order.Foe == 4).Player], Is.EqualTo(1), "The shot goes to the one with fewer at them.");
        }

        [Test]
        public void WhoeverStrikesOne_GetsAnotherAtTheirBack_ButNotAgainAtOnce()
        {
            Vector2 other = new Vector2(4f, 3f);
            _plan.Tick(Dt, new List<OrchardFoe> { Blade(1, -4f, 1.5f), Blade(2, other.x, other.y) }, _two);
            Assert.That(_plan.Coverer, Is.Null);

            bool struck = true;
            float ran = 0f, stayed = 0f;
            for (float t = 0f; t < 8f; t += Dt)
            {
                OrchardOrder order = _plan.Tick(Dt, new List<OrchardFoe> { Blade(1, -4f, 1.5f, struck), Blade(2, other.x, other.y) }, _two).Single(o => o.Foe == 2);
                struck = false;
                if (!order.Covers)
                {
                    break;
                }

                Assert.That(order.Player, Is.EqualTo(0), "At whoever struck.");
                if (order.Place.HasValue)
                {
                    Assert.That(order.Place.Value.y, Is.LessThan(-1f), "Round to the side away from the one that was struck.");
                    other = Vector2.MoveTowards(other, order.Place.Value, 3.5f * _config.CoverHaste * Dt);
                    ran += Dt;
                }
                else
                {
                    stayed += Dt;
                }
            }

            Assert.That(ran, Is.InRange(0.3f, _config.CoverRun + 0.1f), "One hears and sees it come.");
            Assert.That(stayed, Is.EqualTo(_config.CoverStay).Within(0.1f));
            _plan.Tick(Dt, new List<OrchardFoe> { Blade(1, -4f, 1.5f, true), Blade(2, other.x, other.y) }, _two);
            Assert.That(_plan.Coverer, Is.Null, "Not again at once.");
        }

        [Test]
        public void ForOnePlayer_EachFightsForItself()
        {
            var one = new List<BossTarget> { _two[0], new BossTarget(1, Vector3.zero, false) };
            Assert.That(_plan.Tick(Dt, new List<OrchardFoe> { Blade(1, 0f, 0f, true), Blade(2, 1f, 0f) }, one), Is.Empty);
        }
    }
}
