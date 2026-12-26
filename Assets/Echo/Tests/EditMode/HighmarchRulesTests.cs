using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What moves and falls on Highmarch and in the ram's court, without a scene.</summary>
    public class HighmarchRulesTests
    {
        const float Step = 1f / 60f;

        [Test]
        public void TheGreatGate_IsHauledHeaveByHeave_AndNeverSlipsBack()
        {
            var pull = new GatePull(0.8f, 5, 1.05f, 0.68f);
            Assert.That(pull.Time, Is.GreaterThan(4.5f), "It is heavy.");
            Assert.That(pull.Share(0.7f), Is.Zero, "The chains come taut first.");
            float last = 0f;
            int stops = 0;
            bool moved = false;
            for (float t = 0f; t < pull.Time; t += Step)
            {
                float share = pull.Share(t);
                Assert.That(share, Is.GreaterThanOrEqualTo(last - 1e-4f));
                stops += moved && !pull.Moves(t) ? 1 : 0;
                moved = pull.Moves(t);
                last = share;
            }

            Assert.That(last, Is.EqualTo(1f).Within(0.02f));
            Assert.That(stops, Is.EqualTo(4), "It rests between two pulls.");
            Assert.That(pull.Share(0.8f + 1f), Is.LessThan(0.1f), "The first one only breaks it loose.");
        }

        [Test]
        public void OverTheEdge_IsFarBelowOrCaughtOutside_AndNotAWalkDownTheRoad()
        {
            var fall = new EdgeFall(1.7f, 7f);
            var stand = new Vector3(0f, 20f, 0f);
            Assert.That(fall.Tick(stand, true, 3f, Step), Is.False);
            Assert.That(fall.Tick(new Vector3(0f, 20f, 2.6f), true, 0.4f, Step), Is.False);
            Assert.That(fall.Stand, Is.EqualTo(stand), "At the very edge is no place to be set down.");
            Assert.That(fall.Tick(new Vector3(0f, 14f, 5f), false, -2f, Step), Is.False);
            Assert.That(fall.Tick(new Vector3(0f, 12.9f, 5f), false, -2f, Step), Is.True);

            // Caught on a ledge.
            fall = new EdgeFall(1.7f, 7f);
            fall.Tick(stand, true, 3f, Step);
            bool fell = false;
            float t = 0f;
            for (; t < 5f && !fell; t += Step)
            {
                fell = fall.Tick(new Vector3(0f, 17f, 4f), true, -1f, Step);
            }

            Assert.That(fell, Is.True);
            Assert.That(t, Is.InRange(0.8f, 1.6f));

            // Down a narrow way, never far from its edges.
            fall = new EdgeFall(1.7f, 7f);
            fall.Tick(stand, true, 3f, Step);
            for (float down = 0f; down < 15f; down += 0.05f)
            {
                Assert.That(fall.Tick(new Vector3(0f, 20f - down, down * 2f), true, 0.8f, Step), Is.False);
            }
        }

        [Test]
        public void Rocks_LandWhenTheirTimeIsUp_AndTellAWallFromAStone()
        {
            var fall = new RockFall();
            fall.Drop(new Vector2(1f, 2f), 1.3f, 1f, 0f, -1, 0f);
            fall.Drop(new Vector2(6f, 2f), 2.4f, 1f, 0.5f, 1, 20f);
            Assert.That(fall.Replaces(1), Is.True);
            Assert.That(fall.Replaces(0), Is.False);
            Assert.That(fall.IsFree(new Vector2(1.5f, 2f), 2f), Is.False);
            Assert.That(fall.IsFree(new Vector2(12f, 12f), 2f), Is.True);
            var landed = new List<RockFall.Rock>();
            float first = -1f;
            for (float t = 0f; t < 3f; t += Step)
            {
                landed.AddRange(fall.Tick(Step));
                first = first < 0f && landed.Count == 1 ? t : first;
            }

            Assert.That(landed.Count, Is.EqualTo(2));
            Assert.That(first, Is.EqualTo(1f).Within(0.05f));
            Assert.That(landed.Select(rock => rock.IsBoulder), Is.EqualTo(new[] { false, true }));
            Assert.That(fall.Falling.Count(), Is.Zero);
        }
    }
}
