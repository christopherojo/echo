using Echo.CameraRig;
using Echo.Combat;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Tests.EditMode
{
    public class SoulslikeJuiceTests
    {
        [TearDown]
        public void TearDown()
        {
            CameraShake.ResetState();
        }

        // ---- BossBarState & BossBar ---------------------------------------------------------------------------

        [Test]
        public void BossBarState_FirstSetSnapsBothBarsWithoutFlash()
        {
            var state = new BossBarState();
            state.SetFraction(0.75f);

            Assert.That(state.IsInitialized, Is.True);
            Assert.That(state.CurrentFraction, Is.EqualTo(0.75f).Within(0.0001f));
            Assert.That(state.ChipFraction, Is.EqualTo(0.75f).Within(0.0001f));
            Assert.That(state.HoldTimer, Is.EqualTo(0f));
            Assert.That(state.FlashAlpha, Is.EqualTo(0f));
        }

        [Test]
        public void BossBarState_SmallHitHoldsChipThenDrainsSmoothlyWithoutFlash()
        {
            var state = new BossBarState();
            state.SetFraction(1f);
            state.SetFraction(0.95f); // 5% drop < 8% big-hit threshold

            Assert.That(state.CurrentFraction, Is.EqualTo(0.95f).Within(0.0001f));
            Assert.That(state.ChipFraction, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(state.FlashAlpha, Is.EqualTo(0f), "Small chip hits should not trigger big-hit flash.");

            state.Tick(0.20f);
            Assert.That(state.ChipFraction, Is.EqualTo(1f).Within(0.0001f), "Chip bar must hold during the 0.28s window.");

            // Consume remaining 0.08s hold + 0.10s of drain (0.45 * 0.10 = 0.045)
            state.Tick(0.18f);
            Assert.That(state.ChipFraction, Is.EqualTo(0.955f).Within(0.0005f), "Should drain at 0.45/s after hold expires.");

            state.Tick(1f);
            Assert.That(state.ChipFraction, Is.EqualTo(0.95f).Within(0.0001f), "Chip bar must clamp at current HP.");
        }

        [Test]
        public void BossBarState_BigHitTriggersFlashAndDecays()
        {
            var state = new BossBarState();
            state.SetFraction(1f);
            state.SetFraction(0.80f); // 20% drop >= 8% threshold

            Assert.That(state.FlashAlpha, Is.EqualTo(BossBarState.DefaultFlashPeakAlpha).Within(0.0001f));

            state.Tick(BossBarState.DefaultFlashDuration * 0.5f);
            Assert.That(state.FlashAlpha, Is.EqualTo(BossBarState.DefaultFlashPeakAlpha * 0.5f).Within(0.01f));

            state.Tick(BossBarState.DefaultFlashDuration);
            Assert.That(state.FlashAlpha, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void BossBarState_OverlappingHitsPreserveChipPeakAndRefreshHold()
        {
            var state = new BossBarState();
            state.SetFraction(1f);
            state.SetFraction(0.90f);
            state.Tick(0.20f);
            state.SetFraction(0.75f);

            Assert.That(state.ChipFraction, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(state.HoldTimer, Is.EqualTo(BossBarState.DefaultChipHold).Within(0.0001f));
        }

        [Test]
        public void BossBarState_HealSnapsBothBarsAndClampsRange()
        {
            var state = new BossBarState();
            state.SetFraction(1f);
            state.SetFraction(0.4f);
            state.SetFraction(0.85f);

            Assert.That(state.CurrentFraction, Is.EqualTo(0.85f).Within(0.0001f));
            Assert.That(state.ChipFraction, Is.EqualTo(0.85f).Within(0.0001f));
            Assert.That(state.HoldTimer, Is.EqualTo(0f));

            state.SetFraction(2f);
            Assert.That(state.CurrentFraction, Is.EqualTo(1f));
            state.SetFraction(-1f);
            Assert.That(state.CurrentFraction, Is.EqualTo(0f));
        }

        [Test]
        public void BossBar_AutoBuildsVisualHierarchyAndPreservesApi()
        {
            var root = new GameObject("Test Boss Bar", typeof(RectTransform));
            try
            {
                root.SetActive(false);
                var bar = root.AddComponent<BossBar>();
                bar.Show(1f);
                bar.SetTitle("Ashen Warden");

                Assert.That(bar.IsShown, Is.True);
                Assert.That(bar.Shown, Is.EqualTo(1f).Within(0.0001f));
                Assert.That(bar.ChipShown, Is.EqualTo(1f).Within(0.0001f));
                Assert.That(root.transform.Find("Life Empty"), Is.Not.Null);
                Assert.That(root.transform.Find("Life Lost"), Is.Not.Null);
                Image life = root.transform.Find("Life").GetComponent<Image>();
                Assert.That(life.sprite, Is.SameAs(EchoGlyphs.Load().Stroke), "The same pull of the brush as the players' bars.");
                Assert.That(root.transform.Find("Name In Ink").GetComponent<Text>().text, Is.EqualTo("Ashen Warden"));
                Assert.That(bar.MarkCount, Is.Zero, "A boss that doesn't change has no marks.");
                bar.SetMarks(new[] { 0.66f, 0.33f, 0f });
                Assert.That(bar.MarkCount, Is.EqualTo(2), "One for each time it does.");

                bar.SetFraction(0.6f);
                Assert.That(bar.Shown, Is.EqualTo(0.6f).Within(0.0001f));
                Assert.That(life.fillAmount, Is.EqualTo(0.6f).Within(0.02f));
                Assert.That(bar.ChipShown, Is.EqualTo(1f).Within(0.0001f));

                bar.Hide();
                Assert.That(bar.IsShown, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ---- MeleeMagnetism -----------------------------------------------------------------------------------

        [Test]
        public void MeleeMagnetism_EmptyTargets_ReturnsFalseAndPreservesFacing()
        {
            bool nudged = MeleeMagnetism.TryNudgeFacing(
                new Vector2(0f, 2f), Vector2.zero, Vector2.zero, System.Array.Empty<Vector2>(),
                out Vector2 facing);

            Assert.That(nudged, Is.False);
            Assert.That(Vector2.Distance(facing, Vector2.up), Is.LessThan(0.0001f));
        }

        [Test]
        public void MeleeMagnetism_TargetInCone_SoftlyBendsFacingTowardTarget()
        {
            Vector2 targetDir = Quaternion.Euler(0f, 0f, -20f) * Vector2.up;
            var targets = new[] { targetDir * 2.5f };

            bool nudged = MeleeMagnetism.TryNudgeFacing(
                Vector2.up, Vector2.zero, Vector2.zero, targets,
                range: 3.8f, maxAngleDeg: 38f, out Vector2 facing);

            Assert.That(nudged, Is.True);
            float originalAngle = Vector2.Angle(Vector2.up, targetDir);
            float nudgedAngle = Vector2.Angle(facing, targetDir);
            float bendFromAim = Vector2.Angle(Vector2.up, facing);
            Assert.That(nudgedAngle, Is.LessThan(originalAngle), "Facing should bend closer to the target.");
            Assert.That(bendFromAim, Is.GreaterThan(0f).And.LessThanOrEqualTo(38f));
            Assert.That(bendFromAim, Is.LessThan(originalAngle), "Soft magnetism should bend smoothly rather than hard-locking.");
        }

        [Test]
        public void MeleeMagnetism_OutOfConeOrOutOfRange_Ignored()
        {
            Vector2 outOfCone = (Vector2)(Quaternion.Euler(0f, 0f, 55f) * Vector2.up) * 2f;
            Vector2 outOfRange = Vector2.up * 5f;

            Assert.That(MeleeMagnetism.TryNudgeFacing(
                Vector2.up, Vector2.zero, Vector2.zero, new[] { outOfCone },
                range: 3.8f, maxAngleDeg: 38f, out _), Is.False);

            Assert.That(MeleeMagnetism.TryNudgeFacing(
                Vector2.up, Vector2.zero, Vector2.zero, new[] { outOfRange },
                range: 3.8f, maxAngleDeg: 38f, out _), Is.False);
        }

        [Test]
        public void MeleeMagnetism_PrefersNearestQualifyingTarget()
        {
            Vector2 farAligned = Vector2.up * 3.5f;
            Vector2 nearOffsetDir = ((Vector2)(Quaternion.Euler(0f, 0f, 25f) * Vector2.up)).normalized;
            Vector2 nearTarget = nearOffsetDir * 1.4f;

            bool nudged = MeleeMagnetism.TryNudgeFacing(
                Vector2.up, Vector2.zero, Vector2.zero, new[] { farAligned, nearTarget },
                range: 3.8f, maxAngleDeg: 38f, out Vector2 facing);

            Assert.That(nudged, Is.True);
            Assert.That(Vector2.Angle(facing, nearOffsetDir), Is.LessThan(Vector2.Angle(Vector2.up, nearOffsetDir)));
        }

        [Test]
        public void MeleeMagnetism_NeverSnapsBehindOrOverridesAwayInput()
        {
            var enemyAhead = new[] { Vector2.up * 2f };
            var enemyBehind = new[] { Vector2.down * 2f };

            Assert.That(MeleeMagnetism.TryNudgeFacing(
                Vector2.up, Vector2.zero, Vector2.zero, enemyBehind,
                range: 3.8f, maxAngleDeg: 38f, out _), Is.False, "Neutral input must never snap behind player.");

            Assert.That(MeleeMagnetism.TryNudgeFacing(
                Vector2.up, Vector2.down, Vector2.zero, enemyAhead,
                range: 3.8f, maxAngleDeg: 38f, out Vector2 awayFacing), Is.False, "Intentional away input must win.");
            Assert.That(awayFacing, Is.EqualTo(Vector2.up));
        }

        [Test]
        public void MeleeMagnetism_CollinearAndZeroDistanceHandledSafely()
        {
            Assert.That(MeleeMagnetism.TryNudgeFacing(
                Vector2.up, Vector2.zero, Vector2.zero, new[] { Vector2.zero },
                out _), Is.False);

            Assert.That(MeleeMagnetism.TryNudgeFacing(
                Vector2.up, Vector2.zero, Vector2.zero, new[] { Vector2.up * 2f },
                out Vector2 facing), Is.True);
            Assert.That(Vector2.Distance(facing, Vector2.up), Is.LessThan(0.0001f));
        }

        // ---- CameraShake --------------------------------------------------------------------------------------

        [Test]
        public void CameraShake_AddPreservesMaxAndClampsToUnitRange()
        {
            CameraShake.Add(0.4f);
            CameraShake.Add(0.25f);
            Assert.That(CameraShake.Amount, Is.EqualTo(0.4f).Within(0.0001f));

            CameraShake.Add(2.5f);
            Assert.That(CameraShake.Amount, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void CameraShake_AddImpulseCombinesAndCapsAtSafeMax()
        {
            CameraShake.AddImpulse(Vector3.zero, 0.9f);
            Assert.That(CameraShake.ImpulseAmount, Is.EqualTo(0f));

            CameraShake.AddImpulse(Vector3.right * 3f, 0.6f);
            Assert.That(CameraShake.CurrentImpulseVector.x, Is.EqualTo(0.6f).Within(0.001f));

            CameraShake.AddImpulse(Vector3.right, 0.8f);
            Assert.That(CameraShake.ImpulseAmount, Is.EqualTo(CameraShake.MaxImpulseStrength).Within(0.001f));

            Vector3 decayed = CameraShake.EvaluateImpulseVector(Vector3.right, CameraShake.ImpulseDuration, CameraShake.ImpulseDuration);
            Assert.That(decayed, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void CameraShake_CombineOffsetsCapsMagnitude()
        {
            Vector3 combined = CameraShake.CombineOffsets(Vector3.right * 1f, Vector3.up * 1f, 0.5f);
            Assert.That(combined.magnitude, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void CameraShake_PunchFovClampsAndSpringsBackToZero()
        {
            CameraShake.PunchFov(1.8f);
            Assert.That(CameraShake.CurrentFovOffset, Is.EqualTo(1.8f).Within(0.001f));

            CameraShake.PunchFov(2.0f);
            Assert.That(CameraShake.CurrentFovOffset, Is.EqualTo(CameraShake.MaxFovPunch).Within(0.001f));

            CameraShake.PunchFov(-10f);
            Assert.That(CameraShake.CurrentFovOffset, Is.EqualTo(-CameraShake.MaxFovPunch).Within(0.001f));

            Assert.That(CameraShake.EvaluateFovSpring(2.5f, CameraShake.FovPunchDuration, CameraShake.FovPunchDuration), Is.EqualTo(0f));
            Assert.That(CameraShake.EvaluateFovSpring(2.5f, CameraShake.FovPunchDuration * 0.5f, CameraShake.FovPunchDuration),
                Is.EqualTo(0.625f).Within(0.001f));
        }

        // ---- LowHealthVignette --------------------------------------------------------------------------------

        [Test]
        public void LowHealthVignette_TargetAlphaRespectsThresholdPauseAndMaxCap()
        {
            Assert.That(LowHealthVignette.ComputeTargetAlpha(0.30f, paused: false, time: 1f), Is.EqualTo(0f));
            Assert.That(LowHealthVignette.ComputeTargetAlpha(0.80f, paused: false, time: 1f), Is.EqualTo(0f));
            Assert.That(LowHealthVignette.ComputeTargetAlpha(-1f, paused: false, time: 1f), Is.EqualTo(0f));
            Assert.That(LowHealthVignette.ComputeTargetAlpha(0.10f, paused: true, time: 1f), Is.EqualTo(0f));

            for (float t = 0f; t < 5f; t += 0.1f)
            {
                float mild = LowHealthVignette.ComputeTargetAlpha(0.25f, paused: false, t);
                float critical = LowHealthVignette.ComputeTargetAlpha(0.05f, paused: false, t);
                Assert.That(mild, Is.GreaterThan(0f).And.LessThanOrEqualTo(LowHealthVignette.MaxAlpha));
                Assert.That(critical, Is.GreaterThan(0f).And.LessThanOrEqualTo(LowHealthVignette.MaxAlpha));
            }
        }
    }
}
