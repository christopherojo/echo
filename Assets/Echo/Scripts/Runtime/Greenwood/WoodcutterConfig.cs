using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>
    /// The woodcutter's echo in Greenwood. Times marked "take" follow the model's animation (Art/Blender/Greenwood/Cutter,
    /// 30 frames a second) and the measured path of its blade: change them only with it.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Woodcutter Config", fileName = "Woodcutter")]
    public sealed class WoodcutterConfig : ScriptableObject
    {
        [Min(1f)] public float MaxHealth = 110f;

        [Header("Between strokes")]
        [Tooltip("He takes shape once somebody is this near (m).")]
        [Min(0f)] public float AppearRange = 8.5f;

        [Tooltip("He turns to anyone this near (m). Beyond it he goes on cutting at his stump.")]
        [Min(0f)] public float NoticeRange = 3.2f;

        [Tooltip("At least this long between two strokes at a player (s).")]
        [Min(0f)] public float Pause = 0.9f;

        [Tooltip("The same while nobody is near (s).")]
        [Min(0f)] public float LoopPause = 1.4f;

        [Tooltip("How fast he turns between strokes (degrees per second).")]
        [Min(0f)] public float TurnSpeed = 200f;

        [Tooltip("He starts a stroke at someone he faces within this many degrees either side.")]
        [Range(0f, 180f)] public float Aim = 12f;

        [Header("The stroke: back over his right, then right round to his left. Parry it, or be out of its reach.")]
        [Tooltip("Take: until here he still turns after his target (s).")]
        [Min(0f)] public float TurnUntil = 0.6667f;

        [Tooltip("Turning while he draws back (degrees per second).")]
        [Min(0f)] public float DrawTurnSpeed = 90f;

        [Tooltip("Take: the blade comes round from here (s).")]
        [Min(0f)] public float SwingFrom = 0.8667f;

        [Tooltip("Take: where the blade is on each frame of the swing, in degrees from straight ahead (right is positive).")]
        public float[] SwingAngles = { 63.8f, 56.1f, 37.9f, 16.4f, -1.2f, -8.6f, -15f, -30.5f, -49.2f, -65.2f, -72f };

        [Tooltip("Frames per second of the angles above.")]
        [Min(1f)] public float SwingRate = 30f;

        [Tooltip("Take: the blade passes straight ahead here (s). The parry glint counts down to it.")]
        [Min(0f)] public float CentreTime = 1f;

        [Tooltip("How long before that the gold glint shows (s).")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Tooltip("Take: the follow-through ends here (s) ...")]
        [Min(0f)] public float FollowThroughTo = 1.4f;

        [Tooltip("... but he hangs over it for this long: the time to strike back after a miss (s).")]
        [Min(0f)] public float HangTime = 0.7f;

        [Tooltip("Take: the whole stroke, without the extra hanging (s).")]
        [Min(0f)] public float StrokeTake = 1.9333f;

        [Tooltip("Reach from his middle (m). The blade itself gets to 1.7.")]
        [Min(0f)] public float Reach = 2.2f;

        [Tooltip("The blade passes under feet higher than this (m).")]
        [Min(0f)] public float ClearHeight = 1.1f;

        [Min(0f)] public float Damage = 24f;
        [Min(0f)] public float Knockback = 10f;

        [Header("A heavy blow while the axe is up: he catches it on the haft and swings back at once")]
        [Tooltip("From the caught blow until the blade comes round (s). Shorter than any heavy attack's recovery.")]
        [Min(0.01f)] public float AnswerTime = 0.25f;

        [Tooltip("Take: the answer starts here, already drawing back (s).")]
        [Min(0f)] public float AnswerFrom = 0.3667f;

        [Tooltip("Turning to whoever struck (degrees per second).")]
        [Min(0f)] public float AnswerTurnSpeed = 900f;

        [Header("Parried: out of his loop")]
        [Tooltip("How long he can do nothing (s).")]
        [Min(0f)] public float BrokenTime = 1.9f;

        [Tooltip("Take: thrown back until here (s) ...")]
        [Min(0f)] public float BreakFrom = 0.3667f;

        [Tooltip("... held until here (s), then he finds his grip again.")]
        [Min(0f)] public float BreakTo = 0.5333f;

        [Header("Coming and going")]
        [Tooltip("Take: he takes shape (s).")]
        [Min(0f)] public float FormTime = 1.2667f;

        [Tooltip("Take: he kneels and fades (s).")]
        [Min(0f)] public float RestTime = 1.4333f;

        /// <summary>Take: the blade has gone round (s).</summary>
        public float SwingTo => SwingFrom + (SwingAngles.Length - 1) / SwingRate;

        /// <summary>A whole stroke, with the hanging (s).</summary>
        public float StrokeTime => StrokeTake - (FollowThroughTo - SwingTo) + HangTime;
    }
}
