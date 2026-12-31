using Echo.UI;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>The sign for swinging too fast (N391).</summary>
    public class TooFastStateTests
    {
        const float Dt = 1f / 60f;
        TooFastState _sign;

        [SetUp]
        public void SetUp() => _sign = new TooFastState();

        /// <summary>Lets time go by; the sword is ready after <paramref name="wait"/>.</summary>
        void Go(float seconds, ref float wait)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                wait = wait > Dt ? wait - Dt : 0f;
                _sign.Tick(Dt, wait);
            }
        }

        [Test]
        public void ItComesAtOnce_RunsDown_TurnsGold_AndGoes()
        {
            float wait = 0.6f;
            _sign.Press(wait);
            Go(0.1f, ref wait);
            Assert.That(_sign.Alpha, Is.EqualTo(1f));
            Assert.That(_sign.Left, Is.InRange(0.7f, 0.95f));
            Assert.That(_sign.IsReady, Is.False);
            Go(0.55f, ref wait);
            Assert.That(_sign.IsReady, Is.True, "The sword takes a press again.");
            Assert.That(_sign.Alpha, Is.EqualTo(1f), "It stays a moment, so that one sees it.");
            Go(TooFastState.Stays + TooFastState.Goes + 0.1f, ref wait);
            Assert.That(_sign.IsOn, Is.False);
            Assert.That(_sign.Alpha, Is.Zero);
        }

        [Test]
        public void EveryFurtherPress_ShakesIt_ButTheRingNeverJumpsBackUp()
        {
            float wait = 0.6f;
            _sign.Press(wait);
            Go(0.35f, ref wait);
            float left = _sign.Left;
            Assert.That(_sign.Shake, Is.LessThan(0.2f));
            _sign.Press(wait);
            Assert.That(_sign.Shake, Is.EqualTo(1f));
            Assert.That(_sign.InARow, Is.EqualTo(2));
            Assert.That(_sign.Left, Is.LessThanOrEqualTo(left + 0.001f));
        }

        [Test]
        public void EvenAShortWait_IsRedLongEnoughToSee()
        {
            float wait = 0.03f;
            _sign.Press(wait);
            Go(TooFastState.Least - 0.05f, ref wait);
            Assert.That(_sign.IsReady, Is.False);
            Go(0.1f, ref wait);
            Assert.That(_sign.IsReady, Is.True);
        }

        [Test]
        public void ANewMistakeAfterTheGold_BeginsAnew()
        {
            float wait = 0.3f;
            _sign.Press(wait);
            Go(0.4f, ref wait);
            Assert.That(_sign.IsReady, Is.True);
            wait = 0.5f;
            _sign.Press(wait);
            Assert.That(_sign.IsReady, Is.False);
            Assert.That(_sign.Left, Is.EqualTo(1f));
            Assert.That(_sign.InARow, Is.EqualTo(1));
        }
    }
}
