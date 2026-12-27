using System.Collections.Generic;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The customs machine starts at the origin and faces south (-Z), as in its yard.</summary>
    public class CustomsMachineBrainTests
    {
        const float Step = 1f / 60f;
        const float TurnSpeed = 95f;

        CustomsMachineConfig _config;
        CustomsMachineBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CustomsMachineConfig>();
            _brain = new CustomsMachineBrain(_config, TurnSpeed, Vector3.zero, Vector3.back);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static List<BossTarget> Players(params Vector3[] positions)
        {
            var players = new List<BossTarget>();
            for (int i = 0; i < positions.Length; i++)
            {
                players.Add(new BossTarget(i, positions[i], true));
            }

            return players;
        }

        List<int> Run(float seconds, List<BossTarget> players)
        {
            var struck = new List<int>();
            for (float t = 0f; t < seconds; t += Step)
            {
                struck.AddRange(_brain.Tick(Step, players));
            }

            return struck;
        }

        void WakeUp(List<BossTarget> players)
        {
            _brain.Wake();
            Run(_config.WakeTime + Step, players);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Guarding));
        }

        bool StartPhase(MachinePhase phase, List<BossTarget> players, float limit = 6f)
        {
            for (float t = 0f; t < limit && _brain.Phase != phase; t += Step)
            {
                _brain.Tick(Step, players);
            }

            return _brain.Phase == phase;
        }

        [Test]
        public void SleepsUntilWokenAndHurtsNobodyWhileItGetsUp()
        {
            List<BossTarget> close = Players(new Vector3(0f, 0f, -1.5f));
            Assert.That(Run(5f, close), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Asleep));
            _brain.Wake();
            Assert.That(Run(_config.WakeTime, close), Is.Empty);
        }

        [Test]
        public void TurnsToTheNearestPlayerNoFasterThanItsShieldTurns()
        {
            List<BossTarget> players = Players(new Vector3(11f, 0f, 0f), new Vector3(0f, 0f, 16f));
            WakeUp(players);
            Run(0.4f, players);
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.down), Is.LessThanOrEqualTo(TurnSpeed * 0.45f));
            Run(2f, players);
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.right), Is.LessThan(1f));
        }

        [Test]
        public void StaysOnOnePlayerWhileAPartnerGoesRound_AndPicksAgainAfterAnOpening()
        {
            WakeUp(Players(new Vector3(0f, 0f, -2.6f), new Vector3(1.4f, 0f, -4f)));

            // Player 0 pulls back while still inside KeepRange; partner slips behind the machine.
            List<BossTarget> holding = Players(new Vector3(0f, 0f, -6f), new Vector3(0f, 0f, 2f));
            Run(1.2f, holding);
            Assert.That(_brain.TargetId, Is.EqualTo(0));
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.down), Is.LessThan(1f));

            // Partner stands right behind the machine's current position to ring its back bell.
            Vector3 behindMachine = new Vector3(_brain.Position.x, 0f, _brain.Position.y + 1.8f);
            Vector3 farFront = new Vector3(_brain.Position.x, 0f, _brain.Position.y - 5.5f);
            List<BossTarget> round = Players(farFront, behindMachine);

            Assert.That(_brain.RingBell(), Is.True);
            Run(_config.BellOpenTime + 2.2f, round);
            Assert.That(_brain.TargetId, Is.EqualTo(1), "Whoever opened it from behind is now the nearest.");
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.up), Is.LessThanOrEqualTo(_config.BashAim), "Facing them, or already attacking.");
        }

        [Test]
        public void LetsGoOfAPlayerWhoFallsOrLeaves()
        {
            WakeUp(Players(new Vector3(0f, 0f, -3.5f), new Vector3(5f, 0f, 0f)));
            Run(0.5f, Players(new Vector3(0f, 0f, -_config.KeepRange - 4f), new Vector3(5f, 0f, 0f)));
            Assert.That(_brain.TargetId, Is.EqualTo(1));
            Run(0.5f, new List<BossTarget> { new BossTarget(0, new Vector3(0f, 0f, -5f), true), new BossTarget(1, new Vector3(5f, 0f, 0f), false) });
            Assert.That(_brain.TargetId, Is.EqualTo(0));
        }

        [Test]
        public void ShovesSomeoneCloseInFrontOnceAndOnlyWhenTheShieldLands()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, -2f));
            WakeUp(players);
            Assert.That(StartPhase(MachinePhase.Bashing, players), Is.True);
            Assert.That(Run(_config.BashHitTime - 3f * Step, players), Is.Empty);
            Assert.That(Run(_config.BashTime - _config.BashHitTime, players), Is.EqualTo(new[] { 0 }));
            Assert.That(_brain.LastHitKind, Is.EqualTo(MachineAttackKind.None).Or.EqualTo(MachineAttackKind.Bash));
        }

        [Test]
        public void KeepsItsFacingWhileItShoves()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, -2f));
            WakeUp(players);
            Assert.That(StartPhase(MachinePhase.Bashing, players), Is.True);
            Vector2 facing = _brain.Facing;
            List<BossTarget> aside = Players(new Vector3(2.4f, 0f, -0.4f));
            Assert.That(Run(_config.BashTime - 2f * Step, aside), Is.Empty, "Stepping aside is enough.");
            Assert.That(_brain.Facing, Is.EqualTo(facing));
        }

        [Test]
        public void LeavesPlayersOutsideYardAndReachAlone()
        {
            List<BossTarget> farAway = Players(new Vector3(0f, 0f, -(_config.MaxRoamRadius + _config.BashReach + 3f)));
            WakeUp(farAway);
            Assert.That(Run(6f, farAway), Is.Empty);
            Assert.That(_brain.Bashes, Is.Zero);
            Assert.That(_brain.Position.magnitude, Is.LessThanOrEqualTo(_config.MaxRoamRadius + 0.01f));
        }

        [Test]
        public void ActivelyPursuesTargetAtBriskSpeedAndStopsAtCloseRange()
        {
            _config.ChargeInitialDelay = 10f; // Isolate guarding march from charge.
            List<BossTarget> midRange = Players(new Vector3(0f, 0f, -6.5f));
            WakeUp(midRange);

            Vector2 startPos = _brain.Position;
            Run(0.6f, midRange);
            float traveled = Vector2.Distance(startPos, _brain.Position);
            Assert.That(traveled, Is.GreaterThan(2.0f), "Should briskly march forward toward a mid-range player.");
            Assert.That(_brain.Position.y, Is.LessThan(startPos.y), "Moving south toward target at -Z.");

            // Keep running until it reaches close range — should never overshoot past PursuitStopDistance.
            Run(1.5f, midRange);
            float remaining = Vector2.Distance(_brain.Position, new Vector2(0f, -6.5f));
            Assert.That(remaining, Is.GreaterThanOrEqualTo(_config.PursuitStopDistance - 0.05f));
            Assert.That(_brain.Bashes, Is.GreaterThanOrEqualTo(1), "Closes distance and attacks.");
        }

        [Test]
        public void ClampsPursuitAndChargeStrictlyInsideYardBounds()
        {
            _config.MaxRoamRadius = 7.5f;
            _config.RoamHalfExtents = new Vector2(3.6f, 4.7f);
            _config.ChargeInitialDelay = 0.2f;
            List<BossTarget> edgePlayer = Players(new Vector3(0f, 0f, -9f));
            WakeUp(edgePlayer);

            Run(5f, edgePlayer);
            Assert.That(Mathf.Abs(_brain.Position.x), Is.LessThanOrEqualTo(_config.RoamHalfExtents.x + 0.01f));
            Assert.That(Mathf.Abs(_brain.Position.y), Is.LessThanOrEqualTo(_config.RoamHalfExtents.y + 0.01f));
            Assert.That(_brain.Position.magnitude, Is.LessThanOrEqualTo(_config.MaxRoamRadius + 0.01f));

            // Also verify circular MaxRoamRadius alone when RoamHalfExtents is zero.
            _config.RoamHalfExtents = Vector2.zero;
            _brain.Reset();
            List<BossTarget> diagFar = Players(new Vector3(12f, 0f, -12f));
            WakeUp(diagFar);
            Run(6f, diagFar);
            Assert.That(_brain.Position.magnitude, Is.LessThanOrEqualTo(_config.MaxRoamRadius + 0.01f));
        }

        [Test]
        public void BullRushCharge_WindsUp_ChargesRapidly_SkidsToOvercommittedRecovery_AndIsTooHeavyToParry()
        {
            _config.ChargeInitialDelay = 0.3f;
            _config.MoveSpeed = 0f; // Keep at medium range cleanly for windup verification.
            List<BossTarget> medium = Players(new Vector3(0f, 0f, -6.5f));
            WakeUp(medium);

            Assert.That(StartPhase(MachinePhase.ChargeWindup, medium, 2.5f), Is.True, "Should telegraph bull-rush at medium range.");
            Assert.That(_brain.Charges, Is.EqualTo(1));
            Assert.That(_brain.ChargeLaneLength, Is.GreaterThan(4f));
            Vector2 lockedFacing = _brain.Facing;

            // Dodging sideways during windup does not rotate the locked charge vector.
            List<BossTarget> dodged = Players(new Vector3(3.5f, 0f, -6.5f));
            Run(_config.ChargeWindupTime - 2f * Step, dodged);
            Assert.That(_brain.Facing, Is.EqualTo(lockedFacing), "Charge vector stays locked during windup.");

            // Transitions into fast Charging rush.
            Assert.That(StartPhase(MachinePhase.Charging, dodged, 0.3f), Is.True);
            Vector2 beforeRush = _brain.Position;
            Assert.That(StartPhase(MachinePhase.ChargeRecover, dodged, _config.ChargeDuration + 0.2f), Is.True);
            float rushed = Vector2.Distance(beforeRush, _brain.Position);
            Assert.That(rushed, Is.GreaterThan(5f), "Bull-rush should cover substantial yard ground rapidly.");

            // During ChargeRecover it cannot turn, leaving its rear bell exposed.
            Run(_config.ChargeRecoverTime * 0.6f, Players(new Vector3(0f, 0f, 3f)));
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.ChargeRecover));
            Assert.That(_brain.Facing, Is.EqualTo(lockedFacing), "Overcommitted during skid recovery: cannot turn.");

            // Ringing the rear bell during ChargeRecover immediately opens it.
            Assert.That(_brain.RingBell(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));

            // A second charge hits whoever stays in the lane, and no parry stops it.
            _brain.Reset();
            _config.ChargeInitialDelay = 0.2f;
            List<BossTarget> inLane = Players(new Vector3(0f, 0f, -5.5f));
            WakeUp(inLane);
            Assert.That(StartPhase(MachinePhase.Charging, inLane, 2.5f), Is.True);
            var chargeHits = new List<int>();
            MachineAttackKind hitKind = MachineAttackKind.None;
            for (float t = 0f; t < _config.ChargeDuration + 0.1f && chargeHits.Count == 0; t += Step)
            {
                IReadOnlyList<int> hits = _brain.Tick(Step, inLane);
                if (hits.Count > 0)
                {
                    chargeHits.AddRange(hits);
                    hitKind = _brain.LastHitKind;
                }
            }

            Assert.That(chargeHits, Is.EqualTo(new[] { 0 }));
            Assert.That(hitKind, Is.EqualTo(MachineAttackKind.Charge));
            Assert.That(CustomsMachineBrain.IsTooHeavy(hitKind), Is.True);
        }

        [Test]
        public void EveryBlowIsOneOfThree_AndOnlyTheBashOpensItWhenParried()
        {
            foreach (MachineAttackKind kind in System.Enum.GetValues(typeof(MachineAttackKind)))
            {
                Assert.That(CustomsMachineBrain.ParryOpens(kind) && CustomsMachineBrain.IsTooHeavy(kind), Is.False, $"{kind}: never both.");
                Assert.That(CustomsMachineBrain.ParryOpens(kind), Is.EqualTo(kind == MachineAttackKind.Bash));
            }

            foreach (MachineAttackKind arm in new[] { MachineAttackKind.Jab, MachineAttackKind.Side, MachineAttackKind.Shield })
            {
                Assert.That(CustomsMachineBrain.IsTooHeavy(arm), Is.False, $"{arm}: an arm can be parried.");
            }
        }

        [Test]
        public void TheFirstBashComesAlone_EveryLaterOneBehindAQuickShove()
        {
            _config.SlamEveryNthCloseAttack = 0;
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.1f));
            WakeUp(close);
            Assert.That(StartPhase(MachinePhase.Bashing, close, 3f), Is.True);
            Assert.That(_brain.Jabs, Is.Zero);
            Run(_config.BashTime + Step, close);

            Assert.That(StartPhase(MachinePhase.Jabbing, close, 3f), Is.True);
            Assert.That(_brain.IsLeadShove, Is.True);
            Assert.That(_brain.TimeToJab, Is.GreaterThan(0.55f), "Time for the whole sign.");
            var kinds = new List<MachineAttackKind>();
            for (float t = 0f; t < _config.LeadHitTime + _config.LeadGap + _config.BashHitTime + 0.1f; t += Step)
            {
                if (_brain.Tick(Step, close).Count > 0)
                {
                    kinds.Add(_brain.LastHitKind);
                }
            }

            Assert.That(kinds, Is.EqualTo(new[] { MachineAttackKind.Jab, MachineAttackKind.Bash }));
            Assert.That(_brain.Bashes, Is.EqualTo(2));
        }

        [Test]
        public void WhoeverLeavesAfterTheQuickShove_IsSparedTheBash()
        {
            _config.SlamEveryNthCloseAttack = 0;
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.1f));
            WakeUp(close);
            Assert.That(StartPhase(MachinePhase.Bashing, close, 3f), Is.True);
            Assert.That(StartPhase(MachinePhase.Jabbing, close, 4f), Is.True);
            Run(_config.LeadHitTime + 2f * Step, close);
            Run(_config.LeadGap, Players(new Vector3(0f, 0f, -6.5f)));
            Assert.That(_brain.Phase, Is.Not.EqualTo(MachinePhase.Bashing));
            Assert.That(_brain.Bashes, Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AfterARushThatMetNobody_TheBellCanBeRung_HoweverLatelyItWas(bool dodged)
        {
            _config.MoveSpeed = 0f;
            _config.BellRest = 60f;
            _config.ThrowEveryNthRush = 0;
            List<BossTarget> lane = Players(new Vector3(0f, 0f, -5.5f));
            WakeUp(lane);
            Assert.That(_brain.RingBell(), Is.True);
            Assert.That(StartPhase(MachinePhase.Charging, lane, 12f), Is.True);
            List<BossTarget> stands = dodged ? Players(new Vector3(3.5f, 0f, -5.5f)) : lane;
            Assert.That(StartPhase(MachinePhase.ChargeRecover, stands, 2f), Is.True);
            Assert.That(_brain.RingBell(), Is.EqualTo(dodged));
        }

        [Test]
        public void MissingEverybodyAndRunningIntoSomething_CostsItMore()
        {
            _config.MoveSpeed = 0f;
            _config.RoamHalfExtents = new Vector2(8f, 4f);
            List<BossTarget> lane = Players(new Vector3(0f, 0f, -5f));
            WakeUp(lane);
            Assert.That(StartPhase(MachinePhase.Charging, lane, 6f), Is.True);
            Assert.That(StartPhase(MachinePhase.ChargeRecover, Players(new Vector3(3.5f, 0f, -5f)), 2f), Is.True);
            Assert.That(_brain.ChargeRecover, Is.EqualTo(_config.ChargeRecoverTime + _config.CrashTime));
        }

        [Test]
        public void AlternatesCloseRangeBashWithJumpableRadialShieldSlam()
        {
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.1f));
            WakeUp(close);

            // 1st close attack is a forward Shield Bash.
            Assert.That(StartPhase(MachinePhase.Bashing, close, 3f), Is.True);
            Assert.That(_brain.Bashes, Is.EqualTo(1));
            Assert.That(_brain.Slams, Is.Zero);
            Run(_config.BashTime + Step, close);

            // 2nd close attack alternates to a radial Shield Slam.
            Assert.That(StartPhase(MachinePhase.Slamming, close, 3f), Is.True);
            Assert.That(_brain.Slams, Is.EqualTo(1));
            Assert.That(_brain.TimeToSlam, Is.GreaterThan(0f));

            // Grounded player within SlamRadius is caught (even behind/beside).
            List<BossTarget> groundedBeside = Players(new Vector3(2.5f, 0f, _brain.Position.y));
            List<BossTarget> jumpingBeside = Players(new Vector3(2.5f, _config.SlamJumpClearance + 0.4f, _brain.Position.y));
            Assert.That(_brain.InSlam(groundedBeside[0].Position), Is.True);
            Assert.That(_brain.InSlam(jumpingBeside[0].Position), Is.False, "Jumping clears the radial ground shockwave.");

            var slamHits = new List<int>();
            MachineAttackKind hitKind = MachineAttackKind.None;
            for (float t = 0f; t < _config.SlamTime + 0.1f; t += Step)
            {
                IReadOnlyList<int> hits = _brain.Tick(Step, groundedBeside);
                if (hits.Count > 0)
                {
                    slamHits.AddRange(hits);
                    hitKind = _brain.LastHitKind;
                }
            }

            Assert.That(slamHits, Is.EqualTo(new[] { 0 }));
            Assert.That(hitKind, Is.EqualTo(MachineAttackKind.Slam));
        }

        [Test]
        public void PlantedEchoInFrontBaitsShieldSoPlayerCanFlankRearBell()
        {
            _config.MoveSpeed = 0f;
            List<BossTarget> start = Players(new Vector3(0f, 0f, -3f));
            WakeUp(start);

            // Player plants an Echo in front (Id = EchoIdOffset) and flanks behind the machine.
            var withFrontEcho = new List<BossTarget>
            {
                new BossTarget(0, new Vector3(0f, 0f, 2.2f), true),
                new BossTarget(CustomsMachineBrain.EchoIdOffset, new Vector3(0f, 0f, -2.5f), true),
            };
            Run(0.6f, withFrontEcho);
            Assert.That(_brain.TargetId, Is.EqualTo(CustomsMachineBrain.EchoIdOffset), "Front-planted Echo holds shield gaze.");
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.down), Is.LessThan(5f), "Shield stays turned toward Echo while player flanks.");

            // Player rings the exposed rear bell.
            Assert.That(_brain.RingBell(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));
        }

        [Test]
        public void PlantedEchoBehindDoesNotStealShieldGazeFromPlayerInFront()
        {
            _config.MoveSpeed = 0f;
            List<BossTarget> start = Players(new Vector3(0f, 0f, -3.5f));
            WakeUp(start);

            // Player stands in front while their Echo replays behind the machine to hit the rear bell.
            var withRearEcho = new List<BossTarget>
            {
                new BossTarget(0, new Vector3(0f, 0f, -3.5f), true),
                new BossTarget(CustomsMachineBrain.EchoIdOffset, new Vector3(0f, 0f, 1.8f), true),
            };
            Run(0.6f, withRearEcho);
            Assert.That(_brain.TargetId, Is.EqualTo(0), "Rear Echo should not steal aggro from player in front.");
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.down), Is.LessThan(5f));
        }

        [Test]
        public void ARungBellStopsTheShoveAndOpensIt()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, 1.8f));
            WakeUp(players);
            Assert.That(StartPhase(MachinePhase.Bashing, players), Is.True);
            Assert.That(_brain.RingBell(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));
            Assert.That(_brain.TimeToBash, Is.Zero);
            Assert.That(Run(_config.BellOpenTime - 2f * Step, players), Is.Empty);
            Run(3f * Step, players);
            Assert.That(_brain.Phase, Is.Not.EqualTo(MachinePhase.Open), "And with one of them beside it, it may strike at once.");
        }

        [Test]
        public void TheBellCannotKeepItOpenForever()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, 1.8f));
            WakeUp(players);
            Assert.That(_brain.RingBell(), Is.True);
            Assert.That(_brain.RingBell(), Is.False, "Already open.");
            Run(_config.BellOpenTime + 2f * Step, players);
            Assert.That(_brain.RingBell(), Is.False, "Resting.");
            Run(_config.BellRest, Players(new Vector3(0f, 0f, 6f)));
            Assert.That(_brain.RingBell(), Is.True);
        }

        [Test]
        public void ABrokenShieldOpensItWhateverTheBellDoes()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, 1.8f));
            WakeUp(players);
            _brain.RingBell();
            Run(_config.BellOpenTime + 2f * Step, players);
            _brain.Expose(4f);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));
            Run(3.9f, players);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));
        }

        [Test]
        public void FlankingBehindTriggers360SpinKnockbackAndTopplesOpen()
        {
            _config.MoveSpeed = 0f;
            _config.SpinFlankTriggerTime = 0.5f;
            _config.SpinWindupTime = 0.4f;
            _config.SpinDuration = 0.45f;
            _config.ToppleDuration = 2.0f;
            // Machine faces south (-Z), so player at +Z is directly behind it while another player in front keeps its gaze south.
            List<BossTarget> flanked = Players(new Vector3(0f, 0f, -3.5f), new Vector3(0f, 0f, 2.2f));
            WakeUp(flanked);

            Assert.That(StartPhase(MachinePhase.SpinWindup, flanked, 2.5f), Is.True, "Staying behind it winds up the 360° shield spin.");
            Assert.That(_brain.Spins, Is.EqualTo(1));
            Assert.That(_brain.TimeToSpin, Is.GreaterThan(0f));

            Assert.That(StartPhase(MachinePhase.Spinning, flanked, 1.0f), Is.True, "Launches full 360° shield sweep.");
            var spinHits = new List<int>();
            MachineAttackKind hitKind = MachineAttackKind.None;
            bool toppled = false;
            for (float t = 0f; t < _config.SpinDuration + 0.1f && !toppled; t += Step)
            {
                IReadOnlyList<int> hits = _brain.Tick(Step, flanked);
                if (hits.Count > 0)
                {
                    spinHits.AddRange(hits);
                    hitKind = _brain.LastHitKind;
                }

                if (_brain.ToppleStartedThisTick)
                {
                    toppled = true;
                }
            }

            Assert.That(spinHits, Does.Contain(1), "360° spin catches the flanker behind it.");
            Assert.That(hitKind, Is.EqualTo(MachineAttackKind.Spin));
            Assert.That(toppled, Is.True, "Loses balance and topples over after spinning.");
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Toppled));
            Assert.That(_brain.IsOpenForDamage, Is.True, "Toppled window is completely open to damage.");

            // Recovers back into Guarding after ToppleDuration.
            Run(_config.ToppleDuration + 2f * Step, flanked);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Guarding));
        }

        [Test]
        public void StaysDownAndResetsWhole()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, -5f));
            WakeUp(players);
            Run(0.8f, players);
            Assert.That(_brain.Position, Is.Not.EqualTo(Vector2.zero), "Moved away from post before defeat.");

            _brain.Defeat();
            Assert.That(Run(5f, players), Is.Empty);
            _brain.Expose(4f);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Down));

            _brain.Reset();
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Asleep));
            Assert.That(_brain.Facing, Is.EqualTo(Vector2.down));
            Assert.That(_brain.Position, Is.EqualTo(Vector2.zero), "Reset returns it to its starting post.");
        }
    }
}
