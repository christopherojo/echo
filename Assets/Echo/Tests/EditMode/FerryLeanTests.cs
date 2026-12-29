using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The ferry's deck and how it leans, without a scene.</summary>
    public class FerryLeanTests
    {
        const float Dt = 1f / 60f;

        FerryWardenConfig _config;
        FerryLean _lean;
        FerryDeck _deck;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<FerryWardenConfig>();
            _lean = new FerryLean(_config.DeckHalf, _config.LeanFollow, _config.LeanDamping, _config.LeanMost);
            _deck = new FerryDeck(_config.DeckHalf, _config.DeckCut, _config.MastRadius);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Run(float seconds, params FerryWeight[] weights)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                _lean.Tick(Dt, weights);
            }
        }

        [Test]
        public void It_goes_down_where_the_weight_is_and_further_the_further_out_that_stands()
        {
            Run(6f, new FerryWeight(new Vector2(7f, 0f), 4f));
            float half = _lean.Angle.x;
            Run(6f, new FerryWeight(new Vector2(14f, 0f), 4f));

            Assert.That(half, Is.EqualTo(2f).Within(0.05f));
            Assert.That(_lean.Angle.x, Is.EqualTo(4f).Within(0.05f));
            Assert.That(_lean.Angle.y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(_lean.Downhill, Is.EqualTo(Vector2.right).Using(new Vector2Comparer()));
        }

        sealed class Vector2Comparer : IEqualityComparer<Vector2>
        {
            public bool Equals(Vector2 a, Vector2 b) => (a - b).magnitude < 0.02f;
            public int GetHashCode(Vector2 a) => 0;
        }

        [Test]
        public void Weights_on_opposite_sides_hold_each_other()
        {
            Run(6f, new FerryWeight(new Vector2(0f, 8f), 2f), new FerryWeight(new Vector2(0f, -8f), 2f));

            Assert.That(_lean.Steepness, Is.LessThan(0.02f));
        }

        [Test]
        public void It_never_leans_further_than_its_limit_whatever_happens_to_it()
        {
            for (int i = 0; i < 600; i++)
            {
                if (i % 40 == 0)
                {
                    _lean.Kick(new Vector2(30f, -20f));
                }

                _lean.Tick(i % 7 == 0 ? 0.3f : Dt, new[] { new FerryWeight(new Vector2(14f, -10f), 9f) });
                Assert.That(_lean.Steepness, Is.LessThanOrEqualTo(_config.LeanMost + 0.001f));
            }
        }

        /// <summary>So that nobody feels seasick: it needs a while, never lurches, and comes to rest.</summary>
        [Test]
        public void It_is_gentle()
        {
            var weights = new[] { new FerryWeight(new Vector2(0f, 9f), 5f) };
            float fastest = 0f, highest = 0f;
            Vector2 before = _lean.Angle;
            for (float t = 0f; t < 4f; t += Dt)
            {
                _lean.Tick(Dt, weights);
                fastest = Mathf.Max(fastest, (_lean.Angle - before).magnitude / Dt);
                highest = Mathf.Max(highest, _lean.Steepness);
                before = _lean.Angle;
            }

            float wanted = 5f * 9f / _config.DeckHalf.y;
            Assert.That(fastest, Is.LessThan(8f), "degrees per second");
            Assert.That(highest, Is.LessThan(wanted * 1.12f), "swings past only a little");
            Assert.That(_lean.Steepness, Is.EqualTo(wanted).Within(0.05f), "and comes to rest");
        }

        [Test]
        public void It_leans_the_same_at_any_frame_rate()
        {
            var slow = new FerryLean(_config.DeckHalf, _config.LeanFollow, _config.LeanDamping, _config.LeanMost);
            var weights = new[] { new FerryWeight(new Vector2(10f, 5f), 4f) };
            for (int i = 0; i < 120; i++)
            {
                _lean.Tick(1f / 120f, weights);
            }

            for (int i = 0; i < 20; i++)
            {
                slow.Tick(1f / 20f, weights);
            }

            Assert.That((slow.Angle - _lean.Angle).magnitude, Is.LessThan(0.06f));
        }

        [Test]
        public void The_rail_goes_all_the_way_round_and_has_a_ramp_at_each_end()
        {
            IReadOnlyList<FerryRail> rails = _deck.Rails;
            for (int i = 0; i < rails.Count; i++)
            {
                Assert.That(Vector2.Distance(rails[i].To, rails[(i + 1) % rails.Count].From), Is.LessThan(0.001f), $"rail {i} meets the next");
                Assert.That(Vector2.Dot(rails[i].Middle, rails[i].Out), Is.GreaterThan(0f), $"rail {i} looks out");
                Assert.That(_deck.ToEdge(rails[i].Middle), Is.EqualTo(0f).Within(0.001f), $"rail {i} stands at the edge");
            }

            FerryRail[] ramps = rails.Where(rail => rail.IsRamp).ToArray();
            Assert.That(ramps.Select(rail => rail.Out.x).OrderBy(x => x), Is.EqualTo(new[] { -1f, 1f }).Within(0.001f));
        }

        [Test]
        public void It_knows_what_is_on_deck_and_brings_back_what_is_not()
        {
            Assert.That(_deck.ToEdge(Vector2.zero), Is.EqualTo(_config.DeckHalf.y).Within(0.001f));
            Assert.That(_deck.ToEdge(new Vector2(13.5f, 10f)), Is.LessThan(0f), "the corners are cut");
            for (int i = 0; i < 36; i++)
            {
                Vector2 far = new Vector2(Mathf.Cos(i * 10f * Mathf.Deg2Rad), Mathf.Sin(i * 10f * Mathf.Deg2Rad)) * 30f;
                Assert.That(_deck.ToEdge(_deck.Keep(far, 1.5f)), Is.GreaterThan(1.49f), $"from {far}");
            }

            Assert.That(_deck.Keep(new Vector2(0.1f, 0f), 1f, 0.9f).magnitude, Is.EqualTo(_config.MastRadius + 0.9f).Within(0.001f), "and not into the mast");
        }
    }
}
