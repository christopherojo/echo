using Echo.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class FacingGuardTests
    {
        [TestCase(0f, true)]
        [TestCase(75f, true)]
        [TestCase(-75f, true)]
        [TestCase(90f, false)]
        [TestCase(180f, false)]
        public void Stops_BlowsFromTheSideItFaces(float cameFrom, bool stopped)
        {
            // The attacker stands this many degrees off the shield's front and strikes toward it.
            float angle = cameFrom * Mathf.Deg2Rad;
            var blow = new Vector2(-Mathf.Sin(angle), -Mathf.Cos(angle));
            Assert.That(FacingGuard.Stops(Vector2.up, blow, 160f), Is.EqualTo(stopped));
        }

        [Test]
        public void ABlowWithoutADirection_GetsThrough()
        {
            Assert.That(FacingGuard.Stops(Vector2.up, Vector2.zero, 160f), Is.False);
        }
    }
}
