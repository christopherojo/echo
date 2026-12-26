using System.Collections.Generic;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class RingWavesTests
    {
        const float Step = 1f / 60f;
        const float Floor = 1f;

        RingWaves _waves;

        [SetUp]
        public void SetUp() => _waves = new RingWaves(speed: 5f, halfWidth: 0.35f, height: 0.4f, reach: 10f, floor: Floor);

        List<int> Run(float seconds, params Vector3[] places)
        {
            var players = new List<BossTarget>();
            for (int i = 0; i < places.Length; i++)
            {
                players.Add(new BossTarget(i, places[i], true));
            }

            var struck = new List<int>();
            for (float t = 0f; t < seconds; t += Step)
            {
                struck.AddRange(_waves.Tick(Step, players));
            }

            return struck;
        }

        [Test]
        public void CatchesEachPlayerOnceAsItPassesThem()
        {
            _waves.Send(Vector2.zero, 1f);
            Assert.That(Run(0.3f, new Vector3(4f, Floor, 0f)), Is.Empty, "Not there yet.");
            Assert.That(Run(1.6f, new Vector3(4f, Floor, 0f), new Vector3(0f, Floor, -6f)), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void PassesUnderFeetHighEnough()
        {
            _waves.Send(Vector2.zero, 1f);
            Assert.That(Run(2f, new Vector3(4f, Floor + 0.45f, 0f)), Is.Empty);
        }

        [Test]
        public void EveryRingCountsForItself_AndIsGoneAtItsEnd()
        {
            var place = new Vector3(3f, Floor, 0f);
            _waves.Send(Vector2.zero, 1f);
            List<int> struck = Run(1f, place);
            _waves.Send(Vector2.zero, 1f);
            Assert.That(_waves.Count, Is.EqualTo(2));
            struck.AddRange(Run(1f, place));
            Assert.That(struck, Is.EqualTo(new[] { 0, 0 }));
            Assert.That(_waves.Count, Is.EqualTo(1));
            Run(1f);
            Assert.That(_waves.Count, Is.Zero);
        }

        [Test]
        public void ItSwellsUpAsItSetsOff_AndRunsOnAtFullHeightToItsEnd()
        {
            _waves = new RingWaves(speed: 5f, halfWidth: 0.35f, height: 0.4f, reach: 10f, floor: Floor, swell: 1.6f, sink: 0f);
            _waves.Send(Vector2.zero, 0.7f);
            float was = _waves.Strength(0);
            Assert.That(was, Is.LessThan(0.3f));
            while (_waves.Radius(0) < 2.2f)
            {
                Run(Step * 0.5f);
                Assert.That(_waves.Strength(0), Is.InRange(was, was + 0.15f), "No jump up out of the floor.");
                was = _waves.Strength(0);
            }

            Run(0.05f);
            Assert.That(_waves.Strength(0), Is.EqualTo(1f).Within(0.001f));
            while (_waves.Count > 0)
            {
                Assert.That(_waves.Strength(0), Is.EqualTo(1f).Within(0.001f));
                Run(Step * 0.5f);
            }
        }
    }
}
