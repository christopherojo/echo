using System.Collections;
using System.Linq;
using Echo.Capital;
using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Old Capital's three jobs with one player: what the partner does for two has to come from somewhere else.</summary>
    public class CapitalAloneTests : InTheCapital
    {
        [UnityTest, Timeout(180000)]
        public IEnumerator TheScales_AreLiftedByTheGuestsOnTheOtherPan()
        {
            yield return Arrive(together: false);
            NobodyElse();
            var scales = The<CapitalScales>();
            for (int pan = 0; pan < 2; pan++)
            {
                int cut = pan;
                Vector3 here = pan == 0 ? West : East, there = pan == 0 ? East : West;
                Put(One, here + Vector3.up * 2.1f);
                Enemy[] guests = Guests(there, 2f);
                yield return Until(() => scales.Reaches(cut), 8f, $"Two guests over there lift pan {pan}");
                yield return WalkTo(Keys, One, here + new Vector3(0f, 0f, 9.2f));
                yield return Strike(Keys, One, here + new Vector3(0f, 3.2f, 12.9f), () => scales.Rules.Strands(cut) == 0, 12f, $"All strands of knot {pan} are cut");
                foreach (Enemy guest in guests)
                {
                    Object.Destroy(guest.gameObject);
                }

                yield return For(4f);
            }

            Assert.That(_isle.Loose, Is.EqualTo(1));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheRunner_IsCaughtWhileItGetsItsBreath()
        {
            yield return Arrive(together: false);
            NobodyElse();
            _isle.LoosenNext();
            yield return For(7f);
            var runner = The<BridgeRunner>();
            Vector3 middle = new Vector3(52f, 6.5f, 80f);
            Put(One, middle + Vector3.back * 12.2f);
            int frame = 0;
            yield return Until(() =>
            {
                Vector3 off = One.transform.position - middle;
                off.y = 0f;
                float along = runner.Chase.Along(Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg);
                bool near = Vector3.Distance(One.transform.position, runner.At) < 2.6f;
                Vector3 go = Vector3.Cross(off.normalized, Vector3.up) + off.normalized * (12.2f - off.magnitude) * 0.6f;
                if (near)
                {
                    Turn(One, runner.At);
                }

                Keys.Stick = near ? Vector2.zero : new Vector2(go.x, go.z).normalized;
                Keys.Held = near && runner.Chase.State == RunnerState.Open && frame % 8 < 4 ? Act.Light : Act.None;
                One.Life.Health.Restore();
                frame++;
                return runner.Chase.State == RunnerState.Held;
            }, 150f, "Caught three times by one");
            Assert.That(_isle.Loose, Is.EqualTo(2));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheHand_IsOpenedByOneWhoGoesDownAndComesUpAgain()
        {
            yield return Arrive(together: false);
            NobodyElse();
            _isle.LoosenNext();
            _isle.LoosenNext();
            yield return For(7f);
            var hand = The<CapitalHand>();
            Put(One, Well + Vector3.right * 4f);
            for (int i = 0; i < ClutchedHand.Fingers; i++)
            {
                int turn = i;
                Vector3 pillar = hand.PillarAt(i), ring = hand.RingAt(i);
                yield return WalkTo(Keys, One, Well);
                Assert.That(hand.Turns.Below, Is.EqualTo(0), "Down");
                yield return WalkTo(Keys, One, pillar + (Well - pillar).normalized * 1.7f);
                yield return Strike(Keys, One, pillar, () => hand.Hand.PillarLeft == 0, 8f, $"Pillar {i} falls");
                yield return Until(() => hand.Hand.IsBare(turn), 4f, $"Finger {i} lets go");
                yield return WalkTo(Keys, One, Well);
                yield return Until(() => hand.Turns.Below < 0, 3f, "And up again");
                Vector3 outward = (ring - Well).normalized, beside = pillar + Vector3.Cross(outward, Vector3.up) * 2f;
                yield return WalkTo(Keys, One, beside); // round what is left of the pillar
                yield return WalkTo(Keys, One, ring - outward * 1.4f);
                yield return Strike(Keys, One, ring, () => hand.Hand.Turn == turn + 1, 8f, $"Ring {i} breaks");
                yield return WalkTo(Keys, One, beside);
            }

            Assert.That(_isle.Loose, Is.EqualTo(3));
        }
    }
}
