using Echo.Tutorial;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class AbilityGuideTests
    {
        [Test]
        public void Awakening_IsSilent_ItsLessonsStandInTheWay()
        {
            var guide = new AbilityGuideState(shareSession: false, displayDuration: 8f, cooldownDuration: 0f);
            foreach (float z in new[] { 5f, 40f, 120f, 155f, 192f, 260f })
            {
                Assert.That(guide.Tick(0.1f, "Awakening", leadZ: z, hasEchoCharge: true), Is.Null, $"At {z}.");
            }
        }

        [TestCase("WarFront", PlayerAbility.AerialSlash)]
        [TestCase("SaltPans", PlayerAbility.PlungingSmash)]
        [TestCase("Greenwood", PlayerAbility.DashSlash)]
        [TestCase("Highmarch", PlayerAbility.RollingLunge)]
        public void EachMoveThatJoinsTwo_HasAStageOfItsOwn(string stage, PlayerAbility move)
        {
            var guide = new AbilityGuideState(shareSession: false, displayDuration: 8f, cooldownDuration: 1f);
            guide.MarkLearned(PlayerAbility.PlantedEcho);
            Assert.That(guide.Tick(0.1f, stage, leadZ: 10f, hasEchoCharge: true), Is.EqualTo(move));
            guide.MarkLearned(move);
            guide.Tick(1.1f, stage, leadZ: 10f, hasEchoCharge: true);
            Assert.That(guide.Tick(0.1f, stage, leadZ: 10f, hasEchoCharge: true), Is.Null, "One new move in a stage.");
        }

        /// <summary>N431: they are learned on the Tangled Mile; after it whatever they haven't used comes back once as a reminder.</summary>
        [Test]
        public void WhatWasNotUsedOfTheEchosHelp_IsShownOnceMore_AfterTheLessons()
        {
            var before = new AbilityGuideState(shareSession: false, displayDuration: 1f, cooldownDuration: 0f);
            Assert.That(before.Tick(0.5f, "BuriedPass", leadZ: 10f, hasEchoCharge: true), Is.Null, "Locked until then.");
            Assert.That(before.Tick(0.5f, "Ashforge", leadZ: 10f, hasEchoCharge: false), Is.Null, "Nobody has an echo to call.");

            var guide = new AbilityGuideState(shareSession: false, displayDuration: 1f, cooldownDuration: 0f);
            guide.MarkLearned(PlayerAbility.EchoDodge);
            var seen = new System.Collections.Generic.HashSet<PlayerAbility>();
            for (float t = 0f; t < 20f; t += 0.5f)
            {
                PlayerAbility? now = guide.Tick(0.5f, "Ashforge", leadZ: 10f, hasEchoCharge: true);
                if (now.HasValue)
                {
                    seen.Add(now.Value);
                }
            }

            Assert.That(seen, Is.EquivalentTo(new[] { PlayerAbility.EchoPush, PlayerAbility.EchoStrike, PlayerAbility.EchoGuard }));
        }

        [Test]
        public void WarFront_RemindsOfTheEchoAndTheChargedBlow_WhereItAsksForThem()
        {
            var guide = new AbilityGuideState(shareSession: false, displayDuration: 8f, cooldownDuration: 0f);
            guide.MarkLearned(PlayerAbility.AerialSlash);
            Assert.That(guide.Tick(0.1f, "WarFront", leadZ: 345f, hasEchoCharge: true), Is.EqualTo(PlayerAbility.PlantedEcho));
            guide.MarkLearned(PlayerAbility.PlantedEcho);
            Assert.That(guide.Tick(0.1f, "WarFront", leadZ: 360f, hasEchoCharge: true), Is.EqualTo(PlayerAbility.ChargedHeavy));
        }

        [Test]
        public void AMoveIsShownOnce_AndNotAtAllIfItHasBeenDone()
        {
            var guide = new AbilityGuideState(shareSession: false, displayDuration: 5f, cooldownDuration: 1f);
            guide.MarkLearned(PlayerAbility.AerialSlash);
            Assert.That(guide.Tick(0.1f, "WarFront", leadZ: 360f, hasEchoCharge: true), Is.EqualTo(PlayerAbility.ChargedHeavy));
            guide.Tick(5f, "WarFront", leadZ: 360f, hasEchoCharge: true);
            Assert.That(guide.Active, Is.Null, "Brief.");
            for (float t = 0f; t < 30f; t += 0.5f)
            {
                Assert.That(guide.Tick(0.5f, "WarFront", leadZ: 360f, hasEchoCharge: true), Is.Null, "Not again, and not what they know.");
            }

            Assert.That(guide.IsLearned(PlayerAbility.ChargedHeavy), Is.False, "Seen is not done.");
            Assert.That(guide.MarkLearned(PlayerAbility.ChargedHeavy), Is.True);
        }

        [Test]
        public void InThePlacesToPractise_ItSaysNothing([Values("CombatArena", "TrainingGround")] string scene)
        {
            var guide = new AbilityGuideState(shareSession: false, displayDuration: 5f, cooldownDuration: 0f);
            Assert.That(guide.Tick(0.1f, scene, leadZ: 0f, hasEchoCharge: true), Is.Null);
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
