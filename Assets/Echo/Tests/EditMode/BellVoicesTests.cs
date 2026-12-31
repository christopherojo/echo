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
        const float RingMany = 0.8f;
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
            bells.Strike(0, Blade, 0);
            Assert.That(bells.Strike(1, Blade, 1), Is.False, "Two blades are not enough.");
            Assert.That(bells.Share, Is.EqualTo(0.5f));
            bells.Tick(0.2f);
            Assert.That(bells.Strike(0, Echo, 0), Is.False);
            Assert.That(bells.Share, Is.EqualTo(0.75f));
            bells.Tick(0.2f);
            Assert.That(bells.Strike(1, Echo, 0), Is.False, "The partner's bell isn't theirs (N403).");
            Assert.That(bells.Strike(1, Echo, 1), Is.True, "All four within one ring.");
            Assert.That(bells.Sounding(1, echo: true), Is.EqualTo(1f));
        }

        [Test]
        public void Together_AnEchoThatComesLate_StartsTheTryAgain()
        {
            BellVoices bells = Voices(together: true);
            bells.Strike(0, Blade, 0);
            bells.Strike(1, Blade, 1);
            bells.Strike(0, Echo, 0);
            bells.Tick(0.6f);
            Assert.That(bells.Strike(1, Echo, 1), Is.False);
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
        public void FromTwoOn_EachHasABellOfTheirOwn_AndItTakesABladeAndAnEchoOfEverybody([Values(2, 3, 4)] int players)
        {
            var bells = new BellVoices(Ring, RingTogether, RingMany) { Players = players };
            Assert.That(bells.HasOwners, Is.True);
            Assert.That(bells.Hanging, Is.EqualTo(players));
            Assert.That(bells.Needed, Is.EqualTo(players * 2));
            for (int one = 0; one < players; one++)
            {
                Assert.That(bells.Strike(one, Blade, one), Is.False);
            }

            Assert.That(bells.Share, Is.EqualTo(0.5f), "The blades are half of it.");
            bells.Tick(RingTogether * 0.6f);
            for (int one = 0; one < players - 1; one++)
            {
                Assert.That(bells.Strike(one, Echo, one), Is.False, "Nobody can be spared.");
            }

            Assert.That(bells.Sounding(players - 1, echo: true), Is.Zero, "One sees whose is missing.");
            Assert.That(bells.Strike(players - 1, Echo, players - 1), Is.True);
            Assert.That(bells.Sounding(players - 1, echo: true), Is.EqualTo(1f));
        }

        [Test]
        public void ABellOfTheirOwn_AnswersToNobodyElse_AndThoseNobodyNeedsAreDumb()
        {
            var bells = new BellVoices(Ring, RingTogether, RingMany) { Players = 3 };
            Assert.That(bells.AnswersTo(1, 0), Is.False);
            bells.Strike(1, Blade, 0);
            bells.Strike(1, Echo, 2);
            bells.Strike(1, Blade, BellVoices.Anybody);
            bells.Strike(3, Blade, 3);
            Assert.That(bells.Lit, Is.Zero);
            bells.Strike(1, Blade, 1);
            Assert.That(bells.Lit, Is.EqualTo(1));

            bells.Players = 2;
            Assert.That(bells.Lit, Is.Zero, "A try belongs to those who began it.");
            Assert.That(bells.AnswersTo(1, 0), Is.False, "Two have one each as well.");
            Assert.That(bells.Needed, Is.EqualTo(4));

            bells.Players = 1;
            Assert.That(bells.AnswersTo(1, 0), Is.True, "Somebody alone strikes them all.");
            Assert.That(bells.Needed, Is.EqualTo(2));
        }

        [Test]
        public void ForThreeAndFour_ItSoundsLonger_AndThenDiesAwayToo()
        {
            var bells = new BellVoices(Ring, RingTogether, RingMany) { Players = 4 };
            bells.Strike(2, Blade, 2);
            bells.Tick(RingMany - 0.01f);
            Assert.That(bells.Lit, Is.EqualTo(1));
            bells.Tick(0.02f);
            Assert.That(bells.Lit, Is.Zero);
            Assert.That(bells.Misses, Is.EqualTo(1));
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
