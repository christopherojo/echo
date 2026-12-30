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
        [Tooltip("For one and two; a quarter more for each beyond them.")]
        [Min(1f)] public float MaxHealth = 110f;

        [Header("At work")]
        [Tooltip("He takes shape once somebody is this near (m): long before anyone sees him, so that he is always found at work.")]
        [Min(0f)] public float AppearRange = 60f;

        [Tooltip("Between two strokes at his stump (s).")]
        [Min(0f)] public float LoopPause = 0.8f;

        [Tooltip("He notices anyone this near (m) ...")]
        [Min(0f)] public float SightRange = 6.5f;

        [Tooltip("... and this far to either side of where he looks (degrees). Behind that a blow finds him unprepared.")]
        [Range(0f, 180f)] public float SightAngle = 95f;

        [Tooltip("Nearer than this he notices anyone (m).")]
        [Min(0f)] public float BumpRange = 1f;

        [Tooltip("He turns round to whoever stays at his back this long (s).")]
        [Min(0f)] public float LingerTime = 5f;

        [Header("On the hunt")]
        [Tooltip("From noticing somebody to his first step at them (s).")]
        [Min(0f)] public float NoticePause = 0.6f;

        [Tooltip("Toward somebody (m/s).")]
        [Min(0f)] public float StalkSpeed = 3f;

        [Tooltip("He strikes from this near (m).")]
        [Min(0f)] public float StrikeRange = 1.9f;

        [Tooltip("After a stroke he goes round them for this long (s) ...")]
        [Min(0f)] public float CircleTime = 1.1f;

        [Tooltip("... or with three or four on their feet only this long: he goes on to the next of them (s) ...")]
        [Min(0f)] public float CircleTimeMany = 0.5f;

        [Tooltip("... this far away (m) ...")]
        [Min(0f)] public float CircleRadius = 2.9f;

        [Tooltip("... this fast (m/s).")]
        [Min(0f)] public float CircleSpeed = 2f;

        [Tooltip("Players this near take turns (m); further off he takes the nearest.")]
        [Min(0f)] public float TurnRange = 6f;

        [Tooltip("With nobody on his ground for this long he goes back to work (s).")]
        [Min(0f)] public float LoseTime = 1.2f;

        [Tooltip("Back to his stump (m/s).")]
        [Min(0f)] public float ReturnSpeed = 2.4f;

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

        [Tooltip("While he draws back he steps this far after somebody (m) ...")]
        [Min(0f)] public float DrawStep = 0.9f;

        [Tooltip("... but no nearer than this (m).")]
        [Min(0f)] public float StepStop = 1.35f;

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

        [Header("Parried, or struck unawares: out of his loop")]
        [Tooltip("How long he can do nothing (s).")]
        [Min(0f)] public float BrokenTime = 1.9f;

        [Tooltip("Take: thrown back until here (s) ...")]
        [Min(0f)] public float BreakFrom = 0.3667f;

        [Tooltip("... held until here (s), then he finds his grip again.")]
        [Min(0f)] public float BreakTo = 0.5333f;

        [Header("Beaten while his wood still stands")]
        [Tooltip("He is back at work so long after he has faded (s).")]
        [Min(0f)] public float ReturnTime = 4f;

        [Header("Walking")]
        [Tooltip("Takes: the speeds at which his feet don't slide, forward and sideways (m/s; Art/Blender/Claude/Greenwood/steps.py).")]
        [Min(0.1f)] public float StalkTakeSpeed = 2.4f;
        [Min(0.1f)] public float SideTakeSpeed = 1.7f;

        [Tooltip("From one take to the next (s).")]
        [Min(0f)] public float BlendTime = 0.14f;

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
