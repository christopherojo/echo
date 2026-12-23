using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class GaleRoadTests
    {
        const float Step = 1f / 60f;

        GaleConfig _config;
        GaleRoad _road;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GaleConfig>();
            _road = new GaleRoad(_config, new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 2f, 20f), new Vector3(20f, 4f, 20f) });
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Run(float time, bool company = false)
        {
            for (float t = 0f; t < time; t += Step)
            {
                _road.Tick(Step, company);
            }
        }

        [Test]
        public void TheRoad_IsFollowedRoundItsBend()
        {
            Assert.That(_road.Length, Is.EqualTo(40f).Within(0.001f));
            Assert.That(_road.At(30f, out Vector3 way), Is.EqualTo(new Vector3(10f, 3f, 20f)));
            Assert.That(way, Is.EqualTo(Vector3.right));
            Assert.That(_road.Nearest(new Vector3(6f, 0f, 22f), out float aside, out way), Is.EqualTo(26f).Within(0.001f));
            Assert.That(aside, Is.EqualTo(2f).Within(0.001f));
        }

        [Test]
        public void TheWagon_RollsOnlyInCompany_AndStopsAtTheTop()
        {
            float from = _road.Wagon;
            Run(3f);
            Assert.That(_road.Wagon, Is.EqualTo(from));
            Run(2f, company: true);
            Assert.That(_road.Wagon, Is.EqualTo(from + 2f * _config.RollSpeed).Within(0.1f));
            Run(60f, company: true);
            Assert.That(_road.HasArrived, Is.True);
            Assert.That(_road.Wagon, Is.EqualTo(_road.Length - _config.HalfLength).Within(0.001f));
            Assert.That(_road.Wind, Is.Zero, "Up there the wind has nobody left to stop.");
        }

        [Test]
        public void TheWind_ComesAndGoes_AndSaysSoFirst()
        {
            Run(_config.LullTime - 0.1f);
            Assert.That(_road.Wind, Is.Zero);
            Run(_config.RiseTime * 0.6f);
            Assert.That(_road.Wind, Is.GreaterThan(0f));
            Assert.That(_road.Blows, Is.False);
            Run(_config.RiseTime);
            Assert.That(_road.Blows, Is.True);
            Run(_config.BlowTime);
            Assert.That(_road.Blows, Is.False);
        }

        [Test]
        public void OnlyTheWagonsLee_IsOutOfTheWind()
        {
            Run(4f, company: true);
            while (!_road.Blows)
            {
                _road.Tick(Step, false);
            }

            Vector3 wagon = _road.At(_road.Wagon, out Vector3 way);
            Assert.That(way, Is.EqualTo(Vector3.forward));
            Assert.That(_road.Catches(wagon - way * 4f, out _), Is.False);
            Assert.That(_road.Catches(wagon - way * 4f + Vector3.right * 2.5f, out Vector3 push), Is.True, "Beside the lee");
            Assert.That(push, Is.EqualTo(-way), "Down the road");
            Assert.That(_road.Catches(wagon + way * 4f, out _), Is.True, "In front of it");
            Assert.That(_road.Catches(wagon - way * 8.5f, out _), Is.True, "Too far behind");
            Assert.That(_road.Catches(new Vector3(-12f, 0f, 8f), out _), Is.False, "Off the road");
        }
    }
}
