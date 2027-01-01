using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Mill Hare's numbers. Times inside a move follow the frames of Art/Blender/Claude/MillHare/clips.py (30 a second) and live
    /// in <see cref="MillHareBrain"/>; here is what a designer turns.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Mill Hare Config")]
    public sealed class MillHareConfig : ScriptableObject
    {
        [Header("Body")]
        [Min(1f)] public float MaxHealth = 280f;

        [Tooltip("What a blow counts while it is on its guard (share). In an opening all of it counts.")]
        [Range(0f, 1f)] public float GuardedShare = 0.5f;

        [Tooltip("With this much of its health left it bursts out of its armour (share).")]
        [Range(0f, 1f)] public float ShedAt = 0.5f;

        [Tooltip("Half the solid body's width (m). Players are pushed out of it.")]
        [Min(0f)] public float BodyRadius = 0.8f;

        [Tooltip("How far the solid body reaches ahead of the middle, before its round end (m).")]
        [Min(0f)] public float BodyFront = 0.9f;

        [Tooltip("How far it reaches behind the middle, before its round end (m).")]
        [Min(0f)] public float BodyBack = 0.7f;

        [Tooltip("Radius of each planted paw (m).")]
        [Min(0f)] public float PawRadius = 0.32f;

        [Tooltip("Players whose feet are above this pass over it (m).")]
        [Min(0f)] public float BodyHeight = 1.7f;

        [Tooltip("Fastest it shoves a player out of itself (m/s). Faster than a roll, so nothing gets through.")]
        [Min(0f)] public float ShoveSpeed = 18f;

        [Header("Court")]
        [Tooltip("Court radius (m) round its centre.")]
        [Min(1f)] public float ArenaRadius = 9.1f;

        [Tooltip("Landings are kept this far inside the court edge (m).")]
        [Min(0f)] public float ArenaMargin = 1.6f;

        [Tooltip("The low wall round the court: how far out its middle is, and how high (m). It pushes itself off there.")]
        [Min(1f)] public float RimRadius = 9.4f;
        [Min(0f)] public float RimHeight = 0.5f;

        [Header("Between its moves")]
        [Tooltip("How long it stays in one spot, with its armour and without (s).")]
        [Min(0f)] public float IdlePause = 0.3f;
        [Min(0f)] public float IdlePauseBare = 0.16f;

        [Min(0.1f)] public float HopTime = 0.34f;
        [Min(0f)] public float HopHeight = 0.5f;

        [Tooltip("Longest hop (m), and how far from its target it likes to be (m).")]
        [Min(0f)] public float HopLength = 4f;
        [Min(0f)] public float KeepDistance = 5f;

        [Tooltip("How much faster it winds up its kicks and punches without its armour.")]
        [Min(0.1f)] public float BarePace = 1.25f;

        [Tooltip("In its armour, on the two easier difficulties, it does at most so many attacks one after another: here people learn how it fights. Otherwise BossChains.asset alone decides.")]
        [Range(1, 5)] public int RowInArmour = 2;

        [Header("Leaps")]
        [Tooltip("How much of a running player's way it reckons with when it aims (0: where they stand, 1: where they will be).")]
        [Range(0f, 1.2f)] public float Lead = 0.95f;

        [Tooltip("The great leap: crouch (s), when it has made up its mind where to (s into the crouch), flight (s), height (m), reach of the landing (m).")]
        [Min(0.1f)] public float TellDuration = 0.9f;
        [Min(0f)] public float LockTime = 0.8f;
        [Min(0.1f)] public float LeapDuration = 0.75f;
        [Min(0f)] public float LeapHeight = 3.2f;
        [Min(0.1f)] public float LandingRadius = 2.6f;
        [Min(0f)] public float LandingDamage = 20f;
        [Min(0f)] public float LandingKnockback = 9f;

        [Tooltip("It is winded after a great leap (s), with its armour and without: the opening.")]
        [Min(0f)] public float RecoverDuration = 1.6f;
        [Min(0f)] public float RecoverBare = 1.35f;

        [Tooltip("With three or four on their feet each of its openings goes by so many times as slowly, but for the two when it sits on its haunches: " +
            "the last of them has a way to come.")]
        [Min(1f)] public float ManyOpen = 1.3f;

        [Tooltip("A quick leap that leads into something else.")]
        [Min(0.1f)] public float SmallTell = 0.45f;
        [Min(0.1f)] public float SmallLeap = 0.5f;
        [Min(0f)] public float SmallHeight = 1.6f;
        [Min(0.1f)] public float SmallRadius = 1.9f;
        [Min(0f)] public float SmallDamage = 14f;
        [Min(0f)] public float SmallRecover = 0.22f;

        [Tooltip("Over the head of someone who stands there and charges, to kick them from behind: how far past them it lands (m).")]
        [Min(0f)] public float VaultPast = 2.3f;
        [Min(0f)] public float VaultHeight = 2.8f;

        [Header("Back kick (it leans, coils, kicks, then lands on its belly: the opening)")]
        [Tooltip("How far behind its middle the kick reaches (m). The body itself fills the first 1.5 m, and its feet come to 2.6 m.")]
        [Min(0f)] public float KickRange = 3f;

        [Tooltip("Half the rear cone (degrees): 45 is a 90-degree cone straight behind.")]
        [Range(0f, 180f)] public float KickHalfAngle = 38f;
        [Min(0f)] public float KickDamage = 16f;
        [Min(0f)] public float KickKnockback = 15f;

        [Header("Boxing: for whoever stands in front of it")]
        [Tooltip("How far from its middle a punch reaches (m), and half how wide (degrees). Its fists come to 2.3 m.")]
        [Min(0f)] public float BoxRange = 2.75f;
        [Range(0f, 180f)] public float BoxHalfAngle = 35f;

        [Tooltip("How far it steps with each punch (m), and how fast it turns after its target (degrees/s).")]
        [Min(0f)] public float BoxStep = 0.8f;
        [Min(0f)] public float BoxTurn = 140f;
        [Min(0f)] public float JabDamage = 10f;
        [Min(0f)] public float JabKnockback = 7f;

        [Tooltip("Without its armour it ends with both fists on the ground: how far ahead, how wide (m).")]
        [Min(0f)] public float SlamAhead = 1.9f;
        [Min(0f)] public float SlamRadius = 2.3f;
        [Min(0f)] public float SlamDamage = 18f;

        [Header("All its weight in one blow (only in its armour): slow and plain, made to be parried")]
        [Tooltip("It comes first after the opening leap, and then again after so many other chains (what it does in answer to somebody doesn't count).")]
        [Min(0)] public int HaymakerEvery = 1;

        [Tooltip("It springs to this near its target first (m), this fast (m/s).")]
        [Min(0.5f)] public float HaymakerNear = 2.4f;
        [Min(1f)] public float HaymakerRush = 14f;

        [Tooltip("How fast it turns after its target while it winds up (degrees/s), and how far it falls forward into the blow (m).")]
        [Min(0f)] public float HaymakerTurn = 150f;
        [Min(0f)] public float HaymakerStep = 1.8f;

        [Tooltip("How far from its middle the blow reaches (m), and half how wide (degrees). Its fist comes to 2.5 m.")]
        [Min(0f)] public float HaymakerRange = 2.9f;
        [Range(0f, 180f)] public float HaymakerHalfAngle = 34f;
        [Min(0f)] public float HaymakerDamage = 18f;
        [Min(0f)] public float HaymakerKnockback = 13f;

        [Tooltip("Parried, it sits on its haunches this long (s); after the last punch of a row only ReelTime.")]
        [Min(0.1f)] public float HaymakerReel = 3.2f;

        [Header("Sweep: once round with both hind legs, low; for whoever walks circles round it")]
        [Tooltip("How far from its middle its legs reach (m). They come to 2.5 m themselves.")]
        [Min(0f)] public float SweepRange = 2.9f;

        [Tooltip("Feet higher than this are clear of its legs (m): jump.")]
        [Min(0f)] public float SweepClears = 0.6f;
        [Min(0f)] public float SweepDamage = 14f;
        [Min(0f)] public float SweepKnockback = 11f;

        [Tooltip("When its legs met nobody it sways this much longer, open (s): over them is worth more than a parry.")]
        [Min(0f)] public float SweepDizzy = 0.7f;

        [Header("Paving stones: for whoever stays far away")]
        [Min(1)] public int Stones = 3;
        [Min(1)] public int StonesBare = 5;

        [Tooltip("So many more for each on their feet beyond two: the fan gets wider, and finds others than the one it is meant for.")]
        [Min(0)] public int StonesMore = 2;

        [Tooltip("Between two stones of a volley (degrees).")]
        [Min(0f)] public float StoneSpread = 14f;
        [Min(0.1f)] public float StoneSpeed = 15f;
        [Min(0.1f)] public float StoneRadius = 0.5f;
        [Min(0f)] public float StoneDamage = 10f;

        [Tooltip("What a stone does to it that a parry sends back.")]
        [Min(0f)] public float StoneReturnDamage = 14f;

        [Header("Off the wall (without its armour): it pushes itself off the rim, feet first")]
        [Tooltip("It gathers itself on the wall this long (s).")]
        [Min(0.1f)] public float PerchTime = 0.62f;

        [Tooltip("Damage on the wall that knocks it down (before the guard's share), for one or two; half as much again for each more on their feet.")]
        [Min(0f)] public float PerchTopple = 26f;
        [Min(0.1f)] public float DiveSpeed = 17f;
        [Min(0.1f)] public float DiveWidth = 1.15f;
        [Min(0f)] public float DiveDamage = 22f;
        [Min(0f)] public float DiveKnockback = 16f;

        [Header("What it answers")]
        [Tooltip("Someone who charges a blow this near to it (m), for this long (s).")]
        [Min(0f)] public float ChargeNear = 6f;
        [Min(0f)] public float ChargeTime = 0.3f;

        [Tooltip("Someone who has gone this far round it (degrees; it forgets in a few seconds).")]
        [Min(0f)] public float CircleAngle = 130f;

        [Tooltip("Someone who keeps this far away (m), for this long (s).")]
        [Min(0f)] public float FarDistance = 6.5f;
        [Min(0f)] public float FarTime = 2.2f;

        [Tooltip("So often whoever drinks gets a volley of stones for it, if it is free to (share).")]
        [Range(0f, 1f)] public float DrinkAnswer = 0.5f;

        [Header("Openings and the change")]
        [Tooltip("The last punch of a row parried, or its own stone, throws it on its haunches this long (s). Other parries only stop a blow.")]
        [Min(0.1f)] public float ReelTime = 2.5f;

        [Tooltip("The same when the players' echoes have brought it down (s).")]
        [Min(0.1f)] public float StrainReel = 2.2f;

        [Tooltip("On its haunches it loses at most this share of its whole health; then it is up again at once.")]
        [Range(0.05f, 1f)] public float OpenMost = 0.3f;

        [Tooltip("The armour flies: how far it reaches (m), and what it does.")]
        [Min(0f)] public float ShedRadius = 2.8f;
        [Min(0f)] public float ShedDamage = 10f;

        [Tooltip("The Hare freezes this long when an attack of its own connects (s).")]
        [Min(0f)] public float ImpactHitStop = 0.1f;

        [Tooltip("How long before a blow that can be parried its paw glints (s).")]
        [Min(0f)] public float ParryCueTime = 0.42f;

        [Header("Before the fight")]
        [Tooltip("It pricks up its ears and drums at whoever comes this near (m): from the top of the hill.")]
        [Min(0f)] public float NoticeDistance = 20.5f;

        [Tooltip("And again after this long (s).")]
        [Min(1f)] public float NoticeAgain = 6f;

        [Header("Defeat")]
        [Min(0f)] public float DefeatDuration = 50f / 30f;

        [Tooltip("The body bursts this long after defeat (s).")]
        [Min(0f)] public float BurstTime = 1.55f;

        [Tooltip("The crown shard appears this long after defeat (s).")]
        [Min(0f)] public float ShardDelay = 1.9f;

        [Tooltip("How close a player must come to take the shard (m).")]
        [Min(0.1f)] public float ShardPickupRadius = 1.3f;
    }
}
