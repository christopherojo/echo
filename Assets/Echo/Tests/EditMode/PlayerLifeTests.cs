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
        public void FallingOff_WithAPartnerStanding_IsBeingDown_AndAloneABigShare()
        {
            float share = _config.MaxHealth * _config.FallShare;
            Assert.That(_life.FallOff(partnerStands: false, scale: 1f), Is.EqualTo(HitResult.Hurt));
            Assert.That(_life.Health.Current, Is.EqualTo(_config.MaxHealth - share).Within(1e-3f));

            Assert.That(_life.FallOff(partnerStands: true, scale: 1f), Is.EqualTo(HitResult.Killed), "The partner comes for them.");

            _life.Respawn();
            Assert.That(_life.FallOff(partnerStands: false, scale: 1f), Is.EqualTo(HitResult.Killed), "Nobody comes back from it with too little left.");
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
            Assert.That(_life.Health.Fraction, Is.EqualTo(_config.ReturnHealthFraction).Within(1e-4f), "Whoever comes back is weak (N176).");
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
        public void SafeRespawn_TriesAroundPartner_WhenRightSideIsBlocked()
        {
            var spawn = Vector3.zero;
            var partner = new RespawnPartner(new Vector3(5f, 0f, 3f), new Vector3(1f, 0f, 1f), grounded: true, onMovingPlatform: false);

            // Right (+X) is over a cliff; left (-X) is safe walkable ground.
            Vector3 chosen = PlayerLife.ChooseRespawnPosition(
                new[] { partner },
                spawn,
                2f,
                (candidate, _) => candidate.x <= 5.1f ? candidate : (Vector3?)null,
                candidate => candidate);

            Assert.That(chosen, Is.EqualTo(new Vector3(3f, 0f, 3f)));
        }

        [Test]
        public void SafeRespawn_OnNarrowBridge_PicksAlongBridge_OrTightOffset()
        {
            var spawn = Vector3.zero;
            var partner = new RespawnPartner(new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 2f), grounded: true, onMovingPlatform: false);

            // Bridge only exists within |x| <= 0.8: left and right fail, back (-Z) succeeds.
            Vector3 chosen = PlayerLife.ChooseRespawnPosition(
                new[] { partner },
                spawn,
                2f,
                (candidate, _) => Mathf.Abs(candidate.x) <= 0.8f ? candidate : (Vector3?)null,
                candidate => candidate);

            Assert.That(chosen, Is.EqualTo(new Vector3(0f, 0f, 8f)));
        }

        [Test]
        public void SafeRespawn_PartnerInAirOrOnMovingPlatform_UsesLastSafeGround()
        {
            var spawn = Vector3.zero;
            var safeShore = new Vector3(2f, 0f, 4f);
            var airborne = new RespawnPartner(new Vector3(10f, 3f, 10f), safeShore, grounded: false, onMovingPlatform: false);
            var onRaft = new RespawnPartner(new Vector3(12f, 0f, 12f), safeShore, grounded: true, onMovingPlatform: true);

            bool checkedAround = false;
            Vector3 airChosen = PlayerLife.ChooseRespawnPosition(
                new[] { airborne },
                spawn,
                2f,
                (c, _) => { checkedAround = true; return c; },
                c => c);
            Assert.That(checkedAround, Is.False, "Should not place beside an airborne partner.");
            Assert.That(airChosen, Is.EqualTo(safeShore));

            Vector3 raftChosen = PlayerLife.ChooseRespawnPosition(
                new[] { onRaft },
                spawn,
                2f,
                (c, _) => { checkedAround = true; return c; },
                c => c);
            Assert.That(checkedAround, Is.False, "Should not place beside a partner on a moving platform.");
            Assert.That(raftChosen, Is.EqualTo(safeShore));
        }

        [Test]
        public void SafeRespawn_FallsBackToCheckpoint_WhenNothingNearPartnerIsSafe()
        {
            var checkpoint = new Vector3(-4f, 0f, -4f);
            var partner = new RespawnPartner(new Vector3(10f, 0f, 10f), new Vector3(9f, 0f, 9f), grounded: true, onMovingPlatform: false);

            Vector3 chosen = PlayerLife.ChooseRespawnPosition(
                new[] { partner },
                checkpoint,
                2f,
                (_, __) => null,
                _ => null);

            Assert.That(chosen, Is.EqualTo(checkpoint));
        }

        [Test]
        public void PartnerRevive_TwoSecondsBesideFallen_RestoresAHalfWithProtection()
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
        public void EachHelp_GivesLess_AndAfterTheLastNobodyCan_UntilItIsCountedAnew()
        {
            foreach (float share in new[] { 0.5f, 0.25f, 0.1f, 0.05f })
            {
                _life.TakeFallDamage(_config.MaxHealth);
                Assert.That(_life.IsOut, Is.False);
                Assert.That(_life.TickPartnerRevive(_config.ReviveDuration, partnerInRange: true, partnerInterrupted: false), Is.True);
                _life.Revive();
                Assert.That(_life.Health.Fraction, Is.EqualTo(share).Within(1e-4f));
            }

            _life.TakeFallDamage(_config.MaxHealth);
            Assert.That(_life.HelpsLeft, Is.EqualTo(0));
            Assert.That(_life.IsOut, Is.True);
            Assert.That(_life.TickPartnerRevive(_config.ReviveDuration, partnerInRange: true, partnerInterrupted: false), Is.False);
            Assert.That(_life.WaitingForPartner, Is.False);

            _life.CountHelpsAnew();
            Assert.That(_life.IsOut, Is.False);
            Assert.That(_life.TickPartnerRevive(_config.ReviveDuration, partnerInRange: true, partnerInterrupted: false), Is.True);
            _life.Revive();
            Assert.That(_life.Health.Fraction, Is.EqualTo(0.5f).Within(1e-4f));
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
        public void HeldReturn_WaitsForTheWord_AndThenComesAtOnce()
        {
            _life.TakeHit(_config.MaxHealth, committed: false);
            _life.BeginAutoRespawn();
            _life.HoldReturn();
            Assert.That(_life.Tick(_config.RespawnDelay * 5f), Is.False);

            _life.ReturnNow();
            _life.HoldReturn();
            _life.BeginAutoRespawn();
            Assert.That(_life.Tick(Dt), Is.True);
            _life.Respawn();
            Assert.That(_life.IsProtected, Is.True, "Somebody may be standing beside the checkpoint.");
            _life.EndProtection();

            _life.TakeHit(_config.MaxHealth, committed: false);
            Assert.That(_life.Tick(Dt), Is.False, "The next time counts from the start again.");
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
