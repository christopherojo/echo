using Echo.Vfx;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class CoopSynergyVfxTests
    {
        [Test]
        public void EchoSynergyState_SameAttackerDoesNotTrigger()
        {
            var state = new EchoSynergyState();
            int p1 = EchoSynergyState.MakeAttackerId(0, isEcho: false);
            var targetPos = new Vector3(0f, 1f, 3f);

            bool first = state.RegisterHit(101, p1, new Vector3(-1f, 1f, 2f), targetPos, 1.0f, out _);
            bool second = state.RegisterHit(101, p1, new Vector3(1f, 1f, 2f), targetPos, 1.4f, out _);

            Assert.That(first, Is.False);
            Assert.That(second, Is.False);
        }

        [Test]
        public void EchoSynergyState_DistinctPlayerOrEchoWithinWindow_Triggers()
        {
            var state = new EchoSynergyState(windowSeconds: 1.2f, cooldownSeconds: 0.45f);
            int p1 = EchoSynergyState.MakeAttackerId(0, isEcho: false);
            int p1Echo = EchoSynergyState.MakeAttackerId(0, isEcho: true);
            int p2 = EchoSynergyState.MakeAttackerId(1, isEcho: false);
            var posA = new Vector3(-2f, 1f, 0f);
            var posB = new Vector3(2f, 1f, 0f);
            var targetPos = new Vector3(0f, 1f, 2f);

            // Player 1 + Player 2
            Assert.That(state.RegisterHit(201, p1, posA, targetPos, 0.5f, out _), Is.False);
            Assert.That(state.RegisterHit(201, p2, posB, targetPos, 1.6f, out EchoSynergyState.Trigger coopTrigger), Is.True);
            Assert.That(coopTrigger.FirstAttackerPosition, Is.EqualTo(posA));
            Assert.That(coopTrigger.SecondAttackerPosition, Is.EqualTo(posB));
            Assert.That(coopTrigger.TargetPosition, Is.EqualTo(targetPos));

            // Player 1 + Planted Echo (same playerIndex, distinct attacker ID)
            Assert.That(state.RegisterHit(202, p1, posA, targetPos, 2.0f, out _), Is.False);
            Assert.That(state.RegisterHit(202, p1Echo, posB, targetPos, 2.8f, out EchoSynergyState.Trigger echoTrigger), Is.True);
            Assert.That(echoTrigger.FirstAttackerId, Is.EqualTo(p1));
            Assert.That(echoTrigger.SecondAttackerId, Is.EqualTo(p1Echo));
        }

        [Test]
        public void EchoSynergyState_ExpiredWindow_DoesNotTrigger()
        {
            var state = new EchoSynergyState(windowSeconds: 1.2f, cooldownSeconds: 0.45f);
            int p1 = EchoSynergyState.MakeAttackerId(0, isEcho: false);
            int p2 = EchoSynergyState.MakeAttackerId(1, isEcho: false);
            var targetPos = new Vector3(0f, 1f, 2f);

            Assert.That(state.RegisterHit(301, p1, Vector3.left, targetPos, 1.0f, out _), Is.False);
            Assert.That(state.RegisterHit(301, p2, Vector3.right, targetPos, 2.25f, out _), Is.False);
        }

        [Test]
        public void EchoSynergyState_CooldownPreventsSpamAndConsumesPair()
        {
            var state = new EchoSynergyState(windowSeconds: 1.2f, cooldownSeconds: 0.45f);
            int p1 = EchoSynergyState.MakeAttackerId(0, isEcho: false);
            int p2 = EchoSynergyState.MakeAttackerId(1, isEcho: false);
            var targetPos = new Vector3(0f, 1f, 2f);

            Assert.That(state.RegisterHit(401, p1, Vector3.left, targetPos, 1.0f, out _), Is.False);
            Assert.That(state.RegisterHit(401, p2, Vector3.right, targetPos, 1.2f, out _), Is.True);

            // Immediate follow-up pair inside cooldown must not trigger.
            Assert.That(state.RegisterHit(401, p1, Vector3.left, targetPos, 1.3f, out _), Is.False);
            Assert.That(state.RegisterHit(401, p2, Vector3.right, targetPos, 1.5f, out _), Is.False);

            // Fresh pair after cooldown expires triggers cleanly.
            Assert.That(state.RegisterHit(401, p1, Vector3.left, targetPos, 1.7f, out _), Is.False);
            Assert.That(state.RegisterHit(401, p2, Vector3.right, targetPos, 1.8f, out _), Is.True);
        }

        [Test]
        public void EchoSynergyState_UnattributedAttackerIsIgnored()
        {
            var state = new EchoSynergyState();
            int invalid = EchoSynergyState.MakeAttackerId(-1, isEcho: false);
            int p1 = EchoSynergyState.MakeAttackerId(0, isEcho: false);

            Assert.That(invalid, Is.LessThan(0));
            Assert.That(state.RegisterHit(501, invalid, Vector3.left, Vector3.zero, 0.1f, out _), Is.False);
            Assert.That(state.RegisterHit(501, p1, Vector3.right, Vector3.zero, 0.2f, out _), Is.False);
        }

        [Test]
        public void CoopTetherVfx_ComputeAlpha_MatchesThresholdAndBounds()
        {
            const float maxDist = 28f;

            Assert.That(CoopTetherVfx.ComputeAlpha(0f, maxDist), Is.EqualTo(0f));
            Assert.That(CoopTetherVfx.ComputeAlpha(maxDist * 0.5f, maxDist), Is.EqualTo(0f));
            Assert.That(CoopTetherVfx.ComputeAlpha(maxDist * 0.78f, maxDist), Is.EqualTo(0f).Within(1e-5f));

            float a1 = CoopTetherVfx.ComputeAlpha(maxDist * 0.82f, maxDist);
            float a2 = CoopTetherVfx.ComputeAlpha(maxDist * 0.90f, maxDist);
            float a3 = CoopTetherVfx.ComputeAlpha(maxDist * 0.96f, maxDist);
            float aFull = CoopTetherVfx.ComputeAlpha(maxDist, maxDist);
            float aOver = CoopTetherVfx.ComputeAlpha(maxDist * 1.25f, maxDist);

            Assert.That(a1, Is.GreaterThan(0f));
            Assert.That(a2, Is.GreaterThan(a1));
            Assert.That(a3, Is.GreaterThan(a2));
            Assert.That(aFull, Is.GreaterThan(a3));
            Assert.That(aFull, Is.LessThanOrEqualTo(0.5f));
            Assert.That(aOver, Is.EqualTo(aFull).Within(1e-5f));

            // Solo or dead partner always yields 0.
            Assert.That(CoopTetherVfx.ComputeAlpha(maxDist, maxDist, hasTwoLivingPlayers: false), Is.EqualTo(0f));
            Assert.That(CoopTetherVfx.ComputeAlpha(maxDist, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void ReviveRingVfx_ComputeArcAngle_ClampsZeroToFullCircle()
        {
            Assert.That(ReviveRingVfx.ComputeArcAngle(-0.5f), Is.EqualTo(0f));
            Assert.That(ReviveRingVfx.ComputeArcAngle(0f), Is.EqualTo(0f));
            Assert.That(ReviveRingVfx.ComputeArcAngle(0.25f), Is.EqualTo(90f).Within(1e-4f));
            Assert.That(ReviveRingVfx.ComputeArcAngle(0.5f), Is.EqualTo(180f).Within(1e-4f));
            Assert.That(ReviveRingVfx.ComputeArcAngle(1f), Is.EqualTo(360f).Within(1e-4f));
            Assert.That(ReviveRingVfx.ComputeArcAngle(1.8f), Is.EqualTo(360f).Within(1e-4f));
            Assert.That(ReviveRingVfx.ComputeArcAngle(float.NaN), Is.EqualTo(0f));
        }
    }
}
