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
    }
}
