using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Belfry Stag's numbers. Lengths in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Belfry Stag Config", fileName = "BelfryStag")]
    public sealed class StagConfig : ScriptableObject
    {
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 600f;

        [Tooltip("Added for a second player.")]
        [Min(0f)] public float PartnerHealth = 500f;

        [Tooltip("At each of these shares of its health it goes to the middle and rings its bells: the wood comes down, the posts stand again, and from then on it does more at once.")]
        public float[] Stages = { 0.68f, 0.34f };

        [Header("Against one player")]
        [Tooltip("Its blows do this share of their damage.")]
        [Range(0f, 1f)] public float AloneDamage = 0.7f;

        [Header("What a blow does to it, as a share, while it is on its guard")]
        [Tooltip("From within this angle of straight ahead its rack takes the blow (degrees).")]
        [Range(0f, 180f)] public float FrontAngle = 50f;
        [Min(0f)] public float FrontShare = 0f;

        [Tooltip("On the star in its flank: this far from straight aside at most (degrees).")]
        [Range(0f, 90f)] public float FlankAngle = 42f;
        [Min(0f)] public float FlankShare = 0.7f;
        [Min(0f)] public float ElsewhereShare = 0.45f;

        [Tooltip("While its rack is caught in a post, on the star and elsewhere.")]
        [Min(0f)] public float SnagFlankShare = 1.6f;
        [Min(0f)] public float SnagShare = 1.2f;

        [Tooltip("After this much damage while it is on its guard it answers at once.")]
        [Min(1f)] public float Temper = 58f;

        [Header("On its feet, between attacks")]
        [Min(0f)] public float TrotSpeed = 7.4f;
        [Min(0f)] public float WalkSpeed = 2.6f;
        [Min(0f)] public float TurnSpeed = 190f;

        [Tooltip("It moves about for at least this long, whole and nearly beaten.")]
        [Min(0f)] public float StalkTime = 0.75f;
        [Min(0f)] public float StalkTimeLate = 0.2f;

        [Tooltip("After this long it attacks from wherever it is.")]
        [Min(0f)] public float StalkMost = 2.4f;

        [Tooltip("How far from its target it likes to be when it is about to run, and how near it still runs from.")]
        [Min(0f)] public float RunFrom = 9.5f;
        [Min(0f)] public float RunLeast = 5.5f;

        [Header("Run: it scrapes, its rack comes down, and it goes where it points")]
        [Tooltip("From its first scrape to its first step, and before another run in a row.")]
        [Min(0.1f)] public float ScrapeTime = 1.2f;
        [Min(0.1f)] public float TurnTime = 1f;

        [Tooltip("The same two once both peals are over; in between, something in between.")]
        [Min(0.1f)] public float ScrapeTimeLate = 0.95f;
        [Min(0.1f)] public float TurnTimeLate = 0.85f;

        [Tooltip("So long before it starts its line is fixed.")]
        [Min(0f)] public float AimLock = 0.4f;
        [Min(0f)] public float AimTurn = 260f;

        [Tooltip("It aims where its target will be so much later, and this much more after each peal.")]
        [Min(0f)] public float Lead = 0.18f;
        [Min(0f)] public float LeadMore = 0.1f;
        [Min(0.1f)] public float RunSpeed = 19f;
        [Min(0f)] public float RunHalfWidth = 1.5f;

        [Tooltip("It begins to brake this far past its target.")]
        [Min(0f)] public float RunBeyond = 5f;
        [Min(0f)] public float RunShortest = 8f;
        [Min(0f)] public float RunDamage = 28f;
        [Min(0f)] public float RunKnockback = 15f;

        [Tooltip("How often in a row, before the first peal, after it and after the second: against two, and against one.")]
        public int[] Runs = { 1, 2, 3 };
        public int[] RunsAlone = { 1, 1, 2 };
        [Min(0.05f)] public float BrakeTime = 0.36f;

        [Tooltip("After its last run it stands and blows this long. A short opening.")]
        [Min(0f)] public float BrakeOpen = 1.5f;
        [Min(0f)] public float BrakeOpenLate = 1.25f;

        [Tooltip("With three or four on their feet it stands and blows, and needs to get up after its last leap, so many times as long: the last of " +
            "them has a way to come.")]
        [Min(1f)] public float ManyOpen = 1.3f;

        [Header("Chains: one thing goes straight into the next, not every time and never twice running, and only out of an attack that has no row of its own (below)")]
        [Tooltip("After so many peals: against two, and against one. Whoever has slipped behind it during a swing is kicked at once. After its last run it sometimes swings round and comes once more before it stands and blows.")]
        [Min(0)] public int ChainsFrom = 1;
        [Min(0)] public int ChainsFromAlone = 2;

        [Tooltip("From the end of what should have been its last run to that one. A swing that nobody parried goes into a run the same way after its last peal.")]
        [Min(0.5f)] public float BackTime = 0.78f;

        [Tooltip("How likely, when it wasn't so the last time.")]
        [Range(0f, 1f)] public float ChainChance = 0.65f;

        [Header("Several attacks in a row; how many, the difficulty says (BossChains)")]
        [Tooltip("Between two of them it comes round to its target this fast (degrees a second).")]
        [Min(0f)] public float RowTurn = 460f;

        [Tooltip("If nothing fits so long after an attack, the row is over (s). It stands and blows as after a run then, and longer the more attacks there were.")]
        [Min(0f)] public float RowWait = 1.2f;

        [Header("A post in its way: its rack is caught. A long opening")]
        [Min(0f)] public float SnagOpen = 4f;

        [Tooltip("Afterwards it runs at nobody behind a post for this long.")]
        [Min(0f)] public float WaryTime = 7f;

        [Header("A planted echo's sword rings in its bells: it runs at that as at a player, and also with a post in its way")]
        [Tooltip("It hears a stroke from at least this far off (nearer by its own bells are louder), and still goes for it so long afterwards (s).")]
        [Min(0f)] public float BaitLeast = 5f;
        [Min(0f)] public float BaitHeard = 2f;

        [Tooltip("With nobody there it stands and looks about for so long; if a post has caught it, so long: shorter than when a player leads it there (s).")]
        [Min(0f)] public float BaitOpen = 2f;
        [Min(0f)] public float BaitSnag = 2.5f;

        [Tooltip("Afterwards it listens to no echo for so long, and for so much longer after each time (s).")]
        [Min(0f)] public float BaitRest = 16f;
        [Min(0f)] public float BaitRestMore = 8f;

        [Header("After its first peal an echo runs each run again")]
        [Min(0f)] public float EchoDelay = 1f;
        [Min(0f)] public float EchoHalfWidth = 1.1f;
        [Min(0f)] public float EchoDamage = 20f;

        [Header("Rake: its rack swings across before it, later and against two back again. A parry of the last swing fells it, one of the first only holds it off")]
        [Min(0f)] public float RakeReach = 5.6f;

        [Tooltip("To either side of straight ahead (degrees).")]
        [Range(0f, 170f)] public float RakeAngle = 88f;

        [Tooltip("While it gathers itself it comes on this fast.")]
        [Min(0f)] public float RakeStep = 4f;
        [Min(0f)] public float RakeDamage = 21f;
        [Min(0f)] public float RakeKnockback = 11f;
        [Min(0f)] public float ReelOpen = 2.3f;

        [Tooltip("The glint on its rack shows this long before it can be parried.")]
        [Min(0f)] public float ParryCueTime = 0.5f;

        [Header("Slam: both fore hooves, and boughs come down on everybody")]
        [Min(0f)] public float SlamAhead = 1.6f;
        [Min(0f)] public float SlamRadius = 3.4f;
        [Min(0f)] public float SlamDamage = 24f;
        [Min(0f)] public float SlamKnockback = 12f;

        [Tooltip("How many boughs for each player, before the first peal, after it and after the second, and how soon one after the other.")]
        public int[] Boughs = { 3, 4, 5 };
        [Min(0.05f)] public float BoughEvery = 0.4f;

        [Header("Boughs")]
        [Tooltip("The shade shows and grows for this long before one lands.")]
        [Min(0.1f)] public float FallTime = 1f;
        [Min(0f)] public float BoughRadius = 1.65f;
        [Min(0f)] public float BoughDamage = 18f;
        [Min(0f)] public float BoughKnockback = 8f;

        [Tooltip("It lies there this long. Nobody is stopped by it.")]
        [Min(0f)] public float BoughLies = 0.7f;

        [Header("Stomp: each fore hoof splits the floor toward somebody")]
        [Tooltip("The first root breaks through this far from the hoof, the next this much further, and so fast it goes on.")]
        [Min(0f)] public float RootFirst = 1.6f;
        [Min(0.2f)] public float RootStep = 1.45f;
        [Min(1f)] public float RootSpeed = 14f;

        [Tooltip("The floor heaves for this long before each.")]
        [Min(0f)] public float RootWarning = 0.24f;
        [Min(0f)] public float RootRadius = 0.95f;
        [Min(0f)] public float RootDamage = 19f;
        [Min(0f)] public float RootKnockback = 9f;
        [Min(0f)] public float RootStands = 0.8f;

        [Tooltip("After the first peal two more lines at this angle to either side (degrees).")]
        [Range(0f, 90f)] public float RootFan = 26f;

        [Header("Leap: down onto somebody, later twice in a row")]
        [Min(0.1f)] public float LeapTime = 0.95f;
        [Min(0f)] public float LeapHeight = 4.4f;
        [Min(0f)] public float LandRadius = 3.2f;
        [Min(0f)] public float LandDamage = 25f;

        [Tooltip("After the last it needs so long to get up.")]
        [Min(0f)] public float LandOpen = 1f;
        [Min(0f)] public float LandOpenLate = 0.8f;

        [Header("Toss: its rack comes up from below, for whoever plunges at it")]
        [Min(0f)] public float TossReach = 4.8f;
        [Min(0f)] public float TossDamage = 24f;
        [Min(0f)] public float TossKnockback = 14f;
        [Min(0f)] public float TossRest = 1.2f;

        [Header("Kick: for whoever is behind it")]
        [Min(0f)] public float KickReach = 5f;
        [Range(0f, 170f)] public float KickAngle = 42f;
        [Min(0f)] public float KickDamage = 22f;
        [Min(0f)] public float KickKnockback = 17f;
        [Min(0f)] public float BehindTime = 0.55f;

        [Tooltip("Not again for this long, unless somebody cuts at it from there.")]
        [Min(0f)] public float KickRest = 4f;

        [Header("Whoever stays close")]
        [Min(0f)] public float CloseRange = 3.6f;
        [Min(0f)] public float CloseTime = 1.4f;

        [Header("Peal: from the middle, with all its bells")]
        [Min(0.1f)] public float GatherSpeed = 11f;

        [Tooltip("How often the wood comes down in strips, the first time and the second.")]
        public int[] Waves = { 3, 4 };
        [Min(0.1f)] public float WaveEvery = 1.7f;

        [Tooltip("From the middle of one strip to the middle of the next, and from bough to bough along it.")]
        [Min(1f)] public float StripEvery = 6.8f;
        [Min(0.5f)] public float StripStep = 3f;

        [Header("Its body")]
        [Tooltip("Nobody can stand nearer to its middle line, from its hips to its chest.")]
        [Min(0f)] public float BodyRadius = 0.85f;
        [Min(0f)] public float BodyFront = 1.6f;
        [Min(0f)] public float BodyBack = 1.4f;

        [Tooltip("From its middle to the middle of its lowered rack.")]
        [Min(0f)] public float RackReach = 3.6f;

        [Tooltip("Its middle stays this far from the court's edge.")]
        [Min(0f)] public float EdgeKeep = 2.4f;
    }
}
