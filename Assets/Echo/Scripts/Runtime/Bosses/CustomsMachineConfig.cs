using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The customs machine (docs/gameplay/saltcoast, beat 04). Times marked "take" follow the model's animation
    /// (Art/Blender/Saltcoast/CustomsMachine, 30 frames a second): change them only with it. Its shield is MachineShield.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Customs Machine Config", fileName = "CustomsMachine")]
    public sealed class CustomsMachineConfig : ScriptableObject
    {
        [Min(1f)] public float MaxHealth = 220f;

        [Tooltip("Take: how long it needs to get up (s).")]
        [Min(0f)] public float WakeTime = 1.4f;

        [Header("Bash: a shove with the shield, straight ahead")]
        [Tooltip("It bashes a player this close to its middle (m).")]
        [Min(0f)] public float BashRange = 3f;

        [Tooltip("Only someone it already faces, within this many degrees either side.")]
        [Range(0f, 180f)] public float BashAim = 20f;

        [Tooltip("It stays on one player while they are this near (m), so that a partner can go round. After an opening it turns to the nearest again.")]
        [Min(0f)] public float KeepRange = 8f;

        [Tooltip("It waits at least this long behind the shield between bashes (s).")]
        [Min(0f)] public float BashPause = 0.7f;

        [Tooltip("Take: from the start until the shield lands (s). It no longer turns.")]
        [Min(0f)] public float BashHitTime = 0.7333f;

        [Tooltip("Take: the whole bash (s). After the hit it is slow to recover: get behind it.")]
        [Min(0f)] public float BashTime = 1.5f;

        [Tooltip("How far in front of its middle the shield lands (m).")]
        [Min(0f)] public float BashReach = 2.9f;

        [Tooltip("Half the width the shield sweeps (m).")]
        [Min(0f)] public float BashHalfWidth = 1.05f;

        [Min(0f)] public float BashDamage = 18f;
        [Min(0f)] public float BashKnockback = 13f;

        [Tooltip("How long before the blow the gold glint shows (s).")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Header("Openings: the shield swings aside and every blow lands")]
        [Tooltip("After a blow from behind rings the bell on its back (s).")]
        [Min(0f)] public float BellOpenTime = 2f;

        [Tooltip("The bell can't open it again until this long after it closes (s). Blows from behind still hurt.")]
        [Min(0f)] public float BellRest = 3f;

        [Tooltip("After a parried bash (s).")]
        [Min(0f)] public float ParryOpenTime = 1.8f;

        [Tooltip("Take: the shield is out of the way from here ...")]
        [Min(0f)] public float OpenFrom = 0.4333f;

        [Tooltip("... to here (s). Held between the two for a longer opening.")]
        [Min(0f)] public float OpenTo = 1.1f;

        [Header("Pursuit: active march behind the shield")]
        [Tooltip("How fast it marches toward its target while guarding (m/s).")]
        [Min(0f)] public float MoveSpeed = 4.2f;

        [Tooltip("Maximum distance it roams from its starting post (m).")]
        [Min(0f)] public float MaxRoamRadius = 7.5f;

        [Tooltip("Optional rectangular half-extents (x, z) around its starting post (m); zero uses only MaxRoamRadius.")]
        public Vector2 RoamHalfExtents = Vector2.zero;

        [Tooltip("Stops marching forward once this close to its target (m).")]
        [Min(0f)] public float PursuitStopDistance = 2.4f;

        [Tooltip("Multiplier on shield turn speed while tracking (1 = base shield speed; higher pressures solo circle-strafing).")]
        [Range(0.5f, 2.5f)] public float TurnSpeedMultiplier = 1f;

        [Header("Bull-Rush Charge: telegraphed high-speed shield rush")]
        [Tooltip("Minimum distance to begin a bull-rush charge (m).")]
        [Min(0f)] public float ChargeMinRange = 4f;

        [Tooltip("Maximum distance to begin a bull-rush charge (m).")]
        [Min(0f)] public float ChargeMaxRange = 10.5f;

        [Tooltip("Target must be within this many degrees of its front to trigger a charge.")]
        [Range(0f, 180f)] public float ChargeAim = 18f;

        [Tooltip("Cooldown between bull-rush charges (s).")]
        [Min(0f)] public float ChargeCooldown = 4.2f;

        [Tooltip("Grace delay after waking before the first bull-rush charge can begin (s).")]
        [Min(0f)] public float ChargeInitialDelay = 1.5f;

        [Tooltip("Telegraph windup crouching behind the shield with ground lane warning (s).")]
        [Min(0.1f)] public float ChargeWindupTime = 0.65f;

        [Tooltip("Maximum duration of the bull-rush sprint before skidding to a halt (s).")]
        [Min(0.1f)] public float ChargeDuration = 0.75f;

        [Tooltip("Forward rush speed during the charge (m/s).")]
        [Min(0f)] public float ChargeSpeed = 11.5f;

        [Tooltip("Overcommitted skid recovery after charging: cannot turn, rear bell exposed (s).")]
        [Min(0.1f)] public float ChargeRecoverTime = 1.35f;

        [Tooltip("Half-width of the shield rush hitbox (m).")]
        [Min(0.1f)] public float ChargeHalfWidth = 1.15f;

        [Tooltip("Forward reach of the shield rush hitbox from its centre (m).")]
        [Min(0.1f)] public float ChargeReach = 1.55f;

        [Min(0f)] public float ChargeDamage = 24f;
        [Min(0f)] public float ChargeKnockback = 16f;

        [Header("Shield Slam: close-range radial shockwave alternating with bash")]
        [Tooltip("Every Nth close-range attack is a radial shield slam instead of a forward bash (0 = disabled).")]
        [Min(0)] public int SlamEveryNthCloseAttack = 2;

        [Tooltip("Windup time from raising the shield until the radial shockwave lands (s).")]
        [Min(0.1f)] public float SlamWindupTime = 0.78f;

        [Tooltip("Total slam duration including post-impact recovery beat (s).")]
        [Min(0.2f)] public float SlamTime = 1.55f;

        [Tooltip("Radius of the ground shockwave burst (m).")]
        [Min(0.5f)] public float SlamRadius = 3.4f;

        [Tooltip("Height above the floor that cleanly jumps over the radial shockwave (m).")]
        [Min(0f)] public float SlamJumpClearance = 0.85f;

        [Min(0f)] public float SlamDamage = 22f;
        [Min(0f)] public float SlamKnockback = 14f;

        [Header("360° Shield Spin-Topple: anti-flank spin that knocks back & topples over (PT-26)")]
        [Tooltip("Maximum distance behind the machine that triggers the 360° shield spin (m).")]
        [Min(0.5f)] public float SpinTriggerRange = 4.2f;

        [Tooltip("Target must be at least this many degrees off its front to count as flanking behind it.")]
        [Range(90f, 175f)] public float SpinFlankAngle = 115f;

        [Tooltip("Seconds a player must remain behind it before it winds up the 360° spin (s).")]
        [Min(0.1f)] public float SpinFlankTriggerTime = 0.85f;

        [Tooltip("Cooldown between 360° shield spins (s).")]
        [Min(0.5f)] public float SpinCooldown = 5.5f;

        [Tooltip("Telegraph windup before whipping its shield 360° around itself (s).")]
        [Min(0.1f)] public float SpinWindupTime = 0.65f;

        [Tooltip("Duration of the full 360° shield sweep (s).")]
        [Min(0.15f)] public float SpinDuration = 0.55f;

        [Tooltip("Radius of the 360° shield knockback sweep (m).")]
        [Min(0.5f)] public float SpinRadius = 3.5f;

        [Min(0f)] public float SpinDamage = 20f;
        [Min(0f)] public float SpinKnockback = 18f;

        [Tooltip("Duration it lies toppled over on the flagstones (completely open!) before struggling back up (s).")]
        [Min(0.8f)] public float ToppleDuration = 2.8f;
    }
}
