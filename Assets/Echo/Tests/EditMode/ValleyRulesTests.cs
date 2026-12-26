using Echo.Valley;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Lost Valley's plain rules: the last morning, the mill's wheel, the pole for two, and the place in the queue.</summary>
    public class ValleyRulesTests
    {
        const float Step = 0.02f;

        ValleyConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<ValleyConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        // ---- the morning ---------------------------------------------------------------------------------------------------

        static void Wait(Morning morning, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                morning.Tick(Step);
            }
        }

        [Test]
        public void TheFirstHome_GivesTheNearestStretch_WhicheverItIs([Values(0, 1, 2)] int first)
        {
            var morning = new Morning(_config, 3, 12);
            Assert.That(morning.Rest(first), Is.True);
            Assert.That(morning.Stretch(first), Is.Zero);
            Wait(morning, morning.ArchesFrom + 4f * _config.ArchGap + _config.ArchTime + 0.1f);
            for (int arch = 0; arch < 12; arch++)
            {
                Assert.That(morning.Arch(arch), Is.EqualTo(arch < 4 ? 1f : 0f), $"Arch {arch}");
            }

            Assert.That(morning.Finished, Is.False);
        }

        [Test]
        public void ArchesRise_OnlyAfterTheHomeIsFinished_AndOneAfterTheOther()
        {
            var morning = new Morning(_config, 3, 12);
            morning.Rest(1);
            Wait(morning, morning.ArchesFrom - 0.1f);
            Assert.That(morning.Arch(0), Is.Zero);
            Wait(morning, 0.1f + _config.ArchGap + 0.1f);
            Assert.That(morning.Arch(0), Is.GreaterThan(morning.Arch(1)));
            Assert.That(morning.Arch(1), Is.GreaterThan(0f));
            Assert.That(morning.Arch(3), Is.Zero);
        }

        [Test]
        public void AHome_RestsOnlyOnce_AndAllThreeFinishTheMorning()
        {
            var morning = new Morning(_config, 3, 12);
            Assert.That(morning.Rest(2), Is.True);
            Assert.That(morning.Rest(2), Is.False);
            Assert.That(morning.AtRest, Is.EqualTo(1));
            Assert.That(morning.IsAtRest(0), Is.False);
            morning.Rest(0);
            morning.Rest(1);
            Assert.That(morning.Finished, Is.True);
            Wait(morning, 20f);
            Assert.That(morning.Kite, Is.EqualTo(3f).Within(1e-3f));
            Assert.That(morning.Arch(11), Is.EqualTo(1f));
        }

        [Test]
        public void TheHaze_ClearsOnlyFromTheSlopeOfAHomeAtRest()
        {
            var morning = new Morning(_config, 3, 12);
            morning.Rest(1);
            Wait(morning, _config.ClearTime * 0.5f);
            Assert.That(morning.Clear(1), Is.EqualTo(0.5f).Within(0.05f));
            Assert.That(morning.Clear(0), Is.Zero);
        }

        // ---- the wheel -----------------------------------------------------------------------------------------------------

        static void Turn(WheelWork wheel, float seconds, bool held, bool atRest = false)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                wheel.Tick(Step, held, atRest);
            }
        }

        [Test]
        public void TheWheel_ThrowsWhoRidesIt_UntilSomebodyBrakes_AndThrowsAgainOnceTheyLetGo()
        {
            var wheel = new WheelWork(_config);
            Assert.That(wheel.Throws, Is.True);
            Turn(wheel, 1.2f, held: true);
            Assert.That(wheel.Throws, Is.False);
            Assert.That(wheel.Speed, Is.EqualTo(_config.HeldSpin).Within(1e-3f));

            // The water takes a moment: long enough to step off, not to dawdle.
            Turn(wheel, 0.8f, held: false);
            Assert.That(wheel.Throws, Is.False);
            Turn(wheel, 2f, held: false);
            Assert.That(wheel.Throws, Is.True);
        }

        [Test]
        public void TheWheel_AtRest_TurnsSlowlyForGood()
        {
            var wheel = new WheelWork(_config);
            Turn(wheel, 6f, held: false, atRest: true);
            Assert.That(wheel.Speed, Is.EqualTo(_config.RestSpin).Within(1e-3f));
        }

        [TestCase(true, 1, 1, true, Description = "One holds it, one rides")]
        [TestCase(false, 1, 1, false, Description = "The one above does something else")]
        [TestCase(false, 0, 2, true, Description = "Both below: driftwood jams it")]
        [TestCase(false, 0, 1, true, Description = "One alone")]
        [TestCase(false, 2, 0, false, Description = "Nobody needs it")]
        public void TheBrake_IsNeverOutOfReachOfWhoeverIsBelow(bool held, int above, int below, bool on) =>
            Assert.That(WheelWork.Brake(held, above, below), Is.EqualTo(on));

        // ---- the pole ------------------------------------------------------------------------------------------------------

        PoleWork Pole() => new PoleWork(Vector2.zero, Vector2.right, _config.Grip);

        [Test]
        public void Two_CarryItBetweenThem_AndItTurnsWithThem()
        {
            PoleWork pole = Pole();
            Assert.That(pole.Carry(new Vector2(0f, 0f), new Vector2(0f, 2f * _config.Grip), _config.Slack), Is.True);
            Assert.That(pole.Middle, Is.EqualTo(new Vector2(0f, _config.Grip)));
            Assert.That(Vector2.Dot(pole.Along, Vector2.up), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void ItSlips_WhenTheyWalkApart()
        {
            PoleWork pole = Pole();
            float far = 2f * _config.Grip + _config.Slack;
            Assert.That(pole.Carry(Vector2.zero, new Vector2(far - 0.05f, 0f), _config.Slack), Is.True);
            Assert.That(pole.Carry(Vector2.zero, new Vector2(far + 0.05f, 0f), _config.Slack), Is.False);
        }

        [Test]
        public void One_DragsItByAnEnd_AndTheOtherTrails([Values(0, 1)] int end)
        {
            PoleWork pole = Pole();
            Vector2 hand = pole.Hand(end);
            for (int i = 0; i < 400; i++)
            {
                hand += new Vector2(0f, 0.05f);
                pole.Drag(end, hand);
            }

            Assert.That((pole.Hand(end) - hand).magnitude, Is.LessThan(1e-3f), "It stays in their hand.");
            Vector2 trail = pole.Hand(1 - end) - hand;
            Assert.That(trail.magnitude, Is.EqualTo(2f * _config.Grip).Within(1e-3f), "It keeps its length.");
            Assert.That(trail.y, Is.LessThan(-1.9f * _config.Grip), "It has come round behind them.");
        }

        [Test]
        public void ItLies_WhereItIsPut()
        {
            PoleWork pole = Pole();
            pole.Drag(0, new Vector2(9f, 4f));
            pole.Put(new Vector2(3f, 2f), new Vector2(0f, 5f));
            Assert.That(pole.Middle, Is.EqualTo(new Vector2(3f, 2f)));
            Assert.That(pole.Hand(1), Is.EqualTo(new Vector2(3f, 2f + _config.Grip)));
        }

        // ---- taken up by standing still ------------------------------------------------------------------------------------------

        [Test]
        public void ItIsTaken_ByStandingThereLongEnough_AndTheRingOpensAgainOtherwise()
        {
            var taking = new StandWork();
            for (float t = 0f; t < _config.TakeTime * 0.7f; t += Step)
            {
                Assert.That(taking.Tick(Step, true, _config.TakeTime), Is.False);
            }

            Assert.That(taking.Share, Is.InRange(0.65f, 0.8f));
            for (float t = 0f; t < _config.TakeTime; t += Step)
            {
                Assert.That(taking.Tick(Step, false, _config.TakeTime), Is.False);
            }

            Assert.That(taking.Share, Is.Zero, "They stepped away.");
            float stood = 0f;
            while (stood < 5f && !taking.Tick(Step, true, _config.TakeTime))
            {
                stood += Step;
            }

            Assert.That(stood, Is.EqualTo(_config.TakeTime).Within(0.05f));
            Assert.That(taking.Share, Is.Zero, "It begins anew.");
        }

        // ---- what is left lying ------------------------------------------------------------------------------------------------

        static readonly Vector3 There = new Vector3(20f, 0f, 0f);

        Stray Left() => new Stray(_config.ReturnAfter, _config.ReturnNear);

        /// <summary>How long until it goes back (s), or -1 if it stays there for a minute.</summary>
        static float GoesAfter(Stray stray, float nearest, bool lost = false, Vector3 speed = default)
        {
            Vector3 at = There;
            for (float t = 0f; t < 60f; t += Step)
            {
                at += speed * Step;
                if (stray.Tick(Step, at, Vector3.zero, nearest, lost))
                {
                    return t;
                }
            }

            return -1f;
        }

        [Test]
        public void LeftLyingAlone_ItGoesBack_AfterAFewSeconds() => Assert.That(GoesAfter(Left(), nearest: 12f), Is.EqualTo(6f).Within(0.1f));

        [Test]
        public void WithSomebodyBesideIt_OrWhileItMoves_ItStays()
        {
            Assert.That(GoesAfter(Left(), nearest: 4.9f), Is.EqualTo(-1f), "Not under their nose");
            Assert.That(GoesAfter(Left(), nearest: 30f, speed: Vector3.right), Is.EqualTo(-1f), "It still moves");
        }

        [Test]
        public void InTheWater_ItGoesBackAtOnce() => Assert.That(GoesAfter(Left(), nearest: 1f, lost: true), Is.Zero);

        [Test]
        public void WhereItBelongs_ItStays()
        {
            Stray stray = Left();
            for (float t = 0f; t < 30f; t += Step)
            {
                Assert.That(stray.Tick(Step, Vector3.right * 0.2f, Vector3.zero, 50f, false), Is.False);
            }
        }

        [Test]
        public void WhoeverComesByInBetween_GivesItItsTimeAgain()
        {
            Stray stray = Left();
            for (float t = 0f; t < 5f; t += Step)
            {
                Assert.That(stray.Tick(Step, There, Vector3.zero, 12f, false), Is.False);
            }

            stray.Tick(Step, There, Vector3.zero, 3f, false);
            Assert.That(GoesAfter(stray, nearest: 12f), Is.EqualTo(6f).Within(0.1f));
        }

        // ---- the fallen line -----------------------------------------------------------------------------------------------------

        [Test]
        public void TheFallenLine_GoesFromNailToHand_IntoTheGrass_AndUpAgain()
        {
            var line = new FallenLine(-3.4f, -2.6f, -4.6f);
            Assert.That(line.At(-FallenLine.Half), Is.Zero.Within(1e-3f));
            Assert.That(line.At(-3.4f), Is.EqualTo(-2.6f).Within(1e-3f), "She holds it.");
            Assert.That(line.At(2f), Is.EqualTo(-4.6f).Within(1e-3f), "It lies there.");
            Assert.That(line.At(FallenLine.Half), Is.Zero.Within(1e-3f));
            for (float x = -10f; x < 9.9f; x += 0.1f)
            {
                Assert.That(Mathf.Abs(line.At(x + 0.1f) - line.At(x)), Is.LessThan(0.25f), $"In one piece at {x}");
            }
        }

        [Test]
        public void NothingOnIt_IsUnderTheGround_AndWholeItIsAsItWasDrawn()
        {
            var line = new FallenLine(-3.4f, -2.6f, -4.6f);
            for (float x = -9.5f; x < 9.6f; x += 0.5f)
            {
                var hem = new Vector3(x, FallenLine.Whole(x) - 1.7f, 0.1f);
                Assert.That(line.Hang(hem, 1f, -4.6f).y, Is.GreaterThanOrEqualTo(-4.6f));
                Assert.That((line.Hang(hem, 0f, -4.6f) - hem).magnitude, Is.LessThan(1e-4f));
            }
        }

        // ---- the queue -----------------------------------------------------------------------------------------------------

        static void Stand(GuestWork guest, float seconds, bool somebody, bool alone = false)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                guest.Tick(Step, somebody, alone);
            }
        }

        [Test]
        public void SomebodyStandsThere_UntilTheBreadIsGiven_AndSoonerAlone([Values(false, true)] bool alone)
        {
            var guest = new GuestWork(_config);
            float time = alone ? _config.GuestTimeAlone : _config.GuestTime;
            Stand(guest, time - 0.3f, true, alone);
            Assert.That(guest.Done, Is.False);
            Stand(guest, 0.6f, true, alone);
            Assert.That(guest.Done, Is.True);
        }

        [Test]
        public void AStepAside_CostsNothing_ButWhoStaysAwayLosesTheirPlaceSlowly()
        {
            var guest = new GuestWork(_config);
            Stand(guest, _config.GuestTime * 0.5f, true);
            float share = guest.Share;
            Stand(guest, _config.GuestGrace * 0.8f, false);
            Assert.That(guest.Share, Is.EqualTo(share), "A roll out of a blow's way is free.");
            Stand(guest, _config.GuestGrace + 2f, false);
            Assert.That(guest.Share, Is.LessThan(share));
            Assert.That(guest.Share, Is.GreaterThan(share * 0.6f));
        }

        // ---- the Hounds' ways ----

        [Test]
        public void AWay_IsAsLongAsItsPieces_AndIsFollowedPieceByPiece()
        {
            var way = new RunWay(new[] { Vector3.zero, new Vector3(0f, 0f, 4f), new Vector3(3f, 0f, 4f) });
            Assert.That(way.Length, Is.EqualTo(7f).Within(1e-4f));
            Assert.That(way.At(0f, out Vector3 first), Is.EqualTo(Vector3.zero));
            Assert.That(first, Is.EqualTo(Vector3.forward));
            Assert.That(Vector3.Distance(way.At(5.5f, out Vector3 second), new Vector3(1.5f, 0f, 4f)), Is.LessThan(1e-4f));
            Assert.That(second, Is.EqualTo(Vector3.right));
            Assert.That(Vector3.Distance(way.At(99f, out _), new Vector3(3f, 0f, 4f)), Is.LessThan(1e-4f), "No further than its end.");
        }
    }
}
