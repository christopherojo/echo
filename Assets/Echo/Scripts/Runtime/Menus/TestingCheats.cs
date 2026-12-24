using System;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>
    /// Live playtesting/cheat switches accessible from the tucked-away Testing panel (Title & Pause).
    /// All defaults are neutral/off so normal play and automated tests are completely unaffected.
    /// </summary>
    public static class TestingCheats
    {
        public static readonly float[] DamageDealtOptions = { 1f, 2f, 5f, 10f, 25f };
        public static readonly float[] DamageTakenOptions = { 1f, 0.5f, 0.25f, 0.1f, 0f };

        public static bool Invincible { get; set; }
        public static bool AutoFullHeal { get; set; }
        public static bool InstantRespawn { get; set; }
        public static bool NoCooldown { get; set; }
        public static float DamageDealtMultiplier { get; set; } = 1f;
        public static float DamageTakenMultiplier { get; set; } = 1f;

        /// <summary>Effective multiplier applied to incoming player damage (0 when invincible).</summary>
        public static float EffectiveDamageTakenMultiplier => Invincible ? 0f : Mathf.Max(0f, DamageTakenMultiplier);

        /// <summary>Effective multiplier applied to outgoing player sword damage.</summary>
        public static float EffectiveDamageDealtMultiplier => Mathf.Max(0.1f, DamageDealtMultiplier);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Invincible = false;
            AutoFullHeal = false;
            InstantRespawn = false;
            NoCooldown = false;
            DamageDealtMultiplier = 1f;
            DamageTakenMultiplier = 1f;
        }

        public static void StepDamageDealt(int direction)
        {
            DamageDealtMultiplier = Step(DamageDealtOptions, DamageDealtMultiplier, direction);
        }

        public static void StepDamageTaken(int direction)
        {
            DamageTakenMultiplier = Step(DamageTakenOptions, DamageTakenMultiplier, direction);
        }

        public static string DamageDealtLabel() => $"{DamageDealtMultiplier:0.#}x";

        public static string DamageTakenLabel() =>
            DamageTakenMultiplier <= 0.001f ? "0% (Immune)" : $"{Mathf.RoundToInt(DamageTakenMultiplier * 100f)}%";

        static float Step(float[] options, float current, int direction)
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

            int next = ((best + Math.Sign(direction)) % options.Length + options.Length) % options.Length;
            return options[next];
        }
    }
}
