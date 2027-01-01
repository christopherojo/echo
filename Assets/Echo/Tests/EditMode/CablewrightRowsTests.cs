using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Cablewright's moves in rows, the breath it has to get after them, and what is different for three and four.</summary>
    public class CablewrightRowsTests
    {
        const float Dt = 1f / 60f;

        static readonly float[] Twos = { 0f, 1f }, Threes = { 0f, 0f, 1f }, Fives = { 0f, 0f, 0f, 0f, 1f };

        CablewrightConfig _config;
        CablewrightBrain _brain;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<WrightStrike> _strikes = new List<WrightStrike>();
        readonly List<WrightPhase> _moves = new List<WrightPhase>();
        WrightPhase _was;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CablewrightConfig>();
            _brain = new CablewrightBrain(_config, Vector2.zero, 16f, new Vector2(0f, 9f), Vector2.down, 7);
            _targets.Clear();
            _strikes.Clear();
            _moves.Clear();
            _was = WrightPhase.Waiting;
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        void Stand(params Vector3[] at)
        {
            _targets.Clear();
            for (int i = 0; i < at.Length; i++)
            {
                _targets.Add(new BossTarget(i, at[i], true));
            }
        }

        /// <summary>Far from it and in the air: it throws at them, and nothing reaches them.</summary>
        void StayAway()
        {
            Vector2 away = _brain.Position.sqrMagnitude > 1f ? -_brain.Position.normalized * 9f : Vector2.down * 9f;
            Stand(new Vector3(away.x, 5f, away.y));
        }

        static bool IsMove(WrightPhase phase) => phase != WrightPhase.Waiting && phase != WrightPhase.Entrance && phase != WrightPhase.Stalk
            && phase != WrightPhase.Gather && phase != WrightPhase.Reel && phase != WrightPhase.Nailed && phase != WrightPhase.Beaten;

        void Step()
        {
            _strikes.AddRange(_brain.Tick(Dt, _targets));
            if (_brain.Phase != _was && IsMove(_brain.Phase))
            {
                _moves.Add(_brain.Phase);
            }

            _was = _brain.Phase;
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

            Assert.Fail($"{what}: not within {most} s (in {_brain.Phase}, {string.Join(" ", _moves)})");
        }

        void ToStage(int stage, float[] chances = null)
        {
            _brain.HealthLeft = stage == 0 ? 1f : _config.Stages[stage - 1] - 0.01f;
            _brain.Chain.Set(chances, 0.2f, 0.2f);
            _brain.Begin();
        }

        // ---- rows ---------------------------------------------------------------------------------------------------------------

        [Test]
        public void InARow_TheNextMoveFollowsAfterAShortBeat_AndThenItStandsThereWithItsPinInTheGround()
        {
            StayAway();
            ToStage(1, Threes);
            float quiet = 0f, breath = 0f;
            int breaths = 0;
            bool winded = false, moved = false;
            Run(60f, () =>
            {
                StayAway();
                bool moves = IsMove(_brain.Phase);
                if (moves && !moved && _brain.Chain.Begun > 1)
                {
                    Assert.That(quiet, Is.EqualTo(0.2f).Within(0.05f), $"Before {_brain.Phase}");
                }

                quiet = moves || !_brain.Fighting ? 0f : quiet + Dt;
                moved = moves;
                breaths += _brain.IsWinded && !winded ? 1 : 0;
                if (winded && !_brain.IsWinded)
                {
                    Assert.That(breath, Is.EqualTo(_config.WindedTime * 1.4f).Within(0.05f));
                    breath = 0f;
                }

                winded = _brain.IsWinded;
                if (winded)
                {
                    breath += Dt;
                    Assert.That(_brain.Pins[0].Holds, Is.True, "There is a pin to be nailed down.");
                    Assert.That(_brain.IsBare, Is.True);
                    Assert.That(_brain.Share, Is.EqualTo(1f));
                    Assert.That(_brain.Walking, Is.EqualTo(Vector2.zero));
                }
            });
            Assert.That(breaths, Is.GreaterThan(2));
        }

        [Test]
        public void Alone_AMoveDoesntTakeItsBreath([Values(0, 1, 2)] int stage)
        {
            StayAway();
            ToStage(stage);
            Run(40f, () =>
            {
                StayAway();
                Assert.That(_brain.IsWinded, Is.False);
            });
            Assert.That(_moves.Count, Is.GreaterThan(6));
        }

        [Test]
        public void ALongRow_EndsWithItsLineOut_AndNeverDoesTheSameTwice([Values(1, 2, 3, 4, 5, 6, 7, 8)] int seed)
        {
            _brain = new CablewrightBrain(_config, Vector2.zero, 16f, new Vector2(0f, 9f), Vector2.down, seed);
            StayAway();
            ToStage(1, Fives);
            Until(() => _brain.IsWinded, 40f, "Out of breath", StayAway);
            Assert.That(_moves.Count, Is.EqualTo(5), string.Join(" ", _moves));
            Assert.That(_moves[0], Is.EqualTo(WrightPhase.Cast));
            for (int i = 1; i < 5; i++)
            {
                Assert.That(_moves[i], Is.Not.EqualTo(_moves[i - 1]), string.Join(" ", _moves));
                Assert.That(_moves[i], Is.Not.EqualTo(WrightPhase.Haul), "It hauls its pin in only once the row is over.");
            }

            Assert.That(_moves.Count(move => move == WrightPhase.Zip), Is.LessThan(2), "In the middle it may fly in after its pin once, and throw again.");
            Assert.That(_brain.Pins[0].Holds, Is.True, "There is a pin to be nailed down.");
        }

        [Test]
        public void NailedInItsBreath_ItStandsOpenLonger()
        {
            StayAway();
            ToStage(1, Threes);
            Until(() => _brain.IsWinded, 40f, "Out of breath", StayAway);
            while (_brain.Pins[0].State == PinState.Stuck)
            {
                _brain.Hammer(0, heavy: true);
            }

            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Nailed));
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.NailedTime * 1.4f).Within(0.001f));
            Assert.That(_brain.Chain.IsRunning, Is.False);
        }

        [Test]
        public void AParriedThrow_EndsTheRow()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(1, Fives);
            Until(() => _strikes.Count > 0, 9f, "The pin comes");
            Assert.That(_brain.Chain.IsRunning, Is.True);
            Assert.That(_brain.Parried(), Is.True);
            Assert.That(_brain.Chain.IsRunning, Is.False);
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.ParryOpenTime).Within(0.001f), "It was the first of its row.");
        }

        [Test]
        public void ANewStage_EndsTheRow_AndItHaulsItsLineIn()
        {
            StayAway();
            ToStage(0, Fives);
            Until(() => _brain.Phase == WrightPhase.Round, 20f, "It runs", StayAway);
            _brain.HealthLeft = 0.5f;
            Until(() => _brain.Phase == WrightPhase.Gather, 20f, "It gathers", () =>
            {
                StayAway();
                Assert.That(_brain.IsWinded, Is.False);
            });
            Assert.That(_moves.Count, Is.EqualTo(3), string.Join(" ", _moves));
            Assert.That(_moves[2], Is.EqualTo(WrightPhase.Zip).Or.EqualTo(WrightPhase.Haul));
        }

        [Test]
        public void InARow_TheSecondCuffIsOneOfIt()
        {
            Action close = () =>
            {
                Vector2 at = _brain.Position + _brain.Facing * 1.8f;
                Stand(new Vector3(at.x, 0f, at.y));
            };
            close();
            ToStage(1, Twos);
            Until(() => _brain.Phase == WrightPhase.CuffBack, 20f, "It cuffs, and back", close);
            Assert.That(_brain.Chain.Begun, Is.EqualTo(2));
            Until(() => _brain.Phase != WrightPhase.CuffBack, 3f, "It is over", close);
            Assert.That(_brain.IsWinded, Is.True);
        }

        // ---- three and four -------------------------------------------------------------------------------------------------------

        [TestCase(1, 1, false)]
        [TestCase(2, 1, false)]
        [TestCase(2, 2, true)]
        [TestCase(3, 0, false)]
        [TestCase(3, 1, true)]
        [TestCase(4, 0, true)]
        public void TheMoreItIsMeantFor_TheSoonerItThrowsBothPins(int fighters, int stage, bool both)
        {
            _brain.Fighters = fighters;
            StayAway();
            ToStage(stage);
            Assert.That(_brain.ThrowsTwo, Is.EqualTo(both));
            Until(() => _brain.Phase == WrightPhase.Round || _brain.Phase == WrightPhase.Ripple, 20f, "Its throws are over", StayAway);
            Assert.That(_brain.Pins[1].Holds, Is.EqualTo(both));
        }

        [TestCase(1, 1, 5)]
        [TestCase(2, 1, 8)]
        [TestCase(2, 2, 8)]
        [TestCase(3, 1, 8)]
        [TestCase(3, 2, 10)]
        [TestCase(3, 3, 10)]
        [TestCase(4, 4, 9)] // of twelve: there are two of them
        public void APinGoesDeeperForMore_ButNeverForManyMoreThanAreThere(int fighters, int there, int notches)
        {
            _brain.Fighters = fighters;
            _brain.Together = there > 1;
            Vector3[] all = { new Vector3(0f, 5f, 0f), new Vector3(4f, 5f, -2f), new Vector3(-4f, 5f, -2f), new Vector3(0f, 5f, -6f) };
            Stand(all.Take(there).ToArray());
            ToStage(0);
            Until(() => _brain.Pins[0].Holds, 12f, "Its pin sticks");
            Assert.That(_brain.Pins[0].Needed, Is.EqualTo(notches));
        }

        [Test]
        public void ForFour_BothPinsMustBeNailed_FromTheFirstStageOn()
        {
            _brain.Fighters = 4;
            _brain.Together = true;
            Stand(new Vector3(0f, 5f, 0f), new Vector3(4f, 5f, -2f), new Vector3(-4f, 5f, -2f), new Vector3(0f, 5f, -6f));
            ToStage(0);
            Until(() => _brain.Pins[0].Holds && _brain.Pins[1].Holds, 14f, "Both stick");
            for (int pin = 0; pin < 2; pin++)
            {
                Assert.That(_brain.IsOpen, Is.False);
                while (_brain.Pins[pin].State == PinState.Stuck)
                {
                    _brain.Hammer(pin, heavy: true);
                }
            }

            Assert.That(_brain.Phase, Is.EqualTo(WrightPhase.Nailed));
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.NailedTwiceTime).Within(0.001f));
        }

        [Test]
        public void OfFour_ItLeavesNobodyAlone()
        {
            _brain.Fighters = 4;
            _brain.Together = true;
            Vector3[] places = { new Vector3(-9f, 0f, 6f), new Vector3(9f, 0f, 6f), new Vector3(-9f, 0f, -6f), new Vector3(9f, 0f, -6f) };
            Stand(places);
            ToStage(0);
            Run(90f);
            Assert.That(_strikes.Where(strike => strike.Blow == WrightBlow.Pin).Select(strike => strike.Id).Distinct(), Is.EquivalentTo(new[] { 0, 1, 2, 3 }));
        }

        [TestCase(2)]
        [TestCase(4)]
        public void SurroundedByFour_ItBatsHalfAsOften_AsByTwo(int there)
        {
            void Round() => Stand(Enumerable.Range(0, there).Select(i =>
            {
                Vector2 way = i % 2 == 0 ? -_brain.Facing : _brain.Facing, side = new Vector2(way.y, -way.x) * (i / 2 * 0.5f);
                Vector2 at = _brain.Position + (way + side).normalized * 1.9f;
                return new Vector3(at.x, 0f, at.y);
            }).ToArray());
            Round();
            ToStage(0);
            float last = -1f, least = float.MaxValue;
            int bats = 0;
            for (float t = 0f; t < 60f; t += Dt)
            {
                Round();
                WrightPhase before = _brain.Phase;
                Step();
                if (_brain.Phase == WrightPhase.Shove && before != WrightPhase.Shove)
                {
                    least = last >= 0f ? Mathf.Min(least, t - last) : least;
                    last = t;
                    bats++;
                }
            }

            Assert.That(bats, Is.GreaterThan(1));
            Assert.That(least, Is.GreaterThanOrEqualTo(_config.ShoveEvery * there * 0.5f));
        }

        [Test]
        public void OnTheHardest_ItTurnsBackMoreThanOnce_ButNotWithoutEnd([Values(0, 2)] int pressure)
        {
            _brain.Pressure = pressure;
            _brain.Tricks = pressure > 0 ? 1.7f : 1f;
            StayAway();
            ToStage(0);
            int turned = 0, most = 0;
            for (float t = 0f; t < 120f; t += Dt)
            {
                StayAway();
                Step();
                turned = _brain.Phase != WrightPhase.Round ? 0 : turned + _brain.Events.Count(one => one == WrightEvent.TurnedBack);
                most = Mathf.Max(most, turned);
            }

            Assert.That(most, pressure > 0 ? Is.InRange(2, 3) : Is.Zero);
        }

        [Test]
        public void HoweverLongTheRows_TheFightGoesOn([Values(1, 3, 4)] int there, [Values(0, 1, 2)] int stage)
        {
            _brain.Fighters = 4;
            _brain.Pressure = 2;
            _brain.Tricks = 1.7f;
            _brain.Together = there > 1;
            Vector3[] places = { new Vector3(-9f, 0f, 6f), new Vector3(3f, 0f, 1f), new Vector3(-6f, 0f, -6f), new Vector3(9f, 0f, -6f) };
            Stand(places.Take(there).ToArray());
            ToStage(stage, new[] { 1f, 1f, 1f, 1f, 1f });
            float same = 0f, most = 0f;
            WrightPhase phase = _brain.Phase;
            Run(120f, () =>
            {
                same = _brain.Phase == phase ? same + Dt : 0f;
                phase = _brain.Phase;
                most = Mathf.Max(most, same);
            });
            Assert.That(most, Is.LessThan(9f));
            Assert.That(_moves.Count, Is.GreaterThan(18), string.Join(" ", _moves));
            Assert.That(_moves, Does.Contain(WrightPhase.Cast));
            Assert.That(_moves.Contains(WrightPhase.Zip) || _moves.Contains(WrightPhase.Haul), Is.True, "And its line comes in again.");
        }
    }
}
