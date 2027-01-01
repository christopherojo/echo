using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Cablewright's echo: it takes the other end of the line, throws once more what was thrown, and what breaks it.</summary>
    public class CablewrightEchoTests
    {
        const float Dt = 1f / 60f;
        const float Radius = 16f;

        CablewrightConfig _config;
        CablewrightBrain _brain;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<WrightStrike> _strikes = new List<WrightStrike>();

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
            _brain = new CablewrightBrain(_config, Vector2.zero, Radius, new Vector2(0f, 9f), Vector2.down, seed) { Sly = true };
            _strikes.Clear();
        }

        void Stand(params Vector3[] at)
        {
            _targets.Clear();
            for (int i = 0; i < at.Length; i++)
            {
                _targets.Add(new BossTarget(i, at[i], true));
            }
        }

        void Step() => _strikes.AddRange(_brain.Tick(Dt, _targets));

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

        void ToCaught(int stage = 1)
        {
            Stand(new Vector3(1f, 5f, 0f));
            ToStage(stage);
            Until(() => _brain.Pins[0].State == PinState.Caught, 12f, "Its echo has the pin");
        }

        [Test]
        public void InTheFirstStage_ItIsAlone()
        {
            Stand(new Vector3(3f, 0f, 0f), new Vector3(-6f, 0f, -4f));
            ToStage(0);
            for (float t = 0f; t < 60f; t += Dt)
            {
                Step();
                Assert.That(_brain.EchoDoes, Is.EqualTo(WrightEchoDoes.Nothing));
            }
        }

        [Test]
        public void FromTheSecondStageOn_ItsEchoHoldsTheOtherEnd_AndBothRunRound([Values(1, 2)] int stage)
        {
            ToCaught(stage);
            Assert.That(_brain.EchoDoes, Is.EqualTo(WrightEchoDoes.Holds));
            Assert.That(Vector2.Distance(_brain.Position, _brain.EchoAt), Is.GreaterThan(5f));
            float turned = 0f;
            Vector2 was = _brain.Position - _brain.EchoAt;
            Vector2 at = _brain.Position;
            Until(() => _brain.Phase == WrightPhase.Haul, 12f, "The echo lets go", () =>
            {
                Vector2 now = _brain.Position - _brain.EchoAt;
                turned += Vector2.Angle(was, now);
                was = now;
                Assert.That(_brain.Position.magnitude, Is.LessThan(Radius - _config.EdgeSelf + 0.05f));
                Assert.That(_brain.EchoAt.magnitude, Is.LessThan(Radius - _config.EdgeSelf + 0.05f));
                Assert.That(Vector2.Distance(_brain.Position, at), Is.LessThan(0.8f), "Neither of them jumps.");
                at = _brain.Position;
            });
            Assert.That(turned, Is.GreaterThan(_config.SpanTurn[1] - 10f));
            Assert.That(_brain.EchoDoes, Is.EqualTo(WrightEchoDoes.Nothing));
            Until(() => !_brain.Pins[0].IsOut, 4f, "And its pin comes home");
        }

        [Test]
        public void TheLineBetweenThem_MowsWhoeverStands_WhenItsSignSaysSo([Values(false, true)] bool inTheAir)
        {
            ToCaught();
            Vector2 middle = Vector2.Lerp(_brain.Position, _brain.EchoAt, 0.5f), way = (_brain.Position - middle).normalized;
            Vector2 at = middle + new Vector2(way.y, -way.x) * 3f;
            Stand(new Vector3(at.x, inTheAir ? 0.8f : 0f, at.y));
            _strikes.Clear();
            if (inTheAir)
            {
                Until(() => _brain.Phase != WrightPhase.Span, 12f, "Round");
                Assert.That(_strikes.Where(strike => strike.Blow == WrightBlow.Line), Is.Empty);
                return;
            }

            float told = -1f, ran = 0f;
            Until(() => _strikes.Count > 0, 6f, "The line comes", () =>
            {
                if (told <= 0f)
                {
                    told = _brain.TimeToHeavy(_targets[0], out _);
                }
                else
                {
                    ran += Dt;
                }
            });
            Assert.That(told, Is.GreaterThan(0.6f), "Long enough for the whole sign");
            Assert.That(_strikes[0].Blow, Is.EqualTo(WrightBlow.Line));
            Assert.That(ran, Is.EqualTo(told).Within(0.07f));
        }

        [Test]
        public void TurnedOnItsWayToTheEcho_ThePinBreaksIt_AndItReels()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(1);
            Until(() => _strikes.Any(strike => strike.Blow == WrightBlow.Pin), 12f, "The pin comes");
            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Span));
            Assert.That(_brain.EchoDoes, Is.EqualTo(WrightEchoDoes.Runs));
            Assert.That(_brain.Parried(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Reel));
            Assert.That(_brain.EchoDoes, Is.EqualTo(WrightEchoDoes.Nothing));
        }

        [Test]
        public void BrokenWhileItHolds_ItLeavesALooseLine_AndItReels()
        {
            ToCaught();
            Assert.That(_brain.EchoBroke(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Reel));
            Assert.That(_brain.Pins[0].IsOut, Is.False);
        }

        [Test]
        public void BrokenBeforeItHasThePin_ThePinSticks_AndCanBeNailed()
        {
            Stand(new Vector3(1f, 5f, 0f));
            ToStage(1);
            Until(() => _brain.EchoDoes == WrightEchoDoes.Runs, 12f, "Its echo steps out of it");
            Assert.That(_brain.EchoBroke(), Is.False);
            Until(() => _brain.Pins[0].Holds, 4f, "It sticks");
            Assert.That(_brain.Hammer(0, heavy: true), Is.True);
        }

        [Test]
        public void AfterAThrow_ItsEchoThrowsOnceMore_FromTheSamePlace_TheSameWay()
        {
            _config.RepeatShare = 1f;
            Stand(new Vector3(1f, 5f, 0f));
            ToStage(1);
            Vector2 from = default, way = default;
            Until(() => _brain.EchoDoes == WrightEchoDoes.Throws, 60f, "Its echo throws", () =>
            {
                if (_brain.Phase == WrightPhase.Cast && _brain.Events.Contains(WrightEvent.Thrown))
                {
                    from = _brain.Position;
                    way = _brain.Pins[0].Way;
                }
            });
            Assert.That(Vector2.Distance(_brain.EchoAt, from), Is.LessThan(0.01f));
            Until(() => _brain.EchoPin.State == PinState.Flying, 2f, "It flies");
            Assert.That(Vector2.Angle(_brain.EchoPin.Way, way), Is.LessThan(0.1f));
            Assert.That(_brain.EchoTime, Is.GreaterThanOrEqualTo(_config.Cast.Tell - 0.02f), "With the whole wind-up.");
        }

        [Test]
        public void ItsThrowTurned_OpensIt()
        {
            _config.RepeatShare = 1f;
            Stand(new Vector3(1f, 5f, 0f));
            ToStage(1);
            Until(() => _brain.EchoPin.State == PinState.Flying, 60f, "Its echo throws");
            Assert.That(_brain.EchoParried(), Is.True);
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.EchoDoes, Is.EqualTo(WrightEchoDoes.Nothing));
        }

        [Test]
        public void ItAndItsEcho_NeverStrikeTheSameOneInTheSameMoment([Values(1, 2, 3, 4)] int seed, [Values(1, 2)] int stage)
        {
            Make(seed);
            _config.RepeatShare = 1f;
            _brain.Chain.Set(new[] { 0f, 1f, 1f, 1f, 1f }, 0.2f, 0.2f);
            _brain.Together = true;
            Stand(new Vector3(0f, 0f, -2f), new Vector3(5f, 0f, 3f));
            ToStage(stage);
            var last = new Dictionary<int, float>();
            int byEcho = 0;
            for (float t = 0f; t < 120f; t += Dt)
            {
                _strikes.Clear();
                Step();
                foreach (WrightStrike strike in _strikes)
                {
                    Assert.That(last.TryGetValue(strike.Id, out float at) ? t - at : 9f, Is.GreaterThan(0.35f), $"{strike.Blow} at {t:F1} s");
                    last[strike.Id] = t;
                    byEcho += strike.ByEcho ? 1 : 0;
                }
            }

            Assert.That(byEcho, Is.GreaterThan(1), "It is no mere picture.");
        }
    }
}
