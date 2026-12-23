using Echo.CameraRig;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class SharedCameraRigTests
    {
        [Test]
        public void DollyRange_OnlyPullsBack()
        {
            Vector2 range = SharedCameraRig.DollyRangeFor(26f, 58f);

            Assert.That(range.y, Is.EqualTo(0f), "Must never dolly in past the closest distance.");
            Assert.That(range.x, Is.EqualTo(-32f), "Pulling back is a negative dolly in Cinemachine.");
        }

        [Test]
        public void DollyRange_FarthestBelowClosest_IsFixedDistance()
        {
            Assert.That(SharedCameraRig.DollyRangeFor(26f, 10f), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Overlook_TheViewComesInGradually_AndOnlyNearTheSpot()
        {
            Assert.That(CameraOverlook.Share(0f, 3.5f, 9f), Is.EqualTo(1f));
            Assert.That(CameraOverlook.Share(3.5f, 3.5f, 9f), Is.EqualTo(1f));
            Assert.That(CameraOverlook.Share(6.25f, 3.5f, 9f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(CameraOverlook.Share(9f, 3.5f, 9f), Is.EqualTo(0f));
            Assert.That(CameraOverlook.Share(40f, 3.5f, 9f), Is.EqualTo(0f));
        }
    }
}
