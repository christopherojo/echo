using UnityEngine;

namespace Echo.Training
{
    /// <summary>All numbers of the training ground: what mends and when, the drills, the obstacle course and the ring.</summary>
    [CreateAssetMenu(menuName = "Echo/Training Course", fileName = "TrainingCourse")]
    public sealed class TrainingCourseConfig : ScriptableObject
    {
        [Header("What is struck and mends")]
        [Tooltip("So long does something struck or broken stay that way (s).")]
        [Min(0.2f)] public float MendAfter = 3.5f;

        [Tooltip("Nothing solid grows back while somebody stands this near to it (m).")]
        [Min(0f)] public float MendRoom = 1.5f;

        [Tooltip("A jar with life or a flask in it is there again after this long (s).")]
        [Min(0.5f)] public float GiftAfter = 12f;

        [Tooltip("One with an echo in it sooner: without an echo nobody can try the echo places (s).")]
        [Min(0.5f)] public float EchoGiftAfter = 5f;

        [Tooltip("Drops of life out of one jar.")]
        [Min(1)] public int LifeDrops = 3;

        [Tooltip("The sign of a place is shown to whoever comes this near (m).")]
        [Min(1f)] public float SignReach = 4.5f;

        [Header("What hurts a little")]
        [Tooltip("Health a practice blow costs. It never takes the last of it.")]
        [Min(0f)] public float PracticeDamage = 6f;
        [Min(0f)] public float PracticeKnockback = 4f;

        [Header("Leaps: the quick row")]
        [Tooltip("From one target of the row to the next there is this long (s); one more target than numbers. The last also wants a blow out of a roll.")]
        public float[] RowWindows = { 1.5f, 1.2f, 1f, 0.85f };

        [Tooltip("After the last one it rests this long (s).")]
        [Min(0f)] public float RowRest = 2f;

        [Header("Echo")]
        [Tooltip("A disc goes on ringing this long (s): in that time the other one has to be struck.")]
        [Min(0.1f)] public float DiscRings = 1.6f;

        [Tooltip("The gate stays open this long, then shuts again (s).")]
        [Min(0.5f)] public float GateStaysOpen = 5f;

        [Tooltip("The shell stays open this long after somebody has stepped off its plate (s).")]
        [Min(0f)] public float ShellGrace = 0.15f;

        [Header("Timing: the sparring partners")]
        [Tooltip("Who stands this near to the middle of a mat practises there (m).")]
        [Min(1f)] public float MatReach = 2.8f;

        [Tooltip("From the first movement of the blade to the blow, for the three speeds (s). Never less than 0.55: the sign needs its time.")]
        public float[] ParryWindups = { 1.15f, 0.85f, 0.62f };

        [Tooltip("Between two blows, for the three speeds (s).")]
        public float[] ParryPauses = { 0.85f, 0.6f, 0.45f };

        [Tooltip("So many in a row are a good streak: that many lamps there are.")]
        [Range(1, 5)] public int GoodStreak = 3;

        [Header("Timing: the beam and the arrows")]
        [Tooltip("The practice beam turns this fast (degrees/s), faster by this much with each jump in a row, and never faster than this.")]
        [Min(1f)] public float BeamTurns = 80f;
        [Min(0f)] public float BeamQuickens = 8f;
        [Min(1f)] public float BeamFastest = 170f;

        [Tooltip("Whoever has their feet this high over the ground is over the beam (m).")]
        [Min(0.1f)] public float BeamHeight = 0.45f;

        [Tooltip("Half as wide as the beam strikes (m).")]
        [Min(0.05f)] public float BeamHalfWidth = 0.24f;

        [Min(1f)] public float ArrowSpeed = 15f;

        [Tooltip("Over the ground (m).")]
        [Min(0.1f)] public float ArrowHeight = 1.2f;

        [Tooltip("Whoever has their feet higher than this is over the arrows (m).")]
        [Min(0.1f)] public float ArrowClear = 1.25f;

        [Tooltip("The string goes back for this long (s); then they fly.")]
        [Min(0.45f)] public float ArrowDraw = 0.75f;

        [Tooltip("The bows shoot only while somebody is in their lane or this near to it (m).")]
        [Min(0f)] public float ArrowHeed = 2f;

        [Tooltip("How loud the bows are.")]
        [Range(0f, 1f)] public float ArrowVolume = 0.28f;

        [Tooltip("Between two flights at the practice place (s).")]
        [Min(0f)] public float ArrowRest = 0.9f;

        [Header("The obstacle course")]
        [Tooltip("The same in the arrow lane of the course (s).")]
        [Min(0f)] public float CourseArrowRest = 0.35f;

        [Tooltip("How fast each beam on the course turns (degrees/s); a minus sign is the other way round.")]
        public float[] CourseBeams = { 78f, -52f };

        [Tooltip("A sinking stone holds this long under somebody (s), then goes down for this long (s), stays under (s) and comes up again (s).")]
        [Min(0f)] public float StoneHolds = 0.9f;
        [Min(0.05f)] public float StoneSinks = 0.7f;
        [Min(0f)] public float StoneUnder = 1.4f;
        [Min(0.05f)] public float StoneRises = 0.7f;

        [Tooltip("So long do the stones stay up that the gong calls (s).")]
        [Min(1f)] public float GongHolds = 9f;

        [Tooltip("The raft that an echo sends off waits this long (s), crosses in this time (s), and rests over there (s) before it comes back.")]
        [Min(0f)] public float RaftWaits = 0.45f;
        [Min(0.2f)] public float RaftCrosses = 2.1f;
        [Min(0f)] public float RaftRests = 2.2f;

        [Tooltip("The one that goes to and fro by itself: each way (s), and at each end (s).")]
        [Min(0.2f)] public float ShuttleCrosses = 1.9f;
        [Min(0f)] public float ShuttleRests = 0.6f;

        [Tooltip("Who runs the course and drops further than this in one go has fallen (m).")]
        [Min(0.5f)] public float FallsFrom = 2.2f;

        [Tooltip("Whoever has fallen is put back after this long (s).")]
        [Min(0f)] public float BackAfter = 0.6f;

        [Tooltip("A place on the course is reached this near to it (m).")]
        [Min(0.5f)] public float PlaceReach = 4.2f;

        [Tooltip("Whoever is further than this from the course (m) for this long (s) has given up.")]
        [Min(1f)] public float StrayFrom = 15f;
        [Min(0f)] public float StrayTime = 4f;

        [Tooltip("How long a finished time stays on the screen (s).")]
        [Min(0f)] public float ClockStays = 8f;

        [Header("The ring")]
        [Tooltip("Never more foes at once than this, a boss counted with them.")]
        [Range(1, 5)] public int MostFoes = 5;

        [Tooltip("A boss takes the room of so many of them.")]
        [Range(1, 5)] public int BossRoom = 3;

        [Tooltip("Of those that strike from afar never more than this at once.")]
        [Min(0)] public int MostShooters = 2;

        [Tooltip("They come on a circle of this radius (m), and not within this far of anybody (m).")]
        [Min(1f)] public float SpawnRadius = 9f;
        [Min(0f)] public float SpawnClearance = 6f;

        [Tooltip("How far from its middle the ring ends (m). While a boss is there mist shuts it, and whoever stands no more than this far outside is taken in.")]
        [Min(5f)] public float RingRadius = 14f;
        [Min(0f)] public float MistCatches = 2.5f;

        [Tooltip("With nobody on their feet this near to the middle of the ring (m), or in the ring itself if a boss is there, for this long (s) everything in it goes.")]
        [Min(5f)] public float RingLeftFrom = 26f;
        [Min(0f)] public float RingLeftFor = 5f;
    }
}
