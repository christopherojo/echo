using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The double's picture tears while it stands open (N347).</summary>
    public class DoubleGlitchTests
    {
        const float Tick = 1f / 60f;

        [Test]
        public void ItIsWhole_UntilItStandsOpen_AndAtOnceAgainAfterwards()
        {
            var glitch = new DoubleGlitch(5);
            for (int i = 0; i < 60; i++)
            {
                glitch.Tick(Tick, false);
                Assert.That(glitch.Torn + Mathf.Abs(glitch.Aside) + Mathf.Abs(glitch.Jump), Is.Zero);
                Assert.That(glitch.Pose, Is.EqualTo(-1));
            }

            bool tore = false;
            for (int i = 0; i < 30; i++)
            {
                glitch.Tick(Tick, true);
                tore |= glitch.Torn > 0f;
            }

            Assert.That(tore, Is.True, "Within half a second.");
            glitch.Tick(Tick, false);
            Assert.That(glitch.Torn + Mathf.Abs(glitch.Aside) + Mathf.Abs(glitch.Jump), Is.Zero);
            Assert.That(glitch.Pose, Is.EqualTo(-1));
        }

        [Test]
        public void ItNeverStaysTheSame_AndOneStillSeesWhatItIs([Values(1, 2, 3)] int seed)
        {
            var glitch = new DoubleGlitch(5, seed);
            float same = 0f, longest = 0f, whole = 0f, before = -1f, back = 0f;
            for (float t = 0f; t < 20f; t += Tick)
            {
                glitch.Tick(Tick, true);
                same = glitch.Seed == before ? same + Tick : 0f;
                before = glitch.Seed;
                longest = Mathf.Max(longest, same);
                whole += glitch.Torn < 0.5f && glitch.Pose < 0 ? Tick : 0f;
                back += glitch.Pose >= 0 ? Tick : 0f;
                Assert.That(Mathf.Abs(glitch.Aside), Is.LessThan(0.5f), "The slices stay by it.");
                Assert.That(glitch.Pose, Is.LessThan(5));
            }

            Assert.That(longest, Is.LessThan(0.25f));
            Assert.That(whole / 20f, Is.GreaterThan(0.45f));
            Assert.That(back / 20f, Is.InRange(0.08f, 0.5f), "Now and then it falls back into something it did before.");
        }
    }
}
