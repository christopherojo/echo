using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class CableCarTests
    {
        [Test]
        public void ItGoesThereAndBack()
        {
            Assert.That(CableCar.Share(0f), Is.EqualTo(0f).Within(0.001f));
            Assert.That(CableCar.Share(0.5f), Is.EqualTo(1f).Within(0.001f));
            Assert.That(CableCar.Share(1f), Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void TheCableHangsLowestInTheMiddle_AndIsTiedAtBothEnds()
        {
            Vector3 from = new Vector3(0f, 10f, 0f), to = new Vector3(0f, 20f, 40f);
            Assert.That(CableCar.At(from, to, 3f, 0f), Is.EqualTo(from));
            Assert.That(CableCar.At(from, to, 3f, 1f), Is.EqualTo(to));
            Assert.That(CableCar.At(from, to, 3f, 0.5f).y, Is.EqualTo(12f).Within(0.001f));
        }
    }
}
