using Echo.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Heavy, aerial and dash attacks in <see cref="ComboState"/>.</summary>
    public class AttackSetTests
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

        static ComboInput In(bool light = false, bool heavy = false, bool grounded = true, bool rolling = false,
            float rollProgress = 0f, Vector2 velocity = default) =>
            new ComboInput(light, heavy, grounded, rolling, rollProgress, Vector2.zero, Facing, velocity);

        void Tick(in ComboInput input) => _combo.Tick(Dt, input);

        void Wait(float seconds, bool grounded = true)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                Tick(In(grounded: grounded));
            }
        }

        void WaitUntilElapsed(float elapsed, bool grounded = true)
        {
            while (_combo.IsAttacking && _combo.Elapsed < elapsed)
            {
                Tick(In(grounded: grounded));
            }
        }

        // Heavy

        [Test]
        public void Heavy_OnGround_StartsHeavyAttack()
        {
            Tick(In(heavy: true));

            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Heavy));
            Assert.That(_combo.CurrentStep, Is.SameAs(_config.Heavy));
            Assert.That(_combo.StepIndex, Is.EqualTo(-1));
        }

        [Test]
        public void Heavy_Airborne_StartsPlungeSmash()
        {
            Tick(In(heavy: true, grounded: false));

            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.AerialHeavy));
            Assert.That(_combo.CurrentStep, Is.SameAs(_config.AerialHeavy));
        }

        [Test]
        public void Plunge_HangsThenDives_AndOnlyHitsOnLanding()
        {
            Tick(In(heavy: true, grounded: false));
            Assert.That(_combo.VerticalVelocityOverride, Is.EqualTo(0f), "Hangs while raising the sword.");
            Assert.That(_combo.GravityScale, Is.EqualTo(0f));

            bool hitInAir = false;
            for (float t = 0f; t < _config.AerialHeavy.Startup + 0.3f; t += Dt)
            {
                Tick(In(grounded: false));
                hitInAir |= _combo.HitboxLiveThisTick;
            }

            Assert.That(_combo.IsPlunging, Is.True);
            Assert.That(_combo.VerticalVelocityOverride, Is.EqualTo(-_config.PlungeSpeed));
            Assert.That(hitInAir, Is.False, "No hit while diving.");

            Tick(In(grounded: true));
            Assert.That(_combo.LandedThisTick, Is.True);
            Assert.That(_combo.HitboxLiveThisTick, Is.True, "The smash hits on landing.");
            Assert.That(_combo.HitboxKind, Is.EqualTo(AttackKind.AerialHeavy));
            Assert.That(_combo.VerticalVelocityOverride, Is.Null);
            Assert.That(_combo.HorizontalVelocity, Is.EqualTo(Vector2.zero));

            WaitUntilElapsed(_config.AerialHeavy.Total + Dt);
            Assert.That(_combo.IsAttacking, Is.False, "Ends after its landing recovery.");
        }

        [Test]
        public void Plunge_OncePerJump_AndEndsIfItNeverLands()
        {
            Tick(In(heavy: true, grounded: false));
            for (float t = 0f; t < _config.AerialHeavy.Startup + _config.PlungeMaxTime + 0.05f; t += Dt)
            {
                Tick(In(grounded: false));
            }

            Assert.That(_combo.IsAttacking, Is.False, "Gave up over a pit.");
            Tick(In(heavy: true, grounded: false));
            Assert.That(_combo.IsAttacking, Is.False, "Once per jump.");

            Tick(In(grounded: true));
            Tick(In(heavy: true, grounded: false));
            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.AerialHeavy), "Available again after landing.");
        }

        [Test]
        public void Plunge_KeepsSomeMomentum_WhileDiving()
        {
            var velocity = new Vector2(0f, 7f);
            Tick(In(heavy: true, grounded: false, velocity: velocity));

            Assert.That(_combo.HorizontalVelocity, Is.EqualTo(velocity * _config.PlungeMomentumKeep));
        }

        [Test]
        public void Aerial_ThenPlunge_InTheSameJump()
        {
            Tick(In(light: true, grounded: false));
            Assume.That(_combo.Kind, Is.EqualTo(AttackKind.Aerial));
            WaitUntilElapsed(_config.Aerial.Total + Dt, grounded: false);

            Tick(In(heavy: true, grounded: false));
            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.AerialHeavy));
        }

        [Test]
        public void Heavy_AtLightChainWindow_EndsTheComboWithHeavy()
        {
            Tick(In(light: true));
            WaitUntilElapsed(_config.Steps[0].ChainWindowOpen);
            Tick(In(heavy: true));
            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Heavy));

            // The heavy is a finisher: no chaining, and the next light press starts over.
            WaitUntilElapsed(_config.Heavy.ActiveEnd + 0.05f);
            Tick(In(light: true));
            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Heavy), "Presses during the heavy do not chain.");
            Wait(_config.Heavy.Total);
            Tick(In(light: true));
            Assert.That(_combo.StepIndex, Is.EqualTo(0));
        }

        [Test]
        public void Heavy_PressedTooEarly_DropsCombo()
        {
            Tick(In(light: true));
            WaitUntilElapsed(_config.Steps[0].ChainWindowOpen - _config.EarlyPressBuffer - 0.05f);
            Tick(In(heavy: true));

            Assert.That(_combo.IsDropped, Is.True);
            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Light));
        }

        [Test]
        public void LightAndHeavySameFrame_LightWins()
        {
            Tick(In(light: true, heavy: true));

            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Light));
        }

        // Aerial

        [Test]
        public void Light_Airborne_StartsAerialThatHangsAndKeepsSomeMomentum()
        {
            var velocity = new Vector2(5f, 0f);
            Tick(In(light: true, grounded: false, velocity: velocity));

            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Aerial));
            Assert.That(_combo.StartedThisTick, Is.True);
            Assert.That(_combo.GravityScale, Is.EqualTo(_config.AerialHangGravityScale));
            Assert.That(_combo.HorizontalVelocity.x, Is.EqualTo(5f * _config.AerialMomentumKeep).Within(1e-4f));

            WaitUntilElapsed(_config.Aerial.ActiveEnd + Dt, grounded: false);
            Assert.That(_combo.GravityScale, Is.EqualTo(1f), "Normal gravity once the hitbox ends.");
        }

        [Test]
        public void Aerial_OncePerJump()
        {
            Tick(In(light: true, grounded: false));
            Wait(_config.Aerial.Total + Dt, grounded: false);
            Assume.That(_combo.IsAttacking, Is.False);

            Tick(In(light: true, grounded: false));
            Assert.That(_combo.IsAttacking, Is.False, "No second aerial before landing.");

            Tick(In());
            Tick(In(light: true, grounded: false));
            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Aerial), "Landing allows another aerial.");
        }

        [Test]
        public void Aerial_LandingAfterHitbox_EndsSwing_ButNotDuringStartup()
        {
            Tick(In(light: true, grounded: false));
            Tick(In());
            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Aerial), "Landing during startup keeps the swing.");

            WaitUntilElapsed(_config.Aerial.ActiveEnd);
            Tick(In());
            Assert.That(_combo.IsAttacking, Is.False, "Landing after the hitbox cuts the recovery.");
        }

        // Dash slash (attack out of a roll)

        [Test]
        public void Light_EarlyInRoll_WaitsForCancelPoint_ThenDashSlash()
        {
            Tick(In(light: true, rolling: true, rollProgress: 0.1f));
            Assert.That(_combo.IsAttacking, Is.False);
            Assert.That(_combo.IsDashPending, Is.True);

            Tick(In(rolling: true, rollProgress: _config.DashRollCancelPoint - 0.05f));
            Assert.That(_combo.IsAttacking, Is.False);

            Tick(In(rolling: true, rollProgress: _config.DashRollCancelPoint));
            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Dash));
            Assert.That(_combo.StartedThisTick, Is.True, "The caller cancels the roll on this tick.");
        }

        [Test]
        public void Light_LateInRoll_DashSlashImmediately()
        {
            Tick(In(light: true, rolling: true, rollProgress: 0.8f));

            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Dash));
        }

        [Test]
        public void Heavy_EarlyInRoll_WaitsForCancelPoint_ThenRollingLunge()
        {
            Tick(In(heavy: true, rolling: true, rollProgress: 0.1f));
            Assert.That(_combo.PendingDashKind, Is.EqualTo(AttackKind.DashHeavy));
            Assert.That(_combo.IsAttacking, Is.False);

            Tick(In(rolling: true, rollProgress: _config.DashRollCancelPoint));
            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.DashHeavy));
            Assert.That(_combo.CurrentStep, Is.SameAs(_config.DashHeavy));
        }

        [Test]
        public void Heavy_JustAfterRoll_IsRollingLunge()
        {
            Tick(In(rolling: true, rollProgress: 0.99f));
            Tick(In(heavy: true));

            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.DashHeavy));
        }

        [Test]
        public void RollingLunge_CoversItsDistance_AndEndsTheCombo()
        {
            Tick(In(heavy: true, rolling: true, rollProgress: 0.8f));
            float distance = 0f;
            bool pressed = false;
            while (_combo.IsAttacking)
            {
                distance += _combo.HorizontalVelocity.magnitude * Dt;
                bool press = !pressed && _combo.Elapsed > _config.DashHeavy.ActiveEnd + 0.05f;
                pressed |= press;
                Tick(In(light: press));
                if (press)
                {
                    Assert.That(_combo.Kind, Is.EqualTo(AttackKind.DashHeavy), "A finisher: no chaining.");
                }
            }

            Assert.That(distance, Is.EqualTo(_config.DashHeavy.LungeDistance).Within(0.05f));
        }

        [Test]
        public void FirstPressDuringRoll_DecidesTheDashAttack()
        {
            Tick(In(light: true, rolling: true, rollProgress: 0.1f));
            Tick(In(heavy: true, rolling: true, rollProgress: 0.2f));

            Assert.That(_combo.PendingDashKind, Is.EqualTo(AttackKind.Dash));
        }

        [Test]
        public void HeavyVariants_CountAsHeavyHits()
        {
            Assert.That(new HitInfo(1f, AttackKind.Heavy, -1, Vector3.forward, 0f).IsHeavy, Is.True);
            Assert.That(new HitInfo(1f, AttackKind.AerialHeavy, -1, Vector3.forward, 0f).IsHeavy, Is.True);
            Assert.That(new HitInfo(1f, AttackKind.DashHeavy, -1, Vector3.forward, 0f).IsHeavy, Is.True);
            Assert.That(new HitInfo(1f, AttackKind.Dash, -1, Vector3.forward, 0f).IsHeavy, Is.False);
        }

        [Test]
        public void StrikeBlend_RisesToTheStrike_ThenFades()
        {
            Tick(In(light: true));
            Assert.That(_combo.StrikeBlend, Is.LessThan(0.2f));
            WaitUntilElapsed(_config.Steps[0].ActiveEnd);
            Assert.That(_combo.StrikeBlend, Is.GreaterThan(0.95f));
            WaitUntilElapsed(_config.Steps[0].Total - Dt);
            Assert.That(_combo.StrikeBlend, Is.LessThan(0.1f));
        }

        [Test]
        public void Light_JustAfterRoll_IsDashSlash_LaterIsNormalSwing()
        {
            Tick(In(rolling: true, rollProgress: 0.99f));
            Tick(In());
            Tick(In(light: true));
            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Dash));

            var fresh = new ComboState(_config);
            fresh.Tick(Dt, In(rolling: true, rollProgress: 0.99f));
            for (float t = 0f; t <= _config.DashWindowAfterRoll + Dt; t += Dt)
            {
                fresh.Tick(Dt, In());
            }

            fresh.Tick(Dt, In(light: true));
            Assert.That(fresh.Kind, Is.EqualTo(AttackKind.Light));
            Assert.That(fresh.StepIndex, Is.EqualTo(0));
        }

        [Test]
        public void DashSlash_ChainsIntoSecondLightSwing()
        {
            Tick(In(light: true, rolling: true, rollProgress: 0.8f));
            WaitUntilElapsed(_config.Dash.ChainWindowOpen);
            Tick(In(light: true));

            Assert.That(_combo.Kind, Is.EqualTo(AttackKind.Light));
            Assert.That(_combo.StepIndex, Is.EqualTo(1));
        }

        [Test]
        public void DashSlash_LungeCoversConfiguredDistance()
        {
            Tick(In(light: true, rolling: true, rollProgress: 0.8f));
            float distance = 0f;
            while (_combo.IsAttacking)
            {
                distance += _combo.HorizontalVelocity.magnitude * Dt;
                Tick(In());
            }

            Assert.That(distance, Is.EqualTo(_config.Dash.LungeDistance).Within(0.05f));
        }

        [Test]
        public void Cancel_StopsAttackAndForgetsCombo()
        {
            Tick(In(light: true));
            WaitUntilElapsed(_config.Steps[0].ChainWindowOpen);
            Tick(In(light: true));
            Assume.That(_combo.StepIndex, Is.EqualTo(1));

            _combo.Cancel();
            Assert.That(_combo.IsAttacking, Is.False);

            Tick(In(light: true));
            Assert.That(_combo.StepIndex, Is.EqualTo(0), "The next press starts a fresh combo.");
        }

        [Test]
        public void HitboxKind_ReportsTheAttackThatHit()
        {
            Tick(In(heavy: true));
            WaitUntilElapsed(_config.Heavy.Startup + Dt);

            Assert.That(_combo.HitboxLiveThisTick, Is.True);
            Assert.That(_combo.HitboxKind, Is.EqualTo(AttackKind.Heavy));
        }

        [Test]
        public void PlungeSmash_HoldsDefenseCancelUntilAfterLandingDelay()
        {
            Tick(In(heavy: true, grounded: false));
            for (float t = 0f; t < _config.AerialHeavy.Startup + 0.1f; t += Dt)
            {
                Tick(In(grounded: false));
                Assert.That(_combo.CanDefenseCancel, Is.False, "Cannot cancel in the air.");
            }

            Tick(In(grounded: true));
            Assume.That(_combo.LandedThisTick, Is.True);
            WaitUntilElapsed(_config.AerialHeavy.ActiveEnd + _config.AerialHeavy.DefenseCancelDelay * 0.5f);
            Assert.That(_combo.CanDefenseCancel, Is.False, "Plunge smash keeps brief landing commitment for D48.");

            WaitUntilElapsed(_config.AerialHeavy.ActiveEnd + _config.AerialHeavy.DefenseCancelDelay + 0.01f);
            Assert.That(_combo.CanDefenseCancel, Is.True);
        }
    }
}
