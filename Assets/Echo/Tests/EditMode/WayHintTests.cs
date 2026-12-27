using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The small arrow for whoever the party waits for at the way out (N294).</summary>
    public class WayHintTests
    {
        const float Dt = 1f / 60f;

        WayHint _hint;
        Vector3 _at;

        [SetUp]
        public void SetUp()
        {
            _hint = new WayHint(fade: 0.8f, again: 3f, pace: 1.5f);
            _at = Vector3.zero;
        }

        void Walk(Vector3 speed, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                _at += speed * Dt;
                _hint.Lead(Dt, _at, Vector3.forward);
            }
        }

        [Test]
        public void WhoeverStands_IsShownIt_Softly()
        {
            Walk(Vector3.zero, 0.4f);
            Assert.That(_hint.Shown, Is.InRange(0.3f, 0.6f));
            Walk(Vector3.zero, 0.6f);
            Assert.That(_hint.Shown, Is.EqualTo(1f));
        }

        [Test]
        public void WhoeverIsOnTheWayAlready_NeverSeesIt()
        {
            Walk(Vector3.forward * 5f, 4f);
            Assert.That(_hint.Shown, Is.Zero);
        }

        [Test]
        public void ItGoes_OnceTheyWalkTheRightWay_AndComesBackOnlyAfterAWhile()
        {
            Walk(Vector3.back * 5f, 2f);
            Assert.That(_hint.Shown, Is.EqualTo(1f), "The wrong way.");
            Walk(Vector3.forward * 5f, 0.2f);
            Assert.That(_hint.Shown, Is.EqualTo(1f), "One step isn't a way.");
            Walk(new Vector3(3f, 0f, 3f), 1.3f);
            Assert.That(_hint.Shown, Is.Zero, "Roughly there is right.");
            Walk(Vector3.right * 5f, 2.5f);
            Assert.That(_hint.Shown, Is.Zero, "Round something.");
            Walk(Vector3.right * 5f, 1.6f);
            Assert.That(_hint.Shown, Is.EqualTo(1f), "Lost.");
        }

        [Test]
        public void ItFades_WhenNobodyWaitsAnyMore()
        {
            Walk(Vector3.zero, 1.5f);
            _hint.Rest(0.4f);
            Assert.That(_hint.Shown, Is.EqualTo(0.5f).Within(0.01f));
            _hint.Rest(0.5f);
            Assert.That(_hint.Shown, Is.Zero);
        }
    }
}
