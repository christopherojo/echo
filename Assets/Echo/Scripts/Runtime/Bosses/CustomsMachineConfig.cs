using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The customs machine (docs/gameplay/saltcoast, beat 04). Times marked "take" follow the model's animation
    /// (Art/Blender/Saltcoast/CustomsMachine, 30 frames a second): change them only with it. Its shield is MachineShield.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Customs Machine Config", fileName = "CustomsMachine")]
    public sealed class CustomsMachineConfig : ScriptableObject
    {
        [Min(1f)] public float MaxHealth = 260f;

        [Tooltip("More of it with two: they were through with it before it had shown half of what it does.")]
        [Min(0f)] public float PartnerHealth = 300f;

        [Tooltip("Take: how long it needs to get up (s).")]
        [Min(0f)] public float WakeTime = 1.4f;

        [Header("Bash: a shove with the shield, straight ahead")]
        [Tooltip("It bashes a player this close to its middle (m).")]
        [Min(0f)] public float BashRange = 3f;

        [Tooltip("Only someone it already faces, within this many degrees either side.")]
        [Range(0f, 180f)] public float BashAim = 20f;

        [Tooltip("It stays on one player while they are this near (m), so that a partner can go round. After an opening it turns to the nearest again.")]
        [Min(0f)] public float KeepRange = 8f;

        [Tooltip("Against three and four it goes after whoever is next, however far off they are, for this long (s). Then the nearest will do.")]
        [Min(0f)] public float TurnPatience = 3f;

        [Tooltip("It waits at least this long behind the shield between bashes (s).")]
        [Min(0f)] public float BashPause = 0.7f;

        [Tooltip("Take: from the start until the shield lands (s). It no longer turns.")]
        [Min(0f)] public float BashHitTime = 0.7333f;

        [Tooltip("Take: the whole bash (s). After the hit it is slow to recover: get behind it.")]
        [Min(0f)] public float BashTime = 1.5f;

        [Tooltip("How far in front of its middle the shield lands (m). The model lunges so far that one sees it.")]
        [Min(0f)] public float BashReach = 2.8f;

        [Tooltip("Half the width the shield sweeps (m).")]
        [Min(0f)] public float BashHalfWidth = 1.05f;

        [Min(0f)] public float BashDamage = 18f;
        [Min(0f)] public float BashKnockback = 13f;

        [Tooltip("How long before the blow the gold glint shows (s).")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Header("Lead shove: from its second bash on a quick one comes first. A parry stops it and no more; the bash behind it is the one to parry")]
        [Tooltip("From the start until the quick one lands (s).")]
        [Min(0.55f)] public float LeadHitTime = 0.6f;

        [Tooltip("So long after it the shield is drawn back again, and it turns after its target (s). Then the bash begins.")]
        [Min(0.05f)] public float LeadGap = 0.3f;

        [Tooltip("It leaves the bash out when its target has got this much further away than BashRange (m).")]
        [Min(0f)] public float LeadFollow = 0.6f;

        [Header("Openings: the shield swings aside and every blow lands")]
        [Tooltip("After a blow from behind rings the bell on its back (s).")]
        [Min(0f)] public float BellOpenTime = 2f;

        [Tooltip("The bell can't open it again until this long after it closes (s). Blows from behind still hurt.")]
        [Min(0f)] public float BellRest = 3f;

        [Tooltip("After a parried bash (s): no other blow of its own hands gives an opening, and from the second bash on a quick shove comes before it.")]
        [Min(0f)] public float ParryOpenTime = 2.3f;

        [Tooltip("Take: the shield is out of the way from here ...")]
        [Min(0f)] public float OpenFrom = 0.4333f;

        [Tooltip("... to here (s). Held between the two for a longer opening.")]
        [Min(0f)] public float OpenTo = 1.1f;

        [Header("Pursuit: active march behind the shield")]
        [Tooltip("How fast it marches toward its target while guarding (m/s).")]
        [Min(0f)] public float MoveSpeed = 4.2f;

        [Tooltip("Maximum distance it roams from its starting post (m).")]
        [Min(0f)] public float MaxRoamRadius = 7.5f;

        [Tooltip("Optional rectangular half-extents (x, z) around its starting post (m); zero uses only MaxRoamRadius.")]
        public Vector2 RoamHalfExtents = Vector2.zero;

        [Tooltip("Stops marching forward once this close to its target (m).")]
        [Min(0f)] public float PursuitStopDistance = 2.4f;

        [Tooltip("Multiplier on shield turn speed while tracking (1 = base shield speed; higher pressures solo circle-strafing).")]
        [Range(0.5f, 2.5f)] public float TurnSpeedMultiplier = 1f;

        [Header("Bull-Rush Charge: telegraphed high-speed shield rush")]
        [Tooltip("Minimum distance to begin a bull-rush charge (m).")]
        [Min(0f)] public float ChargeMinRange = 4f;

        [Tooltip("Maximum distance to begin a bull-rush charge (m).")]
        [Min(0f)] public float ChargeMaxRange = 10.5f;

        [Tooltip("Target must be within this many degrees of its front to trigger a charge.")]
        [Range(0f, 180f)] public float ChargeAim = 18f;

        [Tooltip("Cooldown between bull-rush charges (s).")]
        [Min(0f)] public float ChargeCooldown = 4.2f;

        [Tooltip("Grace delay after waking before the first bull-rush charge can begin (s).")]
        [Min(0f)] public float ChargeInitialDelay = 1.5f;

        [Tooltip("It crouches behind the shield, scrapes the ground and then goes (s).")]
        [Min(0.1f)] public float ChargeWindupTime = 0.65f;

        [Tooltip("Maximum duration of the bull-rush sprint before skidding to a halt (s).")]
        [Min(0.1f)] public float ChargeDuration = 0.75f;

        [Tooltip("Forward rush speed during the charge (m/s).")]
        [Min(0f)] public float ChargeSpeed = 11.5f;

        [Tooltip("Overcommitted skid recovery after charging: cannot turn, rear bell exposed (s).")]
        [Min(0.1f)] public float ChargeRecoverTime = 1.6f;

        [Tooltip("So much longer when it met nobody and ran into something (s). No blade stops the charge: getting out of its way is what pays.")]
        [Min(0f)] public float CrashTime = 0.5f;

        [Tooltip("Half-width of the shield rush hitbox (m).")]
        [Min(0.1f)] public float ChargeHalfWidth = 1.15f;

        [Tooltip("Forward reach of the shield rush hitbox from its centre (m).")]
        [Min(0.1f)] public float ChargeReach = 1.55f;

        [Min(0f)] public float ChargeDamage = 24f;
        [Min(0f)] public float ChargeKnockback = 16f;

        [Header("Shield Slam: close-range radial shockwave alternating with bash")]
        [Tooltip("Every Nth close-range attack is a radial shield slam instead of a forward bash (0 = disabled).")]
        [Min(0)] public int SlamEveryNthCloseAttack = 2;

        [Tooltip("Windup time from raising the shield until the radial shockwave lands (s).")]
        [Min(0.1f)] public float SlamWindupTime = 0.78f;

        [Tooltip("Total slam duration including post-impact recovery beat (s).")]
        [Min(0.2f)] public float SlamTime = 1.55f;

        [Tooltip("Radius of the ground shockwave burst (m).")]
        [Min(0.5f)] public float SlamRadius = 3.4f;

        [Tooltip("Height above the floor that cleanly jumps over the radial shockwave (m).")]
        [Min(0f)] public float SlamJumpClearance = 0.85f;

        [Min(0f)] public float SlamDamage = 22f;
        [Min(0f)] public float SlamKnockback = 14f;

        [Header("360° Shield Spin-Topple: anti-flank spin that knocks back & topples over (PT-26)")]
        [Tooltip("Maximum distance behind the machine that triggers the 360° shield spin (m).")]
        [Min(0.5f)] public float SpinTriggerRange = 4.2f;

        [Tooltip("Target must be at least this many degrees off its front to count as flanking behind it.")]
        [Range(90f, 175f)] public float SpinFlankAngle = 115f;

        [Tooltip("Seconds a player must remain behind it before it winds up the 360° spin (s).")]
        [Min(0.1f)] public float SpinFlankTriggerTime = 0.6f;

        [Tooltip("Cooldown between 360° shield spins (s).")]
        [Min(0.5f)] public float SpinCooldown = 5.5f;

        [Tooltip("Telegraph windup before whipping its shield 360° around itself (s).")]
        [Min(0.1f)] public float SpinWindupTime = 0.65f;

        [Tooltip("Duration of the full 360° shield sweep (s).")]
        [Min(0.15f)] public float SpinDuration = 0.55f;

        [Tooltip("How far out the shield strikes on its way round (m): where one sees it.")]
        [Min(0.5f)] public float SpinRadius = 2.8f;

        [Tooltip("As it whirls it wheels so far toward the nearest of those behind it (m).")]
        [Min(0f)] public float SpinStep = 1f;

        [Min(0f)] public float SpinDamage = 20f;
        [Min(0f)] public float SpinKnockback = 18f;

        [Tooltip("Duration it lies toppled over on the flagstones (completely open!) before struggling back up (s).")]
        [Min(0.8f)] public float ToppleDuration = 2.8f;

        [Header("Its shield out of the way: a blow from the front counts while one sees it elsewhere (share of the wind-up, take)")]
        [Tooltip("Slam: over its head from here until it lands.")]
        [Range(0f, 1f)] public float SlamRaised = 0.5f;

        [Tooltip("Spin: behind its hip from here, and out beside it until it has gone round.")]
        [Range(0f, 1f)] public float SpinDrawn = 0.6f;

        [Tooltip("Throw: over its shoulder from here until it lets go.")]
        [Range(0f, 1f)] public float ThrowDrawn = 0.42f;

        [Header("Openings wear off: the same way in, again and again, gives less")]
        [Tooltip("How much of an opening is left when it is won the same way twice, three times ... in a row (share). Any other way in between makes it whole again.")]
        public float[] RepeatShare = { 1f, 0.7f, 0.45f, 0.35f };

        [Tooltip("After an echo rings the bell (s): it never saw who did it.")]
        [Min(0f)] public float EchoBellOpenTime = 3.2f;

        [Tooltip("After the players' echoes have worn it down (s).")]
        [Min(0f)] public float StrainOpenTime = 3f;

        [Tooltip("How often it goes for somebody who drinks (share).")]
        [Range(0f, 1f)] public float DrinkAnswer = 0.5f;

        [Header("Greed: after so many blows into one opening it heaves itself up with a slam")]
        [Tooltip("So much damage it takes in one opening, against one.")]
        [Min(1f)] public float OpenRoom = 50f;

        [Tooltip("The same against two.")]
        [Min(1f)] public float OpenRoomForTwo = 72f;

        [Tooltip("An echo at its bell, a broken shield or a shield sent back by both gives this much more room (times).")]
        [Min(1f)] public float HardWonRoom = 1.7f;

        [Tooltip("And a parried bash or shield so much more (times).")]
        [Min(1f)] public float ParryRoom = 1.3f;

        [Header("Wild: with half of it gone it rushes several times without a stop")]
        [Tooltip("From this share of its health.")]
        [Range(0f, 1f)] public float WildFrom = 0.55f;

        [Tooltip("So many rushes on end against two, one after the other at one and at the other; alone one fewer.")]
        [Min(1)] public int ChainRushes = 3;

        [Tooltip("At least this long from one such run to the next (s).")]
        [Min(0f)] public float ChainRest = 9f;

        [Tooltip("The crouch before the second and third (s). The first has the usual one.")]
        [Min(0.45f)] public float ChainWindup = 0.5f;

        [Tooltip("How fast it swings round on its heel in between, and between any two attacks of a row (degrees a second).")]
        [Min(1f)] public float ChainTurn = 460f;

        [Tooltip("After the last it slides and stands with its back to them this long (s).")]
        [Min(0.1f)] public float ChainRecover = 2f;

        [Header("Several attacks in a row: how many, BossChains.asset says for every boss (N351)")]
        [Tooltip("In the middle of a row it leaves the recovery out: this long after a blow has landed it goes for the next (s).")]
        [Min(0f)] public float RowAfter = 0.25f;

        [Header("It watches: what it does about someone who waits")]
        [Tooltip("Someone in front of it who holds a heavy blow this long is seen (s). From then on its shield is set: that blow leaves no crack.")]
        [Min(0f)] public float NoticeCharge = 0.35f;

        [Tooltip("What it has seen it remembers this long after the blow is let go (s).")]
        [Min(0f)] public float RemembersCharge = 0.7f;

        [Tooltip("Someone who stays within StillRadius for this long, out of its reach, is answered too (s).")]
        [Min(0f)] public float NoticeStill = 3.2f;

        [Tooltip("How far one may shift and still count as standing there (m).")]
        [Min(0f)] public float StillRadius = 1.1f;

        [Tooltip("It doesn't walk into a raised sword: it stays this far off (m). A charged heavy reaches about 3.9 from its middle.")]
        [Min(0f)] public float KeepOffDistance = 4.4f;

        [Tooltip("How fast it steps back and sideways meanwhile (m/s).")]
        [Min(0f)] public float SidestepSpeed = 2.6f;

        [Tooltip("At least this long between two answers from afar (s).")]
        [Min(0f)] public float AnswerRest = 1.9f;

        [Header("Eye: whom it faces")]
        [Tooltip("Whoever strikes its shield, player or echo, holds its eye for this long (s). It doesn't turn to anybody else.")]
        [Min(0f)] public float EyeTime = 2.6f;

        [Header("Jab: a short shove at a raised sword within its reach")]
        [Min(0.05f)] public float JabHitTime = 0.46f;
        [Min(0.1f)] public float JabTime = 1.05f;
        [Min(0f)] public float JabReach = 2.8f;
        [Min(0f)] public float JabHalfWidth = 1.1f;
        [Min(0f)] public float JabRest = 1.3f;
        [Min(0f)] public float JabDamage = 14f;
        [Min(0f)] public float JabKnockback = 15f;

        [Header("Shield throw: it flies out and comes home. Meanwhile the machine is bare")]
        [Tooltip("Coiling before it lets go (s). It follows its target until ThrowLock before the end.")]
        [Min(0.1f)] public float ThrowWindup = 0.6f;
        [Min(0f)] public float ThrowLock = 0.18f;

        [Tooltip("Only at somebody at least this far off (m).")]
        [Min(0f)] public float ThrowMinRange = 3.1f;
        [Min(0f)] public float ThrowMaxRange = 13f;

        [Tooltip("It flies on this far behind them (m).")]
        [Min(0f)] public float ThrowOvershoot = 2.2f;
        [Min(1f)] public float ThrowSpeed = 15f;

        [Tooltip("It hangs in the air this long before it turns (s).")]
        [Min(0f)] public float ThrowHang = 0.22f;
        [Min(0f)] public float ThrowHalfWidth = 1.05f;

        [Tooltip("Feet higher than this above the floor are over it (m).")]
        [Min(0f)] public float ThrowJumpClearance = 1.15f;

        [Tooltip("Somebody may stand this far outside its own ground and is still reached (m), so that the passage is no hiding place.")]
        [Min(0f)] public float ThrowBeyond = 4.5f;
        [Min(0f)] public float ThrowDamage = 18f;
        [Min(0f)] public float ThrowKnockback = 14f;

        [Tooltip("After a parried shield comes back at it (s).")]
        [Min(0f)] public float ThrowParryOpenTime = 2.2f;

        [Tooltip("Every nth rush is a throw instead (0: never).")]
        [Min(0)] public int ThrowEveryNthRush = 3;

        [Header("Lure: a shield thrown at an echo goes through it and sticks")]
        [Tooltip("At least this long between two lures (s).")]
        [Min(0f)] public float LureRest = 6f;

        [Tooltip("How fast it goes after its shield (m/s).")]
        [Min(0f)] public float FetchSpeed = 5.2f;

        [Tooltip("How long it pulls until the shield comes free (s). Repeated lures shorten it, as RepeatShare says.")]
        [Min(0f)] public float WrenchTime = 1.9f;

        [Tooltip("It gives up walking after this long and calls the shield home (s).")]
        [Min(0.5f)] public float FetchLimit = 3f;
        [Min(0f)] public float BargeReach = 1.35f;
        [Min(0f)] public float BargeDamage = 10f;
        [Min(0f)] public float BargeKnockback = 12f;

        [Header("Furrow: the shield's edge in the ground, and stones that run out from it in a line")]
        [Min(0.1f)] public float FurrowWindup = 0.55f;
        [Min(0f)] public float FurrowLength = 8.5f;
        [Min(1f)] public float FurrowSpeed = 15f;
        [Min(0f)] public float FurrowHalfWidth = 0.85f;
        [Min(0f)] public float FurrowJumpClearance = 0.55f;
        [Tooltip("The whole of it (s).")]
        [Min(0.2f)] public float FurrowTime = 1.5f;
        [Min(0f)] public float FurrowDamage = 16f;
        [Min(0f)] public float FurrowKnockback = 11f;

        [Header("Two players")]
        [Tooltip("Pause between its attacks against two (s).")]
        [Min(0f)] public float PairPause = 0.45f;

        [Tooltip("The free arm reaches somebody beside it or behind it this far off (m), while the shield stays with the other.")]
        [Min(0f)] public float SideReach = 3.1f;

        [Tooltip("Only at somebody at least this many degrees off its front.")]
        [Range(0f, 180f)] public float SideFrom = 50f;

        [Tooltip("Half the slice of ground the arm sweeps (degrees).")]
        [Range(0f, 90f)] public float SideHalfAngle = 42f;

        [Tooltip("They have to have been there this long (s).")]
        [Min(0f)] public float SideNotice = 0.45f;
        [Min(0.05f)] public float SideHitTime = 0.5f;
        [Min(0.1f)] public float SideTime = 0.9f;
        [Min(0f)] public float SideRest = 2.4f;
        [Min(0f)] public float SideDamage = 16f;
        [Min(0f)] public float SideKnockback = 13f;

        [Tooltip("The shield goes to one player and from there to the other, this long after it woke (s) ...")]
        [Min(0f)] public float RelayFirst = 6f;

        [Tooltip("... and again after this long (s).")]
        [Min(0f)] public float RelayRest = 10f;

        [Tooltip("When both send it on, it comes back too hard to catch, and the machine is open this long (s).")]
        [Min(0f)] public float RelayOpenTime = 3.6f;
    }
}
