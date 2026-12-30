using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Kiln Pangolin's numbers. Lengths in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Kiln Pangolin Config", fileName = "KilnPangolin")]
    public sealed class PangolinConfig : ScriptableObject
    {
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 480f;

        [Tooltip("Added for a second player.")]
        [Min(0f)] public float PartnerHealth = 880f;

        [Tooltip("At the first of these shares of its health the furnace above begins to pour; after each it rolls faster and longer.")]
        public float[] Stages = { 0.64f, 0.32f };

        [Header("Against one player")]
        [Tooltip("Its blows do this share of their damage.")]
        [Range(0f, 1f)] public float AloneDamage = 0.62f;

        [Header("What a blow does to it")]
        [Tooltip("A blow on its coat while it is on its guard, with every blade in place, and with none (shares).")]
        [Min(0f)] public float CoatShare = 0.3f;
        [Min(0f)] public float BareShare = 0.85f;

        [Tooltip("With so many blades gone, broken or thrown, it is bare. As many more with three or four players as it throws more.")]
        [Min(1)] public int BladesToBare = 10;

        [Tooltip("What a blow does while it lies on its back.")]
        [Min(0f)] public float BackShare = 1.5f;

        [Tooltip("After this much damage while it is on its guard it answers at once.")]
        [Min(1f)] public float Temper = 58f;

        [Header("Broken blades grow back")]
        [Tooltip("So long after the first one broke it wants its coat back, once it has finished its attack (s).")]
        [Min(0f)] public float BareTime = 9f;

        [Tooltip("It gets away from everybody first: this far, or for so long (m, s).")]
        [Min(0f)] public float RegrowRoom = 7f;
        [Min(0f)] public float RegrowWalk = 1.5f;

        [Tooltip("It braces itself, then one blade after another comes; all of them together take no longer than the last (s).")]
        [Min(0f)] public float RegrowBrace = 0.6f;
        [Min(0.01f)] public float RegrowEach = 0.3f;
        [Min(0.1f)] public float RegrowMost = 2.4f;

        [Tooltip("So much damage while they grow stops it and fells it, with two players (half of it again for each more on their feet) and with one; then it waits so long before it tries again (s).")]
        [Min(1f)] public float RegrowStop = 60f;
        [Min(1f)] public float RegrowStopAlone = 32f;
        [Min(0f)] public float RegrowAgain = 6f;

        [Header("On its feet, between attacks")]
        [Min(0f)] public float WalkSpeed = 3f;
        [Min(0f)] public float ChaseSpeed = 5.4f;
        [Min(0f)] public float TurnSpeed = 150f;

        [Tooltip("It moves about for at least this long, whole and nearly beaten.")]
        [Min(0f)] public float StalkTime = 0.8f;
        [Min(0f)] public float StalkTimeLate = 0.3f;

        [Tooltip("After this long it rolls up from wherever it is.")]
        [Min(0f)] public float StalkMost = 2.4f;

        [Tooltip("How far from its target it likes to walk.")]
        [Min(0f)] public float Round = 6.5f;

        [Header("Several attacks in a row (how many: BossChains). A go of rolls counts as one, and comes once in a row")]
        [Tooltip("Whoever is out of reach of its claws it goes after for so long; then it takes an attack that needs no way (s).")]
        [Min(0f)] public float RowChase = 1f;

        [Tooltip("If more follows a go of rolls it only unrolls, this quickly, and isn't open (s).")]
        [Min(0.1f)] public float UnrollTime = 0.7f;

        [Tooltip("After a row that ends on its feet it sits back, out of breath and open: this long, and longer for each attack beyond the first (s).")]
        [Min(1f)] public float WindedOpen = 1.2f;

        [Tooltip("With three or four on their feet it sits there, out of breath or dazed by its own rolling, so many times as long: the last of them " +
            "has a way to come.")]
        [Min(1f)] public float ManyOpen = 1.3f;

        [Header("Claws: right, then left. A parry stops the first and fells it on the second")]
        [Min(0f)] public float RakeReach = 4.7f;

        [Tooltip("To either side of straight ahead (degrees).")]
        [Range(0f, 170f)] public float RakeAngle = 68f;
        [Min(0f)] public float RakeStep = 3.6f;
        [Min(0f)] public float RakeDamage = 20f;
        [Min(0f)] public float RakeKnockback = 11f;

        [Tooltip("After a parry of the second it sits on its haunches this long.")]
        [Min(0f)] public float ReelOpen = 2.2f;

        [Tooltip("A glint shows this long before its claws, or it as a ball, can be parried.")]
        [Min(0f)] public float ParryCueTime = 0.5f;

        [Header("Tail: once round, low over the floor. Jump")]
        [Min(0f)] public float TailReach = 5.5f;

        [Tooltip("Feet this high are clear of it.")]
        [Min(0f)] public float TailHeight = 0.85f;
        [Min(0f)] public float TailDamage = 22f;
        [Min(0f)] public float TailKnockback = 14f;

        [Tooltip("Somebody beside or behind it, this near, for this long, draws it.")]
        [Min(0f)] public float CloseRange = 4.4f;
        [Min(0f)] public float CloseTime = 0.75f;

        [Header("Rolled up: from edge to edge, at one player after another")]
        [Min(0.1f)] public float BallRadius = 1.76f;
        [Min(0f)] public float RollSpeed = 12.6f;
        [Min(0f)] public float RollSpeedAlone = 9.6f;

        [Tooltip("So much faster after each of its stages.")]
        [Min(0f)] public float RollFaster = 1.4f;

        [Tooltip("How often it comes off the edge before it has had enough, and how often more after each stage.")]
        [Min(1)] public int Rolls = 4;
        [Min(1)] public int RollsAlone = 2;
        [Min(0)] public int MoreRolls = 0;

        [Tooltip("No two rolls in a row are equally quick (times the usual speed).")]
        public float[] Paces = { 1f, 0.8f, 1.18f, 0.9f, 1.3f };

        [Tooltip("At the edge it digs in for this long before it comes on.")]
        [Min(0f)] public float DigTime = 0.26f;

        [Tooltip("Before the last roll of a go it digs in longer.")]
        [Min(0f)] public float LastDigTime = 0.55f;

        [Tooltip("It aims where its target will be so much later, and swerves after them on the way (degrees a second).")]
        [Min(0f)] public float Lead = 0.16f;
        [Min(0f)] public float Swerve = 16f;
        [Min(0f)] public float RollDamage = 24f;
        [Min(0f)] public float RollKnockback = 15f;

        [Header("What it makes of a roll: whole, and after each of its stages. The last roll of a go is never a plain one then")]
        [Tooltip("How many of its rolls stop short, spin on the spot and only then come (shares).")]
        public float[] FeintShare = { 0f, 0.36f, 0.3f };

        [Tooltip("How many go past, or are sent aside, spin round and come again from there (shares).")]
        public float[] AgainShare = { 0f, 0.3f, 0.34f };

        [Tooltip("How many leap and come down on somebody: too heavy for a parry. It spins there, and then comes for the other (shares).")]
        public float[] LeapShare = { 0f, 0.16f, 0.32f };

        [Tooltip("It stops this far in front of its target, or so far behind them (m), and slows by so much on the way (m/s2).")]
        [Min(0f)] public float FeintNear = 5.2f;
        [Min(0f)] public float AgainAfter = 3.2f;
        [Min(1f)] public float Brakes = 45f;

        [Tooltip("How long it spins on the spot, never the same twice running (s). The parry sign needs about half a second.")]
        public float[] SpinTimes = { 0.5f, 0.72f, 0.95f };

        [Tooltip("It leaps from this far away (m), is in the air so long (s), and comes this high (m).")]
        [Min(0f)] public float LeapFrom = 8f;
        [Min(0.1f)] public float LeapTime = 0.8f;
        [Min(0f)] public float LeapHeight = 3.6f;

        [Tooltip("Where it comes down it strikes this far round its middle (m), and spins there for so long (s).")]
        [Min(0f)] public float LeapReach = 2.7f;
        [Min(0f)] public float LeapRest = 0.55f;
        [Min(0f)] public float LeapDamage = 26f;
        [Min(0f)] public float LeapKnockback = 15f;

        [Header("Sent aside by a parry, or back by a heavy blow on the ground")]
        [Tooltip("Struck back so often in one go, the last roll of it included, it bursts open at the last. Sent through the falling metal it bursts at once.")]
        [Min(1)] public int Returns = 3;
        [Min(1)] public int ReturnsAlone = 2;

        [Tooltip("A parry never sends it straight back: it glances off to the side the player looks at, at least and at most so far from where it came from (degrees).")]
        [Range(0f, 90f)] public float AsideLeast = 35f;
        [Range(0f, 120f)] public float AsideMost = 75f;

        [Tooltip("Each time it goes so much faster (a factor), up to this speed.")]
        [Min(1f)] public float ReturnFaster = 1.13f;
        [Min(0f)] public float FastestRoll = 19f;

        [Tooltip("It lies on its back this long.")]
        [Min(0f)] public float BackOpen = 4.4f;

        [Tooltip("When it has had enough of rolling by itself it sits dazed this long.")]
        [Min(0f)] public float UncurlOpen = 1.5f;

        [Header("Blades thrown from its back. They stand in the floor, then fly home")]
        [Min(1)] public int Blades = 8;
        [Min(1)] public int BladesAlone = 5;

        [Tooltip("At three or four at least so many for each: with fewer none goes straight at whoever stands still.")]
        [Min(1)] public int BladesEach = 3;

        [Tooltip("To either side of whoever it throws at (degrees).")]
        [Range(0f, 90f)] public float BladeSpread = 24f;
        [Min(0.1f)] public float BladeSpeed = 17f;

        [Tooltip("How long they stand, and how long they rattle before they leave.")]
        [Min(0f)] public float BladeStands = 2.5f;
        [Min(0f)] public float BladeRattles = 0.75f;
        [Min(0.1f)] public float BladeHomeSpeed = 15f;
        [Min(0f)] public float BladeHalfWidth = 0.62f;

        [Tooltip("They fly home this high; feet above that are clear.")]
        [Min(0f)] public float BladeHeight = 0.9f;
        [Min(0f)] public float BladeDamage = 12f;
        [Min(0f)] public float BladeKnockback = 7f;

        [Tooltip("One that stands in the floor breaks after this much.")]
        [Min(1f)] public float BladeHealth = 20f;

        [Header("The furnace overhead pours into the middle")]
        [Tooltip("A thin thread first, then all of it, then nothing for a while.")]
        [Min(0f)] public float PourWarning = 1.7f;
        [Min(0f)] public float PourTime = 6f;
        [Min(0f)] public float PourRest = 7f;
        [Min(0f)] public float PourRadius = 4.2f;
        [Min(0f)] public float PourDamage = 10f;

        [Tooltip("Once it has rolled through that it burns, and leaves a burning trail.")]
        [Min(0f)] public float AlightTime = 3.4f;
        [Min(0.1f)] public float TrailSpacing = 1.5f;
        [Min(0f)] public float TrailRadius = 1f;
        [Min(0f)] public float TrailTime = 2.4f;
        [Min(0f)] public float TrailDamage = 7f;

        [Header("Its body")]
        [Tooltip("Nobody can stand nearer to its middle line, from its hips to its chest.")]
        [Min(0f)] public float BodyRadius = 1.15f;
        [Min(0f)] public float BodyFront = 1.5f;
        [Min(0f)] public float BodyBack = 1.7f;

        [Tooltip("Its middle stays this far from the court's edge.")]
        [Min(0f)] public float EdgeKeep = 3.2f;
    }
}
