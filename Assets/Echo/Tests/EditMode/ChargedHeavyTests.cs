using Echo.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class ChargedHeavyTests
    {
        const float Dt = 1f / 240f;
        static readonly Vector2 Facing = Vector2.up;

        ComboConfig _config;
        ComboState _combo;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ComboConfig>();
            _combo = new ComboState(_config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        static ComboInput In(bool pressed, bool held, Vector2 move = default) =>
            new ComboInput(false, pressed, true, false, 0f, move, Facing, default, held);

        /// <summary>Presses heavy, keeps it held for <paramref name="seconds"/>, then lets go.</summary>
        void Hold(float seconds)
        {
            _combo.Tick(Dt, In(true, true));
            for (float t = 0f; t < seconds; t += Dt)
            {
                _combo.Tick(Dt, In(false, true));
            }

            _combo.Tick(Dt, In(false, false));
        }

        /// <summary>Lets the swing play out and returns the damage scale of its hitbox.</summary>
        float SwingDamageScale()
        {
            float scale = -1f;
            for (int i = 0; i < 2000 && _combo.IsAttacking; i++)
            {
                _combo.Tick(Dt, In(false, false));
                if (_combo.HitboxLiveThisTick)
                {
                    scale = _combo.HitboxDamageScale;
                }
            }

            return scale;
        }

        [Test]
        public void Holding_ChargesWithoutSwinging()
        {
            _combo.Tick(Dt, In(true, true));
            for (int i = 0; i < 120; i++)
            {
                _combo.Tick(Dt, In(false, true));
            }

            Assert.That(_combo.IsCharging, Is.True);
            Assert.That(_combo.Phase, Is.EqualTo(AttackPhase.Startup));
            Assert.That(_combo.Elapsed, Is.EqualTo(0f));
            Assert.That(_combo.HorizontalVelocity, Is.EqualTo(Vector2.zero), "Rooted while charging.");
        }

        [Test]
        public void Tap_IsAWeakSwing()
        {
            Hold(0f);

            Assert.That(_combo.ChargeLevel, Is.EqualTo(0));
            Assert.That(SwingDamageScale(), Is.EqualTo(_config.ChargeDamageScale[0]));
        }

        [Test]
        public void HoldPastFirstLevel_IsAFullSwing()
        {
            Hold(_config.ChargeLevelTimes[0] + 0.05f);

            Assert.That(_combo.ChargeLevel, Is.EqualTo(1));
            Assert.That(SwingDamageScale(), Is.EqualTo(_config.ChargeDamageScale[1]));
        }

        [Test]
        public void HoldPastSecondLevel_IsTheStrongestSwing()
        {
            Hold(_config.ChargeLevelTimes[1] + 0.05f);

            Assert.That(_combo.ChargeLevel, Is.EqualTo(2));
            Assert.That(SwingDamageScale(), Is.EqualTo(_config.ChargeDamageScale[2]));
        }

        [Test]
        public void EachLevel_SignalsOnce()
        {
            int levelUps = 0;
            _combo.Tick(Dt, In(true, true));
            for (float t = 0f; t < _config.ChargeLevelTimes[1] + 0.1f; t += Dt)
            {
                _combo.Tick(Dt, In(false, true));
                levelUps += _combo.ChargeLevelUpThisTick ? 1 : 0;
            }

            Assert.That(levelUps, Is.EqualTo(2));
        }

        [Test]
        public void HeldTooLong_ReleasesOnItsOwn()
        {
            _combo.Tick(Dt, In(true, true));
            bool released = false;
            for (float t = 0f; t < _config.ChargeMaxTime + 0.1f; t += Dt)
            {
                _combo.Tick(Dt, In(false, true));
                released |= _combo.ReleasedThisTick;
            }

            Assert.That(released, Is.True);
            Assert.That(_combo.IsCharging, Is.False);
        }

        [Test]
        public void Stick_AimsTheChargedSwing()
        {
            _combo.Tick(Dt, In(true, true));
            _combo.Tick(Dt, In(false, true, Vector2.right));

            Assert.That(_combo.AttackDirection, Is.EqualTo(Vector2.right));
        }

        [Test]
        public void Interrupt_LosesTheCharge()
        {
            _combo.Tick(Dt, In(true, true));
            _combo.Tick(Dt, In(false, true));

            _combo.Cancel();

            Assert.That(_combo.IsCharging, Is.False);
            Assert.That(_combo.IsAttacking, Is.False);
        }
    }
}
