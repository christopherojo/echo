using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What the twin bells ask of one player and of two, and how the gate answers while they try.</summary>
    public class BellVoicesTests
    {
        const float Ring = 0.5f;
        const float RingTogether = 0.55f;
        const bool Blade = false;
        const bool Echo = true;

        static BellVoices Voices(bool together = false) => new BellVoices(Ring, RingTogether) { Together = together };

        [Test]
        public void Alone_BothBellsAtOnce_WhoeverStruckThem()
        {
            BellVoices bells = Voices();
            Assert.That(bells.Strike(0, Echo), Is.False);
            Assert.That(bells.Sounding(0), Is.EqualTo(1f), "An echo sounds a single player's bell like they do.");
            Assert.That(bells.Sounding(0, echo: true), Is.Zero);
            Assert.That(bells.Share, Is.EqualTo(0.5f));
            bells.Tick(0.4f);
            Assert.That(bells.Strike(1, Blade), Is.True);
            bells.Tick(60f);
            Assert.That(bells.IsOpen, Is.True);
            Assert.That(bells.Sounding(1), Is.EqualTo(1f));
            Assert.That(bells.Strike(0, Blade), Is.False, "Opens once.");
        }

        [Test]
        public void Alone_TooLate_IsAMissEach_AndOneBellTwiceIsStillOne()
        {
            BellVoices bells = Voices();
            bells.Strike(0, Blade);
            Assert.That(bells.Strike(0, Echo), Is.False, "The same bell.");
            bells.Tick(0.6f);
            Assert.That(bells.Misses, Is.EqualTo(1));
            Assert.That(bells.Strike(1, Blade), Is.False);
            bells.Tick(0.6f);
            Assert.That(bells.Misses, Is.EqualTo(2));
            bells.Tick(5f);
            Assert.That(bells.Misses, Is.EqualTo(2), "Silence is not a miss.");
        }

        [Test]
        public void Together_TakesABladeAndAnEchoAtEachBell()
        {
            BellVoices bells = Voices(together: true);
            Assert.That(bells.Needed, Is.EqualTo(4));
            bells.Strike(0, Blade);
            Assert.That(bells.Strike(1, Blade), Is.False, "Two blades are not enough.");
            Assert.That(bells.Share, Is.EqualTo(0.5f));
            bells.Tick(0.2f);
            Assert.That(bells.Strike(0, Echo), Is.False);
            Assert.That(bells.Share, Is.EqualTo(0.75f));
            bells.Tick(0.2f);
            Assert.That(bells.Strike(1, Echo), Is.True, "All four within one ring.");
            Assert.That(bells.Sounding(1, echo: true), Is.EqualTo(1f));
        }

        [Test]
        public void Together_AnEchoThatComesLate_StartsTheTryAgain()
        {
            BellVoices bells = Voices(together: true);
            bells.Strike(0, Blade);
            bells.Strike(1, Blade);
            bells.Strike(0, Echo);
            bells.Tick(0.6f);
            Assert.That(bells.Strike(1, Echo), Is.False);
            Assert.That(bells.Lit, Is.EqualTo(1));
            Assert.That(bells.IsOpen, Is.False);
        }

        [Test]
        public void JoiningOrLeaving_SilencesTheBells_ButNeverShutsTheGate()
        {
            BellVoices bells = Voices();
            bells.Strike(0, Blade);
            bells.Together = true;
            Assert.That(bells.Lit, Is.Zero);
            bells.Together = false;
            bells.Strike(0, Blade);
            Assert.That(bells.Strike(1, Blade), Is.True);
            bells.Together = true;
            Assert.That(bells.IsOpen, Is.True);
            Assert.That(bells.Lit, Is.EqualTo(4));
        }

        [Test]
        public void TheGate_ShakesHarderAndGivesFurther_TheMoreSound_AndSettles()
        {
            float Moved(float share, out GateShudder shudder)
            {
                shudder = new GateShudder(0.1f, 0.4f, 0.9f);
                shudder.Knock(share);
                float most = 0f;
                for (float t = 0f; t < 0.3f; t += 0.01f)
                {
                    shudder.Tick(0.01f, share);
                    most = Mathf.Max(most, Mathf.Abs(shudder.Offset.x));
                }

                return most;
            }

            float one = Moved(0.25f, out GateShudder little);
            float three = Moved(0.75f, out GateShudder much);
            Assert.That(one, Is.GreaterThan(0.005f), "One bell is enough to see it.");
            Assert.That(three, Is.GreaterThan(one * 2f));
            Assert.That(much.Offset.y, Is.LessThan(little.Offset.y - 0.05f));
            for (float t = 0f; t < 2f; t += 0.01f)
            {
                much.Tick(0.01f, 0f);
            }

            Assert.That(much.Offset.magnitude, Is.LessThan(0.001f));
        }
    }
}
