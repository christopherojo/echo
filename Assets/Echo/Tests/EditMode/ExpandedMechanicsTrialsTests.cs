using Echo.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class ExpandedMechanicsTrialsTests
    {
        [Test]
        public void Coordinates_SitInsideWalkableAwakeningZones_WithProperAerialElevationAndSealSpacing()
        {
            // Trial 1: Pear Gate Orchard Entry (X 9..17, Z 149..154) — graceful carved chime arch clear of the Death court!
            Vector3 aerial = ExpandedMechanicsTrialsState.AerialPlazaCenter;
            Assert.That(aerial.x, Is.InRange(10f, 16f));
            Assert.That(aerial.z, Is.InRange(149f, 154f));

            // Crystal hitboxes stay strictly above grounded Light (1.50 m) and Heavy (1.70 m) reach.
            float leftBottom = ExpandedMechanicsTrialsState.AerialCrystalLeft.y - ExpandedMechanicsTrialsState.AerialCrystalColliderRadius;
            float rightBottom = ExpandedMechanicsTrialsState.AerialCrystalRight.y - ExpandedMechanicsTrialsState.AerialCrystalColliderRadius;
            Assert.That(leftBottom, Is.GreaterThan(1.70f));
            Assert.That(rightBottom, Is.GreaterThan(1.70f));

            // Trial 2: Post-Combo East Sanctuary Bay (X -3..6.3, Z 44..50) — strictly AFTER Combo Court (Z=32..44)!
            Vector3 ward = ExpandedMechanicsTrialsState.GuardBreakWardPosition;
            Assert.That(ward.x, Is.InRange(2.8f, 5.8f));
            Assert.That(ward.z, Is.InRange(44.5f, 49.5f));

            // Post-Dodge Health Orb Station (Dodge -> Parry Neck, Z 62..68) — strictly AFTER Dodge Court!
            Assert.That(ExpandedMechanicsTrialsState.HealStationPosition.z, Is.InRange(63f, 67f));

            // Trial 5: Forgotten Village South Plaza (X 3..23, Z 120..128) — Hit-Bell -> Dodge-Attack -> Second Bell (5.0 m span).
            Assert.That(ExpandedMechanicsTrialsState.DodgeBellWestPosition.z, Is.InRange(121f, 128f));
            Assert.That(ExpandedMechanicsTrialsState.DodgeBellEastPosition.z, Is.InRange(121f, 128f));
            Assert.That(ExpandedMechanicsTrialsState.DodgeBellSpacing, Is.EqualTo(5.0f).Within(0.1f));

            // Trial 6: Forgotten Village Mid Plaza (X 3..23, Z 129..137) — Plunging Smash Carved Floor Medallion.
            Vector3 plunge = ExpandedMechanicsTrialsState.PlungeSealPosition;
            Assert.That(plunge.x, Is.InRange(9f, 17f));
            Assert.That(plunge.z, Is.InRange(129f, 137f));

            // Trial 3: Forgotten Village Upper Courtyard (X 3..23, Z 139..147), seals spaced 6.5 m apart.
            Vector3 sealA = ExpandedMechanicsTrialsState.EchoSealAPosition;
            Vector3 sealB = ExpandedMechanicsTrialsState.EchoSealBPosition;
            Vector3 spring = ExpandedMechanicsTrialsState.EchoSpringPosition;
            Assert.That(sealA.x, Is.InRange(7f, 19f));
            Assert.That(sealB.x, Is.InRange(7f, 19f));
            Assert.That(spring.x, Is.InRange(7f, 19f));
            Assert.That(sealA.z, Is.InRange(139f, 147f));
            Assert.That(ExpandedMechanicsTrialsState.EchoSealSpacing, Is.EqualTo(6.5f).Within(0.05f));

            // Trial 4: Orchard Entry Plaza (X 9..17, Z 152..162).
            Vector3 shrine = ExpandedMechanicsTrialsState.FlaskShrinePosition;
            Assert.That(shrine.x, Is.InRange(9.5f, 16.5f));
            Assert.That(shrine.z, Is.InRange(153f, 161f));

            // Zero overlap with active Combo (32..44), Dodge (50..62), Parry (68..80), or Death (84..96) courts!
            Vector3 dodgeBellMid = (ExpandedMechanicsTrialsState.DodgeBellWestPosition + ExpandedMechanicsTrialsState.DodgeBellEastPosition) * 0.5f;
            Vector3 echoMid = (ExpandedMechanicsTrialsState.EchoSealAPosition + ExpandedMechanicsTrialsState.EchoSealBPosition) * 0.5f;
            Vector3[] allTrialCentres =
            {
                aerial, ward, dodgeBellMid, plunge, echoMid, shrine,
            };
            foreach (Vector3 p in allTrialCentres)
            {
                bool insideDuelCourt = (p.z >= 32f && p.z <= 44f)
                    || (p.z >= 50f && p.z <= 62f)
                    || (p.z >= 68f && p.z <= 80f)
                    || (p.z >= 84f && p.z <= 96f);
                Assert.That(insideDuelCourt, Is.False, $"Trial at {p} must sit in its own uncontested bay, never on top of a duel court.");
            }
        }

        [Test]
        public void AerialChimes_GroundedHitsBounce_TwoAerialHitsCompleteOnceWithDeduplicatedExp()
        {
            var state = new ExpandedMechanicsTrialsState();

            AerialHitOutcome bounce = state.RegisterCrystalHit(0, isAerialAttack: false);
            Assert.That(bounce.Kind, Is.EqualTo(AerialHitKind.GroundedBounce));
            Assert.That(bounce.ExpAwarded, Is.EqualTo(0));
            Assert.That(state.AerialGroundedBounces, Is.EqualTo(1));
            Assert.That(state.CrystalsShatteredCount, Is.EqualTo(0));

            AerialHitOutcome first = state.RegisterCrystalHit(0, isAerialAttack: true);
            Assert.That(first.Kind, Is.EqualTo(AerialHitKind.CrystalShattered));
            Assert.That(first.RemainingCrystals, Is.EqualTo(1));
            Assert.That(first.ExpAwarded, Is.EqualTo(0));
            Assert.That(state.IsCompleted(TrialKind.AerialChimes), Is.False);

            // Duplicate hit on already-shattered crystal is ignored.
            AerialHitOutcome duplicate = state.RegisterCrystalHit(0, isAerialAttack: true);
            Assert.That(duplicate.Kind, Is.EqualTo(AerialHitKind.Ignored));
            Assert.That(duplicate.ExpAwarded, Is.EqualTo(0));

            AerialHitOutcome second = state.RegisterCrystalHit(1, isAerialAttack: true);
            Assert.That(second.Kind, Is.EqualTo(AerialHitKind.TrialCompleted));
            Assert.That(second.RemainingCrystals, Is.EqualTo(0));
            Assert.That(second.ExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.AerialExpReward));
            Assert.That(state.IsCompleted(TrialKind.AerialChimes), Is.True);
            Assert.That(state.TotalExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.AerialExpReward));
            Assert.That(state.IsCelebrationActive, Is.True);

            // Re-hitting after completion never awards duplicate EXP.
            AerialHitOutcome after = state.RegisterCrystalHit(1, isAerialAttack: true);
            Assert.That(after.Kind, Is.EqualTo(AerialHitKind.Ignored));
            Assert.That(state.TotalExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.AerialExpReward));
        }

        [Test]
        public void ChargedGuardBreak_LightBounces_ChargedHeavyShattersInOneBlow_ThreeUnchargedHeaviesAlsoShatter()
        {
            var chargedState = new ExpandedMechanicsTrialsState();

            WardHitOutcome light = chargedState.RegisterWardHit(isHeavy: false, chargeLevel: 0);
            Assert.That(light.Kind, Is.EqualTo(WardHitKind.LightDeflected));
            Assert.That(light.ExpAwarded, Is.EqualTo(0));
            Assert.That(chargedState.WardLightBounces, Is.EqualTo(1));
            Assert.That(chargedState.IsCompleted(TrialKind.ChargedGuardBreak), Is.False);

            WardHitOutcome charged = chargedState.RegisterWardHit(isHeavy: true, chargeLevel: 2);
            Assert.That(charged.Kind, Is.EqualTo(WardHitKind.Shattered));
            Assert.That(charged.ExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.GuardBreakExpReward));
            Assert.That(chargedState.IsCompleted(TrialKind.ChargedGuardBreak), Is.True);

            WardHitOutcome repeat = chargedState.RegisterWardHit(isHeavy: true, chargeLevel: 2);
            Assert.That(repeat.Kind, Is.EqualTo(WardHitKind.AlreadyBroken));
            Assert.That(repeat.ExpAwarded, Is.EqualTo(0));
            Assert.That(chargedState.TotalExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.GuardBreakExpReward));

            // Alternative path: 3 uncharged heavy hits also break the ward.
            var heavyTapState = new ExpandedMechanicsTrialsState();
            Assert.That(heavyTapState.RegisterWardHit(isHeavy: true, chargeLevel: 0).Kind, Is.EqualTo(WardHitKind.Cracked));
            Assert.That(heavyTapState.RegisterWardHit(isHeavy: true, chargeLevel: 0).Kind, Is.EqualTo(WardHitKind.Cracked));
            WardHitOutcome third = heavyTapState.RegisterWardHit(isHeavy: true, chargeLevel: 0);
            Assert.That(third.Kind, Is.EqualTo(WardHitKind.Shattered));
            Assert.That(third.ExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.GuardBreakExpReward));
        }

        [Test]
        public void PlantedEchoHarmony_RequiresEchoOrCoopPartner_AndDecaysAfterWindow()
        {
            var state = new ExpandedMechanicsTrialsState();

            EchoSealOutcome litA = state.RegisterSealHit(0, isEcho: false, attackerIndex: 0);
            Assert.That(litA.Kind, Is.EqualTo(EchoSealKind.SealLit));
            Assert.That(state.SealResonance(0), Is.EqualTo(1f).Within(0.001f));

            // Same solo player striking both seals without an Echo gets nudged.
            EchoSealOutcome soloCheese = state.RegisterSealHit(1, isEcho: false, attackerIndex: 0);
            Assert.That(soloCheese.Kind, Is.EqualTo(EchoSealKind.NeedEchoOrPartner));
            Assert.That(state.IsCompleted(TrialKind.PlantedEchoHarmony), Is.False);

            // Waiting past the harmonic window clears seal resonance cleanly.
            state.Tick(ExpandedMechanicsTrialsState.EchoHarmonyWindow + 0.1f);
            Assert.That(state.SealResonance(0), Is.EqualTo(0f));
            Assert.That(state.SealResonance(1), Is.EqualTo(0f));

            // Planted Echo on Seal A + Player on Seal B within window completes with EXP + Bonus Flask.
            Assert.That(state.RegisterSealHit(0, isEcho: true, attackerIndex: 0).Kind, Is.EqualTo(EchoSealKind.SealLit));
            state.Tick(0.4f);
            EchoSealOutcome harmony = state.RegisterSealHit(1, isEcho: false, attackerIndex: 0);
            Assert.That(harmony.Kind, Is.EqualTo(EchoSealKind.HarmonyCompleted));
            Assert.That(harmony.ExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.EchoHarmonyExpReward));
            Assert.That(harmony.GrantBonusFlask, Is.True);
            Assert.That(state.IsCompleted(TrialKind.PlantedEchoHarmony), Is.True);
            Assert.That(state.SealResonance(0), Is.EqualTo(1f));
            Assert.That(state.SealResonance(1), Is.EqualTo(1f));

            // 2P Co-op: P1 on Seal A + P2 on Seal B also completes cleanly.
            var coopState = new ExpandedMechanicsTrialsState();
            Assert.That(coopState.RegisterSealHit(0, isEcho: false, attackerIndex: 0).Kind, Is.EqualTo(EchoSealKind.SealLit));
            EchoSealOutcome coopHarmony = coopState.RegisterSealHit(1, isEcho: false, attackerIndex: 1);
            Assert.That(coopHarmony.Kind, Is.EqualTo(EchoSealKind.HarmonyCompleted));
            Assert.That(coopHarmony.GrantBonusFlask, Is.True);
        }

        [Test]
        public void EchoFlaskShrine_ClaimsOnce_FormatsBindingPerDevice_AndDeduplicatesExp()
        {
            var state = new ExpandedMechanicsTrialsState();

            ShrineVisitOutcome first = state.RegisterShrineClaim(anyKeyboard: true, anyGamepad: true);
            Assert.That(first.Kind, Is.EqualTo(ShrineVisitKind.Completed));
            Assert.That(first.ExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.FlaskShrineExpReward));
            Assert.That(state.ActiveCelebration, Does.Contain("Q / LB"));

            ShrineVisitOutcome second = state.RegisterShrineClaim(anyKeyboard: false, anyGamepad: true);
            Assert.That(second.Kind, Is.EqualTo(ShrineVisitKind.AlreadyCompleted));
            Assert.That(second.ExpAwarded, Is.EqualTo(0));
            Assert.That(state.TotalExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.FlaskShrineExpReward));
        }

        [Test]
        public void ProximityHints_AreCoopSafe_RespectSuppression_PrioritizeCelebration_AndHideWhenComplete()
        {
            var state = new ExpandedMechanicsTrialsState();

            // Far away (Awakening Plaza): no prompt.
            string far = state.EvaluateCaption(new[] { new Vector3(0f, 0f, 0f) }, anyKeyboard: true, anyGamepad: false, suppress: false);
            Assert.That(far, Is.Empty);

            // Co-op: P1 far away, P2 near Trial 2 -> shows gamepad prompt.
            string coopPrompt = state.EvaluateCaption(
                new[] { new Vector3(0f, 0f, 5f), ExpandedMechanicsTrialsState.GuardBreakWardPosition + Vector3.right * 1.2f },
                anyKeyboard: false, anyGamepad: true, suppress: false);
            Assert.That(coopPrompt, Does.Contain("Hold Y"));

            // Suppressed (paused / boss fight / Duel Street caption): empty.
            string suppressed = state.EvaluateCaption(
                new[] { ExpandedMechanicsTrialsState.GuardBreakWardPosition },
                anyKeyboard: true, anyGamepad: false, suppress: true);
            Assert.That(suppressed, Is.Empty);

            // Completing Trial 2 shows celebration immediately, then hides permanently after CelebrationDuration.
            state.RegisterWardHit(isHeavy: true, chargeLevel: 2);
            string celebrating = state.EvaluateCaption(
                new[] { ExpandedMechanicsTrialsState.GuardBreakWardPosition },
                anyKeyboard: true, anyGamepad: false, suppress: false);
            Assert.That(celebrating, Does.Contain("Guard Broken"));

            state.Tick(ExpandedMechanicsTrialsState.CelebrationDuration + 0.1f);
            string afterCelebration = state.EvaluateCaption(
                new[] { ExpandedMechanicsTrialsState.GuardBreakWardPosition },
                anyKeyboard: true, anyGamepad: false, suppress: false);
            Assert.That(afterCelebration, Is.Empty, "Completed trial no longer nags the player.");
        }

        [Test]
        public void DodgeAttackBells_RequiresDodgeAttackOnSecondBell_AndAwardsExpOnce()
        {
            var state = new ExpandedMechanicsTrialsState();

            Assert.That(state.RegisterDodgeBellHit(0, isDodgeAttack: false).Kind, Is.EqualTo(DodgeBellKind.FirstBellLit));
            Assert.That(state.RegisterDodgeBellHit(1, isDodgeAttack: false).Kind, Is.EqualTo(DodgeBellKind.NeedDodgeAttack));
            Assert.That(state.IsCompleted(TrialKind.DodgeAttackBells), Is.False);

            DodgeBellOutcome complete = state.RegisterDodgeBellHit(0, isDodgeAttack: true);
            Assert.That(complete.Kind, Is.EqualTo(DodgeBellKind.ComboCompleted));
            Assert.That(complete.ExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.DodgeBellExpReward));
            Assert.That(state.IsCompleted(TrialKind.DodgeAttackBells), Is.True);

            Assert.That(state.RegisterDodgeBellHit(1, isDodgeAttack: true).Kind, Is.EqualTo(DodgeBellKind.AlreadyCompleted));
            Assert.That(state.TotalExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.DodgeBellExpReward));
        }

        [Test]
        public void PlungingSmashSeal_RejectsGroundedHits_AndShattersOnAerialHeavy()
        {
            var state = new ExpandedMechanicsTrialsState();

            Assert.That(state.RegisterPlungeSealHit(isPlungingSmash: false).Kind, Is.EqualTo(PlungeSealKind.WrongAttack));
            Assert.That(state.PlungeWrongHits, Is.EqualTo(1));
            Assert.That(state.IsCompleted(TrialKind.PlungingSmashSeal), Is.False);

            PlungeSealOutcome shatter = state.RegisterPlungeSealHit(isPlungingSmash: true);
            Assert.That(shatter.Kind, Is.EqualTo(PlungeSealKind.Shattered));
            Assert.That(shatter.ExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.PlungeSealExpReward));
            Assert.That(state.IsCompleted(TrialKind.PlungingSmashSeal), Is.True);

            Assert.That(state.RegisterPlungeSealHit(isPlungingSmash: true).Kind, Is.EqualTo(PlungeSealKind.AlreadyBroken));
            Assert.That(state.TotalExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.PlungeSealExpReward));
        }

        [Test]
        public void AllSixTrialsCompleted_AwardsExactTotalExpWithoutDoubleCounting()
        {
            var state = new ExpandedMechanicsTrialsState();

            state.RegisterCrystalHit(0, isAerialAttack: true);
            state.RegisterCrystalHit(1, isAerialAttack: true);
            state.RegisterWardHit(isHeavy: true, chargeLevel: 1);
            state.RegisterSealHit(0, isEcho: true, attackerIndex: 0);
            state.RegisterSealHit(1, isEcho: false, attackerIndex: 0);
            state.RegisterShrineClaim(anyKeyboard: true, anyGamepad: false);
            state.RegisterDodgeBellHit(0, isDodgeAttack: false);
            state.RegisterDodgeBellHit(1, isDodgeAttack: true);
            state.RegisterPlungeSealHit(isPlungingSmash: true);

            Assert.That(state.CompletedCount, Is.EqualTo(ExpandedMechanicsTrialsState.TrialCount));
            Assert.That(state.AllCompleted, Is.True);
            Assert.That(state.TotalExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.MaxTotalExpReward));

            // Extra attempts after full completion change nothing.
            state.RegisterCrystalHit(0, isAerialAttack: true);
            state.RegisterWardHit(isHeavy: true, chargeLevel: 2);
            state.RegisterSealHit(0, isEcho: true, attackerIndex: 0);
            state.RegisterShrineClaim(anyKeyboard: true, anyGamepad: false);
            state.RegisterDodgeBellHit(0, isDodgeAttack: true);
            state.RegisterPlungeSealHit(isPlungingSmash: true);
            Assert.That(state.TotalExpAwarded, Is.EqualTo(ExpandedMechanicsTrialsState.MaxTotalExpReward));
        }
    }
}
