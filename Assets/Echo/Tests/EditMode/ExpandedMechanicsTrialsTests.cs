using Echo.Combat;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The rules of what stands in the way in the opening, and the times of the guard who shows it.</summary>
    public class ExpandedMechanicsTrialsTests
    {
        static HitInfo Blow(AttackKind kind, int charge = 0, int player = -1) => new HitInfo(10f, kind, 0, Vector3.forward, 0f, attackerIndex: player, chargeLevel: charge);

        [Test]
        public void Thorns_BreakUnderAnyBlow()
        {
            var thorns = new BarrierState(BlowNeeded.Any, 1);
            Assert.That(thorns.Strike(Blow(AttackKind.Light)), Is.EqualTo(BlowAnswer.Broken));
            Assert.That(thorns.IsBroken, Is.True);
            Assert.That(thorns.Strike(Blow(AttackKind.Heavy)), Is.EqualTo(BlowAnswer.Nothing), "Gone.");
        }

        [Test]
        public void Barricade_TakesHeavyBlowsOnly_AndCracksFirst()
        {
            var barricade = new BarrierState(BlowNeeded.Heavy, 2);
            Assert.That(barricade.Strike(Blow(AttackKind.Light)), Is.EqualTo(BlowAnswer.Bounced));
            Assert.That(barricade.Taken, Is.EqualTo(0));
            Assert.That(barricade.Strike(Blow(AttackKind.Heavy)), Is.EqualTo(BlowAnswer.Cracked));
            Assert.That(barricade.Strike(Blow(AttackKind.Light)), Is.EqualTo(BlowAnswer.Bounced));
            Assert.That(barricade.Strike(Blow(AttackKind.DashHeavy)), Is.EqualTo(BlowAnswer.Broken), "Any heavy one, however they come by it.");
        }

        [Test]
        public void Barricade_WantsABlowFromEachPlayer_AndNoneCanDoThePartOfTheOther()
        {
            var barricade = new BarrierState(BlowNeeded.Heavy, 1);
            barricade.SetPupils(new[] { 0, 1 });
            Assert.That(barricade.Blows, Is.EqualTo(2));
            Assert.That(barricade.Strike(Blow(AttackKind.Heavy, player: 1)), Is.EqualTo(BlowAnswer.Cracked));
            Assert.That(barricade.HasDone(1), Is.True);
            Assert.That(barricade.HasDone(0), Is.False);
            Assert.That(barricade.Strike(Blow(AttackKind.Heavy, player: 1)), Is.EqualTo(BlowAnswer.NotYours));
            Assert.That(barricade.IsBroken, Is.False);
            Assert.That(barricade.Strike(Blow(AttackKind.Heavy, player: 0)), Is.EqualTo(BlowAnswer.Broken));
        }

        [Test]
        public void Barricade_AloneItIsOneBlow_AndWhoeverLeavesOwesNothing()
        {
            var alone = new BarrierState(BlowNeeded.Heavy, 1);
            alone.SetPupils(new[] { 0 });
            Assert.That(alone.Strike(Blow(AttackKind.Heavy, player: 0)), Is.EqualTo(BlowAnswer.Broken));

            var left = new BarrierState(BlowNeeded.Heavy, 1);
            left.SetPupils(new[] { 0, 1 });
            left.Strike(Blow(AttackKind.Heavy, player: 0));
            Assert.That(left.SetPupils(new[] { 0, 1 }), Is.False);
            Assert.That(left.SetPupils(new[] { 0 }), Is.True, "It gives way for the one who stays.");
            Assert.That(left.IsBroken, Is.True);

            var untouched = new BarrierState(BlowNeeded.Heavy, 1);
            untouched.SetPupils(new[] { 0, 1 });
            Assert.That(untouched.SetPupils(new[] { 1 }), Is.False);
            Assert.That(untouched.IsBroken, Is.False);
        }

        [Test]
        public void EchoGate_EachPlayerNeedsTheirOwnEcho_AndTheirOwnBlade()
        {
            var gate = new EchoGateState(1.5f);
            gate.SetPupils(new[] { 0, 1 });
            gate.Strike(EchoGateState.Echoed, byEcho: true, player: 0);
            gate.Strike(EchoGateState.Living, byEcho: false, player: 1);
            Assert.That(gate.Done, Is.EqualTo(0), "The echo of the one and the blade of the other are nobody's.");
            gate.Strike(EchoGateState.Living, byEcho: false, player: 0);
            Assert.That(gate.HasDone(0), Is.True);
            Assert.That(gate.IsOpen, Is.False);
            gate.Tick(5f);
            Assert.That(gate.HasDone(0), Is.True, "Done is done.");
            gate.Strike(EchoGateState.Echoed, byEcho: true, player: 1);
            gate.Strike(EchoGateState.Living, byEcho: false, player: 1);
            Assert.That(gate.IsOpen, Is.True);
        }

        [Test]
        public void WalledGate_TakesOnlyAChargedBlow()
        {
            var wall = new BarrierState(BlowNeeded.ChargedHeavy, 1);
            Assert.That(wall.Strike(Blow(AttackKind.Light)), Is.EqualTo(BlowAnswer.Bounced));
            Assert.That(wall.Strike(Blow(AttackKind.Heavy)), Is.EqualTo(BlowAnswer.Bounced));
            Assert.That(wall.Strike(Blow(AttackKind.Heavy, charge: 1)), Is.EqualTo(BlowAnswer.Broken));
        }

        [Test]
        public void EchoGate_WantsAnEchoAtOneDisc_AndALivingBladeAtTheOther_Together()
        {
            var gate = new EchoGateState(1.5f);
            Assert.That(gate.Strike(EchoGateState.Echoed, byEcho: false), Is.False, "Not you.");
            Assert.That(gate.Strike(EchoGateState.Living, byEcho: true), Is.False, "Not it.");
            Assert.That(gate.Strike(EchoGateState.Echoed, byEcho: true), Is.True);
            gate.Tick(1.6f);
            Assert.That(gate.Ringing(EchoGateState.Echoed), Is.EqualTo(0f), "Rung out.");
            gate.Strike(EchoGateState.Living, byEcho: false);
            Assert.That(gate.IsOpen, Is.False, "Too late.");
            gate.Tick(1f);
            gate.Strike(EchoGateState.Echoed, byEcho: true);
            Assert.That(gate.IsOpen, Is.True, "Whichever rings first.");
            gate.Tick(10f);
            Assert.That(gate.IsOpen, Is.True, "For good.");
        }

        [TestCase(BlowNeeded.Any, "Slash1")]
        [TestCase(BlowNeeded.Heavy, "Heavy")]
        [TestCase(BlowNeeded.ChargedHeavy, "Heavy")]
        public void TheRememberedGuard_LandsTheRightBlowOnce_InEveryRound(BlowNeeded needs, string clip)
        {
            TeachingLoop loop = TeachingLoop.For(needs);
            int landed = 0;
            for (float t = 0f; t < loop.Length; t += 0.02f)
            {
                if (loop.Lands(t - 0.02f, t, out int number))
                {
                    landed++;
                    Assert.That(number, Is.EqualTo(0));
                    Assert.That(loop.At(t, out TeachingStep step, out _), Is.True);
                    Assert.That(step.Clip, Is.EqualTo(clip));
                }
            }

            Assert.That(landed, Is.EqualTo(1));
            Assert.That(loop.At(loop.Length - 0.1f, out _, out _), Is.False, "He goes away between two rounds.");
        }

        [Test]
        public void TheRememberedEcho_LandsOnTheFirstDisc_AsTheGuardLandsOnTheSecond()
        {
            (TeachingLoop guard, TeachingLoop echo) = TeachingLoop.ForEcho(5.8f);
            Assert.That(echo.Length, Is.EqualTo(guard.Length).Within(0.01f), "One round.");
            float second = -1f, repeated = -1f;
            for (float t = 0f; t < guard.Length; t += 0.02f)
            {
                if (guard.Lands(t - 0.02f, t, out int number) && number == 1)
                {
                    second = t;
                    guard.At(t, out TeachingStep step, out _);
                    Assert.That(step.From.x, Is.EqualTo(2.9f).Within(0.01f));
                }

                if (echo.Lands(t - 0.02f, t, out _))
                {
                    repeated = t;
                    echo.At(t, out TeachingStep step, out _);
                    Assert.That(step.From.x, Is.EqualTo(-2.9f).Within(0.01f));
                }
            }

            Assert.That(second, Is.GreaterThan(0f));
            Assert.That(repeated, Is.EqualTo(second).Within(0.05f), "Together.");
        }
    }
}
