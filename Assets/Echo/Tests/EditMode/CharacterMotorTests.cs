using Echo.Player;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class CharacterMotorTests
    {
        const float Dt = 1f / 240f;

        MovementConfig _config;
        CharacterMotor _motor;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<MovementConfig>();
            _motor = new CharacterMotor(_config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        static MotorInput Grounded(Vector2 move = default, bool pressed = false, bool held = false) =>
            new MotorInput(move, pressed, held, isGrounded: true);

        static MotorInput Airborne(Vector2 move = default, bool pressed = false, bool held = false) =>
            new MotorInput(move, pressed, held, isGrounded: false);

        void Repeat(MotorInput input, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                _motor.Tick(input, Dt);
            }
        }

        float HorizontalSpeed => new Vector2(_motor.Velocity.x, _motor.Velocity.z).magnitude;

        /// <summary>Jumps from the ground and integrates height until the character falls back to it.</summary>
        float SimulateJumpApex(float holdSeconds)
        {
            float height = 0f;
            float apex = 0f;
            float time = 0f;
            height += _motor.Tick(Grounded(pressed: true, held: true), Dt).y;

            while (height > 0f && time < 3f)
            {
                time += Dt;
                height += _motor.Tick(Airborne(held: time < holdSeconds), Dt).y;
                apex = Mathf.Max(apex, height);
            }

            return apex;
        }

        [Test]
        public void Run_FromRest_AcceleratesRatherThanSnapping()
        {
            _motor.Tick(Grounded(Vector2.right), Dt);

            Assert.That(HorizontalSpeed, Is.EqualTo(_config.GroundAcceleration * Dt).Within(1e-4f));
            Assert.That(HorizontalSpeed, Is.LessThan(_config.MaxRunSpeed));
        }

        [Test]
        public void Run_Held_ReachesMaxSpeedAndNoMore()
        {
            Repeat(Grounded(Vector2.right), 2f);

            Assert.That(HorizontalSpeed, Is.EqualTo(_config.MaxRunSpeed).Within(1e-3f));
            Assert.That(_motor.Velocity.x, Is.GreaterThan(0f));
        }

        [Test]
        public void Run_DiagonalInput_IsNotFasterThanStraight()
        {
            Repeat(Grounded(new Vector2(1f, 1f)), 2f);

            Assert.That(HorizontalSpeed, Is.EqualTo(_config.MaxRunSpeed).Within(1e-3f));
        }

        [Test]
        public void Run_Released_DeceleratesToStop()
        {
            Repeat(Grounded(Vector2.right), 2f);
            Repeat(Grounded(), 1f);

            Assert.That(HorizontalSpeed, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void Jump_Held_ReachesConfiguredHeight()
        {
            float apex = SimulateJumpApex(holdSeconds: 10f);

            Assert.That(apex, Is.EqualTo(_config.JumpHeight).Within(0.05f));
        }

        [Test]
        public void Jump_ReleasedEarly_IsLowerThanHeld()
        {
            float fullJump = SimulateJumpApex(holdSeconds: 10f);
            _motor = new CharacterMotor(_config);
            float shortHop = SimulateJumpApex(holdSeconds: 0.05f);

            Assert.That(shortHop, Is.LessThan(fullJump * 0.75f));
            Assert.That(shortHop, Is.GreaterThan(0f));
        }

        [Test]
        public void Jump_PressedShortlyBeforeLanding_IsBuffered()
        {
            Repeat(Airborne(), 0.5f);
            _motor.Tick(Airborne(pressed: true, held: true), Dt);
            Repeat(Airborne(held: true), _config.JumpBufferTime * 0.5f);

            _motor.Tick(Grounded(held: true), Dt);

            Assert.That(_motor.Velocity.y, Is.GreaterThan(0f));
        }

        [Test]
        public void Jump_PressedTooEarlyBeforeLanding_IsIgnored()
        {
            Repeat(Airborne(), 0.5f);
            _motor.Tick(Airborne(pressed: true, held: true), Dt);
            Repeat(Airborne(held: true), _config.JumpBufferTime * 1.5f);

            _motor.Tick(Grounded(held: true), Dt);

            Assert.That(_motor.Velocity.y, Is.LessThanOrEqualTo(0f));
        }

        [Test]
        public void Jump_ShortlyAfterLeavingLedge_StillWorks()
        {
            Repeat(Grounded(Vector2.right), 0.2f);
            Repeat(Airborne(Vector2.right), _config.CoyoteTime * 0.5f);

            _motor.Tick(Airborne(Vector2.right, pressed: true, held: true), Dt);

            Assert.That(_motor.Velocity.y, Is.GreaterThan(0f));
        }

        [Test]
        public void Jump_LongAfterLeavingLedge_DoesNothing()
        {
            Repeat(Grounded(Vector2.right), 0.2f);
            Repeat(Airborne(Vector2.right), _config.CoyoteTime * 1.5f);

            _motor.Tick(Airborne(Vector2.right, pressed: true, held: true), Dt);

            Assert.That(_motor.Velocity.y, Is.LessThan(0f));
        }

        [Test]
        public void Jump_HoldingButtonThroughLanding_DoesNotJumpAgain()
        {
            SimulateJumpApex(holdSeconds: 10f);

            Repeat(Grounded(held: true), 0.5f);

            Assert.That(_motor.Velocity.y, Is.LessThanOrEqualTo(0f));
        }

        [Test]
        public void Fall_SpeedIsCapped()
        {
            Repeat(Airborne(), 5f);

            Assert.That(_motor.Velocity.y, Is.EqualTo(-_config.MaxFallSpeed).Within(1e-4f));
        }

        [Test]
        public void CeilingHit_StopsUpwardVelocity()
        {
            _motor.Tick(Grounded(pressed: true, held: true), Dt);
            Assume.That(_motor.Velocity.y, Is.GreaterThan(0f));

            _motor.OnCeilingHit();

            Assert.That(_motor.Velocity.y, Is.EqualTo(0f));
        }
    }
}
