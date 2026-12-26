using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public sealed class EdgeSenseTests
    {
        [Test]
        public void OnOpenGround_ItGoesWhereItWants()
        {
            Vector2 way = EdgeSense.Keep(new Vector2(3f, 4f), 0.8f, _ => true);

            Assert.That(way, Is.EqualTo(new Vector2(3f, 4f)));
        }

        [Test]
        public void AtAnEdgeStraightAhead_ItStops()
        {
            // Ground only behind the line z = 0.5.
            Vector2 way = EdgeSense.Keep(new Vector2(0f, 5f), 3f, at => at.y < 0.2f);

            Assert.That(way.magnitude, Is.LessThan(0.01f));
        }

        [Test]
        public void AlongAnEdge_ItGoesRound()
        {
            Vector2 way = EdgeSense.Keep(new Vector2(4f, 4f), 1f, at => at.y < 0.5f);

            Assert.That(way.x, Is.GreaterThan(2f), "Goes on along the edge.");
            Assert.That((way.normalized * 1f).y, Is.LessThan(0.5f), "And not over it.");
        }

        [Test]
        public void InTheMiddleOfABlow_ItStopsShortInsteadOfTurning()
        {
            Vector2 way = EdgeSense.Keep(new Vector2(4f, 4f), 1f, at => at.y < 0.5f, committed: true);

            Assert.That(way, Is.EqualTo(Vector2.zero));
        }
    }
}
