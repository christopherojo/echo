using Echo.Arena;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class SpawnSpotsTests
    {
        static readonly Vector3[] Spots = { new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(20f, 0f, 0f) };

        [Test]
        public void NobodyNear_KeepsTheOrder_AndWraps()
        {
            var players = new[] { new Vector3(0f, 0f, 50f) };
            Assert.That(SpawnSpots.Choose(Spots, players, 1, 5f), Is.EqualTo(1));
            Assert.That(SpawnSpots.Choose(Spots, players, 3, 5f), Is.EqualTo(0));
            Assert.That(SpawnSpots.Choose(Spots, new Vector3[0], 2, 5f), Is.EqualTo(2));
        }

        [Test]
        public void ASpotBesideAPlayer_IsSkipped()
        {
            Assert.That(SpawnSpots.Choose(Spots, new[] { new Vector3(11f, 0f, 0f) }, 1, 5f), Is.EqualTo(2));
            Assert.That(SpawnSpots.Choose(Spots, new[] { new Vector3(11f, 0f, 0f), new Vector3(20f, 0f, 1f) }, 1, 5f), Is.EqualTo(0), "Either player counts.");
        }

        [Test]
        public void EverySpotTooClose_TakesTheFarthest()
        {
            Assert.That(SpawnSpots.Choose(Spots, new[] { new Vector3(4f, 0f, 0f) }, 0, 50f), Is.EqualTo(2));
        }
    }
}
