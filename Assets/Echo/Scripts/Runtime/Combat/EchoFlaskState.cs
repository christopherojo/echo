using System;

namespace Echo.Combat
{
    /// <summary>
    /// Pure-C# Echo Flask state machine (zero MonoBehaviour coupling).
    /// Requires holding the heal input continuously through <see cref="HealAtTime"/> (1.5 s) while walking slowly;
    /// releasing early or getting staggered cancels cleanly without wasting a charge.
    /// Checkpoints raise charges to at least <see cref="CheckpointRefillTo"/> while preserving higher banked stacks.
    /// </summary>
    public sealed class EchoFlaskState
    {
        public EchoFlaskState(
            int startingCharges = 2,
            int maxCharges = 3,
            int checkpointRefillTo = 2,
            float healFraction = 0.45f,
            float drinkDuration = 1.5f,
            float healAtTime = 1.5f,
            float moveSpeedScale = 0.42f)
        {
            MaxCharges = Math.Max(1, maxCharges);
            CheckpointRefillTo = Math.Min(MaxCharges, Math.Max(0, checkpointRefillTo));
            Charges = Math.Min(MaxCharges, Math.Max(0, startingCharges));
            HealFraction = Math.Min(1f, Math.Max(0.05f, healFraction));
            DrinkDuration = Math.Max(0.1f, drinkDuration);
            HealAtTime = Math.Min(DrinkDuration, Math.Max(0f, healAtTime));
            MoveSpeedScale = Math.Min(1f, Math.Max(0.1f, moveSpeedScale));
        }

        public EchoFlaskState(EchoFlaskConfig config)
            : this(
                config != null ? config.StartingCharges : 2,
                config != null ? config.MaxCharges : 3,
                config != null ? config.CheckpointRefillTo : 2,
                config != null ? config.HealFraction : 0.45f,
                config != null ? config.DrinkDuration : 1.5f,
                config != null ? config.HealAtTime : 1.5f,
                config != null ? config.MoveSpeedScale : 0.42f)
        {
        }

        public int Charges { get; private set; }
        public int MaxCharges { get; }
        public int CheckpointRefillTo { get; }
        public float HealFraction { get; }
        public float DrinkDuration { get; }
        public float HealAtTime { get; }
        public float MoveSpeedScale { get; }
        public float MoveSpeedMultiplier => MoveSpeedScale;

        public bool IsDrinking { get; private set; }
        public float DrinkElapsed { get; private set; }
        public bool HealTriggeredThisDrink { get; private set; }
        public float DrinkProgress => IsDrinking ? Math.Min(1f, Math.Max(0f, DrinkElapsed / DrinkDuration)) : 0f;

        /// <summary>Starts sipping only if holding a charge, not already drinking, and below full health.</summary>
        public bool TryStartDrink(float healthFraction)
        {
            if (Charges <= 0 || IsDrinking || healthFraction >= 0.999f)
            {
                return false;
            }

            IsDrinking = true;
            DrinkElapsed = 0f;
            HealTriggeredThisDrink = false;
            return true;
        }

        /// <summary>
        /// Advances an active drink by <paramref name="dt"/> seconds assuming the heal button remains held.
        /// Returns true on the tick crossing <see cref="HealAtTime"/> (consuming 1 charge and triggering healing).
        /// </summary>
        public bool Tick(float dt) => Tick(dt, held: true);

        /// <summary>
        /// Advances an active hold-to-heal channel by <paramref name="dt"/> seconds.
        /// Releasing <paramref name="held"/> before <see cref="HealAtTime"/> cancels cleanly without consuming a charge.
        /// </summary>
        public bool Tick(float dt, bool held)
        {
            if (!IsDrinking)
            {
                return false;
            }

            if (!held)
            {
                Interrupt();
                return false;
            }

            if (dt <= 0f)
            {
                return false;
            }

            DrinkElapsed += dt;
            bool healNow = false;
            if (!HealTriggeredThisDrink && DrinkElapsed >= HealAtTime)
            {
                HealTriggeredThisDrink = true;
                if (Charges > 0)
                {
                    Charges--;
                    healNow = true;
                }
            }

            if (DrinkElapsed >= DrinkDuration)
            {
                IsDrinking = false;
                DrinkElapsed = 0f;
            }

            return healNow;
        }

        /// <summary>Cancels an active drink (e.g. staggered, thrown, killed, or dodge-cancelled).</summary>
        public void Interrupt()
        {
            IsDrinking = false;
            DrinkElapsed = 0f;
            HealTriggeredThisDrink = false;
        }

        /// <summary>Adds flask charges clamped to <see cref="MaxCharges"/>. Returns true if charges increased.</summary>
        public bool AddCharge(int count = 1)
        {
            if (count <= 0 || Charges >= MaxCharges)
            {
                return false;
            }

            Charges = Math.Min(MaxCharges, Charges + count);
            return true;
        }

        /// <summary>
        /// Refills charges up to at least <see cref="CheckpointRefillTo"/>.
        /// Never reduces banked charges above <see cref="CheckpointRefillTo"/>. Returns true if charges increased.
        /// </summary>
        public bool RefillAtCheckpoint()
        {
            if (Charges >= CheckpointRefillTo)
            {
                return false;
            }

            Charges = CheckpointRefillTo;
            return true;
        }

        /// <summary>Sets charges directly, clamped to [0, <see cref="MaxCharges"/>].</summary>
        public void SetCharges(int charges)
        {
            Charges = Math.Min(MaxCharges, Math.Max(0, charges));
        }
    }
}
