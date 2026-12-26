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

        [UnityTest, Timeout(360000)]
        public IEnumerator TheRunner_IsCaughtByOne_AfterItsBlowsAndWhileItGetsItsBreath()
        {
            yield return Arrive(together: false);
            NobodyElse();
            _isle.LoosenNext();
            yield return For(7f);
            var runner = The<BridgeRunner>();
            Vector3 middle = new Vector3(52f, 6.5f, 80f);
            Put(One, middle + Vector3.back * 12.2f);
            int frame = 0, coils = -1;
            float began = Time.time;
            yield return Until(() =>
            {
                if (coils != runner.Chase.Coils)
                {
                    coils = runner.Chase.Coils;
                    Debug.Log($"[Echo] The runner by one: {coils} coils after {Time.time - began:0} s");
                }

                Vector3 off = One.transform.position - middle;
                off.y = 0f;
                bool near = Vector3.Distance(One.transform.position, runner.At) < 2.6f;
                float round = runner.Chase.State != RunnerState.Open || Vector3.Dot(Vector3.Cross(off.normalized, Vector3.up), runner.At - One.transform.position) > 0f ? 1f : -1f;
                Vector3 go = Vector3.Cross(off.normalized, Vector3.up) * round + off.normalized * (12.2f - off.magnitude) * 0.6f;
                if (runner.Chase.State == RunnerState.Lunges)
                {
                    // Away from it along the ring: a roll towards it ends in its blow.
                    Vector3 along = Vector3.Cross(off.normalized, Vector3.up);
                    go = along * Mathf.Sign(Vector3.Dot(along, One.transform.position - runner.At));
                }

                bool strikes = runner.Chase.State == RunnerState.Draws || runner.Chase.State == RunnerState.Lunges;
                if (near || strikes)
                {
                    Turn(One, runner.At);
                }

                // The first time they roll out of its blow and hit it after that; from then on they catch the blow itself.
                Keys.Stick = near || strikes && (runner.Chase.Coils < 3 || runner.Chase.State == RunnerState.Draws) ? Vector2.zero : new Vector2(go.x, go.z).normalized;
                Keys.Held = runner.Chase.State == RunnerState.Lunges ? runner.Chase.Coils < 3 ? Act.Parry : Act.Roll : near && runner.Chase.CanBeCaught && frame % 8 < 4 ? Act.Light : Act.None;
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
            yield return Seen();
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
                if (!hand.Hand.IsOpen)
                {
                    yield return WalkTo(Keys, One, beside);
                }
            }

            Assert.That(_isle.Loose, Is.EqualTo(3));
        }
    }
}
