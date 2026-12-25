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
        public void AMoveIsShownOnce_AndNotAtAllIfItHasBeenDone()
        {
            var guide = new AbilityGuideState(shareSession: false, displayDuration: 5f, cooldownDuration: 1f);
            guide.MarkLearned(PlayerAbility.DashSlash);
            Assert.That(guide.Tick(0.1f, "Awakening", leadZ: 155f, hasEchoCharge: true), Is.EqualTo(PlayerAbility.ChargedHeavy));
            guide.Tick(5f, "Awakening", leadZ: 155f, hasEchoCharge: true);
            Assert.That(guide.Active, Is.Null, "Brief.");
            for (float t = 0f; t < 30f; t += 0.5f)
            {
                Assert.That(guide.Tick(0.5f, "Awakening", leadZ: 155f, hasEchoCharge: true), Is.Null, "Not again, and not what they know.");
            }

            Assert.That(guide.IsLearned(PlayerAbility.ChargedHeavy), Is.False, "Seen is not done.");
            Assert.That(guide.MarkLearned(PlayerAbility.ChargedHeavy), Is.True);
        }

        [Test]
        public void HintsKeepQuiet_WhileSomethingBiggerIsGoingOn()
        {
            Assert.That(AbilityGuideState.ShouldSuppress(false, false, false, false), Is.False);
            Assert.That(AbilityGuideState.ShouldSuppress(true, false, false, false), Is.True, "Paused.");
            Assert.That(AbilityGuideState.ShouldSuppress(false, true, false, false), Is.True, "Between two maps.");
            Assert.That(AbilityGuideState.ShouldSuppress(false, false, true, false), Is.True, "A boss fight.");
            Assert.That(AbilityGuideState.ShouldSuppress(false, false, false, true), Is.True, "A boss has just been beaten.");
        }
    }
}
