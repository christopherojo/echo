using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Two crabs against two players. Crabs that are sent somewhere walk there; the others stand where they are.</summary>
    public class CrabPackPlanTests
    {
        const float Step = 1f / 60f, Walk = 3.7f;

        CrabPackConfig _config;
        CrabPackPlan _plan;
        Vector2[] _at;
        float[] _down;
        List<PackOrder> _orders;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CrabPackConfig>();
            _plan = new CrabPackPlan(_config);
            _at = new[] { new Vector2(-3f, 3f), new Vector2(3f, 3f) };
            _down = new float[2];
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static List<BossTarget> Two() => new List<BossTarget> { new BossTarget(0, new Vector3(-3f, 0f, 0f), true), new BossTarget(1, new Vector3(3f, 0f, 0f), true) };

        void Tick(List<BossTarget> players)
        {
            var crabs = new List<PackCrab>();
            for (int i = 0; i < 2; i++)
            {
                _down[i] = Mathf.Max(0f, _down[i] - Step);
                crabs.Add(new PackCrab(i, _at[i], _down[i] > 0f, _down[i], _down[i] <= 0f));
            }

            _orders = _plan.Tick(Step, crabs, players).ToList();
            foreach (PackOrder order in _orders.Where(order => order.Place.HasValue))
            {
                _at[order.Crab] = Vector2.MoveTowards(_at[order.Crab], order.Place.Value, Walk * order.Haste * Step);
            }
        }

        [Test]
        public void AgainstOnePlayerTheyDoNothingTogether()
        {
            _down[0] = 2.8f;
            var one = new List<BossTarget> { new BossTarget(0, Vector3.zero, true), new BossTarget(1, Vector3.right, false) };
            for (float t = 0f; t < 10f; t += Step)
            {
                Tick(one);
                Assert.That(_orders, Is.Empty);
                Assert.That(_plan.Raised, Is.Null);
            }
        }

        [Test]
        public void FirstEachHasItsOwnPlayer_ThenBothGoForOne_ThenForTheOther()
        {
            Tick(Two());
            Assert.That(_orders.Select(order => order.Player), Is.EqualTo(new[] { 0, 1 }));
            var victims = new List<int>();
            bool was = false;
            for (float t = 0f; t < 16f; t += Step)
            {
                Tick(Two());
                if (_plan.Pincer && !was)
                {
                    victims.Add(_plan.Victim);
                }

                was = _plan.Pincer;
                Assert.That(_orders.Select(order => order.Player).Distinct().Count(), Is.EqualTo(_plan.Pincer ? 1 : 2));
            }

            Assert.That(victims, Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void InAPincer_OneGoesRoundToTheBack_NeverThroughThem_AndStrikesOnlyFromThere()
        {
            List<BossTarget> players = Two();
            for (float t = 0f; t < 6f && !_plan.Pincer; t += Step)
            {
                Tick(players);
            }

            var victim = new Vector2(-3f, 0f);
            float took = 0f;
            while (_orders.Any(order => !order.Paired))
            {
                Tick(players);
                took += Step;
                Assert.That(took, Is.LessThan(_config.FlankMost), "It gets there before it gives up.");
                Assert.That((_at[1] - victim).magnitude, Is.GreaterThan(1.5f), "Round, not through.");
            }

            Assert.That(Vector2.Angle(_at[1] - victim, victim - _at[0]), Is.LessThan(_config.FlankWithin + 5f));
        }

        [Test]
        public void OneOnItsBackIsHeavedUpByTheOther_OnceInAWhile()
        {
            const float tipped = 2.8f;
            _down[0] = tipped;
            float raised = -1f;
            int calls = 0;
            for (float t = 0f; t < tipped && raised < 0f; t += Step)
            {
                Tick(Two());
                calls += _plan.Calls.HasValue ? 1 : 0;
                raised = _plan.Raised == 0 ? t : raised;
            }

            Assert.That(calls, Is.EqualTo(1));
            Assert.That(raised, Is.InRange(0.8f, 1.9f), "Time to hit it, and to stop the other.");

            _down[0] = tipped;
            for (float t = 0f; t < tipped; t += Step)
            {
                Tick(Two());
                Assert.That(_plan.Raised, Is.Null, "Not twice running.");
            }
        }

        [Test]
        public void WhoeverStopsTheHelperStopsTheHelp()
        {
            _down[0] = 2.8f;
            for (float t = 0f; t < 2.8f; t += Step)
            {
                if (_plan.Calls.HasValue)
                {
                    _down[1] = 2.8f;
                }

                Tick(Two());
                Assert.That(_plan.Raised, Is.Null);
            }
        }
    }
}
