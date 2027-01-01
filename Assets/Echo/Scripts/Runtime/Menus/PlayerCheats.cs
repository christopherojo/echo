using UnityEngine;

namespace Echo.Menus
{
    /// <summary>The testing switches of one player (<see cref="TestingCheats.For"/>). As made, everything is as usual.</summary>
    public sealed class PlayerCheats
    {
        public static readonly float[] DamageDealtOptions = { 1f, 2f, 5f, 10f, 25f };
        public static readonly float[] DamageTakenOptions = { 0f, 0.1f, 0.25f, 0.5f, 0.75f, 1f, 1.5f, 2f, 3f };
        public static readonly float[] SpeedOptions = { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f, 2.5f, 3f };

        /// <summary>From the press of the echo button until the echo sets off (s); the first one: as usual.</summary>
        public static readonly float[] EchoDelayOptions = { -1f, 0.25f, 0.5f, 0.75f, 1f, 1.5f, 2f, 3f };

        public bool Invincible { get; set; }

        /// <summary>How long this player's echo records before it sets off (s); below 0 as usual (N417). A blow that has begun may still end.</summary>
        public float EchoDelay { get; set; } = -1f;

        /// <summary>Blows hit as usual, but the one that would kill misses.</summary>
        public bool Lucky { get; set; }

        /// <summary>A flask heals the moment its button is pressed, whatever they are doing; nobody has to stand and drink.</summary>
        public bool InstantHeal { get; set; }

        /// <summary>The echo is always ready, and a parry into nothing costs no time.</summary>
        public bool EndlessEcho { get; set; }

        /// <summary>No blow has to be waited out: the next one comes as soon as the last has struck, however fast the button is pressed (N395).</summary>
        public bool NoCooldown { get; set; }

        /// <summary>The flasks never run out. Drinking takes its time as usual (without <see cref="InstantHeal"/>).</summary>
        public bool EndlessFlasks { get; set; }

        public float DamageDealt { get; set; } = 1f;
        public float DamageTaken { get; set; } = 1f;
        public float MoveSpeed { get; set; } = 1f;
        public float AttackSpeed { get; set; } = 1f;

        /// <summary>To multiply what this player's sword does with.</summary>
        public float EffectiveDamageDealt => Mathf.Max(0.1f, DamageDealt);

        /// <summary>To multiply what is done to this player with; 0 when nothing can hurt them.</summary>
        public float EffectiveDamageTaken => Invincible ? 0f : Mathf.Max(0f, DamageTaken);

        /// <summary>To multiply how fast this player walks and runs with.</summary>
        public float EffectiveMoveSpeed => Mathf.Clamp(MoveSpeed, 0.25f, 5f);

        /// <summary>To multiply how fast this player's sword is with.</summary>
        public float EffectiveAttackSpeed => Mathf.Clamp(AttackSpeed, 0.25f, 5f);

        /// <summary>A lucky one isn't hit by what would leave them nothing (or so little that it shows as nothing).</summary>
        public bool Misses(float damage, float health) => Lucky && damage > 0f && health - damage < 0.5f;

        /// <summary>The next of <paramref name="options"/>. It stops at either end: after the most there is not suddenly the least.</summary>
        public static float Step(float[] options, float current, int direction)
        {
            int nearest = 0;
            for (int i = 1; i < options.Length; i++)
            {
                if (Mathf.Abs(options[i] - current) < Mathf.Abs(options[nearest] - current))
                {
                    nearest = i;
                }
            }

            return options[Mathf.Clamp(nearest + (direction < 0 ? -1 : 1), 0, options.Length - 1)];
        }

        public void StepDamageDealt(int direction) => DamageDealt = Step(DamageDealtOptions, DamageDealt, direction);

        public void StepDamageTaken(int direction) => DamageTaken = Step(DamageTakenOptions, DamageTaken, direction);

        public void StepEchoDelay(int direction) => EchoDelay = Step(EchoDelayOptions, EchoDelay, direction);

        public void StepMoveSpeed(int direction) => MoveSpeed = Step(SpeedOptions, MoveSpeed, direction);

        public void StepAttackSpeed(int direction) => AttackSpeed = Step(SpeedOptions, AttackSpeed, direction);
    }
}
