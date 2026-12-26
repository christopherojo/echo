using Echo.Player;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class PlayerGesturesTests
    {
        const float Frame = 1f / 60f;

        static GestureInput Standing => new GestureInput { Grounded = true };

        static void Run(PlayerGestures gestures, GestureInput now, float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                gestures.Tick(Frame, now);
            }
        }

        [Test]
        public void CallingTheEcho_LiftsTheArmOnce_WhileItWaits()
        {
            var gestures = new PlayerGestures();
            GestureInput now = Standing;
            now.EchoCalled = true;

            Run(gestures, now, 0.15f);
            Assert.That(gestures.Arms, Is.EqualTo(ArmGesture.Call));
            Assert.That(gestures.Weight, Is.EqualTo(1f));

            Run(gestures, now, 1f);
            Assert.That(gestures.Arms, Is.EqualTo(ArmGesture.None), "The echo still waits, the arm is down again.");
        }

        [Test]
        public void AnAttack_TakesTheArmsBackAtOnce()
        {
            var gestures = new PlayerGestures();
            GestureInput now = Standing;
            now.Drinking = true;
            Run(gestures, now, 0.3f);
            Assert.That(gestures.Arms, Is.EqualTo(ArmGesture.Drink));

            now.Busy = true;
            Run(gestures, now, 0.06f);

            Assert.That(gestures.Weight, Is.Zero);
        }

        [Test]
        public void CallingWithSomethingInTheirHands_GoesBackToCarryingIt()
        {
            var gestures = new PlayerGestures();
            GestureInput now = Standing;
            now.Load = ArmGesture.Lantern;
            Run(gestures, now, 0.3f);
            Assert.That(gestures.Arms, Is.EqualTo(ArmGesture.Lantern));

            now.EchoCalled = true;
            gestures.Tick(Frame, now);
            Assert.That(gestures.Arms, Is.EqualTo(ArmGesture.Call));

            Run(gestures, now, PlayerGestures.CallTime);
            Assert.That(gestures.Arms, Is.EqualTo(ArmGesture.Lantern));
            Assert.That(gestures.Weight, Is.EqualTo(1f));
        }

        [Test]
        public void OnlyARealFall_BendsTheKnees()
        {
            var gestures = new PlayerGestures();
            var air = new GestureInput { Speed = 5f };

            Run(gestures, air, 0.1f);
            gestures.Tick(Frame, Standing);
            Assert.That(gestures.Lands, Is.False, "Off a kerb.");

            Run(gestures, air, 0.5f);
            gestures.Tick(Frame, Standing);
            Assert.That(gestures.Lands, Is.True, "Down from a jump.");

            Run(gestures, Standing, 0.2f);
            Assert.That(gestures.Lands, Is.False);
        }

        [Test]
        public void LooksRound_AfterStandingAbout_UntilAnythingHappens()
        {
            var gestures = new PlayerGestures();
            Run(gestures, Standing, PlayerGestures.RestsAfter - 0.5f);
            Assert.That(gestures.Rests, Is.False);
            Run(gestures, Standing, 1f);
            Assert.That(gestures.Rests, Is.True);

            GestureInput now = Standing;
            now.Speed = 3f;
            gestures.Tick(Frame, now);

            Assert.That(gestures.Rests, Is.False);
        }
    }
}
