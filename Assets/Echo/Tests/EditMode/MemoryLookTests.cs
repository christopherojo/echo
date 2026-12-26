using Echo.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The camera's lean toward a memory the party watches.</summary>
    public sealed class MemoryLookTests
    {
        static readonly Vector3 Memory = new Vector3(4f, 0f, 3f);

        MemoryLook _look;

        [SetUp]
        public void SetUp() => _look = new MemoryLook(share: 0.4f, furthest: 2.5f, leave: 9f);

        [Test]
        public void LeansPartOfTheWay_AndNeverFurtherThanAllowed()
        {
            _look.Tick(true, Vector3.zero, Memory);
            Assert.That(Vector3.Distance(_look.Lean, Memory * 0.4f), Is.LessThan(0.001f));

            var far = new MemoryLook(1f, 2.5f, 9f);
            far.Tick(true, Vector3.up * 3f, Memory);
            Assert.That(far.Lean.magnitude, Is.EqualTo(2.5f).Within(0.001f));
            Assert.That(far.Lean.y, Is.Zero, "Level.");
        }

        [Test]
        public void StaysAsItIs_WhileTheyWalk()
        {
            _look.Tick(true, Vector3.zero, Memory);
            Vector3 lean = _look.Lean;
            _look.Tick(true, new Vector3(3f, 0f, 1f), Memory);
            Assert.That(_look.Lean, Is.EqualTo(lean), "It never pushes against their steps.");
        }

        [Test]
        public void WhoeverWalksAway_HasTheirOwnViewBack_ForGood()
        {
            _look.Tick(true, Vector3.zero, Memory);
            _look.Tick(true, new Vector3(-6f, 0f, 0f), Memory);
            Assert.That(_look.Watching, Is.False);
            Assert.That(_look.Lean, Is.EqualTo(Vector3.zero));
            _look.Tick(true, Vector3.zero, Memory);
            Assert.That(_look.Watching, Is.False);
        }

        [Test]
        public void EndsWithTheMemory()
        {
            _look.Tick(true, Vector3.zero, Memory);
            _look.Tick(false, Vector3.zero, Memory);
            Assert.That(_look.Watching, Is.False);
            Assert.That(_look.Lean, Is.EqualTo(Vector3.zero));
        }
    }
}
