using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The archers' volleys and the fight in the gate, as plain rules.</summary>
    public class WarFrontCrossingLogicTests
    {
        const float Step = 1f / 60f;
        WarFrontConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<WarFrontConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        static VolleyLane Lane() => new VolleyLane(241.35f, 2.4f, 4f, 22f, 0.5f);

        bool Tick(VolleyLane lane, float step = Step) => lane.Tick(step, _config.VolleyRest, _config.DrawTime, _config.ArrowSpeed);

        [Test]
        public void Archers_DrawBeforeTheyLoose_AndOneVolleyFliesAtATime()
        {
            VolleyLane lane = Lane();
            float drawn = 0f;
            for (float t = 0f; t < 20f; t += Step)
            {
                bool flew = lane.Flying;
                if (Tick(lane))
                {
                    Assert.That(drawn, Is.GreaterThan(_config.DrawTime - 2f * Step), "The whole wind-up first.");
                    Assert.That(flew, Is.False, "The last arrows are gone.");
                }

                drawn = lane.Drawing;
            }

            Assert.That(lane.Volley, Is.InRange(7, 9));
        }

        [Test]
        public void RestAndDraw_AreLongerThanTheFlight_ForOneAndForTwo()
        {
            float flight = 18f / _config.ArrowSpeed;
            Assert.That(_config.VolleyRest + _config.DrawTime, Is.GreaterThan(flight));
            Assert.That(_config.VolleyRestTogether + _config.DrawTime, Is.GreaterThan(flight));
        }

        [TestCase(1f / 60f)]
        [TestCase(1f / 12f)]
        public void Arrows_PassEveryPlaceInTheirStripOnce_AtAnyFrameRate_AndNothingBesideIt(float step)
        {
            VolleyLane lane = Lane();
            var inside = new Vector3(13f, 0f, 242f);
            var safe = new Vector3(13f, 0f, 244f);
            int passages = 0;
            bool before = false;
            while (lane.Volley < 1 || lane.Flying)
            {
                Tick(lane, step);
                bool passes = lane.Passes(inside, 0.4f);
                passages += passes && !before ? 1 : 0;
                before = passes;
                Assert.That(lane.Passes(safe, 0.4f), Is.False);
            }

            Assert.That(passages, Is.EqualTo(1));
        }

        [Test]
        public void ARollIsLongerThanAnArrowNeedsToPass()
        {
            // The roll lasts 0.42 s; the arrows pass a player 0.8 m wide.
            Assert.That(0.8f / _config.ArrowSpeed, Is.LessThan(0.2f));
        }

        [Test]
        public void TheRanks_HaveTimeForWarningChargeAndFading()
        {
            Assert.That(_config.Warning, Is.GreaterThanOrEqualTo(1f), "Nothing but the soldiers themselves warns of it.");
            Assert.That(_config.Cycle, Is.GreaterThan(_config.Warning + _config.Cross + 0.35f));
        }

        [Test]
        public void TheFight_LocksDrawsAndClashes_ThenBreaksAndLeavesAGap()
        {
            var round = new MeleeRound(_config, 0f);
            Assert.That(round.Solid, Is.True);
            float shut = 0f;
            while (round.Solid && shut < 30f)
            {
                round.Tick(Step, true);
                shut += Step;
            }

            Assert.That(round.Clashes, Is.EqualTo(_config.Clashes));
            Assert.That(shut, Is.EqualTo(_config.Clashes * (_config.LockTime + _config.SwingTime + _config.ClashTime)).Within(0.3f));
            float open = 0f;
            while (!round.Solid && open < 30f)
            {
                round.Tick(Step, true);
                open += Step;
            }

            Assert.That(open, Is.EqualTo(_config.OpenTime + _config.FormTime).Within(0.1f));
            Assert.That(round.Clashes, Is.Zero, "A new round.");
        }

        [Test]
        public void TheGap_DoesNotCloseOnWhoeverStandsInIt()
        {
            var round = new MeleeRound(_config, 0f);
            Assert.That(round.Break(), Is.True);
            Assert.That(round.Break(), Is.False, "Once.");
            for (float t = 0f; t < 10f; t += Step)
            {
                round.Tick(Step, false);
                Assert.That(round.Solid, Is.False);
            }

            round.Tick(Step, true);
            Assert.That(round.Solid, Is.True);
        }

        [Test]
        public void Blows_BreakThemSooner_ButNotWhileTheyAreGone()
        {
            var round = new MeleeRound(_config, 0f);
            for (int i = 1; i < _config.BlowsToBreak; i++)
            {
                Assert.That(round.Strike(), Is.False);
            }

            Assert.That(round.Strike(), Is.True);
            Assert.That(round.Phase, Is.EqualTo(MeleePhase.Broken));
            Assert.That(round.Strike(), Is.False);
        }

        [Test]
        public void TheKnots_OpenOneAfterAnother()
        {
            MeleeRound[] knots = { new MeleeRound(_config, 3f), new MeleeRound(_config, 0f), new MeleeRound(_config, 6f) };
            float someGap = 0f;
            const float time = 60f;
            for (float t = 0f; t < time; t += Step)
            {
                int open = 0;
                foreach (MeleeRound knot in knots)
                {
                    knot.Tick(Step, true);
                    open += knot.Solid ? 0 : 1;
                }

                Assert.That(open, Is.LessThanOrEqualTo(1));
                someGap += open > 0 ? Step : 0f;
            }

            Assert.That(someGap / time, Is.InRange(0.3f, 0.85f), "Neither shut for long nor always open.");
        }
    }
}
