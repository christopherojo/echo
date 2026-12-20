using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class RangedEnemyBrainTests
    {
        const float Dt = 1f / 120f;

        RangedEnemyConfig _config;
        RangedEnemyBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<RangedEnemyConfig>();
            _brain = new RangedEnemyBrain(_config, Vector2.up);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        static EnemySenses Target(float distance) => new EnemySenses(true, new Vector2(0f, distance));

        int CountShots(float seconds, EnemySenses senses)
        {
            int shots = 0;
            for (float t = 0f; t < seconds; t += Dt)
            {
                _brain.Tick(Dt, senses);
                shots += _brain.FiredThisTick ? 1 : 0;
            }

            return shots;
        }

        [Test]
        public void CloseTarget_BacksAway()
        {
            _brain.Tick(Dt, Target(3f));

            Assert.That(_brain.Velocity.y, Is.EqualTo(-_config.MoveSpeed).Within(1e-4f));
        }

        [Test]
        public void FarTarget_WalksCloser()
        {
            _brain.Tick(Dt, Target(_config.PreferredMaxDistance + 3f));

            Assert.That(_brain.Velocity.y, Is.EqualTo(_config.MoveSpeed).Within(1e-4f));
        }

        [Test]
        public void InBand_AimsWithTellThenFiresOnce()
        {
            float distance = (_config.PreferredMinDistance + _config.PreferredMaxDistance) * 0.5f;
            Assert.That(CountShots(_config.ShotInterval * 0.5f - 0.05f, Target(distance)), Is.EqualTo(0), "First shot waits half an interval.");

            CountShots(0.1f, Target(distance));
            Assert.That(_brain.State, Is.EqualTo(RangedState.Aim));
            Assert.That(_brain.IsTelegraphing, Is.True);
            Assert.That(_brain.Velocity, Is.EqualTo(Vector2.zero));

            Assert.That(CountShots(_config.AimTime, Target(distance)), Is.EqualTo(1));
        }

        [Test]
        public void ShotsAreSpacedByInterval()
        {
            float distance = (_config.PreferredMinDistance + _config.PreferredMaxDistance) * 0.5f;
            int shots = CountShots(10f, Target(distance));

            int maxShots = Mathf.CeilToInt(10f / (_config.ShotInterval + _config.AimTime)) + 1;
            Assert.That(shots, Is.InRange(2, maxShots));
        }

        [Test]
        public void Stagger_CancelsAim()
        {
            float distance = (_config.PreferredMinDistance + _config.PreferredMaxDistance) * 0.5f;
            while (_brain.State != RangedState.Aim)
            {
                _brain.Tick(Dt, Target(distance));
            }

            _brain.Stagger();
            Assert.That(CountShots(_config.StaggerDuration - 2f * Dt, Target(distance)), Is.EqualTo(0));
            Assert.That(_brain.State, Is.EqualTo(RangedState.Stagger));
        }

        [Test]
        public void NoTarget_Idle()
        {
            _brain.Tick(Dt, EnemySenses.None);

            Assert.That(_brain.State, Is.EqualTo(RangedState.Idle));
            Assert.That(_brain.Velocity, Is.EqualTo(Vector2.zero));
        }
    }
}
