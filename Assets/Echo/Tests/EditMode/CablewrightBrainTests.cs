using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Cablewright's fight without a scene: what each move does to whom, and what the pin in the ground is good for.</summary>
    public class CablewrightBrainTests
    {
        const float Dt = 1f / 60f;
        const float Radius = 16f;

        CablewrightConfig _config;
        CablewrightBrain _brain;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<WrightStrike> _strikes = new List<WrightStrike>();
        readonly List<WrightEvent> _events = new List<WrightEvent>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CablewrightConfig>();
            Make(7);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        void Make(int seed)
        {
            _brain = new CablewrightBrain(_config, Vector2.zero, Radius, new Vector2(0f, 9f), Vector2.down, seed);
            _targets.Clear();
            _strikes.Clear();
            _events.Clear();
        }

        void Stand(params Vector3[] at)
        {
            _targets.Clear();
            for (int i = 0; i < at.Length; i++)
            {
                _targets.Add(new BossTarget(i, at[i], true));
            }
        }

        void Step()
        {
            _strikes.AddRange(_brain.Tick(Dt, _targets));
            _events.AddRange(_brain.Events);
        }

        void Run(float seconds, Action each = null)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                each?.Invoke();
                Step();
            }
        }

        void Until(Func<bool> done, float most, string what, Action each = null)
        {
            for (float t = 0f; t < most; t += Dt)
            {
                if (done())
                {
                    return;
                }

                each?.Invoke();
                Step();
            }

            Assert.Fail($"{what}: not within {most} s (in {_brain.Phase})");
        }

        void ToStage(int stage)
        {
            _brain.HealthLeft = stage == 0 ? 1f : _config.Stages[stage - 1] - 0.01f;
            _brain.Begin();
        }

        /// <summary>Everybody is somewhere the line can't reach.</summary>
        void Fly()
        {
            for (int i = 0; i < _targets.Count; i++)
            {
                Vector3 at = _targets[i].Position;
                _targets[i] = new BossTarget(i, new Vector3(at.x, 5f, at.z), true);
            }
        }

        void ToStuck(int stage = 0)
        {
            ToStage(stage);
            Until(() => _brain.Pins[0].Holds && (stage < 2 || _brain.Pins[1].Holds), 12f, "Its pins stick");
        }

        // ---- the pin --------------------------------------------------------------------------------------------------------

        [Test]
        public void BeforeTheFight_ItStandsAtItsPost_AndHurtsNobody()
        {
            Stand(new Vector3(0f, 0f, 8f));
            Run(5f);
            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Waiting));
            Assert.That(_brain.Position, Is.EqualTo(new Vector2(0f, 9f)));
            Assert.That(_strikes, Is.Empty);
        }

        [Test]
        public void AThrow_HitsWhoeverStands_AndSticksBehindThem()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStuck();
            Assert.That(_strikes.Select(strike => strike.Blow), Is.EqualTo(new[] { WrightBlow.Pin }), "Once, and by the pin.");
            Assert.That(Vector2.Distance(_brain.Position, _brain.Pins[0].Position), Is.GreaterThan(_config.PinLeast - 0.01f));
            Assert.That(_events.Count(one => one == WrightEvent.Stuck), Is.EqualTo(1));
        }

        [Test]
        public void AThrow_MissesWhoeverStepsAside_AfterItIsLocked()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => _brain.Phase == WrightPhase.Cast && _brain.PhaseTime > _config.Cast.Lock, 9f, "It is about to throw");
            Vector2 way = _brain.Facing;
            Stand(new Vector3(way.y * 2.2f, 0f, -way.x * 2.2f));
            Until(() => _brain.Pins[0].Holds, 2f, "It sticks");
            Assert.That(_strikes, Is.Empty);
        }

        [Test]
        public void ItAlwaysThrowsInsideItsGround([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            Make(seed);
            float turn = seed * 60f * Mathf.Deg2Rad;
            Stand(new Vector3(Mathf.Cos(turn) * 15.5f, 0f, Mathf.Sin(turn) * 15.5f));
            ToStage(2);
            Run(60f, () =>
            {
                Assert.That(_brain.Position.magnitude, Is.LessThan(Radius - _config.EdgeSelf + 0.01f), () => $"in {_brain.Phase}");
                foreach (WrightPin pin in _brain.Pins)
                {
                    Assert.That(!pin.Holds || pin.Position.magnitude < Radius - 1.5f, Is.True, () => $"A pin at {pin.Position}");
                }
            });
        }

        [Test]
        public void HammeredHome_ThePinHoldsIt_AndEveryBlowCountsMore()
        {
            Stand(new Vector3(0f, 0f, 0f));
            Assert.That(_brain.Share, Is.EqualTo(_config.ArmouredShare), "Wound in, it is armoured.");
            ToStuck();
            Assert.That(_brain.Share, Is.EqualTo(1f), "With the line out it is bare.");
            for (int i = 0; i < _config.NotchesAlone - 1; i++)
            {
                Assert.That(_brain.Hammer(0, heavy: false), Is.True);
            }

            Assert.That(_brain.IsOpen, Is.False, "One blow is still wanting.");
            _brain.Hammer(0, heavy: false);
            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Nailed));
            Assert.That(_brain.Share, Is.EqualTo(_config.OpenShare));
            Assert.That(_brain.Hammer(0, heavy: true), Is.False, "It goes in no deeper.");
            Fly();
            Vector2 at = _brain.Position;
            Run(_config.NailedTime - 0.1f);
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Position, Is.EqualTo(at));
            Until(() => !_brain.Pins[0].IsOut, 4f, "Then it tears it out and hauls it home");
            Assert.That(_brain.Share, Is.EqualTo(_config.ArmouredShare));
        }

        [Test]
        public void AHeavyBlow_DrivesItTwiceAsDeep()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStuck();
            _brain.Hammer(0, heavy: true);
            Assert.That(_brain.Pins[0].Notches, Is.EqualTo(2));
        }

        [Test]
        public void AgainstTwo_ItTakesMoreBlows()
        {
            _brain.Together = true;
            Stand(new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f));
            ToStuck();
            Assert.That(_brain.Pins[0].Needed, Is.EqualTo(_config.NotchesTogether));
        }

        [Test]
        public void ANailedPin_IsNoStrongerThanOne_InTheLastStage_ForTwo([Values(false, true)] bool two)
        {
            _brain.Together = two;
            Stand(new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 0f));
            ToStuck(stage: 2);
            Until(() => _brain.Pins[0].Holds && _brain.Pins[1].Holds, 2f, "Both stick");
            while (_brain.Pins[0].State == PinState.Stuck)
            {
                _brain.Hammer(0, heavy: true);
            }

            Assert.That(_brain.IsOpen, Is.EqualTo(!two), "Alone one is enough, two must nail both.");
            if (two)
            {
                while (_brain.Pins[1].State == PinState.Stuck)
                {
                    _brain.Hammer(1, heavy: true);
                }

                Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Nailed));
                Assert.That(_brain.OpenLength, Is.EqualTo(_config.NailedTwiceTime));
            }
        }

        [Test]
        public void ParriedItReels_AndHasItsPinBack()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => _strikes.Count > 0, 9f, "The pin comes");
            Assert.That(_brain.TimeToParry, Is.LessThan(0.2f).Or.EqualTo(float.MaxValue));
            _brain.Parried();
            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Reel));
            Assert.That(_brain.Pins.Any(pin => pin.IsOut), Is.False);
            Run(_config.ParryOpenTime + 0.1f);
            Assert.That(_brain.IsOpen, Is.False);
        }

        [Test]
        public void AParriedCuff_IsOnlyStopped()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => _brain.Phase == WrightPhase.Cuff, 20f, "It cuffs", () => Stand(new Vector3(_brain.Position.x, 0f, _brain.Position.y - 1.6f)));
            _strikes.Clear();
            Until(() => _strikes.Count > 0, 3f, "It lands", () => Stand(new Vector3(_brain.Position.x + _brain.Facing.x * 1.6f, 0f, _brain.Position.y + _brain.Facing.y * 1.6f)));
            Assert.That(_brain.Parried(), Is.False);
            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Cuff));
            Assert.That(_brain.IsOpen, Is.False);
        }

        [Test]
        public void WhatNoBladeHolds_IsTold_AndNeverTogetherWithAParry()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(2);
            var told = new HashSet<WrightPhase>();
            for (float t = 0f; t < 60f; t += Dt)
            {
                Run(Dt);
                if (_brain.TimeToHeavy(_targets[0], out _) > 0f)
                {
                    told.Add(_brain.Phase);
                    Assert.That(_brain.TimeToParry, Is.EqualTo(float.MaxValue), _brain.Phase.ToString());
                }
            }

            Assert.That(told, Does.Contain(WrightPhase.Round));
            Assert.That(told, Is.SubsetOf(new[] { WrightPhase.Round, WrightPhase.Zip, WrightPhase.Shove }));
        }

        [Test]
        public void TheGlintsTime_RunsDownToTheBlow()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => _brain.Phase == WrightPhase.Cast, 9f, "It throws");
            float told = _brain.TimeToParry, ran = 0f;
            Until(() => _strikes.Count > 0, 4f, "It lands", () => ran += Dt);
            Assert.That(ran, Is.EqualTo(told).Within(0.12f));
        }

        [Test]
        public void TheRedSignsTime_RunsDownToTheLine([Values(0, 1, 2)] int stage)
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStuck(stage);
            Until(() => _brain.Phase == WrightPhase.Round, 20f, "It runs");
            // Behind the way it runs, so that the line has to come round to them.
            Vector2 pin = _brain.Pins[_brain.Hub].Position, off = (_brain.Position - pin).normalized;
            Vector2 at = pin + new Vector2(-off.y, off.x) * (_brain.RoundWay * 3f);
            Stand(new Vector3(at.x, 0f, at.y));
            _strikes.Clear();
            float told = -1f, ran = 0f;
            int line = -1;
            Until(() => _strikes.Count > 0, 6f, "The line comes", () =>
            {
                if (told < 0f)
                {
                    told = _brain.TimeToHeavy(_targets[0], out line);
                }
                else
                {
                    ran += Dt;
                }
            });
            Assert.That(told, Is.GreaterThan(0.6f), "Long enough for the whole sign");
            Assert.That(line, Is.EqualTo(_strikes[0].Pin));
            Assert.That(_strikes[0].Blow, Is.EqualTo(WrightBlow.Line));
            Assert.That(ran, Is.EqualTo(told).Within(0.06f));
        }

        [Test]
        public void TheRedSignsTime_RunsDownToTheFlight_AndIsNotForWhoeverStandsAside()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStuck();
            Vector2 pin = _brain.Pins[0].Position;
            Stand(new Vector3(pin.x, 0f, pin.y));
            Until(() => _brain.Phase == WrightPhase.Zip, 12f, "It flies along its line");
            Step();
            _strikes.Clear();
            Vector2 way = (pin - _brain.Position).normalized;
            var aside = new Vector3(pin.x + way.y * 3f, 0f, pin.y - way.x * 3f);
            Assert.That(_brain.TimeToHeavy(new BossTarget(5, aside, true), out _), Is.LessThan(0f));
            float told = _brain.TimeToHeavy(_targets[0], out int line), ran = 0f;
            Until(() => _strikes.Count > 0, 4f, "It is there", () => ran += Dt);
            Assert.That(line, Is.EqualTo(-1));
            Assert.That(ran, Is.EqualTo(told).Within(0.06f));
        }

        // ---- the line -------------------------------------------------------------------------------------------------------

        [Test]
        public void TheRound_MowsWhoeverStandsAtThePin_AndNotWhoeverIsInTheAir([Values(false, true)] bool inTheAir)
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStuck();
            Vector2 pin = _brain.Pins[0].Position;
            Stand(new Vector3(pin.x + 1f, inTheAir ? 0.8f : 0f, pin.y));
            _strikes.Clear();
            Until(() => _brain.Phase == WrightPhase.Round, 3f, "It runs");
            Until(() => _brain.Phase != WrightPhase.Round, 9f, "Once round");
            int byLine = _strikes.Count(strike => strike.Blow == WrightBlow.Line);
            Assert.That(byLine, inTheAir ? Is.Zero : Is.InRange(1, 2));
        }

        [Test]
        public void TheRound_GoesFurtherWithEachStage([Values(0, 1, 2)] int stage)
        {
            Stand(new Vector3(0f, 5f, 0f));
            ToStuck(stage);
            Until(() => _brain.Phase == WrightPhase.Round, 9f, "It runs");
            float turned = 0f;
            Vector2 was = _brain.Position - _brain.Pins[_brain.Hub].Position;
            Until(() => _brain.Phase != WrightPhase.Round, 9f, "Round", () =>
            {
                Vector2 now = _brain.Position - _brain.Pins[_brain.Hub].Position;
                turned += Vector2.Angle(was, now);
                was = now;
            });
            Assert.That(turned, Is.GreaterThan(_config.RoundTurn[0] - 8f));
            Assert.That(turned, Is.LessThan(_config.RoundTurn[stage] + 90f));
        }

        [Test]
        public void ARipple_ThrowsTheOneAtThePin_AndNotTheOneBesideTheLine()
        {
            Stand(new Vector3(0f, 5f, 0f));
            ToStuck(stage: 1);
            Until(() => _brain.Phase == WrightPhase.Ripple, 12f, "It whips the line");
            Vector2 pin = _brain.Pins[0].Position, way = (pin - _brain.Position).normalized;
            Vector2 half = Vector2.Lerp(_brain.Position, pin, 0.5f) + new Vector2(way.y, -way.x) * 2.5f;
            Stand(new Vector3(pin.x, 0f, pin.y), new Vector3(half.x, 0f, half.y));
            _strikes.Clear();
            Until(() => _brain.Phase != WrightPhase.Ripple && _brain.Humps.Count == 0, 3f, "The hump has burst");
            Assert.That(_strikes.Where(strike => strike.Blow == WrightBlow.Ripple).Select(strike => strike.Id), Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void Swept_SeesALineThatJumpedOverSomebody()
        {
            Vector2 end = Vector2.zero, before = new Vector2(8f, -1f), now = new Vector2(8f, 1f);
            Assert.That(CablewrightBrain.Swept(new Vector2(5f, 0f), end, before, now, 0.1f), Is.True);
            Assert.That(CablewrightBrain.Swept(new Vector2(-5f, 0f), end, before, now, 0.1f), Is.False, "Behind the pin.");
            Assert.That(CablewrightBrain.Swept(new Vector2(9f, 0f), end, before, now, 0.1f), Is.False, "Past its thrower.");
            Assert.That(CablewrightBrain.Swept(new Vector2(5f, 3f), end, before, now, 0.1f), Is.False);
        }

        [Test]
        public void WithSomebodyAtThePin_ItFliesThere_AndTearsItOut()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStuck();
            Vector2 pin = _brain.Pins[0].Position;
            Stand(new Vector3(pin.x, 0f, pin.y));
            Until(() => _brain.Phase == WrightPhase.Zip, 12f, "It flies along its line");
            _strikes.Clear();
            Until(() => _brain.Phase != WrightPhase.Zip, 4f, "It is there");
            Assert.That(_strikes.Any(strike => strike.Blow == WrightBlow.Body), Is.True);
            Assert.That(Vector2.Distance(_brain.Position, pin), Is.LessThan(1.2f));
            Assert.That(_brain.Pins[0].IsOut, Is.False);
        }

        [Test]
        public void WithNobodyThere_ItHaulsThePinHome()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStuck();
            Until(() => _brain.Phase == WrightPhase.Haul, 20f, "It hauls", () =>
            {
                Vector2 away = _brain.Position - _brain.Pins[0].Position;
                Vector2 at = _brain.Position + away.normalized * 4f;
                Stand(new Vector3(at.x, 5f, at.y));
            });
            Until(() => !_brain.Pins[0].IsOut, 4f, "Home");
        }

        // ---- close by -------------------------------------------------------------------------------------------------------

        [Test]
        public void WhoeverIsClose_IsCuffed_ButNotForever()
        {
            var seen = new List<WrightPhase>();
            Stand(new Vector3(0f, 0f, 7f));
            ToStage(0);
            Until(() => _brain.Phase == WrightPhase.Cast, 25f, "It throws all the same", () =>
            {
                Vector2 at = _brain.Position + _brain.Facing * 1.8f;
                Stand(new Vector3(at.x, 0f, at.y));
                if (seen.Count == 0 || seen[seen.Count - 1] != _brain.Phase)
                {
                    seen.Add(_brain.Phase);
                }
            });
            Assert.That(seen.Count(phase => phase == WrightPhase.Cuff), Is.InRange(1, _config.CuffsInARow));
        }

        [Test]
        public void WhoeverStaysAtItsBack_GetsTheWheel()
        {
            Stand(new Vector3(0f, 0f, 7f));
            ToStage(0);
            Until(() => _strikes.Any(strike => strike.Blow == WrightBlow.Shove), 12f, "It bats", () =>
            {
                Vector2 at = _brain.Position - _brain.Facing * 1.8f;
                Stand(new Vector3(at.x, 0f, at.y));
            });
        }

        // ---- stages ---------------------------------------------------------------------------------------------------------

        [Test]
        public void AStageChanges_OnlyOnceTheLineIsIn_AndItGathersFirst()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStuck();
            _brain.HealthLeft = 0.5f;
            Until(() => _brain.Phase == WrightPhase.Gather, 20f, "It gathers", Fly);
            Assert.That(_brain.Pins.Any(pin => pin.IsOut), Is.False);
            Assert.That(_brain.Stage, Is.EqualTo(1));
            Assert.That(_brain.Share, Is.EqualTo(1f), "It can be struck meanwhile.");
        }

        [Test]
        public void ItNeverStandsStillForLong([Values(0, 1, 2)] int stage)
        {
            Stand(new Vector3(3f, 5f, 0f), new Vector3(-6f, 5f, -4f));
            ToStage(stage);
            Run(_config.EntranceTime + 0.1f);
            float still = 0f, most = 0f;
            Vector2 at = _brain.Position;
            Run(60f, () =>
            {
                bool busy = (_brain.Position - at).magnitude > 0.005f || _brain.Phase != WrightPhase.Stalk;
                still = busy ? 0f : still + Dt;
                most = Mathf.Max(most, still);
                at = _brain.Position;
            });
            Assert.That(most, Is.LessThan(0.5f));
        }

        [Test]
        public void AfterAWipe_EverythingIsAsBefore()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStuck(stage: 2);
            _brain.Reset();
            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Waiting));
            Assert.That(_brain.Position, Is.EqualTo(new Vector2(0f, 9f)));
            Assert.That(_brain.Stage, Is.Zero);
            Assert.That(_brain.Pins.Any(pin => pin.IsOut), Is.False);
        }

        [Test]
        public void WhoeverNeverMoves_IsHitAgainAndAgain([Values(1, 2, 3)] int seed)
        {
            Make(seed);
            Stand(new Vector3(9f, 0f, -6f));
            ToStage(0);
            float quiet = 0f, most = 0f;
            Run(60f, () =>
            {
                quiet = _strikes.Count > 0 ? 0f : quiet + Dt;
                most = Mathf.Max(most, quiet);
                _strikes.Clear();
            });
            Assert.That(most, Is.LessThan(16f), "There is no safe spot.");
        }
    }
}
