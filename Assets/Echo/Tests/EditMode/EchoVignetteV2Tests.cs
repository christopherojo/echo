using Echo.World;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>EditMode coverage for the pure-C# EchoVignette v2 state machine across all 4 story vignette kinds.</summary>
    public class EchoVignetteV2Tests
    {
        static readonly EchoVignette.VignetteKind[] AllKinds =
        {
            EchoVignette.VignetteKind.ShatteredCrown,
            EchoVignette.VignetteKind.SplitCrest,
            EchoVignette.VignetteKind.EmptyTable,
            EchoVignette.VignetteKind.CrownShard,
        };

        [TestCaseSource(nameof(AllKinds))]
        public void AllKinds_Transition_Dormant_ToPlaying_ToSettled_AcrossTenSeconds(EchoVignette.VignetteKind kind)
        {
            var state = new EchoVignetteState(kind);

            Assert.That(state.Kind, Is.EqualTo(kind));
            Assert.That(state.Phase, Is.EqualTo(EchoVignettePhase.Dormant));
            Assert.That(state.Duration, Is.EqualTo(10f).Within(1e-4f));
            Assert.That(state.HasActivated, Is.False);
            Assert.That(state.HasSettled, Is.False);
            Assert.That(state.Progress, Is.EqualTo(0f));
            Assert.That(state.PersistentChangeAlpha, Is.EqualTo(0f));

            // Distant ticks remain Dormant with ambient shimmer.
            Assert.That(state.Tick(playerNearby: false, deltaTime: 1.5f), Is.False);
            Assert.That(state.Phase, Is.EqualTo(EchoVignettePhase.Dormant));
            Assert.That(state.DisplayIntensity, Is.EqualTo(EchoVignetteState.DefaultAmbientIntensity).Within(1e-4f));

            // Player enters TriggerRadius: fires one-shot activation and begins 10 s replay.
            Assert.That(state.Tick(playerNearby: true, deltaTime: 0.5f), Is.True);
            Assert.That(state.Phase, Is.EqualTo(EchoVignettePhase.Playing));
            Assert.That(state.HasActivated, Is.True);
            Assert.That(state.Progress, Is.EqualTo(0.05f).Within(1e-4f));

            // Stepping back away does NOT stop or repeat the active replay.
            for (int i = 0; i < 45; i++)
            {
                Assert.That(state.Tick(playerNearby: false, deltaTime: 0.1f), Is.False);
            }

            Assert.That(state.Phase, Is.EqualTo(EchoVignettePhase.Playing));
            Assert.That(state.Progress, Is.EqualTo(0.50f).Within(1e-3f));
            Assert.That(state.SilhouetteAlpha, Is.GreaterThan(0.9f), "Silhouettes should be clearly luminous mid-replay.");

            // Finish the remaining 5.0 seconds to enter Settled.
            for (int i = 0; i < 50; i++)
            {
                Assert.That(state.Tick(playerNearby: false, deltaTime: 0.1f), Is.False);
            }

            Assert.That(state.Phase, Is.EqualTo(EchoVignettePhase.Settled));
            Assert.That(state.HasSettled, Is.True);
            Assert.That(state.Progress, Is.EqualTo(1f).Within(1e-4f));

            // Persistent world change fades smoothly from 0 -> 1 and stays lit permanently.
            state.Tick(playerNearby: false, deltaTime: 1.0f);
            float midPersist = state.PersistentChangeAlpha;
            Assert.That(midPersist, Is.GreaterThan(0f).And.LessThan(1f));

            state.Tick(playerNearby: false, deltaTime: 2.0f);
            Assert.That(state.PersistentChangeAlpha, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(state.SilhouetteAlpha, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(state.DisplayIntensity, Is.GreaterThan(EchoVignetteState.DefaultAmbientIntensity));
        }

        [TestCaseSource(nameof(AllKinds))]
        public void AllKinds_DoNotRepeat_AndPersistentChangeNeverFades(EchoVignette.VignetteKind kind)
        {
            var state = new EchoVignetteState(kind);
            Assert.That(state.Tick(playerNearby: true, deltaTime: 10f), Is.True);
            Assert.That(state.Phase, Is.EqualTo(EchoVignettePhase.Settled));

            // Complete settle fade-in.
            state.Tick(playerNearby: true, deltaTime: 5f);
            Assert.That(state.PersistentChangeAlpha, Is.EqualTo(1f));

            // Repeated player re-entries or long absences never restart or darken the world change.
            for (int i = 0; i < 20; i++)
            {
                Assert.That(state.Tick(playerNearby: i % 2 == 0, deltaTime: 1.5f), Is.False);
                Assert.That(state.Phase, Is.EqualTo(EchoVignettePhase.Settled));
                Assert.That(state.HasActivated, Is.True);
                Assert.That(state.Progress, Is.EqualTo(1f));
                Assert.That(state.PersistentChangeAlpha, Is.EqualTo(1f));
            }
        }

        [TestCaseSource(nameof(AllKinds))]
        public void AllKinds_ZeroNegativeAndNonFiniteDeltas_AreSafe(EchoVignette.VignetteKind kind)
        {
            var state = new EchoVignetteState(kind);

            Assert.That(state.Tick(playerNearby: false, deltaTime: 0f), Is.False);
            Assert.That(state.Tick(playerNearby: false, deltaTime: -3f), Is.False);
            Assert.That(state.Tick(playerNearby: false, deltaTime: float.NaN), Is.False);
            Assert.That(state.Tick(playerNearby: false, deltaTime: float.PositiveInfinity), Is.False);
            Assert.That(state.Phase, Is.EqualTo(EchoVignettePhase.Dormant));
            Assert.That(state.Elapsed, Is.EqualTo(0f));

            // Activate cleanly with zero delta: enters Playing at 0 s without NaN.
            Assert.That(state.Tick(playerNearby: true, deltaTime: 0f), Is.True);
            Assert.That(state.Phase, Is.EqualTo(EchoVignettePhase.Playing));
            Assert.That(state.Elapsed, Is.EqualTo(0f));
            Assert.That(state.Progress, Is.EqualTo(0f));

            state.Tick(playerNearby: true, deltaTime: 2.5f);
            float savedElapsed = state.Elapsed;
            float savedProgress = state.Progress;

            state.Tick(playerNearby: true, deltaTime: 0f);
            state.Tick(playerNearby: true, deltaTime: -5f);
            state.Tick(playerNearby: true, deltaTime: float.NaN);
            state.Tick(playerNearby: true, deltaTime: float.NegativeInfinity);

            Assert.That(state.Elapsed, Is.EqualTo(savedElapsed));
            Assert.That(state.Progress, Is.EqualTo(savedProgress));
            Assert.That(float.IsNaN(state.SilhouetteAlpha), Is.False);
            Assert.That(float.IsNaN(state.PersistentChangeAlpha), Is.False);
            Assert.That(float.IsNaN(state.DisplayIntensity), Is.False);
        }

        [Test]
        public void SingleLargeDelta_ActivatesOnce_AndOverflowsIntoPersistentAlpha()
        {
            var state = new EchoVignetteState(EchoVignette.VignetteKind.ShatteredCrown, duration: 10f, settleDuration: 2f);
            Assert.That(state.Tick(playerNearby: true, deltaTime: 11f), Is.True);
            Assert.That(state.Phase, Is.EqualTo(EchoVignettePhase.Settled));
            Assert.That(state.Progress, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(state.PersistentChangeAlpha, Is.EqualTo(0.5f).Within(1e-4f));
        }

        [Test]
        public void RadiusCheck_IsHorizontalXZ_AndRejectsInvalidRadii()
        {
            Assert.That(EchoVignetteState.IsWithinRadius(0f, 0f, 3f, 4f, 5f), Is.True);
            Assert.That(EchoVignetteState.IsWithinRadius(0f, 0f, 3.1f, 4f, 5f), Is.False);
            Assert.That(EchoVignetteState.IsWithinRadius(10f, 10f, 10f, 10f, -1f), Is.False);
            Assert.That(EchoVignetteState.IsWithinRadius(10f, 10f, 10f, 10f, float.NaN), Is.False);
        }
    }
}
