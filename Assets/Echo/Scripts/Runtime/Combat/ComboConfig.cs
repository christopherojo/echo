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

        public float Total => Startup + Active + Recovery;
        public float ActiveEnd => Startup + Active;
    }

    /// <summary>Light-attack combo tuning: the swings in order, plus timing rules that reward rhythm over mashing.</summary>
    [CreateAssetMenu(menuName = "Echo/Combo Config", fileName = "ComboConfig")]
    public sealed class ComboConfig : ScriptableObject
    {
        [Tooltip("Swings in combo order. The last one is the finisher and cannot be chained from.")]
        public AttackStep[] Steps =
        {
            new AttackStep
            {
                Name = "Slash 1", Startup = 0.10f, Active = 0.08f, Recovery = 0.30f, ChainWindowOpen = 0.22f,
                Damage = 10f, LungeDistance = 0.6f, SwingStartYaw = 70f, SwingEndYaw = -70f,
            },
            new AttackStep
            {
                Name = "Slash 2", Startup = 0.09f, Active = 0.08f, Recovery = 0.32f, ChainWindowOpen = 0.21f,
                Damage = 12f, LungeDistance = 0.6f, SwingStartYaw = -70f, SwingEndYaw = 70f,
            },
            new AttackStep
            {
                Name = "Finisher", Startup = 0.16f, Active = 0.12f, Recovery = 0.45f, ChainWindowOpen = 0.73f,
                Damage = 20f, LungeDistance = 1.0f, HitboxCenter = new Vector3(0f, 0.9f, 1.1f),
                HitboxSize = new Vector3(2.2f, 1.2f, 1.8f), SwingStartYaw = 110f, SwingEndYaw = -110f,
            },
        };

        [Header("Timing")]
        [Tooltip("A press this long before the chain window opens is remembered and fires when it opens (s).")]
        [Min(0f)] public float EarlyPressBuffer = 0.1f;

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
