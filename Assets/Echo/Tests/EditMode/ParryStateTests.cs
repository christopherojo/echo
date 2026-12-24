using Echo.Player;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class ParryStateTests
    {
        const float Dt = 1f / 120f;

        PlayerVitalsConfig _config;
        ParryState _parry;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<PlayerVitalsConfig>();
            _parry = new ParryState(_config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void HitInsideWindow_IsDeflected_ThenShortRecovery()
        {
            Assert.That(_parry.TryStart(), Is.True);
            _parry.Tick(_config.ParryWindow - Dt);

            Assert.That(_parry.TryDeflect(), Is.True);
            Assert.That(_parry.Succeeded, Is.True);
            Assert.That(_parry.IsBusy, Is.True);
            _parry.Tick(_config.ParrySuccessRecovery + Dt);
            Assert.That(_parry.IsBusy, Is.False, "Free to counter after the short recovery.");
        }

        [Test]
        public void Whiff_LeavesTheLongRecovery()
        {
            _parry.TryStart();
            _parry.Tick(_config.ParryWindow + Dt);

            Assert.That(_parry.Phase, Is.EqualTo(ParryPhase.Recovering));
            Assert.That(_parry.TryDeflect(), Is.False, "Too late.");
            Assert.That(_parry.Succeeded, Is.False);
            _parry.Tick(_config.ParryWhiffRecovery - 2f * Dt);
            Assert.That(_parry.IsBusy, Is.True);
            _parry.Tick(2f * Dt);
            Assert.That(_parry.IsBusy, Is.False);
        }

        [Test]
        public void CannotRestartWhileBusy_SoMashingDoesNotExtendTheWindow()
        {
            _parry.TryStart();
            _parry.Tick(_config.ParryWindow + Dt);

            Assert.That(_parry.TryStart(), Is.False);
            Assert.That(_parry.Phase, Is.EqualTo(ParryPhase.Recovering));
        }

        [Test]
        public void NoParry_DeflectsNothing()
        {
            Assert.That(_parry.TryDeflect(), Is.False);
        }

        [Test]
        public void Cancel_ReturnsToIdle()
        {
            _parry.TryStart();
            _parry.Cancel();

            Assert.That(_parry.IsBusy, Is.False);
            Assert.That(_parry.HasBufferedPress, Is.False);
        }

        [Test]
        public void BufferPress_RemembersPressForWindow_AndClearsOnStart()
        {
            _parry.BufferPress();
            Assert.That(_parry.HasBufferedPress, Is.True);

            _parry.Tick(_config.ParryBufferTime * 0.5f);
            Assert.That(_parry.HasBufferedPress, Is.True);

            Assert.That(_parry.TryStart(), Is.True);
            Assert.That(_parry.HasBufferedPress, Is.False, "Starting parry consumes the buffer.");

            _parry.Cancel();
            _parry.BufferPress();
            _parry.Tick(_config.ParryBufferTime + Dt);
            Assert.That(_parry.HasBufferedPress, Is.False, "Buffer expires after its window.");
        }

        [Test]
        public void DirectionalParry_SucceedsFacingIncomingHit_FailsFacingAway()
        {
            Assert.That(_parry.TryStart(), Is.True);
            // Player facing north (+Z), blow coming from behind (travelling +Z toward player's back) -> fails!
            Assert.That(_parry.TryDeflect(Vector3.forward, Vector3.forward), Is.False, "Facing away from incoming blow must not parry.");
            Assert.That(_parry.Succeeded, Is.False);
            Assert.That(_parry.Phase, Is.EqualTo(ParryPhase.Active), "Failed directional check leaves parry active without claiming success.");

            // Blow coming from in front (travelling -Z into player facing +Z) -> succeeds!
            Assert.That(_parry.TryDeflect(Vector3.forward, Vector3.back), Is.True, "Facing toward incoming blow must parry.");
            Assert.That(_parry.Succeeded, Is.True);
        }

        [Test]
        public void IsFacingIncomingHit_Enforces70DegreeCone_AndAllowsZeroDirectionFallback()
        {
            // Head-on (0 deg) and 60 deg off-axis: accepted.
            Assert.That(ParryState.IsFacingIncomingHit(Vector3.forward, Vector3.back), Is.True);
            Vector3 blow60 = Quaternion.Euler(0f, 60f, 0f) * Vector3.back;
            Assert.That(ParryState.IsFacingIncomingHit(Vector3.forward, blow60), Is.True);

            // 80 deg off-axis and 180 deg behind: rejected.
            Vector3 blow80 = Quaternion.Euler(0f, 80f, 0f) * Vector3.back;
            Assert.That(ParryState.IsFacingIncomingHit(Vector3.forward, blow80), Is.False);
            Assert.That(ParryState.IsFacingIncomingHit(Vector3.forward, Vector3.forward), Is.False);

            // Degenerate zero direction falls back cleanly.
            Assert.That(ParryState.IsFacingIncomingHit(Vector3.forward, Vector3.zero), Is.True);
        }
    }
}
