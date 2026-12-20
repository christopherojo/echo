using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class BossBrainTests
    {
        const float Dt = 1f / 120f;

        BossConfig _config;
        BossBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<BossConfig>();
            _brain = new BossBrain(_config, Vector2.up);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        static EnemySenses At(float distance) => new EnemySenses(true, new Vector2(0f, distance));

        void Tick(EnemySenses senses, float health = 1f) => _brain.Tick(Dt, senses, health);

        void Run(float seconds, EnemySenses senses, float health = 1f)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                Tick(senses, health);
            }
        }

        void RunUntil(BossState state, EnemySenses senses, float maxSeconds = 10f)
        {
            for (float t = 0f; t < maxSeconds && _brain.State != state; t += Dt)
            {
                Tick(senses);
            }

            Assume.That(_brain.State, Is.EqualTo(state));
        }

        [Test]
        public void CloseTarget_Sweeps_HitboxLiveAfterWindup()
        {
            Tick(At(2f));
            Assert.That(_brain.State, Is.EqualTo(BossState.SweepWindup));
            Assert.That(_brain.IsTelegraphing, Is.True);

            Run(_config.SweepWindup - 2f * Dt, At(2f));
            Assert.That(_brain.SweepLiveThisTick, Is.False);

            RunUntil(BossState.Sweep, At(2f));
            Assert.That(_brain.SweepLiveThisTick, Is.True);
        }

        [Test]
        public void MidRangeTarget_WalksBriefly_ThenSlams()
        {
            Tick(At(8f));
            Assert.That(_brain.State, Is.EqualTo(BossState.Chase));
            Assert.That(_brain.Velocity.magnitude, Is.EqualTo(_config.MoveSpeed).Within(1e-3f));

            RunUntil(BossState.SlamWindup, At(8f));
            RunUntil(BossState.SlamLeap, At(8f));
            Assert.That(_brain.SlamOffset, Is.EqualTo(new Vector2(0f, 8f)));
        }

        [Test]
        public void Slam_LandsOnceAfterLeapTime_ThenAlternatesToCharge()
        {
            RunUntil(BossState.SlamLeap, At(8f));
            int landings = 0;
            for (float t = 0f; t < _config.SlamLeapTime + 0.1f; t += Dt)
            {
                Tick(At(8f));
                landings += _brain.SlamLandedThisTick ? 1 : 0;
            }

            Assert.That(landings, Is.EqualTo(1));
            RunUntil(BossState.ChargeWindup, At(8f));
        }

        [Test]
        public void SlamLeap_IsClampedToMaxDistance()
        {
            // Within slam reach but beyond max leap: lands short.
            float far = _config.SlamMaxDistance + 2f;
            RunUntil(BossState.SlamLeap, At(far));

            Assert.That(_brain.SlamOffset.magnitude, Is.EqualTo(_config.SlamMaxDistance).Within(1e-3f));
        }

        [Test]
        public void ChargeIntoWall_Stuns()
        {
            float far = _config.SlamMaxDistance + _config.SweepRange + 2f;
            RunUntil(BossState.Charge, At(far));
            Tick(At(far));
            Assert.That(_brain.Velocity.magnitude, Is.EqualTo(_config.ChargeSpeed).Within(1e-3f));

            _brain.ChargeBlocked();
            Assert.That(_brain.IsStunned, Is.True);

            Run(_config.WallStunTime - 2f * Dt, At(far));
            Assert.That(_brain.IsStunned, Is.True);
            Run(4f * Dt, At(far));
            Assert.That(_brain.IsStunned, Is.False);
        }

        [Test]
        public void ChargeBlocked_OutsideACharge_DoesNothing()
        {
            Tick(At(2f));
            _brain.ChargeBlocked();

            Assert.That(_brain.IsStunned, Is.False);
        }

        [Test]
        public void PoiseBreak_InterruptsAttackAndStuns_ThenGuardRefills()
        {
            Tick(At(2f));
            Assume.That(_brain.State, Is.EqualTo(BossState.SweepWindup));

            Assert.That(_brain.TakePoiseDamage(_config.Poise - 1f), Is.False);
            Assert.That(_brain.State, Is.EqualTo(BossState.SweepWindup), "Armoured: normal hits do not interrupt.");
            Assert.That(_brain.TakePoiseDamage(5f), Is.True);
            Assert.That(_brain.IsStunned, Is.True);
            Assert.That(_brain.TakePoiseDamage(100f), Is.False, "No re-break while stunned.");

            Run(_config.StaggerDuration + 2f * Dt, At(2f));
            Assert.That(_brain.IsStunned, Is.False);
            Assert.That(_brain.Poise, Is.EqualTo(_config.Poise));
        }

        [Test]
        public void Poise_RegeneratesAfterDelay()
        {
            _brain.TakePoiseDamage(40f);
            Run(_config.PoiseRegenDelay - 0.1f, EnemySenses.None);
            Assert.That(_brain.Poise, Is.EqualTo(_config.Poise - 40f).Within(1e-3f));

            Run(0.1f + 40f / _config.PoiseRegenRate + 0.1f, EnemySenses.None);
            Assert.That(_brain.Poise, Is.EqualTo(_config.Poise));
        }

        [Test]
        public void PhaseTwo_SummonsOnce_AndShortensWindups()
        {
            Tick(At(20f), 0.6f);
            Assert.That(_brain.IsPhaseTwo, Is.False);

            int summons = 0;
            for (int i = 0; i < 10; i++)
            {
                Tick(At(2f), 0.4f);
                summons += _brain.SummonThisTick ? 1 : 0;
            }

            Assert.That(summons, Is.EqualTo(1));
            Assert.That(_brain.IsPhaseTwo, Is.True);

            var fresh = new BossBrain(_config, Vector2.up);
            fresh.Tick(Dt, At(2f), 0.4f);
            float windup = 0f;
            while (fresh.State == BossState.SweepWindup && windup < 5f)
            {
                fresh.Tick(Dt, At(2f), 0.4f);
                windup += Dt;
            }

            Assert.That(windup, Is.EqualTo(_config.SweepWindup * _config.PhaseTwoWindupMultiplier).Within(2f * Dt));
        }

        [Test]
        public void Dead_DoesNothing()
        {
            _brain.Kill();
            Tick(At(2f));

            Assert.That(_brain.State, Is.EqualTo(BossState.Dead));
            Assert.That(_brain.TakePoiseDamage(500f), Is.False);
        }
    }
}
