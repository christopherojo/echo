using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Where the man can crawl out of the hall, and from where one sees him lie there.</summary>
    public class KeeperWayOutTests
    {
        const float From = 14.4f;
        readonly List<GameObject> _made = new List<GameObject>();
        Transform _hall;

        [SetUp]
        public void SetUp()
        {
            // Far from whatever else is open.
            _hall = new GameObject("Hall").transform;
            _hall.position = new Vector3(4000f, 1f, 4000f);
            _made.Add(_hall.gameObject);
            Block(new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject one in _made)
            {
                Object.DestroyImmediate(one);
            }

            _made.Clear();
        }

        GameObject Block(Vector3 at, Vector3 size)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.position = _hall.position + at;
            block.transform.localScale = size;
            _made.Add(block);
            Physics.SyncTransforms();
            return block;
        }

        static Vector3 Way(float heading) => Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
        List<KeeperWay> Survey() => KeeperWayOut.Survey(_hall, From, KeeperMoves.Crawls, new KeeperLampLight[0]);

        [Test]
        public void HeNeverGoesThroughAPillar_NorLiesBesideOne()
        {
            Vector3 pillar = Way(30f) * 20f;
            Block(pillar + Vector3.up * 2f, new Vector3(1.4f, 4f, 1.4f));
            List<KeeperWay> ways = Survey();
            Assert.That(ways, Is.Not.Empty);
            foreach (KeeperWay way in ways)
            {
                Assert.That((Way(way.Heading) * (From + KeeperMoves.Crawls) - pillar).magnitude, Is.GreaterThan(2f), $"{way.Heading}");
            }
        }

        [Test]
        public void SomethingStandsOnEveryWayButOne_AndHeTakesThatOne()
        {
            for (float heading = -110f; heading <= 110f; heading += 10f)
            {
                if (heading != 40f)
                {
                    Block(Way(heading) * 18f + Vector3.up * 1.5f, new Vector3(1.2f, 3f, 1.2f));
                }
            }

            Assert.That(Survey().Select(way => way.Heading), Is.EqualTo(new[] { 40f }));
        }

        [Test]
        public void TheCameraLooksFromWhereNothingStandsBeforeHim()
        {
            // A wall right beside him, on the side the camera would like best.
            Vector3 lies = _hall.position + Way(0f) * 20f, way = Way(90f);
            Assert.That(KeeperWayOut.View(_hall, lies, way, out Vector3 free), Is.True);
            Block(free - _hall.position + (lies - free) * 0.5f, new Vector3(6f, 3f, 0.3f));
            Assert.That(KeeperWayOut.View(_hall, lies, way, out Vector3 other), Is.True);
            Assert.That((other - free).magnitude, Is.GreaterThan(1f));
            Assert.That(Physics.Linecast(other, lies + Vector3.up * 0.4f), Is.False);
        }

        [Test]
        public void HeCrawlsOverALowStone_AndTheGroundIsKnownForAllOfHisWay()
        {
            Block(Way(0f) * 17f + Vector3.up * 0.2f, new Vector3(1.5f, 0.4f, 1f));
            foreach (KeeperWay way in Survey())
            {
                Assert.That(way.Ground.Length, Is.GreaterThan((From + KeeperMoves.Crawls) * 10f));
                Assert.That(way.Views.Length, Is.GreaterThan(KeeperMoves.Crawls));
                Assert.That(way.Ground.Max(), Is.EqualTo(way.Heading == 0f ? 0.4f : 0f).Within(0.02f), $"{way.Heading}");
            }
        }
    }
}
