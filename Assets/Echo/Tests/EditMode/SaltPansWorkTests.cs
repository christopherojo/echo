using System.Collections.Generic;
using Echo.Bosses;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The salt pans' engine-free parts: the tide over the field, the bell, the valves and the ropeway.</summary>
    public class SaltPansWorkTests
    {
        const float Step = 0.01f;

        SaltPansConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<SaltPansConfig>();
            _config.TideSpeed = 8f;
            _config.TideEvery = 12f;
            _config.TideEveryTogether = 6f;
            _config.TideQuicken = 0.5f;
            _config.TideHalfWidth = 0.8f;
            _config.TideHeight = 1f;
            _config.TideRise = 4f;
            _config.Tolls = 3;
            _config.TollsTogether = 4;
            _config.TollRest = 5f;
            _config.ValveTimeTogether = 10f;
            _config.ValveRunBack = 0.5f;
            _config.ValveTime = 3f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        FieldTide Tide() => new FieldTide(_config, Rect.MinMaxRect(-40f, 0f, 40f, 60f), 0f);

        /// <summary>Runs one wave over the field and counts how often it caught each player.</summary>
        static Dictionary<int, int> Run(FieldTide tide, params BossTarget[] players)
        {
            var caught = new Dictionary<int, int>();
            bool first = true;
            for (int i = 0; i < 2000 && (first || tide.Count > 0); i++)
            {
                foreach (int id in tide.Tick(Step, players, false, 0, wanted: first))
                {
                    caught[id] = caught.TryGetValue(id, out int before) ? before + 1 : 1;
                }

                first = false;
            }

            Assert.That(tide.Count, Is.Zero, "It has run out.");
            return caught;
        }

        [Test]
        public void Tide_CatchesWhoeverStandsLow_Once_AndPassesUnderTheHighGround()
        {
            Dictionary<int, int> caught = Run(Tide(), new BossTarget(0, new Vector3(3f, 0f, 20f), true), new BossTarget(1, new Vector3(3f, 1.3f, 20f), true),
                new BossTarget(2, new Vector3(-10f, 0f, 45f), false), new BossTarget(3, new Vector3(3f, 0f, 70f), true));
            Assert.That(caught, Is.EquivalentTo(new Dictionary<int, int> { [0] = 1 }), "Not the one up high, the dead one, or the one off the field.");
        }

        [Test]
        public void Tide_ReachesEveryPartOfTheFieldAtSomeTime_WhereItsCrestIs()
        {
            FieldTide tide = Tide();
            var none = new BossTarget[0];
            var place = new Vector3(6f, 0f, 33f);
            bool covered = false;
            tide.Tick(Step, none, false, 0, true);
            while (tide.Count > 0)
            {
                if (tide.Covers(place))
                {
                    covered = true;
                    Assert.That(Mathf.Abs(tide.Crest(0, place.z) - place.x), Is.LessThanOrEqualTo(_config.TideHalfWidth + 0.001f));
                    Assert.That(tide.Covers(place + Vector3.up * 1.2f), Is.False, "Over it.");
                }

                tide.Tick(Step, none, false, 0, false);
            }

            Assert.That(covered, Is.True);
        }

        [Test]
        public void Tide_ComesQuickerForTwo_AndWithEverySeal_AndStopsWhenNoLongerWanted()
        {
            FieldTide tide = Tide();
            Assert.That(tide.Every(false, 0), Is.EqualTo(12f));
            Assert.That(tide.Every(true, 0), Is.EqualTo(6f));
            Assert.That(tide.Every(true, 2), Is.EqualTo(1.5f).Within(0.001f));

            var none = new BossTarget[0];
            tide.Tick(Step, none, true, 0, true);
            for (int i = 0; i < 650; i++)
            {
                tide.Tick(Step, none, true, 0, true);
            }

            Assert.That(tide.Count, Is.EqualTo(2));
            Assert.That(tide.Number(1), Is.EqualTo(tide.Number(0) + 1));
            for (int i = 0; i < 1100; i++)
            {
                tide.Tick(Step, none, true, 3, false);
            }

            Assert.That(tide.Count, Is.Zero);
        }

        [Test]
        public void Bell_CountsOnlyBlowsOnceItHangsStill_AndNeedsOneMoreForTwo()
        {
            var bell = new TollWork(_config);
            Assert.That(bell.Strike(false), Is.True);
            Assert.That(bell.Strike(false), Is.False, "It still swings.");
            bell.Tick(4.9f);
            Assert.That(bell.Strike(false), Is.False);
            bell.Tick(0.2f);
            Assert.That(bell.Strike(false), Is.True);
            bell.Tick(5f);
            Assert.That(bell.IsDone, Is.False);
            Assert.That(bell.Strike(false), Is.True);
            Assert.That(bell.IsDone, Is.True);
            Assert.That(bell.Needed(true), Is.EqualTo(4));
        }

        [Test]
        public void Bell_AfterALostTry_IsRungFromTheFirstToll_UnlessItIsRungOut()
        {
            var bell = new TollWork(_config);
            bell.Strike(true);
            bell.Tick(5f);
            bell.Strike(true);
            bell.BeginAnew();
            Assert.That(bell.Tolls, Is.Zero);
            Assert.That(bell.IsStill, Is.True);
            while (!bell.IsDone)
            {
                bell.Strike(false);
                bell.Tick(20f);
            }

            int tolls = bell.Tolls;
            bell.BeginAnew();
            Assert.That(bell.IsDone, Is.True, "A solved riddle stays solved.");
            Assert.That(bell.Tolls, Is.EqualTo(tolls));
        }

        [Test]
        public void Bell_WithThreeOrFour_TakesATollFromEach_AndNobodyTwiceBefore()
        {
            var bell = new TollWork(_config);
            var all = new[] { 0, 1, 2, 3 };
            bell.TakeTurns(all);
            Assert.That(bell.Strike(true, 2), Is.True);
            bell.Tick(5f);
            bell.TakeTurns(all);
            Assert.That(bell.MayRing(2), Is.False);
            Assert.That(bell.Strike(true, 2), Is.False, "They had theirs.");
            Assert.That(bell.IsStill, Is.True, "Nor does it have to swing out again for that.");
            foreach (int one in new[] { 0, 3, 1 })
            {
                bell.TakeTurns(all);
                Assert.That(bell.IsDone, Is.False);
                Assert.That(bell.Strike(true, one), Is.True);
                bell.Tick(5f);
            }

            Assert.That(bell.IsDone, Is.True, "One for each of four.");
        }

        [Test]
        public void Bell_NeverWaitsForSomebodyWhoIsDown()
        {
            var bell = new TollWork(_config);
            bell.TakeTurns(new[] { 0, 1, 2 });
            bell.Strike(true, 0);
            bell.Tick(5f);
            bell.TakeTurns(new[] { 0, 1, 2 });
            bell.Strike(true, 1);
            bell.Tick(5f);

            // The third goes down: those who are left begin a new round.
            bell.TakeTurns(new[] { 0, 1 });
            Assert.That(bell.MayRing(0) && bell.MayRing(1), Is.True);
            Assert.That(bell.Strike(true, 0), Is.True);
            bell.Tick(5f);
            bell.TakeTurns(new[] { 0 });
            Assert.That(bell.Strike(true, 0), Is.True, "Even the last one alone gets it done.");
            Assert.That(bell.IsDone, Is.True);
        }

        [Test]
        public void Bell_ForTwo_IsRungByWhoeverLikes_AndALostTryEndsTheRound()
        {
            var bell = new TollWork(_config);
            var nobody = new int[0];
            for (int toll = 0; toll < 2; toll++)
            {
                bell.TakeTurns(nobody);
                Assert.That(bell.Strike(true, 1), Is.True, "Again and again, as ever.");
                bell.Tick(5f);
            }

            bell.TakeTurns(new[] { 0, 1, 2 });
            bell.Strike(true, 1);
            Assert.That(bell.MayRing(1), Is.False);
            bell.BeginAnew();
            Assert.That(bell.MayRing(1), Is.True);
        }

        [Test]
        public void Valves_ForTwo_OpenOnlyWhileBothAreHeld_AndRunBackOtherwise()
        {
            var valves = new ValveWork(_config);
            valves.Tick(5f, true, false, true);
            Assert.That(valves.Share(true), Is.Zero);
            valves.Tick(4f, true, true, true);
            valves.Tick(4f, true, false, true);
            Assert.That(valves.Share(true), Is.EqualTo(0.2f).Within(0.001f), "4 s, less half of 4 s.");
            valves.Tick(8f, true, true, true);
            Assert.That(valves.IsDone, Is.True);
        }

        [Test]
        public void Valves_Alone_AreHeldOneAfterTheOther_AndStayWhereTheyWereLeft()
        {
            var valves = new ValveWork(_config);
            valves.Tick(3f, true, false, false);
            Assert.That(valves.Share(0, false), Is.EqualTo(1f));
            Assert.That(valves.Share(false), Is.EqualTo(0.5f).Within(0.001f));
            valves.Tick(30f, false, false, false);
            Assert.That(valves.Share(false), Is.EqualTo(0.5f).Within(0.001f));
            valves.Tick(2f, true, true, false);
            Assert.That(valves.IsDone, Is.False);
            valves.Tick(1.1f, false, true, false);
            Assert.That(valves.IsDone, Is.True);
        }

        [Test]
        public void Ropeway_NeverStops_AndGoesEquallyFastEverywhere()
        {
            var corners = new[] { new Vector3(0f, 5f, 0f), new Vector3(0f, 5f, 30f), new Vector3(4f, 5f, 30f), new Vector3(4f, 5f, 0f) };
            var loop = new RopeLoop(corners, 4, 6f, 1.8f);
            Assert.That(loop.Length, Is.InRange(60f, 68f), "Its corners are cut a little.");
            var last = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                last[i] = loop.At(i);
            }

            float step = loop.Speed * Step;
            for (int tick = 1; tick <= 2900; tick++)
            {
                loop.Tick(Step);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 now = loop.At(i);
                    Assert.That(Vector3.Distance(now, last[i]), Is.EqualTo(step).Within(step * 0.1f), $"Basket {i} at {tick * Step} s");
                    last[i] = now;
                }
            }
        }

        [Test]
        public void Ropeway_OneComesPastTheFirstCorner_EveryTurn()
        {
            var corners = new[] { new Vector3(0f, 5f, 0f), new Vector3(0f, 5f, 30f), new Vector3(4f, 5f, 30f), new Vector3(4f, 5f, 0f) };
            var loop = new RopeLoop(corners, 4, 6f, 1.8f);
            Vector3 first = loop.At(0);
            Assert.That(Vector3.Distance(first, corners[0]), Is.LessThan(1f));
            for (int turn = 1; turn <= 5; turn++)
            {
                loop.Tick(6f);
                Assert.That(Vector3.Distance(loop.At((4 - turn % 4) % 4), first), Is.LessThan(0.01f), $"Turn {turn}");
            }
        }
    }
}
