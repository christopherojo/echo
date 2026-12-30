using System.Collections.Generic;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What being hurt does to the customs machine: no opening for greed, and with half of it gone several rushes on end (N229).</summary>
    public class CustomsMachineWoundTests
    {
        const float Step = 1f / 60f;

        CustomsMachineConfig _config;
        CustomsMachineBrain _brain;
        readonly List<BossTarget> _party = new List<BossTarget>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CustomsMachineConfig>();
            _config.RoamHalfExtents = new Vector2(8.6f, 5f);
            _config.MaxRoamRadius = 10f;
            _config.TurnSpeedMultiplier = 1.85f;
            _brain = new CustomsMachineBrain(_config, 115f, Vector3.zero, Vector3.back);
            _brain.Wake();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Stand(params Vector3[] places)
        {
            _party.Clear();
            foreach (Vector3 place in places)
            {
                _party.Add(new BossTarget(_party.Count, place, true));
            }
        }

        void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                _brain.Tick(Step, _party);
            }
        }

        bool Until(System.Func<bool> done, float most)
        {
            for (float t = 0f; t < most; t += Step)
            {
                if (done())
                {
                    return true;
                }

                _brain.Tick(Step, _party);
            }

            return done();
        }

        void OnlyRushes()
        {
            _config.NoticeStill = _config.RelayFirst = 99f;
            _config.ThrowEveryNthRush = 0;
            _config.MoveSpeed = 0f;
            _brain.Reset();
            _brain.Wake();
        }

        void Awake()
        {
            Stand(new Vector3(0f, 0f, -2.6f));
            Assert.That(Until(() => _brain.Phase == MachinePhase.Guarding, 3f), Is.True);
        }

        [Test]
        public void ModestBlows_LeaveAnOpeningAsLongAsItIs()
        {
            Awake();
            _brain.Open(MachineOpening.Bell, 2f);
            _brain.Hurt(_config.OpenRoom - 1f);
            Run(1.9f);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));
            Assert.That(_brain.Heaves, Is.Zero);
        }

        [Test]
        public void Greed_EndsTheOpeningWithASlam_ThatShowsItselfAsLongAsEver()
        {
            Awake();
            _brain.Open(MachineOpening.Bell, 2f);
            _brain.Hurt(_config.OpenRoom + 1f);
            Run(0.4f);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open), "Never at the first blow.");
            Assert.That(Until(() => _brain.Phase == MachinePhase.Slamming, 0.5f), Is.True);
            Assert.That(_brain.HeavedThisTick, Is.True);
            Assert.That(_brain.TimeToSlam, Is.EqualTo(_config.SlamWindupTime).Within(0.001f));
        }

        [Test]
        public void WhatAnEchoOpened_HasRoomForMore()
        {
            Awake();
            _brain.Open(MachineOpening.EchoBell, 3f);
            _brain.Hurt(_config.OpenRoom * 1.4f);
            Run(1f);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));
        }

        [Test]
        public void LyingThere_ItStrugglesUpSooner_ButNeverAtOnce()
        {
            Awake();
            Stand(new Vector3(0f, 0f, -2.6f), new Vector3(0f, 0f, 2.4f));
            Assert.That(Until(() =>
            {
                _brain.Provoke(0);
                return _brain.Phase == MachinePhase.Toppled;
            }, 12f), Is.True, "It spins at whoever stays behind it, and falls.");
            float usual = _brain.OpenLength;
            _brain.Hurt(_config.OpenRoomForTwo + 1f);
            Assert.That(_brain.OpenLength, Is.LessThan(usual).And.GreaterThanOrEqualTo(CustomsMachineBrain.RiseTime));
        }

        [Test]
        public void Whole_ItRushesOnce()
        {
            OnlyRushes();
            Awake();
            Stand(new Vector3(0f, 0f, -7f), new Vector3(1f, 0f, -7.5f));
            Assert.That(Until(() => _brain.Phase == MachinePhase.ChargeRecover, 12f), Is.True);
            Assert.That(_brain.RushesOn, Is.False);
            Assert.That(_brain.ChargeRecover, Is.InRange(_config.ChargeRecoverTime, _config.ChargeRecoverTime + _config.CrashTime));
        }

        [Test]
        public void HalfGone_ItRushesAtOneThenTheOther_AndOnlyTheLastEndsInALongSkid()
        {
            Awake();
            _brain.HealthLeft = _config.WildFrom - 0.01f;
            Stand(new Vector3(-6f, 0f, -3f), new Vector3(6f, 0f, 3f));
            var at = new List<int>();
            var crouch = new List<float>();
            MachinePhase was = _brain.Phase;
            for (float t = 0f; t < 16f && !(at.Count == _config.ChainRushes && _brain.Phase == MachinePhase.Guarding); t += Step)
            {
                _brain.Tick(Step, _party);
                if (_brain.Phase == MachinePhase.ChargeWindup && was != MachinePhase.ChargeWindup && _brain.Chains > 0)
                {
                    at.Add(_brain.TargetId);
                    crouch.Add(_brain.ChargeWindup);
                }

                if (_brain.Phase == MachinePhase.ChargeRecover && at.Count == _config.ChainRushes)
                {
                    Assert.That(_brain.RushesOn, Is.False);
                    Assert.That(_brain.ChargeRecover, Is.EqualTo(_config.ChainRecover));
                }

                was = _brain.Phase;
            }

            Assert.That(_brain.Chains, Is.EqualTo(1));
            Assert.That(at.Count, Is.EqualTo(_config.ChainRushes));
            Assert.That(at[1], Is.Not.EqualTo(at[0]));
            Assert.That(at[2], Is.EqualTo(at[0]));
            Assert.That(crouch[0], Is.EqualTo(_config.ChargeWindupTime));
            Assert.That(crouch[1], Is.EqualTo(_config.ChainWindup).And.GreaterThanOrEqualTo(0.45f));
        }

        [Test]
        public void HalfGone_OfThreeEachRushIsAtAnother()
        {
            Awake();
            _brain.HealthLeft = _config.WildFrom - 0.01f;
            Stand(new Vector3(-6f, 0f, -3f), new Vector3(6f, 0f, 3f), new Vector3(-6f, 0f, 3f));
            var at = new List<int>();
            MachinePhase was = _brain.Phase;
            for (float t = 0f; t < 16f && at.Count < 3; t += Step)
            {
                _brain.Tick(Step, _party);
                if (_brain.Phase == MachinePhase.ChargeWindup && was != MachinePhase.ChargeWindup && _brain.Chains > 0)
                {
                    at.Add(_brain.TargetId);
                }

                was = _brain.Phase;
            }

            Assert.That(at, Is.EquivalentTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void AloneAsForTwo_ItNeverWaitsForASecondOne()
        {
            Awake();
            _brain.Together = true;
            _brain.HealthLeft = 0.3f;
            Stand(new Vector3(-6f, 0f, -3f));
            Assert.That(Until(() => _brain.Chains == 1 && _brain.Phase == MachinePhase.Guarding, 20f), Is.True, "It rushes at the only one there, and stops again.");
            Assert.That(_brain.HasPair, Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ABrokenShieldOrTheBell_EndsAllItsRushes(bool broken)
        {
            Awake();
            _brain.HealthLeft = 0.3f;
            Stand(new Vector3(-6f, 0f, -3f), new Vector3(6f, 0f, 3f));
            Assert.That(Until(() => _brain.Phase == MachinePhase.Charging && _brain.RushesOn, 12f), Is.True);
            if (broken)
            {
                _brain.Open(MachineOpening.Break, 1.8f);
            }
            else
            {
                Assert.That(_brain.RingBell(), Is.True);
            }

            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));
            Assert.That(_brain.RushesOn, Is.False);
        }

        [Test]
        public void TheSignForARush_RunsDownEvenly()
        {
            OnlyRushes();
            Awake();
            Stand(new Vector3(0f, 0f, -6f));
            Assert.That(Until(() => _brain.Phase == MachinePhase.ChargeWindup, 10f), Is.True);
            var sign = new SteadyCount();
            float left = 0f;
            bool hit = false;
            for (float t = 0f; t < 2f && !hit; t += Step)
            {
                hit = _brain.Tick(Step, _party).Count > 0;
                sign.Tick(hit ? 0f : _brain.TimeToRush(_party), Step);
                if (hit)
                {
                    Assert.That(left, Is.LessThan(0.08f), "It is over when the blow lands.");
                }
                else if (left > 0f && left < SteadyCount.SureFrom)
                {
                    Assert.That(sign.Left, Is.EqualTo(left - Step).Within(0.02f));
                }

                left = sign.Left;
            }

            Assert.That(hit, Is.True);
        }
    }
}
