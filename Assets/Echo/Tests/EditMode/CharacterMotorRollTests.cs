using Echo.Player;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class CharacterMotorRollTests
    {
        const float Dt = 1f / 240f;
        static readonly Vector2 FacingForward = Vector2.up;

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

        static MotorInput Ground(Vector2 move = default, bool dodge = false, bool jump = false) =>
            new MotorInput(move, jump, jump, isGrounded: true, dodgePressed: dodge, facing: FacingForward);

        static MotorInput Air(Vector2 move = default, bool dodge = false) =>
            new MotorInput(move, false, false, isGrounded: false, dodgePressed: dodge, facing: FacingForward);

        Vector3 Repeat(MotorInput input, float seconds)
        {
            Vector3 travelled = Vector3.zero;
            for (float t = 0f; t < seconds; t += Dt)
            {
                travelled += _motor.Tick(input, Dt);
            }

            return travelled;
        }

        static Vector2 Horizontal(Vector3 v) => new Vector2(v.x, v.z);

        [Test]
        public void Roll_WithoutInput_GoesTheWayTheCharacterFaces()
        {
            _motor.Tick(Ground(dodge: true), Dt);

            Assert.That(_motor.IsRolling, Is.True);
            Assert.That(_motor.RollDirection, Is.EqualTo(FacingForward));
        }

        [Test]
        public void Roll_WithInput_GoesTheWayOfTheInput()
        {
            _motor.Tick(Ground(Vector2.right, dodge: true), Dt);

            Assert.That(_motor.RollDirection.x, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(_motor.Velocity.x, Is.GreaterThan(_config.MaxRunSpeed), "A roll should burst faster than running.");
        }

        [Test]
        public void Roll_TinyInput_UsesFacingInstead()
        {
            _motor.Tick(Ground(new Vector2(_config.RollInputDeadzone * 0.5f, 0f), dodge: true), Dt);

            Assert.That(_motor.RollDirection, Is.EqualTo(FacingForward));
        }

        [Test]
        public void Roll_CoversConfiguredDistanceInConfiguredTime()
        {
            Vector3 travelled = _motor.Tick(Ground(Vector2.right, dodge: true), Dt);
            float time = Dt;
            while (_motor.IsRolling && time < 2f)
            {
                travelled += _motor.Tick(Ground(Vector2.right), Dt);
                time += Dt;
            }

            Assert.That(time, Is.EqualTo(_config.RollDuration).Within(Dt * 1.5f));
            Assert.That(Horizontal(travelled).magnitude, Is.EqualTo(_config.RollDistance).Within(_config.RollDistance * 0.02f));
        }

        [Test]
        public void Roll_CannotBeSteered()
        {
            _motor.Tick(Ground(Vector2.right, dodge: true), Dt);
            Repeat(Ground(Vector2.left), _config.RollDuration * 0.5f);

            Assert.That(_motor.IsRolling, Is.True);
            Assert.That(_motor.Velocity.x, Is.GreaterThan(0f));
            Assert.That(_motor.Velocity.z, Is.EqualTo(0f).Within(1e-5f));
        }

        [Test]
        public void Roll_EndsAtEndSpeedAndHandsControlBack()
        {
            _motor.Tick(Ground(Vector2.right, dodge: true), Dt);
            Repeat(Ground(Vector2.right), _config.RollDuration);

            Assert.That(_motor.IsRolling, Is.False);
            Assert.That(Horizontal(_motor.Velocity).magnitude, Is.LessThanOrEqualTo(_config.MaxRunSpeed));

            Repeat(Ground(Vector2.up), 1f);
            Assert.That(_motor.Velocity.z, Is.EqualTo(_config.MaxRunSpeed).Within(1e-3f), "Normal running resumes after a roll.");
        }

        [Test]
        public void Roll_HoldingDodge_DoesNotRepeat()
        {
            _motor.Tick(Ground(Vector2.right, dodge: true), Dt);
            Repeat(Ground(Vector2.right), _config.RollDuration + 0.5f);

            Assert.That(_motor.IsRolling, Is.False);
        }

        [Test]
        public void Roll_PressedNearEndOfRoll_ChainsIntoNextRoll()
        {
            _motor.Tick(Ground(Vector2.right, dodge: true), Dt);
            Repeat(Ground(Vector2.right), _config.RollDuration - _config.RollBufferTime * 0.5f);
            _motor.Tick(Ground(Vector2.up, dodge: true), Dt);
            Repeat(Ground(Vector2.up), _config.RollBufferTime);

            Assert.That(_motor.IsRolling, Is.True);
            Assert.That(_motor.RollDirection, Is.EqualTo(Vector2.up), "Chained roll uses the input at the moment it starts.");
        }

        [Test]
        public void Roll_PressedEarlyInRoll_IsForgotten()
        {
            _motor.Tick(Ground(Vector2.right, dodge: true), Dt);
            _motor.Tick(Ground(Vector2.right, dodge: true), Dt);
            Repeat(Ground(Vector2.right), _config.RollDuration + 0.05f);

            Assert.That(_motor.IsRolling, Is.False);
        }

        [Test]
        public void Roll_InAir_DoesNotStart()
        {
            _motor.Tick(Air(Vector2.right, dodge: true), Dt);

            Assert.That(_motor.IsRolling, Is.False);
        }

        [Test]
        public void Roll_PressedJustBeforeLanding_StartsOnLanding()
        {
            _motor.Tick(Air(Vector2.right, dodge: true), Dt);
            Repeat(Air(Vector2.right), _config.RollBufferTime * 0.5f);

            _motor.Tick(Ground(Vector2.right), Dt);

            Assert.That(_motor.IsRolling, Is.True);
        }

        [Test]
        public void Roll_PressedTooLongBeforeLanding_IsIgnored()
        {
            _motor.Tick(Air(Vector2.right, dodge: true), Dt);
            Repeat(Air(Vector2.right), _config.RollBufferTime * 1.5f);

            _motor.Tick(Ground(Vector2.right), Dt);

            Assert.That(_motor.IsRolling, Is.False);
        }

        [Test]
        public void Jump_DuringRoll_IsBlocked()
        {
            _motor.Tick(Ground(Vector2.right, dodge: true), Dt);
            Repeat(Ground(Vector2.right), _config.RollDuration * 0.25f);

            _motor.Tick(Ground(Vector2.right, jump: true), Dt);

            Assert.That(_motor.Velocity.y, Is.LessThanOrEqualTo(0f));
        }

        [Test]
        public void Jump_PressedNearEndOfRoll_FiresWhenRollEnds()
        {
            _motor.Tick(Ground(Vector2.right, dodge: true), Dt);
            Repeat(Ground(Vector2.right), _config.RollDuration - _config.JumpBufferTime * 0.5f);
            _motor.Tick(Ground(Vector2.right, jump: true), Dt);

            Repeat(Ground(Vector2.right), _config.JumpBufferTime * 0.75f);

            Assert.That(_motor.IsRolling, Is.False);
            Assert.That(_motor.Velocity.y, Is.GreaterThan(0f));
        }

        [Test]
        public void Roll_OffALedge_KeepsRollingAndFalls()
        {
            _motor.Tick(Ground(Vector2.right, dodge: true), Dt);
            Repeat(Air(Vector2.right), _config.RollDuration * 0.4f);

            Assert.That(_motor.IsRolling, Is.True);
            Assert.That(_motor.Velocity.y, Is.LessThan(0f));
        }

        static MotorInput Locked(Vector2 lockedVelocity, bool dodge = false, bool jump = false) =>
            new MotorInput(Vector2.right, jump, jump, isGrounded: true, dodgePressed: dodge, facing: FacingForward,
                isLocked: true, lockedHorizontalVelocity: lockedVelocity);

        [Test]
        public void Locked_UsesExactlyTheLockedVelocity()
        {
            _motor.Tick(Locked(new Vector2(0f, 2f)), Dt);

            Assert.That(Horizontal(_motor.Velocity), Is.EqualTo(new Vector2(0f, 2f)));
        }

        [Test]
        public void Locked_BlocksRollAndJump()
        {
            _motor.Tick(Locked(Vector2.zero, dodge: true, jump: true), Dt);

            Assert.That(_motor.IsRolling, Is.False);
            Assert.That(_motor.Velocity.y, Is.LessThanOrEqualTo(0f));
        }

        [Test]
        public void Locked_RollPressedNearEnd_FiresWhenUnlocked()
        {
            _motor.Tick(Locked(Vector2.zero, dodge: true), Dt);
            _motor.Tick(Ground(Vector2.right), Dt);

            Assert.That(_motor.IsRolling, Is.True);
        }

        [Test]
        public void RollProgress_GoesFromZeroToOne()
        {
            Assert.That(_motor.RollProgress, Is.EqualTo(0f));
            _motor.Tick(Ground(dodge: true), Dt);
            Repeat(Ground(), _config.RollDuration * 0.5f);

            Assert.That(_motor.RollProgress, Is.EqualTo(0.5f).Within(0.02f));
        }

        [Test]
        public void CancelRoll_StopsRollingImmediately()
        {
            _motor.Tick(Ground(dodge: true), Dt);
            Assume.That(_motor.IsRolling, Is.True);

            _motor.CancelRoll();
            _motor.Tick(Ground(), Dt);

            Assert.That(_motor.IsRolling, Is.False);
            Assert.That(_motor.RollProgress, Is.EqualTo(0f));
        }

        [Test]
        public void GravityScale_SlowsFallingInTheAir()
        {
            var normal = new CharacterMotor(_config);
            var hanging = new CharacterMotor(_config);
            for (int i = 0; i < 24; i++)
            {
                normal.Tick(Air(), Dt);
                hanging.Tick(new MotorInput(Vector2.zero, false, false, false, facing: FacingForward, gravityScale: 0.3f), Dt);
            }

            Assert.That(hanging.Velocity.y, Is.EqualTo(normal.Velocity.y * 0.3f).Within(0.01f));
        }

        [Test]
        public void SetVerticalVelocity_SetsUpwardSpeed()
        {
            _motor.Tick(Air(), Dt);
            _motor.SetVerticalVelocity(2f);

            Assert.That(_motor.Velocity.y, Is.EqualTo(2f));
        }
    }
}
