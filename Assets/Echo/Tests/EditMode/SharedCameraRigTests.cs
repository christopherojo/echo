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
    }
}
