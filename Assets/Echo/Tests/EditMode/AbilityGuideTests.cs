using Echo.Tutorial;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class AbilityGuideTests
    {
        [Test]
        public void Awakening_StaysSilentOnDuelStreet_ThenIntroducesMovesProgressively()
        {
            var guide = new AbilityGuideState(shareSession: false, displayDuration: 8f, cooldownDuration: 2f);

            // Silent through Awakening Plaza, Duel Street, and Forgotten Village.
            Assert.That(guide.Tick(0.1f, "Awakening", leadZ: 40f, hasEchoCharge: true), Is.Null);
            Assert.That(guide.Tick(0.1f, "Awakening", leadZ: 120f, hasEchoCharge: true), Is.Null);

            // Orchard Crossing introduces Charged Heavy first.
            Assert.That(guide.Tick(0.1f, "Awakening", leadZ: 155f, hasEchoCharge: true), Is.EqualTo(PlayerAbility.ChargedHeavy));

            // Demonstrating Charged Heavy marks it learned and clears prompt.
            Assert.That(guide.MarkLearned(PlayerAbility.ChargedHeavy), Is.True);
            Assert.That(guide.Active, Is.Null);

            // After cooldown, introduces Dash Slash.
            guide.Tick(2.1f, "Awakening", leadZ: 165f, hasEchoCharge: true);
            Assert.That(guide.Tick(0.1f, "Awakening", leadZ: 165f, hasEchoCharge: true), Is.EqualTo(PlayerAbility.DashSlash));
            guide.MarkLearned(PlayerAbility.DashSlash);

            // At the Mill approach, introduces Rolling Lunge and then Planted Echo.
            guide.Tick(2.1f, "Awakening", leadZ: 192f, hasEchoCharge: true);
            Assert.That(guide.Tick(0.1f, "Awakening", leadZ: 192f, hasEchoCharge: true), Is.EqualTo(PlayerAbility.RollingLunge));
            guide.MarkLearned(PlayerAbility.RollingLunge);

            guide.Tick(2.1f, "Awakening", leadZ: 205f, hasEchoCharge: true);
            Assert.That(guide.Tick(0.1f, "Awakening", leadZ: 205f, hasEchoCharge: true), Is.EqualTo(PlayerAbility.PlantedEcho));
        }

        [Test]
        public void WarFrontAndTideLock_IntroduceAerialPlungeAndEcho()
        {
            var guide = new AbilityGuideState(shareSession: false, displayDuration: 8f, cooldownDuration: 1f);
            guide.MarkLearned(PlayerAbility.ChargedHeavy);
            guide.MarkLearned(PlayerAbility.DashSlash);
            guide.MarkLearned(PlayerAbility.RollingLunge);

            Assert.That(guide.Tick(0.1f, "WarFront", leadZ: 235f, hasEchoCharge: true), Is.EqualTo(PlayerAbility.AerialSlash));
            guide.MarkLearned(PlayerAbility.AerialSlash);

            guide.Tick(1.1f, "WarFront", leadZ: 250f, hasEchoCharge: true);
            Assert.That(guide.Tick(0.1f, "WarFront", leadZ: 250f, hasEchoCharge: true), Is.EqualTo(PlayerAbility.PlungingSmash));
            guide.MarkLearned(PlayerAbility.PlungingSmash);

            guide.Tick(1.1f, "TideLock", leadZ: 10f, hasEchoCharge: true);
            Assert.That(guide.Tick(0.1f, "TideLock", leadZ: 10f, hasEchoCharge: true), Is.EqualTo(PlayerAbility.PlantedEcho));
        }

        [Test]
        public void FormatPrompt_AdaptsToKeyboardGamepadAndMixedCoop()
        {
            string kb = AbilityGuideState.FormatPrompt(PlayerAbility.ChargedHeavy, anyKeyboard: true, anyGamepad: false);
            string pad = AbilityGuideState.FormatPrompt(PlayerAbility.ChargedHeavy, anyKeyboard: false, anyGamepad: true);
            string mixed = AbilityGuideState.FormatPrompt(PlayerAbility.PlantedEcho, anyKeyboard: true, anyGamepad: true);

            Assert.That(kb, Does.Contain("K or right click"));
            Assert.That(kb, Does.Not.Contain(" / Y"));
            Assert.That(pad, Does.Contain("Y"));
            Assert.That(pad, Does.Not.Contain("K or right click"));
            Assert.That(mixed, Does.Contain("E / RB"));
        }

        [Test]
        public void ShouldSuppress_HidesDuringBossEntranceBossBarBossFightPauseAndTravel()
        {
            Assert.That(AbilityGuideState.ShouldSuppress(
                isPaused: false, isTravelling: false, bossFightActive: false,
                bossEntrancePlaying: false, bossBarShown: false, bossVictoryPlaying: false), Is.False);

            Assert.That(AbilityGuideState.ShouldSuppress(
                isPaused: true, isTravelling: false, bossFightActive: false,
                bossEntrancePlaying: false, bossBarShown: false), Is.True, "Must suppress when paused.");

            Assert.That(AbilityGuideState.ShouldSuppress(
                isPaused: false, isTravelling: true, bossFightActive: false,
                bossEntrancePlaying: false, bossBarShown: false), Is.True, "Must suppress during stage travel.");

            Assert.That(AbilityGuideState.ShouldSuppress(
                isPaused: false, isTravelling: false, bossFightActive: true,
                bossEntrancePlaying: false, bossBarShown: false), Is.True, "Must suppress during active boss fights.");

            Assert.That(AbilityGuideState.ShouldSuppress(
                isPaused: false, isTravelling: false, bossFightActive: false,
                bossEntrancePlaying: true, bossBarShown: false), Is.True, "Must suppress during boss entrance title card.");

            Assert.That(AbilityGuideState.ShouldSuppress(
                isPaused: false, isTravelling: false, bossFightActive: false,
                bossEntrancePlaying: false, bossBarShown: true), Is.True, "Must suppress while BossBar is visible.");

            Assert.That(AbilityGuideState.ShouldSuppress(
                isPaused: false, isTravelling: false, bossFightActive: false,
                bossEntrancePlaying: false, bossBarShown: false, bossVictoryPlaying: true), Is.True, "Must suppress during BossVictoryOverlay.");
        }

        [Test]
        public void TickFadeAlpha_GlidesSmoothlyAndHandlesInvalidDeltas()
        {
            float alpha = 0f;
            alpha = AbilityGuideState.TickFadeAlpha(alpha, visible: true, deltaTime: 0.05f, fadeInSpeed: 6f, fadeOutSpeed: 8f);
            Assert.That(alpha, Is.EqualTo(0.30f).Within(1e-4f));

            alpha = AbilityGuideState.TickFadeAlpha(alpha, visible: true, deltaTime: 1f, fadeInSpeed: 6f, fadeOutSpeed: 8f);
            Assert.That(alpha, Is.EqualTo(1f).Within(1e-4f));

            alpha = AbilityGuideState.TickFadeAlpha(alpha, visible: false, deltaTime: 0.05f, fadeInSpeed: 6f, fadeOutSpeed: 8f);
            Assert.That(alpha, Is.EqualTo(0.60f).Within(1e-4f));

            alpha = AbilityGuideState.TickFadeAlpha(alpha, visible: false, deltaTime: 1f, fadeInSpeed: 6f, fadeOutSpeed: 8f);
            Assert.That(alpha, Is.EqualTo(0f).Within(1e-4f));

            Assert.That(AbilityGuideState.TickFadeAlpha(0.5f, visible: true, deltaTime: 0f), Is.EqualTo(0.5f));
            Assert.That(AbilityGuideState.TickFadeAlpha(0.5f, visible: true, deltaTime: -1f), Is.EqualTo(0.5f));
            Assert.That(AbilityGuideState.TickFadeAlpha(float.NaN, visible: true, deltaTime: float.NaN), Is.EqualTo(0f));
        }

        [Test]
        public void RibbonVisuals_BuildEditorialHairlinesAndHideCleanlyWhenSuppressed()
        {
            var host = new UnityEngine.GameObject("AbilityGuideTestHost");
            try
            {
                AbilityGuide guide = host.AddComponent<AbilityGuide>();
                guide.BuildCanvas();

                Assert.That(guide.RibbonRect, Is.Not.Null);
                Assert.That(guide.RibbonRect.Find("Gold Border Top"), Is.Not.Null, "Ribbon should have a warm-gold top hairline.");
                Assert.That(guide.RibbonRect.Find("Gold Border Bottom"), Is.Not.Null, "Ribbon should have a warm-gold bottom hairline.");
                Assert.That(guide.RibbonRect.Find("Crest Left"), Is.Not.Null);
                Assert.That(guide.RibbonRect.Find("Crest Right"), Is.Not.Null);
                Assert.That(guide.RibbonRect.sizeDelta.y, Is.LessThanOrEqualTo(42f), "Ribbon must keep a sleek low vertical profile.");
                Assert.That(guide.RibbonRect.anchorMin.y, Is.EqualTo(0f), "Ribbon should sit cleanly at lower-center clear of top HUD bars.");

                // Show a prompt and fade in.
                guide.ApplyDisplayState("Hold K — Charged Heavy", suppressed: false, deltaTime: 0.25f);
                Assert.That(guide.Shown, Is.EqualTo("Hold K — Charged Heavy"));
                Assert.That(guide.IsSuppressed, Is.False);
                Assert.That(guide.RibbonAlpha, Is.GreaterThan(0.9f));
                Assert.That(guide.RibbonRect.gameObject.activeSelf, Is.True);

                // Suppress (e.g., boss entrance / boss bar visible): Shown clears immediately and alpha fades out to hidden.
                guide.ApplyDisplayState("Hold K — Charged Heavy", suppressed: true, deltaTime: 0.05f);
                Assert.That(guide.Shown, Is.Empty);
                Assert.That(guide.IsSuppressed, Is.True);
                Assert.That(guide.RibbonAlpha, Is.LessThan(1f));

                guide.ApplyDisplayState("Hold K — Charged Heavy", suppressed: true, deltaTime: 0.5f);
                Assert.That(guide.RibbonAlpha, Is.EqualTo(0f).Within(1e-4f));
                Assert.That(guide.RibbonRect.gameObject.activeSelf, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
    }
}
