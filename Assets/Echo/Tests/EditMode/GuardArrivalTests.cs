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
        public void ShouldArrive_TakesNoNoticeOfAPlaceNobodyComesTo()
        {
            // The last one comes only for two, and stands far ahead of the others.
            Vector3[] places = { new Vector3(40f, 0f, 0f), new Vector3(44f, 0f, 2f), new Vector3(20f, 0f, 0f) };
            Vector3[] party = { new Vector3(8f, 0f, 0f) };
            Assert.That(GuardArrival.ShouldArrive(party, places, 15.5f, comes: 2), Is.False, "Alone.");
            Assert.That(GuardArrival.ShouldArrive(party, places, 15.5f, comes: 3), Is.True, "For two.");
            Assert.That(GuardArrival.ShouldArrive(new[] { new Vector3(26f, 0f, 0f) }, places, 15.5f, comes: 2), Is.True, "Near one who does come.");
            Assert.That(GuardArrival.ShouldArrive(party, places, 15.5f, comes: 0), Is.False, "Nobody comes at all.");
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

        static readonly Vector3[] Places = { new Vector3(0f, 1f, 0f), new Vector3(6f, 2f, 0f), new Vector3(14f, 3f, 0f) };

        [Test]
        public void PickPlace_IsTheirOwn_UnlessSomebodyStandsThere_AndAlwaysOneOfTheGroup()
        {
            var nobody = new Vector3[0];
            Assert.That(GuardArrival.PickPlace(Places[0], Places, nobody, new[] { new Vector3(-6f, 0f, 0f) }, 4.5f), Is.EqualTo(Places[0]));
            Vector3[] here = { new Vector3(0.5f, 1f, 0f) };
            Assert.That(GuardArrival.PickPlace(Places[0], Places, nobody, here, 4.5f), Is.EqualTo(Places[1]), "The nearest free one.");
            Assert.That(GuardArrival.PickPlace(Places[0], Places, new[] { Places[1] }, here, 4.5f), Is.EqualTo(Places[2]), "Not where another of them stands.");
        }

        [Test]
        public void PickPlace_WithNoFreeOne_TakesTheFarthest_AndKeepsOffTheOtherGuards()
        {
            Vector3[] everywhere = { new Vector3(0f, 0f, 0f), new Vector3(6f, 0f, 0f), new Vector3(11f, 0f, 0f) };
            Assert.That(GuardArrival.PickPlace(Places[0], Places, new Vector3[0], everywhere, 4.5f), Is.EqualTo(Places[2]));
            Vector3 beside = GuardArrival.PickPlace(Places[0], Places, new[] { Places[2] }, everywhere, 4.5f);
            Assert.That(beside.x, Is.EqualTo(Places[2].x - 1.2f).Within(0.01f), "A step towards the middle of the group: there is ground.");
            Assert.That(beside.y, Is.EqualTo(Places[2].y));
        }
    }
}
