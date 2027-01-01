using UnityEngine;

namespace Echo.Mile
{
    /// <summary>Everything that can be tuned on the Tangled Mile: its four lessons, the fights in the court, and the course with its medals.</summary>
    [CreateAssetMenu(menuName = "Echo/Tangled Mile Config", fileName = "TangledMile")]
    public sealed class TangledMileConfig : ScriptableObject
    {
        [Header("Lessons")]
        [Tooltip("So near to a lesson's spring the move is theirs (m).")]
        [Min(0.5f)] public float SpringOpens = 3.4f;

        [Tooltip("So near to a lesson its sign hangs at the top of the picture (m).")]
        [Min(1f)] public float SignReach = 9f;

        [Tooltip("With a partner each of the first two goes over by themselves. So long after the first the way opens in any case (s).")]
        [Min(0f)] public float WaitsForPartner = 25f;

        [Tooltip("What a lesson's blow costs at most; nobody dies of one (health).")]
        [Min(0f)] public float LessonDamage = 10f;

        [Header("Snatchers")]
        [Tooltip("From the step between the roots to their first snap (s). They tremble as soon as somebody is near.")]
        [Min(0.05f)] public float SnapsAfter = 0.24f;

        [Tooltip("From the first snap to the second (s); a roll lasts 0.42.")]
        [Min(0.05f)] public float SnapsAgainAfter = 0.2f;
        [Min(0f)] public float SnatcherRests = 0.5f;

        [Tooltip("So long do they hold on to an echo (s).")]
        [Min(0.5f)] public float HoldsEcho = 4f;

        [Tooltip("How fast whoever is bitten is thrown back (m/s).")]
        [Min(0f)] public float SnapThrows = 11f;

        [Tooltip("They tremble when somebody is so near (m).")]
        [Min(1f)] public float TremblesFrom = 6f;

        [Tooltip("The ones on the course snap once, and a roll goes under them: from the step between them to the snap (s).")]
        [Min(0.05f)] public float CourseSnapsAfter = 0.14f;
        [Min(0f)] public float CourseSnatcherRests = 0.7f;
        [Min(0f)] public float CourseSnapThrows = 7f;

        [Header("Knot")]
        [Tooltip("The one on the course: so many light blows cut it, a heavy one counts as three. A blade an echo has struck breaks it at once.")]
        [Min(1f)] public float CourseKnotTough = 9f;

        [Tooltip("It has grown again so long after it broke (s).")]
        [Min(0.5f)] public float CourseKnotGrows = 5f;

        [Header("Two hammers")]
        [Tooltip("From their first move to the blow (s): time to call the guard and then to parry.")]
        [Min(0.8f)] public float HammersRaise = 1.5f;

        [Tooltip("After a blow that wasn't held (s).")]
        [Min(0f)] public float HammersRest = 1.1f;
        [Min(0f)] public float HammerThrows = 9f;

        [Header("Court")]
        [Tooltip("Between the first fight and the second (s).")]
        [Min(0f)] public float CourtBreath = 2.5f;

        [Tooltip("As long as its light burns its bearer mends so much (health each second).")]
        [Min(0f)] public float LightMends = 7f;

        [Header("Falls")]
        [Tooltip("On the course somebody has fallen once they are so far under the road they last stood on (m). Less than the 7 m after which the mountain's edges count it, for those hurt.")]
        [Range(2f, 5f)] public float FallsBelow = 4f;

        [Tooltip("Elsewhere: from under the road until they are back on it (s).")]
        [Min(0f)] public float BackAfter = 0.25f;

        [Header("Course: start")]
        [Tooltip("From one lamp to the next, and from the last to the start (s).")]
        [Min(0.1f)] public float LampEvery = 0.75f;

        [Tooltip("The gate drops and comes up again in this time (s).")]
        [Min(0.05f)] public float GateDrops = 0.25f;

        [Header("Course: on the way")]
        [Tooltip("So near to a place it counts as reached (m).")]
        [Min(0.5f)] public float PlaceReach = 3.2f;

        [Tooltip("So many places in a row may be jumped over.")]
        [Min(0)] public int PlacesMissed = 2;

        [Tooltip("A run ends by itself when somebody is so far from the way for so long (m, s).")]
        [Min(1f)] public float StrayFrom = 26f;
        [Min(0f)] public float StrayTime = 8f;

        [Tooltip("After so long a run is over, wherever they are (s).")]
        [Min(60f)] public float LongestRun = 150f;

        [Header("Course: medals")]
        [Min(1f)] public float Bronze = 50f;
        [Min(1f)] public float Silver = 40f;
        [Min(1f)] public float Gold = 33f;

        [Tooltip("After so many runs that missed bronze, bronze grows with each run.")]
        [Min(1)] public int BronzePatience = 3;

        [Tooltip("By so much each time, and never by more than the second (share).")]
        [Range(0f, 1f)] public float BronzeGrows = 0.08f;
        [Range(0f, 1f)] public float BronzeGrowsMost = 0.4f;

        [Header("Course: after the bell")]
        [Tooltip("Down the slide of roots, and up again once the gate is open (s).")]
        [Min(0.5f)] public float SlideTime = 3f;

        [Tooltip("The wreath hangs over the head of whoever was first for so long (s).")]
        [Min(0f)] public float WreathStays = 20f;

        [Header("Course: beat")]
        [Tooltip("Before the player's own music volume (share). The stage's piece plays at 0.42.")]
        [Range(0f, 1f)] public float BeatVolume = 0.5f;

        [Header("Courier")]
        [Tooltip("The courier of the hollow runs again so long after the last time, as long as nobody is over the gap (s).")]
        [Min(1f)] public float CourierAgainAfter = 7f;
        [Range(0f, 1f)] public float CourierShows = 0.85f;

        public MedalTimes Medals() => new MedalTimes(Bronze, Silver, Gold, BronzePatience, BronzeGrows, BronzeGrowsMost);
    }
}
