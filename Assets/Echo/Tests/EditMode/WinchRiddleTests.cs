using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The runaway winch before the Cablewright's bridge.</summary>
    public class WinchRiddleTests
    {
        const float Step = 1f / 60f;
        LastSpanConfig _config;
        WinchRiddle _winch;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<LastSpanConfig>();
            _winch = new WinchRiddle(_config, new Vector2(-4.9f, -1.6f), new Vector2(4.9f, 1.6f));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        float Until(System.Func<bool> done, int players, float most = 20f)
        {
            float t = 0f;
            for (; t < most && !done(); t += Step)
            {
                _winch.Tick(Step, players);
            }

            Assert.That(done(), Is.True, $"after {most} s: {_winch.State}");
            return t;
        }

        void Nail(int pin) => _winch.Pins[pin].Hammer(_config.Notches);

        [Test]
        public void Alone_AnyOnePin_HoldsIt_AndTheBridgeComesUp([Values(0, 1)] int pin)
        {
            Until(() => _winch.Speed >= _config.TurnSpeed.x, 1);
            Nail(pin);
            Until(() => _winch.State == WinchState.Held, 1, 360f / _config.TurnSpeed.x + 0.5f);
            Assert.That(_winch.Caught, Is.EqualTo(new[] { pin }));
            Assert.That(Mathf.DeltaAngle(_winch.Angle, WinchRiddle.AngleOf(_winch.Pins[pin].Position)), Is.EqualTo(0f).Within(0.1f), "The line lies on its pin.");
            Assert.That(Until(() => _winch.Hauled >= 1f, 1), Is.EqualTo(_config.HaulTime).Within(0.1f));
        }

        [Test]
        public void ForTwo_ItSwingsTwoLines_AndNeedsBothPins()
        {
            Until(() => _winch.Grown(1) >= 1f && _winch.Speed >= _config.TurnSpeed.y, 2);
            Nail(0);
            Until(() => _winch.State == WinchState.Strains, 2);
            Nail(1);
            _winch.Tick(Step, 2);
            Assert.That(_winch.State, Is.EqualTo(WinchState.Held), "The other finished theirs while it strained.");
        }

        [Test]
        public void ForTwo_OnePinAlone_ComesUpAgain()
        {
            Until(() => _winch.Grown(1) >= 1f, 2);
            Nail(1);
            Until(() => _winch.State == WinchState.Strains, 2);
            float held = Until(() => _winch.State == WinchState.Spins, 2);
            Assert.That(held, Is.EqualTo(_config.HoldTime).Within(0.1f));
            Assert.That(_winch.Torn, Is.EqualTo(new[] { 1 }));
            Assert.That(_winch.Pins[1].State, Is.EqualTo(PinState.Stuck));
            Assert.That(_winch.Pins[1].Notches, Is.EqualTo(_config.Notches - _config.Torn));
            for (float t = 0f; t < 0.5f; t += Step)
            {
                _winch.Tick(Step, 2);
                Assert.That(_winch.State, Is.EqualTo(WinchState.Spins), "It is not caught again on the same pin.");
            }
        }

        [Test]
        public void WhenOnlyOneIsLeftStanding_OnePinIsEnough()
        {
            Until(() => _winch.Grown(1) >= 1f, 2);
            Nail(0);
            Until(() => _winch.State == WinchState.Strains, 2);
            _winch.Tick(Step, 1);
            Assert.That(_winch.State, Is.EqualTo(WinchState.Held));
        }

        [Test]
        public void ALineOverALoosePin_WrenchesItUp()
        {
            _winch.Pins[0].Hammer(3);
            Until(() => _winch.Wrenched.Count > 0 && _winch.Wrenched[0] == 0, 1);
            Assert.That(_winch.Pins[0].Notches, Is.EqualTo(3 - _config.Wrench));
        }

        [Test]
        public void ItStrikesOnceARound_WhoeverStands_AndNobodyWhoJumps([Values(1, 2)] int players)
        {
            Until(() => _winch.Speed > 60f && _winch.Grown(players - 1) >= 1f, players);
            int stood = 0, jumped = 0, outside = 0;
            float round = 360f / (players == 2 ? _config.TurnSpeed.y : _config.TurnSpeed.x);
            for (float t = 0f; t < round * 2f; t += Step)
            {
                _winch.Tick(Step, players);
                stood += _winch.Strikes(0, new Vector2(0f, 4f), 0f) ? 1 : 0;
                jumped += _winch.Strikes(1, new Vector2(0f, 4f), _config.LineHeight + 0.1f) ? 1 : 0;
                outside += _winch.Strikes(2, new Vector2(0f, _config.LineLength + 0.6f), 0f) ? 1 : 0;
            }

            Assert.That(stood, Is.EqualTo(2 * players).Within(1));
            Assert.That(jumped, Is.Zero);
            Assert.That(outside, Is.Zero);
        }

        [Test]
        public void Held_ItStrikesNobody()
        {
            Nail(0);
            Until(() => _winch.State == WinchState.Held, 1);
            for (float angle = 0f; angle < 360f; angle += 10f)
            {
                _winch.Tick(Step, 1);
                Assert.That(_winch.Strikes(0, Quaternion.Euler(0f, 0f, angle) * Vector2.right * 4f, 0f), Is.False);
            }
        }

        // ---- three and four -------------------------------------------------------------------------------------------------------

        /// <summary>As the scene builds it: two more pins, a quarter turn from the others.</summary>
        void Cross() => _winch = new WinchRiddle(_config, new Vector2(-4.9f, -1.6f), new Vector2(4.9f, 1.6f), new Vector2(-1.6f, 4.9f), new Vector2(1.6f, -4.9f));

        [TestCase(1, 2, 1)]
        [TestCase(2, 2, 2)]
        [TestCase(3, 4, 4)]
        [TestCase(4, 4, 4)]
        public void ForMoreThanTwo_ThereAreTwoMorePins_AndACrossOfLines(int players, int pins, int lines)
        {
            Cross();
            Until(() => _winch.Grown(lines - 1) >= 1f, players);
            Assert.That(_winch.PinsUp, Is.EqualTo(pins));
            Assert.That(_winch.Lines, Is.EqualTo(lines));
        }

        [Test]
        public void ForMoreThanTwo_AsManyPinsMustHold_AsThereArePlayers([Values(3, 4)] int players)
        {
            Cross();
            Until(() => _winch.Grown(3) >= 1f && _winch.Speed >= _config.TurnSpeedCross, players);
            for (int pin = 0; pin < players - 1; pin++)
            {
                Nail(pin);
            }

            Until(() => _winch.State == WinchState.Strains, players);
            Assert.That(_winch.Caught.Count, Is.EqualTo(players - 1), "Every one of them has caught a line.");
            for (int pin = 0; pin < players; pin++)
            {
                float place = WinchRiddle.AngleOf(_winch.Pins[pin].Position);
                bool lies = false;
                for (int line = 0; line < _winch.Lines; line++)
                {
                    lies |= Mathf.Abs(Mathf.DeltaAngle(place, _winch.LineAngle(line, 5f))) < 0.1f;
                }

                Assert.That(lies, Is.True, $"There is a line at pin {pin}.");
            }

            Nail(players - 1);
            _winch.Tick(Step, players);
            Assert.That(_winch.State, Is.EqualTo(WinchState.Held));
        }

        [Test]
        public void OfFour_WithOneMissing_AllComeUpAgain()
        {
            Cross();
            Until(() => _winch.Grown(3) >= 1f, 4);
            Nail(0);
            Nail(2);
            Nail(3);
            Until(() => _winch.State == WinchState.Strains, 4);
            Until(() => _winch.State == WinchState.Spins, 4);
            Assert.That(_winch.Torn, Is.EquivalentTo(new[] { 0, 2, 3 }));
        }

        [Test]
        public void WhenOneOfFourIsDown_ThreePinsAreEnough_AndThePinsStay()
        {
            Cross();
            Until(() => _winch.Grown(3) >= 1f, 4);
            Nail(1);
            Nail(2);
            Nail(3);
            Until(() => _winch.State == WinchState.Strains, 4);
            _winch.Tick(Step, 3, 4);
            Assert.That(_winch.State, Is.EqualTo(WinchState.Held));

            Cross();
            Until(() => _winch.Grown(3) >= 1f, 4);
            _winch.Tick(Step, 2, 4);
            Assert.That(_winch.Lines, Is.EqualTo(2));
            Assert.That(_winch.PinsUp, Is.EqualTo(4), "Nobody's pin vanishes under their blade.");
        }

        [Test]
        public void ForFour_ALineComesByAsOftenAsForTwo()
        {
            Assert.That(360f / (4 * _config.TurnSpeedCross), Is.EqualTo(360f / (2 * _config.TurnSpeed.y)).Within(0.4f));
            Cross();
            Until(() => _winch.Speed > 40f && _winch.Grown(3) >= 1f, 4);
            int stood = 0;
            for (float t = 0f; t < 720f / _config.TurnSpeedCross; t += Step)
            {
                _winch.Tick(Step, 4);
                stood += _winch.Strikes(3, new Vector2(3f, 3f), 0f) ? 1 : 0;
            }

            Assert.That(stood, Is.EqualTo(8).Within(1));
        }

        [Test]
        public void WithOnlyTwoPins_ThreeDoItAsTwo()
        {
            Until(() => _winch.Grown(1) >= 1f, 3);
            Assert.That(_winch.Lines, Is.EqualTo(2));
            Nail(0);
            Nail(1);
            Until(() => _winch.State == WinchState.Held, 3);
        }

        [Test]
        public void Finished_ItIsHeldAtOnce()
        {
            _winch.Finish();
            _winch.Tick(Step, 2);
            Assert.That(_winch.State, Is.EqualTo(WinchState.Held));
            Assert.That(_winch.Hauled, Is.EqualTo(1f));
            Assert.That(_winch.Pins[0].State, Is.EqualTo(PinState.Nailed));
        }
    }
}
