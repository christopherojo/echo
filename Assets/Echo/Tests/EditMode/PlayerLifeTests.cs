using System.Collections.Generic;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class PlayerLifeTests
    {
        const float Dt = 1f / 60f;

        PlayerVitalsConfig _config;
        PlayerLife _life;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<PlayerVitalsConfig>();
            _life = new PlayerLife(_config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void HitWhileNotCommitted_HurtsWithoutStun()
        {
            Assert.That(_life.TakeHit(10f, committed: false), Is.EqualTo(HitResult.Hurt));
            Assert.That(_life.IsStunned, Is.False);
            Assert.That(_life.IsProtected, Is.False);
            Assert.That(_life.TakeHit(10f, committed: false), Is.EqualTo(HitResult.Hurt), "No protection without a stagger.");
            Assert.That(_life.Health.Current, Is.EqualTo(_config.MaxHealth - 20f));
        }

        [Test]
        public void StaggeredHit_IsFollowedByProtection_UntilItRunsOut()
        {
            Assert.That(_life.TakeHit(10f, committed: true), Is.EqualTo(HitResult.Staggered));
            Assert.That(_life.TakeHit(10f, committed: true), Is.EqualTo(HitResult.Ignored));

            _life.Tick(_config.StaggerProtection + Dt);
            Assert.That(_life.IsProtected, Is.False);
            Assert.That(_life.TakeHit(10f, committed: false), Is.EqualTo(HitResult.Hurt));
            Assert.That(_life.Health.Current, Is.EqualTo(_config.MaxHealth - 20f));
        }

        [Test]
        public void AThrowingBlow_ThrowsEvenAPlayerStandingIdle()
        {
            Assert.That(_life.TakeHit(10f, committed: false, throws: true), Is.EqualTo(HitResult.Thrown));
            Assert.That(_life.IsThrown, Is.True);
            Assert.That(_life.IsStunned, Is.True);
            Assert.That(_life.TakeHit(10f, committed: false, throws: true), Is.EqualTo(HitResult.Ignored), "No juggling.");
            Assert.That(_life.Health.Current, Is.EqualTo(_config.MaxHealth - 10f));

            _life.Tick(_config.ThrownStunDuration + Dt);
            Assert.That(_life.IsThrown, Is.False);
            Assert.That(_life.IsStunned, Is.False);
        }

        [Test]
        public void HittingAWall_KeepsAThrownPlayerDownLonger()
        {
            _life.TakeHit(10f, committed: false, throws: true);
            _life.Tick(_config.ThrownStunDuration - 0.1f);
            _life.SlamIntoWall();
            _life.Tick(0.2f);
            Assert.That(_life.IsStunned, Is.True);
            _life.Tick(_config.WallSlamStunDuration);
            Assert.That(_life.IsStunned, Is.False);
        }

        [Test]
        public void Attacking_EndsProtectionEarly()
        {
            _life.TakeHit(10f, committed: true);
            _life.EndProtection();

            Assert.That(_life.TakeHit(10f, committed: false), Is.EqualTo(HitResult.Hurt));
        }

        [Test]
        public void FallDamage_IgnoresProtectionAndNeverStuns()
        {
            _life.TakeHit(10f, committed: true);
            _life.Tick(_config.HitStunDuration + Dt);

            Assert.That(_life.TakeFallDamage(20f), Is.EqualTo(HitResult.Hurt));
            Assert.That(_life.IsStunned, Is.False);
            Assert.That(_life.Health.Current, Is.EqualTo(_config.MaxHealth - 30f));
        }

        [Test]
        public void StaggeredHit_StunsForConfiguredTime()
        {
            Assert.That(_life.TakeHit(10f, committed: true), Is.EqualTo(HitResult.Staggered));
            Assert.That(_life.IsStunned, Is.True);

            _life.Tick(_config.HitStunDuration - Dt);
            Assert.That(_life.IsStunned, Is.True);
            _life.Tick(2f * Dt);
            Assert.That(_life.IsStunned, Is.False);
            Assert.That(_life.Health.Current, Is.EqualTo(_config.MaxHealth - 10f));
        }

        [Test]
        public void LethalHit_KillsAndRespawnsAfterDelay()
        {
            Assert.That(_life.TakeHit(_config.MaxHealth, committed: false), Is.EqualTo(HitResult.Killed));
            Assert.That(_life.IsDead, Is.True);
            Assert.That(_life.IsStunned, Is.False);
            Assert.That(_life.TakeHit(5f, committed: true), Is.EqualTo(HitResult.Ignored));

            Assert.That(_life.Tick(_config.RespawnDelay - 0.1f), Is.False);
            Assert.That(_life.RespawnTimeLeft, Is.EqualTo(0.1f).Within(1e-4f));
            Assert.That(_life.Tick(0.1f), Is.True);

            _life.Respawn();
            Assert.That(_life.IsDead, Is.False);
            Assert.That(_life.Health.Fraction, Is.EqualTo(1f));
        }

        [Test]
        public void RespawnPosition_NextToLivingPartner_ElseSpawnPoint()
        {
            var spawn = new Vector3(0f, 0f, 0f);
            var partner = new Vector3(5f, 0f, 3f);

            Assert.That(PlayerLife.ChooseRespawnPosition(new List<Vector3>(), spawn, 2f), Is.EqualTo(spawn));
            Assert.That(PlayerLife.ChooseRespawnPosition(new List<Vector3> { partner }, spawn, 2f), Is.EqualTo(new Vector3(7f, 0f, 3f)));
        }

        [Test]
        public void PartnerRevive_TwoSecondsBesideFallen_RestoresHalfHealthWithProtection()
        {
            Assert.That(_life.TakeHit(_config.MaxHealth, committed: false), Is.EqualTo(HitResult.Killed));

            Assert.That(_life.TickPartnerRevive(1f, partnerInRange: true, partnerInterrupted: false), Is.False);
            Assert.That(_life.WaitingForPartner, Is.True);
            Assert.That(_life.IsBeingRevived, Is.True);
            Assert.That(_life.ReviveProgress, Is.EqualTo(0.5f).Within(1e-4f));

            Assert.That(_life.TickPartnerRevive(1f, partnerInRange: true, partnerInterrupted: false), Is.True);
            _life.Revive();

            Assert.That(_life.IsDead, Is.False);
            Assert.That(_life.Health.Fraction, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(_life.IsProtected, Is.True);
            Assert.That(_life.ReviveProgress, Is.EqualTo(0f));
        }

        [Test]
        public void PartnerRevive_InterruptedOrSteppingAway_ResetsProgress()
        {
            _life.TakeHit(_config.MaxHealth, committed: false);

            _life.TickPartnerRevive(1.2f, partnerInRange: true, partnerInterrupted: false);
            Assert.That(_life.ReviveProgress, Is.GreaterThan(0.5f));

            Assert.That(_life.TickPartnerRevive(Dt, partnerInRange: true, partnerInterrupted: true), Is.False);
            Assert.That(_life.ReviveProgress, Is.EqualTo(0f));
            Assert.That(_life.IsBeingRevived, Is.False);

            _life.TickPartnerRevive(0.8f, partnerInRange: true, partnerInterrupted: false);
            Assert.That(_life.ReviveProgress, Is.GreaterThan(0.3f));

            Assert.That(_life.TickPartnerRevive(Dt, partnerInRange: false, partnerInterrupted: false), Is.False);
            Assert.That(_life.ReviveProgress, Is.EqualTo(0f));
        }

        [Test]
        public void BeginAutoRespawn_SwitchesFromPartnerWaitToTimedRespawn()
        {
            _life.TakeHit(_config.MaxHealth, committed: false);
            _life.TickPartnerRevive(1f, partnerInRange: true, partnerInterrupted: false);
            Assert.That(_life.WaitingForPartner, Is.True);

            _life.BeginAutoRespawn();
            Assert.That(_life.WaitingForPartner, Is.False);
            Assert.That(_life.ReviveProgress, Is.EqualTo(0f));
            Assert.That(_life.Tick(_config.RespawnDelay), Is.True);
        }

        [Test]
        public void AutoReturnSetting_DefaultsFalse_AndRoundTripsInJson()
        {
            var settings = new Echo.Menus.GameSettings();
            Assert.That(settings.AutoReturnOnDown, Is.False);

            settings.AutoReturnOnDown = true;
            var loaded = Echo.Menus.GameSettings.FromJson(settings.ToJson());
            Assert.That(loaded.AutoReturnOnDown, Is.True);
        }
    }
}
