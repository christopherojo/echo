using System.Collections.Generic;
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

        // ---- Attacks in a row (N351) ------------------------------------------------------------------------------

        const float Beat = 0.2f, OpenMore = 0.2f;

        /// <summary>From now on always so many attacks, one after another.</summary>
        void InRowsOf(int length)
        {
            var chances = new float[length];
            chances[length - 1] = 1f;
            _brain.Chain.Set(chances, Beat, OpenMore);
        }

        /// <summary>From here to the rest after a row: its attacks in order. Every wind-up is as long as ever, and between two of them there is a beat.</summary>
        List<BossState> RunARow(EnemySenses senses)
        {
            var row = new List<BossState>();
            float time = 0f, sinceBlow = 0f;
            for (float t = 0f; t < 20f; t += Dt)
            {
                BossState was = _brain.State;
                float windup = _brain.CurrentWindup;
                Tick(senses);
                time += Dt;
                sinceBlow += Dt;
                if (_brain.State == was)
                {
                    continue;
                }

                if (windup > 0f)
                {
                    Assert.That(time, Is.EqualTo(windup).Within(2f * Dt), $"{was}: told as long as ever.");
                }

                if (_brain.IsTelegraphing)
                {
                    Assert.That(row.Count == 0 || sinceBlow < Beat + 4f * Dt, Is.True, "Straight on.");
                    row.Add(_brain.State);
                }

                if (_brain.State == BossState.Recover)
                {
                    sinceBlow = 0f;
                    if (!_brain.Chain.GoesOn)
                    {
                        return row;
                    }
                }

                time = 0f;
            }

            Assert.Fail("It never rests.");
            return row;
        }

        [Test]
        public void ThreeInARow_ThenItRestsForLonger()
        {
            InRowsOf(3);
            Assert.That(RunARow(At(8f)), Is.EqualTo(new[] { BossState.SlamWindup, BossState.ChargeWindup, BossState.SlamWindup }));
            float rest = _config.SlamRecover * (1f + 2f * OpenMore);
            Run(rest - 3f * Dt, At(8f));
            Assert.That(_brain.State, Is.EqualTo(BossState.Recover));
            Run(5f * Dt, At(8f));
            Assert.That(_brain.State, Is.EqualTo(BossState.Chase), "And then it walks a little, as usual.");
        }

        [Test]
        public void InARow_ItDoesNothingAThirdTimeRunning([Values(2f, 5f, 8f)] float distance)
        {
            InRowsOf(5);
            List<BossState> row = RunARow(At(distance));
            Assert.That(row.Count, Is.EqualTo(5));
            for (int i = 2; i < row.Count; i++)
            {
                Assert.That(row[i] == row[i - 1] && row[i] == row[i - 2], Is.False, string.Join(", ", row));
            }
        }

        [Test]
        public void InARow_ItTurnsToItsTargetFirst()
        {
            InRowsOf(3);
            RunUntil(BossState.Recover, At(8f));
            Assert.That(_brain.Chain.GoesOn, Is.True);
            var behind = new EnemySenses(true, new Vector2(1f, -8f));
            float turned = 0f;
            for (; turned < 2f && !_brain.IsTelegraphing; turned += Dt)
            {
                Tick(behind);
            }

            Assert.That(turned, Is.LessThan(0.5f));
            Assert.That(Vector2.Angle(_brain.Facing, behind.ToTarget), Is.LessThan(30f));
        }

        [Test]
        public void ABrokenGuard_EndsTheRow_ButAParryAloneDoesNot()
        {
            InRowsOf(5);
            RunUntil(BossState.Sweep, At(2f));
            Assert.That(_brain.TakePoiseDamage(_config.ParryPoiseDamage), Is.False);
            Assert.That(_brain.Chain.GoesOn, Is.True, "Stopped, and no more.");

            RunUntil(BossState.SweepWindup, At(2f));
            Assert.That(_brain.TakePoiseDamage(_config.Poise), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Run(_config.StaggerDuration - 2f * Dt, At(2f));
            Assert.That(_brain.IsStunned, Is.True, "Open as long as ever.");
        }

        [Test]
        public void ItsSecondPart_EndsTheRow_AndItRestsAfterAll()
        {
            InRowsOf(5);
            RunUntil(BossState.Recover, At(8f));
            Assert.That(_brain.Chain.GoesOn, Is.True);
            Tick(At(8f), 0.4f);
            Assert.That(_brain.IsPhaseTwo, Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Run(_config.SlamRecover - 3f * Dt, At(8f), 0.4f);
            Assert.That(_brain.State, Is.EqualTo(BossState.Recover));
        }

        [Test]
        public void WithoutRows_EveryAttackStandsAlone()
        {
            for (int i = 0; i < 4; i++)
            {
                Assert.That(RunARow(At(8f)).Count, Is.EqualTo(1));
                Assert.That(_brain.RecoverTime, Is.EqualTo(i % 2 == 0 ? _config.SlamRecover : _config.ChargeRecover));
            }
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
