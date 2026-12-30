using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Clockhorn Ram's numbers. Lengths in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Clockhorn Ram Config", fileName = "ClockhornRam")]
    public sealed class RamConfig : ScriptableObject
    {
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 560f;

        [Tooltip("Added for a second player.")]
        [Min(0f)] public float PartnerHealth = 700f;

        [Tooltip("At each of these shares of its health it climbs the slope and the avalanche comes; after each it runs once more in a row.")]
        public float[] Stages = { 0.66f, 0.33f };

        [Header("Against one player")]
        [Tooltip("Its blows do this share of their damage.")]
        [Range(0f, 1f)] public float AloneDamage = 0.7f;

        [Header("What a blow does to it")]
        [Tooltip("Blows from within this angle of straight ahead only ring on its horns, unless it is open (degrees).")]
        [Range(0f, 180f)] public float FrontAngle = 58f;

        [Tooltip("What a blow on its flank does while it is on its guard, as a share.")]
        [Min(0f)] public float FlankShare = 0.6f;

        [Tooltip("What a blow does while its horns are stuck in a wall.")]
        [Min(0f)] public float JamShare = 1.4f;

        [Tooltip("After this much damage while it is on its guard it answers at once.")]
        [Min(1f)] public float Temper = 62f;

        [Header("On its feet, between attacks")]
        [Min(0f)] public float TrotSpeed = 6.5f;
        [Min(0f)] public float WalkSpeed = 2.6f;
        [Min(0f)] public float TurnSpeed = 170f;

        [Tooltip("It moves about for at least this long, whole and nearly beaten.")]
        [Min(0f)] public float StalkTime = 1.1f;
        [Min(0f)] public float StalkTimeLate = 0.45f;

        [Tooltip("After this long it attacks from wherever it is.")]
        [Min(0f)] public float StalkMost = 2.8f;

        [Tooltip("How far from its target it likes to be when it is about to run, and how near it still runs from.")]
        [Min(0f)] public float RunFrom = 9.5f;
        [Min(0f)] public float RunLeast = 5.5f;

        [Header("Run: its horns wind, then it charges as often as they clicked")]
        [Tooltip("From lowering its head to the first click, and from click to click. It starts one more of those after the last.")]
        [Min(0f)] public float FirstClick = 1f;
        [Min(0.05f)] public float ClickEvery = 0.3333f;
        [Range(1, 3)] public int MostRuns = 3;

        [Tooltip("So long before it starts it stops aiming.")]
        [Min(0f)] public float AimLock = 0.3f;
        [Min(0f)] public float AimTurn = 250f;

        [Tooltip("It aims where its target will be so much later, and this much more after each avalanche.")]
        [Min(0f)] public float Lead = 0.16f;
        [Min(0f)] public float LeadMore = 0.08f;
        [Min(0.1f)] public float RunSpeed = 17f;
        [Min(0f)] public float RunHalfWidth = 1.5f;

        [Tooltip("It begins to brake this far past its target.")]
        [Min(0f)] public float RunBeyond = 4.6f;
        [Min(0f)] public float RunShortest = 8f;
        [Min(0f)] public float RunDamage = 26f;
        [Min(0f)] public float RunKnockback = 15f;

        [Tooltip("Between two runs in a row: it brakes, swings round on its haunches and is off again.")]
        [Min(0.1f)] public float WheelTime = 0.78f;
        [Min(0f)] public float WheelTurn = 520f;
        [Min(0f)] public float WheelLock = 0.24f;

        [Tooltip("It slides this long to a stop.")]
        [Min(0.05f)] public float BrakeTime = 0.38f;

        [Tooltip("After its last run it stands and sways this long.")]
        [Min(0f)] public float SkidOpen = 2.1f;

        [Tooltip("With three or four on their feet it stands there so many times as long: the last of them has a way to come.")]
        [Min(1f)] public float ManyOpen = 1.2f;

        [Header("Several attacks in a row; how many, the difficulty says (BossChains)")]
        [Tooltip("Between two of them it comes at its target this fast.")]
        [Min(0f)] public float RowSpeed = 10f;

        [Tooltip("If nothing fits so long after an attack, the row is over (s). It rests as after a run then, and longer the more attacks there were.")]
        [Min(0f)] public float RowWait = 1.3f;

        [Header("A wall in its way: its horns stick")]
        [Min(0f)] public float JamOpen = 3.3f;

        [Tooltip("Afterwards it doesn't run at anyone behind a wall for this long.")]
        [Min(0f)] public float WaryTime = 9f;

        [Tooltip("The stones fly this far behind the wall.")]
        [Min(0f)] public float BurstRadius = 2.1f;
        [Min(0f)] public float BurstDamage = 12f;

        [Header("Sweep: its horns swing across before it and back. A parry of the way back fells it, one of the first only holds it off")]
        [Min(0f)] public float SweepReach = 4.9f;

        [Tooltip("To either side of straight ahead (degrees).")]
        [Range(0f, 170f)] public float SweepAngle = 82f;
        [Min(0f)] public float SweepDamage = 20f;
        [Min(0f)] public float SweepKnockback = 11f;

        [Tooltip("After a parry it lies on its knees this long.")]
        [Min(0f)] public float ReelOpen = 2.2f;

        [Tooltip("The glint on its horns shows this long before they can be parried.")]
        [Min(0f)] public float ParryCueTime = 0.5f;

        [Header("Stamp: both fore hooves, and a ring of snow to jump")]
        [Min(0f)] public float StampAhead = 1.4f;
        [Min(0f)] public float StampRadius = 3.4f;
        [Min(0f)] public float StampDamage = 24f;
        [Min(0f)] public float StampKnockback = 12f;

        [Tooltip("A player this near for this long draws it.")]
        [Min(0f)] public float CloseRange = 3.6f;
        [Min(0f)] public float CloseTime = 1.7f;

        [Header("Kick: for whoever is behind it")]
        [Min(0f)] public float KickReach = 5f;
        [Range(0f, 170f)] public float KickAngle = 52f;
        [Min(0f)] public float KickDamage = 22f;
        [Min(0f)] public float KickKnockback = 17f;

        [Tooltip("So long behind it, and it kicks.")]
        [Min(0f)] public float BehindTime = 0.45f;

        [Header("Rings of snow from its hooves")]
        [Min(0.1f)] public float RingSpeed = 8f;
        [Min(0f)] public float RingHalfWidth = 0.3f;

        [Tooltip("Feet this high are clear of them.")]
        [Min(0f)] public float RingHeight = 0.45f;
        [Min(0f)] public float RingReach = 15f;
        [Min(0f)] public float RingDamage = 12f;
        [Min(0f)] public float RingKnockback = 8f;

        [Header("Rocks its hooves shake loose. Their shade shows where they will land")]
        [Tooltip("With each stamp, and one more after each avalanche. Every other one falls near somebody. With three or four on their feet one more " +
            "for each beyond two, and one near each of those it is not after.")]
        [Min(0)] public int RocksPerStamp = 2;
        [Min(0.1f)] public float RockTime = 1.25f;
        [Min(0f)] public float RockEvery = 0.28f;
        [Min(0.1f)] public float RockRadius = 1.35f;
        [Min(0f)] public float RockDamage = 16f;
        [Min(0f)] public float RockKnockback = 9f;

        [Header("Boulders: they fall where a wall is missing no more than anywhere else, and stand as walls do")]
        [Tooltip("So long after a wall broke.")]
        [Min(0f)] public float BoulderWait = 4.5f;
        [Min(0.1f)] public float BoulderFall = 1.35f;
        [Min(0f)] public float BoulderEvery = 0.35f;
        [Min(0f)] public float BoulderDamage = 28f;
        [Min(0f)] public float BoulderKnockback = 12f;

        [Tooltip("How far a boulder keeps from the court's edge, from other boulders and walls, and from players.")]
        [Min(0f)] public float BoulderFromEdge = 4.6f;
        [Min(0f)] public float BouldersApart = 8f;
        [Min(0f)] public float BoulderFromPlayers = 3.4f;

        [Tooltip("It lies at most so far off east and west (degrees).")]
        [Range(0f, 45f)] public float BoulderTurn = 20f;

        [Header("The avalanche, which runs downhill")]
        [Tooltip("How many slides cross the court against two, the first time and the second.")]
        public int[] Slides = { 2, 3 };

        [Tooltip("So many fewer against one player.")]
        [Min(0)] public int FewerAlone = 1;

        [Tooltip("From its leap up the slope to the first of them, and from one to the next.")]
        [Min(0f)] public float SlideWarning = 2.4f;
        [Min(0f)] public float SlideEvery = 3.1f;
        [Min(0.1f)] public float SlideSpeed = 11f;
        [Min(0.1f)] public float SlideDepth = 2.6f;
        [Min(0f)] public float SlideDamage = 30f;
        [Min(0f)] public float SlideKnockback = 12f;

        [Tooltip("How far behind a wall, and how far in from its ends, the snow misses a player.")]
        [Min(0f)] public float LeeDepth = 3.2f;
        [Min(0f)] public float LeeMargin = 0.25f;

        [Header("Up the slope and down again")]
        [Min(0.1f)] public float LeaveSpeed = 12f;
        [Min(0.1f)] public float LeapTime = 1f;
        [Min(0f)] public float LeapHeight = 4f;
        [Min(0f)] public float LandRadius = 3.6f;
        [Min(0f)] public float LandDamage = 26f;

        [Header("Its body")]
        [Tooltip("Nobody can stand nearer to its middle line, from its hips to its chest.")]
        [Min(0f)] public float BodyRadius = 1.05f;
        [Min(0f)] public float BodyFront = 2.1f;
        [Min(0f)] public float BodyBack = 2f;

        [Tooltip("From its middle to its brow.")]
        [Min(0f)] public float HornReach = 3f;

        [Tooltip("Its middle stays this far from the court's edge.")]
        [Min(0f)] public float EdgeKeep = 3.1f;
    }
}
