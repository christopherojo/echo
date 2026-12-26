using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class FootworkTests
    {
        static readonly Vector2 North = Vector2.up;

        static Vector2 At(float degrees) => Quaternion.Euler(0f, 0f, degrees) * North;

        [TestCase(0f, StepWay.Ahead)]
        [TestCase(40f, StepWay.Ahead)]
        [TestCase(90f, StepWay.Left)]
        [TestCase(-90f, StepWay.Right)]
        [TestCase(180f, StepWay.Back)]
        [TestCase(-150f, StepWay.Back)]
        public void SeesWhichWayItGoes(float degrees, StepWay way)
        {
            var feet = new Footwork();

            feet.Tick(North, At(degrees) * 2f);

            Assert.That(feet.Way, Is.EqualTo(way));
        }

        [Test]
        public void KeepsToItsWay_UntilItHasClearlyChanged()
        {
            var feet = new Footwork();
            feet.Tick(North, At(60f) * 2f);
            Assert.That(feet.Way, Is.EqualTo(StepWay.Ahead), "Still running on, a little across.");

            feet.Tick(North, At(80f) * 2f);
            Assert.That(feet.Way, Is.EqualTo(StepWay.Left));

            feet.Tick(North, At(50f) * 2f);
            Assert.That(feet.Way, Is.EqualTo(StepWay.Left), "Not back at once.");

            feet.Tick(North, At(20f) * 2f);
            Assert.That(feet.Way, Is.EqualTo(StepWay.Ahead));
        }

        [Test]
        public void StandingStill_TellsNothing()
        {
            var feet = new Footwork();
            feet.Tick(North, At(180f) * 2f);

            feet.Tick(North, North * 0.05f);

            Assert.That(feet.Way, Is.EqualTo(StepWay.Back));
        }
    }
}
