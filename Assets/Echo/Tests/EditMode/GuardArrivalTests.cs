using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class GuardArrivalTests
    {
        [Test]
        public void ShouldArrive_OnlyWhenALivingPlayerIsWithinRange()
        {
            Vector3[] places = { new Vector3(30f, 0f, 0f), new Vector3(34f, 0f, 2f) };

            Assert.That(GuardArrival.ShouldArrive(new Vector3[0], places, 24f), Is.False);
            Assert.That(GuardArrival.ShouldArrive(new[] { Vector3.zero }, places, 24f), Is.False, "30 m is outside 24 m.");
            Assert.That(GuardArrival.ShouldArrive(new[] { new Vector3(10f, 0f, 0f) }, places, 24f), Is.True, "20 m is inside 24 m.");
        }

        [Test]
        public void PickSafeSpot_KeepsAuthoredSpotWhenClear_ShiftsAwayWhenTooClose()
        {
            var authored = new Vector3(10f, 2f, 5f);
            var center = new Vector3(12f, 2f, 5f);

            // Clear (> 4.5 m): unchanged.
            Vector3 clear = GuardArrival.PickSafeSpot(authored, center, new[] { Vector3.zero }, 4.5f);
            Assert.That(clear, Is.EqualTo(authored));

            // Player standing right next to the ambush spot: shifted horizontally to at least 4.5 m away, preserving height.
            var closePlayer = new Vector3(9.5f, 2f, 5f);
            Vector3 shifted = GuardArrival.PickSafeSpot(authored, center, new[] { closePlayer }, 4.5f);
            Assert.That(shifted.y, Is.EqualTo(authored.y));
            Assert.That(Vector2.Distance(new Vector2(shifted.x, shifted.z), new Vector2(closePlayer.x, closePlayer.z)),
                Is.GreaterThanOrEqualTo(4.49f));
        }
    }
}
