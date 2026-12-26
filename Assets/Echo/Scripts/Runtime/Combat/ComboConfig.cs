using System;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>One swing in a combo. Times are seconds from the start of the swing.</summary>
    [Serializable]
    public sealed class AttackStep
    {
        public string Name = "Swing";

        [Tooltip("Wind-up before the hitbox appears (s).")]
        [Min(0f)] public float Startup = 0.1f;

        [Tooltip("How long the hitbox is live (s).")]
        [Min(0.01f)] public float Active = 0.08f;

        [Tooltip("Follow-through after the hitbox ends, before control returns (s).")]
        [Min(0f)] public float Recovery = 0.3f;

        [Tooltip("Wait after the hitbox ends before a roll or parry can break off the rest of the recovery (s).")]
        [Min(0f)] public float DefenseCancelDelay;

        [Tooltip("Wait after the hitbox ends before walking breaks off the rest of the recovery (s). 0 waits for the full recovery.")]
        [Min(0f)] public float MoveCancelDelay;

        [Tooltip("When the next swing can be triggered, from the start of this swing (s). Presses before this are early.")]
        [Min(0f)] public float ChainWindowOpen = 0.22f;

        [Tooltip("Placeholder damage value shown on hit (no health system yet).")]
        [Min(0f)] public float Damage = 10f;

        [Tooltip("Forward distance travelled during startup and active (m). Helps close gaps between hits.")]
        [Min(0f)] public float LungeDistance = 0.6f;

        [Tooltip("Hitbox centre relative to the character's feet, in the character's local space (m).")]
        public Vector3 HitboxCenter = new Vector3(0f, 0.9f, 1f);

        [Tooltip("Hitbox size (m).")]
        public Vector3 HitboxSize = new Vector3(1.6f, 1.2f, 1.4f);

        [Header("Placeholder sword motion")]
        [Tooltip("Sword yaw at the start of the active phase (degrees, + = character's right).")]
        public float SwingStartYaw = 70f;

        [Tooltip("Sword yaw at the end of the active phase (degrees).")]
        public float SwingEndYaw = -70f;

        [Tooltip("Sword pitch at the start of the active phase (degrees, - = raised up/back, + = down/forward).")]
        public float SwingStartPitch;

        [Tooltip("Sword pitch at the end of the active phase (degrees).")]
        public float SwingEndPitch;

        [Tooltip("How far the body leans forward at the strike (degrees); eases in and out with the swing.")]
        public float BodyLean;

        public float Total => Startup + Active + Recovery;
        public float ActiveEnd => Startup + Active;
    }

    /// <summary>
    /// Sword attack tuning: the light combo in order, the heavy, aerial and dash attacks, plus timing rules that reward
    /// rhythm over mashing.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Combo Config", fileName = "ComboConfig")]
    public sealed class ComboConfig : ScriptableObject
    {
        [Tooltip("Swings in combo order. The last one is the finisher and cannot be chained from.")]
        public AttackStep[] Steps =
        {
            new AttackStep
            {
                Name = "Slash 1", Startup = 0.20f, Active = 0.10f, Recovery = 0.30f, MoveCancelDelay = 0.16f,
                ChainWindowOpen = 0.38f, Damage = 10f, LungeDistance = 0.6f, SwingStartYaw = 70f, SwingEndYaw = -70f,
            },
            new AttackStep
            {
                Name = "Slash 2", Startup = 0.18f, Active = 0.10f, Recovery = 0.30f, MoveCancelDelay = 0.16f,
                ChainWindowOpen = 0.36f, Damage = 12f, LungeDistance = 0.6f, HitboxSize = new Vector3(2.2f, 1.2f, 1.4f),
                SwingStartYaw = -70f, SwingEndYaw = 70f,
            },
            new AttackStep
            {
                Name = "Finisher", Startup = 0.30f, Active = 0.14f, Recovery = 0.30f, MoveCancelDelay = 0.16f,
                ChainWindowOpen = 1.0f, Damage = 20f, LungeDistance = 1.0f, HitboxCenter = new Vector3(0f, 0.9f, 0f),
                HitboxSize = new Vector3(3.6f, 1.2f, 3.6f), SwingStartYaw = 110f, SwingEndYaw = -110f,
            },
        };

        [Header("Heavy attack")]
        [Tooltip("Slow, wide, hard-hitting swing. Starts from the ground or chains from a light swing's window; ends the combo. Its Chain Window Open is unused.")]
        public AttackStep Heavy = new AttackStep
        {
            Name = "Heavy", Startup = 0.20f, Active = 0.14f, Recovery = 0.34f, MoveCancelDelay = 0.18f,
            ChainWindowOpen = 1.0f, Damage = 30f, LungeDistance = 1.0f, HitboxCenter = new Vector3(0.1f, 0.9f, 1.2f),
            HitboxSize = new Vector3(1.4f, 1.6f, 1.8f), SwingStartYaw = 140f, SwingEndYaw = -140f,
        };

        [Tooltip("Holding the heavy button this long reaches charge level 1, then level 2 (s). Released sooner it is a weak swing (level 0).")]
        public float[] ChargeLevelTimes = { 0.5f, 1.1f };

        [Tooltip("Damage multiplier for a heavy released at charge level 0, 1 and 2.")]
        public float[] ChargeDamageScale = { 0.5f, 1.0f, 1.7f };

        [Tooltip("A charge held this long releases on its own (s).")]
        [Min(0f)] public float ChargeMaxTime = 1.6f;

        [Tooltip("Hit stop when the heavy attack connects (s).")]
        [Min(0f)] public float HeavyHitStopDuration = 0.12f;

        [Header("Aerial attack")]
        [Tooltip("Light attack while airborne; once per jump; ends the combo. Its Chain Window Open is unused.")]
        public AttackStep Aerial = new AttackStep
        {
            Name = "Aerial", Startup = 0.15f, Active = 0.12f, Recovery = 0.24f, ChainWindowOpen = 0.5f,
            Damage = 14f, LungeDistance = 0f, HitboxCenter = new Vector3(0f, 0.3f, 0.9f),
            HitboxSize = new Vector3(1.8f, 2.0f, 1.6f), SwingStartYaw = 100f, SwingEndYaw = -100f,
            SwingStartPitch = -35f, SwingEndPitch = 45f, BodyLean = 20f,
        };

        [Tooltip("Upward speed set when an aerial attack starts (m/s). 0 = just stop rising or falling.")]
        public float AerialLaunchSpeed = 2f;

        [Tooltip("Gravity multiplier from the start of an aerial attack until its hitbox ends, so it hangs briefly.")]
        [Range(0f, 1f)] public float AerialHangGravityScale = 0.3f;

        [Tooltip("Fraction of horizontal speed kept during an aerial attack (no steering mid-swing).")]
        [Range(0f, 1f)] public float AerialMomentumKeep = 0.6f;

        [Header("Dash slash (attack out of a roll)")]
        [Tooltip("Light attack during a roll, or just after one. Lunges far, then can chain into the second light swing or the heavy.")]
        public AttackStep Dash = new AttackStep
        {
            Name = "Dash Slash", Startup = 0.06f, Active = 0.10f, Recovery = 0.24f, MoveCancelDelay = 0.14f,
            ChainWindowOpen = 0.22f, Damage = 14f, LungeDistance = 1.8f, HitboxCenter = new Vector3(0f, 0.9f, 1.1f),
            HitboxSize = new Vector3(1.6f, 1.2f, 1.8f), SwingStartYaw = 40f, SwingEndYaw = -60f, BodyLean = 18f,
        };

        [Tooltip("A light press during a roll cuts the roll short into a dash slash once the roll is this far through (0-1). Earlier presses wait for it.")]
        [Range(0f, 1f)] public float DashRollCancelPoint = 0.5f;

        [Tooltip("A light press this soon after a roll ends still becomes a dash slash (s).")]
        [Min(0f)] public float DashWindowAfterRoll = 0.15f;

        [Header("Aerial heavy (plunging smash)")]
        [Tooltip("Heavy while airborne, once per jump: hangs for Startup while swinging the sword down in front, dives after it, and the "
            + "hitbox goes live on landing (Active), then Recovery: the sword sticks in the ground until it is pulled out. Ends the combo. Its Chain Window Open is unused.")]
        public AttackStep AerialHeavy = new AttackStep
        {
            Name = "Plunge Smash", Startup = 0.32f, Active = 0.08f, Recovery = 0.70f, DefenseCancelDelay = 0.44f,
            MoveCancelDelay = 0.58f, ChainWindowOpen = 1f, Damage = 18f, LungeDistance = 0f,
            HitboxCenter = new Vector3(0f, 0.5f, 0.85f), HitboxSize = new Vector3(3.0f, 1.6f, 2.5f),
            SwingStartYaw = 0f, SwingEndYaw = 0f, SwingStartPitch = -150f, SwingEndPitch = 70f, BodyLean = 30f,
        };

        [Tooltip("Speed of the dive (m/s).")]
        [Min(0f)] public float PlungeSpeed = 20f;

        [Tooltip("Fraction of horizontal speed kept while diving.")]
        [Range(0f, 1f)] public float PlungeMomentumKeep = 0.3f;

        [Tooltip("A dive that hasn't landed after this long ends without a hit (s), e.g. over a pit.")]
        [Min(0.1f)] public float PlungeMaxTime = 1.5f;

        [Header("Dash heavy (rolling lunge)")]
        [Tooltip("Heavy during a roll (at the roll cancel point) or just after one: a long, narrow sword lunge. It carries the body too far: Recovery is the stumble after it. Ends the combo.")]
        public AttackStep DashHeavy = new AttackStep
        {
            Name = "Rolling Lunge", Startup = 0.08f, Active = 0.16f, Recovery = 0.62f, DefenseCancelDelay = 0.42f, MoveCancelDelay = 0.52f,
            ChainWindowOpen = 1f, Damage = 26f, LungeDistance = 3.2f, HitboxCenter = new Vector3(0.15f, 0.9f, 1.2f),
            HitboxSize = new Vector3(1.0f, 1.2f, 1.8f), SwingStartYaw = 12f, SwingEndYaw = -6f,
            SwingStartPitch = 10f, SwingEndPitch = 0f, BodyLean = 25f,
        };

        [Header("Timing")]
        [Tooltip("A press this long before the chain window opens is remembered and fires when it opens (s). It doesn't make a combo faster. Short of the wind-up, or tapping blindly gets through (D48).")]
        [Min(0f)] public float EarlyPressBuffer = 0.2f;

        [Tooltip("Presses earlier than the buffer drop the combo, so mashing only gets the first hit. Off = early presses are buffered.")]
        public bool MashLockout = true;

        [Tooltip("Extra recovery added to a swing when an early press drops the combo (s). Makes mashing slower than timing presses.")]
        [Min(0f)] public float DropStumbleTime = 0.25f;

        [Tooltip("After a swing finishes, how long a press can still continue the combo while moving freely (s).")]
        [Min(0f)] public float ComboResetGrace = 0.2f;

        [Header("Feel")]
        [Tooltip("Attacker and target freeze briefly when a hit lands (s). 0 disables.")]
        [Min(0f)] public float HitStopDuration = 0.06f;

        [Tooltip("Stick input below this magnitude attacks the way the character faces.")]
        [Range(0f, 1f)] public float AttackInputDeadzone = 0.2f;
    }
}
