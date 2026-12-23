using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>When the camp's lift moves: together, once each way, and for whoever is waiting once it has been opened.</summary>
    public class LiftRideTests
    {
        const float Step = 0.01f;

        LiftRide _lift;

        [SetUp]
        public void SetUp() => _lift = new LiftRide(height: 4f, speed: 2f, hold: 0.5f);

        /// <summary>How far it went.</summary>
        float For(float seconds, int aboard, int living, int atTop = 0, int atBottom = 0)
        {
            float moved = 0f;
            int steps = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < steps; i++)
            {
                moved += _lift.Tick(aboard, living, atTop, atBottom, Step);
            }

            return moved;
        }

        void RideUpAndStepOff()
        {
            For(3f, 1, 1);
            Assert.That(_lift.Phase, Is.EqualTo(LiftPhase.AtTop));
            For(0.1f, 0, 1);
        }

        [Test]
        public void Alone_ItLeavesAfterAMoment_AndStopsAtTheTop()
        {
            Assert.That(For(0.4f, 1, 1), Is.Zero);
            Assert.That(_lift.Phase, Is.EqualTo(LiftPhase.AtBottom));
            float moved = For(1.1f, 1, 1);
            Assert.That(_lift.Phase, Is.EqualTo(LiftPhase.Rising));
            Assert.That(moved, Is.EqualTo(_lift.Height).Within(1e-4f), "Says how far it carried them.");
            Assert.That(moved, Is.EqualTo(2f).Within(0.1f));
            For(2f, 1, 1);
            Assert.That(_lift.Phase, Is.EqualTo(LiftPhase.AtTop));
            Assert.That(_lift.Height, Is.EqualTo(4f));
        }

        [Test]
        public void SteppingOffInTime_KeepsItThere()
        {
            For(0.4f, 1, 1);
            For(0.1f, 0, 1);
            Assert.That(For(0.4f, 1, 1), Is.Zero);
            Assert.That(_lift.Phase, Is.EqualTo(LiftPhase.AtBottom));
        }

        [Test]
        public void ItWaitsForALivingPartner()
        {
            Assert.That(For(3f, 1, 2), Is.Zero);
            For(3f, 2, 2);
            Assert.That(_lift.Phase, Is.EqualTo(LiftPhase.AtTop));
        }

        [Test]
        public void HavingArrived_ItWaitsUntilAllHaveSteppedOff()
        {
            For(3f, 2, 2);
            Assert.That(For(3f, 2, 2), Is.Zero);
            For(0.1f, 1, 2);
            Assert.That(For(3f, 2, 2), Is.Zero, "One of them never left.");
            For(0.1f, 0, 2);
            Assert.That(For(3f, 2, 2), Is.EqualTo(-4f).Within(1e-3f));
            Assert.That(_lift.Phase, Is.EqualTo(LiftPhase.AtBottom));
        }

        [Test]
        public void FromTheTop_NobodyCallsIt_UntilItHasBeenRiddenUp()
        {
            Assert.That(For(3f, 0, 1, atTop: 1), Is.Zero);
            RideUpAndStepOff();
            Assert.That(For(3f, 0, 1, atBottom: 1), Is.EqualTo(-4f).Within(1e-3f));
            Assert.That(For(3f, 0, 1, atTop: 1), Is.EqualTo(4f).Within(1e-3f));
        }

        [Test]
        public void APartySplitBetweenItsEnds_MeetsAgain()
        {
            // One is at the top already: the other needn't wait for them to come down first.
            Assert.That(For(3f, 1, 2, atTop: 1), Is.EqualTo(4f).Within(1e-3f));
            For(0.1f, 0, 2);

            // It comes down for the one who waits there, and doesn't go straight back to the one at the top.
            Assert.That(For(3f, 0, 2, atTop: 1, atBottom: 1), Is.EqualTo(-4f).Within(1e-3f));
            Assert.That(For(3f, 0, 2, atTop: 1, atBottom: 1), Is.Zero);
            Assert.That(For(3f, 1, 2, atTop: 1), Is.EqualTo(4f).Within(1e-3f));
        }
    }
}
