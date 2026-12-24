using System;

namespace Echo.World
{
    /// <summary>Lifecycle phase for a walk-through wordless echo story vignette.</summary>
    public enum EchoVignettePhase
    {
        /// <summary>Waiting in a subtle ambient shimmer before any living player enters trigger range.</summary>
        Dormant,

        /// <summary>Actively replaying the choreographed wordless silhouette scene while players may walk freely.</summary>
        Playing,

        /// <summary>Replay finished; silhouettes have yielded to a persistent illuminated world change.</summary>
        Settled,
    }

    /// <summary>
    /// Pure-C# state machine for walk-through Echo Story Vignettes (D63 + D64).
    /// Handles one-shot activation for solo or co-op players, a smooth 0..1 replay timeline (default 10 s),
    /// silhouette visibility envelopes, and a permanent settled world change that stays lit forever.
    /// </summary>
    public sealed class EchoVignetteState
    {
        public const float DefaultReplayDuration = 10f;
        public const float DefaultSettleDuration = 2.0f;
        public const float DefaultAmbientIntensity = 0.22f;
        public const float SettledRestingIntensity = 0.78f;

        const float DormantSilhouetteAlpha = 0.26f;

        public EchoVignetteState(
            EchoVignette.VignetteKind kind,
            float duration = DefaultReplayDuration,
            float settleDuration = DefaultSettleDuration)
        {
            Kind = kind;
            Duration = SanitizeDuration(duration, DefaultReplayDuration);
            SettleDuration = SanitizeDuration(settleDuration, DefaultSettleDuration);
            Phase = EchoVignettePhase.Dormant;
            DisplayIntensity = DefaultAmbientIntensity;
            SilhouetteAlpha = DormantSilhouetteAlpha;
        }

        public EchoVignette.VignetteKind Kind { get; }
        public EchoVignettePhase Phase { get; private set; }
        public float Duration { get; }
        public float SettleDuration { get; }
        public float Elapsed { get; private set; }
        public float Progress { get; private set; }
        public float PersistentChangeAlpha { get; private set; }
        public float SilhouetteAlpha { get; private set; }
        public float DisplayIntensity { get; private set; }
        public bool IsPlayerNearby { get; private set; }
        public bool HasActivated => Phase != EchoVignettePhase.Dormant;
        public bool HasSettled => Phase == EchoVignettePhase.Settled;

        /// <summary>
        /// Advances the vignette state machine. Returns <c>true</c> only on the single tick that transitions
        /// from <see cref="EchoVignettePhase.Dormant"/> to <see cref="EchoVignettePhase.Playing"/> (or directly
        /// to <see cref="EchoVignettePhase.Settled"/> if a single large delta spans the full duration).
        /// </summary>
        public bool Tick(bool playerNearby, float deltaTime)
        {
            IsPlayerNearby = playerNearby;
            float dt = SanitizeDeltaTime(deltaTime);
            bool activated = false;

            if (Phase == EchoVignettePhase.Dormant)
            {
                if (playerNearby)
                {
                    Phase = EchoVignettePhase.Playing;
                    activated = true;
                }
                else
                {
                    Progress = 0f;
                    PersistentChangeAlpha = 0f;
                    SilhouetteAlpha = DormantSilhouetteAlpha;
                    DisplayIntensity = DefaultAmbientIntensity;
                    return false;
                }
            }

            if (Phase == EchoVignettePhase.Playing)
            {
                Elapsed += dt;
                if (Elapsed >= Duration)
                {
                    float overflow = Elapsed - Duration;
                    Elapsed = Duration;
                    Progress = 1f;
                    Phase = EchoVignettePhase.Settled;
                    AdvancePersistentAlpha(overflow);
                }
                else
                {
                    Progress = Clamp01(Elapsed / Duration);
                }
            }
            else if (Phase == EchoVignettePhase.Settled)
            {
                AdvancePersistentAlpha(dt);
            }

            UpdateVisualEnvelopes();
            return activated;
        }

        /// <summary>Horizontal (XZ) trigger check shared cleanly across solo and co-op players.</summary>
        public static bool IsWithinRadius(float originX, float originZ, float targetX, float targetZ, float radius)
        {
            if (radius < 0f || !IsFinite(radius))
            {
                return false;
            }

            float dx = targetX - originX;
            float dz = targetZ - originZ;
            return dx * dx + dz * dz <= radius * radius;
        }

        public static float Clamp01(float value)
        {
            if (!IsFinite(value) || value <= 0f)
            {
                return 0f;
            }

            return value >= 1f ? 1f : value;
        }

        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

        public static float SmoothStep(float edge0, float edge1, float value)
        {
            if (Math.Abs(edge1 - edge0) < 1e-6f)
            {
                return value >= edge1 ? 1f : 0f;
            }

            float t = Clamp01((value - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Smooth 0..1 sub-window easing inside a normalized replay timeline.</summary>
        public static float Window(float progress, float start, float end) => SmoothStep(start, end, progress);

        void AdvancePersistentAlpha(float dt)
        {
            if (dt <= 0f || PersistentChangeAlpha >= 1f)
            {
                return;
            }

            PersistentChangeAlpha = Clamp01(PersistentChangeAlpha + dt / SettleDuration);
        }

        void UpdateVisualEnvelopes()
        {
            if (Phase == EchoVignettePhase.Playing)
            {
                float fadeIn = SmoothStep(0f, 0.1f, Progress);
                float fadeOut = 1f - SmoothStep(0.84f, 1.0f, Progress);
                float activePresence = Lerp(DormantSilhouetteAlpha, 1f, fadeIn);
                SilhouetteAlpha = Lerp(0.18f, activePresence, fadeOut);

                float climaxGlow = SmoothStep(0.05f, 0.52f, Progress);
                DisplayIntensity = Lerp(0.45f, 1f, climaxGlow);
                return;
            }

            // Settled: silhouettes fade cleanly out while the persistent world change stays lit permanently.
            SilhouetteAlpha = Lerp(0.18f, 0f, PersistentChangeAlpha);
            DisplayIntensity = Lerp(1f, SettledRestingIntensity, PersistentChangeAlpha);
        }

        static float SanitizeDeltaTime(float deltaTime) => IsFinite(deltaTime) && deltaTime > 0f ? deltaTime : 0f;

        static float SanitizeDuration(float value, float fallback)
        {
            if (!IsFinite(value) || value <= 0f)
            {
                return fallback;
            }

            return value < 0.1f ? 0.1f : value;
        }

        static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
