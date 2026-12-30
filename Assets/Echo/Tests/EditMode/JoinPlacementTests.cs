using System.Collections.Generic;
using System.Linq;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Where the second, third and fourth player appear.</summary>
    public class JoinPlacementTests
    {
        const float Offset = 2f, Body = 0.8f;
        static readonly Vector3 First = new Vector3(3f, 0f, 5f), Spawn = new Vector3(3f, 0f, 0f);

        /// <summary>All of them come one after the other, each beside the first, on a way so far to both sides of the middle.</summary>
        static List<Vector3> Four(float half)
        {
            var there = new List<Vector3> { First };
            for (int i = 1; i < 4; i++)
            {
                there.Add(JoinPlacement.Choose(First, Vector3.right, Offset, Spawn, at => Mathf.Abs(at.x - First.x) < half && there.All(one => (one - at).magnitude > Body)));
            }

            return there;
        }

        [Test]
        public void WithRoom_TheyStandToTheRightTheLeftAndBehind()
        {
            Assert.That(Four(10f).Skip(1), Is.EqualTo(new[] { First + Vector3.right * 2f, First + Vector3.left * 2f, First + Vector3.back * 2f }));
        }

        [TestCase(1.8f)]
        [TestCase(1f)]
        public void OnANarrowWay_NoTwoStandOnOneSpot(float half)
        {
            List<Vector3> there = Four(half);
            for (int i = 0; i < 4; i++)
            {
                for (int k = 0; k < i; k++)
                {
                    Assert.That((there[i] - there[k]).magnitude, Is.GreaterThan(Body), $"Players {k + 1} and {i + 1}");
                }
            }
        }

        [Test]
        public void WhereNothingIsFree_ItIsTheSpawnPoint_AndElseTheFirst()
        {
            Assert.That(JoinPlacement.Choose(First, Vector3.right, Offset, Spawn, at => at == Spawn), Is.EqualTo(Spawn));
            Assert.That(JoinPlacement.Choose(First, Vector3.right, Offset, Spawn, _ => false), Is.EqualTo(First));
        }
    }
}
