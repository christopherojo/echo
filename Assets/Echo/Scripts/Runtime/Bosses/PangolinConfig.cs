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

        [Tooltip("With so many blades gone, broken or thrown, it is bare.")]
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

        [Tooltip("So much damage while they grow stops it and fells it, with two players and with one; then it waits so long before it tries again (s).")]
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

        [Header("Claws: right, then left. A parry fells it")]
        [Min(0f)] public float RakeReach = 4.7f;

        [Tooltip("To either side of straight ahead (degrees).")]
        [Range(0f, 170f)] public float RakeAngle = 68f;
        [Min(0f)] public float RakeStep = 3.6f;
        [Min(0f)] public float RakeDamage = 20f;
        [Min(0f)] public float RakeKnockback = 11f;

        [Tooltip("After a parry it sits on its haunches this long.")]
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
        [Min(0)] public int MoreRolls = 1;

        [Tooltip("At the edge it digs in for this long before it comes on.")]
        [Min(0f)] public float DigTime = 0.26f;

        [Tooltip("It aims where its target will be so much later, and swerves after them on the way (degrees a second).")]
        [Min(0f)] public float Lead = 0.16f;
        [Min(0f)] public float Swerve = 16f;
        [Min(0f)] public float RollDamage = 24f;
        [Min(0f)] public float RollKnockback = 15f;

        [Header("Sent back, by a parry or a heavy blow on the ground")]
        [Tooltip("So often in one go, and it bursts open.")]
        [Min(1)] public int Returns = 4;
        [Min(1)] public int ReturnsAlone = 2;

        [Tooltip("Each time it goes so much faster (a factor), up to this speed.")]
        [Min(1f)] public float ReturnFaster = 1.13f;
        [Min(0f)] public float FastestRoll = 19f;

        [Tooltip("It lies on its back this long.")]
        [Min(0f)] public float BackOpen = 3.4f;

        [Tooltip("When it has had enough of rolling by itself it sits dazed this long.")]
        [Min(0f)] public float UncurlOpen = 1.3f;

        [Header("Blades thrown from its back. They stand in the floor, then fly home")]
        [Min(1)] public int Blades = 8;
        [Min(1)] public int BladesAlone = 5;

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
