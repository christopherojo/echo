using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>How the Cablewright takes notice of players, what an opening may cost it, what echoes do to it, and where its fist and wheel reach.</summary>
    public class CablewrightAnswersTests
    {
        const float Dt = 1f / 60f;

        CablewrightConfig _config;
        CablewrightBrain _brain;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<WrightStrike> _strikes = new List<WrightStrike>();
        readonly List<WrightPhase> _phases = new List<WrightPhase>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CablewrightConfig>();
            _brain = new CablewrightBrain(_config, Vector2.zero, 16f, new Vector2(0f, 9f), Vector2.down, 7);
            _targets.Clear();
            _strikes.Clear();
            _phases.Clear();
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        void Stand(Vector3 at, bool drinking = false)
        {
            _targets.Clear();
            _targets.Add(new BossTarget(0, at, true, drinking: drinking));
        }

        /// <summary>Right before it, or behind it.</summary>
        void StandBy(float ahead)
        {
            Vector2 at = _brain.Position + _brain.Facing * ahead;
            Stand(new Vector3(at.x, 0f, at.y));
        }

        void Step()
        {
            WrightPhase was = _brain.Phase;
            _strikes.AddRange(_brain.Tick(Dt, _targets));
            if (_brain.Phase != was)
            {
                _phases.Add(_brain.Phase);
            }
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

            Assert.Fail($"{what}: not within {most} s (in {_brain.Phase}, {string.Join(" ", _phases)})");
        }

        void ToStage(int stage)
        {
            _brain.HealthLeft = stage == 0 ? 1f : _config.Stages[stage - 1] - 0.01f;
            _brain.Begin();
        }

        void ToNailed(int stage = 0)
        {
            Stand(new Vector3(0f, 5f, 0f));
            ToStage(stage);
            Until(() => _brain.Pins[0].Holds && (!_brain.ThrowsTwo || _brain.Pins[1].Holds), 14f, "It sticks");
            for (int pin = 0; pin < 2; pin++)
            {
                while (_brain.Pins[pin].State == PinState.Stuck)
                {
                    _brain.Hammer(pin, heavy: true);
                }
            }

            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Nailed));
        }

        // ---- before the fight -------------------------------------------------------------------------------------------------

        [Test]
        public void ItLooksRoundAtThem_HeadFirst_AndFacesThemAsTheFightBegins([Values(-7f, 7f)] float side)
        {
            Stand(new Vector3(side, 0f, 14f));
            ToStage(0);
            Vector2 front = _brain.Facing;
            Run(1.4f);
            Assert.That(_brain.Facing, Is.EqualTo(front), "The cable still lies over its shoulders.");
            Assert.That(Mathf.Abs(_brain.HeadTurn), Is.GreaterThan(45f));
            // It looks south: whoever stands east of it is on its left.
            Assert.That(Mathf.Sign(_brain.HeadTurn), Is.EqualTo(-Mathf.Sign(side)));
            Until(() => _brain.Fighting, 4f, "It fights");
            Vector2 way = new Vector2(side, 14f) - _brain.Position;
            Assert.That(Vector2.Angle(_brain.Facing, way), Is.LessThan(6f));
        }

        // ---- what an opening costs --------------------------------------------------------------------------------------------

        [Test]
        public void OneOpening_CostsItOnlySoMuch_ThenItTearsItselfLoose()
        {
            ToNailed(stage: 1);
            Assert.That(_brain.Take(0.1f), Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(_brain.TearsLoose, Is.False);
            Assert.That(_brain.Take(0.9f), Is.EqualTo(_config.OpeningMost - 0.1f).Within(0.001f));
            Assert.That(_brain.TearsLoose, Is.True);
            Assert.That(_brain.Take(0.5f), Is.Zero.Within(0.0001f));
            Run(_config.TearTime + 0.05f);
            Assert.That(_brain.IsOpen, Is.False);
        }

        [Test]
        public void NoStageIsSkipped_HoweverHardTheyStrike()
        {
            Stand(new Vector3(0f, 5f, 0f));
            ToStage(0);
            Until(() => _brain.Pins[0].Holds, 12f, "Its pin sticks");
            _brain.Take(0.95f);
            Assert.That(_brain.HealthLeft, Is.EqualTo(_config.Stages[0]).Within(0.002f));
            Until(() => _brain.Phase == WrightPhase.Gather, 25f, "The next stage begins");
            Assert.That(_brain.Stage, Is.EqualTo(1));
            Assert.That(_brain.Take(0.05f), Is.EqualTo(0.05f).Within(0.0001f), "Now it can be hurt again.");
        }

        [Test]
        public void InTheLastStage_OneGoodOpeningCanEndIt()
        {
            ToNailed(stage: 2);
            float left = _brain.HealthLeft;
            Assert.That(_brain.Take(1f), Is.EqualTo(left).Within(0.0001f));
            Assert.That(_brain.HealthLeft, Is.Zero.Within(0.0001f));
        }

        // ---- echoes -------------------------------------------------------------------------------------------------------------

        [Test]
        public void EchoesCutThroughTheWoundCable_WhereBladesRing()
        {
            Assert.That(_brain.ShareOf(echo: false), Is.EqualTo(_config.ArmouredShare));
            Assert.That(_brain.ShareOf(echo: true), Is.EqualTo(1f));
        }

        [TestCase(WrightPhase.Stalk)]
        [TestCase(WrightPhase.Cast)]
        [TestCase(WrightPhase.Round)]
        [TestCase(WrightPhase.Ripple)]
        [TestCase(WrightPhase.Haul)]
        public void WornDownByEchoes_ItReels(WrightPhase from)
        {
            Stand(new Vector3(0f, 5f, 0f));
            ToStage(1);
            Until(() => _brain.Phase == from, 90f, "It does that", () => Stand(new Vector3(-_brain.Position.x, 5f, -_brain.Position.y)));
            Assert.That(_brain.Strain(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Reel));
            Assert.That(_brain.Pins.Any(pin => pin.IsOut), Is.False);
            Assert.That(_brain.Strain(), Is.False, "It is open already.");
        }

        [Test]
        public void WhileItGathers_OrHangsUpThere_EchoesHaveToWait()
        {
            Stand(new Vector3(0f, 5f, 0f));
            Assert.That(_brain.Strain(), Is.False, "Before the fight.");
            ToStage(0);
            Assert.That(_brain.Strain(), Is.False, "In its entrance.");
            Until(() => _brain.Fighting, 5f, "It fights");
            _brain.HealthLeft = 0.5f;
            Until(() => _brain.Phase == WrightPhase.Gather, 25f, "It gathers");
            while (_brain.Phase == WrightPhase.Gather || _brain.IsUp)
            {
                Assert.That(_brain.CanBeStrained, Is.False, _brain.Phase.ToString());
                Assert.That(_brain.Strain(), Is.False);
                Step();
            }

            Assert.That(_brain.Strain(), Is.True, "And then it opens.");
        }

        // ---- answers ----------------------------------------------------------------------------------------------------------

        [Test]
        public void WhoeverDrinks_IsThrownAt([Values(false, true)] bool drinks)
        {
            _config.DrinkShare = 1f;
            _config.Pauses = new[] { 4f, 4f, 4f };
            Stand(new Vector3(0f, 5f, 1f));
            ToStage(0);
            Until(() => _brain.Phase == WrightPhase.Stalk, 5f, "It fights");
            Run(0.5f);
            Stand(new Vector3(0f, 5f, 1f), drinks);
            Run(0.2f);
            Assert.That(_brain.Phase, Is.EqualTo(drinks ? WrightPhase.Cast : WrightPhase.Stalk));
            Assert.That(_brain.TimeToParry > 0.6f, Is.True, "With the whole warning.");
        }

        [Test]
        public void WhoeverKeepsFarAway_HasItAtTheirThroat_AsSoonAsItsPin()
        {
            Stand(new Vector3(0f, 0f, -7f));
            ToStage(0);
            Until(() => _brain.Phase == WrightPhase.Zip, 12f, "It flies after its pin");
            Assert.That(_phases, Is.EqualTo(new[] { WrightPhase.Stalk, WrightPhase.Cast, WrightPhase.Zip }));
        }

        [Test]
        public void ItThrowsAheadOfWhoeverRuns()
        {
            float x = -6f;
            Stand(new Vector3(x, 0f, 1f));
            ToStage(0);
            Until(() => _brain.Phase == WrightPhase.Cast, 9f, "It throws");
            Until(() => _strikes.Count > 0, 2.5f, "And meets them on their way", () =>
            {
                x += 6f * Dt;
                Stand(new Vector3(x, 0f, 1f));
            });
            Assert.That(_strikes[0].Blow, Is.EqualTo(WrightBlow.Pin));
        }

        // ---- fist and wheel -----------------------------------------------------------------------------------------------------

        [Test]
        public void ItsCuff_LandsWhenItsSignSaysSo_AlsoWhenItHoldsItBack([Values(false, true)] bool held)
        {
            _config.HoldShare = held ? 1f : 0f;
            _config.SpanEvery = 999f;
            _brain.Sly = true;
            StandBy(1.8f);
            ToStage(1);
            Until(() => _brain.Phase == WrightPhase.Cuff, 20f, "It cuffs", () => StandBy(1.8f));
            StandBy(1.8f);
            Step();
            _strikes.Clear();
            float told = _brain.TimeToParry, ran = 0f;
            Until(() => _strikes.Count > 0, 3f, "It lands", () => ran += Dt);
            Assert.That(ran, Is.EqualTo(told).Within(0.05f));
            Assert.That(told, held ? Is.InRange(0.95f, 1.15f) : Is.InRange(0.55f, 0.7f));
        }

        [Test]
        public void ItsCuff_ReachesAsFarAsThePin_AndOnlyWhereItSweeps()
        {
            Vector3 Before(float far, float degrees)
            {
                float turn = Mathf.Atan2(_brain.Facing.x, _brain.Facing.y) + degrees * Mathf.Deg2Rad;
                return new Vector3(_brain.Position.x + Mathf.Sin(turn) * far, 0f, _brain.Position.y + Mathf.Cos(turn) * far);
            }

            Assert.That(_brain.InCuff(Before(2.4f, 0f), 27f, -16f), Is.True);
            Assert.That(_brain.InCuff(Before(3f, 0f), 27f, -16f), Is.False, "The pin doesn't get there.");
            Assert.That(_brain.InCuff(Before(2f, 40f), 27f, -16f), Is.False, "It is past that already.");
            Assert.That(_brain.InCuff(Before(2f, 180f), 131f, -58f), Is.False, "Nobody is struck behind it.");
            Assert.That(_brain.InCuff(Before(2f, 0f) + Vector3.up * 2f, 27f, -16f), Is.False);
        }

        [Test]
        public void ItsWheel_GoesRound_FromItsBackOverItsLeft()
        {
            Vector2 left = new Vector2(-_brain.Facing.y, _brain.Facing.x) * 1.8f;
            var onTheLeft = new Vector3(_brain.Position.x + left.x, 0f, _brain.Position.y + left.y);
            var onTheRight = new Vector3(_brain.Position.x - left.x, 0f, _brain.Position.y - left.y);
            Assert.That(_brain.InShove(onTheLeft, 45f, 110f), Is.True);
            Assert.That(_brain.InShove(onTheRight, 45f, 110f), Is.False);
            Assert.That(_brain.InShove(onTheRight, 180f, 270f), Is.True);
        }

        [Test]
        public void ItsFirstCuff_HasTwoEnds_ByWhereTheyStand([Values(false, true)] bool getsRound)
        {
            StandBy(1.8f);
            ToStage(1);
            Until(() => _brain.Phase == WrightPhase.Cuff, 20f, "It cuffs", () => StandBy(1.8f));
            Until(() => _brain.Phase != WrightPhase.Cuff, 3f, "And goes on", () => StandBy(getsRound && _brain.PhaseTime > _config.Cuff.Lock ? -1.8f : 1.8f));
            Assert.That(_brain.Phase, Is.EqualTo(getsRound ? WrightPhase.Shove : WrightPhase.CuffBack));
        }

        [Test]
        public void HalfNailed_ItIsNotHeld_UntilTheOtherPinIsFastToo()
        {
            _brain.Together = true;
            _targets.Clear();
            _targets.Add(new BossTarget(0, new Vector3(0f, 5f, 0f), true));
            _targets.Add(new BossTarget(1, new Vector3(5f, 5f, 0f), true));
            ToStage(2);
            Until(() => _brain.Pins[0].Holds && _brain.Pins[1].Holds, 14f, "Both stick");
            Assert.That(_brain.HalfNailed, Is.False);
            while (_brain.Pins[0].State == PinState.Stuck)
            {
                _brain.Hammer(0, heavy: true);
            }

            Assert.That(_brain.HalfNailed, Is.True);
            Assert.That(_brain.IsOpen, Is.False);
            while (_brain.Pins[1].State == PinState.Stuck)
            {
                _brain.Hammer(1, heavy: true);
            }

            Assert.That(_brain.HalfNailed, Is.False);
            Assert.That(_brain.IsOpen, Is.True);
        }
    }
}
