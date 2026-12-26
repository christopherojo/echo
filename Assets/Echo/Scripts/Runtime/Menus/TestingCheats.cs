using System;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>
    /// Live playtesting/cheat switches accessible from the tucked-away Testing panel (Title &amp; Pause).
    /// All defaults are neutral/off so normal play and automated tests are completely unaffected.
    /// </summary>
    public static class TestingCheats
    {
        public static readonly float[] DamageDealtOptions = { 1f, 2f, 5f, 10f, 25f };

        public static readonly float[] MoveSpeedOptions = { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f, 2.5f, 3f };
        public static readonly float[] AttackSpeedOptions = { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f, 2.5f, 3f };

        /// <summary>0 = as the journey goes, positive = explicit cap, -1 = unlimited.</summary>
        public static readonly int[] LevelCapOptions = { 0, 5, 10, 15, 20, 30, 50, 99, -1 };

        public static bool Invincible { get; set; }
        public static bool AutoFullHeal { get; set; }
        public static bool InstantRespawn { get; set; }
        public static bool NoCooldown { get; set; }

        /// <summary>The level list opens every stage, also those nobody has reached yet.</summary>
        public static bool AllStages { get; set; }

        /// <summary>A boss that beat the party goes on from the last saved point of its health bar, instead of from its beginning (<see cref="Bosses.BossProgress"/>).</summary>
        public static bool KeepBossProgress { get; set; }

        /// <summary>When true, every incoming enemy/boss attack misses the player completely (no damage, stun, or grab).</summary>
        public static bool Lucky { get; set; }

        public static float DamageDealtMultiplier { get; set; } = 1f;
        public static float MoveSpeedMultiplier { get; set; } = 1f;
        public static float AttackSpeedMultiplier { get; set; } = 1f;

        /// <summary>0 = the journey's own caps, positive = explicit cap, -1 = unlimited.</summary>
        public static int LevelCapOverride { get; set; }

        /// <summary>Multiplier for the damage this player takes (0 when invincible or lucky), as set for them in the settings.</summary>
        public static float EffectiveDamageTakenFor(int playerIndex) => (Invincible || Lucky) ? 0f : SettingsService.Current.DamageTakenOf(playerIndex) / 100f;

        /// <summary>Effective multiplier applied to outgoing player sword damage.</summary>
        public static float EffectiveDamageDealtMultiplier => Mathf.Max(0.1f, DamageDealtMultiplier);

        /// <summary>Effective multiplier applied to player walking/running speed.</summary>
        public static float EffectiveMoveSpeedMultiplier => Mathf.Clamp(MoveSpeedMultiplier, 0.25f, 5f);

        /// <summary>Effective multiplier applied to player sword attack speed.</summary>
        public static float EffectiveAttackSpeedMultiplier => Mathf.Clamp(AttackSpeedMultiplier, 0.25f, 5f);

        /// <summary>Effective shared progression level cap given the config's default max level.</summary>
        public static int EffectiveMaxLevel(int configMaxLevel)
        {
            if (LevelCapOverride < 0)
            {
                return int.MaxValue;
            }

            if (LevelCapOverride > 0)
            {
                return Math.Max(2, LevelCapOverride);
            }

            return Math.Max(2, configMaxLevel);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Invincible = false;
            AutoFullHeal = false;
            InstantRespawn = false;
            NoCooldown = false;
            AllStages = false;
            KeepBossProgress = false;
            Lucky = false;
            DamageDealtMultiplier = 1f;
            MoveSpeedMultiplier = 1f;
            AttackSpeedMultiplier = 1f;
            LevelCapOverride = 0;
        }

        public static void StepDamageDealt(int direction)
        {
            DamageDealtMultiplier = Step(DamageDealtOptions, DamageDealtMultiplier, direction);
        }

        public static void StepMoveSpeed(int direction)
        {
            MoveSpeedMultiplier = Step(MoveSpeedOptions, MoveSpeedMultiplier, direction);
        }

        public static void StepAttackSpeed(int direction)
        {
            AttackSpeedMultiplier = Step(AttackSpeedOptions, AttackSpeedMultiplier, direction);
        }

        public static void StepLevelCap(int direction)
        {
            int best = 0;
            for (int i = 0; i < LevelCapOptions.Length; i++)
            {
                if (LevelCapOptions[i] == LevelCapOverride)
                {
                    best = i;
                    break;
                }
            }

            int delta = Math.Sign(direction);
            if (delta == 0)
            {
                delta = 1;
            }

            int next = ((best + delta) % LevelCapOptions.Length + LevelCapOptions.Length) % LevelCapOptions.Length;
            LevelCapOverride = LevelCapOptions[next];
        }

        public static string DamageDealtLabel() => $"{DamageDealtMultiplier:0.##}x";

        public static string MoveSpeedLabel() => $"{MoveSpeedMultiplier:0.##}x";

        public static string AttackSpeedLabel() => $"{AttackSpeedMultiplier:0.##}x";

        public static string LevelCapLabel()
        {
            if (LevelCapOverride < 0)
            {
                return "Unlimited";
            }

            if (LevelCapOverride == 0)
            {
                return "Default";
            }

            return $"Lv {LevelCapOverride}";
        }

        static int Nearest(float[] options, float current)
        {
            int best = 0;
            float bestDiff = float.MaxValue;
            for (int i = 0; i < options.Length; i++)
            {
                float d = Mathf.Abs(options[i] - current);
                if (d < bestDiff)
                {
                    bestDiff = d;
                    best = i;
                }
            }

            return best;
        }

        static float Step(float[] options, float current, int direction)
        {
            int best = Nearest(options, current);
            int delta = Math.Sign(direction);
            if (delta == 0)
            {
                delta = 1;
            }

            int next = ((best + delta) % options.Length + options.Length) % options.Length;
            return options[next];
        }
    }
}
