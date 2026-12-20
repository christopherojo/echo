using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class MeleeEnemyBrainTests
    {
        const float Dt = 1f / 120f;

        MeleeEnemyConfig _config;
        MeleeEnemyBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<MeleeEnemyConfig>();
            _brain = new MeleeEnemyBrain(_config, Vector2.up);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        static EnemySenses Target(Vector2 offset) => new EnemySenses(true, offset);

        void Run(float seconds, EnemySenses senses)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                _brain.Tick(Dt, senses);
            }
        }

        [Test]
        public void NoTarget_StaysIdleAndStill()
        {
            _brain.Tick(Dt, EnemySenses.None);

            Assert.That(_brain.State, Is.EqualTo(MeleeState.Idle));
            Assert.That(_brain.Velocity, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void FarTarget_ChasesAtMoveSpeed()
        {
            _brain.Tick(Dt, Target(new Vector2(0f, 8f)));

            Assert.That(_brain.State, Is.EqualTo(MeleeState.Chase));
            Assert.That(_brain.Velocity.y, Is.EqualTo(_config.MoveSpeed).Within(1e-4f));
        }

        [Test]
        public void TargetInRange_WindsUpThenLungesOnce()
        {
            EnemySenses senses = Target(new Vector2(0f, 1.5f));
            _brain.Tick(Dt, senses);
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Windup));
            Assert.That(_brain.IsTelegraphing, Is.True);

            Run(_config.WindupTime - 2f * Dt, senses);
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Windup), "No hitbox before the tell finishes.");
            Assert.That(_brain.Velocity, Is.EqualTo(Vector2.zero));

            int attackId = _brain.AttackId;
            float lunge = 0f;
            bool wasLive = false;
            for (int i = 0; i < 200 && _brain.State != MeleeState.Recover; i++)
            {
                _brain.Tick(Dt, senses);
                wasLive |= _brain.StrikeLiveThisTick;
                lunge += _brain.Velocity.magnitude * Dt;
            }

            Assert.That(wasLive, Is.True);
            Assert.That(_brain.AttackId, Is.EqualTo(attackId + 1));
            Assert.That(lunge, Is.EqualTo(_config.StrikeLungeDistance).Within(0.15f));
        }

        [Test]
        public void Recover_StandsStill_ThenChasesAgain()
        {
            EnemySenses senses = Target(new Vector2(0f, 1.5f));
            while (_brain.State != MeleeState.Recover)
            {
                _brain.Tick(Dt, senses);
            }

            Run(_config.RecoverTime - 2f * Dt, Target(new Vector2(0f, 8f)));
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Recover));
            Assert.That(_brain.Velocity, Is.EqualTo(Vector2.zero));

            Run(4f * Dt, Target(new Vector2(0f, 8f)));
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Chase));
        }

        [Test]
        public void Stagger_InterruptsWindup()
        {
            EnemySenses senses = Target(new Vector2(0f, 1.5f));
            Run(_config.WindupTime * 0.5f, senses);

            _brain.Stagger();
            Run(_config.StaggerDuration - 2f * Dt, senses);

            Assert.That(_brain.State, Is.EqualTo(MeleeState.Stagger));
            Assert.That(_brain.StrikeLiveThisTick, Is.False);
            Run(4f * Dt, senses);
            Assert.That(_brain.State, Is.Not.EqualTo(MeleeState.Stagger));
        }

        [Test]
        public void Windup_StopsTrackingNearTheEnd()
        {
            _brain.Tick(Dt, Target(new Vector2(0f, 1.5f)));
            Run(_config.WindupTime - _config.WindupLockTime + 0.02f, Target(new Vector2(0f, 1.5f)));
            Vector2 locked = _brain.Facing;

            Run(0.1f, Target(new Vector2(1.5f, 0f)));

            Assert.That(_brain.Facing, Is.EqualTo(locked), "A late sidestep should make it miss.");
        }

        [Test]
        public void Dead_DoesNothing()
        {
            _brain.Kill();
            _brain.Stagger();
            _brain.Tick(Dt, Target(new Vector2(0f, 1f)));

            Assert.That(_brain.State, Is.EqualTo(MeleeState.Dead));
            Assert.That(_brain.Velocity, Is.EqualTo(Vector2.zero));
        }
    }
}
