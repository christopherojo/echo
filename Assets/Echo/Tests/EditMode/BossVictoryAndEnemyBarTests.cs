using Echo.Enemies;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class BossVictoryAndEnemyBarTests
    {
        // ---- BossVictoryState ---------------------------------------------------------------------------------

        [Test]
        public void BossVictoryState_TriggersOnce_DipsSlowMoAndRecoversToOne()
        {
            var state = new BossVictoryState();

            Assert.That(state.IsActive, Is.False);
            Assert.That(state.HasTriggered, Is.False);
            Assert.That(state.TimeScale, Is.EqualTo(1f));
            Assert.That(state.BannerAlpha, Is.EqualTo(0f));

            Assert.That(state.TryTrigger("CLOCKHORN RAM"), Is.True);
            Assert.That(state.TryTrigger("CLOCKHORN RAM"), Is.False, "Victory beat must fire once per boss encounter.");
            Assert.That(state.HasTriggered, Is.True);
            Assert.That(state.IsActive, Is.True);
            Assert.That(state.OutcomeWord, Is.EqualTo("DEFEATED"));
            Assert.That(state.SpacedOutcome, Is.EqualTo("D E F E A T E D"));

            // Hold phase (0..0.18 s): stays cleanly at 0.24x.
            Assert.That(state.TimeScale, Is.EqualTo(BossVictoryState.DefaultSlowMoDipScale).Within(0.0001f));
            state.Tick(0.10f);
            Assert.That(state.TimeScale, Is.EqualTo(0.24f).Within(0.0001f));
            Assert.That(state.IsSlowMoActive, Is.True);

            // Ease-back phase (0.18..0.42 s): smoothly rises back to 1.0x.
            state.Tick(0.20f); // elapsed 0.30 s (halfway through 0.24 s ease)
            Assert.That(state.TimeScale, Is.GreaterThan(0.24f).And.LessThan(1f));
            Assert.That(state.TimeScale, Is.EqualTo(0.62f).Within(0.01f));

            state.Tick(0.12f); // elapsed 0.42 s
            Assert.That(state.TimeScale, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(state.IsSlowMoActive, Is.False);
            Assert.That(state.IsActive, Is.True, "Banner should continue displaying past the 0.42 s slow-mo beat.");

            // Finish full 2.4 s banner.
            state.Tick(2.0f);
            Assert.That(state.IsActive, Is.False);
            Assert.That(state.TimeScale, Is.EqualTo(1f));
            Assert.That(state.BannerAlpha, Is.EqualTo(0f));
            Assert.That(state.RuleWidthFraction, Is.EqualTo(0f));
            Assert.That(state.GlowAlpha, Is.EqualTo(0f));
            Assert.That(state.TryTrigger("CLOCKHORN RAM"), Is.False, "Finished victory state remains locked to once-per-boss.");
        }

        [Test]
        public void BossVictoryState_GuardLordUsesDisarmedBanner()
        {
            var state = new BossVictoryState();
            Assert.That(state.TryTrigger("Guard-Lord"), Is.True);
            Assert.That(state.OutcomeWord, Is.EqualTo("DISARMED"));
            Assert.That(state.SpacedOutcome, Is.EqualTo("D I S A R M E D"));
        }

        [Test]
        public void BossVictoryState_BannerRuleAndGlowCurvesPeakAndFadeCleanly()
        {
            var state = new BossVictoryState();
            state.TryTrigger("BELFRY STAG");

            state.Tick(0.65f);
            Assert.That(state.BannerAlpha, Is.GreaterThan(0.95f));
            Assert.That(state.RuleWidthFraction, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(state.GlowAlpha, Is.GreaterThan(0.5f));

            state.Tick(1.55f); // elapsed 2.20 s (fading out over last 0.55 s)
            Assert.That(state.BannerAlpha, Is.GreaterThan(0f).And.LessThan(0.5f));
            Assert.That(state.GlowAlpha, Is.GreaterThan(0f).And.LessThan(0.4f));

            state.Tick(0.30f); // elapsed 2.50 s -> complete
            Assert.That(state.IsActive, Is.False);
            Assert.That(state.BannerAlpha, Is.EqualTo(0f));
            Assert.That(state.GlowAlpha, Is.EqualTo(0f));
        }

        [Test]
        public void BossVictoryState_RespectsPauseAndDoesNotOverwriteZeroTimeScale()
        {
            var state = new BossVictoryState();
            state.TryTrigger("LANTERN HERON");

            state.Tick(0.10f, isPaused: false);
            float elapsedBeforePause = state.Elapsed;
            Assert.That(state.ComputeTimeScale(isPaused: true), Is.EqualTo(0f), "Paused must keep TimeScale at 0.");

            state.Tick(1.5f, isPaused: true);
            Assert.That(state.Elapsed, Is.EqualTo(elapsedBeforePause).Within(0.0001f), "Timer must not advance while paused.");
            Assert.That(state.IsActive, Is.True);
            Assert.That(state.ComputeTimeScale(isPaused: false), Is.EqualTo(BossVictoryState.DefaultSlowMoDipScale).Within(0.0001f));

            state.Reset();
            Assert.That(state.HasTriggered, Is.False);
            Assert.That(state.IsActive, Is.False);
            Assert.That(state.TimeScale, Is.EqualTo(1f));
        }

        // ---- EnemyHealthBarState ------------------------------------------------------------------------------

        [Test]
        public void EnemyHealthBarState_HoldsChipThenDrainsSmoothlyAndSnapsOnHeal()
        {
            var state = new EnemyHealthBarState();
            state.Snap(1f);
            state.SetFraction(0.5f);

            Assert.That(state.CurrentFraction, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(state.ChipFraction, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(state.HoldTimer, Is.EqualTo(EnemyHealthBarState.DefaultChipHold).Within(0.0001f));

            // Still inside 0.22 s hold.
            state.Tick(0.18f);
            Assert.That(state.ChipFraction, Is.EqualTo(1f).Within(0.0001f));

            // 0.04 s remaining hold + 0.10 s drain at 0.65/s => 0.065 drained.
            state.Tick(0.14f);
            Assert.That(state.ChipFraction, Is.EqualTo(0.935f).Within(0.001f));

            // Overlapping hit refreshes hold and keeps existing chip peak.
            state.SetFraction(0.2f);
            Assert.That(state.ChipFraction, Is.EqualTo(0.935f).Within(0.001f));
            Assert.That(state.HoldTimer, Is.EqualTo(EnemyHealthBarState.DefaultChipHold).Within(0.0001f));

            // Heal snaps both bars up immediately with zero hold.
            state.SetFraction(0.85f);
            Assert.That(state.CurrentFraction, Is.EqualTo(0.85f).Within(0.0001f));
            Assert.That(state.ChipFraction, Is.EqualTo(0.85f).Within(0.0001f));
            Assert.That(state.HoldTimer, Is.EqualTo(0f));

            // Clamping bounds.
            state.SetFraction(2f);
            Assert.That(state.CurrentFraction, Is.EqualTo(1f));
            state.SetFraction(-0.5f);
            Assert.That(state.CurrentFraction, Is.EqualTo(0f));
        }

        [Test]
        public void EnemyHealthBarState_ShouldShow_HidesFullUnhurtAndDead_PreservesLurkers()
        {
            // Regular unhurt foe stays hidden whether idle or roused.
            Assert.That(EnemyHealthBarState.ShouldShow(1f, isDead: false, isRoused: false, hidesUntilFound: false), Is.False);
            Assert.That(EnemyHealthBarState.ShouldShow(1f, isDead: false, isRoused: true, hidesUntilFound: false), Is.False);

            // Any hurt living foe shows its bar.
            Assert.That(EnemyHealthBarState.ShouldShow(0.99f, isDead: false, isRoused: false, hidesUntilFound: false), Is.True);
            Assert.That(EnemyHealthBarState.ShouldShow(0.4f, isDead: false, isRoused: true, hidesUntilFound: true), Is.True);

            // Dead foes always stay hidden.
            Assert.That(EnemyHealthBarState.ShouldShow(0f, isDead: true, isRoused: true, hidesUntilFound: false), Is.False);
            Assert.That(EnemyHealthBarState.ShouldShow(0.5f, isDead: true, isRoused: true, hidesUntilFound: true), Is.False);

            // Lurking / digging foes preserve ShowBar(): hidden while unroused at full HP, shown once roused.
            Assert.That(EnemyHealthBarState.ShouldShow(1f, isDead: false, isRoused: false, hidesUntilFound: true), Is.False);
            Assert.That(EnemyHealthBarState.ShouldShow(1f, isDead: false, isRoused: true, hidesUntilFound: true), Is.True);
        }

        // ---- EnemyFlinchState ---------------------------------------------------------------------------------

        [Test]
        public void EnemyFlinchState_SnapsAwayFromHitDirectionAndDecaysToZero()
        {
            var flinch = new EnemyFlinchState();
            Assert.That(flinch.IsActive, Is.False);
            Assert.That(flinch.Strength, Is.EqualTo(0f));
            Assert.That(flinch.LocalPositionOffset, Is.EqualTo(Vector3.zero));
            Assert.That(flinch.LocalEulerOffset, Is.EqualTo(Vector3.zero));

            // Hit driving into enemy chest (local -Z): leans back (-10 deg X pitch) and recoils toward -Z.
            flinch.Trigger(0f, -1f);
            Assert.That(flinch.IsActive, Is.True);
            Assert.That(flinch.Strength, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(flinch.LocalEulerOffset.x, Is.EqualTo(-10f).Within(0.001f));
            Assert.That(flinch.LocalEulerOffset.z, Is.EqualTo(0f).Within(0.001f));
            Assert.That(flinch.LocalPositionOffset.z, Is.EqualTo(-EnemyFlinchState.DefaultRecoilDistance).Within(0.001f));

            // Halfway through 0.12 s => remaining 0.5, quadratic strength 0.25.
            flinch.Tick(0.06f);
            Assert.That(flinch.Strength, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(flinch.LocalEulerOffset.x, Is.EqualTo(-2.5f).Within(0.01f));

            // Full recovery clears cleanly.
            flinch.Tick(0.06f);
            Assert.That(flinch.IsActive, Is.False);
            Assert.That(flinch.Strength, Is.EqualTo(0f));
            Assert.That(flinch.LocalPositionOffset, Is.EqualTo(Vector3.zero));
            Assert.That(flinch.LocalEulerOffset, Is.EqualTo(Vector3.zero));

            // Side hit driving toward local +X: rolls right (-10 deg Z).
            flinch.Trigger(2f, 0f);
            Assert.That(flinch.LocalEulerOffset.z, Is.EqualTo(-10f).Within(0.001f));
            Assert.That(flinch.LocalPositionOffset.x, Is.EqualTo(EnemyFlinchState.DefaultRecoilDistance).Within(0.001f));

            // Zero direction safely falls back to backward snap.
            flinch.Trigger(0f, 0f);
            Assert.That(flinch.LocalEulerOffset.x, Is.EqualTo(-10f).Within(0.001f));
        }
    }
}
