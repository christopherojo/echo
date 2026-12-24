using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>The four expanded world-space interactive mechanics trials in Awakening.</summary>
    public enum TrialKind
    {
        AerialChimes = 0,
        ChargedGuardBreak = 1,
        PlantedEchoHarmony = 2,
        EchoFlaskShrine = 3,
    }

    public enum AerialHitKind
    {
        Ignored,
        GroundedBounce,
        CrystalShattered,
        TrialCompleted,
    }

    public readonly struct AerialHitOutcome
    {
        public readonly AerialHitKind Kind;
        public readonly int RemainingCrystals;
        public readonly int ExpAwarded;

        public AerialHitOutcome(AerialHitKind kind, int remainingCrystals, int expAwarded)
        {
            Kind = kind;
            RemainingCrystals = remainingCrystals;
            ExpAwarded = expAwarded;
        }
    }

    public enum WardHitKind
    {
        AlreadyBroken,
        LightDeflected,
        Cracked,
        Shattered,
    }

    public readonly struct WardHitOutcome
    {
        public readonly WardHitKind Kind;
        public readonly int HeavyHitsLanded;
        public readonly int HeavyHitsRequired;
        public readonly int ExpAwarded;

        public WardHitOutcome(WardHitKind kind, int heavyHitsLanded, int heavyHitsRequired, int expAwarded)
        {
            Kind = kind;
            HeavyHitsLanded = heavyHitsLanded;
            HeavyHitsRequired = heavyHitsRequired;
            ExpAwarded = expAwarded;
        }
    }

    public enum EchoSealKind
    {
        AlreadyCompleted,
        SealLit,
        NeedEchoOrPartner,
        HarmonyCompleted,
    }

    public readonly struct EchoSealOutcome
    {
        public readonly EchoSealKind Kind;
        public readonly int ExpAwarded;
        public readonly bool GrantBonusFlask;

        public EchoSealOutcome(EchoSealKind kind, int expAwarded, bool grantBonusFlask)
        {
            Kind = kind;
            ExpAwarded = expAwarded;
            GrantBonusFlask = grantBonusFlask;
        }
    }

    public enum ShrineVisitKind
    {
        AlreadyCompleted,
        Completed,
    }

    public readonly struct ShrineVisitOutcome
    {
        public readonly ShrineVisitKind Kind;
        public readonly int ExpAwarded;

        public ShrineVisitOutcome(ShrineVisitKind kind, int expAwarded)
        {
            Kind = kind;
            ExpAwarded = expAwarded;
        }
    }

    /// <summary>
    /// Pure-C# progression, proximity hint gating, reward deduplication, and completion tracking for Awakening's
    /// four expanded interactive mechanics trials (Jump + Aerial Slash, Charged Heavy / Guard Break, Planted Echo
    /// Mastery, and Echo Flask Healing Shrine). Zero MonoBehaviour coupling for deterministic EditMode testing.
    /// </summary>
    public sealed class ExpandedMechanicsTrialsState
    {
        public const int TrialCount = 4;
        public const int AerialCrystalCount = 2;
        public const int HeavyHitsToBreakWard = 3;

        public const int AerialExpReward = 15;
        public const int GuardBreakExpReward = 25;
        public const int EchoHarmonyExpReward = 30;
        public const int FlaskShrineExpReward = 15;
        public const int MaxTotalExpReward = AerialExpReward + GuardBreakExpReward + EchoHarmonyExpReward + FlaskShrineExpReward;

        public const float EchoHarmonyWindow = 1.15f;
        public const float CelebrationDuration = 3.2f;

        // Safe, verified open walkable world coordinates along Awakening's natural progression path:
        // Fractured Bridge exit -> Forgotten Village plaza -> Orchard entrance -> Mill Court approach.
        public static readonly Vector3 AerialPlazaCenter = new Vector3(13.0f, 0.0f, 124.2f);
        public static readonly Vector3 AerialCrystalLeft = new Vector3(11.75f, 2.12f, 124.2f);
        public static readonly Vector3 AerialCrystalRight = new Vector3(14.25f, 2.12f, 124.2f);
        public const float AerialCrystalColliderRadius = 0.36f;

        public static readonly Vector3 GuardBreakWardPosition = new Vector3(10.8f, 0.0f, 155.5f);
        public const float GuardBreakWardYaw = 148f;

        public static readonly Vector3 EchoSealAPosition = new Vector3(11.8f, 0.0f, 184.5f);
        public static readonly Vector3 EchoSealBPosition = new Vector3(14.2f, 0.0f, 190.55f);
        public static readonly Vector3 EchoSpringPosition = new Vector3(11.6f, 0.0f, 187.5f);
        public const float EchoSpringRadius = 1.9f;

        public static readonly Vector3 FlaskShrinePosition = new Vector3(14.3f, 0.0f, 195.8f);
        public const float FlaskShrineCollectRadius = 2.0f;

        public const float AerialHintRadius = 6.0f;
        public const float GuardBreakHintRadius = 5.5f;
        public const float EchoHarmonyHintRadius = 6.8f;
        public const float FlaskShrineHintRadius = 4.4f;

        readonly bool[] _completed = new bool[TrialCount];
        readonly HashSet<TrialKind> _claimedRewards = new HashSet<TrialKind>();
        readonly bool[] _crystalsShattered = new bool[AerialCrystalCount];
        readonly float[] _sealTimers = new float[2];
        readonly bool[] _sealWasEcho = new bool[2];
        readonly int[] _sealAttacker = { -1, -1 };

        int _heavyHitsOnWard;
        int _wardLightBounces;
        int _aerialGroundedBounces;
        string _celebrationText = string.Empty;
        float _celebrationTimer;

        public int CompletedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _completed.Length; i++)
                {
                    if (_completed[i])
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool AllCompleted => CompletedCount == TrialCount;
        public int TotalExpAwarded { get; private set; }
        public int CrystalsShatteredCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _crystalsShattered.Length; i++)
                {
                    if (_crystalsShattered[i])
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int WardHeavyHits => _heavyHitsOnWard;
        public int WardLightBounces => _wardLightBounces;
        public int AerialGroundedBounces => _aerialGroundedBounces;
        public bool IsCelebrationActive => _celebrationTimer > 0f && !string.IsNullOrEmpty(_celebrationText);
        public string ActiveCelebration => IsCelebrationActive ? _celebrationText : string.Empty;

        public bool IsCompleted(TrialKind kind) => _completed[(int)kind];
        public bool IsCrystalShattered(int index) => index >= 0 && index < _crystalsShattered.Length && _crystalsShattered[index];

        /// <summary>Normalized 0..1 resonance of Harmonic Practice Seal <paramref name="sealIndex"/> (1 once completed).</summary>
        public float SealResonance(int sealIndex)
        {
            if (sealIndex < 0 || sealIndex >= _sealTimers.Length)
            {
                return 0f;
            }

            if (IsCompleted(TrialKind.PlantedEchoHarmony))
            {
                return 1f;
            }

            return EchoHarmonyWindow > 0f ? Mathf.Clamp01(_sealTimers[sealIndex] / EchoHarmonyWindow) : 0f;
        }

        /// <summary>Horizontal spacing between Harmonic Seal A and Harmonic Seal B (metres).</summary>
        public static float EchoSealSpacing =>
            Vector2.Distance(
                new Vector2(EchoSealAPosition.x, EchoSealAPosition.z),
                new Vector2(EchoSealBPosition.x, EchoSealBPosition.z));

        /// <summary>Midpoint between the two Harmonic Practice Seals.</summary>
        public static Vector3 EchoCourtMidpoint => (EchoSealAPosition + EchoSealBPosition) * 0.5f;

        /// <summary>Advances harmonic seal decay and celebratory caption timers.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime))
            {
                return;
            }

            if (!IsCompleted(TrialKind.PlantedEchoHarmony))
            {
                for (int i = 0; i < _sealTimers.Length; i++)
                {
                    if (_sealTimers[i] > 0f)
                    {
                        _sealTimers[i] = Mathf.Max(0f, _sealTimers[i] - deltaTime);
                        if (_sealTimers[i] <= 0f)
                        {
                            _sealWasEcho[i] = false;
                            _sealAttacker[i] = -1;
                        }
                    }
                }
            }

            if (_celebrationTimer > 0f)
            {
                _celebrationTimer = Mathf.Max(0f, _celebrationTimer - deltaTime);
                if (_celebrationTimer <= 0f)
                {
                    _celebrationText = string.Empty;
                }
            }
        }

        // ---- Trial 1: Jump & Aerial Slash -------------------------------------------------------------------------

        public AerialHitOutcome RegisterCrystalHit(int crystalIndex, bool isAerialAttack)
        {
            if (crystalIndex < 0 || crystalIndex >= _crystalsShattered.Length || _crystalsShattered[crystalIndex])
            {
                return new AerialHitOutcome(AerialHitKind.Ignored, AerialCrystalCount - CrystalsShatteredCount, 0);
            }

            if (!isAerialAttack)
            {
                _aerialGroundedBounces++;
                return new AerialHitOutcome(AerialHitKind.GroundedBounce, AerialCrystalCount - CrystalsShatteredCount, 0);
            }

            _crystalsShattered[crystalIndex] = true;
            int remaining = AerialCrystalCount - CrystalsShatteredCount;
            if (remaining <= 0)
            {
                int exp = CompleteAndClaimExp(TrialKind.AerialChimes, AerialExpReward,
                    $"Aerial Slash mastered — both Resonance Chimes shattered (+{AerialExpReward} EXP)");
                return new AerialHitOutcome(AerialHitKind.TrialCompleted, 0, exp);
            }

            return new AerialHitOutcome(AerialHitKind.CrystalShattered, remaining, 0);
        }

        // ---- Trial 2: Charged Heavy & Guard Break -----------------------------------------------------------------

        public WardHitOutcome RegisterWardHit(bool isHeavy, int chargeLevel)
        {
            if (IsCompleted(TrialKind.ChargedGuardBreak))
            {
                return new WardHitOutcome(WardHitKind.AlreadyBroken, HeavyHitsToBreakWard, HeavyHitsToBreakWard, 0);
            }

            if (!isHeavy)
            {
                _wardLightBounces++;
                return new WardHitOutcome(WardHitKind.LightDeflected, _heavyHitsOnWard, HeavyHitsToBreakWard, 0);
            }

            // Any charged heavy (Lv1+ hold) shatters the Practice Ward in one dramatic blow; uncharged heavies take 3.
            if (chargeLevel >= 1)
            {
                _heavyHitsOnWard = HeavyHitsToBreakWard;
            }
            else
            {
                _heavyHitsOnWard = Math.Min(HeavyHitsToBreakWard, _heavyHitsOnWard + 1);
            }

            if (_heavyHitsOnWard >= HeavyHitsToBreakWard)
            {
                int exp = CompleteAndClaimExp(TrialKind.ChargedGuardBreak, GuardBreakExpReward,
                    $"Guard Broken — Charged Heavy shatters armored shields (+{GuardBreakExpReward} EXP)");
                return new WardHitOutcome(WardHitKind.Shattered, _heavyHitsOnWard, HeavyHitsToBreakWard, exp);
            }

            return new WardHitOutcome(WardHitKind.Cracked, _heavyHitsOnWard, HeavyHitsToBreakWard, 0);
        }

        // ---- Trial 3: Planted Echo Mastery ------------------------------------------------------------------------

        public EchoSealOutcome RegisterSealHit(int sealIndex, bool isEcho, int attackerIndex)
        {
            if (sealIndex < 0 || sealIndex >= _sealTimers.Length || IsCompleted(TrialKind.PlantedEchoHarmony))
            {
                return new EchoSealOutcome(EchoSealKind.AlreadyCompleted, 0, false);
            }

            _sealTimers[sealIndex] = EchoHarmonyWindow;
            _sealWasEcho[sealIndex] = isEcho;
            _sealAttacker[sealIndex] = attackerIndex;

            int other = 1 - sealIndex;
            if (_sealTimers[other] > 0f)
            {
                bool hasEcho = isEcho || _sealWasEcho[other];
                bool distinctCoopPlayers = attackerIndex >= 0 && _sealAttacker[other] >= 0 && attackerIndex != _sealAttacker[other];
                if (hasEcho || distinctCoopPlayers)
                {
                    int exp = CompleteAndClaimExp(TrialKind.PlantedEchoHarmony, EchoHarmonyExpReward,
                        $"Echo Harmony — twin seals struck in unison (+{EchoHarmonyExpReward} EXP, +1 Flask)");
                    return new EchoSealOutcome(EchoSealKind.HarmonyCompleted, exp, true);
                }

                // Solo player tried striking both manually without planting an Echo: clear the first seal and nudge.
                _sealTimers[other] = 0f;
                _sealWasEcho[other] = false;
                _sealAttacker[other] = -1;
                return new EchoSealOutcome(EchoSealKind.NeedEchoOrPartner, 0, false);
            }

            return new EchoSealOutcome(EchoSealKind.SealLit, 0, false);
        }

        // ---- Trial 4: Echo Flask Healing Shrine -------------------------------------------------------------------

        public ShrineVisitOutcome RegisterShrineClaim(bool anyKeyboard, bool anyGamepad)
        {
            if (IsCompleted(TrialKind.EchoFlaskShrine))
            {
                return new ShrineVisitOutcome(ShrineVisitKind.AlreadyCompleted, 0);
            }

            string key = FormatKey("Q", "LB", anyKeyboard, anyGamepad);
            int exp = CompleteAndClaimExp(TrialKind.EchoFlaskShrine, FlaskShrineExpReward,
                $"Echo Flask claimed — press {key} when wounded to restore health (+{FlaskShrineExpReward} EXP)");
            return new ShrineVisitOutcome(ShrineVisitKind.Completed, exp);
        }

        // ---- Proximity Hint Gating & Formatting -------------------------------------------------------------------

        /// <summary>
        /// Evaluates which editorial caption line should be displayed for the party right now:
        /// suppressed during pause/travel/boss fights/Duel Street captions, celebration takes priority while active,
        /// otherwise shows the nearest incomplete trial within proximity radius across all players (co-op safe).
        /// </summary>
        public string EvaluateCaption(
            IReadOnlyList<Vector3> playerPositions,
            bool anyKeyboard,
            bool anyGamepad,
            bool suppress)
        {
            if (suppress)
            {
                return string.Empty;
            }

            if (IsCelebrationActive)
            {
                return _celebrationText;
            }

            TrialKind? nearby = FindNearestIncompleteTrial(playerPositions);
            return nearby.HasValue ? FormatProximityPrompt(nearby.Value, anyKeyboard, anyGamepad) : string.Empty;
        }

        public TrialKind? FindNearestIncompleteTrial(IReadOnlyList<Vector3> playerPositions)
        {
            if (playerPositions == null || playerPositions.Count == 0)
            {
                return null;
            }

            TrialKind? bestKind = null;
            float bestDistSq = float.PositiveInfinity;

            CheckTrialProximity(TrialKind.AerialChimes, AerialPlazaCenter, AerialHintRadius, playerPositions, ref bestKind, ref bestDistSq);
            CheckTrialProximity(TrialKind.ChargedGuardBreak, GuardBreakWardPosition, GuardBreakHintRadius, playerPositions, ref bestKind, ref bestDistSq);
            CheckTrialProximity(TrialKind.PlantedEchoHarmony, EchoCourtMidpoint, EchoHarmonyHintRadius, playerPositions, ref bestKind, ref bestDistSq);
            CheckTrialProximity(TrialKind.EchoFlaskShrine, FlaskShrinePosition, FlaskShrineHintRadius, playerPositions, ref bestKind, ref bestDistSq);

            return bestKind;
        }

        public static string FormatProximityPrompt(TrialKind kind, bool anyKeyboard, bool anyGamepad)
        {
            switch (kind)
            {
                case TrialKind.AerialChimes:
                    return $"{FormatKey("Space + J", "A + X", anyKeyboard, anyGamepad)} — Jump & Aerial Slash both floating chimes";
                case TrialKind.ChargedGuardBreak:
                    return $"Hold {FormatKey("K", "Y", anyKeyboard, anyGamepad)} — Charged Heavy shatters the Practice Ward's shield";
                case TrialKind.PlantedEchoHarmony:
                    return $"{FormatKey("E", "RB", anyKeyboard, anyGamepad)} — Plant an Echo on one seal, then strike the other together";
                case TrialKind.EchoFlaskShrine:
                    return $"{FormatKey("Q", "LB", anyKeyboard, anyGamepad)} — Echo Flask heals when wounded; defeated foes drop motes & flasks";
                default:
                    return string.Empty;
            }
        }

        public static string FormatKey(string keyboard, string gamepad, bool anyKeyboard, bool anyGamepad)
        {
            if (anyKeyboard && anyGamepad)
            {
                return $"{keyboard} / {gamepad}";
            }

            return anyGamepad ? gamepad : keyboard;
        }

        void CheckTrialProximity(
            TrialKind kind,
            Vector3 center,
            float radius,
            IReadOnlyList<Vector3> positions,
            ref TrialKind? bestKind,
            ref float bestDistSq)
        {
            if (IsCompleted(kind))
            {
                return;
            }

            float radiusSq = radius * radius;
            for (int i = 0; i < positions.Count; i++)
            {
                float dx = positions[i].x - center.x;
                float dz = positions[i].z - center.z;
                float distSq = dx * dx + dz * dz;
                if (distSq <= radiusSq && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestKind = kind;
                }
            }
        }

        int CompleteAndClaimExp(TrialKind kind, int expReward, string celebration)
        {
            _completed[(int)kind] = true;
            _celebrationText = celebration ?? string.Empty;
            _celebrationTimer = CelebrationDuration;

            if (!_claimedRewards.Add(kind))
            {
                return 0;
            }

            TotalExpAwarded += expReward;
            return expReward;
        }
    }
}
