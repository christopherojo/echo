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
            EnemySenses senses = Target(new Vector2(0f, 2f));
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
            EnemySenses senses = Target(new Vector2(0f, 2f));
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
            EnemySenses senses = Target(new Vector2(0f, 2f));
            Run(_config.WindupTime * 0.5f, senses);

            _brain.TakeHit(interrupts: true);
            Run(_config.StaggerDuration - 2f * Dt, senses);

            Assert.That(_brain.State, Is.EqualTo(MeleeState.Stagger));
            Assert.That(_brain.StrikeLiveThisTick, Is.False);
            Run(4f * Dt, senses);
            Assert.That(_brain.State, Is.Not.EqualTo(MeleeState.Stagger));
        }

        [Test]
        public void Windup_StopsTrackingNearTheEnd()
        {
            _brain.Tick(Dt, Target(new Vector2(0f, 2f)));
            Run(_config.WindupTime - _config.WindupLockTime + 0.02f, Target(new Vector2(0f, 2f)));
            Vector2 locked = _brain.Facing;

            Run(0.1f, Target(new Vector2(1.5f, 0f)));

            Assert.That(_brain.Facing, Is.EqualTo(locked), "A late sidestep should make it miss.");
        }

        [Test]
        public void Dead_DoesNothing()
        {
            _brain.Kill();
            _brain.TakeHit(interrupts: true);
            _brain.Tick(Dt, Target(new Vector2(0f, 1f)));

            Assert.That(_brain.State, Is.EqualTo(MeleeState.Dead));
            Assert.That(_brain.Velocity, Is.EqualTo(Vector2.zero));
        }

        void RunUntil(MeleeState state, EnemySenses senses)
        {
            for (int i = 0; i < 2000 && _brain.State != state; i++)
            {
                _brain.Tick(Dt, senses);
            }

            Assert.That(_brain.State, Is.EqualTo(state));
        }

        [Test]
        public void CloseTarget_GetsTheWideCut_FartherTarget_GetsTheLunge()
        {
            RunUntil(MeleeState.Windup, Target(new Vector2(0f, 1f)));
            Assert.That(_brain.Attack, Is.EqualTo(MeleeAttackKind.Cut));
            Run(_config.WindupTime + 0.05f, Target(new Vector2(0f, 1f)));
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Windup), "The cut has its own, longer wind-up.");

            var other = new MeleeEnemyBrain(_config, Vector2.up);
            other.Tick(Dt, Target(new Vector2(0f, 2f)));
            Assert.That(other.Attack, Is.EqualTo(MeleeAttackKind.Lunge));
        }

        [Test]
        public void SameAttack_NeverThreeTimesInARow()
        {
            EnemySenses close = Target(new Vector2(0f, 1f));
            var attacks = new System.Collections.Generic.List<MeleeAttackKind>();
            for (int i = 0; i < 6; i++)
            {
                RunUntil(MeleeState.Windup, close);
                attacks.Add(_brain.Attack);
                RunUntil(MeleeState.Recover, close);
            }

            Assert.That(attacks, Is.EqualTo(new[]
            {
                MeleeAttackKind.Cut, MeleeAttackKind.Cut, MeleeAttackKind.Lunge,
                MeleeAttackKind.Cut, MeleeAttackKind.Cut, MeleeAttackKind.Lunge,
            }));
        }

        [Test]
        public void LightHit_DoesNotStopAnAttack_ButAnInterruptingHitDoes()
        {
            RunUntil(MeleeState.Windup, Target(new Vector2(0f, 2f)));

            Assert.That(_brain.TakeHit(interrupts: false), Is.False);
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Windup));

            Assert.That(_brain.TakeHit(interrupts: true), Is.True);
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Stagger));
            Assert.That(_brain.CurrentStagger, Is.EqualTo(_config.StaggerDuration));
        }

        [Test]
        public void LightHit_WhileChasing_OnlyFlinches()
        {
            _brain.Tick(Dt, Target(new Vector2(0f, 8f)));

            Assert.That(_brain.TakeHit(interrupts: false), Is.True);
            Assert.That(_brain.CurrentStagger, Is.EqualTo(_config.LightFlinchDuration));
        }

        [Test]
        public void Hits_NeverShortenAnOpening()
        {
            _brain.Stagger(_config.ParriedStaggerDuration);
            Run(0.2f, Target(new Vector2(0f, 2f)));
            Assert.That(_brain.TakeHit(interrupts: false), Is.False, "Still reeling from the parry.");
            _brain.TakeHit(interrupts: true);
            Assert.That(_brain.CurrentStagger, Is.GreaterThan(0.75f), "The rest of the parry's second.");

            RunUntil(MeleeState.Recover, Target(new Vector2(0f, 2f)));
            _brain.TakeHit(interrupts: false);
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Recover));
        }

        [Test]
        public void ResistLightHitsOff_EveryHitInterrupts()
        {
            _config.ResistLightHits = false;
            RunUntil(MeleeState.Windup, Target(new Vector2(0f, 2f)));

            Assert.That(_brain.TakeHit(interrupts: false), Is.True);
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Stagger));
        }

        [Test]
        public void WaitingForItsTurn_CirclesWithoutAttacking()
        {
            var offset = new Vector2(0f, _config.WaitDistance);
            Run(2f, new EnemySenses(true, offset, mayAttack: false));

            Assert.That(_brain.State, Is.EqualTo(MeleeState.Chase));
            Assert.That(_brain.Velocity.magnitude, Is.EqualTo(_config.CircleSpeed).Within(1e-3f));
            Assert.That(Vector2.Dot(_brain.Velocity, offset), Is.EqualTo(0f).Within(1e-3f), "Sideways.");

            _brain.Tick(Dt, new EnemySenses(true, new Vector2(0f, 1f), mayAttack: false));
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Chase), "Even in range.");
            Assert.That(_brain.Velocity.y, Is.LessThan(0f), "Backs off.");
        }

        [Test]
        public void AShelledOneOnItsBackLiesThereUntilItRights_WhateverHitsIt()
        {
            _brain.Tick(Dt, Target(new Vector2(0f, 2f)));
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Windup));
            _brain.Tip();
            Assert.That(_brain.IsTipped, Is.True);
            Run(_config.TippedTime * 0.5f, Target(new Vector2(0f, 1f)));
            Assert.That(_brain.TakeHit(interrupts: true), Is.False);
            _brain.Stagger(5f);
            _brain.Tip();
            Assert.That(_brain.StaggerLeft, Is.EqualTo(_config.TippedTime * 0.5f).Within(0.05f), "Nothing keeps it down longer.");
            Assert.That(_brain.Velocity, Is.EqualTo(Vector2.zero));
            Run(_config.TippedTime * 0.5f + 0.05f, EnemySenses.None);
            Assert.That(_brain.IsTipped, Is.False);
        }

        [Test]
        public void TheTippedClipsFollowOneAnother()
        {
            Assert.That(EnemyMotions.Tipped(0.1f, 2.7f, 0.5f, 1).Clip, Is.EqualTo(EnemyMotions.Tip));
            Assert.That(EnemyMotions.Tipped(1f, 1.8f, 0.5f, 1).Clip, Is.EqualTo(EnemyMotions.Flipped));
            Assert.That(EnemyMotions.Tipped(2.5f, 0.3f, 0.5f, 1).Clip, Is.EqualTo(EnemyMotions.Right));
        }
    }
}
