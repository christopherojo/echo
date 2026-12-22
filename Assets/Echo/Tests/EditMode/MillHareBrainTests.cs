using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class MillHareBrainTests
    {
        static readonly Vector3 Centre = new Vector3(13f, 0f, 208f);
        static readonly Vector3 Home = new Vector3(13f, 0f, 210f);
        const float Dt = 1f / 120f;

        MillHareConfig _config;
        MillHareBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<MillHareConfig>();
            _brain = new MillHareBrain(_config, Centre, Home, Vector3.back);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static HareTarget[] At(params Vector3[] positions) =>
            positions.Select((p, i) => new HareTarget(i, p, true)).ToArray();

        /// <summary>Ticks until the condition holds; returns every event on the way.</summary>
        List<HareEvent> RunUntil(System.Func<bool> condition, HareTarget[] players, float maxSeconds = 10f)
        {
            var events = new List<HareEvent>();
            for (float t = 0f; t < maxSeconds && !condition(); t += Dt)
            {
                events.AddRange(_brain.Tick(Dt, players));
            }

            Assert.That(condition(), Is.True, "Condition reached.");
            return events;
        }

        List<HareEvent> Run(float seconds, HareTarget[] players)
        {
            var events = new List<HareEvent>();
            for (float t = 0f; t < seconds; t += Dt)
            {
                events.AddRange(_brain.Tick(Dt, players));
            }

            return events;
        }

        /// <summary>Through one full leap, from the start of a Tell to the start of the Recover.</summary>
        List<HareEvent> OneLeap(HareTarget[] players)
        {
            RunUntil(() => _brain.Phase == HarePhase.Tell, players);
            return RunUntil(() => _brain.Phase == HarePhase.Recover, players);
        }

        [Test]
        public void Dormant_UntilBegun_ThenTheFirstAttackIsTheLeap_EvenWithAPlayerRightBehind()
        {
            HareTarget[] players = At(Home + Vector3.forward * 1f); // behind: the Hare faces back (south)
            Assert.That(_brain.Tick(1f, players), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Dormant));

            _brain.Begin();
            RunUntil(() => _brain.Phase != HarePhase.Idle, players);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Tell), "Every attempt starts with the leap.");
        }

        [Test]
        public void Tell_MarkerShowsAtOnce_FollowsUntilTheLock_ThenStays()
        {
            var target = new Vector3(10f, 0f, 205f);
            _brain.Begin();
            RunUntil(() => _brain.Phase == HarePhase.Tell, At(target));
            Assert.That(_brain.MarkerVisible, Is.True, "Shown immediately as the ears fold.");
            Assert.That(_brain.MarkerCentre, Is.EqualTo(target));

            var moved = new Vector3(12f, 0f, 204f);
            Run(0.3f, At(moved));
            Assert.That(_brain.TargetLocked, Is.False);
            Assert.That(_brain.MarkerCentre, Is.EqualTo(moved), "Follows before the lock.");

            RunUntil(() => _brain.TargetLocked, At(moved));
            Assert.That(_brain.PhaseTime, Is.EqualTo(0.7f).Within(Dt * 1.5f), "Locks at 0.7 s.");
            Run(0.2f, At(new Vector3(16f, 0f, 212f)));
            Assert.That(_brain.MarkerCentre, Is.EqualTo(moved), "Locked: running away doesn't drag it.");
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Tell));
            RunUntil(() => _brain.Phase == HarePhase.Leap, At(moved));
            Assert.That(_brain.Leaps, Is.EqualTo(1));
        }

        [Test]
        public void Target_IsClampedInsideTheCourt()
        {
            var outside = Centre + Vector3.right * 20f;
            _brain.Begin();
            RunUntil(() => _brain.Phase == HarePhase.Tell, At(outside));
            float limit = _config.ArenaRadius - _config.ArenaMargin;
            Assert.That(Vector3.Distance(_brain.MarkerCentre, Centre), Is.EqualTo(limit).Within(0.001f));
            Assert.That(limit + _config.LandingRadius, Is.LessThanOrEqualTo(_config.ArenaRadius + 1.01f), "The warning stays on the floor.");
        }

        [Test]
        public void Leap_ArcsOver0_8s_AndHitsEachPlayerInsideOnce_AtTouchdown()
        {
            var a = new Vector3(13f, 0f, 204f);
            var b = a + Vector3.right * (_config.LandingRadius - 0.05f);
            var outside = a + Vector3.left * (_config.LandingRadius + 0.05f);
            HareTarget[] players = { new HareTarget(0, a, true), new HareTarget(1, b, true), new HareTarget(2, outside, true) };
            _brain.Begin();
            RunUntil(() => _brain.Phase == HarePhase.Leap, players);

            Run(_config.LeapDuration * 0.5f, players);
            Assert.That(_brain.Height, Is.GreaterThan(_config.LeapHeight * 0.9f), "Peak mid-flight.");

            List<HareEvent> events = RunUntil(() => _brain.Phase == HarePhase.Recover, players);
            List<HareEvent> landings = events.Where(e => e.Kind == HareEventKind.Landing).ToList();
            Assert.That(landings.Count, Is.EqualTo(1), "One landing.");
            Assert.That(landings[0].Hits, Is.EquivalentTo(new[] { 0, 1 }), "Both players inside; not the one outside.");
            Assert.That(_brain.Height, Is.EqualTo(0f));
        }

        [Test]
        public void Dodging_ClearBeforeTouchdown_TakesNoHit()
        {
            var spot = new Vector3(13f, 0f, 204f);
            _brain.Begin();
            RunUntil(() => _brain.TargetLocked, At(spot));
            var clear = spot + Vector3.right * (_config.LandingRadius + 0.5f);
            List<HareEvent> events = RunUntil(() => _brain.Phase == HarePhase.Recover, At(clear));
            Assert.That(events.Single(e => e.Kind == HareEventKind.Landing).Hits, Is.Empty);
        }

        [Test]
        public void Recovery_IsSafe_FullLength_EvenWithAPlayerBehind()
        {
            var spot = new Vector3(13f, 0f, 204f);
            _brain.Begin();
            OneLeap(At(spot));
            // The Hare landed facing south (toward the target). Stand right behind it.
            HareTarget[] behind = At(_brain.Position - _brain.Facing * 1.5f);
            List<HareEvent> events = Run(_config.RecoverDuration - 0.05f, behind);
            Assert.That(events, Is.Empty, "Nothing resolves during recovery.");
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Recover));
        }

        [Test]
        public void BackKick_AfterRecovery_HitsOnlyInsideTheRearCone_AtFrame22()
        {
            var spot = new Vector3(13f, 0f, 204f);
            _brain.Begin();
            OneLeap(At(spot));
            Vector3 back = -_brain.Facing;
            Vector3 hare = _brain.Position;
            Vector3 Rotate(float degrees) => Quaternion.Euler(0f, degrees, 0f) * back;
            HareTarget[] players =
            {
                new HareTarget(0, hare + Rotate(40f) * 2.5f, true),            // inside the cone
                new HareTarget(1, hare + Rotate(50f) * 2f, true),              // just outside the cone (flank)
                new HareTarget(2, hare + back * (_config.KickRange + 0.1f), true), // just out of range
            };

            RunUntil(() => _brain.Phase != HarePhase.Recover, players);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.BackKick));
            Vector3 lockedFacing = _brain.Facing;
            Assert.That(_brain.KickWarningVisible, Is.True);

            List<HareEvent> beforeHit = Run(_config.KickHitTime - 0.05f, players);
            Assert.That(beforeHit, Is.Empty);
            List<HareEvent> events = RunUntil(() => _brain.Phase == HarePhase.Idle, players);
            HareEvent kick = events.Single(e => e.Kind == HareEventKind.Kick);
            Assert.That(kick.Hits, Is.EquivalentTo(new[] { 0 }), "Cone and range edges respected; flanks safe.");
            Assert.That(_brain.Facing, Is.EqualTo(lockedFacing), "Facing locked for the kick.");
        }

        [Test]
        public void BackKick_LeavingBeforeFrame22_Misses_AndAnotherKickNeedsALeapFirst()
        {
            var spot = new Vector3(13f, 0f, 204f);
            _brain.Begin();
            OneLeap(At(spot));
            HareTarget[] behind = At(_brain.Position - _brain.Facing * 1.5f);
            RunUntil(() => _brain.Phase == HarePhase.BackKick, behind);

            HareTarget[] gone = At(_brain.Position + _brain.Facing * 4f);
            List<HareEvent> events = RunUntil(() => _brain.Phase == HarePhase.Idle, gone);
            Assert.That(events.Single(e => e.Kind == HareEventKind.Kick).Hits, Is.Empty);

            // Standing behind again: the next attack is still a leap.
            RunUntil(() => _brain.Phase != HarePhase.Idle, At(_brain.Position - _brain.Facing * 1.5f));
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Tell));
            Assert.That(_brain.Kicks, Is.EqualTo(1));
        }

        [Test]
        public void Echo_BelowHalf_EverySecondLeap_RepeatsTheImpactAfterTheDelay_WithLongerRecovery()
        {
            var spot = new Vector3(13f, 0f, 204f);
            _brain.Begin();
            _brain.BelowHalf = true;

            List<HareEvent> first = OneLeap(At(spot));
            Assert.That(first.Any(e => e.Kind == HareEventKind.EchoPlaced), Is.False, "First leap below half: no echo.");
            Assert.That(_brain.RecoverLength, Is.EqualTo(_config.RecoverDuration));

            // Keep away from the Hare's back so it never kicks.
            List<HareEvent> second = OneLeap(At(spot));
            Assert.That(second.Count(e => e.Kind == HareEventKind.EchoPlaced), Is.EqualTo(1));
            Assert.That(_brain.EchoPending, Is.True);
            Assert.That(_brain.EchoCentre, Is.EqualTo(_brain.Position), "Same centre as the real landing.");
            Assert.That(_brain.RecoverLength, Is.EqualTo(_config.RecoverDuration + _config.EchoRecoveryBonus).Within(0.0001f));

            List<HareEvent> waiting = Run(_config.EchoDelay - 0.05f, At(spot));
            Assert.That(waiting.Any(e => e.Kind == HareEventKind.EchoImpact), Is.False);
            List<HareEvent> impact = Run(0.1f, At(spot));
            Assert.That(impact.Single(e => e.Kind == HareEventKind.EchoImpact).Hits, Is.EquivalentTo(new[] { 0 }));
            Assert.That(_brain.Leaps, Is.EqualTo(2), "No second real jump.");
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Recover), "The impact happens inside the longer recovery.");
        }

        [Test]
        public void Echo_LeavingBeforeItRepeats_IsSafe()
        {
            var spot = new Vector3(13f, 0f, 204f);
            _brain.Begin();
            _brain.BelowHalf = true;
            OneLeap(At(spot));
            OneLeap(At(spot));
            Assume.That(_brain.EchoPending, Is.True);
            List<HareEvent> events = Run(_config.EchoDelay + 0.1f, At(spot + Vector3.right * 4f));
            Assert.That(events.Single(e => e.Kind == HareEventKind.EchoImpact).Hits, Is.Empty);
        }

        [Test]
        public void Defeat_WithAnEchoPending_CancelsIt_AndNothingHitsAfterwards()
        {
            var spot = new Vector3(13f, 0f, 204f);
            _brain.Begin();
            _brain.BelowHalf = true;
            OneLeap(At(spot));
            OneLeap(At(spot));
            Assume.That(_brain.EchoPending, Is.True);

            _brain.Defeat();
            Assert.That(_brain.EchoPending, Is.False);
            Assert.That(_brain.MarkerVisible, Is.False);
            Assert.That(Run(5f, At(spot)), Is.Empty, "No hit after defeat.");
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Defeated));
        }

        [Test]
        public void Reset_ClearsEverything_BackToDormantAtHome()
        {
            _brain.Begin();
            _brain.BelowHalf = true;
            OneLeap(At(new Vector3(13f, 0f, 204f)));
            _brain.Reset();
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Dormant));
            Assert.That(_brain.Position, Is.EqualTo(Home));
            Assert.That(_brain.EchoPending, Is.False);
            Assert.That(_brain.Leaps, Is.EqualTo(0));
            Assert.That(_brain.BelowHalf, Is.False);
            Assert.That(_brain.Tick(1f, At(Home)), Is.Empty);
        }

        [Test]
        public void CoOp_TargetsTakeTurns_AndTheDeadAreIgnored()
        {
            var a = new Vector3(10f, 0f, 204f);
            var b = new Vector3(16f, 0f, 212f);
            HareTarget[] both = { new HareTarget(0, a, true), new HareTarget(1, b, true) };
            _brain.Begin();
            RunUntil(() => _brain.Phase == HarePhase.Tell, both);
            Assert.That(_brain.MarkerCentre, Is.EqualTo(a));
            RunUntil(() => _brain.Phase == HarePhase.Recover, both);
            RunUntil(() => _brain.Phase == HarePhase.Tell, both);
            Assert.That(_brain.MarkerCentre, Is.EqualTo(_brain.ClampToCourt(b)), "Then the other player.");

            HareTarget[] oneDead = { new HareTarget(0, a, false), new HareTarget(1, b, true) };
            RunUntil(() => _brain.Phase == HarePhase.Recover, oneDead);
            RunUntil(() => _brain.Phase == HarePhase.Tell, oneDead);
            Assert.That(_brain.MarkerCentre, Is.EqualTo(_brain.ClampToCourt(b)));
            List<HareEvent> events = RunUntil(() => _brain.Phase == HarePhase.Recover, oneDead);
            Assert.That(events.Single(e => e.Kind == HareEventKind.Landing).Hits, Has.No.Member(0), "The dead are never hit.");
        }

        // ---- First War Front ---------------------------------------------------------------------------------------

        static ChargeBand Band(float delay) => new ChargeBand(238f, 3f, 5f, 21f, delay, 4.8f, 1.2f, 1.6f, 2.4f);

        [Test]
        public void ChargeBand_SpearsRiseBeforeMotion_ThenCrosses_ThenRests()
        {
            ChargeBand band = Band(0f);
            Assert.That(band.PhaseAt(0.5f), Is.EqualTo(ChargePhase.Warning));
            Assert.That(band.FormationX(1.1f), Is.EqualTo(5f), "No motion during the warning.");
            Assert.That(band.PhaseAt(1.3f), Is.EqualTo(ChargePhase.Crossing));
            Assert.That(band.FormationX(2.0f), Is.EqualTo(13f).Within(0.01f), "Halfway at mid-crossing.");
            Assert.That(band.PhaseAt(3.0f), Is.EqualTo(ChargePhase.Waiting));
            Assert.That(band.PhaseAt(4.8f + 0.5f), Is.EqualTo(ChargePhase.Warning), "Repeats every cycle.");
            Assert.That(band.CycleIndex(4.8f + 0.5f), Is.EqualTo(1));
        }

        [Test]
        public void ChargeBand_OnlyTheMovingFormationHits_AndTheGroundBetweenStripsIsSafe()
        {
            ChargeBand near = Band(0f);
            ChargeBand far = new ChargeBand(250f, 3f, 21f, 5f, 2.4f, 4.8f, 1.2f, 1.6f, 2.4f);
            var inStrip = new Vector3(13f, 0f, 238f);
            Assert.That(near.Strikes(0.6f, new Vector3(5f, 0f, 238f), 0.4f), Is.False, "Raised spears don't hit.");
            Assert.That(near.Strikes(2.0f, inStrip, 0.4f), Is.True, "The formation passing through hits.");
            Assert.That(near.Strikes(3.5f, inStrip, 0.4f), Is.False, "At rest on the far side: harmless.");

            for (float z = 240.3f; z <= 247.7f; z += 0.5f)
            {
                var between = new Vector3(13f, 0f, z);
                Assert.That(near.IsClearOf(between, 0.4f) && far.IsClearOf(between, 0.4f), Is.True, $"Safe ground at Z {z}.");
                for (float t = 0f; t < 9.6f; t += 0.05f)
                {
                    Assert.That(near.Strikes(t, between, 0.4f) || far.Strikes(t, between, 0.4f), Is.False);
                }
            }
        }

        [Test]
        public void ChargeBand_TheSecondStripIsOffset_SoBothNeverChargeTogether()
        {
            ChargeBand near = Band(0f);
            ChargeBand far = new ChargeBand(250f, 3f, 21f, 5f, 2.4f, 4.8f, 1.2f, 1.6f, 2.4f);
            for (float t = 0f; t < 20f; t += 0.05f)
            {
                bool both = near.PhaseAt(t) == ChargePhase.Crossing && far.PhaseAt(t) == ChargePhase.Crossing;
                Assert.That(both, Is.False, $"At {t:F2} s.");
            }
        }
    }
}
