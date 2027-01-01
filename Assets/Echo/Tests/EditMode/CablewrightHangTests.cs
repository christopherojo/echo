using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Cablewright up between its cables: no blade reaches it, its cables' ends bring it down, and what it does from there.</summary>
    public class CablewrightHangTests
    {
        const float Dt = 1f / 60f;
        const float Radius = 16f;

        CablewrightConfig _config;
        CablewrightBrain _brain;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<WrightStrike> _strikes = new List<WrightStrike>();
        int _hoists;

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
            _strikes.Clear();
            _hoists = 0;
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
            WrightPhase was = _brain.Phase;
            _strikes.AddRange(_brain.Tick(Dt, _targets));
            _hoists += _brain.Phase == WrightPhase.Hoist && was != WrightPhase.Hoist ? 1 : 0;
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

        /// <summary>From the stage before this one, and up. Whoever fights is in the air, where nothing on the ground reaches them.</summary>
        void ToHang(int stage, int there = 2)
        {
            Vector3[] places = { new Vector3(3f, 5f, 2f), new Vector3(-6f, 5f, -4f), new Vector3(5f, 5f, 6f), new Vector3(-3f, 5f, 7f) };
            Stand(places.Take(there).ToArray());
            _brain.HealthLeft = stage == 1 ? 1f : _config.Stages[stage - 2] - 0.01f;
            _brain.Begin();
            Until(() => _brain.Fighting, 5f, "It fights");
            _brain.HealthLeft = _config.Stages[stage - 1] - 0.01f;
            Until(() => _brain.EndsHold, 30f, "It is up");
        }

        void Loosen(int end)
        {
            for (int i = 0; i < 8 && !_brain.Ends[end].IsLoose; i++)
            {
                Assert.That(_brain.StrikeEnd(end, heavy: false), Is.True);
            }
        }

        [Test]
        public void EachNewStage_BeginsWithItUp_Once_AndNoBladeReachesItThere([Values(1, 2)] int stage)
        {
            ToHang(stage);
            Assert.That(_brain.Stage, Is.EqualTo(stage));
            while (_brain.EndsHold)
            {
                Assert.That(_brain.Share, Is.Zero, _brain.Phase.ToString());
                Assert.That(_brain.ShareOf(echo: true), Is.Zero);
                Assert.That(_brain.IsBare, Is.False);
                Assert.That(_brain.Hammer(0, heavy: true), Is.False);
                Assert.That(_brain.Phase != WrightPhase.Hang || _brain.Lift > 0f, Is.True);
                Step();
            }

            Run(40f);
            Assert.That(_hoists, Is.EqualTo(1), "Only once for each stage.");
        }

        [Test]
        public void BothEndsStruckLooseWithinAMoment_BringItDown_WideOpen([Values(1, 2)] int stage)
        {
            ToHang(stage);
            Assert.That(_brain.Ends.Count, Is.EqualTo(2));
            Loosen(0);
            Assert.That(_brain.EndsHold, Is.True, "The other one is still tight.");
            Run(_config.EndLoose * 0.6f);
            Assert.That(_brain.StrikeEnd(1, heavy: true), Is.True, "A heavy blow counts two.");
            Assert.That(_brain.EndsHold, Is.False);
            Until(() => _brain.Phase == WrightPhase.Fallen, 2f, "It lies there");
            Assert.That(_brain.Lift, Is.Zero);
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Share, Is.EqualTo(_config.OpenShare));
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.FallenTime).Within(0.001f));
            Assert.That(_brain.StrikeEnd(0, heavy: true), Is.False, "Nothing hangs there any more.");
            Run(_config.FallenTime + 0.1f);
            Assert.That(_brain.IsOpen, Is.False);
        }

        [Test]
        public void OneAfterTheOther_IsNotEnough_ForTheFirstGripsAgain()
        {
            ToHang(1);
            Loosen(0);
            Run(_brain.LooseFor + 0.1f);
            Assert.That(_brain.Ends[0].IsLoose, Is.False);
            Assert.That(_brain.Ends[0].Struck, Is.Zero, "It has a grip as at first.");
            Loosen(1);
            Assert.That(_brain.EndsHold, Is.True);
        }

        [Test]
        public void WhoeverStrikesOn_KeepsAnEndLoose()
        {
            ToHang(1);
            Loosen(0);
            for (int i = 0; i < 4; i++)
            {
                Run(_config.EndLoose * 0.7f);
                Assert.That(_brain.Ends[0].IsLoose, Is.True);
                _brain.StrikeEnd(0, heavy: false);
            }
        }

        [Test]
        public void OneAlone_CanRunFromOneEndToTheOther_WhileAnEchoStrikesTheFirst()
        {
            ToHang(1, there: 1);
            Assert.That(_brain.Ends.Count, Is.EqualTo(2));
            float far = Vector2.Distance(_brain.Ends[0].Position, _brain.Ends[1].Position);
            // It strikes half a second after they have left, and they need a third of one for their own blow.
            Assert.That(far / 7f + 0.35f, Is.LessThan(0.5f + _brain.LooseFor));
        }

        [Test]
        public void WhoeverCantManageIt_FindsItEasier_AndInTheEndItComesDownByItself()
        {
            ToHang(1);
            float loose = _brain.LooseFor;
            int needs = _brain.EndNeeds;
            Run(_config.EasierAfter * 2f + 1f);
            Assert.That(_brain.LooseFor, Is.GreaterThan(loose + 0.5f));
            Assert.That(_brain.EndNeeds, Is.LessThan(needs));
            Until(() => !_brain.IsUp, _config.HangLongest, "It comes down");
            Assert.That(_brain.IsOpen, Is.False, "That is no opening.");
            Assert.That(_brain.Lift, Is.Zero);
        }

        [Test]
        public void ThreeHaveThreeEnds_ButWhenOneIsDown_TwoAreEnough()
        {
            ToHang(1, there: 3);
            Assert.That(_brain.Ends.Count, Is.EqualTo(3));
            Loosen(0);
            Loosen(1);
            Assert.That(_brain.EndsHold, Is.True);
            _targets[2] = new BossTarget(2, _targets[2].Position, false);
            Step();
            Loosen(0);
            _brain.StrikeEnd(1, heavy: false);
            Assert.That(_brain.EndsHold, Is.False);
        }

        [Test]
        public void WhateverItDoesUpThere_ItStaysOverItsGround()
        {
            var seen = new HashSet<WrightPhase>();
            for (int seed = 1; seed < 7; seed++)
            {
                Make(seed);
                ToHang(2);
                while (_brain.IsUp)
                {
                    Stand(new Vector3(12f, 0f, -8f), new Vector3(-9f, 0f, 11f));
                    Step();
                    seen.Add(_brain.Phase);
                    Assert.That(_brain.Position.magnitude, Is.LessThan(Radius - _config.EdgeSelf + 0.01f), _brain.Phase.ToString());
                    Assert.That(_brain.Lift, Is.InRange(0f, _config.HangHeight + 1f));
                }
            }

            Assert.That(seen, Is.SupersetOf(new[] { WrightPhase.Swing, WrightPhase.Drop, WrightPhase.Low }));
        }

        [Test]
        public void ItsSwing_MeetsWhoeverStandsInItsWay_WhenItsSignSaysSo()
        {
            ToHang(1);
            Stand(new Vector3(6f, 0f, -6f));
            Until(() => _brain.Phase == WrightPhase.Swing && !_brain.Swings && _brain.PhaseTime > _config.Swing.Lock, 25f, "It draws back");
            _strikes.Clear();
            float told = _brain.TimeToHeavy(_targets[0], out int line), ran = 0f;
            Assert.That(line, Is.EqualTo(-1));
            Assert.That(_brain.TimeToHeavy(new BossTarget(5, new Vector3(-6f, 0f, -6f), true), out _), Is.LessThan(0f), "It doesn't come there.");
            Until(() => _strikes.Count > 0, 4f, "It is there", () => ran += Dt);
            Assert.That(_strikes[0].Blow, Is.EqualTo(WrightBlow.Body));
            Assert.That(ran, Is.EqualTo(told).Within(0.06f));
        }

        [Test]
        public void ItsHook_ComesWithItsSign_AndTurnedItOnlyDangles()
        {
            ToHang(1);
            Stand(new Vector3(4f, 0f, -7f));
            Until(() => _brain.Phase == WrightPhase.Drop, 25f, "It throws its hook");
            Step();
            _strikes.Clear();
            float told = _brain.TimeToParry, ran = 0f;
            Assert.That(told, Is.GreaterThan(0.6f));
            Until(() => _strikes.Count > 0, 4f, "It is there", () => ran += Dt);
            Assert.That(_strikes[0].Blow, Is.EqualTo(WrightBlow.Hook));
            Assert.That(ran, Is.EqualTo(told).Within(0.08f));
            Assert.That(_brain.Parried(), Is.False);
            Assert.That(_brain.Dangles, Is.True);
            Assert.That(_brain.EndsHold, Is.True, "Its cables still hold it.");
            _strikes.Clear();
            Run(_config.DangleTime);
            Assert.That(_strikes, Is.Empty, "Meanwhile it does nothing.");
        }

        [Test]
        public void ItsCables_MowTheCourt_ButNotWhoeverJumps([Values(false, true)] bool inTheAir)
        {
            ToHang(1);
            Until(() => _brain.Phase == WrightPhase.Low, 25f, "It lets its hook down", () => Stand(new Vector3(0f, 5f, 4f)));
            Vector2 at = Vector2.Lerp(_brain.Ends[0].Position, _brain.Hook, 0.5f);
            Stand(new Vector3(at.x, inTheAir ? 0.8f : 0f, at.y));
            _strikes.Clear();
            Assert.That(_brain.TimeToHeavy(_targets[0], out int line), Is.GreaterThan(0.6f), "It is told in time.");
            Assert.That(line, Is.EqualTo(CablewrightBrain.EndLines));
            Until(() => _brain.Phase != WrightPhase.Low, 8f, "There and back");
            Assert.That(_strikes.Count(strike => strike.Blow == WrightBlow.Line), inTheAir ? Is.Zero : Is.GreaterThan(0));
        }

        [Test]
        public void WhoeverIsStruckUpThere_GetsNoTwoBlowsAtOnce([Values(1, 2, 3)] int seed)
        {
            Make(seed);
            ToHang(2);
            Stand(new Vector3(2f, 0f, -7f));
            float since = 9f;
            while (_brain.IsUp)
            {
                _strikes.Clear();
                Step();
                since += Dt;
                if (_strikes.Count > 0)
                {
                    Assert.That(_strikes.Count, Is.EqualTo(1));
                    Assert.That(since, Is.GreaterThan(0.35f));
                    since = 0f;
                }
            }
        }

        [Test]
        public void AfterAWipe_ItIsDownAgain()
        {
            ToHang(1);
            _brain.Reset();
            Assert.That(_brain.Lift, Is.Zero);
            Assert.That(_brain.Ends, Is.Empty);
            Assert.That(_brain.IsUp, Is.False);
        }
    }
}
