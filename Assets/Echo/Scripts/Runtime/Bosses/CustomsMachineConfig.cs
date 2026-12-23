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
    }
}
