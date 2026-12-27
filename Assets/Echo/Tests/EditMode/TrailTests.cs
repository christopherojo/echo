using System.Collections.Generic;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class TrailTests
    {
        readonly List<Vector3> _way = new List<Vector3>();
        Trail _trail;

        [SetUp]
        public void SetUp() => _trail = new Trail();

        void Walk(params Vector3[] corners)
        {
            for (int i = 1; i < corners.Length; i++)
            {
                for (float t = 0f; t <= 1f; t += 0.02f)
                {
                    _trail.Walk(Vector3.Lerp(corners[i - 1], corners[i], t));
                }
            }
        }

        [Test]
        public void LeadsRoundTheCorner_AsTheFirstOneWent()
        {
            Walk(Vector3.zero, new Vector3(0f, 0f, 20f), new Vector3(20f, 0f, 20f));
            _trail.Ahead(new Vector3(0.5f, 0f, 10f), 14f, _way);
            Assert.That(_way[0].z, Is.GreaterThan(10f));
            Assert.That(_way[0].x, Is.EqualTo(0f).Within(0.01f), "Not straight through what stands in the corner.");
            Assert.That(_way[_way.Count - 1].x, Is.GreaterThan(2f), "And on round it.");
        }

        [Test]
        public void LeavesOutTheWayIntoADeadEndAndBack()
        {
            Walk(Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(-20f, 0f, 10f), new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 30f));
            _trail.Ahead(new Vector3(0f, 0f, 2f), 40f, _way);
            Assert.That(_way, Has.All.Matches<Vector3>(at => at.x > -3f));
            Assert.That(_way[_way.Count - 1].z, Is.GreaterThan(27f));
        }

        [Test]
        public void AWayOverABridge_IsNotCutShortToTheGroundBelow()
        {
            Walk(Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(10f, 6f, 10f), new Vector3(0f, 6f, 8f));
            _trail.Ahead(new Vector3(0f, 0f, 7f), 4f, _way);
            Assert.That(_way[0].y, Is.LessThan(1.5f));
        }

        [Test]
        public void AtItsEnd_OnlyTheEndIsLeft_AndWithoutCrumbsNothing()
        {
            _trail.Ahead(Vector3.zero, 10f, _way);
            Assert.That(_way, Is.Empty);
            Walk(Vector3.zero, new Vector3(0f, 0f, 10f));
            _trail.Ahead(new Vector3(0f, 0f, 14f), 10f, _way);
            Assert.That(_way, Has.Count.EqualTo(1));
        }
    }
}
