using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Guard-lord's duel (docs/gameplay/saltcoast, beat 06). Times marked "take" follow the model's animation
    /// (Art/Blender/Saltcoast/GuardLord, 30 frames a second) and its measured hook path: change them only with it.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Guard-lord Config", fileName = "GuardLord")]
    public sealed class GuardLordConfig : ScriptableObject
    {
        [Tooltip("Her resolve. At nothing she is disarmed, not killed.")]
        [Min(1f)] public float MaxResolve = 260f;

        [Header("Between attacks")]
        [Tooltip("How fast she turns to the next player (degrees per second).")]
        [Min(0f)] public float TurnSpeed = 170f;

        [Tooltip("She lets both players read whom she faces for at least this long (s).")]
        [Min(0f)] public float GuardPause = 0.8f;

        [Tooltip("The same, once half her resolve is gone (s).")]
        [Min(0f)] public float GuardPauseLate = 0.55f;

        [Tooltip("She attacks someone she faces within this many degrees either side.")]
        [Range(0f, 180f)] public float Aim = 14f;

        [Tooltip("She attacks nobody further away than this (m).")]
        [Min(0f)] public float NoticeRange = 3.6f;

        [Tooltip("Anyone nearer than this gets the sweep (m).")]
        [Min(0f)] public float SweepInside = 1.9f;

        [Tooltip("Never more than this many of the same attack in a row.")]
        [Min(1)] public int SameInARow = 2;

        [Header("Thrust: the hook goes up, then straight ahead. Can be parried.")]
        [Tooltip("Take: until here she still turns after her target (s).")]
        [Min(0f)] public float ThrustLock = 0.6333f;

        [Tooltip("Turning while the hook is up (degrees per second).")]
        [Min(0f)] public float ThrustTurnSpeed = 90f;

        [Tooltip("Take: the hook lands from here ...")]
        [Min(0f)] public float ThrustFrom = 0.7333f;

        [Tooltip("... to here (s).")]
        [Min(0f)] public float ThrustTo = 0.8f;

        [Tooltip("Take: the whole attack (s).")]
        [Min(0f)] public float ThrustTime = 1.8333f;

        [Tooltip("Reach from her middle (m). The hook itself gets to 3.08.")]
        [Min(0f)] public float ThrustReach = 3.2f;

        [Tooltip("Half the width of the thrust (m).")]
        [Min(0f)] public float ThrustHalfWidth = 0.4f;

        [Min(0f)] public float ThrustDamage = 18f;
        [Min(0f)] public float ThrustKnockback = 9f;

        [Tooltip("How long before the blow the gold glint shows (s).")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Header("Sweep: the hook goes down to the stones, then all the way round. Get back or jump it.")]
        [Tooltip("Take: the hook starts round here (s).")]
        [Min(0f)] public float SweepFrom = 0.7333f;

        [Tooltip("Take: where the hook is on each frame of the sweep, in degrees from straight ahead (right is positive).")]
        public float[] SweepAngles = { 75.6f, 67.8f, 48f, 24.3f, 5.8f, -1.4f, -5.7f, -16.4f, -30.6f, -44.9f, -56f, -60.4f };

        [Tooltip("Frames per second of the angles above.")]
        [Min(1f)] public float SweepRate = 30f;

        [Tooltip("Take: the whole attack (s).")]
        [Min(0f)] public float SweepTime = 1.8f;

        [Tooltip("Reach from her middle (m).")]
        [Min(0f)] public float SweepReach = 2.85f;

        [Tooltip("The hook and its shaft pass under feet higher than this (m).")]
        [Min(0f)] public float SweepHeight = 0.5f;

        [Min(0f)] public float SweepDamage = 22f;
        [Min(0f)] public float SweepKnockback = 11f;

        [Header("Ward: no blow lands. Both bells together break it; it ends by itself too.")]
        [Tooltip("She raises it once this much of her resolve is left ...")]
        [Range(0f, 1f)] public float WardAt = 0.5f;

        [Tooltip("... and again after this many more attacks.")]
        [Min(1)] public int WardEvery = 4;

        [Tooltip("How long it lasts if nobody breaks it (s).")]
        [Min(0f)] public float WardTime = 7f;

        [Tooltip("Take: hook up (s).")]
        [Min(0f)] public float WardRaise = 0.4333f;

        [Tooltip("Take: hook down again (s).")]
        [Min(0f)] public float WardLower = 0.4667f;

        [Tooltip("How long a struck court bell sounds (s). Both must sound at once.")]
        [Min(0.1f)] public float BellRingTime = 0.7f;

        [Header("Openings: she can do nothing")]
        [Tooltip("After both bells break the ward (s).")]
        [Min(0f)] public float BellOpenTime = 3.6f;

        [Tooltip("After a parried thrust (s).")]
        [Min(0f)] public float ParryOpenTime = 1.7f;

        [Tooltip("Take: she reels until here (s) ...")]
        [Min(0f)] public float ReelTime = 0.2f;

        [Tooltip("... and needs this long to raise the hook again (s).")]
        [Min(0f)] public float RecoverTime = 0.6333f;

        [Header("The end")]
        [Tooltip("Take: the hook falls and lies still (s).")]
        [Min(0f)] public float DisarmTime = 1.7667f;

        /// <summary>How long the hook is on its way round (s).</summary>
        public float SweepLength => (SweepAngles.Length - 1) / SweepRate;
    }
}
