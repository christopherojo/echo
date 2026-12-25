using System.Collections.Generic;
using Echo.Combat;
using Echo.Vfx;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class AtmosphereAndImpactVfxTests
    {
        // ---- BiomeAtmosphereProfile ---------------------------------------------------------------------------

        [Test]
        public void BiomeAtmosphereProfile_AllNineCampaignScenesHaveValidBudgetsAndBounds()
        {
            Assert.That(BiomeAtmosphereProfile.CampaignSceneNames.Length, Is.EqualTo(11));

            foreach (string scene in BiomeAtmosphereProfile.CampaignSceneNames)
            {
                BiomeAtmosphereProfile profile = BiomeAtmosphereProfile.ForScene(scene);
                Assert.That(profile, Is.Not.Null);
                Assert.That(profile.BiomeKey, Is.EqualTo(scene));
                Assert.That(profile.TotalMaxParticles,
                    Is.InRange(BiomeAtmosphereProfile.MinBudgetParticles, BiomeAtmosphereProfile.MaxBudgetParticles),
                    $"Scene '{scene}' total active particle budget must stay within 35..65.");

                AssertValidLayer(profile.Primary, scene);
                AssertValidLayer(profile.Secondary, scene);
            }
        }

        [Test]
        public void BiomeAtmosphereProfile_MapsExpectedKindsPerBiome()
        {
            Assert.That(BiomeAtmosphereProfile.ForScene("Awakening").Kind, Is.EqualTo(AtmosphereKind.BlossomAndMemory));
            Assert.That(BiomeAtmosphereProfile.ForScene("WarFront").Kind, Is.EqualTo(AtmosphereKind.SeaSprayAndStraw));
            Assert.That(BiomeAtmosphereProfile.ForScene("TideLock").Kind, Is.EqualTo(AtmosphereKind.SeaSprayAndStraw));
            Assert.That(BiomeAtmosphereProfile.ForScene("SaltPans").Kind, Is.EqualTo(AtmosphereKind.SaltGlint));
            Assert.That(BiomeAtmosphereProfile.ForScene("Highmarch").Kind, Is.EqualTo(AtmosphereKind.SnowCrystals));
            Assert.That(BiomeAtmosphereProfile.ForScene("BuriedPass").Kind, Is.EqualTo(AtmosphereKind.SnowCrystals));
            Assert.That(BiomeAtmosphereProfile.ForScene("Ashforge").Kind, Is.EqualTo(AtmosphereKind.ForgeEmbers));
            Assert.That(BiomeAtmosphereProfile.ForScene("Fenlight").Kind, Is.EqualTo(AtmosphereKind.FireflyMotes));
            Assert.That(BiomeAtmosphereProfile.ForScene("Greenwood").Kind, Is.EqualTo(AtmosphereKind.ForestPollen));
            Assert.That(BiomeAtmosphereProfile.ForScene("LostValley").Kind, Is.EqualTo(AtmosphereKind.BlossomAndMemory));
            Assert.That(BiomeAtmosphereProfile.ForScene("OldCapital").Kind, Is.EqualTo(AtmosphereKind.FireflyMotes));
        }

        [Test]
        public void BiomeAtmosphereProfile_AllNineScenesHaveDistinctSignatures()
        {
            var signatures = new HashSet<string>();
            foreach (string scene in BiomeAtmosphereProfile.CampaignSceneNames)
            {
                BiomeAtmosphereProfile p = BiomeAtmosphereProfile.ForScene(scene);
                string signature = $"{p.Primary.ColorMin}|{p.Primary.VelocityMin}|{p.Primary.MaxParticles}|{p.Secondary.ColorMin}";
                Assert.That(signatures.Add(signature), Is.True, $"Scene '{scene}' should have a distinct particle signature.");
            }
        }

        [Test]
        public void BiomeAtmosphereProfile_CaseInsensitiveAndUnknownSceneFallsBackCleanly()
        {
            BiomeAtmosphereProfile lower = BiomeAtmosphereProfile.ForScene("  ashforge ");
            Assert.That(lower.Kind, Is.EqualTo(AtmosphereKind.ForgeEmbers));
            Assert.That(lower.Primary.VelocityMin.y, Is.GreaterThan(0f), "Ashforge embers must rise upward.");

            BiomeAtmosphereProfile fallback = BiomeAtmosphereProfile.ForScene("UnknownTestScene");
            Assert.That(fallback.Kind, Is.EqualTo(AtmosphereKind.NeutralMotes));
            Assert.That(fallback.TotalMaxParticles,
                Is.InRange(BiomeAtmosphereProfile.MinBudgetParticles, BiomeAtmosphereProfile.MaxBudgetParticles));

            BiomeAtmosphereProfile empty = BiomeAtmosphereProfile.ForScene(null);
            Assert.That(empty.Kind, Is.EqualTo(AtmosphereKind.NeutralMotes));
        }

        [Test]
        public void BiomeAtmosphereProfile_PhysicalMotionMatchesBiomeLore()
        {
            BiomeAtmosphereProfile highmarch = BiomeAtmosphereProfile.ForScene("Highmarch");
            Assert.That(highmarch.Primary.VelocityMin.x, Is.GreaterThan(1f), "Highmarch snow should blow diagonally.");
            Assert.That(highmarch.Primary.VelocityMax.y, Is.LessThan(0f), "Highmarch snow should descend.");

            BiomeAtmosphereProfile ashforge = BiomeAtmosphereProfile.ForScene("Ashforge");
            Assert.That(ashforge.Primary.VelocityMin.y, Is.GreaterThan(1f), "Ashforge embers should rise buoyantly.");

            BiomeAtmosphereProfile fenlight = BiomeAtmosphereProfile.ForScene("Fenlight");
            Assert.That(fenlight.Primary.Twinkle, Is.True, "Fenlight fireflies should flicker.");

            BiomeAtmosphereProfile saltPans = BiomeAtmosphereProfile.ForScene("SaltPans");
            Assert.That(saltPans.Primary.Shape, Is.EqualTo(AtmosphereParticleShape.Diamond), "SaltPans should use crystal glints.");
            Assert.That(saltPans.Primary.VelocityMin.y, Is.GreaterThan(0f), "SaltPans glint dust should lift gently.");
        }

        // ---- SunShaftRig --------------------------------------------------------------------------------------

        [Test]
        public void SunShaftRig_AllNineScenesStayWithinSafeAlphaCeiling()
        {
            foreach (string scene in BiomeAtmosphereProfile.CampaignSceneNames)
            {
                SunShaftRig.SunShaftProfile profile = SunShaftRig.ProfileForScene(scene);
                Assert.That(profile, Is.Not.Null);
                Assert.That(profile.BiomeKey, Is.EqualTo(scene));
                Assert.That(profile.Alpha, Is.GreaterThan(0f).And.LessThanOrEqualTo(SunShaftRig.MaxSafeAlpha),
                    $"Scene '{scene}' sun shaft alpha must stay <= 0.11.");
                Assert.That(profile.Alpha, Is.LessThanOrEqualTo(SunShaftRig.AuditAlphaCeiling));
                Assert.That(profile.Width, Is.GreaterThan(1f));
                Assert.That(profile.Height, Is.GreaterThan(5f));

                for (float t = 0f; t < 12f; t += 0.35f)
                {
                    float breathing = SunShaftRig.ComputeBreathingAlpha(profile, t, phase: 0.7f, weight: 1f);
                    Assert.That(breathing, Is.GreaterThan(0f).And.LessThanOrEqualTo(SunShaftRig.MaxSafeAlpha));
                }
            }
        }

        [Test]
        public void SunShaftRig_BiomeMoodsAndFallbackAreDistinctAndAccurate()
        {
            SunShaftRig.SunShaftProfile awakening = SunShaftRig.ProfileForScene("Awakening");
            SunShaftRig.SunShaftProfile ashforge = SunShaftRig.ProfileForScene("Ashforge");
            SunShaftRig.SunShaftProfile fenlight = SunShaftRig.ProfileForScene("Fenlight");
            SunShaftRig.SunShaftProfile tideLock = SunShaftRig.ProfileForScene("TideLock");
            SunShaftRig.SunShaftProfile fallback = SunShaftRig.ProfileForScene("NonExistentScene");

            Assert.That(awakening.Tint.r, Is.GreaterThan(awakening.Tint.b), "Awakening shafts should be warm golden.");
            Assert.That(ashforge.Tint.r, Is.GreaterThan(ashforge.Tint.g), "Ashforge kiln shafts should be amber-orange.");
            Assert.That(fenlight.OverheadCone, Is.True, "Fenlight should use soft moon/lantern overhead cones.");
            Assert.That(tideLock.Tint.b, Is.GreaterThan(tideLock.Tint.r), "TideLock shafts should be cool coastal silver-aqua.");
            Assert.That(fallback.BiomeKey, Is.EqualTo("Neutral"));
            Assert.That(fallback.Alpha, Is.GreaterThan(0f).And.LessThanOrEqualTo(SunShaftRig.MaxSafeAlpha));
        }

        // ---- CombatImpactVfx ----------------------------------------------------------------------------------

        [Test]
        public void CombatImpactVfx_ClassifyHitDistinguishesLightHeavyAndFinisher()
        {
            var light = new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0.05f, isFinisher: false);
            var finisher = new HitInfo(20f, AttackKind.Light, 2, Vector3.forward, 0.08f, isFinisher: true);
            var heavy = new HitInfo(25f, AttackKind.Heavy, -1, Vector3.forward, 0.1f, isFinisher: false);
            var dashHeavy = new HitInfo(22f, AttackKind.DashHeavy, -1, Vector3.forward, 0.1f, isFinisher: false);

            Assert.That(CombatImpactVfx.ClassifyHit(light), Is.EqualTo(ImpactKind.LightHit));
            Assert.That(CombatImpactVfx.ClassifyHit(finisher), Is.EqualTo(ImpactKind.Finisher));
            Assert.That(CombatImpactVfx.ClassifyHit(heavy), Is.EqualTo(ImpactKind.HeavyHit));
            Assert.That(CombatImpactVfx.ClassifyHit(dashHeavy), Is.EqualTo(ImpactKind.HeavyHit));
        }

        [Test]
        public void CombatImpactVfx_StyleForScalesSnapAndTintsCorrectly()
        {
            ImpactStyle light = CombatImpactVfx.StyleFor(ImpactKind.LightHit);
            ImpactStyle heavy = CombatImpactVfx.StyleFor(ImpactKind.HeavyHit);
            ImpactStyle finisher = CombatImpactVfx.StyleFor(ImpactKind.Finisher);
            ImpactStyle parry = CombatImpactVfx.StyleFor(ImpactKind.Parry);

            Assert.That(light.FlareDuration, Is.EqualTo(CombatImpactVfx.DefaultFlareDuration).Within(0.0001f));
            Assert.That(heavy.FlareDuration, Is.InRange(0.06f, 0.13f));
            Assert.That(finisher.FlareDuration, Is.InRange(0.06f, 0.13f));
            Assert.That(parry.FlareDuration, Is.InRange(0.06f, 0.13f));

            Assert.That(heavy.FlareScale, Is.GreaterThan(light.FlareScale));
            Assert.That(finisher.FlareScale, Is.GreaterThan(heavy.FlareScale));
            Assert.That(parry.FlareScale, Is.GreaterThan(light.FlareScale));
            Assert.That(parry.SparkCount, Is.GreaterThan(light.SparkCount));

            Assert.That(parry.OuterColor.b, Is.GreaterThan(parry.OuterColor.r), "Parry flare should read cyan-white.");
            Assert.That(heavy.OuterColor.r, Is.GreaterThan(heavy.OuterColor.b), "Heavy flare should read amber-gold.");
            Assert.That(finisher.OuterColor.r, Is.GreaterThan(finisher.OuterColor.b), "Finisher flare should read amber-gold.");
        }

        [Test]
        public void CombatImpactVfx_DashColorsSeparatePlayerOneGoldAndPlayerTwoCyan()
        {
            Color p1 = CombatImpactVfx.DashColorFor(0, Color.gray);
            Color p2 = CombatImpactVfx.DashColorFor(1, Color.gray);

            Assert.That(p1.r, Is.GreaterThan(p1.b), "Player 1 dash echo should be gold.");
            Assert.That(p2.b, Is.GreaterThan(p2.r), "Player 2 dash echo should be cyan-teal.");
            Assert.That(Vector4.Distance(p1, p2), Is.GreaterThan(0.5f), "P1 and P2 dash colors must be clearly distinct.");
        }

        static void AssertValidLayer(in AtmosphereLayerSpec spec, string scene)
        {
            Assert.That(spec.Name, Is.Not.Null.And.Not.Empty, scene);
            Assert.That(spec.MaxParticles, Is.GreaterThan(0), $"{scene}:{spec.Name}");
            Assert.That(spec.RateOverTime, Is.GreaterThan(0f), $"{scene}:{spec.Name}");
            Assert.That(spec.SizeMin, Is.GreaterThan(0f).And.LessThanOrEqualTo(spec.SizeMax), $"{scene}:{spec.Name}");
            Assert.That(spec.LifetimeMin, Is.GreaterThan(0f).And.LessThanOrEqualTo(spec.LifetimeMax), $"{scene}:{spec.Name}");
            Assert.That(spec.VelocityMin.x, Is.LessThanOrEqualTo(spec.VelocityMax.x), $"{scene}:{spec.Name}");
            Assert.That(spec.VelocityMin.y, Is.LessThanOrEqualTo(spec.VelocityMax.y), $"{scene}:{spec.Name}");
            Assert.That(spec.VelocityMin.z, Is.LessThanOrEqualTo(spec.VelocityMax.z), $"{scene}:{spec.Name}");
            Assert.That(spec.AlphaPeak, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), $"{scene}:{spec.Name}");
        }
    }
}
