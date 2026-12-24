using Echo.Player;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class CoopLeashTests
    {
        const float Max = 16f;
        static readonly Vector3[] OtherAtOrigin = { Vector3.zero };

        [Test]
        public void NoOtherPlayers_DeltaUnchanged()
        {
            var delta = new Vector3(1f, 0f, 1f);

            Assert.That(CoopLeash.Constrain(new Vector3(100f, 0f, 0f), delta, new Vector3[0], Max), Is.EqualTo(delta));
        }

        [Test]
        public void WithinRange_DeltaUnchanged()
        {
            var delta = new Vector3(0.5f, 0f, 0.5f);

            Assert.That(CoopLeash.Constrain(new Vector3(5f, 0f, 0f), delta, OtherAtOrigin, Max), Is.EqualTo(delta));
        }

        [Test]
        public void MovingPastRange_OutwardMotionRemovedSidewaysKept()
        {
            var position = new Vector3(15.9f, 0f, 0f);

            Vector3 result = CoopLeash.Constrain(position, new Vector3(0.5f, 0f, 0.5f), OtherAtOrigin, Max);

            Assert.That(result.x, Is.LessThanOrEqualTo(0.001f));
            Assert.That(result.z, Is.GreaterThan(0.4f));
            Vector3 next = position + result;
            Assert.That(new Vector2(next.x, next.z).magnitude, Is.LessThanOrEqualTo(Max + 1e-3f));
        }

        [Test]
        public void BeyondRange_MovingBackTogether_Allowed()
        {
            var delta = new Vector3(-0.5f, 0f, 0f);

            Assert.That(CoopLeash.Constrain(new Vector3(17f, 0f, 0f), delta, OtherAtOrigin, Max), Is.EqualTo(delta));
        }

        [Test]
        public void Soft_BeforeStart_DeltaUnchanged()
        {
            var delta = new Vector3(0.5f, 0f, 0f);

            Assert.That(CoopLeash.Constrain(new Vector3(10f, 0f, 0f), delta, OtherAtOrigin, 18f, 30f), Is.EqualTo(delta));
        }

        [Test]
        public void Soft_HalfwayBetweenStartAndStop_HalvesOutwardMotion()
        {
            Vector3 result = CoopLeash.Constrain(new Vector3(23.9f, 0f, 0f), new Vector3(0.2f, 0f, 0f), OtherAtOrigin, 18f, 30f);

            Assert.That(result.x, Is.EqualTo(0.1f).Within(0.005f));
        }

        [Test]
        public void Soft_PastStop_BlocksOutwardMotion()
        {
            Vector3 result = CoopLeash.Constrain(new Vector3(31f, 0f, 0f), new Vector3(0.5f, 0f, 0.5f), OtherAtOrigin, 18f, 30f);

            Assert.That(result.x, Is.LessThanOrEqualTo(0.001f));
            Assert.That(result.z, Is.GreaterThan(0.4f));
        }

        [Test]
        public void Soft_MovingBackTogether_Allowed()
        {
            var delta = new Vector3(-0.5f, 0f, 0f);

            Assert.That(CoopLeash.Constrain(new Vector3(25f, 0f, 0f), delta, OtherAtOrigin, 18f, 30f), Is.EqualTo(delta));
        }

        [Test]
        public void VerticalMotion_NeverConstrained()
        {
            Vector3 result = CoopLeash.Constrain(new Vector3(16f, 0f, 0f), new Vector3(1f, 0.3f, 0f), OtherAtOrigin, Max);

            Assert.That(result.y, Is.EqualTo(0.3f));
            Assert.That(result.x, Is.EqualTo(0f).Within(1e-5f));
        }

        [Test]
        public void AirborneJump_InsideHardStop_IsNotStalledMidAir()
        {
            var delta = new Vector3(0.4f, 0.2f, 0f);
            Vector3 result = CoopLeash.Constrain(new Vector3(25f, 1f, 0f), delta, OtherAtOrigin, 18f, 28f, grounded: false);

            Assert.That(result, Is.EqualTo(delta), "A jump inside hardStop must keep its arc so nobody drops off a ledge.");
        }

        [Test]
        public void Airborne_FarPastHardStop_StillCapsRunawayEscape_WithoutPullingBack()
        {
            var delta = new Vector3(0.5f, -0.2f, 0f);
            Vector3 result = CoopLeash.Constrain(new Vector3(32f, 1f, 0f), delta, OtherAtOrigin, 18f, 28f, grounded: false);

            Assert.That(result.x, Is.EqualTo(0f).Within(1e-5f), "No outward escape past airborne allowance.");
            Assert.That(result.y, Is.EqualTo(-0.2f), "Gravity is never held in the air.");
        }

        [Test]
        public void PartyConfig_UsesSoftLimitThatFitsWidePuzzlesAndReadableCamera()
        {
            var party = UnityEditor.AssetDatabase.LoadAssetAtPath<Echo.Session.PartyConfig>("Assets/Echo/Config/Party.asset");
            Assert.That(party, Is.Not.Null);
            Assert.That(party.SeparationLimit, Is.EqualTo(Echo.Session.SeparationLimit.Soft));
            Assert.That(party.SoftSeparationStart, Is.GreaterThanOrEqualTo(17.5f), "Must not slow Twin Bells, Winch, Valves or Slag field.");
            Assert.That(party.SoftSeparationStop, Is.GreaterThanOrEqualTo(27f), "Must allow Greenwood's 26.6 m river levers.");
            Assert.That(party.CameraFarthestDistance, Is.LessThanOrEqualTo(40f), "Camera must not zoom out to 58 m.");
        }
    }
}
