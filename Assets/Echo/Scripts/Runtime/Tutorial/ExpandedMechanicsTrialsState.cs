using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>The six dedicated world-space interactive mechanics trials in Awakening (PT-15).</summary>
    public enum TrialKind
    {
        AerialChimes = 0,
        ChargedGuardBreak = 1,
        PlantedEchoHarmony = 2,
        EchoFlaskShrine = 3,
        DodgeAttackBells = 4,
        PlungingSmashSeal = 5,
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

    public enum DodgeBellKind
    {
        AlreadyCompleted,
        FirstBellLit,
        NeedDodgeAttack,
        ComboCompleted,
    }

    public readonly struct DodgeBellOutcome
    {
        public readonly DodgeBellKind Kind;
        public readonly int ExpAwarded;

        public DodgeBellOutcome(DodgeBellKind kind, int expAwarded)
        {
            Kind = kind;
            ExpAwarded = expAwarded;
        }
    }

    public enum PlungeSealKind
    {
        AlreadyBroken,
        WrongAttack,
        Shattered,
    }

    public readonly struct PlungeSealOutcome
    {
        public readonly PlungeSealKind Kind;
        public readonly int ExpAwarded;

        public PlungeSealOutcome(PlungeSealKind kind, int expAwarded)
        {
            Kind = kind;
            ExpAwarded = expAwarded;
        }
    }

    /// <summary>
    /// Pure-C# progression, proximity hint gating, reward deduplication, and completion tracking for Awakening's
    /// revamped dedicated interactive mechanics trials (PT-15):
    ///   1. Heavy &amp; Charged Heavy Practice Ward (spacious Combo Court)
    ///   2. Hit-Bell -> Dodge-Attack -> Second Bell (spacious Dodge Court)
    ///   3. Jump-Slam / Plunging Smash Ground Seal (spacious Parry Court)
    ///   4. Aerial Slash Suspended Chime Banner (spacious Fork Court across the main path)
    ///   5. Planted Echo Mastery (spacious Forgotten Village South Plaza)
    ///   6. Echo Flask Healing Shrine (spacious Orchard Entry Plaza)
    /// Zero MonoBehaviour coupling for deterministic EditMode testing.
    /// </summary>
    public sealed class ExpandedMechanicsTrialsState
    {
        public const int TrialCount = 6;
        public const int AerialCrystalCount = 2;
        public const int HeavyHitsToBreakWard = 3;

        public const int AerialExpReward = 15;
        public const int GuardBreakExpReward = 25;
        public const int EchoHarmonyExpReward = 30;
        public const int FlaskShrineExpReward = 15;
        public const int DodgeBellExpReward = 20;
        public const int PlungeSealExpReward = 20;
        public const int MaxTotalExpReward =
            AerialExpReward + GuardBreakExpReward + EchoHarmonyExpReward + FlaskShrineExpReward
            + DodgeBellExpReward + PlungeSealExpReward;

        public const float EchoHarmonyWindow = 1.15f;
        public const float DodgeBellWindow = 2.0f;
        public const float CelebrationDuration = 3.2f;

        // Clean, uncontested dedicated bays & village courtyards — NEVER overlapping Combo/Dodge/Parry sigils or Death court (PT-15):
        // 1. Dedicated Post-Combo East Sanctuary Bay (X -3..6.3, Z 44..50): Charged Heavy Practice Ward (past Combo seam, before Dodge!)
        public static readonly Vector3 GuardBreakWardPosition = new Vector3(4.3f, 0.0f, 47.0f);
        public const float GuardBreakWardYaw = 250f;

        // Post-Dodge Neck (X -3..3, Z 62..68): Immediate Sculpted Health Orb Sanctuary (past Dodge seam, before Parry!)
        public static readonly Vector3 HealStationPosition = new Vector3(0.0f, 0.0f, 64.8f);
        public const float HealStationRadius = 3.8f;

        // 2. Forgotten Village South Plaza (X 3..23, Z 122..127): Hit-Bell -> Dodge-Attack -> Second Bell (5.0 m span, zero hint clash!)
        public static readonly Vector3 DodgeBellWestPosition = new Vector3(10.8f, 0.0f, 124.2f);
        public static readonly Vector3 DodgeBellEastPosition = new Vector3(15.8f, 0.0f, 124.2f);

        // 3. Forgotten Village Mid Plaza (X 3..23, Z 130..136): Jump-Slam (Plunging Smash) Carved Floor Medallion
        public static readonly Vector3 PlungeSealPosition = new Vector3(13.0f, 0.0f, 132.5f);
        public const float PlungeSealRadius = 1.45f;

        // 4. Forgotten Village Upper Courtyard (X 3..23, Z 139..146): Planted Echo Mastery (6.5 m horizontal span)
        public static readonly Vector3 EchoSealAPosition = new Vector3(9.75f, 0.0f, 142.5f);
        public static readonly Vector3 EchoSealBPosition = new Vector3(16.25f, 0.0f, 142.5f);
        public static readonly Vector3 EchoSpringPosition = new Vector3(13.0f, 0.0f, 140.5f);
        public const float EchoSpringRadius = 1.9f;

        // 5. Pear Gate Orchard Entry (X 9..17, Z 149..153): Aerial Slash Graceful Carved Hanging Chime Arch
        public static readonly Vector3 AerialPlazaCenter = new Vector3(13.0f, 0.0f, 150.5f);
        public static readonly Vector3 AerialCrystalLeft = new Vector3(11.40f, 2.12f, 150.5f);
        public static readonly Vector3 AerialCrystalRight = new Vector3(14.60f, 2.12f, 150.5f);
        public const float AerialCrystalColliderRadius = 0.36f;

        // 6. Orchard Entry Plaza (X 9..17, Z 154..161): Echo Flask Healing Shrine before Orchard combat
        public static readonly Vector3 FlaskShrinePosition = new Vector3(13.0f, 0.0f, 157.5f);
        public const float FlaskShrineCollectRadius = 2.0f;

        public const float AerialHintRadius = 4.2f;
        public const float GuardBreakHintRadius = 4.4f;
        public const float DodgeBellHintRadius = 4.2f;
        public const float PlungeSealHintRadius = 3.8f;
        public const float EchoHarmonyHintRadius = 4.8f;
        public const float FlaskShrineHintRadius = 3.8f;

        readonly bool[] _completed = new bool[TrialCount];
        readonly HashSet<TrialKind> _claimedRewards = new HashSet<TrialKind>();
        readonly bool[] _crystalsShattered = new bool[AerialCrystalCount];
        readonly float[] _sealTimers = new float[2];
        readonly bool[] _sealWasEcho = new bool[2];
        readonly int[] _sealAttacker = { -1, -1 };
        readonly float[] _dodgeBellTimers = new float[2];

        int _heavyHitsOnWard;
        int _wardLightBounces;
        int _aerialGroundedBounces;
        int _plungeWrongHits;
        int _dodgeBellWrongHits;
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
        public int PlungeWrongHits => _plungeWrongHits;
        public int DodgeBellWrongHits => _dodgeBellWrongHits;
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

        /// <summary>Normalized 0..1 glow of Dodge-Attack Bell <paramref name="bellIndex"/> (1 once completed).</summary>
        public float DodgeBellResonance(int bellIndex)
        {
            if (bellIndex < 0 || bellIndex >= _dodgeBellTimers.Length)
            {
                return 0f;
            }

            if (IsCompleted(TrialKind.DodgeAttackBells))
            {
                return 1f;
            }

            return DodgeBellWindow > 0f ? Mathf.Clamp01(_dodgeBellTimers[bellIndex] / DodgeBellWindow) : 0f;
        }

        /// <summary>Horizontal spacing between Harmonic Seal A and Harmonic Seal B (metres).</summary>
        public static float EchoSealSpacing =>
            Vector2.Distance(
                new Vector2(EchoSealAPosition.x, EchoSealAPosition.z),
                new Vector2(EchoSealBPosition.x, EchoSealBPosition.z));

        /// <summary>Horizontal spacing between Dodge-Attack Bell West and Bell East (metres).</summary>
        public static float DodgeBellSpacing =>
            Vector2.Distance(
                new Vector2(DodgeBellWestPosition.x, DodgeBellWestPosition.z),
                new Vector2(DodgeBellEastPosition.x, DodgeBellEastPosition.z));

        /// <summary>Midpoint between the two Harmonic Practice Seals.</summary>
        public static Vector3 EchoCourtMidpoint => (EchoSealAPosition + EchoSealBPosition) * 0.5f;

        /// <summary>Midpoint between the two Dodge-Attack Bells.</summary>
        public static Vector3 DodgeBellMidpoint => (DodgeBellWestPosition + DodgeBellEastPosition) * 0.5f;

        /// <summary>Advances resonance decay and celebratory caption timers.</summary>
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

            if (!IsCompleted(TrialKind.DodgeAttackBells))
            {
                for (int i = 0; i < _dodgeBellTimers.Length; i++)
                {
                    if (_dodgeBellTimers[i] > 0f)
                    {
                        _dodgeBellTimers[i] = Mathf.Max(0f, _dodgeBellTimers[i] - deltaTime);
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

        // ---- Trial 1: Jump & Aerial Slash (Suspended Chime Banner) ------------------------------------------------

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
                    $"Aerial Slash mastered — both suspended chime banners shattered (+{AerialExpReward} EXP)");
                return new AerialHitOutcome(AerialHitKind.TrialCompleted, 0, exp);
            }

            return new AerialHitOutcome(AerialHitKind.CrystalShattered, remaining, 0);
        }

        // ---- Trial 2: Heavy & Charged Heavy Practice Ward ---------------------------------------------------------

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
                    $"Guard Broken — Charged Heavy shatters armored shields in one blow (+{GuardBreakExpReward} EXP)");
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
                $"Echo Flask claimed — hold {key} when wounded to restore health (+{FlaskShrineExpReward} EXP)");
            return new ShrineVisitOutcome(ShrineVisitKind.Completed, exp);
        }

        // ---- Trial 5: Hit-Bell -> Dodge-Attack -> Second Bell -----------------------------------------------------

        public DodgeBellOutcome RegisterDodgeBellHit(int bellIndex, bool isDodgeAttack)
        {
            if (bellIndex < 0 || bellIndex >= _dodgeBellTimers.Length || IsCompleted(TrialKind.DodgeAttackBells))
            {
                return new DodgeBellOutcome(DodgeBellKind.AlreadyCompleted, 0);
            }

            int other = 1 - bellIndex;
            if (_dodgeBellTimers[other] > 0f)
            {
                if (isDodgeAttack)
                {
                    int exp = CompleteAndClaimExp(TrialKind.DodgeAttackBells, DodgeBellExpReward,
                        $"Dodge-Attack Combo — Roll + Strike bridges the gap cleanly (+{DodgeBellExpReward} EXP)");
                    return new DodgeBellOutcome(DodgeBellKind.ComboCompleted, exp);
                }

                _dodgeBellWrongHits++;
                _dodgeBellTimers[other] = 0f;
                _dodgeBellTimers[bellIndex] = DodgeBellWindow;
                return new DodgeBellOutcome(DodgeBellKind.NeedDodgeAttack, 0);
            }

            _dodgeBellTimers[bellIndex] = DodgeBellWindow;
            return new DodgeBellOutcome(DodgeBellKind.FirstBellLit, 0);
        }

        // ---- Trial 6: Jump-Slam (Plunging Smash) Ground Target ----------------------------------------------------

        public PlungeSealOutcome RegisterPlungeSealHit(bool isPlungingSmash)
        {
            if (IsCompleted(TrialKind.PlungingSmashSeal))
            {
                return new PlungeSealOutcome(PlungeSealKind.AlreadyBroken, 0);
            }

            if (!isPlungingSmash)
            {
                _plungeWrongHits++;
                return new PlungeSealOutcome(PlungeSealKind.WrongAttack, 0);
            }

            int exp = CompleteAndClaimExp(TrialKind.PlungingSmashSeal, PlungeSealExpReward,
                $"Plunging Smash — Jump + Heavy shatters cracked ground seals (+{PlungeSealExpReward} EXP)");
            return new PlungeSealOutcome(PlungeSealKind.Shattered, exp);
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

            CheckTrialProximity(TrialKind.ChargedGuardBreak, GuardBreakWardPosition, GuardBreakHintRadius, playerPositions, ref bestKind, ref bestDistSq);
            CheckTrialProximity(TrialKind.DodgeAttackBells, DodgeBellMidpoint, DodgeBellHintRadius, playerPositions, ref bestKind, ref bestDistSq);
            CheckTrialProximity(TrialKind.PlungingSmashSeal, PlungeSealPosition, PlungeSealHintRadius, playerPositions, ref bestKind, ref bestDistSq);
            CheckTrialProximity(TrialKind.AerialChimes, AerialPlazaCenter, AerialHintRadius, playerPositions, ref bestKind, ref bestDistSq);
            CheckTrialProximity(TrialKind.PlantedEchoHarmony, EchoCourtMidpoint, EchoHarmonyHintRadius, playerPositions, ref bestKind, ref bestDistSq);
            CheckTrialProximity(TrialKind.EchoFlaskShrine, FlaskShrinePosition, FlaskShrineHintRadius, playerPositions, ref bestKind, ref bestDistSq);

            return bestKind;
        }

        public static string FormatProximityPrompt(TrialKind kind, bool anyKeyboard, bool anyGamepad)
        {
            switch (kind)
            {
                case TrialKind.AerialChimes:
                    return $"{FormatKey("Space + J", "A + X", anyKeyboard, anyGamepad)} — Jump & Aerial Slash both suspended chime banners";
                case TrialKind.ChargedGuardBreak:
                    return $"Hold {FormatKey("K", "Y", anyKeyboard, anyGamepad)} — Charged Heavy shatters the Practice Ward in 1 blow (tap cracks)";
                case TrialKind.DodgeAttackBells:
                    return $"{FormatKey("J → Shift + J", "X → LT + X", anyKeyboard, anyGamepad)} — Strike one bell, then Dodge-Attack the second bell";
                case TrialKind.PlungingSmashSeal:
                    return $"{FormatKey("Space + K", "A + Y", anyKeyboard, anyGamepad)} — Jump-Slam (Plunging Smash) the cracked golden floor seal";
                case TrialKind.PlantedEchoHarmony:
                    return $"{FormatKey("E", "RB", anyKeyboard, anyGamepad)} — Plant an Echo on one seal, then strike the other together";
                case TrialKind.EchoFlaskShrine:
                    return $"Hold {FormatKey("Q", "LB", anyKeyboard, anyGamepad)} — Echo Flask heals when wounded; defeated foes drop Health Orbs & flasks";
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
