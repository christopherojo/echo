using Echo.Vfx;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// EditMode coverage for Wave 6 Track 2 combat & shrine polish:
    /// guard-break radial shockwave VFX lifecycle, checkpoint refuge / flask-refill shrine aura lifecycle,
    /// and EchoVignette _lightReach -> SmallLight.Reach wiring.
    /// </summary>
    public class CombatJuiceAndShrineVfxTests
    {
        // ---- Guard-Break Shockwave VFX ------------------------------------------------------------------------

        [Test]
        public void GuardBreak_StyleAndRingSample_ExpandMonotonicallyAndFadeCleanly()
        {
            ImpactStyle heavy = CombatImpactVfx.StyleFor(ImpactKind.HeavyHit);
            ImpactStyle guardBreak = CombatImpactVfx.StyleFor(ImpactKind.GuardBreak);

            Assert.That(guardBreak.FlareScale, Is.GreaterThan(heavy.FlareScale), "Guard-break flash should feel stronger than a normal heavy hit.");
            Assert.That(guardBreak.SparkCount, Is.GreaterThan(heavy.SparkCount));
            Assert.That(guardBreak.OuterColor.r, Is.GreaterThan(guardBreak.OuterColor.b), "Guard-break outer ring tint should be warm gold.");

            GuardBreakRingSample start = CombatImpactVfx.SampleGuardBreakRing(0f);
            GuardBreakRingSample mid = CombatImpactVfx.SampleGuardBreakRing(0.45f);
            GuardBreakRingSample end = CombatImpactVfx.SampleGuardBreakRing(1f);

            Assert.That(start.Radius, Is.EqualTo(CombatImpactVfx.GuardBreakStartRadius).Within(1e-4f));
            Assert.That(mid.Radius, Is.GreaterThan(start.Radius).And.LessThan(end.Radius));
            Assert.That(end.Radius, Is.EqualTo(CombatImpactVfx.GuardBreakEndRadius).Within(1e-4f));

            Assert.That(start.Width, Is.GreaterThan(mid.Width));
            Assert.That(mid.Width, Is.GreaterThan(end.Width));
            Assert.That(start.Alpha, Is.GreaterThan(mid.Alpha));
            Assert.That(end.Alpha, Is.EqualTo(0f).Within(1e-4f));

            // NaN and out-of-range progress inputs clamp safely.
            GuardBreakRingSample nanSample = CombatImpactVfx.SampleGuardBreakRing(float.NaN);
            Assert.That(nanSample.Radius, Is.EqualTo(CombatImpactVfx.GuardBreakStartRadius).Within(1e-4f));
        }

        [Test]
        public void GuardBreak_SpawnStepAndTeardown_HasZeroNullRefsAndCleanLifecycle()
        {
            var host = new GameObject("CombatImpactGuardBreakTestHost");
            try
            {
                CombatImpactVfx vfx = CombatImpactVfx.Attach(host);
                Assert.That(vfx, Is.Not.Null);
                Assert.That(vfx.ActiveGuardBreakCount, Is.EqualTo(0));

                // Trigger a burst and verify active pool slot.
                vfx.TriggerGuardBreak(new Vector3(2f, 1f, 5f), Vector3.forward, playAudio: false);
                Assert.That(vfx.GuardBreakTriggerCount, Is.EqualTo(1));
                Assert.That(vfx.ActiveGuardBreakCount, Is.EqualTo(1));

                // Step partway through: shockwave remains active.
                vfx.Step(CombatImpactVfx.GuardBreakShockwaveDuration * 0.5f);
                Assert.That(vfx.ActiveGuardBreakCount, Is.EqualTo(1));

                // Verify NaN / zero / negative step safety.
                vfx.Step(0f);
                vfx.Step(-0.1f);
                vfx.Step(float.NaN);
                Assert.That(vfx.ActiveGuardBreakCount, Is.EqualTo(1));

                // Step past duration: ring expires cleanly back to pool.
                vfx.Step(CombatImpactVfx.GuardBreakShockwaveDuration);
                Assert.That(vfx.ActiveGuardBreakCount, Is.EqualTo(0));

                // Pool wraparound (>4 concurrent bursts) never throws or leaks.
                for (int i = 0; i < 6; i++)
                {
                    vfx.TriggerGuardBreak(new Vector3(i, 1f, 0f), Vector3.right, playAudio: false);
                }

                Assert.That(vfx.GuardBreakTriggerCount, Is.EqualTo(7));
                Assert.That(vfx.ActiveGuardBreakCount, Is.GreaterThan(0).And.LessThanOrEqualTo(4));
                vfx.Step(CombatImpactVfx.GuardBreakShockwaveDuration + 0.1f);
                Assert.That(vfx.ActiveGuardBreakCount, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        // ---- Checkpoint Refuge & Flask Refill Shrine Aura -----------------------------------------------------

        [Test]
        public void CheckpointRefugeVfx_HaloSample_ExpandsSmoothlyAndDistinguishesFlaskRefill()
        {
            CheckpointHaloSample start = CheckpointRefugeVfx.SampleHaloRing(0f, flaskRefilled: false);
            CheckpointHaloSample peak = CheckpointRefugeVfx.SampleHaloRing(0.18f, flaskRefilled: false);
            CheckpointHaloSample late = CheckpointRefugeVfx.SampleHaloRing(0.75f, flaskRefilled: false);
            CheckpointHaloSample end = CheckpointRefugeVfx.SampleHaloRing(1f, flaskRefilled: false);

            Assert.That(start.Radius, Is.EqualTo(CheckpointRefugeVfx.RefugeStartRadius).Within(1e-4f));
            Assert.That(peak.Radius, Is.GreaterThan(start.Radius));
            Assert.That(late.Radius, Is.GreaterThan(peak.Radius));
            Assert.That(end.Radius, Is.EqualTo(CheckpointRefugeVfx.RefugeEndRadius).Within(1e-4f));

            Assert.That(start.Alpha, Is.EqualTo(0f).Within(1e-4f), "Shrine halo should fade in softly.");
            Assert.That(peak.Alpha, Is.GreaterThan(0.5f));
            Assert.That(late.Alpha, Is.LessThan(peak.Alpha));
            Assert.That(end.Alpha, Is.EqualTo(0f).Within(1e-4f));

            CheckpointHaloSample refillPeak = CheckpointRefugeVfx.SampleHaloRing(0.18f, flaskRefilled: true);
            Assert.That(refillPeak.Tint.g, Is.GreaterThanOrEqualTo(peak.Tint.g), "Flask refill shimmer should carry warm jade-gold luminance.");
        }

        [Test]
        public void CheckpointRefugeVfx_RefugeAndFlaskRefillTriggers_RunLifecycleWithoutNullRefs()
        {
            var host = new GameObject("CheckpointRefugeTestHost");
            try
            {
                CheckpointRefugeVfx vfx = CheckpointRefugeVfx.Attach(host);
                Assert.That(vfx, Is.Not.Null);
                Assert.That(vfx.ActiveHaloCount, Is.EqualTo(0));

                // Checkpoint refuge activation aura.
                var shrinePos = new Vector3(12f, 0f, 84f);
                vfx.TriggerRefuge(shrinePos, flaskRefilled: false);
                Assert.That(vfx.RefugeTriggerCount, Is.EqualTo(1));
                Assert.That(vfx.ActiveHaloCount, Is.EqualTo(1));
                Assert.That(vfx.LastTriggerPosition, Is.EqualTo(shrinePos));

                // Player Echo Flask refill aura at checkpoint.
                var playerPos = new Vector3(13f, 0f, 85f);
                vfx.TriggerFlaskRefill(playerPos);
                Assert.That(vfx.FlaskRefillTriggerCount, Is.EqualTo(1));
                Assert.That(vfx.ActiveHaloCount, Is.EqualTo(2));
                Assert.That(vfx.LastTriggerPosition, Is.EqualTo(playerPos));

                // After flask halo duration passes, flask ring completes while refuge halo continues.
                vfx.Step(CheckpointRefugeVfx.FlaskHaloDuration + 0.05f);
                Assert.That(vfx.ActiveHaloCount, Is.EqualTo(1));

                // After full refuge duration passes, all halos deactivate cleanly.
                vfx.Step(CheckpointRefugeVfx.RefugeHaloDuration);
                Assert.That(vfx.ActiveHaloCount, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        // ---- EchoVignette _lightReach wiring ------------------------------------------------------------------

        [Test]
        public void SmallLight_SetReach_AppliesPositiveRadiusAndIgnoresInvalidValues()
        {
            var go = new GameObject("SmallLightTestHost");
            try
            {
                SmallLight light = go.AddComponent<SmallLight>();
                light.SetReach(8.5f);
                Assert.That(light.Reach, Is.EqualTo(8.5f).Within(1e-4f));

                light.SetReach(-4f);
                Assert.That(light.Reach, Is.EqualTo(0f).Within(1e-4f));

                light.SetReach(6f);
                light.SetReach(float.NaN);
                light.SetReach(float.PositiveInfinity);
                Assert.That(light.Reach, Is.EqualTo(6f).Within(1e-4f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void EchoVignette_LightReach_ConfiguresChildSmallLightOnEnsureLight()
        {
            var go = new GameObject("EchoVignetteLightReachTestHost");
            try
            {
                EchoVignette vignette = go.AddComponent<EchoVignette>();
                SmallLight childLight = vignette.EnsureLight();

                Assert.That(childLight, Is.Not.Null, "EchoVignette.EnsureLight should create or bind its child SmallLight.");
                Assert.That(childLight.Reach, Is.EqualTo(vignette.LightReach).Within(1e-4f),
                    "EchoVignette._lightReach must drive its SmallLight.Reach (resolving CS0414).");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
