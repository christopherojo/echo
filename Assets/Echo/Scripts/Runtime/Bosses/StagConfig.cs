using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Belfry Stag's numbers. Lengths in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Belfry Stag Config", fileName = "BelfryStag")]
    public sealed class StagConfig : ScriptableObject
    {
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 760f;

        [Tooltip("Added for a second player.")]
        [Min(0f)] public float PartnerHealth = 640f;

        [Tooltip("At each of these shares of its health it goes to the middle and rings its bells: the wood comes down, the posts stand again, and from then on it does more at once.")]
        public float[] Stages = { 0.68f, 0.34f };

        [Tooltip("One opening costs it so much of its whole health at the most (share). Then it tears itself loose.")]
        [Range(0.05f, 1f)] public float OpenMost = 0.3f;

        [Tooltip("Then what is left of that opening runs so many times as fast.")]
        [Min(1f)] public float LooseSpeed = 3.5f;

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
        [Min(1f)] public float Temper = 44f;

        [Header("What an echo of a player does to it")]
        [Tooltip("Rack and bells don't hold one off: on its guard at least this share of such a blow counts, from wherever it comes.")]
        [Min(0f)] public float EchoShare = 0.7f;

        [Tooltip("In a run and in a leap hardly a sword gets at it, but an echo does. This share counts, and it leaves twice as many splinters.")]
        [Min(0f)] public float EchoMeetsShare = 1f;

        [Header("On its feet, between attacks")]
        [Min(0f)] public float TrotSpeed = 8f;
        [Min(0f)] public float WalkSpeed = 2.6f;
        [Min(0f)] public float TurnSpeed = 190f;

        [Tooltip("It moves about for at least this long, whole and nearly beaten.")]
        [Min(0f)] public float StalkTime = 0.6f;
        [Min(0f)] public float StalkTimeLate = 0.1f;

        [Tooltip("After this long it attacks from wherever it is.")]
        [Min(0f)] public float StalkMost = 1.9f;

        [Tooltip("How far from its target it likes to be when it is about to run, and how near it still runs from.")]
        [Min(0f)] public float RunFrom = 9.5f;
        [Min(0f)] public float RunLeast = 5.5f;

        [Header("Run: it scrapes, its rack comes down, and it goes where it points")]
        [Tooltip("From its first scrape to its first step, and before another run in a row.")]
        [Min(0.1f)] public float ScrapeTime = 1.2f;
        [Min(0.1f)] public float TurnTime = 1f;

        [Tooltip("The same two once both peals are over; in between, something in between.")]
        [Min(0.1f)] public float ScrapeTimeLate = 0.88f;
        [Min(0.1f)] public float TurnTimeLate = 0.78f;

        [Tooltip("So long before it starts its line is fixed.")]
        [Min(0f)] public float AimLock = 0.4f;
        [Min(0f)] public float AimTurn = 260f;

        [Tooltip("It aims where its target will be so much later, and this much more after each peal.")]
        [Min(0f)] public float Lead = 0.18f;
        [Min(0f)] public float LeadMore = 0.1f;
        [Min(0.1f)] public float RunSpeed = 19f;

        [Tooltip("What its lowered rack strikes, as it is drawn: so far to each side, and so far ahead of its middle.")]
        [Min(0f)] public float RunHalfWidth = 1.9f;
        [Min(0f)] public float RunReach = 5.2f;

        [Tooltip("As it slides to a stop its rack is up again and only its chest strikes: so far to each side, and ahead of its middle.")]
        [Min(0f)] public float SlideHalfWidth = 1.2f;
        [Min(0f)] public float SlideReach = 2.2f;

        [Tooltip("It begins to brake this far past its target.")]
        [Min(0f)] public float RunBeyond = 5f;
        [Min(0f)] public float RunShortest = 8f;
        [Min(0f)] public float RunDamage = 28f;
        [Min(0f)] public float RunKnockback = 15f;

        [Tooltip("How often in a row, before the first peal, after it and after the second: against two, and against one.")]
        public int[] Runs = { 1, 2, 3 };
        public int[] RunsAlone = { 1, 2, 2 };
        [Min(0.05f)] public float BrakeTime = 0.36f;

        [Tooltip("After its last run it stands and blows this long. A short opening.")]
        [Min(0f)] public float BrakeOpen = 1.35f;
        [Min(0f)] public float BrakeOpenLate = 1.05f;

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
        [Min(0f)] public float SnagOpen = 3.6f;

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

        [Header("After its first peal an echo runs each run again. It forms where that run began, and is seen all the time")]
        [Min(0.6f)] public float EchoDelay = 1f;
        [Min(0f)] public float EchoHalfWidth = 1.7f;
        [Min(0f)] public float EchoDamage = 20f;

        [Header("Both run at once: out of the peal its echo stays where it rang, and later one stands where it ran before")]
        [Tooltip("After so many runs with only the one that repeats them, the next is one of these, after its first peal and after its second.")]
        public int[] PairAfter = { 3, 2 };

        [Tooltip("From the moment the stag strikes to the moment its echo does (s): never both at once.")]
        [Min(0.45f)] public float PairBeat = 0.6f;

        [Tooltip("An echo that would strike somebody within this time of the stag's own blow at them waits before it sets off (s).")]
        [Min(0f)] public float EchoApart = 0.4f;

        [Tooltip("It stands at least this far from whomever it is for.")]
        [Min(0f)] public float PairLeast = 6f;

        [Tooltip("If the stag is held up and never runs, its echo runs by itself after so long (s).")]
        [Min(0.6f)] public float EchoPatience = 4.5f;

        [Header("A rake that nobody parried: its echo swings once more where it stood, after its first peal, every other time")]
        [Tooltip("It stands there this long before its rack draws back (s).")]
        [Min(0f)] public float EchoRakeDelay = 0.3f;

        [Header("Rake: its rack swings across before it, later and against two back again. A parry of the last swing fells it, one of the first only holds it off")]
        [Min(0f)] public float RakeReach = 5.6f;

        [Tooltip("To either side of straight ahead (degrees).")]
        [Range(1f, 170f)] public float RakeAngle = 76f;

        [Tooltip("Its head goes down this far while it swings, so that the rack goes through people and not over them (degrees). Only for the eye.")]
        [Range(0f, 45f)] public float RakeBow = 20f;

        [Tooltip("While it gathers itself it comes on this fast.")]
        [Min(0f)] public float RakeStep = 4f;
        [Min(0f)] public float RakeDamage = 21f;
        [Min(0f)] public float RakeKnockback = 11f;
        [Min(0f)] public float ReelOpen = 2f;

        [Tooltip("The glint on its rack shows this long before it can be parried.")]
        [Min(0f)] public float ParryCueTime = 0.5f;

        [Tooltip("After its first peal so many of its rakes are held back, its rack drawn at its side, and for so long (s).")]
        [Range(0f, 1f)] public float HoldChance = 0.25f;
        [Min(0f)] public float HoldTime = 0.4f;

        [Tooltip("After its first peal the second swing sometimes doesn't come: its rack goes into the earth instead, and thorns close round somebody. How often, but never twice running.")]
        [Range(0f, 1f)] public float DigChance = 0.4f;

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

        [Header("Its thorns")]
        [Tooltip("So far from the middle of one bramble one is torn. Nobody is torn again for so long (s).")]
        [Min(0.1f)] public float ThornRadius = 0.8f;
        [Min(0f)] public float ThornSore = 0.9f;
        [Min(0f)] public float ThornDamage = 17f;
        [Min(0f)] public float ThornKnockback = 9f;

        [Header("Sow: its rack rips the earth open, and a furrow of thorns runs after whoever is far off. One can jump over it")]
        [Tooltip("Only for somebody at least this far away.")]
        [Min(0f)] public float SowLeast = 6f;
        [Min(0.1f)] public float FurrowSpeed = 10f;

        [Tooltip("It turns after them this fast (degrees a second), and runs for so long (s).")]
        [Min(0f)] public float FurrowTurn = 80f;
        [Min(0f)] public float FurrowTime = 2.6f;
        [Min(0.2f)] public float FurrowStep = 0.95f;

        [Tooltip("The earth heaves for so long before each bramble, and that stands for so long (s).")]
        [Min(0f)] public float FurrowWarning = 0.35f;
        [Min(0f)] public float FurrowStands = 1.1f;
        [Min(0f)] public float FurrowTall = 0.95f;

        [Header("Snare: its rack goes into the earth, and thorns close round somebody. A gap stays, for a while")]
        [Tooltip("From so many peals on.")]
        [Min(0)] public int SnareFrom = 1;
        [Min(1f)] public float SnareRadius = 2.9f;
        [Range(30f, 180f)] public float SnareGap = 80f;

        [Tooltip("The ring closes round the place where they will be so much later (s).")]
        [Min(0f)] public float SnareLead = 0.4f;

        [Tooltip("The earth heaves for so long; from the first bramble to the last by the gap it takes so long; and so long after that thorns come up inside, and stand (s).")]
        [Min(0.6f)] public float SnareWarning = 0.6f;
        [Min(0f)] public float SnareCloses = 0.7f;
        [Min(0.6f)] public float SnareFills = 0.9f;
        [Min(0f)] public float SnareStands = 0.9f;

        [Tooltip("Too high to jump. A heavy blow cuts through.")]
        [Min(0f)] public float SnareTall = 1.9f;

        [Header("Hedge: the last run of a row leaves thorns standing where it went")]
        [Tooltip("So many at once: before its first peal, after it and after the second.")]
        public int[] Hedges = { 0, 0, 2 };

        [Tooltip("The earth heaves for so long behind it, and the hedge stands for so long (s).")]
        [Min(0.6f)] public float HedgeWarning = 0.6f;
        [Min(0f)] public float HedgeStands = 8f;
        [Min(0f)] public float HedgeTall = 1.9f;
        [Min(0.2f)] public float HedgeStep = 0.9f;

        [Tooltip("It always leaves this much room along the court's edge and beside each post: there is a way round it everywhere.")]
        [Min(0f)] public float HedgeKeep = 3.2f;
        [Min(0f)] public float HedgeFromPosts = 1.6f;

        [Tooltip("A heavy blow cuts it open this far to each side.")]
        [Min(0f)] public float HedgeCut = 1.7f;

        [Header("Thorns round itself, with a slam at whoever clings to its side")]
        [Tooltip("Two rows, this far from its middle, from this angle on, all round its back (degrees from straight ahead).")]
        [Min(0f)] public float GuardNear = 2.2f;
        [Min(0f)] public float GuardFar = 3.5f;
        [Range(0f, 180f)] public float GuardFrom = 75f;

        [Tooltip("The earth heaves for so long until its hooves come down, and they stand for so long (s).")]
        [Min(0.6f)] public float GuardWarning = 0.6f;
        [Min(0f)] public float GuardStands = 0.8f;

        [Header("Leap: down onto somebody, later twice in a row")]
        [Min(0.1f)] public float LeapTime = 0.95f;
        [Min(0f)] public float LeapHeight = 4.4f;
        [Min(0f)] public float LandRadius = 3.2f;
        [Min(0f)] public float LandDamage = 25f;

        [Tooltip("After the last it needs so long to get up.")]
        [Min(0f)] public float LandOpen = 0.95f;
        [Min(0f)] public float LandOpenLate = 0.7f;

        [Header("Toss: its rack comes up from below, for whoever plunges at it")]
        [Tooltip("What its rising rack strikes, as it is drawn: so far ahead, and so far to each side.")]
        [Min(0f)] public float TossReach = 5.4f;
        [Min(0f)] public float TossHalfWidth = 2.2f;
        [Min(0f)] public float TossDamage = 24f;
        [Min(0f)] public float TossKnockback = 14f;
        [Min(0f)] public float TossRest = 1.2f;

        [Header("Kick: for whoever is behind it")]
        [Tooltip("What its hind hooves strike, as they are drawn: so far behind, within this angle and so far to each side.")]
        [Min(0f)] public float KickReach = 4.2f;
        [Range(0f, 170f)] public float KickAngle = 30f;
        [Min(0f)] public float KickHalfWidth = 1.3f;

        [Tooltip("It rears this far while it kicks, so that its hooves come at people and not over them (degrees). Only for the eye.")]
        [Range(0f, 40f)] public float KickRears = 20f;
        [Min(0f)] public float KickDamage = 22f;
        [Min(0f)] public float KickKnockback = 17f;
        [Min(0f)] public float BehindTime = 0.45f;

        [Tooltip("Not again for this long, unless somebody cuts at it from there.")]
        [Min(0f)] public float KickRest = 3f;

        [Header("Whoever stays close")]
        [Min(0f)] public float CloseRange = 3.6f;
        [Min(0f)] public float CloseTime = 1f;

        [Header("Whoever drinks")]
        [Tooltip("How often it answers with a leap or with its rack, and from how far off at the most.")]
        [Range(0f, 1f)] public float DrinkChance = 0.5f;
        [Min(0f)] public float DrinkReach = 11f;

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

        [Tooltip("From its middle to the middle of its lowered rack: so far from a post it is caught.")]
        [Min(0f)] public float RackReach = 3.6f;

        [Tooltip("Its middle stays this far from the court's edge.")]
        [Min(0f)] public float EdgeKeep = 2.4f;
    }
}
