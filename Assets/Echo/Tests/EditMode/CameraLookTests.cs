using Echo.CameraRig;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class CameraLookTests
    {
        const float Step = 0.02f;

        /// <summary>How long the camera is away when somebody walks all the time, or never.</summary>
        static float Away(CameraLook look, bool walks, bool strikes = false)
        {
            float time = 0f;
            while (!look.IsOver && time < 20f)
            {
                look.Tick(Step, walks, strikes);
                time += Step;
            }

            return time;
        }

        [Test]
        public void NobodyMoves_ItTakesItsTime() => Assert.That(Away(new CameraLook(3.6f, seen: false), walks: false), Is.EqualTo(3.6f).Within(0.05f));

        [Test]
        public void New_ItStandsForTwoSeconds_ThenComesBack()
        {
            Assert.That(Away(new CameraLook(4.4f, seen: false), walks: true), Is.InRange(2.2f, 2.8f), "Walking, for a moment.");
            Assert.That(Away(new CameraLook(4.4f, seen: false), walks: false, strikes: true), Is.InRange(2f, 2.5f), "Striking, at once.");
        }

        [Test]
        public void SeenBefore_ItIsShort_AndEndsAtOnce()
        {
            Assert.That(Away(new CameraLook(4.4f, seen: true), walks: false), Is.EqualTo(CameraLook.SeenLasts).Within(0.05f));
            Assert.That(Away(new CameraLook(4.4f, seen: true), walks: true), Is.LessThan(1f));
        }

        [Test]
        public void ItGoesOverAndComesBackSmoothly()
        {
            var look = new CameraLook(3f, seen: false);
            float before = 0f;
            while (!look.IsOver)
            {
                look.Tick(Step, moves: true, acts: false);
                Assert.That(look.Share, Is.EqualTo(before).Within(0.12f));
                before = look.Share;
            }

            Assert.That(before, Is.EqualTo(0f).Within(1e-3f));
        }
    }
}
