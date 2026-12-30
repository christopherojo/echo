using UnityEngine;

namespace Echo.Capital
{
    /// <summary>The Old Capital: what its three roots hold on to, and how the last choice is made.</summary>
    [CreateAssetMenu(menuName = "Echo/Capital Config", fileName = "OldCapital")]
    public sealed class CapitalConfig : ScriptableObject
    {
        [Header("The isle")]
        [Tooltip("How high it hangs above its place: at first, and after each root (m). It comes down a step in so long (s).")]
        public float[] Hangs = { 36f, 24f, 12f, 0f };
        [Min(0.1f)] public float SinkTime = 6f;

        [Tooltip("The last time it falls onto the lake: it goes under so far (m), and lies still and locks after so long (s).")]
        [Min(0f)] public float LandsUnder = 0.9f;
        [Min(0f)] public float LockTime = 1.5f;

        [Tooltip("A root that has let go gives for so long (s) and then falls this hard (m/s2). How much the picture shakes when it strikes the lake (0 to 1).")]
        [Min(0f)] public float RootGives = 0.6f;
        [Min(0.1f)] public float RootPull = 11f;
        [Range(0f, 1f)] public float ThudShake = 0.95f;

        [Header("The scales")]
        [Tooltip("What somebody weighs: a player, an ordinary guest, a heavy one.")]
        [Min(0f)] public float PlayerWeight = 1f;
        [Min(0f)] public float GuestWeight = 1f;
        [Min(0f)] public float HeavyWeight = 2f;

        [Tooltip("A pan rises this much for each point the other one is heavier (m), at most so far (m), this fast (m/s).")]
        [Min(0f)] public float RisePerWeight = 1f;
        [Min(0f)] public float MostRise = 3f;
        [Min(0.1f)] public float PanSpeed = 0.9f;

        [Tooltip("Whoever stands before a way off a pan and pushes toward it for so long (s) wants to leave: the pans come level this fast (m/s), and stay so long after they have stopped pushing (s).")]
        [Min(0f)] public float LeaveAfter = 0.2f;
        [Min(0.1f)] public float LeaveSpeed = 2.6f;
        [Min(0f)] public float LeaveStays = 1.4f;

        [Tooltip("The knot behind a pan is within reach once the pan has risen so far; alone, so far (m). It has so many strands.")]
        [Min(0f)] public float KnotRise = 1.85f;
        [Min(0f)] public float KnotRiseAlone = 0.85f;
        [Min(1)] public int Strands = 6;

        [Tooltip("With three or four players a strand gives only to another hand than the last one, so two have to be up at the knot. The lights that say so hang this high over its heart, and so far apart (m).")]
        [Min(0f)] public float KnotLightsHigh = 1.7f;
        [Min(0f)] public float KnotLightsApart = 0.8f;

        [Header("The runner on the round bridge")]
        [Tooltip("How fast it runs, and while the bell rings (m/s). A player runs 7. It gathers speed and loses it this fast (m/s2).")]
        [Min(0.1f)] public float RunnerSpeed = 7.5f;
        [Min(0.1f)] public float RunnerSpeedInBell = 9f;
        [Min(1f)] public float RunnerGathers = 22f;

        [Tooltip("It turns round for somebody this near ahead of it, and goes easy once everybody is this far away (m along the ring).")]
        [Min(0.1f)] public float ShyOf = 6.5f;
        [Min(0.1f)] public float AtEase = 11f;
        [Min(0f)] public float EasySpeed = 2.4f;

        [Tooltip("When it finds its way barred it stops short for so long, looks at whoever stands there, and turns round (s).")]
        [Min(0f)] public float BaulkTime = 0.2f;

        [Tooltip("With somebody this near on both sides it stands at bay (m).")]
        [Min(0.1f)] public float BayReach = 4.6f;

        [Tooltip("At bay it draws back for so long before it strikes, stays open so long after it (s), and the blow costs so much.")]
        [Min(0.05f)] public float BayTime = 0.55f;
        [Min(0.05f)] public float OpenTime = 1.2f;
        [Min(0f)] public float RunnerDamage = 13f;

        [Tooltip("It has run for so long and turns on whoever is nearest; alone, after so long (s).")]
        [Min(0.1f)] public float TurnsAfter = 1.1f;
        [Min(0.1f)] public float TurnsAfterAlone = 1.8f;

        [Tooltip("It comes at them this fast (m/s), and faster by so much every second (m/s) up to this (m/s): nobody runs away from it round the ring. Until it is this near (m).")]
        [Min(0.1f)] public float ComesSpeed = 9f;
        [Min(0f)] public float ComesGathers = 10f;
        [Min(0.1f)] public float ComesMost = 18f;
        [Min(0.1f)] public float ComesNear = 4.4f;

        [Tooltip("Then it draws back for so long; before each further blow of the row for so long (s).")]
        [Min(0.05f)] public float DrawTime = 0.45f;
        [Min(0.05f)] public float DrawAgainTime = 0.27f;

        [Tooltip("It leaps at them for so long (s) and so far at most (m), and stops so far before them (m).")]
        [Min(0.05f)] public float LungeTime = 0.22f;
        [Min(0f)] public float LungeFar = 5f;
        [Min(0f)] public float LungeShort = 1.3f;

        [Tooltip("Blows in a row while it has all its coils, one less, and two less; the second list is for one alone.")]
        public int[] Blows = { 2, 4, 5 };
        public int[] BlowsAlone = { 1, 4, 5 };

        [Tooltip("Instead of its third or its fourth blow from the front it may roll through them and strike from behind: so often (0 to 1).")]
        [Range(0f, 1f)] public float RollsThrough = 0.65f;

        [Tooltip("Before the fifth it may hold up its sword without striking and then roll through them, or roll through them and back again: so often each (0 to 1).")]
        [Range(0f, 1f)] public float Feints = 0.4f;
        [Range(0f, 1f)] public float RollsTwice = 0.35f;

        [Tooltip("The sword is up for so long, and no parry sign comes (s).")]
        [Min(0.05f)] public float FeintTime = 0.42f;

        [Tooltip("A roll through somebody takes so long (s), ends so far behind them (m) and is never longer than this (m): whoever has run far off from the raised sword isn't passed.")]
        [Min(0.05f)] public float RollTime = 0.42f;
        [Min(0f)] public float RollPast = 2.3f;
        [Min(0.1f)] public float RollFar = 7.5f;

        [Tooltip("After a roll it draws back for so long (s). One has to see it, turn round and parry: with half the leap this is no less than the whole parry sign (ParryCue.Lead).")]
        [Min(0.05f)] public float DrawTurnedTime = 0.46f;

        [Tooltip("When the last one meets nobody it stands open for so long (s).")]
        [Min(0.05f)] public float MissedTime = 1.3f;

        [Tooltip("So many blows take one of its coils off the bollard, and so many more for each fighter after the first. Parrying the last blow of a row counts for so many, and staggers it for so long (s).")]
        [Min(1)] public int CoilBlows = 3;
        [Min(0)] public int CoilBlowsMore = 2;
        [Min(1)] public int ParryCounts = 2;
        [Min(0f)] public float ParriedTime = 1.1f;

        [Tooltip("Parrying an earlier blow of a row only stops that one. It counts for so many, but never takes the coil off.")]
        [Min(0)] public int StoppedCounts = 1;

        [Tooltip("When a coil comes off it reels so long (s), and then leaps so far over them (m along the ring) in so long (s).")]
        [Min(0f)] public float ReelTime = 0.6f;
        [Min(0f)] public float LeapFar = 9f;
        [Min(0.05f)] public float LeapTime = 0.6f;
        [Min(1)] public int Coils = 3;

        [Tooltip("From the second time on it leaps over whoever has stood still for so long (s).")]
        [Min(0f)] public float TooStill = 0.7f;

        [Tooltip("Alone, it stops for breath every so often, for so long (s).")]
        [Min(0.1f)] public float BreathEvery = 7f;
        [Min(0f)] public float BreathTime = 1.7f;

        [Tooltip("If nobody has caught it after so long, two of light show it once: they close in from both sides, this fast (s, m/s).")]
        [Min(0f)] public float ShownAfter = 24f;
        [Min(0.1f)] public float ShownSpeed = 8.5f;

        [Header("The hand")]
        [Tooltip("Blows until a pillar in the water falls, and until the ring under its finger breaks. A finger needs so long to curl up (s).")]
        [Min(1)] public int PillarBlows = 4;
        [Min(1)] public int RingBlows = 3;
        [Min(0f)] public float FingerTime = 1.6f;

        [Tooltip("With three or four players: so many of them have the pillar and the ring to see to. Each of the others is wanted beside the ring, at a place this wide and so far from it (m), to keep the finger up, or it presses down again.")]
        [Min(1)] public int FingerHands = 2;
        [Min(0.1f)] public float FingerReach = 1.25f;
        [Min(0f)] public float FingerBeside = 2.3f;

        [Tooltip("Whoever is in the water comes up again after standing in the well for so long (s). Just passing through it, they stay down.")]
        [Min(0f)] public float TurnTime = 1.1f;

        [Header("The hall")]
        [Tooltip("How near the camera comes while the double fights here, and while the Keeper does (m). It draws back by itself when they spread out.")]
        [Min(1f)] public float DoubleNear = 14.5f;
        [Min(1f)] public float KeeperNear = 16f;

        [Tooltip("The hall is quiet for so long after the first fight, before he comes (s).")]
        [Min(0f)] public float Breath = 3f;

        [Tooltip("The crown lies before the Keeper for so long, and takes so long to its stand between the throne and the tree (s).")]
        [Min(0f)] public float CrownLies = 1.8f;
        [Min(0.1f)] public float CrownFlies = 2.8f;

        [Header("What it is about")]
        [Tooltip("The camera looks at the throne for so long, and then at the tree, each with what one sees of it beforehand (s).")]
        [Min(0.1f)] public float VisionTime = 3.2f;

        [Header("The choice")]
        [Tooltip("Whoever holds their button for so long in a place sets their sign there (s). When everybody has, it can be seen for so long before anything comes of it (s).")]
        [Min(0.1f)] public float SignTime = 1f;
        [Min(0f)] public float ChoiceSeen = 1.5f;

        [Tooltip("The places reach so far (m).")]
        [Min(0.5f)] public float PlaceRadius = 2.3f;

        [Header("The duel: all who want the one thing against all who want the other")]
        [Tooltip("The camera looks at the crown while it rises from its stand, and then at the two sides (s).")]
        [Min(0.1f)] public float RiseTime = 2.4f;
        [Min(0.1f)] public float FacingTime = 2.4f;

        [Tooltip("They stand so far from each other when it begins, and nobody gets further than this from the middle (m).")]
        [Min(1f)] public float DuelApart = 5.4f;
        [Min(3f)] public float DuelRadius = 9f;

        [Tooltip("Several of one side stand in a row: so far apart (y, m), and each one nearer to the camera so much further out (x, m), or they would hide each other.")]
        public Vector2 DuelRow = new Vector2(0.9f, 1.6f);

        [Tooltip("In the duel a blow costs the other one this share of what it would cost an enemy, and never more than this share of a whole life. It pushes so hard (m/s). "
            + "Both sides have as much life in all: one against three has three lives in one, so the same blow takes a third of the share from them.")]
        [Range(0f, 1f)] public float DuelShare = 0.4f;
        [Range(0.05f, 1f)] public float DuelMost = 0.22f;
        [Min(0f)] public float DuelPush = 5f;

        [Tooltip("Nobody is struck by two at once: after a blow, landed or parried, only whoever struck it reaches the same one again for so long (s). "
            + "Each further blow of theirs begins it anew. One against one it means nothing.")]
        [Range(0f, 3f)] public float DuelTurn = 0.8f;

        [Tooltip("A parry hurts nobody. It leaves whoever struck open for so long (s).")]
        [Range(0f, 2f)] public float DuelParryOpens = 0.75f;

        [Tooltip("All begin it with all their health, every echo, and so many flasks.")]
        [Min(0)] public int DuelFlasks = 1;

        [Tooltip("How much damage a player takes is a setting (0 to 300 %). Here it counts no less and no more than this, or the duel could go on for ever, or be over at once.")]
        public Vector2 DuelHandicap = new Vector2(0.5f, 2f);

        [Tooltip("After so long all grow tired (s): they lose this share of a life a second, but never the last of it.")]
        [Min(1f)] public float DuelTires = 60f;
        [Range(0f, 0.2f)] public float DuelTiring = 0.02f;

        [Tooltip("Whoever has lost lies there, flickers, and bursts as an echo after so long (s).")]
        [Min(1f)] public float DuelBursts = 2.3f;

        [Header("The crown: only one can be king, so all who still stand for the throne fight each other")]
        [Tooltip("The camera looks at the crown for so long, and then at all of them while it sinks down between them (s).")]
        [Min(0f)] public float CrownSeen = 1.4f;
        [Min(0.5f)] public float CrownSinks = 2.6f;

        [Tooltip("If nobody has won it after so long, it comes down to them by itself (s). It needs so long for that (s); then whoever is nearest to it has it.")]
        [Min(1f)] public float CrownWaits = 100f;
        [Min(0.1f)] public float CrownComes = 10f;

        [Header("Nobody decides")]
        [Tooltip("If they haven't chosen after so long it is decided without them (s). It counts from when they can choose and stands still in the pause menu.")]
        [Min(1f)] public float Undecided = 60f;

        [Tooltip("The light behind the hall goes from day to night and back so many times in that time, slowly at first and then faster and faster.")]
        [Min(1)] public int UndecidedDays = 9;

        [Tooltip("In the first part of that time nobody sees anything of it (share).")]
        [Range(0f, 0.9f)] public float UndecidedQuiet = 0.2f;

        [Tooltip("Whoever stands still for so long has moss round their feet (s), and it is gone so long after they walk on (s).")]
        [Min(0.1f)] public float MossGrows = 14f;
        [Min(0.1f)] public float MossGoes = 0.8f;

        [Tooltip("When the time is over they stand there for so long before anything comes of it (s).")]
        [Min(0f)] public float UndecidedSeen = 2f;

        [Tooltip("From the decision, or from when the crown stands there again, it is so long until the last page (s).")]
        [Min(0f)] public float EndAfter = 2f;
    }
}
